using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        Mesh shoes;
        MeshRenderer bootRenderer;
        Material bootMaterial;
        Vector3[] shoeBind,shoePose;
        byte[] shoeSides;
        float[] shoeToe;
        float shoeCut;
        readonly Matrix4x4[] bootRows=new Matrix4x4[14];
        readonly float[] bootLow=new float[2];
        internal int ShoeVertices=>shoeBind==null?0:shoeBind.Length;
        internal float ShoeLow {get;private set;}
        Vector2[] bootPattern;
        // Read the low heel and toe vertices after the full animation,
        // including boot rows and the last stage of foot planting.
        internal float SoleAngle(int side){
            var heel=Vector3.zero;var toe=Vector3.zero;int h=0,t=0;
            if(shoePose!=null){
                for(int i=0;i<shoePose.Length;i++){
                    if(shoeSides[i]!=side||shoeBind[i].y>.046f)continue;
                    if(bootPattern[i].y<.13f){heel+=shoePose[i];h++;}
                    if(bootPattern[i].y>.87f){toe+=shoePose[i];t++;}
                }
            }else{
                var fit=footwear[side];
                foreach(int j in soles[side]){
                    float depth=Vector3.Dot(rest[j]-fit.center,fit.axis)/fit.length;
                    if(depth<-.26f){heel+=points[j];h++;}
                    if(depth>.26f){toe+=points[j];t++;}
                }
            }
            if(h==0||t==0)return float.NaN;
            var d=toe/t-heel/h;d.y=0;
            return d.sqrMagnitude>.0025f?Vector3.SignedAngle(Vector3.right,d,Vector3.up):float.NaN;
        }
        void MakeShoes(){
            if(fighter.Rig==7)return;
            using(var reader=DesktopAssets.Reader("Lasts")){
                if(reader.ReadInt32()!=0x5453414c)throw new System.IO.InvalidDataException("Footwear signature");
                reader.BaseStream.Position=4+fighter.Rig*4;
                reader.BaseStream.Position=reader.ReadInt32();
                int n=reader.ReadInt32(),count=reader.ReadInt32();
                shoeCut=reader.ReadSingle();
                shoeBind=new Vector3[n];shoePose=new Vector3[n];
                var paint=new Color32[n];
                for(int i=0;i<n;i++)shoeBind[i]=Point(reader);
                for(int i=0;i<n;i++)paint[i]=new Color32(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                shoeSides=reader.ReadBytes(n);
                var tri=new int[count];
                for(int i=0;i<count;i+=3){
                    tri[i]=reader.ReadUInt16();tri[i+2]=reader.ReadUInt16();tri[i+1]=reader.ReadUInt16();
                }
                var historic=fighter.id==3?DressHedeby(ref paint,ref tri):null;
                shoes=new Mesh{name="Fitted footwear"};
                shoes.MarkDynamic();shoes.vertices=shoeBind;shoes.SetUVs(1,shoeBind);
                FitPattern();
                if(historic!=null)shoes.uv3=historic;
                shoes.colors32=paint;shoes.triangles=tri;
                shoes.bounds=new Bounds(Vector3.up,new Vector3(5,4,4));
                bootMaterial=new Material(Resources.Load<Shader>("BootLeather"));
                bootMaterial.SetFloat("_Hedeby",historic!=null?1:0);
                var child=DesktopAssets.Part(root,"Footwear",shoes,bootMaterial);
                bootRenderer=child.GetComponent<MeshRenderer>();
            }
        }
        void FitPattern(){
                if(!shoes)return;
                int n=shoeBind.Length;
                // Store metres across the last and heel-to-toe position. A scan's
                // rest-space yaw can differ markedly between the two shoes.
                var pattern=bootPattern=new Vector2[n];
                shoeToe=new float[n];
                for(int s=0;s<2;s++){
                    var axis=footwear[s].axis;
                    if(axis.sqrMagnitude<.5f)axis=Vector3.back;
                    Vector3 lateral=Vector3.Cross(axis,Vector3.up);
                    float start=1,end=-1,min=1,max=-1;
                    for(int i=0;i<n;i++)if(shoeSides[i]==s&&shoeBind[i].y<.068f){
                        float distance=Vector3.Dot(axis,shoeBind[i]),x=Vector3.Dot(lateral,shoeBind[i]);
                        start=Mathf.Min(start,distance);end=Mathf.Max(end,distance);
                        min=Mathf.Min(min,x);max=Mathf.Max(max,x);
                    }
                    for(int i=0;i<n;i++)if(shoeSides[i]==s){
                        float d=Vector3.Dot(axis,shoeBind[i]);
                        float fraction=Mathf.InverseLerp(start,end,d);
                        pattern[i]=new Vector2(Vector3.Dot(lateral,shoeBind[i])-(min+max)*.5f,fraction);
                        shoeToe[i]=Mathf.Max(0,fraction-.62f)*(end-start)*Ramp(.57f,.78f,fraction);
                    }
                }
                shoes.uv=pattern;
        }
        // Save these before the arm solver reuses its matrix scratchpad.
        void CacheBootRows(){
            if(shoeBind==null)return;
            for(int s=0;s<2;s++)System.Array.Copy(rows,s*33,bootRows,s*7,7);
        }
        readonly float[] soleExtra=new float[2],heelBed=new float[2],ballBed=new float[2];
        void SizeBoots(){
            for(int s=0;s<2;s++){
                float a=5,b=-5;
                var along=footwear[s].heading;
                for(int i=0;i<shoePose.Length;i++){
                    if(shoeSides[i]!=s||shoeBind[i].y>.055f)continue;
                    float d=Vector3.Dot(shoePose[i],along);
                    a=Mathf.Min(a,d);b=Mathf.Max(b,d);
                }
                // Keep the heel counter in place. Recover foreshortening at
                // the toe box only while the foot is supporting weight.
                float load=Ramp(.098f,.023f,bootLow[s]+floorY);
                if(engaged&&dynamicPose&&support[s].sweeping)load=0;
                float target=fighter.Rig==2?.285f:fighter.Rig>=18?.248f:.263f;
                soleExtra[s]=fighter.Rig==0||b-a<.125f?0:load*Mathf.Clamp(target-(b-a),0,.049f);
                heelBed[s]=load*Mathf.Clamp(heelBed[s]-bootLow[s],0,.016f);
                ballBed[s]=load*Mathf.Clamp(ballBed[s]-bootLow[s],0,.019f);
            }
        }
        void PoseShoes(){
            if(shoeBind==null||sourcePose)return;
            bootLow[0]=bootLow[1]=heelBed[0]=heelBed[1]=ballBed[0]=ballBed[1]=100;
            for(int i=0;i<shoeBind.Length;i++){
                var p=shoeBind[i];int side=shoeSides[i];
                float t=p.y*32;int row=(int)t;
                int k=side*7+row;
                var local=Blend(bootRows[k],bootRows[k+1],t-row).MultiplyPoint3x4(new Vector3(p.x,0,p.z));
                if(engaged&&dynamicPose){
                    var leg=support[side];
                    if(leg.sweeping)local=leg.sweep.MultiplyPoint3x4(local);
                    local+=LegOffset(side,p.y,0,Ramp(.12f,.49f,p.y));
                    if(!leg.down&&shoeCut>.05f){
                        float lift=.14f*leg.flex*shoeToe[i];
                        local.y+=lift;
                        local-=footwear[side].heading*(.07f*leg.flex*lift);
                    }
                    if(leg.fit>0){
                        // Seat the high rim of the boot around the shin.
                        // The soles and toe caps remain completely rigid.
                        var anchor=leg.fittedShoe.MultiplyPoint3x4(p);
                        float turn=CuffTurn(p.y);
                        if(turn>0){
                            var ankle=bindPoints[side==0?17:11];
                            var q=Quaternion.Slerp(leg.fittedTurn,leg.fittedShin,turn);
                            anchor=leg.fittedFoot+q*(p-ankle);
                        }
                        local=Vector3.Lerp(local,anchor,leg.fit);
                    }
                }
                if(bootPattern[i].y<.27f)heelBed[side]=Mathf.Min(heelBed[side],local.y);
                if(bootPattern[i].y>.60f)ballBed[side]=Mathf.Min(ballBed[side],local.y);
                shoePose[i]=local;
                bootLow[side]=Mathf.Min(bootLow[side],local.y);
            }
            // Match the actual contact patch, including in the air. Never snap
            // a raised foot to the floor and never move the combat skeleton.
            SizeBoots();
            ShoeLow=10;
            for(int side=0;side<2;side++){
                float adjust=Mathf.Clamp(soleCenters[side].y-bootLow[side],-.045f,.045f);
                bootLow[side]=adjust;
            }
            for(int i=0;i<shoeBind.Length;i++){
                int s=shoeSides[i];float t=bootPattern[i].y;
                float sole=Ramp(.15f,.064f,shoeBind[i].y);
                shoePose[i]+=footwear[s].heading*(soleExtra[s]*sole*Ramp(.28f,1,t));
                float seat=Mathf.Lerp(heelBed[s],ballBed[s],Ramp(.27f,.60f,t));
                shoePose[i].y+=sole*bootLow[s];
                float room=Mathf.Max(0,shoePose[i].y-soleCenters[s].y);
                shoePose[i].y-=Mathf.Min(room,seat*Ramp(.09f,.025f,shoeBind[i].y));
                ShoeLow=Mathf.Min(ShoeLow,shoePose[i].y+floorY);
            }
        }
        void UploadShoes(){
            if(!shoes)return;
            shoes.SetVertices(shoePose);shoes.RecalculateNormals();
        }
        void ReleaseShoes(){
            if(shoes)Object.Destroy(shoes);
            if(bootMaterial)Object.Destroy(bootMaterial);
        }
    }
}
