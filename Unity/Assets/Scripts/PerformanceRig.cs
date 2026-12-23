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
        void BindCenters(){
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
            var rotation=Quaternion.SlerpUnclamped(start,end,mix);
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
            using(var r=DesktopAssets.Reader("Performance"+fighter.id,true)){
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
                    if(k==1)WalkMetres=stride/1970000f;
                    if(span<1||span>1000)throw new InvalidDataException("Performance length");
                    var a=tracks[k]=new short[width*(span+1)];
                    Buffer.BlockCopy(r.ReadBytes(a.Length*2),0,a,0,a.Length*2);
                    for(int i=width;i<a.Length;i++)a[i]=unchecked((short)(a[i]+a[i-width]));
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
        Vector3 RecordedEye(short[] data,int tick,int span){
            int n=Mathf.Clamp(tick,0,span)*frame.Length+jointMap[headIndex];
            float x=eyePoint.x,y=eyePoint.y,z=-eyePoint.z;
            return new Vector3(
                data[n]*x+data[n+3]*y+data[n+6]*z+data[n+9],
                data[n+1]*x+data[n+4]*y+data[n+7]*z+data[n+10],
                -(data[n+2]*x+data[n+5]*y+data[n+8]*z+data[n+11]))/8192;
        }
        float linkAge;
        void Sample(int next,float phase,float dt){
            int k=next+(capture?0:Tracks);
            // A repeated key can restart a move without changing its clip number.
            bool restart=(next>=4&&next<=8||next==12||next==13)&&phase+.04f<lastPhase;
            lastPhase=phase;
            if(k!=lastTrack||restart){
                progress=lastTrack<0?1:0;
                Array.Copy(pose,fromBone,bones);
                Array.Copy(frame,previous,frame.Length);
                Array.Copy(gripRotation,fromGrip,4);
                Array.Copy(rate,outgoing,frame.Length);
                // Recovery releases more slowly than a parry or an interruption.
                // Keep the transition shorter than the shortest attack startup.
                blendDuration=next==9?.062f:next==2?.072f:next==10?.068f:
                    next==0||next==14?.173f:next==1?.118f:next==3||next==11?.102f:
                    next==4?.070f:next==5?.087f:next==6||next==8?.094f:.082f;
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
            int span=spans[k],width=frame.Length;
            float cursor=Mathf.Clamp01(phase)*span;
            // A follow-up inherits the preceding extension. Skip the return
            // to guard and rejoin the strike with unit speed at contact.
            if(linked){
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
            bool loop=next<3||next==14;
            int b=tick*width,c=b+width;
            int a=tick==0?(loop?(span-1)*width:0):b-width;
            int d=tick==span-1?(loop?width:c):c+width;
            var data=tracks[k];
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
            }
            capturedOffset=Vector3.zero;
            if(engaged&&capture&&(next>=4&&next<=8||next==12||next==13)){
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
                if(progress<1)rotation=Quaternion.SlerpUnclamped(fromGrip[i],rotation,mix);
                gripRotation[i]=rotation;
                pose[bones+i]=Matrix4x4.TRS(m.GetColumn(3),rotation,Vector3.one);
            }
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
            }
            int id=fighter.id;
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
        static Matrix4x4 Blend(Matrix4x4 a,Matrix4x4 b,float t){
            a.m00+=(b.m00-a.m00)*t;a.m01+=(b.m01-a.m01)*t;a.m02+=(b.m02-a.m02)*t;a.m03+=(b.m03-a.m03)*t;
            a.m10+=(b.m10-a.m10)*t;a.m11+=(b.m11-a.m11)*t;a.m12+=(b.m12-a.m12)*t;a.m13+=(b.m13-a.m13)*t;
            a.m20+=(b.m20-a.m20)*t;a.m21+=(b.m21-a.m21)*t;a.m22+=(b.m22-a.m22)*t;a.m23+=(b.m23-a.m23)*t;
            return a;
        }
        // Solve in the same pre-torso coordinates as the authored sleeve.
        // Both gloved palms are attached rigidly to the actual weapon socket.
        void SeatCarbine(){
            if(fighter.id!=2)return;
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
        void AlignBoot(int side){
            int index=side==0?15:9;
            Vector3 hip=bindPoints[index],knee=bindPoints[index+1],ankle=bindPoints[index+2];
            knee.y=Mathf.Clamp(knee.y,.44f,.57f);
            ankle.y=Mathf.Clamp(ankle.y,.105f,.147f);
            if(fighter.id==2){knee.y=.478f;knee.z=.051f;}
            int start=side*33;
            Vector3 Ring(Vector3 p){
                var t=p.y*32;
                int i=Mathf.Min(31,(int)t);p.y=0;
                return Blend(rows[start+i],rows[start+i+1],t-i).MultiplyPoint3x4(p);
            }
            var heel=Ring(ankle);var cap=Ring(knee);
            float supportWeight=Ramp(.275f,.153f,heel.y);
            float stride=knee.y-ankle.y;
            float angle=side==0?1:-1;
            float open=side==0?(fighter.id==2?14:8):3;
            var forward=rows[start].MultiplyVector(Vector3.back);
            var toe=forward;
            toe.y=0;
            // A near-vertical boot has no reliable horizontal heading. Fade
            // the stance-alignment correction before normalization can turn a
            // tiny projected vector into a full-strength sideways tilt.
            float horizontal=toe.sqrMagnitude/Mathf.Max(1e-8f,forward.sqrMagnitude);
            supportWeight*=Ramp(.015f,.18f,horizontal);
            toe.Normalize();
            // The stance correction assumes a forward-facing boot. An
            // inward/backwards authored heading is not a safe orientation
            // reference; fade the correction instead of pulling the shin
            // further across the knee plane. The captured foot itself is
            // deliberately left unchanged by this confidence guard.
            supportWeight*=Ramp(-.05f,.35f,Vector3.Dot(toe,Vector3.right));
            toe=Quaternion.AngleAxis(angle*open*supportWeight,Vector3.up)*toe;
            var lean=cap-heel;lean.y=0;
            var excess=Vector3.ProjectOnPlane(lean,toe);
            var correction=-.46f*excess-toe*Mathf.Max(0,Vector3.Dot(lean,toe)-.52f*stride);
            correction=Vector3.ClampMagnitude(correction,side==0?.059f:.039f)*supportWeight;
            for(int i=0;i<32;i++){
                float y=i/32f;
                if(y>hip.y)break;
                float above=Ramp(knee.y,hip.y,y);
                var bind=Vector3.Lerp(ankle,knee,Mathf.InverseLerp(ankle.y,knee.y,y));
                bind=Vector3.Lerp(bind,hip,Mathf.InverseLerp(knee.y,hip.y,y));
                bind.y=0;
                ref var m=ref rows[start+i];
                var center=m.MultiplyPoint3x4(bind);
                float boot=Ramp(ankle.y+.23f,ankle.y-.02f,y);
                float hinge=Ramp(ankle.y+.02f,knee.y,y)*(1-above);
                var q=Quaternion.AngleAxis(angle*open*supportWeight*boot,Vector3.up);
                Vector3 u=m.GetColumn(0),v=m.GetColumn(2);
                // Preserve the broad patella and the smaller transition at
                // the Achilles tendon when the shin pitches over the foot.
                float pad=Ramp(.151f,.018f,Mathf.Abs(y-knee.y));
                float shape=fighter.id==2?.163f:.098f;
                m.SetColumn(0,q*u*(1+.027f*pad));
                m.SetColumn(2,q*v*(1+shape*pad+.026f*hinge));
                var offset=center+correction*hinge-m.MultiplyVector(bind);
                m.SetColumn(3,new Vector4(offset.x,offset.y,offset.z,1));
            }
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
        void ShapeLimbs(){
            int k=sectionOffset;
            for(int j=0;j<66;j++,k+=12)rows[j]=Matrix(k);
            if(bindPoints!=null&&!sourcePose){AlignBoot(0);AlignBoot(1);}
            float flex=frame[k],rise=frame[k+1];
            Vector3 origin=pose[0].MultiplyPoint3x4(pivot),direction=V(k+2)-origin;
            k+=5;
            foreach(var l in legs){
                int i=l.i,j=l.row+(l.side>=1?33:0);
                var m=Blend(rows[j],rows[j+1],l.frac);
                if(l.side>0&&l.side<1)m=Blend(m,Blend(rows[j+33],rows[j+34],l.frac),l.side);
                var p=rest[i];p.y=0;
                Vector3 goal=m.MultiplyPoint3x4(p);
                if(l.fall>0||l.loose>0){
                    var hang=pose[0].MultiplyPoint3x4(rest[i]+Vector3.forward*(.059f*l.cape));
                    goal=goal*(1-l.loose-l.fall)+points[i]*l.loose+hang*l.fall-(Vector3)m.GetColumn(2)*(l.bias*flex);
                }
                points[i]=Vector3.LerpUnclamped(points[i],goal,l.weight);
                normals[i]=Vector3.LerpUnclamped(normals[i],m.MultiplyVector(normal[i]),l.normal);
                if(l.gather*rise>0){
                    float travel=Vector3.Dot(points[i]-origin,direction)/(.003f+direction.sqrMagnitude);
                    float pull=l.gather*rise*Ramp(.023f,.68f,travel);
                    float slide=pull*Mathf.Min(fighter.id==19?.33f:.212f,.53f*(travel-.023f));
                    points[i]+=Vector3.up*(.036f*pull)-direction*slide;
                }
            }
            WristError=0;
            int armIndex=0;
            foreach(var arm in sleeves){
                for(int j=0;j<9;j++,k+=12)rows[j]=Matrix(k);
                Vector3 elbow=V(k),u=V(k+3),v=V(k+6),upper=u*frame[k+9],lower=v*frame[k+10];
                flex=frame[k+11];k+=12;
                if(fighter.id==2&&!sourcePose){
                    FitCarbineArm(armIndex++,ref elbow,ref upper,ref lower);
                    u=upper.normalized;v=lower.normalized;
                }
                foreach(var a in arm){
                    var rotation=Blend(rows[a.row],rows[a.row+1],a.frac);
                    Vector3 center=elbow+(a.s<0?upper:lower)*a.s+(v-u)*a.curve;
                    var radial=SleeveRadius(rows[a.row].MultiplyVector(a.radial),rows[a.row+1].MultiplyVector(a.radial),a.frac);
                    RecoverSleeveTwist(rows[a.row],rows[a.row+1],a.frac,a.radial,ref radial,ref rotation);
                    Vector3 goal=center+radial*(1+a.swell*flex);
                    points[a.i]=Vector3.LerpUnclamped(points[a.i],goal,a.weight);
                    normals[a.i]=Vector3.LerpUnclamped(normals[a.i],rotation.MultiplyVector(a.normal),a.weight);
                }
            }
        }
    }
}
