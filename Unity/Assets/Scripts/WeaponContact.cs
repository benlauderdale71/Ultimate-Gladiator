using UnityEngine;
namespace Gladiators
{
    // In fighter space. The rendered prop, including any correction after
    // capture, is the single reference for the fingers and the off hand.
    internal struct HandleSection {
        internal Vector3 center,axis;
        internal float radius,low,high;
        // A bevelled stock is wider across its corners than across its flats.
        internal Vector3 across;
        internal float halfWidth,halfDepth;
        internal float RadiusAt(Vector3 radial,float distance){
            if(halfWidth<=0||distance<.000001f)return radius;
            float x=Mathf.Abs(Vector3.Dot(radial,across))/distance;
            float y=Mathf.Abs(Vector3.Dot(radial,Vector3.Cross(axis,across)))/distance;
            float flat=Mathf.Min(halfWidth/Mathf.Max(x,.00001f),halfDepth/Mathf.Max(y,.00001f));
            return Mathf.Min(flat,(halfWidth+halfDepth-.0036f)/Mathf.Max(.001f,x+y));
        }
        internal float Gap(Vector3 point){
            float t=Vector3.Dot(point-center,axis);
            var v=point-center-t*axis;
            float r=v.magnitude;
            float end=Mathf.Max(Mathf.Max(low-t,t-high),0);
            float side=r-RadiusAt(v,r);
            return end>0?Mathf.Sqrt(Mathf.Max(0,side)*Mathf.Max(0,side)+end*end):Mathf.Abs(side);
        }
        internal bool active=>radius>0;
        internal Vector3 At(Vector3 p)=>center+axis*Vector3.Dot(p-center,axis);
        // Use a common separation direction through neighbouring rings, so a
        // shaft cannot split the sleeve into two lips when it crosses the centre.
        // The wrist and elbow still drive the bind, with compression local to
        // the finite section of shaft. Keep motion continuous near both ends.
        internal Vector3 ClearArm(Vector3 p,Vector3 wrist,Vector3 elbow){
            if(!active)return p;
            float t=Vector3.Dot(p-center,axis);
            float end=Mathf.Min(t-low,high-t);
            if(end<=-.035f)return p;
            Vector3 radial=p-(center+axis*t);
            float span=radial.sqrMagnitude;
            float influence=radius+.046f;
            if(span>=influence*influence)return p;
            var fore=elbow-wrist;
            float u=Mathf.Clamp01(Vector3.Dot(p-wrist,fore)/Mathf.Max(.0001f,fore.sqrMagnitude));
            var spine=wrist+u*fore;
            var towards=spine-At(spine);
            var atWrist=wrist-At(wrist);
            if(towards.sqrMagnitude<.0009f){
                var guide=atWrist.normalized;
                towards+=guide*(.032f*(1-Mathf.Clamp01(towards.magnitude/.030f)));
            }
            var outDir=towards.normalized;
            if(outDir.sqrMagnitude<.5f)outDir=Vector3.Cross(axis,Mathf.Abs(axis.y)<.88f?Vector3.up:Vector3.forward).normalized;
            var bend=Vector3.Cross(axis,outDir);
            float x=Vector3.Dot(radial,outDir),y=Vector3.Dot(radial,bend);
            float bound=(halfWidth>0?Mathf.Sqrt(halfWidth*halfWidth+halfDepth*halfDepth):radius)+.0016f;
            float band=Mathf.Clamp01(1-Mathf.Abs(y)/(bound+.032f));
            float needed=Mathf.Max(0,bound-x);
            float move=needed*band*band*(3-2*band);
            if(Mathf.Abs(y)<bound)move=Mathf.Max(move,Mathf.Sqrt(bound*bound-y*y)-x);
            float w=Mathf.Clamp01(1+end/.035f);
            float fade=Mathf.Clamp01((influence-Mathf.Sqrt(span))/.026f);
            // Avoid dragging the far side across a prop when a blade grazes a
            // thick sleeve. Compress the nearest side around the tangent.
            float blend=w*w*(3-2*w)*fade*fade*(3-2*fade);
            if(move>.032f){
                var away=span>.0000001f?radial/Mathf.Sqrt(span):outDir;
                var contact=away*Mathf.Max(0,bound-Mathf.Sqrt(span));
                var delta=Vector3.Lerp(outDir*move,contact,Mathf.SmoothStep(0,1,(move-.032f)/.017f));
                var lifted=radial+delta;
                if(lifted.sqrMagnitude<bound*bound)delta=(lifted.sqrMagnitude>.0000001f?lifted.normalized:outDir)*bound-radial;
                return p+delta*blend;
            }
            return p+outDir*(move*blend);
        }
        internal float Depth(Vector3 p){
            float t=Vector3.Dot(p-center,axis);
            if(t<low||t>high)return 0;
            var delta=p-center-t*axis;
            float length=delta.magnitude;
            return Mathf.Max(0,RadiusAt(delta,length)-length);
        }
    }

    public sealed partial class Equipment
    {
        internal bool SecondaryActive=>spare&&spare.gameObject.activeSelf;
        internal bool InHand=>main.gameObject.activeSelf||SecondaryActive;
        bool Pole=>number==7||number==10||number==24||number==42;
        internal bool DoubleGrip=>!SecondaryActive&&InHand&&(Pole||id==1||id==5||id==11||id==13||id==18);
        internal float HandleRadius {
            get{
                if(SecondaryActive){
                    if(Pistol)return number==45||number==69||number==112?.0245f:.0315f;
                    if(PlainsKit&&(TradeAxe||Hardwood))return .0176f;
                    if(id==3||id==13)return .0222f;
                    if(id==11)return .027f;
                    return id==18?.019f:.016f;
                }
                if(PlainsKit)return BeltBlade?.0185f:TradeAxe?.018f:Hardwood?.019f:.017f;
                if(PeriodLength>0)return number==45||number==65||number==69||number==70?.018f:.020f;
                if(id==2)return Campaign?.019f:.0225f;
                if(id==3)return .0222f;
                if(id==1||id==14||id==18)return .0205f;
                if(id==11)return .0205f;
                return .019f;
            }
        }
        // Grip ranges exclude the pommel, guard, head and sharpened edge.
        internal HandleSection Contact(int side,Vector3 hint){
            var mount=grip.parent;
            var q=mount.localRotation;
            var origin=mount.localPosition;
            if(side==1&&HasShield){
                Transform anchor=shield.parent;
                Vector3 hand=anchor.localPosition+anchor.localRotation*(shield.localPosition+V(0,0,-.119f));
                return new HandleSection{center=hand,axis=anchor.localRotation*Vector3.up,radius=id==0?.0175f:.016f,low=-.093f,high=.093f};
            }
            if(!InHand)return default;
            if(RifleActive){
                if(side==1){
                    var at=Quaternion.Inverse(q)*(hint-origin);
                    at.x=0;at.y=Campaign?.056f:.084f;
                    at.z=Mathf.Clamp(at.z,-.40f,Campaign?-.16f:-.23f);
                    return new HandleSection{center=origin+q*at,axis=q*Vector3.forward,radius=Campaign?.028f:.0265f,low=-.086f,high=.086f,across=q*Vector3.right,halfWidth=Campaign?.0275f:.0255f,halfDepth=Campaign?.0275f:.026f};
                }
                var p=Campaign?V(0,-.012f,-.041f):V(0,-.011f,-.003f);
                return new HandleSection{center=origin+q*p,axis=q*Quaternion.Euler(Campaign?18:-13,0,0)*Vector3.up,radius=Campaign?.029f:.025f,across=q*Vector3.right,halfWidth=Campaign?.025f:.022f,halfDepth=Campaign?.0315f:.027f,low=Campaign?-.0625f:-.0685f,high=Campaign?.0625f:.0685f};
            }
            var axis=q*Vector3.up;
            if(side==1){
                if(!DoubleGrip)return default;
                float at=Vector3.Dot(hint-origin,axis);
                if(number==7||number==10)at=Mathf.Clamp(at,.245f,.452f);
                else if(number==24||number==42)at=Mathf.Clamp(at,-.36f,-.122f);
                else if(id==11||id==18)at=at<0?Mathf.Clamp(at,-.37f,-.13f):Mathf.Clamp(at,.14f,.56f);
                else at=Mathf.Clamp(at,-.151f,-.101f);
                return new HandleSection{center=origin+at*axis,axis=axis,radius=Pole?.016f:id==11?.019f:id==1||id==18?.0205f:.019f,low=-.065f,high=.065f};
            }
            if(SecondaryActive&&Pistol){
                bool compact=number==45||number==69||number==112;
                origin+=q*V(0,compact?-.01f:-.0065f,-.015f);
                axis=q*V(0,1,compact?.275f:.316f).normalized;
            }
            float tail=.075f,head=.071f;
            if(SecondaryActive){
                if(Pistol){tail=.068f;head=.067f;}
                else if(PlainsKit&&(TradeAxe||Hardwood)){tail=.149f;head=.277f;}
                else if(id==3||id==13){tail=.106f;head=.287f;}
                else if(id==11){tail=.025f;head=.047f;}
                else if(id!=18&&id!=1&&id!=14){tail=id==10?.261f:id==6?.579f:.49f;head=.39f;}
            }else if(PlainsKit){
                tail=BeltBlade?.101f:TradeAxe?.149f:Hardwood?.135f:id==7?.392f:.57f;
                head=BeltBlade?.079f:Hardwood?.13f:FieldLength-.14f;
            }else if(PeriodLength<=0){
                if(Pole||id==0||id==9||id==17||id==7){
                    tail=id==5?.49f:id==9?.82f:id==7?.286f:id==17?.53f:.767f;
                    head=Reach[id]-(id==7?.32f:.29f);
                }else if(id==3){tail=.184f;head=.48f;}
                else if(id==11||id==18){tail=number==35?.59f:.46f;head=.53f;}
                else if(id==10){tail=.135f;head=number==29?.6f:.094f;}
                else if(DoubleGrip)tail=.205f;
            }
            return new HandleSection{center=origin,axis=axis,radius=HandleRadius,low=-tail,high=head};
        }

        // Section of the other weapon crossing this arm. With two hands on
        // the same pole the off hand uses its own measured bore in the palm.
        internal HandleSection OtherHandle(int side){
            if(side==0)return HasShield?Contact(1,left.localPosition):default;
            var shaft=Contact(0,right.localPosition);
            if(DoubleGrip)shaft.radius=Mathf.Min(.017f,shaft.radius);
            return shaft;
        }
        // Deflect a free guard as a whole before solving the elbow, including
        // blades between grip and tip. The attack socket is never redirected.
        internal Vector3 ReserveHand(Vector3 point,Vector3 shoulder){
            if(!InHand||RifleActive)return point;
            var m=grip.parent;var q=m.localRotation;
            var origin=m.localPosition;
            var near=Contact(0,origin);
            float t=Mathf.Clamp(Vector3.Dot(point-near.center,near.axis),near.low,near.high);
            var offset=point-(near.center+t*near.axis);
            float separation=.064f+near.radius;
            if(!SecondaryActive){
                var prev=origin+q*EdgeAt(0);
                for(int j=1;j<=6;j++){
                    var next=origin+q*EdgeAt(j/6f);
                    var edge=next-prev;
                    var u=Mathf.Clamp01(Vector3.Dot(point-prev,edge)/Mathf.Max(.000001f,edge.sqrMagnitude));
                    var d=point-(prev+edge*u);
                    if(d.sqrMagnitude<offset.sqrMagnitude){offset=d;separation=.086f;}
                    prev=next;
                }
            }
            float length=offset.magnitude;
            if(length>=separation)return point;
            var safe=Vector3.ProjectOnPlane(shoulder-origin,near.axis).normalized;
            var away=(offset+safe*(.017f*Mathf.Clamp01(1-length/.024f))).normalized;
            return point+away*(separation-length);
        }
        // Leave the outer silhouette, creases and nail beds intact. The inner
        // pad conforms to the actual wrap. The heel lies behind the shaft.
        void FormPads(int side,int start,float bore){
            float breadth=id==3?1.338f:id==5||id==13?1.085f:1.038f;
            for(int i=start;i<vertices.Count;i++){
                var p=vertices[i];
                float r=Mathf.Sqrt(p.x*p.x+p.z*p.z);
                float depth=id==3?1.31f:1.032f;
                p.y*=breadth;
                float pad=Mathf.Max(0,r-bore);
                float surface=bore+.00055f+pad*depth;
                if(r>.00001f){
                    p.x*=surface/r;
                    p.z*=surface/r;
                }else p.z=bore+.00055f;
                vertices[i]=p;
            }
        }
        // Cache the authored glove. Refit only on a change of equipment,
        // keeping the outer palm almost stationary when the grip is thinner.
        readonly float[] gloveBore=new float[2],currentBore=new float[2];
        readonly Vector3[][] shaped=new Vector3[2][];
        void RefitBore(int side,Transform palm,float radius){
            float baseRadius=gloveBore[side];
            if(Mathf.Abs(currentBore[side]-radius)<.0001f)return;
            var m=palm.GetComponent<MeshFilter>().sharedMesh;
            var rest=shaped[side]??(shaped[side]=m.vertices);
            var adjusted=new Vector3[rest.Length];
            for(int i=0;i<adjusted.Length;i++){
                var v=rest[i];float r=Mathf.Sqrt(v.x*v.x+v.z*v.z);
                float pad=Mathf.SmoothStep(1,0,Mathf.InverseLerp(.002f,.047f,r-baseRadius));
                float shift=(radius-baseRadius)*(.22f+.78f*pad);
                float ratio=Mathf.Max(radius+.00055f,r+shift)/Mathf.Max(.0001f,r);
                adjusted[i]=new Vector3(v.x*ratio,v.y,v.z*ratio);
            }
            m.vertices=adjusted;m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            var block=new MaterialPropertyBlock();
            block.SetVector("_GripShade",new Vector4(0,radius,id==3?.058f:.045f,0));
            palm.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            currentBore[side]=radius;
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            closedSites[side]=adjusted;
#endif
        }
        readonly Mesh[] bindingMesh=new Mesh[2];
        readonly Vector3[][] bindingRest=new Vector3[2][],bindingPose=new Vector3[2][];
        readonly bool[] bindingBent=new bool[2];
        void SeatBinding(int side,Transform palm,Transform cuff,Quaternion relative){
            var grip=Contact(side,palm.parent.localPosition);
            bool held=grip.active&&!RifleActive;
            relative=held?Quaternion.RotateTowards(Quaternion.identity,relative,44):relative;
            cuff.localRotation=relative;
            if(!held&&!bindingBent[side])return;
            var mesh=bindingMesh[side];
            if(!mesh){
                mesh=bindingMesh[side]=cuff.GetComponent<MeshFilter>().sharedMesh;
                mesh.MarkDynamic();
                bindingRest[side]=mesh.vertices;
                bindingPose[side]=(Vector3[])bindingRest[side].Clone();
            }
            // Cut the inner lip against the tangent to the handle, leaving
            // the rest of the wrist free to pitch toward the sleeve.
            var normal=Vector3.ProjectOnPlane(relative*Vector3.forward,Vector3.up).normalized;
            var inward=Quaternion.Inverse(relative)*normal;
            var src=bindingRest[side];var dst=bindingPose[side];
            bool moved=false;
            for(int i=0;i<src.Length;i++){
                var p=src[i];
                float depth=held?grip.radius+.001f-Vector3.Dot(p,inward):0;
                if(depth>0){p+=depth*inward;moved=true;}
                dst[i]=p;
            }
            if(moved||bindingBent[side]){
                mesh.vertices=dst;mesh.RecalculateNormals();mesh.RecalculateBounds();
            }
            bindingBent[side]=moved;
        }
        void LockGlove(int side,Transform palm,ref Quaternion target){
            var mount=palm.parent;
            var line=Contact(side,mount.localPosition);
            palm.localPosition=Vector3.zero;
            if(!line.active||RifleActive)return;
            RefitBore(side,palm,line.radius);
            var inv=Quaternion.Inverse(mount.localRotation);
            var axis=inv*line.axis;
            if(Vector3.Dot(target*Vector3.up,axis)<0)axis=-axis;
            // Keep the bore coaxial even as the arm rolls or the sword changes
            // direction. Tilt is taken up by the separate wrist closure.
            axis.Normalize();
            var forward=Vector3.ProjectOnPlane(target*Vector3.forward,axis);
            if(forward.sqrMagnitude<.00001f)forward=Vector3.Cross(target*Vector3.right,axis);
            target=Quaternion.LookRotation(forward.normalized,axis).normalized;
            palm.localPosition=inv*(line.center-mount.localPosition);
        }
    }
}
