#if UNITY_EDITOR
using System;
using Unity.Collections;
using UnityEditor.Media;

namespace Gladiators
{
    // The recording clock owns the sound. Neither the desktop mixer nor
    // Unity wall time participates, even when a frame takes seconds to render.
    internal sealed class JadeSound : IDisposable
    {
        const int Rate=48000;
        internal static AudioTrackAttributes Track=>new AudioTrackAttributes {
            sampleRate=new MediaRational(Rate),channelCount=2,language=""
        };
        readonly Duel duel;
        NativeArray<float> pcm;
        readonly int frames;
        readonly Voice[] voices=new Voice[72];
        int active,elapsed;
        uint state;
        bool disposed;

        // Damped sinusoidal modes for ringing surfaces, or a pair of one-poles
        // for noise bands. Envelopes use seconds to -60 dB. Per-voice gain
        // includes the attack ramp and equal-power panning.
        struct Voice {
            public float l,r,attack,env,decay,x,y,u,v;
            public int delay,life;
            public bool noise;
        }
        struct Foot {
            public float lastX,travel;
            public int nextBreath,lastStep;
            public Attack sounded;
            public Projectile discharged;
        }
        Foot viking,samurai;
        readonly float[] east=new float[2113],west=new float[3109];
        int e,w;
        float breezeL,breezeR,bassL,bassR,gust,echoL,echoR;

        internal JadeSound(Duel match,int seed,int frameRate){
            if(frameRate<=0||Rate%frameRate!=0)throw new ArgumentOutOfRangeException(nameof(frameRate));
            frames=Rate/frameRate;
            state=unchecked((uint)seed*747796405u+2891336453u)|1u;
            duel=match??throw new ArgumentNullException(nameof(match));
            viking.lastX=duel.left.x;samurai.lastX=duel.right.x;
            viking.nextBreath=Rate/3;samurai.nextBreath=Rate;
            pcm=new NativeArray<float>(frames*2,Allocator.Persistent,NativeArrayOptions.UninitializedMemory);
            duel.OnContact+=Contact;
        }
        public void Dispose(){
            if(disposed)return;
            disposed=true;
            duel.OnContact-=Contact;
            if(pcm.IsCreated)pcm.Dispose();
        }

        float Noise(){
            uint s=state;
            s^=s<<13;s^=s>>17;s^=s<<5;
            state=s;
            return (s>>8)*(1f/8388608)-1;
        }
        static float Pole(float hz)=>(float)(1-Math.Exp(-2*Math.PI*hz/Rate));
        void Add(float gain,float pan,float onset,float tail,float delay,float hz,float lo=0){
            if(active>=voices.Length)return;
            bool air=lo>0;
            double step=2*Math.PI*hz/Rate;
            voices[active++]=new Voice {
                l=gain*(float)Math.Sqrt(.5-.5*pan),r=gain*(float)Math.Sqrt(.5+.5*pan),
                attack=1f/Math.Max(1,onset*Rate),decay=(float)Math.Exp(-6.907755/(Rate*tail)),
                delay=(int)(delay*Rate),life=(int)((onset+tail)*Rate),
                noise=air,x=0,y=air?0:1,
                u=air?Pole(hz):(float)Math.Cos(step),
                v=air?Pole(lo):(float)Math.Sin(step)
            };
        }
        void Gear(float pan,float scale,float delay){
            // Separate overlapping scales of lamellar or links of mail.
            for(int i=0;i<3;i++){
                float at=delay+i*.018f+.008f*(Noise()+1);
                float pitch=1350+560*i+260*Noise();
                Add(.033f*scale,pan,.002f,.066f,at,7000,1800);
                Add(.012f*scale,pan,.001f,.093f,at,pitch);
            }
        }
        void Contact(Duel.ContactReport h){
            if(disposed)return;
            float pan=-h.target.direction*.20f;
            float weight=(h.key=='d'?1:h.key=='s'?.84f:.66f)*(1+.07f*Noise());
            bool rim=h.blocked && !h.target.fighter.unarmed &&
                (h.target.fighter.moves[0]=="Shield" || h.target.fighter.moves[0]=="Bash");
            // A sharp leading crack followed by flex, pad compression, and
            // a separate steel tail only when a weapon actually meets a guard.
            Add(.41f*weight,pan,.0008f,.061f,0,8200,1400);
            Add(.43f*weight,pan,.002f,.19f,.003f,740,95);
            Add(.22f*weight,pan,.002f,.20f,.002f,93+Noise()*12);
            Add(.17f*weight,pan,.005f,.29f,.008f,59+Noise()*6);
            if(h.blocked){
                float pitch=(rim?318:916)*(1+.095f*Noise());
                Add(.16f*weight,pan,.0008f,rim?.21f:.58f,0,pitch);
                Add(.11f*weight,pan,.0014f,rim?.14f:.42f,.002f,pitch*1.784f);
                Add(.072f*weight,pan,.001f,rim?.33f:.76f,.001f,pitch*3.173f);
                Add(.14f*weight,pan,.004f,.24f,.017f,6900,2300);
            }else{
                Add(.28f*weight,pan,.018f,.35f,.017f,1180,110);
                Add(.093f*weight,pan,.023f,.55f,.051f,2220,475);
            }
            Gear(pan,1.2f,.023f);
            if(h.finisher){
                // Second impact is the body settling onto the flags.
                Add(.48f,pan,.009f,.64f,.48f,523,52);
                Add(.16f,pan,.018f,.43f,.49f,72);
                Gear(pan,1.8f,.46f);Gear(pan,.82f,.61f);
            }
        }
        void Actor(Combatant p,ref Foot f){
            if(p.hp<=0)return;
            float pan=-p.direction*.31f;
            var a=p.attack;
            // Use the actual projectile, so a cancelled shot makes no report.
            // The first reflection trails the muzzle crack across the court.
            if(p.projectile is Projectile shot && shot!=f.discharged && shot.kind=="bullet"){
                f.discharged=shot;
                Add(.71f,pan,.0002f,.078f,0,9400,830);
                Add(.46f,pan,.001f,.16f,.001f,850,85);
                Add(.24f,pan,.002f,.22f,.002f,79);
                Add(.19f,-pan,.004f,.39f,.068f,3100,190);
                Add(.092f,pan,.006f,.46f,.114f,1750,100);
            }
            if(a!=null&&a!=f.sounded&&a.age>=a.hit-7&&
                !(a.ranged&&p.fighter.distance.kind=="bullet")){
                f.sounded=a;
                float size=a.key=='d'?1:.57f;
                float time=Math.Max(.025f,(a.hit-a.age)*.015f);
                Add(.23f*size,pan,time,.17f,0,1350+Noise()*230,165);
                Add(.10f*size,pan,time*.79f,.12f,0,4200,850);
                Gear(pan,.61f,.012f);
            }
            float travel=Math.Abs(p.x-f.lastX);
            f.lastX=p.x;
            f.travel+=travel;
            if(f.travel>.335f&&elapsed-f.lastStep>Rate*.17f&&travel>.001f){
                f.travel=0;f.lastStep=elapsed;
                float size=(p.direction>0?1:.82f)*(.86f+.14f*Noise());
                Add(.25f*size,pan,.004f,.19f,0,495,61);
                Add(.079f*size,pan,.004f,.14f,.003f,103+Noise()*17);
                Add(.095f*size,pan,.009f,.135f,.017f,3850,540);
                Gear(pan,.40f,.036f);
            }
            if(elapsed>=f.nextBreath){
                float effort=1-p.hp*.01f;
                float tone=p.direction>0?1150:1510;
                Add(.068f+.040f*effort,pan,.082f,.62f,0,tone,265);
                Add(.031f,pan,.12f,.48f,.29f,3150,1250);
                f.nextBreath=elapsed+(int)(Rate*(1.84f-.71f*effort+.31f*Noise()));
            }
        }
        internal bool Write(MediaEncoder movie,float after){
            if(disposed)throw new ObjectDisposedException(nameof(JadeSound));
            Actor(duel.left,ref viking);Actor(duel.right,ref samurai);
            for(int i=0;i<frames;i++){
                float l=0,r=0;
                for(int j=active-1;j>=0;j--){
                    ref Voice a=ref voices[j];
                    if(a.delay>0){a.delay--;continue;}
                    if(a.attack>0){
                        a.env+=a.attack;
                        if(a.env>=1){a.env=1;a.attack=0;}
                    }else a.env*=a.decay;
                    float value;
                    if(a.noise){
                        a.x+=a.u*(Noise()-a.x);
                        a.y+=a.v*(a.x-a.y);
                        value=a.x-a.y;
                    }else{
                        float x=a.x;
                        a.x=a.u*x+a.v*a.y;
                        a.y=a.u*a.y-a.v*x;
                        value=a.x;
                    }
                    value*=a.env;
                    l+=a.l*value;r+=a.r*value;
                    if(--a.life<=0)voices[j]=voices[--active];
                }
                // Asymmetric, damped first reflections from opposing walls.
                echoL+=.29f*(east[e]-echoL);echoR+=.28f*(west[w]-echoR);
                east[e]=.15f*l+.09f*r+.30f*echoR;
                west[w]=.15f*r+.09f*l+.32f*echoL;
                if(++e==east.Length)e=0;if(++w==west.Length)w=0;
                gust+=.00013f*(Noise()-gust);
                breezeL+=.071f*(Noise()-breezeL);breezeR+=.068f*(Noise()-breezeR);
                bassL+=.008f*(breezeL-bassL);bassR+=.008f*(breezeR-bassR);
                float wind=.051f+Math.Min(.032f,Math.Abs(gust)*1.75f);
                l+=echoL+wind*(breezeL-bassL);r+=echoR+wind*(breezeR-bassR);
                float t=after-(frames-1-i)/(float)Rate;
                float gain=2.03f*Math.Min(1,elapsed/(Rate*.18f))*Math.Max(0,Math.Min(1,(3.1f-t)/.83f));
                pcm[i*2]=Limit(l*gain);
                pcm[i*2+1]=Limit(r*gain);
                elapsed++;
            }
            return movie.AddSamples(pcm);
        }
        static float Limit(float x)=>x/(float)Math.Sqrt(1+1.28f*x*x);
    }
}
#endif
