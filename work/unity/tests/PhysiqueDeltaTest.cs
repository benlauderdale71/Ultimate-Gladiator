using System;
using System.IO;
using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        int bones;
        Vector3[] rest;
        byte[] joints,weights;
        sealed class Model { public int Rig; }
        Model fighter=new Model();
        static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        // Isolate the physique pass on the raw cages, before scan and gear corrections.
        static void Main(){
            for(int id=0;id<20;id++)new FighterView().Check(id);
        }
        void Check(int id){
            fighter.Rig=id;
            using(var r=new BinaryReader(File.OpenRead("Unity/Assets/Resources/Models/"+id+".bytes"))){
                if(r.ReadUInt32()!=0x31574247)throw new InvalidDataException();
                int n=r.ReadInt32();
                bones=r.ReadInt32();
                int faces=(r.ReadInt32()-n*40)/6;
                rest=new Vector3[n];
                for(int i=0;i<n;i++)rest[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                r.BaseStream.Position=16+32*n;
                joints=r.ReadBytes(4*n);
                weights=r.ReadBytes(4*n);
                FitPhysique();
                var current=dressed;
                FitBaseline();
                int changed=0,flipped=0;
                float peak=0;
                for(int i=0;i<n;i++){
                    float d=(current[i]-dressed[i]).magnitude*1000;
                    if(float.IsNaN(d)||d>9)throw new InvalidDataException("Invalid relief");
                    if(d>.1f)changed++;
                    peak=Math.Max(peak,d);
                }
                for(int j=0;j<faces;j++){
                    int a=r.ReadUInt16(),b=r.ReadUInt16(),c=r.ReadUInt16();
                    Vector3 Area(Vector3[] v)=>Vector3.Cross(v[b]-v[a],v[c]-v[a]);
                    var old=Area(dressed);
                    if(old.sqrMagnitude>1e-13f && Vector3.Dot(old,Area(current))<=0)flipped++;
                }
                Console.WriteLine($"{id}: {changed} changed, peak {peak:F3} mm, {flipped} reversed");
                if(flipped!=0||changed==0)throw new InvalidDataException("Cage failed "+id);
            }
        }
    }
}
