using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Globalization;

namespace Gladiators {
    internal sealed partial class FighterView {
        static float Ramp(float lo,float hi,float v)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,v));
        sealed partial class FieldBody {
            static Vector3 ReadV(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
            static short[] LoadDepth(string name){
                byte[] raw=File.ReadAllBytes("Unity/Assets/Resources/Desktop/"+name+".bytes");
                short[] values=new short[raw.Length/2];
                Buffer.BlockCopy(raw,0,values,0,raw.Length);return values;
            }
            static void Main(){
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                int models=0,faces=0,vertices=0,changed=0,reversed=0,eyesMoved=0,splits=0,copies=0;
                var depth=LoadDepth("FacialDepth");
                var pages=LoadDepth("PortraitDepth");
                string chart=File.ReadAllText("Unity/Assets/Scripts/FieldMaterials.cs");
                foreach(Match m in Regex.Matches(chart,@"case (\d+): Register\(Weave\.\w+,\s*(.*?)\);")){
                    int id=int.Parse(m.Groups[1].Value);
                    if(id==51)continue;
                    models++;
                    var val=Array.ConvertAll(m.Groups[2].Value.Split(','),x=>int.Parse(x));
                    int[] ids;Vector3[] points,normal;Vector3 eyes,shoulders;
                    float unit=Mathf.Clamp((val[3]-val[0])/64f,.81f,1.48f);
                    using(var r=new BinaryReader(File.OpenRead("Unity/Assets/StreamingAssets/Expansion/"+id+".bytes"))){
                        if(r.ReadUInt32()!=0x31505247||r.ReadInt32()!=id)throw new InvalidDataException("Identity mismatch");
                        int n=r.ReadInt32(),count=r.ReadInt32(),bones=r.ReadInt32();
                        var bind=new Dictionary<string,Vector3>();
                        for(int j=0;j<bones;j++)bind.Add(r.ReadString(),ReadV(r));
                        eyes=bind["Head"]+.0005f*new Vector3(val[0]+val[3],val[1]+val[4],-val[2]-val[5]);
                        shoulders=(bind["LeftArm"]+bind["RightArm"])*.5f;
                        points=new Vector3[n];normal=new Vector3[n];
                        for(int i=0;i<n;i++)points[i]=ReadV(r);
                        for(int i=0;i<n;i++)normal[i]=ReadV(r);
                        r.BaseStream.Position+=n*16;
                        ids=new int[count];
                        for(int j=0;j<count;j+=3){ids[j]=r.ReadUInt16();ids[j+2]=r.ReadUInt16();ids[j+1]=r.ReadUInt16();}
                    }
                    var old=(Vector3[])points.Clone();
                    var weld=new Dictionary<Vector3,Vector3>();
                    FitFieldSurface(id,ids,points,normal,new Vector3[points.Length],eyes,unit,shoulders,depth,pages);
                    int moved=0,head=0,flips=0;
                    float largest=0,smallest=1;
                    for(int i=0;i<points.Length;i++){
                        var p=(old[i]-eyes)*1000/unit;
                        var d=(points[i]-old[i]).magnitude*1000;
                        if(weld.TryGetValue(old[i],out var q)){
                            copies++;
                            if(!q.Equals(points[i]))splits++;
                        }else weld.Add(old[i],points[i]);
                        if(float.IsNaN(d+normal[i].sqrMagnitude)||d>32)throw new InvalidDataException("Invalid displacement "+id+" "+d);
                        if(id!=4&&id!=41&&Mathf.Abs(Mathf.Abs(p.x)-32)<10&&Mathf.Abs(p.y)<3&&Mathf.Abs(p.z)<8&&d>.01f)eyesMoved++;
                        float x=Mathf.Abs(old[i].x);
                        bool wrist=id==58&&old[i].y>=1.30f&&x>.587f&&x<.708f;
                        if((old[i].y<.84f||x>.53f)&&d>(wrist?3.81f:.05f))throw new InvalidDataException("Changed a protected vertex "+id);
                        if(d>.5f){moved++;if(p.y> -125)head++;}
                        if(d>largest)largest=d;
                    }
                    for(int k=0;k<ids.Length;k+=3){
                        int a=ids[k],b=ids[k+1],c=ids[k+2];
                        Vector3 first=Vector3.Cross(old[b]-old[a],old[c]-old[a]);
                        if(first.sqrMagnitude<1e-18f)continue;
                        Vector3 delta=Vector3.Cross(points[b]-points[a],points[c]-points[a]);
                        float ratio=Vector3.Dot(first,delta)/first.sqrMagnitude;
                        if(ratio<=0)flips++;
                        if(ratio<smallest)smallest=ratio;
                    }
                    vertices+=points.Length;changed+=moved;reversed+=flips;faces+=head;
                    if(head<80)throw new InvalidDataException("Missing face fit "+id);
                    Console.WriteLine($"{id}: changed={moved} head={head} peak={largest:F1} mm flipped={flips} minimum={smallest:F3}");
                }
                Console.WriteLine($"{models} fitted, {changed}/{vertices} vertices changed >0.5 mm including {faces} head vertices; {reversed} inversions, {eyesMoved} shifted eye vertices, {splits}/{copies} split UV seams.");
                if(models!=93||reversed+eyesMoved+splits!=0)throw new InvalidDataException("Field sculpt checks failed");
            }
        }
    }
}
