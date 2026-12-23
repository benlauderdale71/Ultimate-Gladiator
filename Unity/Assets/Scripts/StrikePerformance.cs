using UnityEngine;
namespace Gladiators {
    internal sealed partial class FighterView {
        // One performance per fighter. Each column describes an action's
        // transfer of weight in mm, rise, rotation (degrees) and guard lift.
        // A, S, D, E. A positive rotation leads with the off shoulder.
        readonly struct Sequence {
            internal readonly Vector4 first,second,weapon,release;
            internal readonly float gather,follow;
            public Sequence(float start,float end,Vector4 a,Vector4 s,Vector4 d,Vector4 e){
                first=a;second=s;weapon=d;release=e;gather=start;follow=end;
            }
        }
        static Vector4 PoseKey(float step,float rise,float angle,float cover)=>new Vector4(step,rise,angle,cover);
        static readonly Sequence[] scores={
            new Sequence(.61f,1.33f,PoseKey(36,-16,10,21),PoseKey(-9,17,-6,34),PoseKey(29,-13,-8,26),PoseKey(16,5,-14,9)), // Spartan
            new Sequence(.53f,1.46f,PoseKey(19,-7,6,5),PoseKey(-8,14,-4,12),PoseKey(34,-23,-6,-14),PoseKey(9,4,-9,12)), // Samurai
            new Sequence(.72f,1.22f,PoseKey(12,-14,5,31),PoseKey(4,8,-5,32),PoseKey(19,-18,-9,37),PoseKey(7,-16,-2,1)), // SEAL
            new Sequence(.50f,1.49f,PoseKey(39,-21,14,32),PoseKey(-12,15,5,30),PoseKey(24,-29,-15,-22),PoseKey(29,13,-16,11)), // Viking
            new Sequence(.65f,1.24f,PoseKey(8,-6,9,6),PoseKey(-17,10,-9,14),PoseKey(-8,7,11,2),PoseKey(-11,9,13,1)), // Mongol
            new Sequence(.46f,1.41f,PoseKey(31,-10,-5,12),PoseKey(-6,9,7,19),PoseKey(25,-19,-12,9),PoseKey(13,12,-11,-3)), // Crusader
            new Sequence(.73f,1.27f,PoseKey(28,-9,8,13),PoseKey(11,20,7,28),PoseKey(16,-13,-7,30),PoseKey(22,5,-13,17)), // Legionary
            new Sequence(.64f,1.21f,PoseKey(32,-26,11,19),PoseKey(10,29,5,24),PoseKey(41,-24,-12,15),PoseKey(25,18,-14,12)), // Zulu
            new Sequence(.69f,1.39f,PoseKey(-17,5,-7,17),PoseKey(25,-16,13,18),PoseKey(12,7,-17,-12),PoseKey(16,11,-12,5)), // Rajput
            new Sequence(.54f,1.32f,PoseKey(17,-14,7,15),PoseKey(-9,19,-6,16),PoseKey(32,-9,-10,6),PoseKey(9,17,-13,8)), // Immortal
            new Sequence(.43f,1.56f,PoseKey(35,-15,-7,18),PoseKey(28,7,9,2),PoseKey(21,-33,-16,-27),PoseKey(21,13,-13,4)), // Jaguar
            new Sequence(.57f,1.48f,PoseKey(16,-22,-9,21),PoseKey(23,-17,12,12),PoseKey(19,12,-18,-13),PoseKey(13,-6,-12,12)), // Maori
            new Sequence(.66f,1.43f,PoseKey(6,12,10,16),PoseKey(21,-8,11,32),PoseKey(15,9,-14,7),PoseKey(8,6,-10,16)), // Mamluk
            new Sequence(.42f,1.57f,PoseKey(32,-24,8,11),PoseKey(20,-18,14,-6),PoseKey(31,-28,-17,-31),PoseKey(26,9,-14,-6)), // Highlander
            new Sequence(.60f,1.38f,PoseKey(11,-17,8,28),PoseKey(26,5,8,13),PoseKey(12,-13,-15,30),PoseKey(12,12,-9,10)), // Ming
            new Sequence(.62f,1.29f,PoseKey(13,6,-7,15),PoseKey(-15,11,10,25),PoseKey(28,-11,-12,10),PoseKey(5,-12,-4,3)), // Janissary
            new Sequence(.76f,1.26f,PoseKey(9,9,-6,-14),PoseKey(27,-12,-6,-21),PoseKey(46,-17,-9,-41),PoseKey(16,-4,-6,-11)), // Musketeer
            new Sequence(.52f,1.31f,PoseKey(-4,11,11,12),PoseKey(22,9,13,6),PoseKey(-12,16,14,0),PoseKey(-14,12,16,0)), // Nubian
            new Sequence(.48f,1.58f,PoseKey(18,-11,6,-9),PoseKey(-18,12,10,18),PoseKey(26,-22,-18,-8),PoseKey(17,7,-14,12)), // Onna
            new Sequence(.67f,1.23f,PoseKey(19,-23,-9,18),PoseKey(5,22,-11,29),PoseKey(37,-21,-14,22),PoseKey(31,10,-15,8)) // Agojie
        };
        // The clock is normalized on the hit window. Anticipation travels
        // from the hips to the point. A separate recovery brings the shield
        // back before the stance settles. Distances are in metres.
        BodyTake HopliteAttack(int slot,bool ranged,float t,float gain){
            float Beat(float start,float apex,float end)=>gain*Ramp(start,apex,t)*Ramp(end,apex,t);
            float crouch=Beat(.04f,.49f,.93f),drive=Beat(.35f,.86f,1.51f);
            float press=Beat(.52f,1,1.42f),check=Beat(.98f,1.31f,1.79f);
            float home=Beat(1.14f,1.54f,2);
            var k=new BodyTake();
            if(ranged){
                float wind=Beat(0,.61f,1.07f),cast=Beat(.61f,1.09f,1.67f);
                k.root=new Vector3(.029f*drive-.021f*wind,.019f*press-.009f*check,0);
                k.shoulder=12*wind-10*cast+2*home;k.hip=5*crouch-5*drive;
                k.weapon=new Vector3(-.038f*wind,.029f*wind-.018f*check,-.017f*cast);
                k.elbow=new Vector3(-.041f*wind,.034f*wind-.019f*cast,-.026f*wind);
                k.guard=new Vector3(.015f*crouch-.017f*cast,-.026f*drive,.017f*press);
            }else if(slot==0){
                float brace=Beat(.17f,.65f,1.14f);
                k.root=new Vector3(.045f*drive-.021f*crouch,-.024f*brace-.009f*check,.015f*drive);
                k.hip=6*drive-2*home;k.shoulder=10*press-6*crouch-3*home;
                k.guard=new Vector3(.036f*press-.024f*crouch,.018f*brace-.013f*check,.012f*press);
                k.offElbow=new Vector3(.019f*drive,-.022f*brace,.027f*press);
                k.weapon=new Vector3(-.032f*drive,.021f*brace,-.014f*drive);
                k.elbow=new Vector3(-.024f*drive,-.016f*check,-.018f*drive);
            }else if(slot==1){
                float lift=Beat(.12f,.69f,1.24f);
                k.root=new Vector3(-.018f*lift+.024f*press,.021f*lift-.019f*check,-.012f*drive);
                k.hip=-9*drive+3*check;k.shoulder=7*lift-4*check;
                k.knee=new Vector3(.017f*drive,.023f*lift,-.011f*lift);
                k.guard=new Vector3(.023f*lift,.026f*lift,.017f*press);
                k.weapon=new Vector3(-.021f*drive,-.022f*press,-.024f*lift);
                k.elbow=new Vector3(-.022f*press,.021f*drive,-.029f*press);
            }else{
                float draw=Beat(.02f,.54f,.97f),point=Beat(.63f,1,1.34f);
                k.root=new Vector3(.041f*drive-.018f*draw,-.018f*drive-.009f*draw,-.009f*press);
                k.hip=4*crouch-6*drive;k.shoulder=8*draw-11*press+2*home;
                k.weapon=new Vector3(.028f*point-.031f*draw-.014f*check,.012f*draw-.009f*check,.011f*point);
                k.guard=new Vector3(.022f*draw-.018f*press+.024f*check,.024f*drive+.012f*check,.016f*drive);
                k.elbow=new Vector3(-.043f*draw,.019f*draw-.02f*check,-.021f*draw);
                k.offElbow=new Vector3(-.017f*press,-.013f*check,.014f*drive);
            }
            k.chest=new Vector3(.011f*drive-.005f*home,-.009f*check,.002f*k.shoulder);
            k.gaze=new Vector3(.005f*drive,-.005f*crouch,-.001f*k.shoulder);
            k.backKnee=new Vector3(-.009f*crouch+.006f*drive,0,.006f*check);
            return k;
        }
        BodyTake Perform(int slot,bool ranged,float phase,float gain){
            if(fighter.Rig==0)return HopliteAttack(slot,ranged,phase,gain);
            var s=scores[fighter.Rig];
            var k=ranged?s.release:slot==0?s.first:slot==1?s.second:s.weapon;
            float Peak(float at,float end)=>Ramp(0,at,phase)*Ramp(end,at,phase);
            float load=Peak(s.gather,1),extend=Peak(1,s.follow+.28f);
            float turn=Peak(s.follow,2);
            float weight=gain*(extend-.58f*load+.45f*turn);
            float coil=gain*(.78f*load-.74f*extend-turn);
            float drift=k.z*.001f;
            return new BodyTake{
                root=new Vector3(k.x*weight,k.y*weight-9*load,-k.z*coil*.63f)*.001f,
                hip=k.z*(.35f*coil-.21f*extend),shoulder=k.z*coil,
                chest=new Vector3(.00034f*k.x*weight,.0005f*k.y*weight,drift*coil),
                gaze=new Vector3(.004f*weight,.003f*weight,-drift*.64f*coil),
                weapon=new Vector3(-.014f*load,.00082f*k.y*(turn-load),drift*coil*1.26f),
                guard=new Vector3(.00044f*k.x*weight,.001f*k.w*weight,-drift*coil),
                elbow=new Vector3(-.018f*load,.00065f*k.y*weight,drift*coil*1.65f),
                offElbow=new Vector3(.007f*turn,.0007f*k.w*weight,-drift*coil),
                knee=new Vector3(.008f*weight,0,drift*coil*.8f),
                backKnee=new Vector3(-.006f*weight,0,-drift*coil)
            };
        }
    }
}
