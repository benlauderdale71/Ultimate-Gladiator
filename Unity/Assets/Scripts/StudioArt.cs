using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace Gladiators {
    internal static class StudioArt {
        static readonly Dictionary<string,Texture2D> maps=new Dictionary<string,Texture2D>();
        static readonly Vector2[] palm=new Vector2[12];
        internal static BinaryReader Read(string key){
            var src=Resources.Load<TextAsset>("Studio/"+key);
            var data=src.bytes;
            Resources.UnloadAsset(src);
            return new BinaryReader(new MemoryStream(data));
        }
        internal static Texture2D Map(string key){
            if(maps.TryGetValue(key,out var previous)&&previous)return previous;
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,true,true){name=key,anisoLevel=4,filterMode=FilterMode.Trilinear};
            byte[] data;
            if(key=="Pores"){
                using(var joined=new MemoryStream(24000000)){
                    for(int i=0;i<6;i++)using(var piece=Read(i==0?key:key+i))
                        piece.BaseStream.CopyTo(joined);
                    data=joined.ToArray();
                }
            }else{
                var src=Resources.Load<TextAsset>("Studio/"+key);
                data=src.bytes;
                Resources.UnloadAsset(src);
            }
            if(!texture.LoadImage(data,true))throw new InvalidDataException(key);
            maps[key]=texture;
            return texture;
        }
        internal static void Bind(){
            using(var reader=Read("HandSections"))
                for(int i=0;i<palm.Length;i++)palm[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            foreach(string key in new[]{"Pores","Strands","Gloss","Twill","Linen","TwillN","LinenN","Hide","HideGrain","Noon"})
                Shader.SetGlobalTexture("_Studio"+key,Map(key));
        }
        // The unrigged reference includes an abducted thumb. Use the central
        // section envelope and preserve the existing thumb and grip clearance.
        internal static Vector4 Sculpt(Vector4 row,int j,bool glove){
            if(j==0||j>=10||palm[j].x<=0)return row;
            float w=(glove?.32f:.62f)*Mathf.Sin(j*Mathf.PI/10);
            float breadth=Mathf.Min(palm[j].x*.43f,.048f);
            row.z+=Mathf.Clamp(breadth-row.z,-.004f,.004f)*w;
            row.y+=Mathf.Clamp(palm[j].y*.43f-row.y,-.005f,.005f)*w;
            return row;
        }
        internal static void Release(){
            foreach(var tex in maps.Values)Object.Destroy(tex);
            maps.Clear();
        }
    }
    internal sealed partial class FighterView {
        // Align the GLB pair to the fitted bind-space soles before the existing
        // ankle matrices and toe flexion are evaluated. Preserve the GLB UVs.
        Vector2[] DressHedeby(ref Color32[] colors,ref int[] triangles){
            var origins=new Vector3[2];var axes=new Vector3[2];
            for(int s=0;s<2;s++){
                var sum=Vector3.zero;int count=0;
                for(int i=0;i<shoeBind.Length;i++)if(shoeSides[i]==s&&shoeBind[i].y<.04f){sum+=shoeBind[i];count++;}
                var center=sum/Mathf.Max(1,count);center.y=0;
                float xx=0,zz=0,xz=0;
                for(int i=0;i<shoeBind.Length;i++)if(shoeSides[i]==s&&shoeBind[i].y<.04f){
                    var d=shoeBind[i]-center;xx+=d.x*d.x;zz+=d.z*d.z;xz+=d.x*d.z;
                }
                float theta=.5f*Mathf.Atan2(2*xz,zz-xx);
                var axis=axes[s]=new Vector3(-Mathf.Sin(theta),0,-Mathf.Cos(theta));
                float lo=1,hi=-1;
                for(int i=0;i<shoeBind.Length;i++)if(shoeSides[i]==s&&shoeBind[i].y<.04f){
                    float t=Vector3.Dot(shoeBind[i]-center,axis);
                    lo=Mathf.Min(t,lo);hi=Mathf.Max(t,hi);
                }
                origins[s]=center+axis*((lo+hi)*.5f);
            }
            using(var r=StudioArt.Read("Hedeby")){
                int n=r.ReadInt32(),nt=r.ReadInt32();
                shoeBind=new Vector3[n];shoePose=new Vector3[n];shoeSides=new byte[n];
                colors=new Color32[n];triangles=new int[nt];var uv=new Vector2[n];
                for(int i=0;i<n;i++){
                    float x=r.ReadSingle(),y=r.ReadSingle(),z=r.ReadSingle();
                    uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    int m=(int)r.ReadSingle();int s=shoeSides[i]=(byte)r.ReadSingle();
                    var axis=axes[s];float lateral=x-(s==0?-.0835f:.0835f);
                    shoeBind[i]=origins[s]+Vector3.Cross(axis,Vector3.up)*(lateral*1.12f)+axis*((-z-.025f)*1.065f)+Vector3.up*(.002f+.975f*y);
                    colors[i]=m==0?new Color32(65,39,23,0):m==1?new Color32(140,78,45,2):new Color32(95,55,31,1);
                }
                for(int i=0;i<nt;i++)triangles[i]=r.ReadInt32();
                return uv;
            }
        }
    }
}
