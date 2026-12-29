using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        readonly Vector3[] tabLag=new Vector3[AroundBody],tabRate=new Vector3[AroundBody],tabAnchor=new Vector3[AroundBody];
        readonly Vector3[] lastTabVelocity=new Vector3[AroundBody];
        readonly Vector3[] priorRate=new Vector3[AroundBody];
        readonly Vector3[] priorLag=new Vector3[AroundBody];
        bool tabReady;
        // Continuous inner chiton. Each ring encloses both moving thigh
        // sections, opening over the leading knee instead of stretching
        // geometry independently on the two legs at the crotch.
        // Resolve each support ring against the same bent thigh used by
        // the visible leg. Slide toward the outer edge, even with a high knee.
        readonly Vector3[] skirtAxis=new Vector3[2];
        readonly float[] skirtLength2=new float[2];
        bool skirtFitted;
        Vector3 ClearThigh(Vector3 p,Vector3 outwards,int side,float margin=0){
            var segment=skirtAxis[side];
            float t=Mathf.Clamp01(Vector3.Dot(p-legRoots[side],segment)/skirtLength2[side]);
            var offset=p-(legRoots[side]+segment*t);
            // Maximum measured thigh is 116 mm, analytical profile <=113 mm.
            // Reject distant panels before evaluating the curved fit.
            float max=.1161f+margin;
            if(offset.sqrMagnitude>max*max)return p;
            float radius=.106f+margin-.033f*t+.007f*Bell((t-.42f)/.24f);
            if(skirtFitted)radius=Mathf.Lerp(radius,margin+LegClearance(side,t),.78f);
            float distance=offset.magnitude;
            if(distance>=radius)return p;
            var unit=distance>1e-5f?offset/distance:Vector3.zero;
            var normal=Vector3.Lerp(outwards,unit,Ramp(.12f,.73f,Vector3.Dot(outwards,unit))).normalized;
            float along=Vector3.Dot(offset,normal);
            float depth=Mathf.Sqrt(Mathf.Max(0,along*along+radius*radius-distance*distance))-along;
            return p+normal*Mathf.Min(depth,.052f);
        }
        void FitSkirt(){
            skirtFitted=HeroOn;
            for(int side=0;side<2;side++){
                skirtAxis[side]=knees[side]-legRoots[side];
                skirtLength2[side]=Mathf.Max(.0001f,skirtAxis[side].sqrMagnitude);
            }
            int join=skirtFitted?6:7;
            for(int row=0;row<join;row++){
                float t=(join-row)/(float)join;
                var left=Vector3.Lerp(legRoots[0],knees[0],.56f*t);
                var right=Vector3.Lerp(legRoots[1],knees[1],.56f*t);
                var half=(right-left)*.5f;
                var center=(left+right)*.5f;
                var span=new Vector3(half.x,0,half.z);
                float r=span.magnitude;
                Vector3 across=span/Mathf.Max(.015f,r);
                var belt=Vector3.zero;
                int pin=join*AroundBody;
                for(int i=0;i<AroundBody;i++)belt+=grid[pin+i];
                belt/=AroundBody;
                for(int i=0;i<AroundBody;i++){
                    float theta=i*2*Mathf.PI/AroundBody;
                    var ray=grid[pin+i]-belt;
                    ray.y=0;ray.Normalize();
                    float x=Vector3.Dot(ray,across);

                    float side=Mathf.Clamp(1.63f*x,-1,1);
                    float width=Mathf.Lerp(.125f,.119f,t)+.007f*Mathf.Cos(5*theta+.8f*t);
                    var radial=ray*width+span*(x*(1.39f-.39f*x*x));
                    var goal=center+radial;
                    goal.y+=Mathf.Lerp(.146f,-.011f,t)+side*half.y*.94f;
                    // The top is sewn into the belt and has no simulated slack.
                    var wrap=Vector3.Lerp(grid[pin+i]-Vector3.up*(t*(skirtFitted?.246f:.28f)),goal,Ramp(0,skirtFitted?.97f:.82f,t));
                    var shell=ClearThigh(ClearThigh(wrap,ray,0),ray,1);
                    grid[row*AroundBody+i]=Vector3.Lerp(wrap,shell,Ramp(0,.45f,t));
                }
            }
        }
        // Acceleration in each panel's moving frame, integrated in seconds.
        // Adjacent tabs interpolate these samples across their shared seam.
        void MoveTabs(){
            float dt=skinDelta;
            int level=Mathf.Clamp(Mathf.RoundToInt((cut.waist*.001f-Lower-DropLength*.81f)/Interval),0,Levels-1);
            float stiff=cut.cut==2||cut.cut==14?1.58f:cut.cut==1?1.15f:.91f;
            // Neighbours share a seam. Freeze the prior ring so the result never
            // depends on which side of the garment we happen to integrate first.
            System.Array.Copy(tabLag,priorLag,AroundBody);
            System.Array.Copy(tabRate,priorRate,AroundBody);
            float density=Mathf.Lerp(.89f,1.16f,fighter.stats.armor*.01f);
            stiff*=density;
            float seam=cut.cut==2?23:69;
            float hTotal=Mathf.Min(.11f,dt);
            for(int i=0;i<AroundBody;i++){
                var anchor=grid[level*AroundBody+i];
                var step=anchor-tabAnchor[i];
                if(!tabReady||dt>.35f||step.sqrMagnitude>.094f){
                    tabAnchor[i]=anchor;tabLag[i]=lastTabVelocity[i]=tabRate[i]=Vector3.zero;
                }else if(dt>0){
                    Vector3 speed=Vector3.Lerp(lastTabVelocity[i],Vector3.ClampMagnitude(step/dt,4),1-Mathf.Exp(-dt*31));
                    var mean=.5f*(priorLag[(i+AroundBody-1)%AroundBody]+priorLag[(i+1)%AroundBody]);
                    // Damp differential flutter without braking a swinging hem.
                    // Read both neighbours from the preceding frame.
                    var shear=.5f*(priorRate[(i+AroundBody-1)%AroundBody]+priorRate[(i+1)%AroundBody])-priorRate[i];
                    tabRate[i]+=Vector3.ClampMagnitude(shear,1.5f)*(1-Mathf.Exp(-hTotal*(cut.cut==2?1.6f:4.2f)));
                    var delta=speed-lastTabVelocity[i];
                    float weave=1+.14f*Mathf.Sin(i*1.72f+cut.cut);
                    tabRate[i]-=Vector3.ClampMagnitude(delta,.98f)*(.51f/stiff);
                    lastTabVelocity[i]=speed;tabAnchor[i]=anchor;
                    float bias=velocity*5.4f+flow*3;
                    var gust=new Vector3(-bias,Mathf.Abs(bias)*.43f+landingPulse*1.7f,turnLag*1.9f);
                    int steps=Mathf.CeilToInt(hTotal*120);
                    float h=hTotal/steps;
                    for(int j=0;j<steps;j++){
                        tabRate[i]+=(gust-tabLag[i]*(172*stiff*weave)+(mean-tabLag[i])*seam)*h;
                        tabRate[i]*=Mathf.Exp(-h*(7.75f+2*stiff));
                        var next=tabLag[i]+tabRate[i]*h;
                        const float limit=.077f;
                        if(next.sqrMagnitude>limit*limit){
                            var normal=next.normalized;
                            tabRate[i]-=normal*Mathf.Max(0,Vector3.Dot(tabRate[i],normal));
                            next=normal*limit;
                        }
                        tabLag[i]=next;
                    }
                }
            }
            tabReady=true;
        }
    }
}
