using System;
using System.IO;
using UnityEngine;
namespace Gladiators
{
    internal static class RegaliaTest
    {
        static void Main(){
            int invalid=0;
            for(int id=0;id<20;id++){
                using(var m=new BinaryReader(File.OpenRead("Unity/Assets/Resources/Models/"+id+".bytes")))
                using(var e=new BinaryReader(File.OpenRead("Unity/Assets/Resources/Desktop/Face"+id+".bytes"))){
                    e.BaseStream.Position=16;
                    float left=e.ReadSingle(),right=e.ReadSingle(),y=e.ReadSingle(),z=e.ReadSingle(),other=e.ReadSingle();
                    float unit=(right-left)/64000f;
                    var eyes=new Vector3((left+right)*.0005f,y*.001f,(z+other)*.0005f);
                    if(m.ReadUInt32()!=0x31574247)throw new Exception("Invalid mesh");
                    int n=m.ReadInt32();m.ReadInt32();
                    int tris=(m.ReadInt32()-n*40)/6;
                    int count=0,flips=0;
                    float max=0,min=1;
                    Vector3[] source=new Vector3[n],after=new Vector3[n];
                    for(int i=0;i<n;i++){
                        var p=new Vector3(m.ReadSingle(),m.ReadSingle(),m.ReadSingle());
                        source[i]=p;
                        var d=RegaliaFit.Offset(id,(p-eyes)/unit)*unit;
                        max=Math.Max(max,d.magnitude);
                        if(d.magnitude>.0005f)count++;
                        after[i]=p+d;
                    }
                    m.BaseStream.Position=16+40*n;
                    for(int j=0;j<tris;j++){
                        int a=m.ReadUInt16(),b=m.ReadUInt16(),c=m.ReadUInt16();
                        var before=Vector3.Cross(source[b]-source[a],source[c]-source[a]);
                        if(before.sqrMagnitude<1e-13)continue;
                        var end=Vector3.Cross(after[b]-after[a],after[c]-after[a]);
                        float scale=Vector3.Dot(end,before)/before.sqrMagnitude;
                        min=Math.Min(min,scale);
                        if(!(scale>.01f))flips++;
                    }
                    Console.WriteLine($"{id} {count}/{n}, peak {max*1e3f:F1} mm, area {min:F3}, inversions {flips}");
                    invalid+=flips;
                }
            }
            if(invalid>0)throw new Exception("Invalid projected areas");
        }
    }
}
