using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // Fitted once from the actual soles. Toe markers on some source rigs
        // point straight forward despite a visibly turned-out shoe.
        sealed class Last
        {
            internal Vector3 axis,center,heading;
            internal float length,width;
            internal readonly System.Collections.Generic.List<int> lower=new System.Collections.Generic.List<int>();
            internal readonly System.Collections.Generic.List<int> heel=new System.Collections.Generic.List<int>();
            internal readonly System.Collections.Generic.List<int> ball=new System.Collections.Generic.List<int>();
            internal Vector4 Projection => new Vector4(axis.x,-axis.z,Vector3.Dot(center,axis),length);
        }
        readonly Last[] footwear={new Last(),new Last()};
        readonly Vector3[] hingeKnee=new Vector3[2],hingeAnkle=new Vector3[2];
        readonly float[] soleSpan=new float[2];
        internal float ContactWidth(int side)=>soleSpan[side];
        static float BellAt(float y,float center,float width){
            var t=(y-center)/width;
            return Mathf.Exp(-t*t);
        }
        // Use the same heel-to-toe reference as the footwear baker. The
        // direction of the longest axis of a posed foot varies with stance.
        float LastAngle(int side,float fallback){
            float front=1,left=1,right=-1,rear=-1,instep=1,x0=1,x1=-1;
            float sign=side==0?-1:1;
            foreach(var p in rest){
                if(sign*p.x<=0)continue;
                if(p.y<.068f)front=Mathf.Min(front,p.z);
                if(p.y>.113f&&p.y<.164f){
                    left=Mathf.Min(left,p.x);right=Mathf.Max(right,p.x);
                    instep=Mathf.Min(instep,p.z);rear=Mathf.Max(rear,p.z);
                }
            }
            foreach(var p in rest)if(sign*p.x>0&&p.y<.068f&&p.z<front+.042f){
                x0=Mathf.Min(x0,p.x);x1=Mathf.Max(x1,p.x);
            }
            if(x0>x1||left>right||front>=instep)return fallback;
            return Mathf.Clamp(Mathf.Atan2((x0+x1-left-right)*.5f,(instep+rear)*.5f-front),-.67f,.67f);
        }
        float[] sharedSupport;
        void FitLowerBody(){
            // The cloth and belt can cross the sagittal plane even when the
            // legs separate. Give both legs a continuous share of that panel.
            // Independent trousers and the boot soles retain a single support.
            sharedSupport=new float[rest.Length];
            for(int i=0;i<rest.Length;i++){
                var p=rest[i];
                sharedSupport[i]=.5f*Ramp(.68f,.835f,p.y)*Ramp(1.13f,1.006f,p.y)*Ramp(.09f,0,Mathf.Abs(p.x));
            }
            foreach(var l in legs){
                var p=rest[l.i];
                float cloth=Mathf.Max(l.cloth,l.cape);
                var blend=.5f*cloth*Ramp(.24f,.43f,p.y)*Ramp(.959f,.878f,p.y)*Ramp(.115f,0,Mathf.Abs(p.x));
                sharedSupport[l.i]=Mathf.Max(sharedSupport[l.i],blend);
            }
            int id=fighter.Rig;
            bool bare=id==7||id==19||id==10||id==17||id==6;
            bool plated=id==0||id==12||id==14||id==15;
            bool baggy=id==1||id==8||id==18;
            for(int side=0;side<2;side++){
                var fit=footwear[side];
                var bottom=soles[side];
                float xx=0,zz=0,xz=0;
                foreach(int i in bottom)fit.center+=rest[i];
                fit.center/=bottom.Count;
                fit.center.y=0;
                foreach(int i in bottom){
                    var p=rest[i]-fit.center;
                    xx+=p.x*p.x;zz+=p.z*p.z;xz+=p.x*p.z;
                }
                float turn=Mathf.Clamp(.5f*Mathf.Atan2(-2*xz,zz-xx),-.73f,.73f);
                if(id!=7)turn=LastAngle(side,turn);
                fit.axis=new Vector3(Mathf.Sin(turn),0,-Mathf.Cos(turn));
                var transverse=Vector3.Cross(fit.axis,Vector3.up);
                float start=1,end=-1,l=1,r=-1;
                foreach(var p in rest){
                    if(p.y>.074f||(p.x<0?0:1)!=side)continue;
                    float a=Vector3.Dot(p,fit.axis),b=Vector3.Dot(p,transverse);
                    start=Mathf.Min(a,start);end=Mathf.Max(a,end);
                    l=Mathf.Min(b,l);r=Mathf.Max(b,r);
                }
                fit.length=Mathf.Max(.15f,end-start);fit.width=Mathf.Max(.066f,r-l);
                fit.center=fit.axis*((start+end)*.5f)+transverse*((l+r)*.5f);
                foreach(int i in bottom){
                    float t=Vector3.Dot(rest[i]-fit.center,fit.axis)/fit.length;
                    if(t<-.15f)fit.heel.Add(i);
                    if(t>.06f)fit.ball.Add(i);
                }
                // Sample cross sections around the ankle and shin. Weight only
                // the nearest layer so robes and hanging plates keep their cut.
                int bone=side==0?15:9;
                Vector3 ankle=bindPoints[bone+2],knee=bindPoints[bone+1],hip=bindPoints[bone];
                float kneeHeight=id==2?.478f:Mathf.Clamp(knee.y,.44f,.57f);
                float scale=Mathf.Clamp((id==3?.313f:id>=18?.252f:bare?.268f:.281f)/fit.length,.955f,1.135f);
                float width=Mathf.Clamp((bare?.107f:id==3?.158f:.116f)/fit.width,.95f,1.145f);
                for(int i=0;i<rest.Length;i++){
                    Vector3 p=rest[i];
                    if(p.y>.99f||(p.x<0?0:1)!=side)continue;
                    float y=p.y;
                    if(y<.39f)fit.lower.Add(i);
                    float shoe=Ramp(.204f,.082f,y);
                    Vector3 v=p-fit.center;
                    float along=Vector3.Dot(v,fit.axis),across=Vector3.Dot(v,transverse);
                    float t=along/fit.length+.5f;
                    float metatarsal=BellAt(t,.69f,.18f);
                    float heel=BellAt(t,.15f,.16f);
                    float arch=BellAt(t,.42f,.15f);
                    float inside=Ramp(-.018f,.042f,across*(side==0?1:-1));
                    Vector3 sole=fit.axis*((along+.24f*fit.length)*(scale-1))+
                        transverse*(across*(width-1+.073f*metatarsal+.039f*heel-.061f*arch*inside));
                    sole.y=(bare?.008f:.004f)*inside*arch*Ramp(.04f,.009f,y)+
                        (.006f*metatarsal+.009f*heel)*Ramp(.008f,.059f,y)+
                        .004f*Ramp(.81f,1,t);
                    var axis=Vector3.Lerp(ankle,knee,Mathf.InverseLerp(ankle.y,kneeHeight,y));
                    axis=Vector3.Lerp(axis,hip,Mathf.InverseLerp(kneeHeight,hip.y,y));
                    var radial=p-axis;radial.y=0;
                    float radius=radial.magnitude;
                    float calf=BellAt(y,kneeHeight*.68f,.096f);
                    float joint=BellAt(y,kneeHeight,.062f);
                    float thigh=BellAt(y,kneeHeight+.163f,.133f);
                    float tendon=BellAt(y,.168f,.055f);
                    float envelope=Ramp(.085f,.139f,y)*Ramp(.90f,.74f,y)*
                        Ramp(.145f+.048f*thigh,.086f+.021f*thigh,radius);
                    float back=Ramp(-.025f,.045f,radial.z);
                    float build=bare?.132f:plated?.035f:baggy?.032f:.069f;
                    float muscle=build*(calf*(.64f+.74f*back)+.46f*joint+.36f*thigh)+
                        tendon*(bare?.117f:.028f);
                    var contour=radial*muscle;
                    // Shape the shin under the samurai's trouser hem. The
                    // inner wrap broadens over the calf and tapers at the boot.
                    if(id==1){
                        float fill=Ramp(.115f,.208f,y)*Ramp(kneeHeight,kneeHeight-.102f,y);
                        float padding=Mathf.Clamp(.054f+.014f*calf-radius,0,.011f);
                        contour+=radial.normalized*(padding*fill*Ramp(.007f,.028f,radius));
                    }
                    contour.z+=build*(.022f*calf*back-.029f*joint*(1-back));
                    // Keep the shin narrow at the tendon and broaden the two
                    // malleoli just above the instep.
                    contour.x+=radial.x*.067f*BellAt(y,.117f,.028f);
                    // Turned welt, wrap ridges and the flared rim of a greave.
                    // Exclude feet without shoes and keep tread vertices flat.
                    float rim=0;
                    if(id!=7){
                        float lip=bare||id==0||id==8||id==11?.015f:.026f;
                        rim=.0023f*BellAt(y,lip,.006f);
                    }
                    if(plated)rim+=.0037f*BellAt(y,kneeHeight-.064f,.012f);
                    if(id==3||id==5||id==13||id==16){
                        float wind=y+.09f*radial.x;
                        rim+=.0023f*Mathf.Sin(wind*171f)*Ramp(.112f,.174f,y)*Ramp(.382f,.318f,y);
                    }
                    if(id==2){
                        // Cuffed combat boots with a rigid toe cap and padded shaft.
                        rim+=.006f*BellAt(y,.205f,.014f)+.004f*BellAt(y,.038f,.014f);
                        sole+=transverse*(across*.061f);
                        sole.y+=.009f*Ramp(.68f,.84f,t)*Ramp(.029f,.061f,y);
                    }
                    if(id==7){
                        float pad=BellAt(t,.77f,.114f)*Ramp(.059f,.018f,y);
                        sole+=transverse*(across*.13f*pad);
                        sole.y+=.0055f*pad*Ramp(.002f,.017f,y)+.006f*inside*arch;
                        contour+=radial*.115f*tendon;
                    }
                    var delta=sole*shoe+contour*envelope+radial.normalized*rim;
                    dressed[i]+=Vector3.ClampMagnitude(delta,.024f);
                }
            }
            foreach(var pair in seams)if(rest[pair.x].y<.99f)dressed[pair.x]=dressed[pair.y];
            SetSoleFrame();
        }
        void SetSoleFrame(){
            float Across(Last shoe)=>Vector3.Dot(shoe.center,Vector3.Cross(shoe.axis,Vector3.up));
            skin.SetVector("_SoleOffset",new Vector4(Across(footwear[0]),Across(footwear[1]),0,0));
            skin.SetVector("_RightSole",footwear[0].Projection);
            skin.SetVector("_LeftSole",footwear[1].Projection);
        }

        // Correct residual penetration after the animation, contact solver
        // and secondary motion agree on their final position. Apply the same
        // offset to the whole shoe, fading it out below the knee.
        void ClearGround(int side){
            float low=0;
            foreach(int i in soles[side])low=Mathf.Min(low,points[i].y+floorY);
            if(low>=0)return;
            float lift=Mathf.Min(-low,.042f);
            foreach(int i in footwear[side].lower)points[i].y+=lift*Ramp(.39f,.155f,rest[i].y);
        }
        // Use the same load-bearing region throughout a heel-to-toe roll.
        // Centroids are averaged per region to remove vertex-density bias.
        Vector3 ContactPatch(System.Collections.Generic.List<int> indices){
            float low=10;
            foreach(var i in indices)low=Mathf.Min(low,points[i].y);
            Vector3 p=Vector3.zero;float sum=0;
            foreach(var i in indices){
                float w=Ramp(.034f,0,points[i].y-low);
                p+=points[i]*w;sum+=w;
            }
            p/=Mathf.Max(.001f,sum);p.y=low;
            return p;
        }
        void LocateSole(int side){
            var shoe=footwear[side];
            var h=ContactPatch(shoe.heel.Count>=3?shoe.heel:soles[side]);
            var b=ContactPatch(shoe.ball.Count>=3?shoe.ball:soles[side]);
            float low=Mathf.Min(h.y,b.y);
            float front=Ramp(-.044f,.044f,h.y-b.y);
            var p=Vector3.Lerp(h,b,front);
            foreach(var index in soles[side])low=Mathf.Min(low,points[index].y);
            p.y=low;soleCenters[side]=p;
            soleSpan[side]=Mathf.Clamp(Mathf.Abs(h.x-b.x)*1.48f+shoe.width*.71f,.13f,.36f);
        }
    }
}
