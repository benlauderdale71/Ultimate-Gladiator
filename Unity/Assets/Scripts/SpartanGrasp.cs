using UnityEngine;
using Object=UnityEngine.Object;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Each vertex keeps up to four offsets in the sculpt's joint frames.
        // The shoulder and thumb use the same continuous weighted surface.
        struct LimbBind {
            public int id;
            public float weight;
            public Vector3 offset;
        }
        struct SkinSite {
            public LimbBind a,b,c,d;
        }
        const int JointCount=27;
        readonly Matrix4x4[] jointsAtPose=new Matrix4x4[2*JointCount];
        readonly float[] restLengths=new float[JointCount];
        readonly Vector3[] digitRoots=new Vector3[5],toeRoots=new Vector3[5];
        readonly Transform[] hands=new Transform[2];
        readonly Vector3[] wristCenter=new Vector3[2],handNormal=new Vector3[2];
        readonly Vector3[] filteredElbow=new Vector3[2];
        readonly Vector3[] elbowPlane=new Vector3[2],palmAxis=new Vector3[2];
        readonly float[] contactError=new float[2],fingertipGap=new float[10];
        SkinSite[] sites;
        FittedTangents anatomyFrame;
        Color32[] localShade;
        int[] stitch;
        Vector3 footBounds;
        Texture2D athleteSkin;

        void CreateGrasps(){
            for(int i=0;i<2;i++){
                hands[i]=new GameObject(i==0?"Dory grip":"Antilabe grip").transform;
                hands[i].SetParent(suitRoot,false);
            }
            using(var r=DesktopAssets.Reader("Athlete")){
                if(r.ReadUInt32()!=0x414e5431)throw new System.IO.InvalidDataException("Limb rig");
                int n=r.ReadInt32(),indexCount=r.ReadInt32(),pairs=r.ReadInt32();
                Vector3 Read3()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                LimbBind ReadBind()=>new LimbBind{id=r.ReadInt32(),weight=r.ReadSingle(),offset=Read3()};
                for(int j=0;j<JointCount;j++)restLengths[j]=r.ReadSingle();
                for(int j=0;j<5;j++){digitRoots[j]=Read3();toeRoots[j]=Read3();}
                footBounds=Read3();
                sites=new SkinSite[n];localShade=new Color32[n*2];stitch=new int[2*pairs];
                muscle=new Vector3[2*n];
                var surfaceChart=new Vector4[n*2];
                var uv=new Vector2[n*2];var triangles=new int[indexCount*2];
                for(int i=0;i<n;i++){
                    uv[i+n]=uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    sites[i]=new SkinSite{a=ReadBind(),b=ReadBind(),c=ReadBind(),d=ReadBind()};
                    // Keep skin detail in the artist's metric bind space
                    // so it stays attached when the elbow bends.
                    var bind=sites[i].a;
                    if(bind.id==0){
                        var p=bind.offset;
                        surfaceChart[i]=new Vector4(p.x,p.y,p.z,1);
                        surfaceChart[i+n]=new Vector4(p.x,p.y,p.z,-1);
                    }
                }
                for(int i=0;i<indexCount;i++){
                    triangles[i]=r.ReadInt32();
                    triangles[indexCount+i-i%3+2-i%3]=triangles[i]+n;
                }
                for(int i=0;i<stitch.Length;i++)stitch[i]=r.ReadInt32();
                anatomy=new Mesh{name="Hoplite articulated limbs"};anatomy.MarkDynamic();
                anatomy.vertices=muscle;anatomy.uv=uv;anatomy.SetUVs(2,surfaceChart);anatomy.SetTriangles(triangles,0,false);
                anatomyFrame=new FittedTangents(uv,triangles);
                limbNormals=new PoseNormals(2*n,triangles,1);skinNormals=limbNormals.result;
                anatomy.bounds=new Bounds(Vector3.up,Vector3.one*5);
            }
            athleteSkin=DesktopAssets.ImageMap(Resources.Load<TextAsset>("Desktop/AthleteSkin").bytes);
            fleshMaterial=new Material(Resources.Load<Shader>("AthleteSkin"));
            fleshMaterial.mainTexture=athleteSkin;BindLoom(fleshMaterial);
        }
        void ReleaseGrasps(){
            if(athleteSkin)Object.Destroy(athleteSkin);
        }
        void ResetGrasps(){
            for(int i=0;i<2;i++)filteredElbow[i]=elbowPlane[i]=handNormal[i]=Vector3.zero;
        }
        Vector3 GraspAxis(int side){
            return side==1&&gear.BracedBoard?gear.BoardContact().axis:sockets[side==0?2:3].localRotation*Vector3.up;
        }
        static Vector3 OnPlane(Vector3 v,Vector3 n,Vector3 fallback){
            var a=Vector3.ProjectOnPlane(v,n);
            if(a.sqrMagnitude<.000015f)a=Vector3.ProjectOnPlane(fallback,n);
            if(a.sqrMagnitude<.000015f)a=Vector3.Cross(n,Mathf.Abs(n.y)>.8f?Vector3.forward:Vector3.up);
            return a.normalized;
        }
        Vector3 SetElbowPlane(int side,Vector3 shoulder,Vector3 guide,Vector3 grip){
            var delta=grip-shoulder;
            float reach=Mathf.Max(.04f,delta.magnitude);
            var line=delta.normalized;
            var handle=GraspAxis(side);
            // A fixed humerus and a separate forearm remove the stretch of
            // the source sleeves. At maximum extension allow shoulder reach.
            float over=Mathf.Max(0,reach-.643f);
            float upperArm=.311f+.46f*over,elbowToGrip=.337f+.54f*over;
            float along=(reach*reach+upperArm*upperArm-elbowToGrip*elbowToGrip)/(2*reach);
            float radius=Mathf.Sqrt(Mathf.Max(.0001f,upperArm*upperArm-along*along));
            var rest=new Vector3(-.27f,-.91f,side==0?-.62f:.58f);
            if(side==0)rest=Vector3.Lerp(rest,new Vector3(-.68f,-.87f,-.57f),guardBlend);
            var restPlane=OnPlane(rest,line,Vector3.up);
            var direction=OnPlane(guide-shoulder,line,rest);
            var pole=Vector3.Lerp(direction,restPlane,Mathf.Lerp(.32f,side==0?.91f:.62f,guardBlend)).normalized;
            if(pole.sqrMagnitude<.5f)pole=restPlane;
            {
                // Move the elbow around the reach circle if the spear butt
                // would otherwise lie along the wrist. No movement of the tip.
                var rail=Vector3.ProjectOnPlane(handle,line);
                float slope=Vector3.Dot(handle,line);
                for(int i=0;i<6;i++){
                    float run=(reach-along)*slope-radius*Vector3.Dot(pole,rail);
                    // In low guard the butt passes outside the elbow. Give
                    // the triceps room to hang behind the rib cage.
                    float reachAlong=side==0?Mathf.Lerp(.106f,.172f,guardBlend):.106f;
                    float loss=run-Mathf.Clamp(run,-.091f,reachAlong);
                    var step=Vector3.ProjectOnPlane(rail,pole)*(loss*4.6f);
                    pole=(pole+Vector3.ClampMagnitude(step,.24f)).normalized;
                }
            }
            var previous=Vector3.ProjectOnPlane(elbowPlane[side],line);
            if(previous.sqrMagnitude>.012f&&skinDelta>0&&skinDelta<.1f){
                float angle=Vector3.SignedAngle(previous,pole,line);
                float rate=Mathf.Lerp(39,19,guardBlend);
                float limit=skinDelta*Mathf.Lerp(980,250,guardBlend);
                float turn=Mathf.Clamp(angle*(1-Mathf.Exp(-rate*skinDelta)),-limit,limit);
                pole=Quaternion.AngleAxis(turn,line)*previous.normalized;
            }
            elbowPlane[side]=pole;
            return shoulder+along*line+radius*pole;
        }
        // Keep inertia around the reach circle. Filtering the Cartesian
        // position alone lets both arm segments change length under load.
        Vector3 CarryElbow(int side,Vector3 shoulder,Vector3 grip,Vector3 target,Vector3 filtered){
            var axis=(grip-shoulder).normalized;
            var center=shoulder+Vector3.Dot(target-shoulder,axis)*axis;
            var radial=Vector3.ProjectOnPlane(filtered-center,axis);
            if(radial.sqrMagnitude<.000001f)return target;
            var projected=center+radial.normalized*Vector3.Distance(target,center);
            var solve=Vector3.Lerp(projected,filtered,.065f);
            if(skinDelta<=0||skinDelta>=.1f||armRoots[side].sqrMagnitude<.00001f)return solve;
            // A quick turn of the shoulder sweeps the circle forward too.
            // Take the shortest path around it before applying a speed limit.
            var last=filteredElbow[side];
            var swing=Vector3.ProjectOnPlane(last-center,axis);
            float speed=Vector3.Distance(solve,last)/skinDelta;
            if(speed<4.98f||last.sqrMagnitude<.0001f||swing.sqrMagnitude<.00001f)return solve;
            var near=center+swing.normalized*Vector3.Distance(projected,center);
            var targetArc=Vector3.Slerp(solve-center,near-center,.55f*Ramp(4.98f,7.8f,speed));
            var destination=center+targetArc;
            var move=destination-last;
            float rate=move.magnitude/skinDelta;
            if(rate<=5.7f)return destination;
            float eased=5.7f+1.32f*(1-Mathf.Exp((5.7f-rate)/1.32f));
            var extra=move*(1-eased/rate);
            return destination-extra/Mathf.Sqrt(1+extra.sqrMagnitude/(.014f*.014f));
        }
        static Quaternion AimBone(Vector3 axis,Vector3 reference){
            return Quaternion.LookRotation(axis,OnPlane(reference,axis.normalized,Vector3.up));
        }
        void PoseBone(int side,int bone,Vector3 a,Vector3 b,Vector3 up,float size){
            var span=b-a;
            jointsAtPose[side*JointCount+bone]=Matrix4x4.TRS(a,AimBone(span,up),
                new Vector3(side==0?size:-size,size,span.magnitude/restLengths[bone]));
        }
        static readonly Vector3[] curled={
            new Vector3(-.018f,.043f,-.034f),new Vector3(-.032f,.035f,.005f),new Vector3(-.035f,.010f,.022f),
            new Vector3(.011f,.034f,.028f),new Vector3(-.014f,.032f,.026f),new Vector3(-.025f,.031f,-.005f),
            new Vector3(.009f,.010f,.030f),new Vector3(-.018f,.010f,.023f),new Vector3(-.026f,.009f,-.008f),
            new Vector3(.013f,-.012f,.027f),new Vector3(-.012f,-.012f,.026f),new Vector3(-.026f,-.013f,-.008f),
            new Vector3(.021f,-.032f,.018f),new Vector3(.003f,-.032f,.026f),new Vector3(-.024f,-.032f,.003f)
        };
        Vector3 SeatGrasp(int side,ref Vector3 elbow,Vector3 center){
            // Feedback must use the elbow that actually reached the screen.
            // The raw pole can run far ahead of the damped forearm and snap
            // across the reach circle as the throw changes direction.
            var reach=(center-armRoots[side]).normalized;
            var visible=Vector3.ProjectOnPlane(elbow-armRoots[side],reach);
            if(visible.sqrMagnitude>.0004f)elbowPlane[side]=visible.normalized;
            if(side==1&&gear.BracedBoard)gear.AlignBoard(center,elbow);
            var handle=GraspAxis(side).normalized;
            var toward=(center-elbow).normalized;
            if(side==0&&HeroOn){
                // Carry the spear around the outside of the vambrace during
                // the rising turn. Rotate about the grasp, keeping its timing.
                var socket=sockets[2];
                var q=socket.localRotation;
                if(clip==3){
                    // Carry the butt out of the elbow plane before lift-off
                    // instead of changing direction at the closest approach.
                    float carry=.244f*Ramp(0,.143f,jumpPhase)*Ramp(.64f,.25f,jumpPhase);
                    var raised=(handle+Vector3.forward*carry).normalized;
                    q=Quaternion.FromToRotation(handle,raised)*q;
                    handle=raised;
                }
                if(clip==12){
                    float beat=lastPhase*Ticks(clip);
                    float arc=Bell((beat-8.45f)/5.6f)*Ramp(0,4,beat)*Ramp(19,14,beat);
                    q=Quaternion.AngleAxis(-24*arc,Vector3.up)*Quaternion.AngleAxis(16*arc,Vector3.forward)*q;
                    handle=q*Vector3.up;
                }
                // Reserve a cone around the forearm for the shaft and the
                // raised bronze lips. Only active on near-axial extensions.
                var clearance=Vector3.ProjectOnPlane(toward,handle);
                float offset=.198f*Ramp(.55f,.13f,clearance.magnitude);
                if(offset>0){
                    var push=OnPlane(toward,handle,handNormal[side]);
                    var corrected=(handle-push*offset*Mathf.Sign(Vector3.Dot(toward,handle))).normalized;
                    q=Quaternion.FromToRotation(handle,corrected)*q;
                    handle=corrected;
                }
                socket.localRotation=q;
                handle=GraspAxis(side).normalized;
            }
            var radial=OnPlane(toward,handle,side==0?Vector3.back:Vector3.right);
            var prior=Vector3.ProjectOnPlane(handNormal[side],handle);
            if(prior.sqrMagnitude>.01f&&skinDelta>0&&skinDelta<.1f){
                float turn=Vector3.SignedAngle(prior,radial,handle);
                float speed=Mathf.Lerp(1440,500,guardBlend)*skinDelta;
                radial=Quaternion.AngleAxis(Mathf.Clamp(turn,-speed,speed),handle)*prior.normalized;
            }
            var grip=Quaternion.LookRotation(radial,handle);
            var dorsal=grip*Vector3.right*(side==0?1:-1);
            // A pole lies against the palm, offset from the hand's centreline.
            // Allow the metacarpals to incline while the knuckles wrap diagonally.
            float incline=Mathf.Clamp(Vector3.Dot(toward,handle),-.27f,.36f);
            var axis=(radial*Mathf.Sqrt(1-incline*incline)+handle*incline).normalized;
            // At extension the rear of the shaft runs beside the forearm.
            // Let the fingers spiral around the shaft with the palm instead
            // of levering the palm backwards against a fixed row of knuckles.
            float alignment=Vector3.Dot(axis,toward);
            float slide=Ramp(.984f,.84f,alignment);
            axis=Vector3.RotateTowards(toward,axis,Mathf.Lerp(.128f,.061f,guardBlend),0f).normalized;
            axis=(axis+(.065f-.090f*slide)*dorsal).normalized;
            var knuckle=center+dorsal*(.033f+.003f*slide)+handle*.007f+radial*.006f;
            // Use the actual knuckle line after the grip offset, especially
            // on the shield, where a virtual palm centre adds false bend.
            axis=Vector3.Slerp(axis,(knuckle-elbow).normalized,.39f).normalized;
            var wrist=knuckle-axis*.104f;
            wristCenter[side]=wrist;palmAxis[side]=axis;
            var shoulder=armRoots[side];
            // Resolve the elbow against the actual wrist after pronation.
            // Project the length error onto the upper-arm tangent plane,
            // allowing the shoulder to protract at full extension.
            var arm=(elbow-shoulder).normalized;
            var fore=(elbow-wrist).normalized;
            var move=Vector3.ProjectOnPlane(fore,arm);
            float error=Vector3.Distance(elbow,wrist)-.25f;
            var correction=(move+.16f*fore)*(-error/(move.sqrMagnitude+.22f));
            elbow+=Vector3.ClampMagnitude(correction,.017f);
            // Residual radial error remains when the tangent correction is
            // clamped near extension. Share it between elbow and shoulder.
            var span=elbow-wrist;
            elbow-=span.normalized*Mathf.Clamp(.68f*(span.magnitude-.25f),-.004f,.004f);
            if(side==1&&gear.BracedBoard){
                gear.FitBand(center,wrist,elbow);
                handle=GraspAxis(side).normalized;
                // Seating the forearm band rotates the board about the fist.
                // Rebuild the finger frame around the final handle, preserving
                // the fixed wrist and the damped palm direction in its plane.
                radial=OnPlane(radial,handle,toward);
                grip=Quaternion.LookRotation(radial,handle);
                dorsal=grip*Vector3.left;
            }
            handNormal[side]=radial;
            hands[side].SetLocalPositionAndRotation(center,grip);
            var slip=Vector3.Dot(elbow-shoulder,arm)-Vector3.Distance(filteredElbow[side],shoulder);
            shoulder+=arm*Mathf.Clamp(slip,-.012f,.012f);
            armRoots[side]=shoulder;
            var upper=elbow-shoulder;var lower=wrist-elbow;
            var crease=OnPlane(lower,upper.normalized,handle);
            var inside=OnPlane(-upper,lower.normalized,handle);
            PoseBone(side,0,shoulder,elbow,crease,1.18f);
            PoseBone(side,1,elbow,wrist,inside,1.09f);
            var palmUp=Quaternion.FromToRotation(radial,axis)*handle;
            PoseBone(side,2,elbow,wrist,palmUp,1.08f);
            PoseBone(side,3,wrist,knuckle,palmUp,side==0?1.145f:1.094f);
            var hand=jointsAtPose[side*JointCount+3];
            float open=side==0?gear.OpenGrip:0;
            for(int digit=0;digit<5;digit++){
                var joint=hand.MultiplyPoint3x4(digitRoots[digit]);
                var spread=digit==0?(-dorsal*.72f+handle*.71f+radial*.43f).normalized:
                    (axis+handle*(.14f*(2.6f-digit))-.13f*dorsal).normalized;
                float roll=digit==0?-.32f*slide:Mathf.Clamp(Vector3.Dot(joint-knuckle,radial)*21,-.89f,.89f)*slide;
                float cs=Mathf.Cos(roll),sn=Mathf.Sin(roll);
                var start=joint;
                for(int j=0;j<3;j++){
                    int slot=digit*3+j;
                    var goal=curled[slot];
                    goal.y*=side==0?1.16f:1.125f;
                    float graspRadius=side==0?1.018f:.962f;
                    goal.x*=graspRadius;goal.z*=graspRadius;
                    var target=center+dorsal*(cs*goal.x-sn*goal.z)+handle*goal.y+radial*(cs*goal.z+sn*goal.x);
                    // Each phalanx rotates independently at release. Preserve
                    // the previous joint as its pivot throughout the opening.
                    var vector=target-start;
                    var launch=(spread-dorsal*(.094f*j)).normalized;
                    var end=joint+Vector3.Slerp(vector.normalized,launch,open)*
                        Mathf.Lerp(vector.magnitude,restLengths[4+slot]*.984f,open);
                    var reference=Vector3.Slerp(handle,palmUp,open);
                    if(digit==0){
                        // Oppose the thumb: the pad bears on the index,
                        // the nail rotates out across the shaft.
                        var nail=(radial-.36f*dorsal+.18f*handle).normalized;
                        var opposition=Vector3.Cross(nail,(end-joint).normalized)*(side==0?1:-1);
                        reference=Vector3.Slerp(radial+handle*.42f,opposition,(.37f+.30f*j)*(1-open));
                    }
                    PoseBone(side,4+slot,joint,end,reference,digit==0?1.19f:1.142f);
                    start=target;joint=end;
                }
            }
            return wrist;
        }
        readonly Vector3[] articulatedAnkle=new Vector3[2];
        void SeatFoot(int side,Vector3 heel,Vector3 forward,Vector3 up,float length,float bed){
            var ankle=articulatedAnkle[side]=heel+up*(.074f+bed)+forward*(.231f*length);
            var hip=legRoots[side];var knee=knees[side];
            var line=Vector3.Slerp(forward,Vector3.right,.27f);
            PoseBone(side,19,hip,knee,line,.91f);
            PoseBone(side,20,knee,ankle,line,.91f);
            float depth=length*.888f/(footBounds.z-footBounds.y);
            var pivot=heel+up*(.006f+bed-footBounds.x*.95f)+forward*(length*.003f-footBounds.y*depth);
            var foot=Matrix4x4.TRS(pivot,Quaternion.LookRotation(forward,up),new Vector3(side==0?.951f:-.951f,.95f,depth));
            int offset=side*JointCount;
            jointsAtPose[offset+21]=foot;
            var lift=Matrix4x4.Rotate(Quaternion.AngleAxis(-Mathf.Clamp(support[side].flex*60,-11,25),Vector3.right));
            for(int i=0;i<5;i++){
                var hinge=toeRoots[i];
                jointsAtPose[offset+22+i]=foot*Matrix4x4.Translate(hinge)*lift*Matrix4x4.Translate(-hinge);
            }
        }
        // Profile each thigh from the posed skin, tapering towards the knee.
        // Reuse this envelope for both the skirt and its separate strips.
        readonly float[] thighEnvelope=new float[18];
        float LegClearance(int side,float t){
            float u=t*8;int start=Mathf.Min(7,Mathf.FloorToInt(u));
            int k=side*9+start;
            return Mathf.Lerp(thighEnvelope[k],thighEnvelope[k+1],u-start);
        }
        void MeasureThigh(int side){
            int start=9*side;
            for(int j=0;j<9;j++)thighEnvelope[start+j]=0;
            var hip=legRoots[side];var segment=knees[side]-hip;
            float q=Mathf.Max(.001f,segment.sqrMagnitude);
            for(int i=0;i<sites.Length;i++){
                if(sites[i].a.id!=19)continue;
                var p=muscle[side*sites.Length+i]-hip;
                float t=Vector3.Dot(p,segment)/q;
                if(t<0||t>1)continue;
                var distance=(p-segment*t).magnitude;
                int j=start+Mathf.RoundToInt(8*t);
                thighEnvelope[j]=Mathf.Max(thighEnvelope[j],distance+.004f);
            }
            for(int j=start;j<start+9;j++)
                thighEnvelope[j]=Mathf.Clamp(thighEnvelope[j],.064f,.116f);
        }
        // Capture prop sockets on the main thread. Both halves write
        // separate skin, tint, contact and thigh arrays, with a join before
        // the shared instep and normal smoothing passes.
        struct AthleteContact {
            internal Vector3 center,shaft;
            internal HandleSection grip,obstacle;
            internal float radius,closed;
        }
        readonly AthleteContact[] athleteContacts=new AthleteContact[2];
        System.Action<int> athleteTask;
        void SkinAthleteSide(int side){
            int n=sites.Length,k=side*JointCount;
            ref readonly var sample=ref athleteContacts[side];
            var center=sample.center;var shaft=sample.shaft;
            var grip=sample.grip;var obstacle=sample.obstacle;
            float radius=sample.radius;
            var cuff=wristCenter[side]-elbows[side];var length2=Mathf.Max(.00001f,cuff.sqrMagnitude);
            var wide=OnPlane(shaft,cuff.normalized,handNormal[side]);
            var shin=knees[side]-articulatedAnkle[side];float shin2=Mathf.Max(.00001f,shin.sqrMagnitude);
            float closed=sample.closed;
            for(int digit=0;digit<5;digit++)fingertipGap[5*side+digit]=1;
            float flexion=Ramp(.32f,-.58f,Vector3.Dot(cuff.normalized,(elbows[side]-armRoots[side]).normalized));
            for(int i=0;i<n;i++){
                ref var site=ref sites[i];
                int bone=site.a.id;
                var v=jointsAtPose[k+bone].MultiplyPoint3x4(site.a.offset)*site.a.weight;
                if(site.b.weight>0)v+=jointsAtPose[k+site.b.id].MultiplyPoint3x4(site.b.offset)*site.b.weight;
                if(site.c.weight>0)v+=jointsAtPose[k+site.c.id].MultiplyPoint3x4(site.c.offset)*site.c.weight;
                if(site.d.weight>0)v+=jointsAtPose[k+site.d.id].MultiplyPoint3x4(site.d.offset)*site.d.weight;
                float shade=1,flush=0,nailBed=0;
                if(bone==0){
                    float height=site.a.offset.z/restLengths[0];
                    shade=.44f+.56f*Ramp(.155f,.38f,height);
                    shade*=1-.21f*flexion*Ramp(.71f,.97f,height);
                    float peak=Ramp(.22f,.492f,height)*Ramp(.79f,.52f,height);
                    float lightSide=Ramp(-.066f,.02f,site.a.offset.y);
                    float tendon=Bell((height-.763f)/.114f)*lightSide;
                    shade*=1-.105f*tendon-.14f*Bell((height-.27f)/.074f);
                    var centerLine=Vector3.Lerp(armRoots[side],elbows[side],height);
                    // Soft separation between the elbow flexors and the
                    // lateral triceps, tapering away from both insertions.
                    float lateral=Ramp(.008f,.048f,Mathf.Abs(site.a.offset.x));
                    float sulcus=Bell((site.a.offset.y-.012f+.020f*(height-.48f))/.012f)*lateral*peak;
                    float extensor=Bell((height-.414f)/.198f)*Ramp(-.004f,-.045f,site.a.offset.y);
                    shade*=1-.14f*sulcus;
                    v+=(v-centerLine)*(.094f*extensor-.091f*sulcus);
                    v+=(v-centerLine)*(.206f*peak*flexion*lightSide-.067f*tendon+.055f*Bell((height-.341f)/.141f)*(1-lightSide));
                }
                if(bone==19)shade=.59f+.41f*Ramp(.32f,.72f,site.a.offset.z/restLengths[19]);
                if(bone>=21)shade=.64f+.36f*Ramp(.004f,.043f,site.a.offset.y-footBounds.x);
                if(bone<4){
                    float s=Vector3.Dot(v-elbows[side],cuff)/length2;
                    if(bone!=0)shade*=1-.37f*Ramp(.356f,.471f,s)*Ramp(.94f,.847f,s);
                    if(s>.19f&&s<1.173f&&bone!=0){
                        // Preserve wrist volume when pronation twists the two
                        // forearm bind frames in opposite directions. Shape
                        // the cross section across the styloids and glide
                        // under the two folded ends of the wrist guard.
                        var axis=elbows[side]+cuff*s;
                        var d=v-axis;
                        float r=d.magnitude;

                        float aspect=Vector3.Dot(wide,d)/Mathf.Max(.0001f,r);
                        float joint=.026f+.006f*aspect*aspect;
                        float support=Mathf.Lerp(.0425f,joint,Ramp(.48f,.985f,s));
                        float radiusAtBand=GuardRadius(s);
                        float cover=Ramp(.396f,.454f,s)*Ramp(.932f,.867f,s);
                        float cap=radiusAtBand*(.896f+.034f*aspect*aspect)-.0022f;
                        float natural=r+Mathf.Max(0,support-r)*.89f;
                        float shaped=Mathf.Lerp(natural,Mathf.Min(natural,cap),cover);
                        if(r>.00001f)v+=d*((shaped/r-1)*Ramp(.19f,.478f,s)*Ramp(1.173f,1.05f,s));
                    }
                }
                if(bone==20&&site.a.offset.z<restLengths[20]-.007f){
                    float t=Vector3.Dot(v-articulatedAnkle[side],shin)/shin2;
                    if(t>.016f&&t<.98f){
                        var d=v-articulatedAnkle[side]-shin*t;
                        float rad=d.magnitude;
                        float cap=.0325f+.009f*Ramp(.095f,.23f,t)+.020f*Ramp(.36f,.61f,t);
                        if(rad>cap)v-=d*((1-cap/rad)*Ramp(.016f,.052f,t)*Ramp(.98f,.86f,t)*Ramp(.009f,.033f,restLengths[20]-site.a.offset.z));
                    }
                }
                if(bone>=3&&bone<19){
                    var delta=v-center;
                    var normal=delta-shaft*Vector3.Dot(delta,shaft);
                    float d=normal.magnitude;
                    if(d<radius&&d>.000001f){
                        v+=normal*((radius-d)/d*closed);
                        d=Mathf.Lerp(d,radius,closed);
                    }
                    shade*=1-.31f*closed*Ramp(radius+.014f,radius,d);
                    if(bone>=4){
                        flush=.25f+.65f*Ramp(.015f,.002f,site.a.offset.z);
                        // The nail plate lies on the flat face of each distal
                        // phalanx. Keep this mask in bind space during release.
                        if((bone-4)%3==2){
                            var q=site.a.offset;
                            float face=bone==6?-q.x:q.x;
                            float width=bone==6?.0082f:bone==18?.0051f:.0063f;
                            float u=(q.y-(bone==6?.0015f:-.0007f))/width;
                            float h=(q.z/restLengths[bone]-.691f)/.292f;
                            nailBed=Ramp(.001f,.0037f,face)*Ramp(1.31f,.66f,h*h+u*u);
                        }
                        int digit=side*5+(bone-4)/3;
                        fingertipGap[digit]=Mathf.Min(fingertipGap[digit],Mathf.Abs(d-radius));
                    }
                }
                localShade[side*n+i]=new Color32((byte)(shade*255),(byte)(flush*255),(byte)(nailBed*255),255);
                if(bone==1||bone==2)v=grip.ClearArm(obstacle.ClearArm(v,wristCenter[side],elbows[side]),wristCenter[side],elbows[side]);
                muscle[side*n+i]=v;
            }
            MeasureThigh(side);
            contactError[side]=0;
            for(int j=0;j<5;j++)contactError[side]=Mathf.Max(contactError[side],fingertipGap[5*side+j]);
        }
        bool athletePending;
        System.Action<int> surfaceJob;
        void SkinAthlete(){
            for(int side=0;side<2;side++){
                var center=hands[side].localPosition;
                var grip=gear.Contact(side,center);
                athleteContacts[side]=new AthleteContact{
                    center=center,shaft=GraspAxis(side).normalized,grip=grip,obstacle=gear.OtherHandle(side),
                    radius=side==0?gear.HandleRadius+.00065f:grip.radius+.00065f,
                    closed=side==0?1-gear.OpenGrip:1
                };
            }
            if(meshWorkers>1)meshTeam.For(2,athleteTask??(athleteTask=SkinAthleteSide));
            else {SkinAthleteSide(0);SkinAthleteSide(1);}
            // Read the frozen skin in parallel with the sandals and skirt.
            // The cape can reuse the lane only after FinishAthlete joins it.
            if(meshWorkers>1){
                (poseLane??(poseLane=new MeshLane(0))).Begin(surfaceJob??(surfaceJob=SolveAthleteSurface));
                athletePending=true;
            }else {SolveAthleteSurface(0);PublishAthlete();}
            FitLeather(0);FitLeather(1);
        }
        void SolveAthleteSurface(int unused){
            int n=sites.Length;
            limbNormals.Solve(muscle,meshTeam);
            for(int offset=0;offset<2*n;offset+=n){
                for(int i=0;i<stitch.Length;i+=2){
                    int a=offset+stitch[i],b=offset+stitch[i+1];
                    skinNormals[a]=skinNormals[b]=(skinNormals[a]+skinNormals[b]).normalized;
                }
            }
            anatomyFrame.Solve(muscle,skinNormals);
        }
        void FinishAthlete(){
            if(!athletePending)return;
            var failure=poseLane.Wait();athletePending=false;
            if(failure!=null)throw new System.InvalidOperationException("Limb surface failed",failure);
            PublishAthlete();
        }
        void PublishAthlete(){
            anatomy.SetVertices(muscle,0,muscle.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            anatomy.SetColors(localShade);anatomy.SetNormals(skinNormals);anatomyFrame.Publish(anatomy);
        }
    }
}
