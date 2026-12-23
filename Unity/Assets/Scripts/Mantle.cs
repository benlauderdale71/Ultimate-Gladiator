using UnityEngine;
using Object=UnityEngine.Object;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        const int pleats=33,mantleRows=29;
        Mesh train;
        Material wool;
        Transform pin;
        Vector3[] folds,mantleNormals;
        Vector4[] mantleTangents;
        float[] swayRows,swings;
        int[] anchorPoints;
        Vector3 priorAnchor;
        bool mantleAnchorReady;

        void Tailor(){
            int id=fighter.id;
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
            swayRows=new float[mantleRows];swings=new float[mantleRows];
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
            wool.SetFloat("_Role",id);
            pin=DesktopAssets.Part(root,"Woven mantle",train,wool);
        }
        void DrapeMantle(){
            if(!train)return;
            bool visible=!gearHidden&&!classic&&!illustrated;
            if(pin.gameObject.activeSelf!=visible)pin.gameObject.SetActive(visible);
            if(!visible){
                // Hidden garments do not keep a stale collar sample or velocity.
                mantleAnchorReady=false;
                return;
            }
            // Take the pin from the final deformed collar, after recoil and
            // neck correction. The lagging hem is driven by its acceleration.
            Vector3 anchor=Vector3.zero;
            foreach(int i in anchorPoints)anchor+=points[i];
            anchor/=anchorPoints.Length;
            anchor+=new Vector3(-.048f,.055f,.025f);
            float dt=Mathf.Max(0,skinDelta);
            if(!mantleAnchorReady||dt>.12f){
                System.Array.Clear(swings,0,mantleRows);System.Array.Clear(swayRows,0,mantleRows);
                priorAnchor=anchor;dt=0;
                mantleAnchorReady=true;
            }
            int count=Mathf.Max(1,Mathf.CeilToInt(dt*120));
            float h=dt/count;
            float speed=Mathf.Clamp((anchor.x-priorAnchor.x)/Mathf.Max(dt,.008f)+velocity,-2,2);
            priorAnchor=anchor;
            for(int k=0;k<count&&h>0;k++){
                for(int j=1;j<mantleRows;j++){
                    float t=j/(mantleRows-1f);
                    float wind=.078f*Mathf.Sin(time*4-t*5+fighter.id)+.031f*Mathf.Sin(time*7.2f-t*9);
                    float force=t*(wind-.21f*speed-.098f*flow);
                    float tension=swayRows[j-1]+swayRows[Mathf.Min(mantleRows-1,j+1)]-2*swayRows[j];
                    swings[j]+=h*(47*(force-swayRows[j])+440*tension-9*swings[j]);
                }
                for(int j=1;j<mantleRows;j++){
                    float relative=swayRows[j]+h*swings[j]-swayRows[j-1];
                    float limited=Mathf.Clamp(relative,-.022f,.022f);
                    swayRows[j]=swayRows[j-1]+limited;
                    // A constrained row must not retain the outward relative
                    // velocity that is trying to stretch it. Remove only that
                    // component; inward release and existing damping still act.
                    if((relative-limited)*(swings[j]-swings[j-1])>0)
                        swings[j]=swings[j-1];
                }
            }
            int id=fighter.id;
            float length=id==13?.79f:id==12?.88f:id==9?.95f:1.06f;
            float width=id==13?.69f:id==12?.84f:1;
            for(int j=0;j<mantleRows;j++){
                float t=j/(mantleRows-1f),open=1-Mathf.Exp(-5*t);
                float drag=swayRows[j];
                float billow=Mathf.Sin(t*3.14f);
                float back=.205f*open+.19f*t+.042f*billow-drag;
                float fall=Mathf.Min(length,Mathf.Max(.06f,anchor.y-.088f))*t;
                float lift=Mathf.Min(.70f*fall,.102f*open+.39f*Mathf.Max(0,-drag));
                for(int c=0;c<pleats;c++){
                    float u=2*c/(pleats-1f)-1;
                    float wave=u*13+1.5f*t+Mathf.Sin(time*4-t*5+u*3)*t;
                    float seam=.044f*Mathf.Sin(wave)+.012f*Mathf.Sin(wave*2.4f);
                    float x=-back+u*(.061f+.123f*t)*width+seam*open;
                    float y=-fall+lift+.035f*t*u*u+.038f*Mathf.Sin(time*5+u*4)*t*t;
                    float z=u*(.142f+.128f*open)*width+.12f*open+.055f*t*flow+.024f*Mathf.Cos(wave)*open;
                    var v=anchor+new Vector3(x,y,z);
                    v.y=Mathf.Max(.022f,v.y);
                    folds[j*pleats+c]=v;
                }
            }
            // Use the actual deformed cloth grid, not triangle-diagonal
            // weighting, for smooth lighting along the two woven axes.
            for(int j=0;j<mantleRows;j++)for(int c=0;c<pleats;c++){
                int i=j*pleats+c;
                var across=folds[j*pleats+Mathf.Min(pleats-1,c+1)]-folds[j*pleats+Mathf.Max(0,c-1)];
                var along=folds[Mathf.Min(mantleRows-1,j+1)*pleats+c]-folds[Mathf.Max(0,j-1)*pleats+c];
                var n=PoseNormal(Vector3.Cross(across,along),mantleNormals[i].sqrMagnitude>0?mantleNormals[i]:Vector3.right);
                var t=PoseNormal(Vector3.ProjectOnPlane(across,n),Vector3.Cross(along,n));
                // If both grid derivatives collapsed, choose a perpendicular
                // axis so the double-sided material still gets a valid frame.
                if(Mathf.Abs(Vector3.Dot(t,n))>.001f)
                    t=PoseNormal(Vector3.Cross(n,Mathf.Abs(n.y)<.9f?Vector3.up:Vector3.right),Vector3.forward);
                mantleNormals[i]=n;
                mantleTangents[i]=new Vector4(t.x,t.y,t.z,1);
            }
            train.SetVertices(folds);train.SetNormals(mantleNormals);train.SetTangents(mantleTangents);
        }
        internal bool MantleReady(){
            int id=fighter.id;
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
