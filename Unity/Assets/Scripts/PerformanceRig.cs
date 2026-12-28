using System;
using System.IO;
using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // Windows simulation ticks, with shared transforms stored once per tick.
        const int Tracks=15;
        readonly short[][] tracks=new short[Tracks*2][];
        readonly int[] spans=new int[Tracks*2];
        int[] jointMap;
        int socketOffset,sectionOffset,classicOffset;
        int lastTrack=-1;
        float lastPhase;
        float[] frame,previous,rate,outgoing;
        float blendDuration;
        Matrix4x4[] fromBone;
        Vector3[] centers;
        float[] incoming;
        // Rotation vectors are in fighter space (radians per second). Keep the
        // previous sample separate from procedural deflection and weapon IK.
        Quaternion[] rotationHistory;
        Vector3[] spin,exitSpin;
        bool hasRotationHistory;
        void MeasureTurn(int i,Quaternion q,float dt){
            if(dt<=0)return;
            if(!hasRotationHistory||dt>.0834f)spin[i]=Vector3.zero;
            else{
                var dq=q*Quaternion.Inverse(rotationHistory[i]);
                var v=new Vector3(dq.x,dq.y,dq.z);
                float s=v.magnitude;
                float step=2*Mathf.Atan2(s,Mathf.Abs(dq.w));
                var velocity=v*((dq.w<0?-1:1)*step/(Mathf.Max(s,.000001f)*dt));
                spin[i]=Vector3.Lerp(spin[i],Vector3.ClampMagnitude(velocity,12),1-Mathf.Exp(-dt*69));
            }
            rotationHistory[i]=q;
        }
        Quaternion BlendTurn(int i,Quaternion start,Quaternion end,float mix){
            var q=Quaternion.SlerpUnclamped(start,end,mix);
            if(!engaged||sourcePose)return q;
            var spinAtCut=exitSpin[i];
            float speed=spinAtCut.magnitude;
            if(speed<.001f)return q;
            // Unit derivative on exit. Angle, angular velocity and acceleration
            // all vanish at the end of the handoff.
            float t=progress,x=1-t;
            float degrees=speed*Mathf.Rad2Deg*blendDuration*t*x*x*x*(1+t);
            float bound=i<bones?6.5f:9f;
            float safe=degrees/Mathf.Sqrt(1+degrees*degrees/(bound*bound));
            return Quaternion.AngleAxis(safe,spinAtCut/speed)*q;
        }
        void BindCenters(){
            rotationHistory=new Quaternion[bones+4];
            spin=new Vector3[bones+4];exitSpin=new Vector3[bones+4];
            centers=new Vector3[bones];fromBone=new Matrix4x4[bones];
            var mass=new float[bones];
            incoming=new float[socketOffset];
            for(int i=0;i<rest.Length;i++)for(int j=0;j<4;j++){
                int slot=i*4+j,w=weights[slot];
                if(w==0)continue;
                int bone=joints[slot];
                centers[bone]+=rest[i]*w;
                mass[bone]+=w;
            }
            for(int i=0;i<bones;i++)if(mass[i]>0)centers[i]/=mass[i];
        }
        // An element-wise blend of opposing rotations collapses forearms.
        // Carry the skinned centre on the velocity curve, interpolate stretch
        // in the local frames and rotate that shape along the shorter arc.
        Matrix4x4 BlendBone(int i,Matrix4x4 linear,Matrix4x4 dst,float mix){
            var src=fromBone[i];
            var end=Orientation(dst,Quaternion.identity);
            var start=Orientation(src,end);
            end=Orientation(dst,start);
            var rotation=BlendTurn(i,start,end,mix);
            var a=rotation*Quaternion.Inverse(start);
            var b=rotation*Quaternion.Inverse(end);
            var p=centers[i];
            Vector3 center=linear.MultiplyPoint3x4(p);
            for(int col=0;col<3;col++){
                Vector3 u=src.GetColumn(col),v=dst.GetColumn(col);
                linear.SetColumn(col,Vector3.LerpUnclamped(a*u,b*v,mix));
            }
            Vector3 shift=center-linear.MultiplyVector(p);
            linear.SetColumn(3,new Vector4(shift.x,shift.y,shift.z,1));
            return linear;
        }
        readonly Quaternion[] fromGrip=new Quaternion[4];
        readonly Quaternion[] gripRotation=new Quaternion[4];
        readonly float[] targetGrip=new float[48];
        public float WalkMetres {get;private set;}
        public int Ticks(int k)=>spans[k+(capture?0:Tracks)];
        static float[] Block(BinaryReader r,int stride){
            int n=r.ReadInt32();
            if(n<0||n>2000000||n%stride!=0)throw new InvalidDataException("Rig block");
            var a=new float[n];var bytes=r.ReadBytes(n*4);
            Buffer.BlockCopy(bytes,0,a,0,n*4);return a;
        }
        void LoadPerformance(){
            using(var r=DesktopAssets.Reader("Performance"+fighter.Rig,true)){
                if(r.ReadInt32()!=0x32525747||r.ReadInt32()!=bones)throw new InvalidDataException(fighter.title);
                int pieces=r.ReadInt32();
                var map=Block(r,1);
                if(map.Length!=bones)throw new InvalidDataException("Joint count");
                jointMap=new int[bones];
                for(int i=0;i<bones;i++){
                    jointMap[i]=12*(int)map[i];
                    socketOffset=Math.Max(socketOffset,jointMap[i]+12);
                }
                sectionOffset=socketOffset+48;
                classicOffset=sectionOffset+66*12+5+2*(9*12+12);
                int width=r.ReadInt32();
                if(width!=classicOffset+10*pieces||width>8192)throw new InvalidDataException("Performance layout");
                frame=new float[width];previous=new float[width];
                rate=new float[width];outgoing=new float[width];
                BindCenters();
                ReadSections(r);
                BindFabric();
                ReadFibres(r);
                for(int k=0;k<tracks.Length;k++){
                    int span=spans[k]=r.ReadInt32();
                    int stride=r.ReadInt32();
                    if(k==1)WalkMetres=style.cycle*stride/1970000f;
                    if(span<1||span>1000)throw new InvalidDataException("Performance length");
                    var a=tracks[k]=new short[width*(span+1)];
                    Buffer.BlockCopy(r.ReadBytes(a.Length*2),0,a,0,a.Length*2);
                    for(int i=width;i<a.Length;i++)a[i]=unchecked((short)(a[i]+a[i-width]));
                }
                for(int k=0;k<Tracks;k++)
                    if(k>=4&&k<=8||k==12||k==13){
                        BuildHandTiming(k);
                        StrikeTrack(k+Tracks); // Never reconstruct a clip during its first hit.
                    }
                if(r.BaseStream.Position!=r.BaseStream.Length||WalkMetres<=0)throw new InvalidDataException("Performance data");
            }
        }
        Vector3 V(int k)=>new Vector3(frame[k],frame[k+1],-frame[k+2]);
        Matrix4x4 Matrix(int k)=>Matrix(k,frame);
        static Matrix4x4 Matrix(int k,float[] frame){
            // Reflect both sides of each affine transform into Unity space.
            return new Matrix4x4{
                m00=frame[k],m10=frame[k+1],m20=-frame[k+2],
                m01=frame[k+3],m11=frame[k+4],m21=-frame[k+5],
                m02=-frame[k+6],m12=-frame[k+7],m22=frame[k+8],
                m03=frame[k+9],m13=frame[k+10],m23=-frame[k+11],m33=1
            };
        }
        static Matrix4x4 RecordedMatrix(short[] samples,int k){
            const float q=1f/8192;
            return new Matrix4x4{
                m00=samples[k]*q,m10=samples[k+1]*q,m20=-samples[k+2]*q,
                m01=samples[k+3]*q,m11=samples[k+4]*q,m21=-samples[k+5]*q,
                m02=-samples[k+6]*q,m12=-samples[k+7]*q,m22=samples[k+8]*q,
                m03=samples[k+9]*q,m13=samples[k+10]*q,m23=-samples[k+11]*q,m33=1
            };
        }
        static float FrameVolume(Vector3 a,Vector3 b,Vector3 c){
            float size=a.magnitude*b.magnitude*c.magnitude;
            return size>1e-9f?Vector3.Dot(Vector3.Cross(a,b),c)/size:0;
        }
        // Hermite interpolation of matrix coefficients may briefly flatten
        // a limb between two otherwise healthy captured poses. Keep that
        // curve for normal samples. Only recover severe loss of independent
        // axes between verified, consistently handed endpoint frames.
        Matrix4x4 RecoverSampleFrame(int i,Matrix4x4 sample,short[] data,int a,int b,float t){
            if(t<=0||t>=1)return sample;
            var x=(Vector3)sample.GetColumn(0);var y=(Vector3)sample.GetColumn(1);
            var z=(Vector3)sample.GetColumn(2);
            float volume=FrameVolume(x,y,z);
            int index=jointMap[i];
            var first=RecordedMatrix(data,a+index);var last=RecordedMatrix(data,b+index);
            var ax=(Vector3)first.GetColumn(0);var ay=(Vector3)first.GetColumn(1);var az=(Vector3)first.GetColumn(2);
            var bx=(Vector3)last.GetColumn(0);var by=(Vector3)last.GetColumn(1);var bz=(Vector3)last.GetColumn(2);
            float v0=FrameVolume(ax,ay,az),v1=FrameVolume(bx,by,bz);
            if(v0*v1<=0||Mathf.Abs(v0)<.45f||Mathf.Abs(v1)<.45f)return sample;
            bool compressed=x.sqrMagnitude<.30f*Mathf.Min(ax.sqrMagnitude,bx.sqrMagnitude)||
                y.sqrMagnitude<.30f*Mathf.Min(ay.sqrMagnitude,by.sqrMagnitude)||
                z.sqrMagnitude<.30f*Mathf.Min(az.sqrMagnitude,bz.sqrMagnitude);
            if(!compressed&&volume*v0>0&&Mathf.Abs(volume)>.15f)return sample;
            var start=Orientation(first,Quaternion.identity);var end=Orientation(last,start);
            var rotation=Quaternion.SlerpUnclamped(start,end,t);
            var from=rotation*Quaternion.Inverse(start);var to=rotation*Quaternion.Inverse(end);
            Vector3 center=sample.MultiplyPoint3x4(centers[i]);
            sample.SetColumn(0,Vector3.LerpUnclamped(from*ax,to*bx,t));
            sample.SetColumn(1,Vector3.LerpUnclamped(from*ay,to*by,t));
            sample.SetColumn(2,Vector3.LerpUnclamped(from*az,to*bz,t));
            Vector3 shift=center-sample.MultiplyVector(centers[i]);
            sample.SetColumn(3,new Vector4(shift.x,shift.y,shift.z,1));
            return sample;
        }
        // Filter in captured time, where both sides of a cut are known.
        // The symmetric kernel has no delay. Its weights sum to one and
        // straight segments are unchanged. Work in metres, never average
        // rotation matrix elements to approximate head orientation.
        Vector3 capturedOffset;
        // Some recorded clips already accelerate into contact. Give unusually
        // long hand paths more screen time, preserving every authored hit tick.
        readonly float[][] handTiming=new float[Tracks][];
        void BuildHandTiming(int k){
            int end=spans[k],width=frame.Length;
            var data=tracks[k+Tracks];
            if(spans[k+Tracks]!=end)throw new InvalidDataException("Attack duration mismatch");
            var timeline=handTiming[k]=new float[end+1];
            var cost=new float[end+1];
            for(int tick=1;tick<=end;tick++){
                float distance=0;
                for(int hand=0;hand<2;hand++){
                    int a=tick*width+socketOffset+12*hand+9;
                    var step=new Vector3(data[a]-data[a-width],data[a+1]-data[a+1-width],data[a+2]-data[a+2-width]);
                    distance=Mathf.Max(distance,step.magnitude/8192);
                }
                cost[tick]=Mathf.Max(0,distance-.047f);
            }
            int first=0;
            void Span(int last){
                if(last<=first||last>end)return;
                float total=0;
                for(int i=first+1;i<=last;i++){
                    float distance=.54f*cost[i]+.23f*(cost[Math.Max(i-1,first+1)]+cost[Math.Min(i+1,last)]);
                    total+=.074f+distance;
                    timeline[i]=total;
                }
                // Limit how much time can be borrowed from the windup, including
                // clips where the character stands almost still before release.
                float scale=(last-first)/total;
                for(int i=first+1;i<last;i++){
                    float drift=first+timeline[i]*scale-i;
                    timeline[i]=i+2.6f*(float)Math.Tanh(drift/2.6f);
                }
                timeline[last]=first=last;
            }
            if(k==8){foreach(int beat in fighter.special.beats)Span(beat);}
            else if(k>=12){
                var route=fighter.combos[k-12].keys;
                Span(Math.Min(8,fighter.normals.Get(route[route.Length-1]).hit));
            }else Span(k==7?fighter.distance.hit:fighter.normals.Get("asd"[k-4]).hit);
            Span(end);
        }
        float HandTime(int track,float age){
            var table=handTiming[track];
            if(table==null||age<=0||age>=table.Length-1)return age;
            int k=Array.BinarySearch(table,age);
            if(k>=0)return k;
            int hi=~k;
            return hi-1+Mathf.InverseLerp(table[hi-1],table[hi],age);
        }
        readonly Vector3[] wristCurve=new Vector3[2];
        // Average in clip time on both sides of the cursor. A causal filter alone
        // trails the contact and has to snap back to the hand at impact.
        readonly Vector3[] sweepElbow=new Vector3[2];
        float sweepMix;
        void SampleWrists(short[] data,int tick,int span,float t,float mix){
            for(int hand=0;hand<2;hand++){
                int start=12*hand+9;
                Vector3 point=Vector3.zero,arm=Vector3.zero;
                float total=0;
                int center=sectionOffset+66*12+5+108+120*hand;
                sweepMix=mix;
                for(int j=-4;j<=5;j++){
                    int row=Mathf.Clamp(tick+j,0,span)*frame.Length;
                    int n=row+socketOffset+start,e=row+center;
                    float w=Mathf.Exp(-.161f*(j-t)*(j-t));
                    arm+=new Vector3(data[e],data[e+1],-data[e+2])*w;
                    point+=new Vector3(data[n],data[n+1],-data[n+2])*w;
                    total+=w;
                }
                Vector3 raw=new Vector3(targetGrip[start],targetGrip[start+1],-targetGrip[start+2]);
                wristCurve[hand]=Vector3.ClampMagnitude((point/(8192*total)-raw)*mix,.143f);
                sweepElbow[hand]=arm/(8192*total);
            }
        }
        Vector3 RecordedEye(short[] data,int tick,int span){
            int n=Mathf.Clamp(tick,0,span)*frame.Length+jointMap[headIndex];
            float x=eyePoint.x,y=eyePoint.y,z=-eyePoint.z;
            return new Vector3(
                data[n]*x+data[n+3]*y+data[n+6]*z+data[n+9],
                data[n+1]*x+data[n+4]*y+data[n+7]*z+data[n+10],
                -(data[n+2]*x+data[n+5]*y+data[n+8]*z+data[n+11]))/8192;
        }
        float linkAge;
        // The recorded elbow can switch collision candidates while the hand is
        // practically still. Reconstruct the *entire* repeating pose together,
        // including the sleeve rings and their rotation axes. Wrap every pass
        // around sample zero so there is no settling frame at the loop seam.
        readonly short[][] resting=new short[Tracks*2][];
        short[] RestingTrack(int k){
            if(resting[k]!=null)return resting[k];
            int n=spans[k],stride=frame.Length;
            var data=tracks[k];
            var result=resting[k]=new short[data.Length];
            var tmp=new short[data.Length];
            int radius=Math.Min(n/2,k%Tracks==2?2:6);
            int size=2*radius+1;
            var sums=new int[stride];
            for(int pass=0;pass<3;pass++){
                var dest=pass==1?tmp:result;
                Array.Clear(sums,0,stride);
                for(int j=-radius;j<=radius;j++){
                    int index=((n+j)%n)*stride;
                    for(int i=0;i<stride;i++)sums[i]+=data[index+i];
                }
                for(int t=0;t<n;t++){
                    int a=((t-radius+n)%n)*stride,b=((t+radius+1)%n)*stride,c=t*stride;
                    for(int i=0;i<stride;i++){
                        int sum=sums[i];
                        dest[c+i]=(short)((sum+(sum>=0?radius:-radius))/size);
                        sums[i]=sum+data[b+i]-data[a+i];
                    }
                }
                data=dest;
            }
            Array.Copy(result,0,result,n*stride,stride);
            return result;
        }
        // Smooth the shoulder, elbow and tool on the same clock before
        // retiming. Filter positions about the bone centre in fighter space,
        // and rotations on the quaternion hemisphere of the central sample.
        // Retain each frame's local stretch, the lower section rings and endpoints.
        short[] StrikeTrack(int k){
            if(resting[k]!=null)return resting[k];
            int n=spans[k],w=frame.Length;
            var src=tracks[k];
            var dst=resting[k]=(short[])src.Clone();
            var pivots=new Vector3[socketOffset/12];
            var seen=new bool[pivots.Length];
            for(int j=0;j<bones;j++){
                int slot=jointMap[j]/12;
                if(!seen[slot]){pivots[slot]=centers[j];seen[slot]=true;}
            }
            var temp=new float[12];
            Matrix4x4 ReadFrame(int p){
                for(int i=0;i<12;i++)temp[i]=src[p+i]/8192f;
                return Matrix(0,temp);
            }
            short Pack(float x)=>(short)Mathf.Clamp(Mathf.RoundToInt(x*8192),-32768,32767);
            // A symmetric five-tap kernel has no phase delay. A carry socket
            // can be absent for part of a take, never average it through zero.
            void Filter(int at,Vector3 centre,bool socket){
                var current=ReadFrame(at);
                if(socket&&current.m13<.01f)return;
                var q=Orientation(current);
                Vector4 sum=Vector4.zero;Vector3 p=Vector3.zero;
                float total=0;
                for(int j=-2;j<=2;j++){
                    var m=ReadFrame(Mathf.Clamp(at+j*w,at%w,n*w+at%w));
                    if(socket&&m.m13<.01f)continue;
                    float weight=j==0?6:Math.Abs(j)==1?4:1;
                    var turn=Orientation(m);
                    sum+=new Vector4(turn.x,turn.y,turn.z,turn.w)*(Quaternion.Dot(q,turn)<0?-weight:weight);
                    p+=weight*m.MultiplyPoint3x4(centre);total+=weight;
                }
                var rot=new Quaternion(sum.x,sum.y,sum.z,sum.w).normalized*Quaternion.Inverse(q);
                var shift=p/total-rot*current.MultiplyVector(centre);
                for(int col=0;col<4;col++){
                    Vector3 v=col==3?shift:rot*(Vector3)current.GetColumn(col);
                    if(col==2)v=-v;
                    int i=at+col*3;
                    dst[i]=Pack(v.x);dst[i+1]=Pack(v.y);dst[i+2]=Pack(-v.z);
                }
            }
            for(int t=1;t<n;t++){
                int start=t*w;
                for(int i=0;i<socketOffset;i+=12)
                    if(pivots[i/12].y>.9f)Filter(start+i,pivots[i/12],false);
                for(int i=socketOffset;i<sectionOffset;i+=12)Filter(start+i,Vector3.zero,true);
                for(int arm=0;arm<2;arm++){
                    int first=start+sectionOffset+66*12+5+arm*120;
                    for(int j=0;j<9;j++)Filter(first+12*j,Vector3.zero,false);
                    int e=first+108;
                    for(int j=0;j<9;j++,e++)
                        dst[e]=(short)Mathf.RoundToInt((6*src[e]+4*(src[e-w]+src[e+w])+
                            src[e-Math.Min(2,t)*w]+src[e+Math.Min(2,n-t)*w])/16f);
                    for(int j=3;j<=6;j+=3){
                        int a=first+108+j;
                        var v=new Vector3(dst[a],dst[a+1],dst[a+2]).normalized;
                        dst[a]=Pack(v.x);dst[a+1]=Pack(v.y);dst[a+2]=Pack(v.z);
                    }
                }
            }
            return dst;
        }
        // Piecewise ease based on that fighter's guard, armor and movement ratings.
        // Zero displacement and unit derivative at wind-up, impact and recovery.
        // Never disturb the frame of a combo, special, parry or finisher.
        float Cadence(int action,float cursor,int span){
            var g=fighter.guardPose;
            if(g==null||span<4||sourcePose)return cursor;
            float pace=Mathf.Clamp((fighter.stats.agility-fighter.stats.armor)*.012f,-.88f,.88f);
            if(action==0||action==1||action==14){
                float cycle=cursor/span*Mathf.PI*2;
                float drive=Mathf.Clamp((g[0]-4)*.045f+pace*.086f,-.155f,.155f);
                return cursor+span*drive*Mathf.Sin(cycle)*(1-Mathf.Cos(cycle))*.077f;
            }
            if(action<4||action>7||linkStartup>0)return cursor;
            float beat=action==7?fighter.distance.hit:fighter.normals.Get("asd"[action-4]).hit;
            if(beat<=1||beat>=span-1)return cursor;
            bool load=cursor<beat;
            float length=load?beat:span-beat;
            float u=(load?cursor:cursor-beat)/length;
            float curve=16*u*u*(1-u)*(1-u);
            float weight=Mathf.Clamp((g[0]-4)*.018f-.031f*pace+.0014f*g[action==5?4:5],-.064f,.064f);
            return cursor+length*curve*(load?-weight:weight*.77f);
        }
        // Resolve the incoming kinetic state while the old track is still
        // present. Longer/heavier swings carry into guard. A contact cancel
        // must reach the incoming line before its scheduled contact tick.
        float TransitionTime(int next,float duration){
            if(!engaged||sourcePose||classic||!hasRotationHistory)return duration;
            float speed=Mathf.Max(spin[3].magnitude,Mathf.Max(spin[6].magnitude,spin[12].magnitude));
            float momentum=Mathf.Clamp01(.087f*speed+.41f*pelvisVelocity.magnitude);
            bool striking=next>=4&&next<=7;
            if((next==0||next==1||next==14)&&clip>=4&&clip<=8)
                return Mathf.Clamp(duration*(.88f+.30f*momentum),.08f,.194f);
            if(!striking||currentMove==null)return duration;
            float load=Mathf.Clamp01(.018f*currentMove.push+.019f*currentMove.damage);
            float pickup=currentMove.lower?.012f:currentMove.weapon?.007f:0;
            float blend=duration*(.83f+.14f*load+.25f*momentum)+pickup;
            return Mathf.Min(Mathf.Max(.016f,(moveContactTick-.5f)/60),Mathf.Clamp(blend,.051f,.124f));
        }
        void Sample(int next,float phase,float dt){
            if(steps.weight>0&&(next==0||next==1||backDash&&next==10)){
                // A walking capture crosses one foot past the other. Keep
                // the guard over our advancing or retreating fencing stance.
                next=0;
                phase=Mathf.Repeat(stanceTime*60/Ticks(0),1);
            }
            // The first bank includes the old library of shared actions. Use the
            // independently solved weapon/foot constraints from the second bank
            // for every strike. FollowBody supplies the fighter's own performance.
            bool attack=next>=4&&next<=8||next==12||next==13;
            int k=next+(!capture||attack&&!sourcePose?Tracks:0);
            // A repeated key can restart a move without changing its clip number.
            bool restart=(next>=4&&next<=8||next==12||next==13)&&phase+.04f<lastPhase;
            lastPhase=phase;
            if(k!=lastTrack||restart){
                progress=lastTrack<0?1:0;
                Array.Copy(pose,fromBone,bones);
                Array.Copy(frame,previous,frame.Length);
                Array.Copy(gripRotation,fromGrip,4);
                Array.Copy(rate,outgoing,frame.Length);
                if(hasRotationHistory&&dt<.084f)Array.Copy(spin,exitSpin,spin.Length);
                else Array.Clear(exitSpin,0,exitSpin.Length);
                // Recovery releases more slowly than a parry or an interruption.
                // Keep the transition shorter than the shortest attack startup.
                blendDuration=next==9?.062f:next==2?.072f:next==10?.068f:
                    next==0||next==14?.151f+.0009f*style.land:next==1?.092f+.00115f*style.lift:
                    next==3?.072f+.00054f*style.knee:next==11?.102f:
                    next==4?.070f:next==5?.087f:next==6||next==8?.094f:.082f;
                blendDuration=TransitionTime(next,blendDuration);
                if(linkStartup>0)blendDuration=Mathf.Min(linkStartup*.91f/60,blendDuration*1.23f);
                lastTrack=k;
            }
            clip=next;
            progress=Mathf.Min(1,progress+dt/blendDuration);
            bool linked=engaged&&linkStartup>0&&(next>=4&&next<=6||next==12||next==13);
            if(linked&&linkAge<linkStartup&&dt<.12f)
                progress=Mathf.Min(progress,Mathf.Clamp01((linkAge+.5f)/(linkStartup*.96f)));
            float carry=blendDuration*progress*(1-progress)*(1-progress);
            float invDt=1/Mathf.Max(.001f,dt);
            float mix=progress*progress*(3-2*progress);
            // A low trip and high kick cannot inherit the secondary clip's
            // arbitrary arm extension or second airborne ankle. Keep the
            // actual gear and neutral guard skeleton, then apply measured
            // LegTransfer and StrikeLeg. Keep the command clip for gameplay,
            // equipment and transition bookkeeping.
            bool legCommand=next==5&&currentMove?.lower==true&&engaged&&!sourcePose&&!classic;
            int sampleTrack=legCommand?(capture?0:Tracks):k;
            int span=spans[sampleTrack],width=frame.Length;
            float cursor=legCommand?Mathf.Repeat(stanceTime*60,span):
                Cadence(next,Mathf.Clamp01(phase)*span,span);
            if(engaged&&!sourcePose&&!classic&&!PairedWeapons&&currentMove!=null&&!legCommand&&!currentMove.ranged&&
                currentMove.impact!=ImpactKind.Disarm&&next>=4&&next<=6)
                cursor=CommandCursor(cursor,fighter.normals.Get("asd"[next-4]).hit,span,linked);
            if(engaged&&!sourcePose&&!legCommand)cursor=HandTime(next,cursor);
            // A follow-up inherits the preceding extension. Skip the return
            // to guard and rejoin the strike with unit speed at contact.
            if(linked&&!legCommand){
                float contact=next>=12?linkStartup:fighter.normals.Get("asd"[next-4]).hit;
                if(cursor<contact){
                    float f=1-cursor/contact;
                    // A quadratic at 62% played the first few samples
                    // backwards. This cubic starts at the same point with
                    // zero speed, and joins the hit at recorded speed.
                    cursor+=contact*f*f*(.86f-.24f*f);
                }
            }
            int tick=Mathf.Min((int)cursor,span-1);
            float t=cursor-tick;
            bool loop=legCommand||next<3||next==14;
            int b=tick*width,c=b+width;
            int a=tick==0?(loop?(span-1)*width:0):b-width;
            int d=tick==span-1?(loop?width:c):c+width;
            var data=legCommand?RestingTrack(sampleTrack):attack&&!sourcePose?StrikeTrack(k):
                !sourcePose&&(next==0||next==14||next==2)?RestingTrack(k):tracks[k];
            for(int i=0;i<width;i++){
                // Monotone Hermite tangents meet at the sample. Clamping a
                // Catmull-Rom overshoot after evaluation introduced flat spots.
                float y=data[b+i],z=data[c+i],s=z-y,l=y-data[a+i],r=data[d+i]-z;
                float u=l*s>0?2*l*s/(l+s):0,v=r*s>0?2*r*s/(r+s):0;
                float value=(y+t*(u+t*(3*s-2*u-v+t*(u+v-2*s))))/8192;
                if(i<socketOffset)incoming[i]=value;
                if(i>=socketOffset&&i<sectionOffset)targetGrip[i-socketOffset]=value;
                float old=frame[i],result=value;
                if(progress<1){
                    // Cubic Hermite term retains the outgoing velocity at the
                    // cut and reaches zero offset and velocity at the join.
                    float cap=.004f+.24f*Mathf.Abs(value-previous[i]);
                    float inertia=Mathf.Clamp(outgoing[i]*carry,-cap,cap);
                    result=Mathf.LerpUnclamped(previous[i],value,mix)+inertia;
                }
                if(dt>0)rate[i]=dt>.1f?0:Mathf.Clamp((result-old)*invDt,-18,18);
                frame[i]=result;
            }
            for(int i=0;i<bones;i++){
                var joint=Matrix(jointMap[i]);
                var observed=RecoverSampleFrame(i,Matrix(jointMap[i],incoming),data,b,c,t);
                if(progress<1&&engaged)pose[i]=BlendBone(i,joint,observed,mix);
                else pose[i]=progress>=1?observed:joint;
                MeasureTurn(i,Orientation(pose[i]),dt);
            }
            sweepMix=0;
            capturedOffset=wristCurve[0]=wristCurve[1]=Vector3.zero;
            if(engaged&&!sourcePose&&attack&&!legCommand){
                // Evaluate the low-pass curve at the fractional cursor. A
                // ten-sample span catches the single-tick reversals found in
                // multi-hit specials without looking beyond the current clip.
                Vector3 filtered=Vector3.zero;
                float sum=0;
                for(int j=-4;j<=5;j++){
                    float distance=j-t;
                    float w=Mathf.Exp(-.115f*distance*distance);
                    filtered+=w*RecordedEye(data,tick+j,span);
                    sum+=w;
                }
                if(mix>.001f){
                    SampleWrists(data,tick,span,t,mix);
                    Vector3 current=RecordedEye(data,tick,span);
                    Vector3 nextPoint=RecordedEye(data,tick+1,span);
                    if(progress>=1)current=pose[headIndex].MultiplyPoint3x4(eyePoint);
                    else current=Vector3.LerpUnclamped(current,nextPoint,t);
                    capturedOffset=Vector3.ClampMagnitude((filtered/sum-current)*mix,.097f);
                }
            }
            for(int i=0;i<4;i++){
                int index=socketOffset+12*i;
                // Preserve the translational carry and interpolate the tool
                // orientation independently on the shortest rotation arc.
                Array.Copy(targetGrip,12*i,frame,index,9);
                var m=Matrix(index);
                var rotation=Orientation(m,gripRotation[i]);
                if(progress<1)rotation=BlendTurn(bones+i,fromGrip[i],rotation,mix);
                MeasureTurn(bones+i,rotation,dt);
                gripRotation[i]=rotation;
                pose[bones+i]=Matrix4x4.TRS(m.GetColumn(3),rotation,Vector3.one);
            }
            if(dt>0)hasRotationHistory=true;
        }

        internal bool ValidLoops(){
            for(int k=0;k<tracks.Length;k++){
                if(k%Tracks>2&&k%Tracks!=14)continue;
                var a=tracks[k];
                for(int i=0;i<frame.Length;i++)if(a[i]!=a[spans[k]*frame.Length+i])return false;
                if(a[socketOffset+10]<1024||a[socketOffset+22]<1024)return false;
            }
            return true;
        }
        internal bool ValidPose(){
            if(!(FaceCenter.sqrMagnitude<10&&Tip.sqrMagnitude<25))return false;
            if(classic||illustrated)return true;
            foreach(var p in points)if(!(p.sqrMagnitude<16))return false;
            if(plates!=null)foreach(var plate in plates){
                foreach(var p in plate.pos)if(!(p.sqrMagnitude<16))return false;
                foreach(var n in plate.norm)if(!(n.sqrMagnitude>.96f&&n.sqrMagnitude<1.04f))return false;
            }
            return true;
        }

        struct Leg {
            public int i,row;
            public float frac,side,weight,normal,loose,fall,cloth,cape,bias,gather;
        }
        struct Sleeve {
            public int i,row;
            public float frac,weight,s,curve,swell;
            public Vector3 radial,normal;
        }
        Leg[] legs;
        readonly Sleeve[][] sleeves=new Sleeve[2][];
        readonly Matrix4x4[] rows=new Matrix4x4[66];
        Vector3 pivot;
        static Vector3 Coord(float[] p,int i)=>new Vector3(p[i],p[i+1],-p[i+2]);
        void ReadSections(BinaryReader r){
            var list=Block(r,8);bool full=r.ReadInt32()!=0;
            pivot=Coord(Block(r,3),0);
            legs=new Leg[list.Length/8];
            for(int j=0;j<list.Length;j+=8){
                int i=(int)list[j]/3;
                float row=(list[j+1]/16+list[j+2])*.25f;
                float cloth=list[j+5],cape=list[j+6],front=Ramp(-.103f,.031f,-rest[i].z),hem=Ramp(.211f,.447f,rest[i].y);
                int k=Math.Min((int)row,31);
                legs[j/8]=new Leg{i=i,row=k,frac=row-k,side=list[j+3],weight=list[j+4],
                    normal=list[j+4]*(1-.44f*cloth-.37f*cape),cloth=cloth,cape=cape,gather=list[j+7],
                    loose=(1-cape)*((full?.53f:.38f)*cloth+.18f*hem),fall=cloth*.065f*(1-front)+cape*.63f,
                    bias=cloth*.026f*hem*(front*2-1)};
                if(fighter.number==40&&rest[i].y<.265f)legs[j/8].side=rest[i].x<0?0:1;
            }
            int id=fighter.Rig;
            float muscle=id==7||id==11||id==17||id==19||id==0?.093f:.033f;
            for(int side=0;side<2;side++){
                var p=Block(r,13);
                var arm=sleeves[side]=new Sleeve[p.Length/13];
                for(int j=0;j<p.Length;j+=13){
                    float row=(p[j+2]/16+p[j+3])*.25f,s=p[j+4];
                    float edge=Mathf.Clamp01(.5f+.5f*s/.085f);
                    int k=Math.Min((int)row,7);
                    int vertex=(int)p[j]/3;
                    var radial=Coord(p,j+5);
                    // The original streamed cross section predates registration.
                    // Transfer the measured radius without shearing the sleeve.
                    var offset=scanDelta[vertex];
                    if(radial.sqrMagnitude>.00001f){
                        var axis=radial.normalized;
                        radial+=axis*Vector3.Dot(axis,offset);
                    }
                    arm[j/13]=new Sleeve{i=vertex,row=k,frac=row-k,s=s,weight=p[j+1],
                        radial=radial,normal=Vector3.Lerp(Coord(p,j+8),normal[vertex],.38f),curve=.085f*.655f*edge*(1-edge),
                        swell=p[j+11]*muscle+.025f*p[j+12]};
                }
            }
        }
        // In the vertex loops keep the working copy on the stack. A full
        // matrix passed by value twice and returned again is expensive in Mono.
        static void MixSection(ref Matrix4x4 a,in Matrix4x4 b,float t){
            if(t==0)return;
            a.m00+=(b.m00-a.m00)*t;a.m01+=(b.m01-a.m01)*t;a.m02+=(b.m02-a.m02)*t;a.m03+=(b.m03-a.m03)*t;
            a.m10+=(b.m10-a.m10)*t;a.m11+=(b.m11-a.m11)*t;a.m12+=(b.m12-a.m12)*t;a.m13+=(b.m13-a.m13)*t;
            a.m20+=(b.m20-a.m20)*t;a.m21+=(b.m21-a.m21)*t;a.m22+=(b.m22-a.m22)*t;a.m23+=(b.m23-a.m23)*t;
        }
        static Matrix4x4 Blend(Matrix4x4 a,in Matrix4x4 b,float t){
            MixSection(ref a,b,t);
            return a;
        }
        // Solve in the same pre-torso coordinates as the authored sleeve.
        // Both gloved palms are attached rigidly to the actual weapon socket.
        void SeatCarbine(){
            if(fighter.Rig!=2||clip!=7)return;
            var gun=pose[bones+2];
            // The old aim clip carried the stock above the shoulder and
            // outside the body. Seat it as the muzzle rises to the sight line.
            var barrel=gun.MultiplyVector(Vector3.back);
            float readiness=Ramp(.65f,.94f,barrel.x)*Ramp(-.61f,-.12f,barrel.y);
            if(readiness>0&&!sourcePose&&bindPoints!=null){
                var shoulder=Joint(12);
                if(dynamicPose)shoulder=upper.MultiplyPoint3x4(shoulder);
                var eye=FaceCenter;
                var sight=new Vector3(1,Mathf.Clamp(barrel.y*.42f,-.14f,.085f),.075f).normalized;
                var level=Quaternion.LookRotation(-sight,Vector3.up);
                var butt=shoulder+new Vector3(.109f,.021f,-.075f);
                butt.y=Mathf.Lerp(butt.y,eye.y-.129f-sight.y*.32f,.76f);
                butt.z=Mathf.Min(butt.z,eye.z-.113f);
                var target=butt-level*new Vector3(0,.043f,.243f);
                var carry=Vector3.ClampMagnitude((Vector3)gun.GetColumn(3)-target,.19f);
                var grip=Vector3.Lerp(gun.GetColumn(3),target+.13f*carry,readiness);
                gun=Matrix4x4.TRS(grip,Quaternion.Slerp(Orientation(gun,level),level,readiness),Vector3.one);
                pose[bones+2]=gun;
            }
            pose[bones]=gun*Matrix4x4.Translate(new Vector3(0,.084f,-.285f));
            pose[bones+1]=gun;
            if(!engaged)return;
            rightArm=leftArm=rightHand=leftHand=upper;
            rBend=lBend=Vector3.zero;
        }
        // Align the palm channel with the tang, and the cuff with the actual
        // forearm. A cut can point forward without folding the hand backwards.
        internal float KnifeAngle {get;private set;}
        void SeatKnife(){
            if(fighter.Rig!=2||clip==7||sourcePose||bindPoints==null)return;
            var blade=pose[bones+2];
            Vector3 center=blade.GetColumn(3);
            var elbow=Joint(13);
            if(engaged)elbow=rightArm.MultiplyPoint3x4(elbow)+rBend;
            else if(dynamicPose)elbow=upper.MultiplyPoint3x4(elbow);
            var arm=(center-elbow).normalized;
            if(arm.sqrMagnitude<.01f)return;
            var axis=blade.MultiplyVector(Vector3.up).normalized;
            var guard=Vector3.ProjectOnPlane(Vector3.up,arm);
            if(guard.sqrMagnitude<.01f)guard=Vector3.ProjectOnPlane(Vector3.right,arm);
            var transverse=Vector3.ProjectOnPlane(axis,arm);
            float strike=clip==6||clip==8||clip>=12?1:0;
            var side=Vector3.Lerp(guard.normalized,transverse.normalized,
                Ramp(.15f,.73f,transverse.magnitude)*(.54f+.46f*strike));
            if(side.sqrMagnitude<.01f)side=guard;
            var shaft=(side.normalized+arm*Mathf.Clamp(Vector3.Dot(axis,arm),-.24f,.35f+.38f*strike)).normalized;
            // Preserve the contact solver's blade direction through a knife
            // thrust. Roll the palm around it without displacing the point.
            if(filmOpponent!=null&&filmWeaponMix>0)shaft=Vector3.Slerp(shaft,axis,filmWeaponMix);
            var palm=Vector3.ProjectOnPlane(arm,shaft).normalized;
            if(palm.sqrMagnitude<.001f)palm=-blade.MultiplyVector(Vector3.forward).normalized;
            var grip=Matrix4x4.TRS(center,Quaternion.LookRotation(-palm,shaft),Vector3.one);
            KnifeAngle=Vector3.Angle(arm,shaft);
            pose[bones+1]=pose[bones+2]=grip;
        }
        bool sourcePose;
        internal float WristError {get;private set;}
        void FitCarbineArm(int side,ref Vector3 elbow,ref Vector3 upperAxis,ref Vector3 lowerAxis){
            var gun=dynamicPose?upper.inverse*pose[bones+2]:pose[bones+2];
            float humerus=side==0?.225672f:.218185f, radius=side==0?.242587f:.242044f;
            var shoulder=elbow-upperAxis*humerus;
            var wrist=gun.MultiplyPoint3x4(side==0?new Vector3(-.024f,-.045f,.08f):new Vector3(.079f,.004f,-.236f));
            var axis=wrist-shoulder;
            float distance=Mathf.Max(.001f,axis.magnitude);
            axis/=distance;
            // Keep the elbow down, with a separate outward pole for each arm.
            var outward=new Vector3(-.35f,-1,side==0?-.66f:.63f);
            var pole=Vector3.ProjectOnPlane(outward,axis);
            pole+=Vector3.ProjectOnPlane(elbow-shoulder,axis)*1.65f;
            float a=upperAxis.magnitude*humerus,b=lowerAxis.magnitude*radius;
            float along=Mathf.Clamp((a*a-b*b+distance*distance)/(2*distance),.28f*distance,.68f*distance);
            float height=Mathf.Sqrt(Mathf.Max(.0016f,a*a-along*along));
            var bend=shoulder+axis*along+pole.normalized*Mathf.Min(.31f,height);
            var u=(bend-shoulder)/humerus;var v=(wrist-bend)/radius;
            var q0=Quaternion.FromToRotation(upperAxis,u);var q1=Quaternion.FromToRotation(lowerAxis,v);
            for(int i=0;i<9;i++){
                var q=Quaternion.Slerp(q0,q1,Ramp(0,8,i));
                rows[i]=Matrix4x4.Rotate(q)*rows[i];
            }
            elbow=bend;upperAxis=u;lowerAxis=v;
            WristError=Mathf.Max(WristError,Vector3.Distance(elbow+v*radius,wrist));
        }
        // Restore volume lost to linear interpolation and the deep crouch.
        // Each ring pivots about the anatomical centre, never the world origin.
        // Loaded turnout in degrees, rear then lead. Same id order as Roster.
        static readonly Vector2[] plantedYaw={
            new Vector2(22,-3),new Vector2(17,-2),new Vector2(14,-1),new Vector2(21,-4),
            new Vector2(25,-5),new Vector2(19,-3),new Vector2(17,-2),new Vector2(21,-5),
            new Vector2(21,-4),new Vector2(18,-2),new Vector2(20,-5),new Vector2(22,-5),
            new Vector2(17,-3),new Vector2(23,-4),new Vector2(18,-3),new Vector2(19,-4),
            new Vector2(32,-1),new Vector2(26,-4),new Vector2(18,-2),new Vector2(19,-4)
        };
        void AlignBoot(int side){
            int index=side==0?15:9;
            Vector3 hip=bindPoints[index],knee=bindPoints[index+1],ankle=bindPoints[index+2];
            knee.y=Mathf.Clamp(knee.y,.44f,.57f);
            ankle.y=Mathf.Clamp(ankle.y,.105f,.147f);
            if(fighter.Rig==2){knee.y=.478f;knee.z=.051f;}
            int start=side*33;
            Vector3 Ring(Vector3 p){
                var t=p.y*32;
                int i=Mathf.Min(31,(int)t);p.y=0;
                return Blend(rows[start+i],rows[start+i+1],t-i).MultiplyPoint3x4(p);
            }
            var heel=Ring(ankle);var cap=Ring(knee);
            float supportWeight=Ramp(.30f,.191f,heel.y);
            float stride=knee.y-ankle.y;
            var shoe=footwear[side];
            var forward=rows[start].MultiplyVector(shoe.axis);
            var toe=forward;toe.y=0;
            float horizontal=toe.sqrMagnitude/Mathf.Max(1e-8f,forward.sqrMagnitude);
            supportWeight*=Ramp(.015f,.18f,horizontal);
            toe.Normalize();
            supportWeight*=Ramp(-.05f,.35f,Vector3.Dot(toe,Vector3.right));
            // Preserve the authored stagger while correcting the scan's own
            // turnout. A rigid toe box cannot be twisted independently per row.
            float yaw=Vector3.SignedAngle(Vector3.right,toe,Vector3.up);
            // Use the knee direction only while it is ahead of the ankle.
            // Retain rear-foot turnout, allowing each fighter's stance to vary.
            var travel=cap-heel;travel.y=0;
            float loadAngle=Vector3.SignedAngle(Vector3.right,travel,Vector3.up);
            var neutral=plantedYaw[fighter.Rig];
            float stance=side==0?neutral.x:neutral.y;
            // The bare sole and the two pointed Persian boots have a
            // forefoot offset from their lower-leg bind axes.
            if(fighter.Rig==7)stance+=side==0?-6f:5f;
            if(fighter.Rig==9)stance+=side==0?6f:-4f;
            float cue=Mathf.Clamp(Mathf.DeltaAngle(stance,loadAngle),-14,14);
            stance=side==0?Mathf.Clamp(stance,13,24):Mathf.Clamp(stance,-8,-2);
            float desired=stance+cue*.19f*Ramp(.036f,.18f,travel.x);
            bool seal=fighter.Rig==2;
            // Unload the ankle progressively on lifts and leave kicks free.
            float angle=Mathf.DeltaAngle(yaw,desired)*supportWeight;
            float lockSole=steps.weight*Ramp(.34f,.211f,heel.y)*Ramp(.1f,.48f,horizontal);
            float pitch=0;
            if(lockSole>0){
                angle=Mathf.LerpAngle(angle,Mathf.DeltaAngle(yaw,stance),lockSole);
                float incline=Mathf.Asin(Mathf.Clamp(forward.normalized.y,-1,1))*Mathf.Rad2Deg;
                pitch=(steps.Foot(side).roll-incline)*lockSole;
            }
            toe=Quaternion.AngleAxis(angle,Vector3.up)*toe;
            shoe.heading=toe;
            var lean=cap-heel;lean.y=0;
            var excess=Vector3.ProjectOnPlane(lean,toe);
            var correction=-.69f*excess-toe*Mathf.Max(0,Vector3.Dot(lean,toe)-.48f*stride);
            correction=Vector3.ClampMagnitude(correction,side==0?.079f:.052f)*supportWeight;
            float lockWeight=seal||fighter.bespoke?0:supportWeight*Ramp(.034f,.18f,guardBlend);
            // SetSupport already fixes the boot to the travelling foot mark.
            // A second guard clamp at the heel drags the shin away from it.
            if(!FieldModel)lockWeight*=1-travelling*standing*(1-steps.weight);
            var newHeel=heel;
            newHeel.x=Mathf.Clamp(heel.x,side==0?-.337f:-.37f,side==1?.348f:.37f);
            newHeel.z=Mathf.Lerp(newHeel.z,side==0?-.16f:.16f,.32f);
            var shift=Vector3.ClampMagnitude(newHeel-heel,.078f)*lockWeight;
            for(int i=0;i<32;i++){
                float y=i/32f;
                if(y>hip.y)break;
                float above=Ramp(knee.y,hip.y,y);
                var bind=Vector3.Lerp(ankle,knee,Mathf.InverseLerp(ankle.y,knee.y,y));
                bind=Vector3.Lerp(bind,hip,Mathf.InverseLerp(knee.y,hip.y,y));
                bind.y=0;
                ref var m=ref rows[start+i];
                var center=m.MultiplyPoint3x4(bind);
                float boot=Ramp(ankle.y+.225f,ankle.y,y);
                float hinge=Ramp(ankle.y+.02f,knee.y,y)*(1-above);
                var q=Quaternion.AngleAxis(angle*boot,Vector3.up);
                if(lockSole>0)q=Quaternion.AngleAxis(pitch*boot,Vector3.Cross(toe,Vector3.up))*q;
                center=heel+q*(center-heel);
                Vector3 u=m.GetColumn(0),v=m.GetColumn(2);
                // Preserve the broad patella and the smaller transition at
                // the Achilles tendon when the shin pitches over the foot.
                float pad=Ramp(.151f,.018f,Mathf.Abs(y-knee.y));
                float shape=fighter.Rig==2?.163f:.098f;
                m.SetColumn(0,q*u*(1+.027f*pad));
                m.SetColumn(2,q*v*(1+shape*pad+.026f*hinge));
                if(seal){
                    // Reduce the split stance under load. Unwind the rear heel
                    // about the ankle as the weight comes onto the whole sole.
                    float load=Ramp(.225f,.142f,heel.y)*Ramp(.32f,.12f,y);
                    var step=new Vector3(side==0?.062f:-.027f,0,side==0?.02f:-.012f);
                    center+=step*supportWeight*Ramp(.71f,.13f,y);
                    var flat=heel+step*supportWeight+Vector3.up*((y-ankle.y)*.94f);
                    center.y=Mathf.Lerp(center.y,flat.y,.91f*load);
                    for(int col=0;col<3;col+=2){
                        Vector3 a=m.GetColumn(col);
                        var b=Vector3.ProjectOnPlane(a,Vector3.up).normalized*a.magnitude;
                        m.SetColumn(col,Vector3.Lerp(a,b,load*.95f));
                    }
                }
                if(engaged){
                    float width=(side==0?-1:1)*(style.width-14)*.001f;
                    center.x+=width*Ramp(.88f,.12f,y);
                    center.z+=.00068f*style.yaw*(side==0?1:-1)*Ramp(.8f,.18f,y);
                }
                // Recenter the ankle and carry the change through the entire shin.
                center+=shift*Ramp(hip.y,ankle.y,y);
                var offset=center+correction*hinge-m.MultiplyVector(bind);
                m.SetColumn(3,new Vector4(offset.x,offset.y,offset.z,1));
            }
            hingeKnee[side]=Ring(knee);hingeAnkle[side]=Ring(ankle);
        }
        // The upper and lower arm meet on a circle about the shoulder-to-grip
        // axis. Slide the elbow around that circle toward the continuous path.
        // Both endpoints and both lengths stay fixed. Carry the sleeve with it.
        void GuideSleeve(int side,ref Vector3 elbow,ref Vector3 upper,ref Vector3 lower){
            float start=Mathf.Abs(bindPoints[side==0?12:6].x-bindPoints[side==0?13:7].x);
            float end=foreLength[side]-.006f;
            if(start<.07f||end<.07f)return;
            var basePoint=elbow-upper*start;
            var wrist=elbow+lower*end;
            var axis=(wrist-basePoint).normalized;
            var a=Vector3.ProjectOnPlane(elbow-basePoint,axis);
            var b=Vector3.ProjectOnPlane(sweepElbow[side]-basePoint,axis);
            if(a.sqrMagnitude<.0009f||b.sqrMagnitude<.0009f)return;
            float radians=Mathf.Atan2(Vector3.Dot(axis,Vector3.Cross(a,b)),Vector3.Dot(a,b));
            float amount=sweepMix*.84f*Ramp(.03f,.085f,a.magnitude);
            float limit=Mathf.Min(.38f,.045f/a.magnitude);
            var turn=Quaternion.AngleAxis(limit*(float)Math.Tanh(radians*amount/limit)*Mathf.Rad2Deg,axis);
            elbow+=turn*a-a;
            var u=(elbow-basePoint)/start;
            var v=(wrist-elbow)/end;
            var from=Quaternion.FromToRotation(upper,u);
            var to=Quaternion.FromToRotation(lower,v);
            for(int j=0;j<=8;j++)rows[j]=Matrix4x4.Rotate(Quaternion.Slerp(from,to,j*.125f))*rows[j];
            upper=u;lower=v;
        }
        // Linear interpolation of rotating ring matrices can pinch a sleeve
        // even when both authored cross sections have the same radius.
        // Restore only part of that lost length; never amplify a collapsed
        // ring without bound, and preserve the sampled endpoint sizes.
        static Vector3 SleeveRadius(Vector3 a,Vector3 b,float t){
            var radial=Vector3.LerpUnclamped(a,b,t);
            float expected=Mathf.LerpUnclamped(a.magnitude,b.magnitude,t);
            float gain=Mathf.Clamp(expected/Mathf.Max(.00001f,radial.magnitude),1,1.18f);
            return radial*gain;
        }
        // For an exceptional twist between sleeve rings the radial vectors
        // can nearly cancel. Recover both radial position and shading from
        // a consistent local frame, not by amplifying a near-zero direction.
        // The normal bounded radius path remains untouched for ordinary bends.
        static void RecoverSleeveTwist(Matrix4x4 first,Matrix4x4 last,float t,Vector3 local,
            ref Vector3 radial,ref Matrix4x4 rotation){
            if(t<=0||t>=1)return;
            var a=first.MultiplyVector(local);var b=last.MultiplyVector(local);
            float expected=Mathf.LerpUnclamped(a.magnitude,b.magnitude,t);
            if(expected<.00001f||radial.magnitude>.55f*expected)return;
            var ax=(Vector3)first.GetColumn(0);var ay=(Vector3)first.GetColumn(1);var az=(Vector3)first.GetColumn(2);
            var bx=(Vector3)last.GetColumn(0);var by=(Vector3)last.GetColumn(1);var bz=(Vector3)last.GetColumn(2);
            float v0=FrameVolume(ax,ay,az),v1=FrameVolume(bx,by,bz);
            if(v0*v1<=0||Mathf.Abs(v0)<.45f||Mathf.Abs(v1)<.45f)return;
            var start=Orientation(first,Quaternion.identity);var end=Orientation(last,start);
            var q=Quaternion.SlerpUnclamped(start,end,t);
            var from=q*Quaternion.Inverse(start);var to=q*Quaternion.Inverse(end);
            var restored=rotation;
            restored.SetColumn(0,Vector3.LerpUnclamped(from*ax,to*bx,t));
            restored.SetColumn(1,Vector3.LerpUnclamped(from*ay,to*by,t));
            restored.SetColumn(2,Vector3.LerpUnclamped(from*az,to*bz,t));
            var candidate=restored.MultiplyVector(local);
            float v=FrameVolume(restored.GetColumn(0),restored.GetColumn(1),restored.GetColumn(2));
            if(v*v0<=0||Mathf.Abs(v)<.15f||candidate.magnitude<.55f*expected||candidate.magnitude>1.01f*expected)return;
            radial=candidate;rotation=restored;
        }
        // For a shared local radius r, dot(Ar,Br) is nonnegative if the
        // symmetric part of A^T B is positive definite. A conservative
        // diagonal-dominance test certifies this once per ring pair.
        // Then |lerp(Ar,Br,t)| >= lerp(|Ar|,|Br|,t)/sqrt(2) on [0,1],
        // safely above the .55 threshold even before the bounded gain.
        // All uncertified pairs still take the original per-vertex test.
        static bool CanCancel(in Matrix4x4 a,in Matrix4x4 b){
            var ax=new Vector3(a.m00,a.m10,a.m20);var bx=new Vector3(b.m00,b.m10,b.m20);
            var ay=new Vector3(a.m01,a.m11,a.m21);var by=new Vector3(b.m01,b.m11,b.m21);
            var az=new Vector3(a.m02,a.m12,a.m22);var bz=new Vector3(b.m02,b.m12,b.m22);
            float xy=Mathf.Abs(Vector3.Dot(ax,by)+Vector3.Dot(ay,bx));
            float xz=Mathf.Abs(Vector3.Dot(ax,bz)+Vector3.Dot(az,bx));
            float yz=Mathf.Abs(Vector3.Dot(ay,bz)+Vector3.Dot(az,by));
            return !(2*Vector3.Dot(ax,bx)>xy+xz+.001f && 2*Vector3.Dot(ay,by)>xy+yz+.001f &&
                2*Vector3.Dot(az,bz)>xz+yz+.001f);
        }
        void ShapeLimbs(){
            int k=sectionOffset;
            for(int j=0;j<66;j++,k+=12)rows[j]=Matrix(k);
            if(bindPoints!=null&&!sourcePose){AlignBoot(0);AlignBoot(1);}
            CacheBootRows();
            float flex=frame[k],rise=frame[k+1];
            Vector3 origin=pose[0].MultiplyPoint3x4(pivot),direction=V(k+2)-origin;
            k+=5;
            // Keep the .003f addition next to the division. Storing their sum
            // separately introduces a small rounding difference on Mono.
            float span2=direction.sqrMagnitude;
            float slideLimit=fighter.Rig==19?.33f:.212f;
            for(int index=0;index<legs.Length;index++){
                ref readonly var l=ref legs[index];
                int i=l.i,j=l.row+(l.side>=1?33:0);
                if(proxyPose&&!bootSamples[i])continue;
                var m=rows[j];
                MixSection(ref m,rows[j+1],l.frac);
                if(l.side>0&&l.side<1){
                    var other=rows[j+33];
                    MixSection(ref other,rows[j+34],l.frac);
                    MixSection(ref m,other,l.side);
                }
                var p=rest[i];p.y=0;
                Vector3 goal=m.MultiplyPoint3x4(p);
                if(!sourcePose){
                    // Restore the fitted contour in the animated ring frame.
                    // Suppress it on fabric that bridges the two thighs.
                    var delta=dressed[i]-rest[i];
                    if(delta.sqrMagnitude>0)goal+=m.MultiplyVector(delta)*(1-Mathf.Max(l.cloth,l.cape));
                }
                if(l.fall>0||l.loose>0){
                    var hang=pose[0].MultiplyPoint3x4(rest[i]+Vector3.forward*(.059f*l.cape));
                    var forward=new Vector3(m.m02,m.m12,m.m22);
                    goal=goal*(1-l.loose-l.fall)+points[i]*l.loose+hang*l.fall-forward*(l.bias*flex);
                }
                points[i]=Vector3.LerpUnclamped(points[i],goal,l.weight);
                normals[i]=Vector3.LerpUnclamped(normals[i],m.MultiplyVector(normal[i]),l.normal);
                if(l.gather*rise>0){
                    float travel=Vector3.Dot(points[i]-origin,direction)/(.003f+span2);
                    float pull=l.gather*rise*Ramp(.023f,.68f,travel);
                    float slide=pull*Mathf.Min(slideLimit,.53f*(travel-.023f));
                    points[i]+=Vector3.up*(.036f*pull)-direction*slide;
                }
            }
            WristError=0;
            int armIndex=0;
            foreach(var arm in sleeves){
                for(int j=0;j<9;j++,k+=12)rows[j]=Matrix(k);
                Vector3 elbow=V(k),u=V(k+3),v=V(k+6),upper=u*frame[k+9],lower=v*frame[k+10];
                flex=frame[k+11];k+=12;
                if(fighter.Rig==2&&clip==7&&!sourcePose){
                    FitCarbineArm(armIndex,ref elbow,ref upper,ref lower);
                    u=upper.normalized;v=lower.normalized;
                }
                else if(sweepMix>0&&bindPoints!=null&&!sourcePose){
                    GuideSleeve(armIndex,ref elbow,ref upper,ref lower);
                    u=upper.normalized;v=lower.normalized;
                }
                upperLine[armIndex]=upper;cuffAxis[armIndex]=lower;cuffStart[armIndex]=elbow;
                cuffFace[armIndex]=rows[8].MultiplyVector(Vector3.up);
                armIndex++;
                if(proxyPose)continue;
                int twist=0;
                for(int j=0;j<8;j++)if(CanCancel(rows[j],rows[j+1]))twist|=1<<j;
                float bend=Ramp(.98f,.12f,Vector3.Dot(u,v));
                var inward=(v-u).normalized;
                for(int index=0;index<arm.Length;index++){
                    ref readonly var a=ref arm[index];
                    var rotation=rows[a.row];
                    MixSection(ref rotation,rows[a.row+1],a.frac);
                    Vector3 center=elbow+(a.s<0?upper:lower)*a.s+(v-u)*a.curve;
                    var radial=SleeveRadius(rows[a.row].MultiplyVector(a.radial),rows[a.row+1].MultiplyVector(a.radial),a.frac);
                    if((twist & (1<<a.row))!=0)
                        RecoverSleeveTwist(rows[a.row],rows[a.row+1],a.frac,a.radial,ref radial,ref rotation);
                    if(!sourcePose&&Mathf.Abs(a.s)<.093f&&radial.sqrMagnitude>.00001f){
                        // Blending two section bases can flatten the outside of a
                        // bent elbow. Restore girth on the extensor side and form
                        // the inner crease toward the elbow's flexion plane.
                        float fold=Ramp(.093f,.018f,Mathf.Abs(a.s));
                        var axis=radial.normalized;
                        float inside=Vector3.Dot(axis,inward);
                        float contour=1+bend*fold*(.052f-.103f*inside);
                        float size=Mathf.Lerp(radial.magnitude,a.radial.magnitude,.82f*fold);
                        radial=axis*size*contour;
                    }
                    Vector3 goal=center+radial*(1+a.swell*flex);
                    points[a.i]=Vector3.LerpUnclamped(points[a.i],goal,a.weight);
                    normals[a.i]=Vector3.LerpUnclamped(normals[a.i],rotation.MultiplyVector(a.normal),a.weight);
                }
            }
        }
    }
}
