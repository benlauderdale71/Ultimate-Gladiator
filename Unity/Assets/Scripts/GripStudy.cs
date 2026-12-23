#if UNITY_EDITOR || UNITY_STANDALONE_WIN
using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
namespace Gladiators {
    public sealed partial class BattleArena {
        void CaptureUhd(string folder,int number){
            Check(uhd&&uhd.width==3840&&uhd.height==2160,"4K camera target");
            if(!uhd)return;
            Directory.CreateDirectory(folder);
            var active=RenderTexture.active;
            var copy=RenderTexture.GetTemporary(3840,2160,0,RenderTextureFormat.ARGB32);
            var pixels=new Texture2D(3840,2160,TextureFormat.RGB24,false);
            try{
                eye.Render();
                Graphics.Blit(uhd,copy);
                RenderTexture.active=copy;
                pixels.ReadPixels(new Rect(0,0,3840,2160),0,0,false);pixels.Apply(false);
                File.WriteAllBytes(Path.Combine(folder,"Guard-"+number+".png"),pixels.EncodeToPNG());
            }finally{
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(copy);Destroy(pixels);
            }
        }
    }

    public sealed partial class Equipment {
        Vector3[] gunSites;
        readonly Vector3[][] closedSites=new Vector3[2][];
        internal void MeasureGlove(int s,ref float worst,ref float fore,ref int sites,ref float gap){
            Transform palm=s==0?rightGlove:leftGlove;
            if(RifleActive&&rifleGloves){
                var m=grip.parent;
                var hold=Contact(s,m.localPosition+m.localRotation*V(0,.084f,.288f));
                if(gunSites==null)gunSites=rifleGloves.GetComponent<MeshFilter>().sharedMesh.vertices;
                int first=s==0?rifleSplit:0,last=s==0?gunSites.Length:rifleSplit;
                var rotation=m.localRotation;var position=m.localPosition;
                for(int j=first;j<last;j++){
                    var point=position+rotation*gunSites[j];
                    worst=Mathf.Max(worst,hold.Depth(point));sites++;
                    gap=Mathf.Min(gap,hold.Gap(point));
                }
                return;
            }
            if(!palm||!palm.gameObject.activeInHierarchy)return;
            var h=Contact(s,palm.parent.localPosition);
            if(!h.active)return;
            var q=palm.parent.localRotation*palm.localRotation;
            var center=palm.parent.localPosition+palm.parent.localRotation*palm.localPosition;
            if(bindingPose[s]!=null){
                var binding=q*closures[s].localRotation;
                foreach(var point in bindingPose[s])fore=Mathf.Max(fore,h.Depth(center+binding*point));
            }
            if(closedSites[s]==null)closedSites[s]=palm.GetComponent<MeshFilter>().sharedMesh.vertices;
            foreach(var p in closedSites[s]){
                var v=center+q*p;
                worst=Mathf.Max(worst,h.Depth(v));sites++;
                gap=Mathf.Min(gap,h.Gap(v));
            }
        }
    }
    internal sealed partial class FighterView {
        internal bool MapsReady=>fieldBody!=null||streamed>=3||missing;
        sealed partial class FieldBody{
            internal void MeasureSurface(int s,HandleSection other,ref float worst,ref float fore,ref int count,ref float gap){
                if(other.active)foreach(int i in armSites[s])fore=Mathf.Max(fore,other.Depth(world[i]));
                var h=contacts[s];if(!h.active)return;
                foreach(int i in palmSites[s]){
                    var v=world[i];
                    worst=Mathf.Max(worst,h.Depth(v));count++;
                    gap=Mathf.Min(gap,h.Gap(v));
                }
                foreach(int i in armSites[s])fore=Mathf.Max(fore,h.Depth(world[i]));
            }
        }
        int loadedGrips;
        long sampledVertices;
        float worstHand,worstArm,widestGap;
        int armAction,handAction;
        internal void CheckGrips(){
            if(fighter.unarmed)return;
            for(int s=0;s<2;s++){
                int count=0;float worst=0,fore=0,gap=1;
                var other=gear.OtherHandle(s);
                if(fieldBody!=null)fieldBody.MeasureSurface(s,other,ref worst,ref fore,ref count,ref gap);
                else if(HeroOn){
                    if(s==0&&!gear.InHand)continue;
                    int n=sites.Length;
                    var h=gear.Contact(s,hands[s].localPosition);
                    if(!h.active)continue;
                    for(int i=0;i<n;i++){
                        int b=sites[i].a.id;
                        var p=muscle[n*s+i];
                        if(b>=3&&b<19){
                            worst=Mathf.Max(worst,h.Depth(p));count++;
                            gap=Mathf.Min(gap,h.Gap(p));
                        }else if(b==1||b==2)fore=Mathf.Max(fore,Mathf.Max(h.Depth(p),other.Depth(p)));
                    }
                }else{
                    gear.MeasureGlove(s,ref worst,ref fore,ref count,ref gap);
                }
                if(fieldBody==null&&ShowCuffs){
                    var h=gear.Contact(s,sockets[1-s].localPosition);
                    for(int j=0;j<Bands*Facets;j++){
                        var p=cuffPoints[s*Bands*Facets+j];
                        fore=Mathf.Max(fore,Mathf.Max(h.Depth(p),other.Depth(p)));
                    }
                }
                if(fore>worstArm){worstArm=fore;armAction=clip;}
                if(count==0)continue;
                loadedGrips++;sampledVertices+=count;
                if(worst>worstHand){worstHand=worst;handAction=clip;}
                widestGap=Mathf.Max(widestGap,gap);
            }
        }
        internal string GripLog()=>FormattableString.Invariant($"{fighter.number},{loadedGrips},{sampledVertices},{worstHand*1000:F2},{handAction},{worstArm*1000:F2},{armAction},{widestGap*1000:F2}");
    }
}
#endif
