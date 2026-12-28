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
#if COMPARE_FIT
                int revised=0,deltaTotal=0,deltaFace=0;
                float maxDelta=0;
#endif
                int models=0,faces=0,vertices=0,changed=0,reversed=0,eyesMoved=0,splits=0,copies=0;
                var depth=LoadDepth("FacialDepth");
                var pages=LoadDepth("PortraitDepth");
                string chart=File.ReadAllText("Unity/Assets/Scripts/FieldMaterials.cs");
                foreach(Match m in Regex.Matches(chart,@"case (\d+): Register\(Weave\.\w+,\s*(.*?)\);")){
                    int id=int.Parse(m.Groups[1].Value);
                    if(id==51)continue;
                    models++;
                    var val=Array.ConvertAll(m.Groups[2].Value.Split(','),x=>int.Parse(x));
                    int[] ids;Vector3[] points,normal;Vector3 eyes,shoulders,skull;
                    float unit=Mathf.Clamp((val[3]-val[0])/64f,.81f,1.48f);
                    using(var r=new BinaryReader(File.OpenRead("Unity/Assets/StreamingAssets/Expansion/"+id+".bytes"))){
                        if(r.ReadUInt32()!=0x31505247||r.ReadInt32()!=id)throw new InvalidDataException("Identity mismatch");
                        int n=r.ReadInt32(),count=r.ReadInt32(),bones=r.ReadInt32();
                        var bind=new Dictionary<string,Vector3>();
                        for(int j=0;j<bones;j++)bind.Add(r.ReadString(),ReadV(r));
                        skull=bind["Head"];
                        eyes=skull+.0005f*new Vector3(val[0]+val[3],val[1]+val[4],-val[2]-val[5]);
                        shoulders=(bind["LeftArm"]+bind["RightArm"])*.5f;
                        points=new Vector3[n];normal=new Vector3[n];
                        for(int i=0;i<n;i++)points[i]=ReadV(r);
                        for(int i=0;i<n;i++)normal[i]=ReadV(r);
                        r.BaseStream.Position+=n*16;
                        ids=new int[count];
                        for(int j=0;j<count;j+=3){ids[j]=r.ReadUInt16();ids[j+2]=r.ReadUInt16();ids[j+1]=r.ReadUInt16();}
                    }
                    var capture=(Vector3[])points.Clone();
                    int[] complete=ids;
                    ids=FitHeadPieces(id,complete,points,normal,skull);
                    int trimmed=(complete.Length-ids.Length)/3;
                    if((id==56||id==69||id==113)!=(trimmed>0)||trimmed>3100)
                        throw new InvalidDataException("Unexpected trim "+id+" "+trimmed);
                    if(trimmed>0){
                        var intact=new HashSet<int>(ids);
                        foreach(int i in complete){
                            if(intact.Contains(i))continue;
                            var local=(capture[i]-eyes)*(1000/unit);
                            if(id==69 ? local.z<45||local.y< -131 : local.y<62)
                                throw new InvalidDataException("Trimmed a protected surface "+id);
                        }
                        Console.WriteLine($"{id}: trimmed {trimmed} detached hair triangles");
                    }
                    int topknot=0;
                    for(int i=0;i<points.Length;i++){
                        if(points[i].Equals(capture[i]))continue;
                        topknot++;
                        var local=points[i]-eyes;
                        if(id!=22||local.y<.095f||local.y>.19f||Mathf.Abs(local.x)>.044f||
                            normal[i].sqrMagnitude<.98f||normal[i].sqrMagnitude>1.02f)
                            throw new InvalidDataException($"Invalid tied hair {id} ({local.x}, {local.y}, {local.z}) normal {normal[i].sqrMagnitude}");
                    }
                    if(id==22&&topknot!=2178)throw new InvalidDataException("Crest registration "+topknot);
                    if(id==113){
                        var used=new HashSet<int>(ids);
                        var uv=new Vector2[points.Length];
                        var joints=new byte[points.Length*4];
                        var weights=new byte[points.Length*4];
                        int start=ids.Length;
                        ids=RestoreCrown(ids,points,normal,skull,uv,joints,weights,9,out var slots);
                        if(slots==null||slots.Length!=673||ids.Length-start!=1296*3)
                            throw new InvalidDataException("Crown missing");
                        foreach(int i in slots)
                            if(used.Contains(i)||joints[4*i]!=9||weights[4*i]!=255||normal[i].sqrMagnitude<.99f)
                                throw new InvalidDataException("Crown overlaps scan indices or lacks head attachment");
                        for(int k=start;k<ids.Length;k+=3){
                            int a=ids[k],b=ids[k+1],c=ids[k+2];
                            var area=Vector3.Cross(points[b]-points[a],points[c]-points[a]);
                            if(Vector3.Dot(area,normal[a])<=0)throw new InvalidDataException("Inverted crown");
                        }
                        Console.WriteLine("113: verified 1296 crown triangles in 673 spare slots");
                    }
                    var old=(Vector3[])points.Clone();
                    var weld=new Dictionary<Vector3,Vector3>();
#if COMPARE_FIT
                    var prior=(Vector3[])points.Clone();
                    PreviousFit.FitFieldSurface(id,ids,prior,(Vector3[])normal.Clone(),new Vector3[points.Length],eyes,unit,shoulders,depth,pages);
                    int deltaCount=0;
#endif
                    FitFieldSurface(id,ids,points,normal,new Vector3[points.Length],eyes,unit,shoulders,depth,pages);
                    int moved=0,head=0,flips=0;
                    var palms=new int[2];var knuckles=new int[2];
                    float largest=0,smallest=1;
                    for(int i=0;i<points.Length;i++){
                        var p=(old[i]-eyes)*1000/unit;
#if COMPARE_FIT
                        float difference=(points[i]-prior[i]).magnitude*1000;
                        maxDelta=Math.Max(maxDelta,difference);
                        if(difference>.1f){
                            deltaCount++;deltaTotal++;
                            if(p.y> -125&&Math.Abs(p.x)<112)deltaFace++;
                        }
#endif
                        var d=(points[i]-old[i]).magnitude*1000;
                        if(weld.TryGetValue(old[i],out var q)){
                            copies++;
                            if(!q.Equals(points[i]))splits++;
                        }else weld.Add(old[i],points[i]);
                        if(float.IsNaN(d+normal[i].sqrMagnitude)||d>32)throw new InvalidDataException("Invalid displacement "+id+" "+d);
                        if(id!=4&&id!=41&&Mathf.Abs(Mathf.Abs(p.x)-32)<10&&Mathf.Abs(p.y)<3&&Mathf.Abs(p.z)<8&&d>.01f)eyesMoved++;
                        float x=Mathf.Abs(old[i].x);
                        bool wrist=id==58&&old[i].y>=1.30f&&x>.587f&&x<.708f;
                        bool hand=id==49&&x>.690f&&x<.811f&&old[i].y>1.355f&&old[i].y<1.467f&&
                                  old[i].z>-.041f&&old[i].z<.098f;
                        if(hand){
                            if(old[i].x!=points[i].x||old[i].z!=points[i].z||d>2.75f)
                                throw new InvalidDataException("Monk hand contact or thickness shifted");
                            int side=old[i].x<0?0:1;
                            if(old[i].y<1.411f&&d>.45f)palms[side]++;
                            if(old[i].y>1.411f&&d>.45f)knuckles[side]++;
                        }else if((old[i].y<.84f||x>.53f)&&d>(wrist?3.81f:.05f))throw new InvalidDataException("Changed a protected vertex "+id);
                        if(d>.5f){moved++;if(!hand&&p.y> -125)head++;}
                        if(d>largest)largest=d;
                    }
                    if(id==49){
                        Console.WriteLine($"Monk palms {palms[0]}/{palms[1]}, knuckles {knuckles[0]}/{knuckles[1]} over 0.45 mm.");
                        for(int side=0;side<2;side++)if(palms[side]<20||knuckles[side]<20)
                            throw new InvalidDataException("No relief on the open hand");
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
#if COMPARE_FIT
                    if(deltaCount>0)revised++;
                    Console.WriteLine($"Difference {id} vertices={deltaCount}");
#endif
                    vertices+=points.Length;changed+=moved;reversed+=flips;faces+=head;
                    if(head<80)throw new InvalidDataException("Missing face fit "+id);
                    Console.WriteLine($"{id}: changed={moved} head={head} peak={largest:F1} mm flipped={flips} minimum={smallest:F3}");
                }
                Console.WriteLine($"{models} fitted, {changed}/{vertices} vertices changed >0.5 mm including {faces} head vertices; {reversed} inversions, {eyesMoved} shifted eye vertices, {splits}/{copies} split UV seams.");
#if COMPARE_FIT
                Console.WriteLine($"Difference from reference above 0.1 mm on {revised} models, {deltaTotal} vertices, {deltaFace} head region, peak {maxDelta:F3} mm.");
#endif
                if(models!=93||reversed+eyesMoved+splits!=0)throw new InvalidDataException("Field sculpt checks failed");
            }
        }
    }
}
