using UnityEngine;
using Object=UnityEngine.Object;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        int pleats=33,mantleRows=29;
        Mesh train;
        Material wool;
        Transform pin;
        Vector3[] folds;
        Vector3[] previousFold,targetFold;
        float[] warp,weft;
        int[] anchorPoints;
        Vector3 priorAnchor;
        float priorGround,previousStep,previousFloorX;
        float airSpeed;
        internal float HemLag {get;private set;}
        Vector3[] mantleNormals; Vector4[] mantleTangents;

        void Tailor(){
            int id=fighter.Rig;
            if(id==0){pleats=49;mantleRows=39;}
            if(id!=0&&id!=5&&id!=9&&id!=12&&id!=13)return;
            var anchors=new System.Collections.Generic.List<int>();
            for(int i=0;i<rest.Length;i++){
                int bone=joints[i*4];
                if((bone==3||bone==8||bone==32)&&rest[i].y>1.36f&&rest[i].y<1.51f&&Mathf.Abs(rest[i].x)<.20f)
                    anchors.Add(i);
            }
            if(anchors.Count<8)return;
            anchorPoints=anchors.ToArray();
            train=new Mesh{name="Pleated mantle"};
            train.MarkDynamic();
            folds=new Vector3[mantleRows*pleats];
            previousFold=new Vector3[folds.Length];targetFold=new Vector3[folds.Length];
            warp=new float[folds.Length];weft=new float[folds.Length];
            CutMantle(id);
            var st=new Vector2[folds.Length];
            var triangles=new int[(mantleRows-1)*(pleats-1)*6];
            int k=0;
            for(int row=0;row<mantleRows;row++)for(int col=0;col<pleats;col++){
                int i=row*pleats+col;
                st[i]=new Vector2(col/(pleats-1f),row/(mantleRows-1f));
                if(row==0||col==0)continue;
                triangles[k++]=i-pleats-1;triangles[k++]=i-pleats;triangles[k++]=i;
                triangles[k++]=i-pleats-1;triangles[k++]=i;triangles[k++]=i-1;
            }
            train.vertices=folds;train.uv=st;train.triangles=triangles;
            mantleNormals=new Vector3[folds.Length];
            mantleTangents=new Vector4[folds.Length];
            wool=new Material(Resources.Load<Shader>("Mantle"));
            wool.SetFloat("_Role",id);BindLoom(wool);
            pin=DesktopAssets.Part(root,"Woven mantle",train,wool);
        }
        // Cut once in the bind frame. Pose, forces, warp and weft still
        // follow this frame's actual shoulder span and collar orientation.
        Vector3[] mantlePattern;
        void CutMantle(int id){
            mantlePattern=new Vector3[folds.Length];
            float length=id==13?.805f:id==12?.94f:id==9?1.012f:id==5?1.115f:1.055f;
            float width=id==13?.66f:id==12?.86f:id==0?.88f:1;
            // The pattern is cut on a flare. The hem and the shoulder line
            // have different rest lengths, so the gathers can open and close.
            for(int row=0;row<mantleRows;row++){
                float t=row/(mantleRows-1f),open=1-Mathf.Exp(-6*t);
                for(int col=0;col<pleats;col++){
                    int k=row*pleats+col;
                    float u=2*col/(pleats-1f)-1;
                    float a=(id==13?10:id==5?16:13)*u+.76f*t+.55f*Mathf.Sin(6*u+3*t)+1.7f*u*t;
                    float gather=Mathf.Sin(u*31+t*4)*.009f*(1-t);
                    float ease=Mathf.Sin(t*2.35f+u*3.82f)*.016f*t;
                    float pleat=(.031f*Mathf.Sin(a)+.007f*Mathf.Sin(2*a))*(.30f+.7f*open);
                    float spread=u*width;
                    var local=new Vector3(-.195f*open-.126f*t+pleat+.071f*spread+gather+ease,
                        -length*t+.084f*spread*spread*t+ease-.035f*u*u*(1-t),
                        (.151f+.143f*open)*spread+.082f*open+.015f*Mathf.Cos(a));
                    if(id==0){
                        // The left corner hangs lower. A turned edge and two
                        // bias folds carry tension diagonally from the clasp.
                        float hem=Ramp(.87f,1,t);
                        float bias=Mathf.Sin(9*u-8*t+1.13f*Mathf.Cos(4*t));
                        local.x+=.017f*bias*open+.012f*hem*Mathf.Sin(a+.8f)
                            +.0075f*Mathf.Sin(a*2.64f+t*2)*(.86f-.46f*t);
                        local.y+=t*(.031f*u+.009f*Mathf.Cos(a+.2f)+.007f*bias)
                            -.046f*Mathf.Sin(Mathf.PI*t)*spread;
                        local.z+=.028f*t*bias-.027f*t*t+.015f*Mathf.Sin(3*u+2*t);
                    }
                    mantlePattern[k]=local;
                }
            }
        }
        struct MantlePose {
            internal Vector3 anchor,across;
            internal float dt,density,travel;
            internal int rig;
            internal bool fitted,contacts;
        }
        MantlePose mantlePose;
        System.Action<int> mantleTask;
        bool BeginMantle(){
            if(!train)return false;
            bool heroMantle=HeroOn;
            bool visible=!gearHidden&&!classic&&!illustrated;
            if(pin.gameObject.activeSelf!=visible)pin.gameObject.SetActive(visible);
            if(!visible){
                // Hidden garments do not keep a stale collar sample or velocity.
                priorAnchor=Vector3.zero;
                return false;
            }
            // Take the pin from the final deformed collar, after recoil and
            // neck correction. The lagging hem is driven by its acceleration.
            Vector3 anchor=Vector3.zero;
            if(heroMantle){
                anchor=collarSeam[48]+plateUp*.018f+plateFront*.032f;
            }else{
                foreach(int i in anchorPoints)anchor+=points[i];
                anchor/=anchorPoints.Length;
                anchor+=new Vector3(-.048f,.055f,.025f);
            }
            int id=fighter.Rig;
            float density=id==13?1.47f:id==5?1.23f:id==9?.74f:1;
            if(fighter.guardPose!=null)density*=Mathf.Lerp(.89f,1.13f,fighter.stats.armor*.01f);
            float dt=Mathf.Max(0,skinDelta);
            // Shoulder line follows the final thorax. Moving in world space
            // imparts drag even when the animation has no local translation.
            var across=heroMantle?plateSide:engaged?upper.MultiplyVector(Vector3.forward):Vector3.forward;
            float travel=Mathf.Clamp((floorX-previousFloorX)/Mathf.Max(.002f,dt),-4,4);
            previousFloorX=floorX;
            bool contacts=engaged||heroMantle;
            if(contacts)FitBlockers(anchor);
            // Blockers, collar and thorax are now fixed. The solver only
            // touches the independent cloth grid while other meshes upload.
            mantlePose=new MantlePose{anchor=anchor,across=across,dt=dt,density=density,
                travel=travel,rig=id,fitted=heroMantle,contacts=contacts};
            if(meshWorkers<=1){SolveMantle(0);UploadMantle();return false;}
            (poseLane??(poseLane=new MeshLane(0))).Begin(mantleTask??(mantleTask=SolveMantle));
            return true;
        }
        void SolveMantle(int unused){
            var anchor=mantlePose.anchor;var across=mantlePose.across;
            float dt=mantlePose.dt,density=mantlePose.density,travel=mantlePose.travel;
            int id=mantlePose.rig;
            bool contacts=mantlePose.contacts,heroMantle=mantlePose.fitted;
            bool reset=priorAnchor==Vector3.zero||dt>.12f||(anchor-priorAnchor).sqrMagnitude>.125f;
            Vector3 carry=anchor-priorAnchor;
            float vertical=floorY-priorGround;
            priorGround=floorY;priorAnchor=anchor;
            if(reset){airSpeed=0;previousStep=0;}
            else if(dt>0)airSpeed=Mathf.Lerp(airSpeed,travel,1-Mathf.Exp(-dt*12));
            var crosswind=Mathf.Clamp(airSpeed*.81f+.38f*velocity,-3.2f,4.2f);
            float width=id==13?.66f:id==12?.86f:id==0?.88f:1;
            for(int row=0;row<mantleRows;row++){
                float t=row/(mantleRows-1f),open=1-Mathf.Exp(-6*t);
                for(int col=0;col<pleats;col++){
                    int k=row*pleats+col;
                    float u=2*col/(pleats-1f)-1;
                    float spread=u*width;
                    var local=mantlePattern[k];
                    if(heroMantle){
                        // Pin the top row inside the cowl. Let the lower
                        // cloth fall in gravity space as the shoulders turn.
                        int seam=Mathf.RoundToInt(48-15*u);
                        var at=collarSeam[seam]+plateUp*.012f+plateFront*.009f;
                        var trail=(plateFront-Vector3.right)*(.15f*open*(1-t));
                        var free=anchor+local-trail+(across-Vector3.forward)*(.16f*spread*(1-t));
                        targetFold[k]=Vector3.Lerp(at+plateUp*(local.y+.035f*u*u),free,Ramp(0,.165f,t));
                    }else targetFold[k]=anchor+local+(across-Vector3.forward)*(.134f*spread*(1-t));
                    if(row>0)warp[k]=(targetFold[k]-targetFold[k-pleats]).magnitude;
                    if(col>0)weft[k]=(targetFold[k]-targetFold[k-1]).magnitude;
                    if(reset)previousFold[k]=folds[k]=targetFold[k];
                    else if(dt>0){
                        var drift=(1-.81f*t)*carry-Vector3.up*(Mathf.Clamp(vertical,-.07f,.07f)*t*.41f);
                        folds[k]+=drift;previousFold[k]+=drift;
                    }
                }
            }
            if(!reset&&dt>0){
                int steps=Mathf.Max(1,Mathf.CeilToInt(dt*120));
                float h=dt/steps;
                float damping=Mathf.Exp(-h*(heroMantle?3.84f:4.55f)/density);
                for(int step=0;step<steps;step++){
                    float phase=time-(steps-1-step)*h;
                    float adjust=previousStep>0?Mathf.Clamp(h/previousStep,.32f,3.2f):1;
                    previousStep=h;
                    for(int k=0;k<pleats;k++)folds[k]=previousFold[k]=targetFold[k];
                    for(int k=pleats;k<folds.Length;k++){
                        float t=(k/pleats)/(mantleRows-1f),u=(k%pleats)/(pleats-1f)-.5f;
                        Vector3 pos=folds[k];
                        Vector3 vel=Vector3.ClampMagnitude((pos-previousFold[k])*adjust,3.7f*h)*damping;
                        float air=1.07f*Mathf.Sin(phase*2.24f-5*t+u*4)+.68f*Mathf.Sin(phase*4.81f-4*t-u*7);
                        var warpAxis=pos-folds[k-pleats];
                        var weftAxis=folds[k%pleats==pleats-1?k:k+1]-folds[k%pleats==0?k:k-1];
                        var surface=Vector3.Cross(warpAxis,weftAxis).normalized;
                        var relative=new Vector3(-crosswind-.72f+.57f*air,-vertical/dt,.63f*air+turnLag)-vel/h;
                        float normalSpeed=Mathf.Clamp(Vector3.Dot(surface,relative),-4.5f,4.5f);
                        var pressure=surface*(normalSpeed*Mathf.Abs(normalSpeed)*.72f);
                        var curl=Vector3.zero;
                        if(k>=2*pleats){
                            var bend=(2*folds[k-pleats]-folds[k-2*pleats]-pos);
                            var restBend=(2*targetFold[k-pleats]-targetFold[k-2*pleats]-targetFold[k]);
                            curl=Vector3.ClampMagnitude(bend-restBend,.026f)*(94+65*(1-t));
                        }
                        if(k%pleats!=0 && k%pleats!=pleats-1){
                            var crossBend=folds[k+1]+folds[k-1]-2*pos;
                            var pattern=targetFold[k+1]+targetFold[k-1]-2*targetFold[k];
                            curl+=Vector3.ClampMagnitude(crossBend-pattern,.016f)*(188-96*t)*(id==0?1:Mathf.Min(.85f,.65f*density));
                            // Broad gusts travel down and across the fabric.
                            float gust=Mathf.Sin(phase*3.35f-t*6+u*2.8f+.56f*Mathf.Sin(phase*1.24f));
                            pressure+=surface*(gust*t*(.79f+.53f*Mathf.Abs(crosswind))/Mathf.Max(1,density));
                        }
                        float pull=Mathf.Clamp(-velocity*6-flow*3-2.3f*flight+air,-9,4);
                        var force=new Vector3(pull,-6.7f+landingPulse*1.7f,1.35f*air+turnLag*1.8f);
                        force+=Vector3.down*Mathf.Abs(u)*1.3f+pressure+curl;
                        force.y+=Mathf.Abs(crosswind)*t*1.83f;
                        previousFold[k]=pos;
                        float pullback=heroMantle?18+86*(1-t)*(1-t):29+77*(1-t);
                        folds[k]=pos+vel+h*h*((targetFold[k]-pos)*pullback+force*t/density);
                    }
                    // Gauss-Seidel distance constraints with alternating sweeps.
                    // The shoulder row is pinned. Preserve shear at the corners.
                    for(int pass=0;pass<4;pass++){
                        for(int n=pleats;n<folds.Length;n++){
                            int k=pass%2==0?n:folds.Length-1-(n-pleats);
                            ConstrainFabric(k,k-pleats,warp[k],.96f);
                            if(k%pleats>0){
                                ConstrainFabric(k,k-1,weft[k],.78f);
                                if(pass%2==0)ConstrainFabric(k,k-pleats-1,(targetFold[k]-targetFold[k-pleats-1]).magnitude,.26f);
                                else ConstrainFabric(k-1,k-pleats,(targetFold[k-1]-targetFold[k-pleats]).magnitude,.26f);
                            }
                        }
                        if(contacts&&(pass==1||pass==3))
                            for(int k=pleats;k<folds.Length;k++)ClearMantle(k);
                    }
                }
            }
            for(int k=0;k<folds.Length;k++){
                float depth=(k/pleats)/(mantleRows-1f);
                var p=folds[k];
                p.x=Mathf.Min(p.x,anchor.x+.075f-.287f*Ramp(0,.43f,depth));
                p.y=Mathf.Max(.026f,p.y);
                previousFold[k]+=p-folds[k];folds[k]=p;
                if(contacts&&reset&&k>=pleats)ClearMantle(k);
            }
            HemLag=(folds[folds.Length-pleats/2-1]-targetFold[folds.Length-pleats/2-1]).magnitude;
            // Use the actual deformed cloth grid, not triangle-diagonal
            // weighting, for smooth lighting along the two woven axes.
            for(int j=0;j<mantleRows;j++)for(int c=0;c<pleats;c++){
                int i=j*pleats+c;
                var gridAcross=folds[j*pleats+Mathf.Min(pleats-1,c+1)]-folds[j*pleats+Mathf.Max(0,c-1)];
                var along=folds[Mathf.Min(mantleRows-1,j+1)*pleats+c]-folds[Mathf.Max(0,j-1)*pleats+c];
                var n=PoseNormal(Vector3.Cross(gridAcross,along),mantleNormals[i].sqrMagnitude>0?mantleNormals[i]:Vector3.right);
                var t=PoseNormal(Vector3.ProjectOnPlane(gridAcross,n),Vector3.Cross(along,n));
                // If both grid derivatives collapsed, choose a perpendicular
                // axis so the double-sided material still gets a valid frame.
                if(Mathf.Abs(Vector3.Dot(t,n))>.001f)
                    t=PoseNormal(Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right),Vector3.forward);
                mantleNormals[i]=n;
                mantleTangents[i]=new Vector4(t.x,t.y,t.z,1);
            }
        }
        void FinishMantle(){
            var failure=poseLane.Wait();
            if(failure!=null)throw new System.InvalidOperationException("Could not solve mantle",failure);
            UploadMantle();
        }
        void UploadMantle(){
            train.SetVertices(folds);train.SetNormals(mantleNormals);train.SetTangents(mantleTangents);
        }
        // One-sided capsule contact. A cape starts on the back side of the
        // fighter, so an advancing hip must never eject a panel through the front.
        // Store segment data once per pose, outside the cloth iteration.
        struct ClothCollider {
            Vector3 a,line,min,max;
            float radius,inverse;
            internal ClothCollider(Vector3 p,Vector3 q,float size){
                a=p;line=q-p;radius=size;inverse=1/Mathf.Max(.00001f,line.sqrMagnitude);
                var margin=Vector3.one*(size+.00001f);
                min=Vector3.Min(p,q)-margin;max=Vector3.Max(p,q)+margin;
            }
            internal float Limit(Vector3 p){
                // Any projected capsule contact must lie within this padded box.
                if(p.x<min.x||p.x>max.x||p.y<min.y||p.y>max.y||p.z<min.z||p.z>max.z)return 0;
                float t=Mathf.Clamp01(Vector3.Dot(p-a,line)*inverse);
                Vector3 c=a+t*line;
                float dy=p.y-c.y,dz=p.z-c.z;
                float square=radius*radius-dy*dy-dz*dz;
                if(square<=0||p.x<c.x-radius||p.x>c.x+radius)return 0;
                // A rounded transition at the sideways tangent avoids a ridge.
                float depth=Mathf.Sqrt(square);
                return Mathf.Min(0,c.x-depth-p.x)*Ramp(0,.041f,depth);
            }
        }
        readonly ClothCollider[] blockers=new ClothCollider[14];
        int blockerCount;
        void FitBlockers(Vector3 anchor){
            blockerCount=5;
            var hips=(Joint(15)+Pelvis(0)+Joint(9)+Pelvis(1))*.5f;
            blockers[0]=new ClothCollider(hips,anchor+Vector3.right*.058f,cut.radius*.001f+.025f);
            for(int side=0;side<2;side++){
                var knee=DressedKnee(side);
                if(HeroOn){
                    var hip=legRoots[side];
                    var middle=Vector3.Lerp(hip,knee,.53f);
                    blockers[1+side]=new ClothCollider(hip,middle,.009f+LegClearance(side,.31f));
                    blockers[blockerCount++]=new ClothCollider(middle,knee,.012f+LegClearance(side,.74f));
                    blockers[3+side]=new ClothCollider(knee,articulatedAnkle[side],.085f);
                    blockers[blockerCount++]=new ClothCollider(wristCenter[side],hands[side].localPosition,.064f);
                    continue;
                }
                blockers[1+side]=new ClothCollider(Joint(side==0?15:9)+Pelvis(side),knee,.124f);
                blockers[3+side]=new ClothCollider(knee,DressedAnkle(side),.087f);
            }
            if(!HeroOn)return;
            for(int side=0;side<2;side++){
                blockers[blockerCount++]=new ClothCollider(armRoots[side],elbows[side],.092f);
                blockers[blockerCount++]=new ClothCollider(elbows[side],wristCenter[side],.063f);
            }
            if(gear.OpenGrip<.01f){
                var hand=sockets[1].localPosition;
                var shaft=GraspAxis(0);
                blockers[blockerCount++]=new ClothCollider(hand-shaft*.71f,hand+shaft*.94f,.029f);
            }
        }
        void ClearMantle(int k){
            var p=folds[k];
            float push=0;
            for(int i=0;i<blockerCount;i++)push=Mathf.Min(push,blockers[i].Limit(p));
            float edge=Ramp(0,5,k/pleats);
            p.x+=Mathf.Max(-.044f,push)*edge;
            p.y=Mathf.Max(.026f,p.y);
            // Remove the impulse introduced by projection, keeping the
            // tangential velocity of the hem along the back of the leg.
            previousFold[k]+=p-folds[k];
            folds[k]=p;
        }
        void ConstrainFabric(int a,int b,float span,float tension){
            var d=folds[b]-folds[a];float r=d.magnitude;
            if(r<.00001f)return;
            var correction=d*(tension*(1-span/r));
            if(b<pleats)folds[a]+=correction;
            else{folds[a]+=.5f*correction;folds[b]-=.5f*correction;}
        }
        internal bool MantleReady(){
            int id=fighter.Rig;
            if(id!=0&&id!=5&&id!=9&&id!=12&&id!=13)return !train;
            if(!train||!wool||folds.Length!=train.vertexCount)return false;
            foreach(var v in folds)if(!(v.y>=.021f&&v.sqrMagnitude<12))return false;
            return true;
        }
        void ReleaseMantle(){
            if(train)Object.Destroy(train);
            if(wool)Object.Destroy(wool);
        }
    }
}
