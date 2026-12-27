using System.Collections.Generic;
using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        internal Vector3 Bone(int i,Vector3 location)=>root.TransformPoint(PoseAnchor(pose[i].MultiplyPoint3x4(location),i,location));
        internal Equipment Gear=>gear;
    }

    internal sealed partial class ArenaEffects
    {
        sealed class Profile
        {
            public Color hot,cold;
            public int length,tone;
            public float arc,angle;
            public int[] joint=new int[18];
            public Vector3[] anchor=new Vector3[18];
        }
        enum Cue { Steel,Bronze,Wood,Cloth,Swing,Slice,Bow,Report,Earth,Wet,Split }
        readonly Profile[] profiles=new Profile[20];
        readonly AudioClip[] cues=new AudioClip[11];
        readonly AudioSource[] channels=new AudioSource[20];
        int channel;
        static Color Tint(int k)=>new Color32((byte)(k>>16),(byte)(k>>8),(byte)k,255);
        void ReadProfiles(Transform parent){
            using(var r=DesktopAssets.Reader("Contact")){
                for(int i=0;i<cues.Length;i++){
                    var samples=new float[r.ReadInt32()];
                    for(int j=0;j<samples.Length;j++)samples[j]=r.ReadInt16()/32768f;
                    cues[i]=Keep(AudioClip.Create(((Cue)i).ToString(),samples.Length,1,48000,false));
                    cues[i].SetData(samples,0);
                }
                for(int i=0;i<20;i++){
                    var p=profiles[i]=new Profile{hot=Tint(r.ReadInt32()),cold=Tint(r.ReadInt32()),length=r.ReadInt32(),tone=r.ReadInt32(),arc=r.ReadSingle(),angle=r.ReadSingle()};
                    for(int j=0;j<18;j++){
                        p.joint[j]=r.ReadInt32();
                        p.anchor[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),-r.ReadSingle());
                    }
                }
            }
            for(int i=0;i<channels.Length;i++){
                var src=channels[i]=parent.gameObject.AddComponent<AudioSource>();
                src.playOnAwake=false;src.spatialBlend=0;
            }
        }
        // Runtime clips may lose their sample data when the output device
        // switches. Reuse the existing sources and preserve user mute state.
        internal void RestoreCues(){
            sound.Stop();channel=0;
            foreach(var src in channels){src.Stop();src.clip=null;}
            foreach(var clip in clips.Values){owned.Remove(clip);if(clip)Object.Destroy(clip);}
            clips.Clear();
            using(var r=DesktopAssets.Reader("Contact")){
                for(int i=0;i<cues.Length;i++){
                    var samples=new float[r.ReadInt32()];
                    for(int j=0;j<samples.Length;j++)samples[j]=r.ReadInt16()/32768f;
                    var clip=AudioClip.Create(((Cue)i).ToString(),samples.Length,1,48000,false);
                    if(!clip||!clip.SetData(samples,0)){if(clip)Object.Destroy(clip);continue;}
                    var old=cues[i];cues[i]=Keep(clip);
                    owned.Remove(old);if(old)Object.Destroy(old);
                }
            }
        }
        internal void BindMotion(FighterView view){
            var profile=profiles[view.fighter.Rig];
            view.UseLandmarks(profile.joint,profile.anchor);
        }
        void Play(Cue cue,float x,float pitch=1,float gain=1){
            if(muted)return;
            var src=channels[channel++%channels.Length];
            src.clip=cues[(int)cue];src.panStereo=Mathf.Clamp((x-listener.transform.position.x)*.27f,-.68f,.68f);
            src.pitch=Mathf.Clamp(pitch,.52f,1.8f);
            src.volume=.24f*gain;src.Play();
        }
        readonly Projectile[] lastShot=new Projectile[2];
        readonly Attack[] lastAction=new Attack[2];
        readonly float[] lastHeight=new float[2],nextStep=new float[2];
        void GroundSound(float at,float pitch,float strength){
            bool wet=venue==1||venue==2;
            bool boards=venue==6||venue==7;
            bool packed=venue==0||venue==5||venue==9||venue==13||venue==14;
            Play(boards?Cue.Wood:Cue.Earth,at,pitch*(packed?.82f:boards?.76f:1f),strength*(boards?.58f:1f));
            if(wet)Play(Cue.Wet,at,pitch*1.11f,strength*.23f);
        }
        public void ActionSound(Combatant p,int i,float stride,float displayX,float distance,FighterView model){
            Attack a=p.attack;
            if(a!=null&&a!=lastAction[i]){
                lastAction[i]=a;
                bool force=a.special!=null||a.finisher!=null||a.key=='d';
                if(!a.ranged)Play(Cue.Swing,displayX,(force?.88f:1.36f)*(1+profiles[p.fighter.Rig].tone/6300f),force?1:.46f);
                if(!film)Tone(a.special!=null?145+(p.fighter.Rig*89+80)%266:99+a.hit*5+p.fighter.Rig*2,a.special!=null?.32f:.062f);
            }
            if(p.projectiles.Count>0){
                var z=p.projectiles[p.projectiles.Count-1];
                if(z!=lastShot[i]){
                    lastShot[i]=z;
                    if(z.kind=="bullet")Play(Cue.Report,displayX,p.fighter.Rig==2?1.19f:.74f);
                    else if(z.kind=="arrow")Play(Cue.Bow,displayX,p.fighter.Rig==4?1.32f:.89f);
                    else Play(Cue.Swing,displayX,z.kind=="spear"?.736f:1.23f,.78f);
                }
            }
            var style=model.style;
            var soleA=model.Sole(0);var soleB=model.Sole(1);
            float at=model.illustrated||model.classic?displayX:(soleA.y<soleB.y?soleA.x:soleB.x);
            float track=film?(soleA.y<soleB.y?soleA.z:soleB.z):-.23f;
            float heft=.59f+style.land*.014f;
            if(p.y>0&&lastHeight[i]==0&&p.stun==0)Play(Cue.Cloth,displayX,1.36f/heft,.17f);
            if(p.y==0&&lastHeight[i]>0){GroundSound(at,1.18f/heft,.34f*heft);Dust(at,track,Mathf.RoundToInt(9*heft),heft);}
            if((p.clip==1||film&&p.attack!=null)&&p.y==0){
                nextStep[i]-=Mathf.Abs(distance);
                if(nextStep[i]<=0){
                    nextStep[i]+=p.dash>0?.38f*p.fighter.stature:stride*.5f;GroundSound(at,(1.39f+Rand()*.18f)/heft,.154f*heft);Dust(at,track,p.dash>0?7:Mathf.RoundToInt(1+style.lift*.106f),heft);
                }
            }
            lastHeight[i]=p.y;
        }
        void Dust(float displayX,float floorDepth,int n,float heft=1){
            bool wet=venue==1||venue==2;
            for(int i=0;i<n;i++)spray.Add(new Drop{
                p=new Vector3(displayX+Rand()*.146f-.073f,.015f,floorDepth),v=new Vector3((Rand()-.5f)*(wet?1.43f:1.12f),(.32f+Rand()*(wet?1.35f:.77f))*heft,0),
                radius=wet?.003f+Rand()*.005f:.01f+Rand()*.018f,life=.11f+Rand()*.125f,color=wet?new Color(.51f,.67f,.74f):new Color(.27f,.195f,.117f),dust=true});
        }
        void ContactSound(Duel.ContactReport h,int gore,float x){
            string material=h.target.fighter.stats.material??"";
            bool Has(string value)=>material.IndexOf(value,System.StringComparison.OrdinalIgnoreCase)>=0;
            bool metal=Has("steel")||Has("iron")||Has("mail")||Has("plate")||Has("cuirass")||Has("bronze")||
                Has("scale")||Has("lamellar")||Has("helmet")&&h.zone=="HEAD";
            bool shield=h.blocked&&(Has("shield")||h.target.fighter.Rig==0||h.target.fighter.Rig==3);
            bool edged=h.technique?.impact==ImpactKind.Cut||h.technique?.impact==ImpactKind.Thrust;
            bool steelParry=h.parried&&!h.target.fighter.unarmed&&!h.source.fighter.unarmed;
            float force=Mathf.Clamp01((h.damage+h.absorbed*.7f)/30f);
            float pitch=1.02f-.19f*force+(h.beat%3)*.022f;
            if(shield)Play(Cue.Wood,x,pitch,.66f+.24f*force);
            if(steelParry||metal&&(h.absorbed>0||h.armored||shield)){
                Play(Has("bronze")?Cue.Bronze:Cue.Steel,x,pitch*(h.parried?1.24f:1f)+profiles[h.source.fighter.Rig].tone/5700f,
                    shield?.35f:h.blocked?.90f:.62f);
            }else if(!shield){
                Play(!h.blocked&&edged?Cue.Slice:Cue.Cloth,x,pitch+.11f,h.blocked?.68f:.83f);
                if(h.blocked)Play(Cue.Earth,x,pitch*1.21f,.21f+.22f*force);
            }
            if(h.target.armor==0&&h.wear>0)Play(Cue.Split,x,.87f);
            if(!h.blocked){
                Play(Cue.Earth,x,1.34f-.57f*Mathf.Clamp01(h.damage/25f),h.finisher?.86f:.41f);
                if(gore>0&&h.damage>0&&h.wound)Play(Cue.Wet,x,.86f+Rand()*.22f,.79f);
            }
        }

        // Sample both posed rigs, then project the previous depth displacement out
        // of all weapon/body overlap intervals. X, Y, damage and reach stay fixed.
        readonly List<Vector2> excluded=new List<Vector2>(160);
        readonly Vector3[] bones=new Vector3[18];
        readonly List<Vector4> capsules=new List<Vector4>(42);
        readonly List<Vector4> probes=new List<Vector4>(86);
        float depth;
        static readonly float[] radii={.169f,.152f,.17f,.162f,.102f,.156f,.109f,.081f,.071f,.107f,.084f,.086f};
        internal Vector3 ContactPoint(Duel.ContactReport hit,FighterView target,FighterView source){
            int facing=hit.target.direction;
            float size=target.fighter.stature;
            if(target.illustrated)return target.root.position+new Vector3(facing*.10f,hit.zone=="HEAD"?1.59f:hit.zone=="LEGS"?.55f:1.13f,0);
            var p=profiles[target.fighter.Rig];
            Vector3 At(int k)=>target.Bone(p.joint[k],p.anchor[k]);
            if(hit.blocked){
                if(target.Gear.HasShield)return target.Gear.ShieldCenter;
                var a=At(8);var b=At(14);
                return (a.x-b.x)*facing>0?a:b;
            }
            if(hit.zone=="HEAD")return target.root.TransformPoint(target.FaceCenter)+new Vector3(.029f*facing,-.032f,0)*size;
            if(hit.zone=="LEGS"){
                var a=At(10);var b=At(16);
                if(!source.illustrated&&!hit.special&&!hit.finisher&&
                    (hit.move=="Boot"||hit.move=="Kick"||hit.move=="PULL COUNTER")){
                    // At very close range the boot can already have passed the
                    // front knee at the hit tick. Follow the nearest leg surface.
                    var l=source.Sole(0);var r=source.Sole(1);
                    var foot=l.y>r.y?l:r;
                    if(foot.y>source.root.position.y+.20f){
                        foot.y+=.067f;
                        Vector3 Closest(Vector3 knee,Vector3 hip){
                            var thigh=hip-knee;
                            float t=Vector2.Dot(foot-knee,thigh)/Mathf.Max(.001f,((Vector2)thigh).sqrMagnitude);
                            return knee+thigh*Mathf.Clamp(t,0,.77f);
                        }
                        var u=Closest(a,At(9));var v=Closest(b,At(15));
                        var leg=((Vector2)(foot-u)).sqrMagnitude<((Vector2)(foot-v)).sqrMagnitude?u:v;
                        // Depth clearance can push opponents apart on Z. Only
                        // screen-plane distance should limit the surface offset.
                        foot.z=leg.z;
                        return leg+Vector3.ClampMagnitude(foot-leg,.157f*size);
                    }
                }
                return ((a.x-b.x)*facing>0?a:b)+Vector3.right*(.059f*facing*size);
            }
            return Vector3.Lerp(At(2),At(3),.54f)+Vector3.right*(.126f*facing*size);
        }
        void Probe(FighterView attacker,FighterView defender,int sign){
            var profile=profiles[defender.fighter.Rig];
            capsules.Clear();probes.Clear();
            float size=defender.fighter.stature;
            for(int i=0;i<18;i++){
                Vector3 point=bones[i]=defender.Bone(profile.joint[i],profile.anchor[i]);
                int k=i<12?i:i-6;
                if(k==5)point+=Vector3.up*.053f;
                capsules.Add(new Vector4(point.x,point.y,point.z,size*radii[k]));
                if(k==7||k==8||k==10||k==11)for(int j=1;j<3;j++){
                    var middle=Vector3.Lerp(bones[i-1],point,j/3f);
                    capsules.Add(new Vector4(middle.x,middle.y,middle.z,size*Mathf.Lerp(radii[k-1],radii[k],j/3f)));
                }
            }
            if(!attacker.fighter.unarmed)attacker.Gear.Samples(probes);
            foreach(var p in probes)foreach(var b in capsules){
                float dx=p.x-b.x,dy=p.y-b.y,r=p.w*attacker.fighter.stature+b.w;
                float q=r*r-dx*dx-dy*dy;if(q<=0)continue;
                float mid=(b.z-p.z)*sign,half=Mathf.Sqrt(q)+.003f;
                excluded.Add(new Vector2(mid-half,mid+half));
            }
        }
        static int ByStart(Vector2 a,Vector2 b)=>a.x.CompareTo(b.x);
        public void Clearance(FighterView a,FighterView b,float dt){
            if(a.illustrated||b.root.position.x-a.root.position.x>3.2f){depth=0;return;}
            excluded.Clear();Probe(a,b,1);Probe(b,a,-1);
            depth*=Mathf.Pow(.84f,dt*60);
            excluded.Sort(ByStart);
            for(int i=0;i<excluded.Count;i++){
                float lo=excluded[i].x,hi=excluded[i].y;
                while(i+1<excluded.Count&&excluded[i+1].x<=hi)hi=Mathf.Max(hi,excluded[++i].y);
                if(depth>lo&&depth<hi){
                    depth=depth-lo+(depth>.01f?.09f:0)<hi-depth+(depth<-.01f?.09f:0)?lo:hi;break;
                }
            }
            a.root.localPosition+=Vector3.forward*(depth*.5f);
            b.root.localPosition-=Vector3.forward*(depth*.5f);
        }
    }
}
