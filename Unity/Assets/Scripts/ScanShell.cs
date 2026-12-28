using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Register the render surface after subdivision. In the middle of a
        // bare limb the radius and tangent plane both come from the scan.
        // Fade back into cuffs, articulated joints and hard costume edges.
        struct ShellSample {
            internal int vertex;
            internal bool core;
            internal Vector3 position,normal;
        }
        sealed class ShellRegion {
            const int W=128,H=96;
            readonly float[] radius;
            readonly Vector3 origin,axis,x,z;
            readonly float length,gain,strength;
            readonly int slot,offset;
            internal bool Upper=>slot<2||slot==4;
            internal readonly int bone;
            internal readonly List<ShellSample> samples=new List<ShellSample>();
            internal ShellRegion(BinaryReader reader,float[] data,int bones){
                origin=Point(reader);
                var segment=Point(reader)-origin;
                length=segment.magnitude;
                axis=segment.normalized;
                gain=reader.ReadSingle();strength=reader.ReadSingle();
                slot=reader.ReadByte();int side=reader.ReadSByte();bone=reader.ReadUInt16();
                if(length<.08f||slot>=5||bone>=bones||Math.Abs(side)!=1)
                    throw new InvalidDataException("Scan registration");
                // Reverse the handedness of both cross products for Unity.
                x=Vector3.Cross(Vector3.back,axis).normalized*side;
                z=Vector3.Cross(axis,x)*side;
                offset=slot*W*H;radius=data;
            }
            float At(float u,float t){
                int col=Mathf.FloorToInt(u),row=Mathf.FloorToInt(t);
                float a=u-col,b=t-row;
                int i=offset+row*W+(col&127),j=offset+row*W+((col+1)&127);
                return Mathf.LerpUnclamped(Mathf.LerpUnclamped(radius[i],radius[j],a),
                    Mathf.LerpUnclamped(radius[i+W],radius[j+W],a),b)*gain;
            }
            internal void Project(int i,Vector3 p,Vector3 n,ref float best,ref ShellSample output){
                var v=p-origin;
                float t=Vector3.Dot(v,axis)/length;
                if(t<=.05f||t>=.95f)return;
                float h=Vector3.Dot(x,v),k=Vector3.Dot(z,v),r=Mathf.Sqrt(h*h+k*k);
                if(r<.015f||r>(slot==4?.213f:slot==2?.136f:.104f))return;
                var radial=(x*h+z*k)/r;
                float align=Vector3.Dot(n,radial);
                if(align<=.47f)return;
                float a=(Mathf.Atan2(k,h)/(2*Mathf.PI)+.5f)*W,b=t*(H-1);
                float scan=At(a,b),gap=scan-r;
                if(scan<.015f||Mathf.Abs(gap)>.037f)return;
                float alpha=strength*Ramp(.05f,.24f,t)*Ramp(.95f,.77f,t)*Ramp(.47f,.89f,align);
                if(slot==4)alpha*=Ramp(.17f,.11f,Mathf.Abs(p.x))*Ramp(.12f,.65f,-radial.z);
                alpha*=Ramp(.037f,.008f,Mathf.Abs(gap));
                if(alpha<=Mathf.Max(best,.004f))return;
                float dt=(At(a,b+2)-At(a,b-2))*(H-1)/(4*length);
                float du=(At(a+2,b)-At(a-2,b))*W/(8*Mathf.PI*scan);
                var tangent=(z*h-x*k)/r;
                var normal=(radial-axis*dt-tangent*du).normalized;
                alpha*=Ramp(.38f,.83f,Vector3.Dot(n,normal));
                if(alpha<=Mathf.Max(best,.004f))return;
                best=alpha;
                output=new ShellSample{vertex=i,position=radial*(Mathf.Clamp(gap,-.009f,.009f)*alpha),
                    normal=(normal-n)*alpha};
            }
        }
        ShellRegion[] shell;
        internal int Projected {get;private set;}
        internal int ScanCore {get;private set;}
        void RegisterShell(){
            shell=new ShellRegion[9];
            using(var reader=DesktopAssets.Reader("ScanShell")){
                if(reader.ReadInt32()!=0x314c4853||reader.BaseStream.Length!=252244)
                    throw new InvalidDataException("Scan shell");
                var grid=new float[5*128*96];
                if(fighter.Rig>=18)reader.BaseStream.Position+=2*grid.Length;
                for(int i=0;i<grid.Length;i++)grid[i]=reader.ReadUInt16()/128000f;
                reader.BaseStream.Position=4+4*grid.Length+fighter.Rig*9*36;
                for(int i=0;i<9;i++)shell[i]=new ShellRegion(reader,grid,bones);
            }
            for(int i=0;i<surfacePoints.Length;i++){
                var p=surfacePoints[i];
                if(p.y<.09f||p.y>1.54f)continue;
                var n=surfaceNormals[i];
                if(i>=rest.Length)p+=n*splits[i-rest.Length].bulge;
                float best=0;
                int region=-1;
                ShellSample sample=default;
                for(int j=0;j<9;j++){
                    float prior=best;
                    shell[j].Project(i,p,n,ref best,ref sample);
                    if(best>prior)region=j;
                }
                if(region<0)continue;
                // The Agojie's wide sleeves and wrapped torso sit above
                // the body. Keep a layer of ease instead of fitting these
                // shapes flush to the smaller scan.
                if(fighter.Rig==19){
                    sample.position*=.54f;
                    sample.normal*=.73f;
                }
                sample.core=best>.999f&&fighter.Rig!=19;
                shell[region].samples.Add(sample);
                Projected++;
                if(sample.core)ScanCore++;
            }
        }
        // A radial fit can fold a thin triangle across its neighbour at a
        // garment edge or a nasal crease. Test the signed projected area
        // against the unprojected patch. Keep one weight per welded point.
        internal int FoldRepairs {get;private set;}
        internal int FoldRemainder {get;private set;}
        void GuardProjection(List<int> triangles,int[] welded){
            int n=rest.Length,count=surfacePoints.Length;
            int Canonical(int i)=>i<n?welded[i]:splits[i-n].source;
            var start=(Vector3[])surfacePoints.Clone();
            for(int i=n;i<count;i++)start[i]+=surfaceNormals[i]*splits[i-n].bulge;
            var delta=new Vector3[count];
            var weight=new float[count];
            for(int i=0;i<count;i++)weight[i]=1;
            foreach(var region in shell)foreach(var p in region.samples)delta[p.vertex]=p.position;
            foreach(var f in features)delta[f.vertex]+=f.offset;
            var active=new List<Vector3Int>();
            for(int j=0;j<triangles.Count;j+=3){
                int a=Canonical(triangles[j]),b=Canonical(triangles[j+1]),c=Canonical(triangles[j+2]);
                if(delta[a].sqrMagnitude+delta[b].sqrMagnitude+delta[c].sqrMagnitude>0)
                    active.Add(new Vector3Int(a,b,c));
            }
            var damp=new bool[count];
            var adjacent=new bool[count];
            for(int pass=0;pass<64;pass++){
                int folded=0;
                foreach(var face in active){
                    int a=face.x,b=face.y,c=face.z;
                    var u=start[b]-start[a];var v=start[c]-start[a];
                    var axis=Vector3.Cross(u,v);
                    if(axis.sqrMagnitude<1e-18f)continue;
                    var origin=delta[a]*weight[a];
                    var projected=Vector3.Cross(u+delta[b]*weight[b]-origin,v+delta[c]*weight[c]-origin);
                    if(Vector3.Dot(axis,projected)>=axis.sqrMagnitude*.18f)continue;
                    damp[a]=damp[b]=damp[c]=true;
                    folded++;
                }
                if(pass==0)FoldRepairs=folded;
                FoldRemainder=folded;
                if(folded==0||pass==63)break;
                // A sharp step in the mask can move the fold onto the next
                // triangle. Feather it across the surrounding one-ring.
                foreach(var face in active){
                    if(damp[face.x]||damp[face.y]||damp[face.z])
                        adjacent[face.x]=adjacent[face.y]=adjacent[face.z]=true;
                }
                for(int i=0;i<count;i++){
                    if(damp[i])weight[i]*=.60f;
                    else if(adjacent[i])weight[i]*=.81f;
                    damp[i]=adjacent[i]=false;
                }
            }
            foreach(var region in shell){
                for(int j=0;j<region.samples.Count;j++){
                    var p=region.samples[j];
                    float w=weight[Canonical(p.vertex)];
                    if(w>=1)continue;
                    p.position*=w;p.normal*=Mathf.Lerp(.45f,1,w);
                    if(p.core)ScanCore--;
                    region.samples[j]=p;
                }
            }
            for(int j=0;j<features.Length;j++){
                float w=weight[Canonical(features[j].vertex)];
                features[j].offset*=w;
                features[j].normalDelta*=Mathf.Lerp(.45f,1,w);
            }
        }
        void PoseShell(){
            foreach(var region in shell){
                var m=pose[region.bone];
                if(dynamicPose&&region.Upper)m=upper*m;
                foreach(var s in region.samples){
                    int i=s.vertex;
                    if(distanceActive&&i>=rest.Length&&!distanceKeep[splits[i-rest.Length].source-rest.Length])continue;
                    surfacePoints[i]+=m.MultiplyVector(s.position);
                    surfaceNormals[i]=(surfaceNormals[i]+m.MultiplyVector(s.normal)).normalized;
                }
            }
        }
    }
}
