using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using Object=UnityEngine.Object;
namespace Gladiators
{
    internal sealed partial class FighterView
    {
        public bool capture=true, classic, illustrated, high, ultra;
        public int cel;
        public float blood,weaponBlood,integrity=1,velocity;
        public Vector3 FaceCenter => pose[headIndex].MultiplyPoint3x4(eyePoint);
        public Vector3 Tip => gear.Tip;
        public bool FullMaps => streamed==3;
        MeshRenderer visual;
        ClassicView old;
        IllustratedView drawn;
        Matrix4x4[][] authored;
        int headIndex,streamed;
        float otherEye,flow,lag,lastSpeed,time,effort;
        Vector4 eyes;
        Vector3 eyePoint;
        readonly List<Influence> motion=new List<Influence>();
        readonly List<Edge> straps=new List<Edge>();
        readonly List<Vector2Int> seams=new List<Vector2Int>();
        struct Influence {public int i; public float jaw,brow,breath,hem,beard,side;}
        struct Edge {public int i,j;public float limit,weight;}
        readonly Texture2D[] large=new Texture2D[3];
        Task<byte[][]> loading;
        byte[][] pending;
        bool missing;
        static readonly string[] mapsTo={"_MainTex","_Detail","_Metal"};
        static float Ramp(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
        void PrepareSurface(int[] index)
        {
            using(var r=DesktopAssets.Reader("Face"+fighter.id)){
                headIndex=(int)r.ReadSingle();
                var skull=Point(r);
                eyes=new Vector4(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                otherEye=r.ReadSingle();
                eyePoint=new Vector3((eyes.x+eyes.y)*.0005f,eyes.z*.001f,-(eyes.w+otherEye)*.0005f);
                int id=fighter.id;
                bool beard=id==3||id==5||id==9||id==12||id==13;
                var remap=new int[rest.Length];var verts=new Dictionary<Vector3Int,int>();
                for(int i=0;i<rest.Length;i++){
                    Vector3 p=rest[i];float x=Mathf.Abs(p.x),y=p.y,z=-p.z,eye=eyePoint.y,depth=-eyePoint.z;
                    if((y>skull.y+.011f&&x<.159f)||(y>Mathf.Max(skull.y+.085f,1.57f)&&x<.225f)||
                        (y>skull.y-.048f&&x<.108f&&z>.056f)||(beard&&z>depth-.023f&&y>skull.y-.18f&&x<.117f)){
                        joints[4*i]=(byte)headIndex;weights[4*i]=255;
                        weights[4*i+1]=weights[4*i+2]=weights[4*i+3]=0;
                    }
                    if(id==1)rest[i].y+=.02f*Ramp(.105f,.133f,z)*Ramp(1.54f,1.57f,y)*Ramp(1.702f,1.609f,y)*Ramp(.126f,.071f,x);
                    Vector3Int k=Vector3Int.RoundToInt(p*50000);
                    if(verts.TryGetValue(k,out int copy)){seams.Add(new Vector2Int(i,copy));remap[i]=copy;continue;}
                    remap[i]=verts[k]=i;
                    var m=new Influence{i=i,side=Mathf.Sign(p.x),
                        jaw=(id==1||id==10?0:beard?.63f:1)*Ramp(.09f,.039f,x)*Ramp(.035f,.07f,eye-y)*Ramp(.184f,.116f,eye-y)*Ramp(depth-.044f,depth-.003f,z),
                        brow=(id<=1||id==10?0:1)*Ramp(.005f,.014f,y-eye)*Ramp(.052f,.026f,y-eye)*Ramp(.094f,.043f,x)*Ramp(depth-.036f,depth,z),
                        breath=Ramp(.18f,.104f,x)*Ramp(.09f,.225f,y-.91f)*Ramp(.49f,.364f,y-.91f)*Ramp(.043f,.117f,z),
                        hem=Ramp(.35f,.51f,y)*Ramp(.932f,.684f,y)*Ramp(.117f,.198f,Mathf.Sqrt(x*x+z*z))*Ramp(.049f,.123f,Mathf.Abs(z)),
                        beard=beard?Ramp(.065f,.145f,eye-y)*Ramp(.379f,.235f,eye-y)*Ramp(.13f,.069f,x)*Ramp(depth-.025f,depth+.026f,z):0};
                    if(m.jaw+m.brow+m.breath+m.hem+m.beard>.001f)motion.Add(m);
                }
                var pairs=new HashSet<long>();
                for(int j=0;j<index.Length;j++){
                    int a=remap[index[j]],b=remap[index[j%3==2?j-2:j+1]];
                    if(a==b||rest[a].y<.142f||rest[a].y>eyePoint.y+.024f||!pairs.Add(((long)Math.Min(a,b)<<32)+(uint)Math.Max(a,b)))continue;
                    float d=(rest[a]-rest[b]).magnitude;
                    if(d<.00012f)continue;
                    float limit=Mathf.Abs(rest[a].x)>.30f&&rest[a].y>1.08f?1.74f:rest[a].y<.92f?1.5f:1.36f;
                    float ca=Compliance(rest[a]),cb=Compliance(rest[b]);
                    straps.Add(new Edge{i=a,j=b,limit=d*limit+.0024f,weight=ca/(ca+cb)});
                }
            }
        }
        float Compliance(Vector3 p)=>p.y<.135f||p.y>eyePoint.y+.047f?.015f:.4f+.48f*Ramp(.105f,.365f,Mathf.Abs(p.x))+.11f*Ramp(1.18f,.96f,p.y);
        void ReadAuthored(){
            authored=new Matrix4x4[10][];
            using(var r=DesktopAssets.Reader("Authored"+fighter.id,true)){
                if(r.ReadInt32()!=bones)throw new InvalidDataException("Motion rig");
                for(int j=0;j<10;j++){
                    var row=authored[j]=new Matrix4x4[r.ReadInt32()*(bones+4)];
                    for(int k=0;k<row.Length;k++)row[k]=TransformFrame(r);
                }
            }
        }
        // Keep a playable low-cost model on screen while reading the original maps.
        void Stream(){
            if(!high||missing){
                for(int i=0;i<3;i++)skin.SetTexture(mapsTo[i],maps[i]);
                return;
            }
            if(streamed<3){
                if(loading==null&&pending==null){
                    string path=DesktopAssets.ModelPath(fighter.id);
                    if(!File.Exists(path)){missing=true;return;}
                    loading=Task.Run(()=>DesktopAssets.Maps(path));
                }
                if(loading!=null){
                    if(!loading.IsCompleted)return;
                    if(loading.IsFaulted){Debug.LogWarning(loading.Exception.GetBaseException().Message);missing=true;return;}
                    pending=loading.Result;loading=null;
                }
                large[streamed]=DesktopAssets.ImageMap(pending[streamed],streamed!=0);
                pending[streamed++]=null;
                if(streamed==3)pending=null;
            }
            for(int i=0;i<streamed;i++)skin.SetTexture(mapsTo[i],large[i]);
        }
        bool BeginPose(float phase,float dt,int flash){
            time+=dt;
            gear.Stain(weaponBlood);
            effort=Mathf.MoveTowards(effort,clip>=4?1:clip==2?.36f:clip==1?.19f:0,dt*8);
            visual.enabled=!classic&&!illustrated;
            foreach(var socket in sockets)if(socket.gameObject.activeSelf==illustrated)socket.gameObject.SetActive(!illustrated);
            if(old!=null)old.root.gameObject.SetActive(classic&&!illustrated);
            if(illustrated){
                if(drawn==null)drawn=new IllustratedView(root,fighter.id);
                drawn.Pose(Mathf.Clamp(cel,0,15),flash*.18f);return false;
            }
            drawn?.Hide();
            if(classic){
                if(old==null)old=new ClassicView(root,fighter.id);
                old.Pose(clip,phase,capture,blood,effort);return false;
            }
            Stream();
            float blink=Mathf.Repeat(time*60+73*fighter.id+53,173+(fighter.id*23)%96);
            skin.SetFloat("_Blink",Mathf.Max(Mathf.Clamp01(flash*.2f),Ramp(0,3.8f,blink)*(1-Ramp(4.3f,10.4f,blink))));
            skin.SetFloat("_Blood",blood);skin.SetFloat("_Integrity",integrity);
            skin.SetFloat("_Effort",effort);
            return true;
        }
        void Deform(float dt,int flash){
            float speed=Mathf.Clamp(velocity,-1,1),step=Mathf.Min(2.5f,dt*60);
            lag+=(speed-lastSpeed)*.34f;lastSpeed=speed;
            lag=(lag-flow*.18f*step)*Mathf.Pow(.665f,step);
            flow=Mathf.Clamp(flow+lag*step,-1.5f,1.5f);
            float breath=(.0035f+.001f*effort)*Mathf.Sin(time*(3.72f+fighter.id*.018f)+fighter.id*.87f);
            var jaw=pose[headIndex].MultiplyVector(new Vector3(0,-.0041f,-.001f))*Mathf.Clamp01(flash*.14f+effort*.51f+.08f*Mathf.Sin(time*6.36f+fighter.id));
            var brow=pose[headIndex].MultiplyVector(new Vector3(0,-.0025f*effort,-.001f));
            foreach(var m in motion){
                float pull=flow*(.015f*m.hem+.009f*m.beard);
                points[m.i]+=jaw*m.jaw+brow*m.brow+new Vector3(-pull,Mathf.Abs(pull)*.32f+breath*m.breath*.54f,-breath*m.breath-pull*m.side*.32f);
            }
            for(int pass=0;pass<(ultra?2:1);pass++)foreach(var e in straps){
                var delta=points[e.j]-points[e.i];float d=delta.sqrMagnitude;
                if(d<=e.limit*e.limit)continue;
                delta*=(1-e.limit/Mathf.Sqrt(d))*(pass==0?.87f:.75f);
                points[e.i]+=delta*e.weight;points[e.j]-=delta*(1-e.weight);
            }
            foreach(var pair in seams)points[pair.x]=points[pair.y];
        }
        void ReleaseViews(){
            old?.Dispose();drawn?.Dispose();foreach(var t in large)if(t)Object.Destroy(t);
        }
    }
}
