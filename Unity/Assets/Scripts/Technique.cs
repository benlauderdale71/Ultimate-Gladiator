using UnityEngine;

namespace Gladiators
{
    // Offsets from the captured rig. Positions are in centimetres and
    // rotations are degrees. Nothing in this layer moves the collision root.
    internal sealed partial class FighterView
    {
        internal readonly struct Rhythm {
            internal readonly float tempo,pause,weight,guard,lead,step;
            internal Rhythm(float tempo,float pause,float weight,float guard,float lead,float step){
                this.tempo=tempo;this.pause=pause;this.weight=weight;
                this.guard=guard;this.lead=lead;this.step=step;
            }
        }
        // Cadence, delay before acceleration, weight over the front leg,
        // weapon and free hand elevation, lateral step in mm.
        internal static readonly Rhythm[] rhythm={
            new Rhythm(3.45f,.40f, 1,  0,  9,16), // Spartan
            new Rhythm(3.02f,.68f,-2,  7,  0,12), // Samurai
            new Rhythm(4.16f,.19f, 2, -2,  0,10), // SEAL
            new Rhythm(3.30f,.61f, 0, 10,  6,24), // Viking
            new Rhythm(4.36f,.25f,-3, -5,  4,29), // Mongol
            new Rhythm(2.89f,.54f,-1,  9,  0,13), // Crusader
            new Rhythm(3.76f,.33f, 2, -4, 12,11), // Roman
            new Rhythm(4.53f,.47f, 3, -6,  7,34), // Zulu
            new Rhythm(3.83f,.57f,-1, 12,  3,21), // Rajput
            new Rhythm(3.11f,.29f, 0, -3, -4,14), // Immortal
            new Rhythm(3.89f,.72f, 1, 13, -5,31), // Jaguar
            new Rhythm(4.65f,.44f, 0, -8,  0,39), // Maori
            new Rhythm(4.05f,.53f,-2,  8, -5,27), // Mamluk
            new Rhythm(2.72f,.74f,-3, 15,  0,22), // Highlander
            new Rhythm(3.60f,.49f,-1,  6,  8,20), // Ming
            new Rhythm(4.30f,.36f, 2,  4,  1,19), // Janissary
            new Rhythm(3.98f,.23f,-3, -2,-12,17), // Musketeer
            new Rhythm(2.86f,.56f,-2, -6, -4,12), // Nubian
            new Rhythm(3.22f,.62f,-1,-10,  0,28), // Onna
            new Rhythm(4.89f,.41f, 3,  5,  6,32)  // Agojie
        };
        struct Motion {
            public float x,y,z,tilt,yaw,lift,guard,edge,roll;
            public void Add(float w,float x,float y,float z,float tilt,float yaw,float lift,float guard=0,float edge=0,float roll=0){
                this.x+=w*x;this.y+=w*y;this.z+=w*z;this.tilt+=w*tilt;this.yaw+=w*yaw;
                this.lift+=w*lift;this.guard+=w*guard;this.edge+=w*edge;this.roll+=w*roll;
            }
        }
        // Winding, extension, follow-through and retraction overlap. The
        // captured contact pitch remains authoritative at the strike beat.
        static void Weapon(ref Motion m,int id,float w,float e,float f,float r,float side){
            switch(id){
                case 0: // Keep the shield between the spear and the opponent.
                    m.Add(w,-2,-1,0,2,4,-7,10);m.Add(e,5,-1,0,-2,3,0,6);
                    m.Add(f,-3,0,0,2,-4,4,9);break;
                case 1: // Centred two-hand cut, edge returns to the centre.
                    m.Add(w,-2,2,0,3,4,17,0,7);m.Add(f,1,-3,1,-4,-7,-15,0,-9);
                    m.Add(r,-2,1,0,1,4,8);break;
                case 2: // Draw the knife across the ribs, then return to guard.
                    m.Add(w,-2,1,1,3,5,9);m.Add(e,3,-1,0,-2,-2,-6);
                    m.Add(f,1,-2,-1,-3,-6,-10);break;
                case 3: // Axe comes around the shield, then falls past the hip.
                    m.Add(w,-3,2,3,4,8,14,8,8,11);m.Add(f,3,-4,-3,-6,-9,-18,4,-12,-12);
                    m.Add(r,-2,-1,1,3,4,-6,11);break;
                case 4: m.Add(w,-4,1,-4,5,6,11);m.Add(e,5,-3,4,-4,-7,-12);m.Add(f,2,-1,2,-2,4,-6);break;
                case 5: // Two-handed descending diagonal, recover under control.
                    m.Add(w,-2,1,-2,1,8,12,0,6,-9);m.Add(f,1,-2,2,-3,-8,-11,0,-6,10);break;
                case 6: // Short thrust from behind the scutum.
                    m.Add(w,-1,-2,0,2,-5,-10,11);m.Add(e,3,-1,0,0,-3,0,9);
                    m.Add(f,-4,0,0,2,2,-6,13);break;
                case 7: // Forward shield beat followed by a rising short spear.
                    m.Add(w,1,-3,-2,-2,-7,-14,14);m.Add(e,4,1,1,1,4,0,2);
                    m.Add(f,0,2,3,3,6,12,-4,7);break;
                case 8: // Curving talwar draw, buckler high on the return.
                    m.Add(w,-2,1,3,3,9,9,6,10,12);m.Add(f,-2,-2,-3,2,-11,-8,12,-15,-17);break;
                case 9: // Long extension over the front leg and straight retrieval.
                    m.Add(w,-4,0,0,2,2,-3,-3);m.Add(e,6,-2,0,-3,3,0,-4);
                    m.Add(f,-2,-1,0,1,-3,0,5);break;
                case 10: // Obsidian-edged club, deep load and committed landing.
                    m.Add(w,-2,-3,2,5,9,16,-8,8,9);m.Add(f,3,-4,-2,-6,-7,-19,7,-8,-9);break;
                case 11: // Two-ended taiaha changes line on successive beats.
                    m.Add(w,-2,-2,4*side,3,11*side,side*13,0,4,13*side);
                    m.Add(f,1,-2,-4*side,-1,-12*side,-side*12,0,-6,-13*side);break;
                case 12: // Retreat through the end of the saber cut.
                    m.Add(w,0,0,-3,1,-7,14,-5,4,-12);m.Add(f,-5,-1,3,4,9,-8,8,-12,13);
                    m.Add(r,-3,1,1,2,4,6,2);break;
                case 13: // Long two-hand blade and a slower rising recovery.
                    m.Add(w,-4,2,1,6,8,14,0,7);m.Add(f,3,-4,-1,-5,-7,-17,0,-8);
                    m.Add(r,0,-2,0,-2,2,-9);break;
                case 14: // Deflect across the body, cut back on the other line.
                    m.Add(w,-2,-1,-3,2,-10,-7,8,8,-16);m.Add(f,1,0,2,1,10,11,-6,-7,15);break;
                case 15: // Tight rising cut with an immediate forward return.
                    m.Add(w,-1,-2,1,1,-4,-12,5,-6);m.Add(f,3,1,-1,-1,6,13,3,10);break;
                case 16: // Rapier point travels first, torso catches up on extension.
                    m.Add(w,-1,0,0,2,-6,-1,-12);m.Add(e,6,-3,0,-3,0,0,-16);
                    m.Add(f,-4,2,0,3,-5,1,-8);break;
                case 17: m.Add(w,-4,1,0,4,6,4);m.Add(e,6,-2,1,-5,-8,-4);m.Add(f,-2,0,-1,1,4,3);break;
                case 18: // Naginata sweep, broad horizontal return.
                    m.Add(w,-3,-2,3,1,13,9,0,6,14);m.Add(f,1,-3,-3,-2,-14,-6,0,-7,-15);
                    m.Add(r,-2,1,1,2,5,7);break;
                case 19: // Rebound into the next short diagonal.
                    m.Add(w,1,-2,2*side,-2,6*side,9*side,5,5,8*side);
                    m.Add(f,2,0,-2*side,1,-7*side,-10*side,7,-9,-9*side);break;
            }
        }

        // Lead check and secondary beat are separate from the main weapon.
        // Values at peak extension. The arm carrying the prop stays clear of
        // the striking limb. A returns by the short line, S carries further.
        static void Inside(ref Motion m,int id,bool second,float w,float e,float f){
            switch(id){
                case 0: if(second)m.Add(e,-1,0,1,3,3,-7,10);
                        else m.Add(e,3,-1,0,-2,-5,-6,7);break;
                case 1: if(second)m.Add(e,-2,0,2,3,-6,11);
                        else m.Add(e,2,-1,0,-1,4,-7,0,-3);break;
                case 2: if(second)m.Add(e,-1,-1,1,1,5,4,2);
                        else m.Add(e,2,-1,-1,-2,3,1,0);break;
                case 3: if(second)m.Add(e,-2,0,-1,4,6,9,5);
                        else m.Add(w+e,1,-1,1,-1,-6,10,3);break;
                case 4: if(second)m.Add(e,-3,0,3,4,-6,6,12);
                        else m.Add(e,1,-1,-2,-1,-5,-6,9);break;
                case 5: if(second)m.Add(e,-2,0,-2,2,5,8);
                        else m.Add(e,3,-2,0,-3,-4,-5,0,4);break;
                case 6: if(second)m.Add(e,1,1,0,-2,3,-5,8);
                        else m.Add(e,2,-1,-1,-3,-4,-8,4);break;
                case 7: if(second)m.Add(e,2,1,-1,-1,-6,8,3);
                        else m.Add(e,3,-2,2,-2,6,-7,6);break;
                case 8: if(second)m.Add(e,2,0,2,-1,5,11,3);
                        else m.Add(w+f,-1,1,-2,1,-5,6,5,9);break;
                case 9: if(second)m.Add(e,-2,-1,1,2,-5,-7,3);
                        else m.Add(e,3,0,0,-1,5,2,-4);break;
                case 10:if(second)m.Add(e,4,-2,-2,-3,7,5,-5);
                        else m.Add(e,3,-3,1,-4,-4,7,4);break;
                case 11:if(second)m.Add(e,2,-1,2,-2,-8,-4,0,-5);
                        else m.Add(e,1,1,-2,0,8,5,0,5);break;
                case 12:if(second)m.Add(e,2,-1,-2,-2,8,12,-2);
                        else m.Add(f,-3,0,2,2,-6,-5,6);break;
                case 13:if(second){m.Add(w,-2,1,2,2,8,12);m.Add(f,1,-2,-2,-2,-9,-11);}
                        else m.Add(e,3,-1,1,-4,-6,-5);break;
                case 14:if(second)m.Add(e,3,-1,2,-1,-8,4,-4);
                        else m.Add(e,1,0,-1,1,6,7,4);break;
                case 15:if(second)m.Add(e,-1,1,2,2,-5,6,3);
                        else m.Add(e,2,1,0,0,-3,5,0,4);break;
                case 16:if(second)m.Add(e,4,-2,0,-2,2,-2,-11);
                        else m.Add(f,-2,1,0,1,-5,2,-8,-4);break;
                case 17:if(second)m.Add(e,2,0,-2,-2,4,3,11);
                        else m.Add(f,-3,1,1,2,4,-3,7);break;
                case 18:if(second)m.Add(e,-1,-1,2,3,6,7);
                        else m.Add(e,2,-1,3,-1,-8,-6,0,5);break;
                case 19:if(second)m.Add(e,0,0,-2,3,-8,9,5);
                        else m.Add(e,2,-1,2,-1,7,-4,4,-3);break;
            }
        }

        Motion Technique(Combatant actor,float age,float gait,float phase,float ready){
            int id=fighter.Rig;
            var pace=rhythm[id];
            var m=new Motion();
            var a=actor.attack;
            float relaxed=(a==null?1:1-Ramp(0,Mathf.Min(5,a.hit*.68f),age)*
                Ramp(a.total,a.LastBeat+1,age))*ready;
            float swing=Mathf.Sin(phase*.59f+id);
            m.Add(relaxed,pace.weight,-Mathf.Abs(gait)*1.2f,pace.step*.1f*(gait+.27f*swing),
                -pace.weight*.63f,pace.weight+pace.step*.16f*gait,pace.guard+1.7f*swing,pace.lead-2*swing);
            if(actor.blocking)m.Add(1,-1,-2,0,3,-pace.weight,pace.guard*.46f+4,pace.lead*.48f+5);
            if(a==null){
                float run=Mathf.Clamp(actor.vx*actor.direction/fighter.speed,-1,1);
                if(actor.dash>0)
                    m.Add(1,run*pace.step*.12f,-pace.tempo,0,-5*run,-.4f*pace.guard,
                        -.44f*pace.guard,gear.HasShield?9:pace.lead*.4f);
                else if(actor.clip==3)
                    m.Add(Mathf.Sin(Mathf.PI*actor.phase),-pace.weight,0,pace.step*.05f,
                        1.4f*pace.weight,pace.lead*.5f,pace.guard*.64f,pace.lead*.66f);
                else if(actor.clip==1)
                    m.Add(gait*run,pace.weight,.38f*pace.tempo,0,1,pace.step*.14f,
                        -pace.guard*.31f,pace.lead*.38f);
                return m;
            }
            for(int i=0;i<a.Count;i++){
                float beat=a.Beat(i),t=age-beat;
                float before=Mathf.Min(18,i==0?beat:beat-a.Beat(i-1));
                float after=Mathf.Min(22,(i+1==a.Count?a.total:a.Beat(i+1))-beat);
                float crest=-before*(.64f-.37f*pace.pause);
                float w=Ramp(-before,crest,t)*Ramp(0,crest,t);
                float e=Ramp(-before*.42f,0,t)*Ramp(after*.44f,0,t);
                float f=Ramp(0,after*.29f,t)*Ramp(after*.84f,after*.36f,t);
                float r=Ramp(after*.37f,after*.69f,t)*Ramp(after,after*.69f,t);
                float side=(i&1)==0?1:-1;
                if(a.ranged){
                    float kick=Ramp(0,1.7f,t)*Ramp(Mathf.Min(10,after),1.7f,t);
                    if(id==2||a.key=='e'&&(id==15||id==16)){
                        float power=id==2?.58f:1;
                        m.Add(w,2,-1,0,-1,0,-2);
                        m.Add(kick*power,-4,1,0,3,-2,7);
                        m.Add(r,1,-1,0,-1,2,-2);
                    }else{
                        bool shaft=a.move.type=="pierce";
                        m.Add(w,-3,1,pace.step*.1f,3,9,shaft?11:16,-4);
                        m.Add(f,3,-2,-2,-4,-10,shaft?-11:-16,3);
                    }
                    continue;
                }
                if(a.technique?.lower==true){
                    // Lift the guard over the supporting side without
                    // inheriting an inside punch from the secondary button.
                    float brace=a.technique.leg==1?1:-1;
                    m.Add(w,0,-.8f,brace*.74f,.5f,-2*brace,1,3);
                    m.Add(e,0,0,brace*.6f,0,0,0,4);
                    m.Add(f,0,-.5f,0,0,brace*1.5f,0,2);
                    continue;
                }
                int pose=a.special!=null?a.special.poses[i]:a.finisher!=null?a.finisher.pose:a.move.pose;
                bool weaponBeat=a.finisher!=null||(a.special!=null?pose==6||pose==10:a.key=='d');
                if(filmOpponent!=null&&fighter.unarmed)weaponBeat=false;
                bool secondary=a.special!=null?pose==5||pose==9:a.key=='s';
                if(!weaponBeat)Inside(ref m,id,secondary,w,e,f);
                if(weaponBeat){
                    Weapon(ref m,id,w,e,f,r,side);
                }else if(a.key=='s'&&(fighter.moves[1]=="Kick"||fighter.moves[1]=="Boot"||fighter.moves[1]=="Knee")){
                    bool knee=fighter.moves[1]=="Knee";
                    m.Add(w,-1,-2,-1,1,pace.weight,pace.guard*.63f,pace.lead);
                    m.Add(e,knee?1:-2,knee?2:0,pace.step*.05f,knee?-2:4,-3,3,5);
                    m.Add(f,-1,-1,0,2,4,-5,pace.lead*.5f);
                }else if(gear.HasShield&&(a.special!=null?pose==4:id==8?secondary:!secondary)){
                    m.Add(w,-2,-1,1,2,-6,pace.guard,5);
                    m.Add(e,pace.weight+3,-2,0,-2,6,-3,0);
                    m.Add(f,-2,0,-1,1,-4,4,pace.lead);
                }else{
                    bool feint=a.key=='a'&&fighter.moves[0]=="Feint";
                    m.Add(w,feint?2:-1,-1,pace.step*.08f,2,pace.weight-4,pace.guard*.8f,pace.lead*.6f);
                    m.Add(f,feint?-4:1,-1,-pace.step*.06f,feint?3:-2,6,-5,pace.lead*.7f);
                }
            }
            return m;
        }
    }
}
