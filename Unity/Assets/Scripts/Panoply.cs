using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        Vector3 carriedShaft;
        bool catchingShaft;
        // The shaft magnifies rotation at the wrist by almost a metre. Keep
        // the grip fixed and rotate the entire fist with the weapon. The
        // strike follows the existing contact orientation without filtering.
        void CarrySpear(float dt,bool strike){
            var socket=pose[pose[bones+2].m13>.01f?bones+2:bones+1];
            var axis=rightHand.MultiplyVector(socket.MultiplyVector(Vector3.up)).normalized;
            // During the shield bash the left arm leads. The spear
            // should trail the torso through the block, not whip upward
            // at the speed of the shield. Strike timing stays on the left.
            bool shieldDrive=clip==4;
            if(clip==3||shieldDrive)catchingShaft=true;
            if(!catchingShaft||(strike&&!shieldDrive)||dt>.1f||carriedShaft.sqrMagnitude<.5f){
                catchingShaft=false;
                carriedShaft=axis;
                return;
            }
            float angle=2*Mathf.Asin(Mathf.Min(1,.5f*(axis-carriedShaft).magnitude))*Mathf.Rad2Deg;
            if(clip!=3&&angle<.085f){catchingShaft=false;carriedShaft=axis;return;}
            float reach=angle*(1-Mathf.Exp(-dt*(clip==3?25:46)));
            float speed=(clip==3?405:578)*dt;
            float turn=speed>0?reach/Mathf.Sqrt(1+reach*reach/(speed*speed)):0;
            if(shieldDrive){
                var now=rightHand.MultiplyPoint3x4(pose[bones+1].GetColumn(3));
                // On recovery the moving hand already supplies part of
                // the tip velocity. Reserve less travel for rotation.
                float carry=Ramp(dt*1.3f,dt*5.4f,(now-solvedGrip[0]).magnitude);
                float free=dt*Mathf.Lerp(428,302,carry),band=dt*Mathf.Lerp(113,83,carry);
                turn=dt<=0?0:angle<=free?angle:free+band*(1-Mathf.Exp((free-angle)/band));
            }
            carriedShaft=Vector3.RotateTowards(carriedShaft,axis,turn*Mathf.Deg2Rad,0);
            var pivot=rightHand.MultiplyPoint3x4(pose[bones+1].GetColumn(3));
            var cross=Vector3.Cross(axis,carriedShaft);
            var q=new Quaternion(cross.x,cross.y,cross.z,1+Vector3.Dot(axis,carriedShaft));
            rightHand=Around(pivot,q.normalized,Vector3.zero)*rightHand;
        }

        // Cross sections in the rigid thorax frame. Each pair is half-width
        // and half-depth in metres, going from the belt lip up to the gorget.
        static readonly Vector2[] ThoraxSections = {
            new Vector2(.141f,.108f), new Vector2(.134f,.103f), new Vector2(.136f,.104f),
            new Vector2(.144f,.108f), new Vector2(.154f,.112f), new Vector2(.166f,.116f),
            new Vector2(.174f,.120f), new Vector2(.178f,.119f), new Vector2(.172f,.108f),
            new Vector2(.153f,.096f), new Vector2(.134f,.089f)
        };
        Vector3 plateSide,plateFront,plateUp;
        void SeatBronze(){
            var shoulder=(armRoots[0]+armRoots[1])*.5f;
            var pelvis=(legRoots[0]+legRoots[1])*.5f;
            plateSide=(armRoots[1]-armRoots[0]).normalized;
            plateFront=Vector3.Cross(shoulder-pelvis,plateSide).normalized;
            plateUp=Vector3.Cross(plateSide,plateFront).normalized;
            // Bias the hinge toward the armpits. Vertical compression is
            // taken up by the soft lining below the belt, never by the metal.
            var origin=shoulder+plateFront*.006f-plateUp*.236f;
            for(int i=0;i<AroundBody;i++){
                float a=i*(2*Mathf.PI/AroundBody);
                var lateral=plateSide*Mathf.Sin(a);
                var sagittal=plateFront*Mathf.Cos(a);
                for(int row=6;row<Levels;row++){
                    var half=ThoraxSections[row-6];
                    grid[row*AroundBody+i]=origin+plateUp*(Interval*(row-7))
                        +lateral*half.x+sagittal*half.y;
                }
            }
        }
        // Raised, worked bronze. The underside of the pectoral sweeps
        // upward into the axilla and the raised rim turns back at the waist.
        static float Repousse(float a,float h){
            float x=Mathf.Abs(Mathf.Sin(a)),c=Mathf.Cos(a);
            float front=Ramp(.06f,.65f,c),back=Ramp(.11f,.72f,-c);
            float arch=.523f+.17f*(x-.37f)*(x-.37f)+.027f*Bell(x/.15f);
            float pec=Bell((x-.478f)/.46f)*Bell((h-.704f-.031f*x)/.225f)*Ramp(arch-.021f,arch+.105f,h);
            float channel=Bell(x/(.054f+.094f*h*h))*Ramp(.065f,.35f,h);
            float ribs=Bell((x-.25f)/.283f)*(Bell((h-.411f+.046f*x)/.088f)
                +.93f*Bell((h-.25f+.017f*x)/.086f)+.68f*Bell((h-.105f)/.097f));
            float flank=Bell((x-.713f-.21f*(h-.31f))/.148f)*Bell((h-.31f)/.198f);
            float spine=Bell((x-.44f)/.31f)*Bell((h-.69f)/.31f)-.45f*Bell(x/.15f);
            float form=front*(.034f*pec-.005f*channel+.013f*ribs+.010f*flank
                -.0047f*Bell((h-arch)/.024f)*Bell((x-.48f)/.52f))+.013f*back*spine;
            return .003f+form*Ramp(.0f,.09f,h)*(1-Ramp(.88f,.996f,h))
                +.0048f*Bell((h-.96f)/.024f)+.003f*Bell((h-.144f)/.017f);
        }

        // Pteruges are cut separately. Six flexing segments per strip
        // carry momentum relative to the pleated under-tunic. The top edge
        // is sewn to the belt. Inward swing stops at the supporting cloth.
        const int TabRows=19,TabColumns=11,TabLinks=6;
        int tabStart;
        Vector3[] tabNodes,tabSpeed,tabTargets;
        float[] tabRoll,tabSpin;
        bool stripsLive;
        void SwingStrips(){
            int count=2*cut.panels;
            int stride=TabLinks+1;
            if(tabNodes==null){
                tabNodes=new Vector3[count*stride];tabSpeed=new Vector3[count*stride];
                tabTargets=new Vector3[count*stride];
                tabRoll=new float[count];tabSpin=new float[count];
            }
            float dt=skinDelta;
            int steps=Mathf.Max(1,Mathf.CeilToInt(Mathf.Min(dt,.1f)*120));
            float h=dt/steps;
            for(int strip=0;strip<count;strip++){
                int start=tabStart+strip*(TabRows+1)*TabColumns;
                int b=strip*stride;
                bool outer=strip>=cut.panels;
                float a=(strip%cut.panels+(outer?.5f:0))*2*Mathf.PI/cut.panels;
                float phase=strip*3.813f;
                var normal=plateFront*Mathf.Cos(a)+plateSide*Mathf.Sin(a);
                var tangent=Vector3.Cross(normal,plateUp);
                float drag=(outer?1.44f:.93f)+.15f*Mathf.Sin(phase);
                int center=start+TabRows*TabColumns+5;
                var rootStep=clothVertices[center]-tabTargets[b];
                bool reset=!stripsLive||dt>.1f||rootStep.sqrMagnitude>.017f;
                var wind=new Vector3(-velocity*3.4f-flow*1.8f,.72f+landingPulse*2.6f,1.45f*turnLag);
                for(int s=0;s<=TabLinks;s++){
                    int k=b+s,idx=center-TabColumns*Mathf.RoundToInt(s*TabRows/(float)TabLinks);
                    var p=clothVertices[idx];
                    float u=s/(float)TabLinks;
                    var old=tabTargets[k];tabTargets[k]=p;
                    if(reset||s==0){tabNodes[k]=p;tabSpeed[k]=Vector3.zero;continue;}
                    if(dt<=0)continue;
                    var rest=p-tabTargets[k-1];
                    var offset=Vector3.ClampMagnitude(old-p+rootStep*(1-.84f*u),.044f*u);
                    var pos=tabNodes[k]-old+p+offset;
                    var speed=tabSpeed[k];
                    var curl=normal*(.003f+.007f*(1+Mathf.Sin(phase)))+tangent*(.007f*Mathf.Cos(phase));
                    for(int tick=0;tick<steps;tick++){
                        var local=tabNodes[k-1]+rest;
                        var goal=Vector3.Lerp(p,local,.69f)+curl*(u*u*.46f);
                        speed+=((goal-pos)*(342*drag-145*u)+wind*u*u)*h;
                        speed=Vector3.ClampMagnitude(speed*Mathf.Exp(-h*(12-3*u)),1.34f);
                        pos+=speed*h;
                        var link=Vector3.ClampMagnitude(pos-tabNodes[k-1],rest.magnitude+.0018f);
                        pos=tabNodes[k-1]+link;
                        var gap=pos-p;
                        float inside=Vector3.Dot(normal,gap);
                        if(inside<-.003f){
                            gap-=normal*(inside+.003f);
                            speed-=normal*Mathf.Min(0,Vector3.Dot(speed,normal));
                        }
                        gap-=tangent*(Vector3.Dot(gap,tangent)-Mathf.Clamp(Vector3.Dot(gap,tangent),-.012f*u,.012f*u));
                        pos=p+Vector3.ClampMagnitude(gap,.043f*u);
                    }
                    tabNodes[k]=pos;tabSpeed[k]=speed;
                }
                if(reset){tabSpin[strip]=tabRoll[strip]=0;}
                else for(int j=0;j<steps;j++){
                    float twist=.11f*Mathf.Sin(phase)+.16f*Vector3.Dot(tabSpeed[b+TabLinks],tangent);
                    tabSpin[strip]=(tabSpin[strip]+(twist-tabRoll[strip])*h*133)*Mathf.Exp(-h*8);
                    tabRoll[strip]=Mathf.Clamp(tabRoll[strip]+tabSpin[strip]*h,-.3f,.3f);
                }
                for(int row=0;row<=TabRows;row++){
                    float t=row/(float)TabRows,f=t*TabLinks;
                    int i=Mathf.Min((int)f,TabLinks-1),k=b+i;
                    var swing=Vector3.Lerp(tabNodes[k]-tabTargets[k],tabNodes[k+1]-tabTargets[k+1],f-i);
                    int mid=center-row*TabColumns;
                    var cp=clothVertices[mid];
                    // Narrow the splayed strips over the knees. Keep both
                    // edges curved so the red cloth appears between them.
                    float halfWidth=(outer?.030f:.0285f)+.002f*Mathf.Cos(phase);
                    float span=Vector3.Distance(clothVertices[mid-5],clothVertices[mid+5])*.5f;
                    float shrink=Mathf.Lerp(1,Mathf.Min(1,halfWidth/Mathf.Max(.001f,span)),Ramp(.07f,.72f,t)*.71f);
                    float free=Ramp(.04f,.51f,t),space=outer?.019f:.011f;
                    // Outer strips overlap the inner row by half a panel.
                    // Sample at the corresponding height of the shorter row.
                    float station=t*.704f*TabRows;
                    int lower=(int)station;
                    int leftIndex=strip%cut.panels;
                    int rightIndex=(leftIndex+1)%cut.panels;
                    for(int j=-5;j<=5;j++){
                        var d=clothVertices[mid+j]-cp;
                        var fold=normal*(t*t*(.002f+.004f*Mathf.Abs(tabRoll[strip])+tabRoll[strip]*.0046f*j));
                        // Let the end turn downward under its own weight,
                        // including when the leading thigh is raised.
                        float drop=t*t*t*(outer?.021f:.014f)*(.91f+.15f*Mathf.Cos(phase));
                        var tip=cp+d*shrink+swing*(outer?.42f:.68f)+fold-Vector3.up*drop;
                        var safe=ClearThigh(ClearThigh(tip,normal,0,space),normal,1,space);
                        tip=Vector3.Lerp(tip,safe,free);
                        if(outer){
                            // Each half is supported by the strip below it.
                            // Smooth the weight at the gap between neighbours.
                            int lane=j>0?rightIndex:leftIndex;
                            int col=j>0?j:10+j;
                            int idx=tabStart+(lane*(TabRows+1)+TabRows-lower)*TabColumns+col;
                            var under=Vector3.Lerp(clothVertices[idx],clothVertices[idx-TabColumns],station-lower);
                            float miss=.0068f-Vector3.Dot(tip-under,normal);
                            float overlap=Ramp(0,2,Mathf.Abs(j));
                            tip+=normal*(Mathf.Clamp(miss,0,.018f)*free*overlap);
                        }
                        clothVertices[mid+j]=tip;
                        clothVertices[mid+j+count*TabColumns*(TabRows+1)]=tip-normal*.0036f+plateUp*(.0015f*t);
                    }
                }
            }
            stripsLive=true;
        }
    }
}
