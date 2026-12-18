using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;

// Local, deterministic geometry processing. Only the two packed bytes per
// vertex ship in the player. Triangles and the acceleration tree stay here.
internal static class WarriorAnatomy
{
    struct Face {
        public Vector3 p,u,v,n,min,max,center;
        public Face(Vector3 a,Vector3 b,Vector3 c){
            p=a;u=b-a;v=c-a;n=Vector3.Cross(u,v);
            min=Vector3.Min(a,Vector3.Min(b,c));max=Vector3.Max(a,Vector3.Max(b,c));
            center=(a+b+c)/3;
        }
    }
    sealed class Node {
        Vector3 min,max;
        Node l,r;
        int start,end;
        public Node(Face[] faces,int first,int last){
            start=first;end=last;
            min=Vector3.positiveInfinity;max=Vector3.negativeInfinity;
            for(int j=first;j<last;j++){
                min=Vector3.Min(min,faces[j].min);max=Vector3.Max(max,faces[j].max);
            }
            if(last-first<=6)return;
            var size=max-min;
            int axis=size.x>=size.y&&size.x>=size.z?0:size.y>=size.z?1:2;
            Array.Sort(faces,first,last-first,System.Collections.Generic.Comparer<Face>.Create(
                (a,b)=>a.center[axis].CompareTo(b.center[axis])));
            int half=(first+last)/2;
            l=new Node(faces,first,half);r=new Node(faces,half,last);
        }
        static bool Slab(float a,float b,float o,float inv,ref float near,ref float far){
            float p=(a-o)*inv,q=(b-o)*inv;
            near=Math.Max(near,Math.Min(p,q));far=Math.Min(far,Math.Max(p,q));
            return near<=far;
        }
        public float Trace(Face[] faces,Vector3 o,Vector3 d,Vector3 inv,float best){
            float near=0,far=best;
            if(!Slab(min.x,max.x,o.x,inv.x,ref near,ref far)||
               !Slab(min.y,max.y,o.y,inv.y,ref near,ref far)||
               !Slab(min.z,max.z,o.z,inv.z,ref near,ref far))return best;
            if(l!=null)return r.Trace(faces,o,d,inv,l.Trace(faces,o,d,inv,best));
            for(int j=start;j<end;j++){
                ref var f=ref faces[j];
                float den=Vector3.Dot(f.n,d);
                if(Math.Abs(den)<1e-13f)continue;
                var v=f.p-o;
                float t=Vector3.Dot(f.n,v)/den;
                if(t<=.00025f||t>=best)continue;
                var a=Vector3.Cross(d,v);
                float s=-Vector3.Dot(a,f.v)/den;
                if(s<0||s>1)continue;
                float w=Vector3.Dot(a,f.u)/den;
                if(w>=0&&s+w<=1)best=t;
            }
            return best;
        }
    }
    static float Inv(float x)=>x==0?1e16f:1/x;
    static Vector3[] Hemisphere(int count,int side){
        var samples=new Vector3[count];
        for(int i=0;i<count;i++){
            double r=Math.Sqrt((i+.5)/count)*(side>0?1:.52),a=2.399963229728653*i;
            samples[i]=new Vector3((float)(r*Math.Cos(a)),(float)(r*Math.Sin(a)),(float)(side*Math.Sqrt(1-r*r)));
        }
        return samples;
    }
    static Vector3 Point(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    static byte[] Process(string path){
        using(var stream=File.OpenRead(path))
        using(var reader=new BinaryReader(stream)){
            if(reader.ReadInt32()!=0x31574247)throw new InvalidDataException(path);
            int count=reader.ReadInt32();reader.ReadInt32();
            int triangles=(reader.ReadInt32()-count*40)/6;
            var p=new Vector3[count];var n=new Vector3[count];
            for(int i=0;i<count;i++)p[i]=Point(reader);
            for(int i=0;i<count;i++)n[i]=Point(reader).normalized;
            stream.Position=16+40*count;
            var faces=new Face[triangles];
            for(int i=0;i<triangles;i++)faces[i]=new Face(p[reader.ReadUInt16()],p[reader.ReadUInt16()],p[reader.ReadUInt16()]);
            var root=new Node(faces,0,faces.Length);
            var samples=new[]{Hemisphere(48,1),Hemisphere(8,-1)};
            var result=new byte[8+2*count];
            BitConverter.GetBytes(0x31424f41).CopyTo(result,0);
            BitConverter.GetBytes(count).CopyTo(result,4);
            for(int i=0;i<count;i++){
                var normal=n[i];
                var t=Vector3.Cross(normal,Math.Abs(normal.y)>.9f?Vector3.right:Vector3.up).normalized;
                var b=Vector3.Cross(normal,t);
                for(int pass=0;pass<2;pass++){
                    var origin=p[i]+normal*(pass==0?.0011f:-.0011f);
                    double amount=0;
                    foreach(var ray in samples[pass]){
                        var d=t*ray.x+b*ray.y+normal*ray.z;
                        var inv=new Vector3(Inv(d.x),Inv(d.y),Inv(d.z));
                        float hit=root.Trace(faces,origin,d,inv,.108f);
                        amount+=pass==0?Math.Pow(Math.Max(0,1-hit/.108),1.45):Math.Pow(Math.Max(0,1-hit/.041),2);
                    }
                    result[8+2*i+pass]=(byte)Math.Round(amount*255/samples[pass].Length);
                }
            }
            return result;
        }
    }
    static bool running;
    [MenuItem("Gladiators/Bake warrior surfaces",true)]
    static bool Available()=>!running&&!EditorApplication.isPlayingOrWillChangePlaymode;
    [MenuItem("Gladiators/Bake warrior surfaces")]
    static async void Bake(){
        string folder=Path.Combine(Application.dataPath,"Resources");
        running=true;
        try{
            var maps=new byte[20][];
            await Task.Run(()=>Parallel.For(0,20,new ParallelOptions{MaxDegreeOfParallelism=4},i=>{
                maps[i]=Process(Path.Combine(folder,"Models",i+".bytes"));
            }));
            for(int i=0;i<maps.Length;i++){
                File.WriteAllBytes(Path.Combine(folder,"Desktop","Anatomy"+i+".bytes"),maps[i]);
            }
            AssetDatabase.Refresh();
            Debug.Log("Gladiators baked all 20 warrior surfaces.");
        }finally{running=false;}
    }
}
