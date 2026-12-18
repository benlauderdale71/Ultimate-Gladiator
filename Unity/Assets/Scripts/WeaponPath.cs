using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        // Additive control points in fighter space, relative to each captured
        // grip. Millimetres forward, up, across and degrees of wrist pitch.
        readonly struct Stroke {
            internal readonly Vector4 ready,load,hit,exit;
            internal readonly float sweep,close,delay;
            internal Stroke(Vector4 ready,Vector4 load,Vector4 hit,Vector4 exit,
                            float sweep,float close,float delay){
                this.ready=ready;this.load=load;this.hit=hit;this.exit=exit;
                this.sweep=sweep;this.close=close;this.delay=delay;
            }
        }
        static Vector4 K(float x,float y,float z,float pitch)=>new Vector4(x,y,z,pitch);
        // An offset is never a position target in world space. Neither the
        // opponent's movement nor the camera can redirect a stroke in progress.
        static readonly Stroke[] strokes={
            // Shield-side cover, high spear chamber, short downward line.
            new Stroke(K(-22,42,-5,6),K(-63,81,-18,-8),K(37,31,0,-4),K(-54,34,-9,2),-4,12,.46f),
            // Center guard, two-hand cut and check the point in front.
            new Stroke(K(18,-23,0,-10),K(-7,52,4,10),K(9,-7,0,-2),K(-14,-42,1,-6),3,0,.61f),
            // Carbine held close with a short stock impulse.
            new Stroke(K(-14,-17,0,0),K(14,9,0,0),K(0,0,0,0),K(-27,6,1,0),0,0,.22f),
            // Shield leads as the axe travels outside and over.
            new Stroke(K(-15,19,-24,7),K(-43,48,-48,10),K(11,-7,0,-3),K(17,-55,42,-14),-17,15,.57f),
            // Compact, canted draw with a quick return.
            new Stroke(K(0,-35,8,0),K(12,4,-15,0),K(0,0,0,0),K(5,-19,16,0),-6,0,.26f),
            // High diagonal carried to a low guard.
            new Stroke(K(-9,26,-4,10),K(-34,50,34,8),K(9,-4,0,-2),K(-13,-45,-36,-10),13,0,.55f),
            // Gladius returns behind the shield without a wide backswing.
            new Stroke(K(-36,-13,-11,-10),K(-58,-17,-26,-7),K(46,5,1,0),K(-64,-13,-19,-6),3,17,.33f),
            // Short spear comes up from below the hide shield.
            new Stroke(K(-26,-39,-15,-14),K(-36,-68,-22,-17),K(38,-13,-3,4),K(-19,38,17,9),7,23,.41f),
            // Talwar, draw across the edge instead of pushing through.
            new Stroke(K(6,35,-20,8),K(-13,34,-44,8),K(6,4,3,-3),K(-59,-18,41,-12),-22,11,.48f),
            // Longer horizontal spear action, return in the original line.
            new Stroke(K(26,7,0,-8),K(-72,11,12,0),K(54,4,0,0),K(-47,8,4,3),1,0,.38f),
            // Broad wooden spine, recover after the heavy impact.
            new Stroke(K(-22,3,-20,8),K(-42,39,-42,12),K(9,-21,2,-3),K(2,-51,25,-8),-14,0,.66f),
            // Alternate lines of the two-ended staff.
            new Stroke(K(12,-19,19,-11),K(-33,-13,49,7),K(14,8,0,-1),K(-5,18,-53,-6),23,0,.39f),
            // Passing saber stroke and withdraw.
            new Stroke(K(-5,17,13,3),K(-18,38,41,5),K(9,8,0,-3),K(-64,-36,-27,-13),18,0,.48f),
            // Claymore. Let the long blade continue below the hands.
            new Stroke(K(-25,35,6,11),K(-42,57,26,11),K(6,-18,0,-4),K(20,-69,-22,-11),9,0,.67f),
            // Deflect and return on the opposite diagonal.
            new Stroke(K(15,6,14,-3),K(-31,-25,37,-8),K(11,4,-1,1),K(-19,29,-35,13),17,0,.54f),
            // Short rising yatagan.
            new Stroke(K(-26,-14,-5,-8),K(-34,-49,-19,-9),K(18,0,1,3),K(17,53,20,13),-9,0,.31f),
            // Extend the rapier before committing the shoulders.
            new Stroke(K(48,3,-3,-16),K(35,13,14,-7),K(62,1,0,0),K(-29,8,-4,2),2,0,.18f),
            // Taller bow, firm forward hand, quiet release.
            new Stroke(K(8,-19,0,0),K(14,20,0,0),K(0,0,0,0),K(9,4,1,0),1,0,.51f),
            // Move both hands together through a broad naginata sweep.
            new Stroke(K(10,-42,-13,-9),K(-29,-31,-49,4),K(14,-5,0,0),K(-7,-18,58,-5),-24,0,.58f),
            // Fast alternating short-blade returns.
            new Stroke(K(7,23,-12,5),K(-15,23,-32,10),K(18,3,0,-1),K(-17,-26,36,-9),-16,0,.35f)
        };
        Vector4 handPath;
        float swingPlane,shieldLead,drawHand;
        int linkStartup;

        // Start a linked strike on the exit line of the previous blow.
        // A compact check retracts directly. Long cuts clear the opposing
        // guard on the return. Both offsets vanish at the contact tick.
        void LinkStroke(Attack a,float age,Stroke profile,ref Vector4 path,ref float plane,ref float cover){
            if(a==null||a.ranged||a.Chain<2||age>=a.hit)return;
            char previous=a.path[a.Chain-2];
            bool cut=previous=='d'&&!fighter.ranged;
            bool repeated=previous==a.key;
            float t=Mathf.Clamp01(age/a.hit);
            float arc=16*t*t*(1-t)*(1-t);
            float carry=1-t*t*(3-2*t);
            float lateral=cut?profile.exit.z:profile.load.z*.46f;
            path+=(cut?profile.exit:profile.ready*.3f)*carry;
            path.x-=arc*(repeated?49:cut?32:19);
            path.y+=arc*(previous=='s'?22:cut?profile.exit.y*.48f:-13);
            path.z+=arc*lateral*.64f;
            path.w+=arc*(cut?profile.exit.w*.68f:-3);
            plane-=profile.sweep*(cut?.55f:.18f)*arc;
            cover+=arc*(previous=='a'?.85f:.48f);
        }
        void TraceStroke(Combatant actor,float age,float dt){
            if(dt<=0)return;
            int id=fighter.id;
            var profile=strokes[id];
            var a=actor.attack;
            float cover=actor.blocking?1.5f:.62f,plane=0,draw=0;
            float free=a==null?1:a.Chain>1&&age<a.hit?0:1-Ramp(0,Mathf.Min(a.hit*.57f,6),age)*Ramp(a.total,a.LastBeat+2,age);
            Vector4 path=profile.ready*(free*(actor.stun>0||actor.y>0?0:actor.blocking?.42f:1));
            if(a!=null)for(int j=0;j<a.Count;j++){
                float beat=a.Beat(j),t=age-beat;
                float before=Mathf.Min(21,beat-(j>0?a.Beat(j-1):0));
                float after=Mathf.Min(23,(j+1<a.Count?a.Beat(j+1):a.total)-beat);
                if(t< -before||t>after)continue;
                float peak=-before*(1-profile.delay)*.85f;
                float prep=Ramp(-before,peak,t)*Ramp(0,peak,t);
                float strike=Ramp(peak,0,t)*Ramp(after*.43f,0,t);
                float follow=Ramp(0,after*.43f,t)*Ramp(after,after*.43f,t);
                int pose=a.special!=null?a.special.poses[j]:a.finisher!=null?a.finisher.pose:a.move.pose;
                bool blade=a.special!=null||a.finisher!=null?pose==6||pose==10:a.key=='d';
                if(a.ranged){
                    if(id==2||id==4||id==17){
                        follow=Ramp(0,1.8f,t)*Ramp(Mathf.Min(10,after),1.8f,t);
                        draw=(id==4||id==17)?follow:0;
                    }else continue;
                }else if(!blade){
                    if(gear.HasShield&&(a.special!=null?pose==4:id==8?a.key=='s':a.key=='a'))
                        cover+=1.72f*strike-.43f*prep;
                    continue;
                }
                float side=(j%2==1&&(id==11||id==14||id==19))?-1:1;
                var v=profile.load*prep+profile.hit*strike+profile.exit*follow;
                v.z*=side;
                if(id==11||id==19)v.w*=side;
                path+=v;
                plane+=side*profile.sweep*(prep-follow);
                cover+=.45f*prep+.67f*follow;
            }
            LinkStroke(a,age,profile,ref path,ref plane,ref cover);
            float mix=1-Mathf.Exp(-dt*54);
            handPath=Vector4.LerpUnclamped(handPath,path,mix);
            swingPlane=Mathf.LerpUnclamped(swingPlane,plane,mix);
            shieldLead=Mathf.LerpUnclamped(shieldLead,cover*profile.close,mix);
            drawHand=Mathf.LerpUnclamped(drawHand,draw,mix);
        }
    }
}
