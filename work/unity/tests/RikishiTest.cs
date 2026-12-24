using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        float time,effort,floorY;
        static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        sealed partial class FieldBody {
            readonly int identity=51;
            Vector3[] source,normal,world,portrait,shading,bind;
            Vector3[] trailing=new Vector3[3];
            Matrix4x4[] transform;
            int hips,chest,spine,spine1;
            int[] leg,arm;
            byte[] weights,joints;
            bool falling;
            static Vector3 Read(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
            static void Main(){new FieldBody().Run();}
            static void Check(bool ok,string why){if(!ok)throw new InvalidDataException(why);}
            void Run(){
                int count;
                var armIds=new HashSet<int>();
                Vector2[] uv;int[] triangles;
                using(var r=new BinaryReader(File.OpenRead("Unity/Assets/StreamingAssets/Expansion/51.bytes"))){
                    Check(r.ReadUInt32()==0x31505247 && r.ReadInt32()==51,"Incorrect fighter");
                    count=r.ReadInt32();int n=r.ReadInt32(),bones=r.ReadInt32();
                    var ids=new Dictionary<string,int>();
                    bind=new Vector3[bones];transform=new Matrix4x4[bones];
                    for(int i=0;i<bones;i++){
                        ids.Add(r.ReadString(),i);bind[i]=Read(r);
                        transform[i]=Matrix4x4.identity;
                    }
                    foreach(string arm in new[]{"RightArm","LeftArm","RightForeArm","LeftForeArm"})armIds.Add(ids[arm]);
                    hips=ids["Hips"];chest=ids["Spine2"];spine=ids["Spine"];spine1=ids["Spine1"];
                    leg=new[]{ids["RightUpLeg"],ids["LeftUpLeg"]};
                    arm=new[]{ids["RightArm"],ids["LeftArm"]};
                    source=new Vector3[count];normal=new Vector3[count];world=new Vector3[count];uv=new Vector2[count];
                    for(int i=0;i<count;i++)source[i]=Read(r);
                    for(int i=0;i<count;i++)normal[i]=Read(r);
                    for(int i=0;i<count;i++)uv[i]=new Vector2(r.ReadSingle(),1-r.ReadSingle());
                    joints=r.ReadBytes(count*4);weights=r.ReadBytes(count*4);
                    triangles=new int[n];
                    for(int i=0;i<n;i+=3){triangles[i]=r.ReadUInt16();triangles[i+2]=r.ReadUInt16();triangles[i+1]=r.ReadUInt16();}
                }
                var before=(Vector3[])source.Clone();
                var originalUV=(Vector2[])uv.Clone();
                triangles=CleanShells(triangles);
                FitRikishi(triangles);
                int facePoints=0,changed=0;
                float sculpt=0;
                for(int i=0;i<count;i++){
                    var p=before[i];
                    float d=(source[i]-p).magnitude;
                    if(d>.0005f){changed++;if(p.y>1.38f&&Mathf.Abs(p.x)<.18f)facePoints++;}
                    sculpt=Mathf.Max(sculpt,d);
                    if(Mathf.Abs(p.x)>.6f||p.y<.6f)Check(d<1e-6f,"Sculpt moved a hand or leg");
                }
                Check(changed>500 && facePoints>400 && sculpt<.035f,"Missing or excessive surface displacement");
                int staticFold=0;
                for(int i=0;i<triangles.Length;i+=3){
                    int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
                    var prev=Vector3.Cross(before[b]-before[a],before[c]-before[a]);
                    var actual=Vector3.Cross(source[b]-source[a],source[c]-source[a]);
                    if(prev.sqrMagnitude>1e-11f&&Vector3.Dot(prev,actual)<0){
                        staticFold++;
                        if(staticFold<6)Console.WriteLine($"Sculpt fold {before[a]:F4} {before[b]:F4} {before[c]:F4}");
                    }
                }
                Check(staticFold==0,"Sculpture reversed scan triangles");
                FitWrap();
                var faces=new List<int>(triangles);var shade=new Color32[count];
                var regions=new List<Vector4>(count);
                for(int i=0;i<count;i++){
                    float limb=0;
                    for(int k=4*i;k<4*i+4;k++)if(armIds.Contains(joints[k]))limb+=weights[k]/255f;
                    regions.Add(new Vector4(0,0,0,limb));
                }
                portrait=(Vector3[])source.Clone();shading=(Vector3[])normal.Clone();
                CutSinglet(faces,ref uv,ref shade,regions);
                int size=portrait.Length;
                Check(uv.Length==size&&shade.Length==size&&regions.Count==size&&shading.Length==size,"Misaligned vertex streams");
                for(int i=0;i<count;i++)Check(uv[i].Equals(originalUV[i]),"UV moved");
                Check(size>count+100 && size<40000 && faces.Count%3==0,"Unexpected density");
                var flat=(Vector3[])portrait.Clone();var normals=(Vector3[])shading.Clone();
                var v=new FighterView();
                var lookup=new Dictionary<Vector3,int>();var pairs=new List<(int,int)>();
                for(int j=0;j<size;j++){
                    if(lookup.TryGetValue(flat[j],out int old))pairs.Add((old,j));
                    else lookup.Add(flat[j],j);
                }
                int inversions=0;float peak=0,seam=0,minArea=1,maxArea=1;
                var previous=new Vector3[size];float motion=0;
                for(int sample=0;sample<16;sample++){
                    float t=sample*Mathf.PI/8;
                    v.time=.5f*t;v.effort=.5f+.5f*Mathf.Sin(t);v.floorY=0;
                    falling=false;
                    trailing[0]=new Vector3(.024f*Mathf.Sin(t),.030f*Mathf.Cos(t),-.02f*Mathf.Sin(t));
                    trailing[1]=new Vector3(0,.03f*Mathf.Sin(t),0);
                    trailing[2]=-trailing[1];
                    Array.Copy(flat,portrait,size);Array.Copy(normals,shading,size);
                    DrapeRikishi(v);
                    foreach(var pair in pairs)seam=Mathf.Max(seam,(portrait[pair.Item1]-portrait[pair.Item2]).magnitude);
                    for(int i=0;i<size;i++){
                        float d=(portrait[i]-flat[i]).magnitude;
                        Check(d<.05f && shading[i].sqrMagnitude<1.1f,"Non-finite or excessive change");
                        peak=Mathf.Max(peak,d);
                        if(sample>0)motion=Mathf.Max(motion,(portrait[i]-previous[i]).magnitude);
                        previous[i]=portrait[i];
                    }
                    for(int i=0;i<faces.Count;i+=3){
                        int a=faces[i],b=faces[i+1],c=faces[i+2];
                        var rest=Vector3.Cross(flat[b]-flat[a],flat[c]-flat[a]);
                        if(rest.sqrMagnitude<1e-11f)continue;
                        var next=Vector3.Cross(portrait[b]-portrait[a],portrait[c]-portrait[a]);
                        float area=Vector3.Dot(rest,next)/rest.sqrMagnitude;
                        if(area<0){
                            inversions++;
                            if(sample==0 || inversions<3)Console.WriteLine($"Cloth fold {flat[a]:F4} {flat[b]:F4} {flat[c]:F4}");
                        }
                        minArea=Mathf.Min(area,minArea);maxArea=Mathf.Max(area,maxArea);
                    }
                }
                Console.WriteLine($"{count} scan vertices, {changed} sculpted over 0.5 mm incl. {facePoints} head/neck. Peak {sculpt*1000:F2} mm.");
                Console.WriteLine($"Additional {knitEdges.Length} vertices and {(faces.Count-triangles.Length)/3} triangles, {knitPoints.Length} cloth samples.");
                Console.WriteLine($"16 breathing/lag samples. Peak offset {peak*1000:F2} mm, peak change {motion*1000:F2} mm, {pairs.Count} seam pairs, gap {seam*1000:F4} mm, projected area {minArea:F3} to {maxArea:F3}, inversions {inversions}.");
                Check(motion>.001f && motion<.010f && seam<.00001f && inversions==0 &&
                      minArea>.24f && maxArea<2f,"Motion, orientation or seam regression");
            }
        }
    }
}
