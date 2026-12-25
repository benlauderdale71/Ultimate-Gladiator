using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        // Choreography keyed by Bloodlines publication number. A rig supplies
        // the impact, grip sockets and step. These keys direct the upper body
        // on the approach and release. See Stance-Evidence.md for context.
        readonly struct ActionKey {
            public readonly Vector3 weight,hand,free;
            public readonly float yaw;
            // Weight shift xyz (mm), yaw (degrees), main and free hands xy (mm).
            public ActionKey(int x,int y,int z,int angle,int mx,int my,int fx,int fy){
                weight=new Vector3(x,y,z)*.001f;
                yaw=angle;
                hand=new Vector3(mx,my,-angle*1.8f)*.001f;
                free=new Vector3(fx,fy,angle*1.45f)*.001f;
            }
        }
        readonly struct Inflection {
            public readonly ActionKey entry,exit;
            public Inflection(ActionKey entry,ActionKey exit){
                this.entry=entry;this.exit=exit;
            }
        }
        readonly struct Interpretation {
            public readonly Inflection opener,secondary,finish;
            public readonly float gather,release,angle;
            public readonly Vector3 main,free;
            public Interpretation(Inflection a,Inflection s,Inflection d,
                int prepare,int recover,int reach,int height,int freeHand,int turn){
                opener=a;secondary=s;finish=d;
                gather=.01f*prepare;release=.01f*recover;angle=turn;
                main=new Vector3(reach,height,-1.5f*turn)*.001f;
                free=new Vector3(freeHand,.45f*(freeHand-height),turn)*.001f;
            }
        }
        static class Repertoire {
            // Independently keyed preparation and recoil. The turn is signed
            // relative to the weapon shoulder and mirrored on a return swing.
            static readonly Inflection Wall=new Inflection(
                new ActionKey(-16, -17, 5, 6, -24, 13, 19, 37), new ActionKey(-13, -6, -9, -3, 6, 7, 31, 29));
            static readonly Inflection Rim=new Inflection(
                new ActionKey(-25, 4, 28, 11, -41, 17, 23, 49), new ActionKey(-13, 8, -12, -7, 12, -9, 38, -21));
            static readonly Inflection Ram=new Inflection(
                new ActionKey(-24, -17, -7, 9, -27, -8, -9, 23), new ActionKey(34, -14, -9, 4, -29, 8, 31, 41));
            static readonly Inflection Rise=new Inflection(
                new ActionKey(-9, -19, 11, 6, 4, -23, 37, 57), new ActionKey(8, 9, -14, -6, -22, 24, 14, 31));
            static readonly Inflection Shield=new Inflection(
                new ActionKey(-24, 2, -18, 8, -33, 28, 16, 47), new ActionKey(14, -13, 17, -8, 8, -27, 23, 19));
            static readonly Inflection Pin=new Inflection(
                new ActionKey(7, -6, 5, -3, 22, 9, 30, -23), new ActionKey(-24, 1, -16, 7, -21, 21, -9, 17));
            static readonly Inflection Catch=new Inflection(
                new ActionKey(-16, 5, 19, 4, -23, -9, 31, 41), new ActionKey(-9, -6, 11, -9, 15, 6, -20, -18));
            static readonly Inflection Stop=new Inflection(
                new ActionKey(-6, -4, 8, 4, -24, 9, 31, 22), new ActionKey(-28, 5, -6, -2, -33, -6, 4, 27));
            static readonly Inflection Beat=new Inflection(
                new ActionKey(11, 5, -13, -6, 24, 24, 16, -19), new ActionKey(-19, -5, 9, 6, -24, -15, 12, 13));
            static readonly Inflection Probe=new Inflection(
                new ActionKey(14, 1, 9, -4, 34, -9, 24, 7), new ActionKey(-29, 4, -13, 9, -32, 27, -23, 17));
            static readonly Inflection Feign=new Inflection(
                new ActionKey(15, -9, -21, -8, 28, -24, 14, -21), new ActionKey(-27, 3, 25, 10, -18, 36, 29, 16));
            static readonly Inflection Brace=new Inflection(
                new ActionKey(-22, -23, 18, 4, -21, 5, 7, 27), new ActionKey(12, -18, -17, -5, 3, -7, 32, 14));
            static readonly Inflection Cover=new Inflection(
                new ActionKey(-17, -8, 10, 6, -28, 28, 11, 48), new ActionKey(2, -12, -8, 3, 17, 12, 31, 29));
            static readonly Inflection Tuck=new Inflection(
                new ActionKey(-13, -5, 18, 7, -26, -17, 6, 24), new ActionKey(-23, -14, 8, -5, -13, 23, 8, 37));
            static readonly Inflection Knee=new Inflection(
                new ActionKey(9, -9, 21, 6, 16, 25, 13, 49), new ActionKey(-12, 3, 13, -6, -6, 41, 29, 22));
            static readonly Inflection Chamber=new Inflection(
                new ActionKey(-31, 4, 13, 9, -24, 34, 4, 21), new ActionKey(-18, -15, -17, -7, -8, -15, 11, 19));
            static readonly Inflection Slip=new Inflection(
                new ActionKey(-26, 1, -31, 11, -34, -9, 19, 24), new ActionKey(-29, 6, 33, -8, 17, 7, -5, 15));
            static readonly Inflection Spring=new Inflection(
                new ActionKey(-18, -23, -8, 5, -13, -18, 13, 24), new ActionKey(19, -17, 11, -6, 7, 28, 15, 32));
            static readonly Inflection Reach=new Inflection(
                new ActionKey(21, -7, -9, -6, 29, 19, -18, 5), new ActionKey(12, -5, 11, 6, -31, 3, 24, 11));
            static readonly Inflection Spear=new Inflection(
                new ActionKey(-26, 2, 5, 6, -49, 4, 18, 17), new ActionKey(-26, 3, -7, 4, -51, -12, 15, 18));
            static readonly Inflection Point=new Inflection(
                new ActionKey(-10, 0, -9, 4, 25, 13, 8, -11), new ActionKey(-32, 1, 8, 7, -39, 9, 8, 24));
            static readonly Inflection Shaft=new Inflection(
                new ActionKey(-21, -10, -5, 3, -49, -13, 4, 17), new ActionKey(7, -14, 9, 2, -34, -6, 8, 14));
            static readonly Inflection Lunge=new Inflection(
                new ActionKey(-12, -4, 6, 4, 30, 8, -20, -3), new ActionKey(32, -19, -9, -8, 27, -13, -25, -8));
            static readonly Inflection Draw=new Inflection(
                new ActionKey(-23, 3, -12, 6, -39, -13, 19, 12), new ActionKey(-17, 4, -8, 6, -53, 3, 11, 27));
            static readonly Inflection Return=new Inflection(
                new ActionKey(-14, -6, 9, 8, -26, 26, -4, 17), new ActionKey(-12, 7, 17, -7, 5, 45, 3, 22));
            static readonly Inflection Round=new Inflection(
                new ActionKey(-19, 1, -18, 11, -36, 33, 8, -13), new ActionKey(9, -8, 25, -11, -11, -26, 26, 17));
            static readonly Inflection Chop=new Inflection(
                new ActionKey(-24, 9, -13, 9, -27, 57, 8, 29), new ActionKey(26, -22, 19, -9, 31, -54, 15, -11));
            static readonly Inflection Sweep=new Inflection(
                new ActionKey(-15, 3, 27, 10, -23, 12, 11, 9), new ActionKey(16, -7, -26, -10, 7, -19, 17, 13));
            static readonly Inflection Center=new Inflection(
                new ActionKey(-13, 6, 2, 4, 0, 33, 3, 23), new ActionKey(8, -4, -4, -3, 30, 3, 21, 8));
            static readonly Inflection Drive=new Inflection(
                new ActionKey(-27, -17, 6, 5, -25, -21, 19, 16), new ActionKey(32, -18, -5, -6, 12, -11, 31, 13));
            static readonly Inflection Fall=new Inflection(
                new ActionKey(-17, 8, 4, 5, -9, 62, 8, 41), new ActionKey(24, -26, 11, -7, 24, -57, 9, -17));
            static readonly Inflection Cross=new Inflection(
                new ActionKey(-11, 1, 12, 9, -38, -3, 21, 31), new ActionKey(8, -7, -16, -11, -36, 9, 8, 24));
            static readonly Inflection Lift=new Inflection(
                new ActionKey(-13, -16, 15, 8, -31, -24, 14, 7), new ActionKey(7, 6, -19, -7, -21, 58, 23, 5));
            static readonly Inflection HookBack=new Inflection(
                new ActionKey(11, -5, 17, 7, 42, 19, 7, -16), new ActionKey(-29, -16, -18, -8, -55, -22, 9, 15));
            static readonly Inflection Heavy=new Inflection(
                new ActionKey(-28, 6, -11, 8, -25, 47, 16, -3), new ActionKey(24, -27, 23, -12, 18, -52, 28, -9));
            static readonly Inflection Slice=new Inflection(
                new ActionKey(-8, -11, -16, 7, -19, 26, 3, -11), new ActionKey(4, -4, 21, -8, -9, -35, 28, 14));
            static readonly Inflection Palm=new Inflection(
                new ActionKey(-19, -9, 22, 9, -25, -14, 19, 32), new ActionKey(17, -7, -21, -7, 29, 24, -39, -18));
            static readonly Inflection Jab=new Inflection(
                new ActionKey(10, -5, 7, 4, -14, 19, 28, 8), new ActionKey(-21, 1, 12, -5, -9, 22, -27, 27));
            static readonly Inflection Grip=new Inflection(
                new ActionKey(9, 4, 9, 6, 37, 27, 38, 8), new ActionKey(-11, -11, -17, -8, -32, -17, 22, 32));
            static readonly Inflection Pull=new Inflection(
                new ActionKey(14, -5, 17, 5, 34, 19, 37, 16), new ActionKey(-33, -12, -21, -11, -49, -29, -32, 23));
            static readonly Inflection Turn=new Inflection(
                new ActionKey(-18, -8, 21, 9, 27, -12, -14, 28), new ActionKey(9, -10, -23, -12, -19, 26, 35, -6));
            static readonly Inflection Snap=new Inflection(
                new ActionKey(-23, -7, 14, 6, -37, -21, 31, 15), new ActionKey(-25, -11, -8, -8, -19, 31, 27, 17));
            static readonly Inflection Reverse=new Inflection(
                new ActionKey(-22, 1, -17, 11, -44, -33, 32, 5), new ActionKey(3, -6, 19, -9, -19, 29, -43, -23));
            static readonly Inflection Frame=new Inflection(
                new ActionKey(-16, 2, 9, -5, 24, 17, 38, 22), new ActionKey(-17, -9, -13, 4, 28, 26, 24, -9));
            static readonly Inflection Wheel=new Inflection(
                new ActionKey(-21, -19, -32, 12, 32, 36, -19, -31), new ActionKey(6, -23, 35, -13, -35, -39, 41, 36));
            static readonly Inflection Hook=new Inflection(
                new ActionKey(-24, -17, 19, 10, -28, 12, 16, 11), new ActionKey(9, -8, -31, -13, 22, 18, -18, 34));

            // A/S/D, preparation and release peaks in percent of each half,
            // resting main-hand reach/height and free-hand reach (mm), yaw (deg).
            public static readonly Interpretation[] cast={
                new Interpretation(Wall, Brace, Spear, 48, 46, -19, 8, 17, 2), // 1 Spartan
                new Interpretation(Rim, Tuck, Point, 41, 38, -32, -15, 36, 5), // 2 Athenian Hoplite
                new Interpretation(Ram, Cover, Draw, 57, 34, -29, -28, 13, 1), // 3 Roman Legionary
                new Interpretation(Rise, Knee, Return, 44, 40, -7, 9, 32, 6), // 4 Roman Gladiator
                new Interpretation(Stop, Chamber, Spear, 52, 41, 15, 11, 8, 1), // 5 Persian Immortal
                new Interpretation(Shield, Spring, Point, 45, 33, 10, 21, 28, 4), // 6 Egyptian Medjay
                new Interpretation(Pin, Brace, Shaft, 60, 52, 23, -21, 0, -2), // 7 Macedonian Phalangite
                new Interpretation(Wall, Tuck, Point, 57, 33, -15, -6, 19, -3), // 8 Carthaginian Warrior
                new Interpretation(Rim, Spring, Round, 39, 44, -21, 32, 32, 4), // 9 Celtic Warrior
                new Interpretation(Pin, Tuck, Spear, 56, 44, 31, -2, -8, 0), // 10 Assyrian Warrior
                new Interpretation(Catch, Slip, Draw, 45, 29, -34, -29, 6, 6), // 11 Scythian Warrior
                new Interpretation(Probe, Rim, Return, 49, 42, -19, 34, -15, 4), // 12 Thracian Warrior
                new Interpretation(Shield, Brace, Chop, 59, 49, -29, 37, 35, 5), // 13 Viking Berserker
                new Interpretation(Pin, Chamber, Sweep, 52, 47, 13, -18, 0, 1), // 14 Crusader Knight
                new Interpretation(Stop, Tuck, Center, 58, 34, -26, 7, -10, -2), // 15 Knights Templar
                new Interpretation(Drive, Brace, Fall, 64, 56, -20, 31, 0, 4), // 16 Teutonic Knight
                new Interpretation(Beat, Tuck, Center, 43, 32, 25, -24, -15, -3), // 17 Samurai
                new Interpretation(Feign, Slip, Return, 37, 26, -11, -46, -8, 6), // 18 Ninja
                new Interpretation(Catch, Slip, Sweep, 43, 31, -15, 21, -17, 4), // 19 Mongol Warrior
                new Interpretation(Probe, Cross, Round, 52, 48, 19, 24, 12, 7), // 20 Mamluk Warrior
                new Interpretation(Feign, Ram, Sweep, 50, 43, -10, 26, 18, 3), // 21 Rajput Warrior
                new Interpretation(Ram, Brace, Lift, 62, 55, -36, 42, -11, -2), // 22 Varangian Guard
                new Interpretation(Drive, Round, Fall, 60, 54, -12, 15, 0, 4), // 23 Scottish Highlander
                new Interpretation(Pin, Brace, HookBack, 57, 39, 30, 22, 0, -3), // 24 English Billman
                new Interpretation(Beat, Reach, Sweep, 47, 38, -23, 31, 7, 3), // 25 Chinese Imperial Guard
                new Interpretation(Stop, Tuck, Return, 46, 36, -21, -19, 20, 2), // 26 Ottoman Janissary
                new Interpretation(Drive, Reach, Lift, 58, 48, -23, 48, 15, 4), // 27 Aztec Jaguar Warrior
                new Interpretation(Pin, Point, Round, 41, 38, 15, 27, 27, -1), // 28 Aztec Eagle Warrior
                new Interpretation(Brace, Reach, Heavy, 63, 60, -30, 31, 4, -3), // 29 Inca Warrior
                new Interpretation(Rim, Chamber, Spear, 54, 46, 14, 30, 18, 5), // 30 Maya Warrior
                new Interpretation(Shield, Slip, Draw, 37, 34, 34, 16, 3, -3), // 31 Apache Warrior
                new Interpretation(Rise, Knee, Point, 43, 42, 17, -7, 12, 3), // 32 Comanche Warrior
                new Interpretation(Catch, Chamber, Point, 51, 40, -16, 29, 25, 4), // 33 Lakota Warrior
                new Interpretation(Beat, Cross, Sweep, 46, 43, 20, -16, 8, 7), // 34 Māori Warrior
                new Interpretation(Pin, Drive, Shaft, 56, 49, 29, 9, 15, -3), // 35 Hawaiian Koa Warrior
                new Interpretation(Wall, Knee, Draw, 51, 31, -20, -19, 31, -2), // 36 Zulu Warrior
                new Interpretation(Rim, Cover, Spear, 54, 44, 23, 12, -7, 2), // 37 Maasai Warrior
                new Interpretation(Probe, Tuck, Slice, 39, 33, -24, -20, 12, 6), // 38 Dahomey Agojie
                new Interpretation(Feign, Spring, Point, 43, 37, 30, 8, 0, 6), // 39 Spanish Conquistador
                new Interpretation(Probe, Reach, Lunge, 57, 45, 37, -29, -21, 7), // 40 French Musketeer
                new Interpretation(Feign, Shield, Round, 53, 49, -18, 38, 15, -2), // 41 Polish Winged Hussar
                new Interpretation(Drive, Tuck, Shaft, 61, 46, 19, 12, -5, 4), // 42 Swiss Guard
                new Interpretation(Beat, Slip, HookBack, 46, 35, -18, 14, 6, 4), // 43 Caribbean Pirate
                new Interpretation(Stop, Cross, Sweep, 47, 32, 20, 18, 11, 5), // 44 Cossack
                new Interpretation(Probe, Slip, Draw, 41, 31, -32, -42, 13, 6), // 45 American Gunslinger
                new Interpretation(Feign, Spring, Slice, 40, 38, 26, -11, 4, 2), // 46 American Revolutionary Soldier
                new Interpretation(Stop, Reach, Point, 51, 46, 28, -3, 21, 5), // 47 British Redcoat
                new Interpretation(Probe, Brace, Center, 53, 38, -15, 6, -4, -3), // 48 Napoleonic Imperial Guard
                new Interpretation(Palm, Catch, Cross, 46, 37, -31, 15, 28, 5), // 49 Shaolin Monk
                new Interpretation(Jab, Knee, Cross, 44, 33, -10, 34, 20, -2), // 50 Muay Thai Fighter
                new Interpretation(Palm, Drive, Brace, 56, 47, 30, -39, 22, -2), // 51 Sumo Wrestler
                new Interpretation(Grip, Pull, Turn, 47, 39, 29, 20, 4, 3), // 52 Judo Master
                new Interpretation(Jab, Snap, Reverse, 51, 30, -41, -35, 17, 6), // 53 Karate Master
                new Interpretation(Frame, Pull, Grip, 52, 42, 36, -18, 27, 4), // 54 Brazilian Jiu-Jitsu Fighter
                new Interpretation(Feign, Wheel, Palm, 48, 53, 6, -20, 29, -6), // 55 Capoeira Fighter
                new Interpretation(Jab, Spring, Cross, 36, 25, -25, -36, -12, 7), // 56 Taekwondo Master
                new Interpretation(Palm, Grip, Cross, 48, 43, 23, 7, 3, 5), // 57 Pankration Fighter
                new Interpretation(Jab, Hook, Cross, 39, 37, -27, 12, 45, 7), // 58 Bare-Knuckle Boxer
                new Interpretation(Frame, Pull, Drive, 58, 49, 41, -31, 34, 5), // 59 Catch Wrestler
                new Interpretation(Catch, Knee, Hook, 48, 36, -5, 27, 18, 1), // 60 Lethwei Fighter
                new Interpretation(Stop, Chamber, Drive, 51, 41, -16, -10, 4, 1), // 61 WWI Doughboy
                new Interpretation(Catch, Brace, Draw, 56, 35, -32, -4, 18, -2), // 62 British Tommy
                new Interpretation(Beat, Spring, Drive, 42, 33, -22, 8, 25, 4), // 63 WWII Army Ranger
                new Interpretation(Frame, Tuck, Return, 43, 37, -11, -14, 19, 2), // 64 WWII Marine Raider
                new Interpretation(Pin, Slip, Draw, 47, 28, -36, -13, 25, 7), // 65 British Commando
                new Interpretation(Stop, Brace, Drive, 59, 45, -18, -21, 16, -3), // 66 Soviet Red Army Soldier
                new Interpretation(Catch, Spring, Draw, 52, 39, -22, 11, 6, 4), // 67 German Fallschirmjäger
                new Interpretation(Beat, Chamber, Return, 53, 44, -8, 12, 9, 3), // 68 Japanese Imperial Soldier
                new Interpretation(Feign, Slip, Draw, 38, 30, -28, -45, 10, 6), // 69 French Resistance Fighter
                new Interpretation(Pin, Tuck, Chop, 57, 46, -25, 18, 14, 4), // 70 Gurkha
                new Interpretation(Frame, Spring, Drive, 48, 36, -20, -13, 26, 2), // 71 Navy SEAL
                new Interpretation(Catch, Slip, Return, 44, 31, -23, 11, 31, 7), // 72 Delta Force
                new Interpretation(Stop, Chamber, Draw, 53, 46, -19, -11, 9, 3), // 73 Green Beret
                new Interpretation(Pin, Spring, Drive, 42, 34, 4, -5, 18, 2), // 74 Army Ranger
                new Interpretation(Frame, Brace, Draw, 55, 42, -27, 2, 21, -2), // 75 Marine Raider
                new Interpretation(Catch, Tuck, Drive, 55, 39, -21, -9, 12, -3), // 76 Air Force Pararescue
                new Interpretation(Beat, Slip, Return, 40, 29, -24, -18, 17, 6), // 77 SAS
                new Interpretation(Pin, Chamber, Slice, 41, 42, -13, 7, 13, 5), // 78 SBS
                new Interpretation(Stop, Spring, Slice, 48, 41, 11, -17, 11, -2), // 79 Spetsnaz
                new Interpretation(Frame, Brace, Drive, 56, 45, -25, 6, 29, -4), // 80 GIGN
                new Interpretation(Catch, Tuck, Draw, 53, 35, -35, 21, 24, -3), // 81 GSG 9
                new Interpretation(Stop, Slip, Return, 48, 34, -20, 14, 32, 4), // 82 JTF 2
                new Interpretation(Probe, Chamber, Return, 43, 45, 10, -21, 5, 6), // 83 SASR
                new Interpretation(Beat, Slip, Slice, 46, 41, -12, -1, 17, 3), // 84 Sayeret Matkal
                new Interpretation(Pin, Tuck, Drive, 42, 36, -11, 13, 21, 0), // 85 GROM
                new Interpretation(Stop, Brace, Turn, 58, 46, -19, -18, 15, 2), // 86 KSK
                new Interpretation(Frame, Slip, Slice, 48, 49, -2, -15, 18, 3), // 87 MARCOS
                new Interpretation(Catch, Spring, Return, 42, 37, -13, 11, 21, 4), // 88 Para SF
                new Interpretation(Pin, Brace, Draw, 50, 32, -18, 3, 13, -4), // 89 BOPE
                new Interpretation(Beat, Tuck, Draw, 45, 40, -27, 19, 11, 4), // 90 UDT/SEAL
                new Interpretation(Catch, Chamber, Draw, 43, 34, -29, -18, 29, 5), // 91 Special Forces Group
                new Interpretation(Probe, Slip, Return, 49, 47, -4, 28, 18, 5), // 92 NZSAS
                new Interpretation(Beat, Spring, Slice, 39, 38, -11, -19, 21, 4), // 93 Kopassus
                new Interpretation(Frame, Chamber, Turn, 46, 50, 7, -3, 18, 3), // 94 COMSUBIN
                new Interpretation(Pin, Spring, Return, 48, 44, 5, -16, 4, 7), // 95 Jægerkorpset
                new Interpretation(Stop, Tuck, Drive, 56, 40, -18, -3, 6, -3), // 96 FSK
                new Interpretation(Probe, Chamber, Draw, 51, 44, -1, 12, 23, 4), // 97 SOG
                new Interpretation(Frame, Tuck, Turn, 53, 45, -17, 6, 18, 2), // 98 Special Forces Brigade
                new Interpretation(Beat, Spring, Draw, 39, 30, -15, 14, 11, 6), // 99 Snow Leopard Commando Unit
                new Interpretation(Pin, Brace, Drive, 45, 41, -6, -10, 27, 1), // 100 Special Service Group
                new Interpretation(Rise, Spring, Spear, 43, 39, 15, 14, 13, 5), // 101 Nubian Spearman
                new Interpretation(Beat, Chamber, Sweep, 52, 50, -3, 29, 14, 6), // 102 Onna-bugeisha
                new Interpretation(Shield, Chamber, Spear, 51, 48, 25, 22, 20, 4), // 103 Cheyenne Warrior
                new Interpretation(Rim, Knee, Point, 45, 31, -11, 14, 21, 1), // 104 Kiowa Warrior
                new Interpretation(Beat, Slip, Chop, 44, 35, -32, 23, 3, 6), // 105 Shawnee Warrior
                new Interpretation(Stop, Brace, Heavy, 62, 56, -23, 44, 17, -2), // 106 Mohawk Warrior
                new Interpretation(Pin, Slip, Slice, 49, 41, -18, 27, 6, 3), // 107 Cherokee Warrior
                new Interpretation(Drive, Tuck, Heavy, 54, 55, -27, 28, 14, 2), // 108 Chickasaw Warrior
                new Interpretation(Stop, Spring, Draw, 41, 29, -39, -26, 18, 3), // 109 Seminole Warrior
                new Interpretation(Rise, Knee, Draw, 52, 35, -15, 8, 27, 1), // 110 Blackfeet Warrior
                new Interpretation(Shield, Tuck, Round, 49, 39, -26, 31, 25, 2), // 111 Crow Warrior
                new Interpretation(Catch, Chamber, Return, 50, 41, -32, -19, 10, -1), // 112 Pawnee Warrior
                new Interpretation(Drive, Chamber, Heavy, 58, 61, -13, 16, 7, 4), // 113 Osage Warrior
                new Interpretation(Wall, Chamber, Lunge, 55, 52, 29, 17, 21, 7), // 114 Nez Perce Warrior
            };

            // The first movement follows the directional input. Use the
            // return from that movement to reconnect with the next guard.
            // The order here follows CombatBook.approaches, four keys per row.
            static readonly Inflection[] entries={
                Cover,Rise,Slip,Drive,Tuck,Reverse,Feign,Lunge,
                Stop,Brace,Probe,Cross,Knee,Spring
            };
            internal static Inflection Approach(CombatMove m){
                if(m.ranged)return m.step<0?Stop:m.step>0?Drive:m.line==1?Brace:Probe;
                return entries[m.slot/4];
            }
            // Pick from the performed actions by mechanics rather than by
            // name or donor clip. A heel push and a sweep can share a source
            // skeleton but need opposite arrangements of the arms.
            internal static Inflection Action(CombatMove m,GuardForm form){
                if(m.ranged)return m.impact==ImpactKind.Shot?Frame:m.line==1?Fall:Reach;
                switch(m.legPath){
                    case LegPath.FootCheck:return Stop;
                    case LegPath.ShinBlock:return Cover;
                    case LegPath.LowRound:return Round;
                    case LegPath.Knee:return m.leg==1?Knee:Drive;
                    case LegPath.FrontKick:return Chamber;
                    case LegPath.HeelPush:return Spring;
                    case LegPath.Crescent:return Lift;
                    case LegPath.HighRound:return Wheel;
                    case LegPath.Sweep:return Sweep;
                    case LegPath.Trip:return Grip;
                    case LegPath.Reap:return Pull;
                    case LegPath.Hook:return HookBack;
                    case LegPath.Pivot:return Slip;
                }
                if(m.defense==GuardKind.Shield)return m.line==1?Rim:Ram;
                switch(m.impact){
                    case ImpactKind.Throw:return m.line==3?Snap:m.line==2?Pull:Turn;
                    case ImpactKind.Lock:return m.finish?Pin:Grip;
                    case ImpactKind.Disarm:return m.weapon?Beat:Catch;
                    case ImpactKind.Thrust:
                        if(m.defense==GuardKind.Check)return Stop;
                        if(m.line==1)return Rise;
                        if(m.line==3)return Shaft;
                        if(m.lean>=7)return Lunge;
                        return form==GuardForm.Point?Point:Spear;
                    case ImpactKind.Cut:
                        if(m.defense==GuardKind.Retreat)return Draw;
                        if(m.line==2)return Return;
                        if(m.line==3)return Sweep;
                        if(m.line==1)return m.yaw<0?Chop:Lift;
                        return form==GuardForm.Axe?Heavy:Slice;
                }
                if(m.weapon)return m.line==1?Heavy:m.line==3?Sweep:m.defense==GuardKind.Block?Shaft:Round;
                if(m.defense==GuardKind.Clinch)return Grip;
                if(m.defense==GuardKind.Parry)return Beat;
                if(m.defense==GuardKind.Block)return m.push>32?Ram:Frame;
                if(m.line==2)return Cross;
                if(m.line==1)return m.pitch>9?Lift:m.pose==6?Hook:Jab;
                return m.defense==GuardKind.Slip?Tuck:Palm;
            }
        }

        void IndividualGuard(ref BodyTake pose,Combatant actor){
            int id=fighter.number;
            if(id<1||id>Repertoire.cast.Length||actor.blocking||actor.stun>0||
               standing<=0||sourcePose||classic||gear.RifleActive)return;
            ref readonly var score=ref Repertoire.cast[id-1];
            float mix=standing*(1-.38f*travelling)*Ramp(0,.48f,blendIn);
            if(filmOpponent!=null)mix*=1-Mathf.Clamp01(defenseMix+Mathf.Abs(filmFeint));
            // The off hand leads. A separate, slower exhale softens the elbows.
            // In a two-hand bind the prop solver moves both sockets together.
            float inhale=Mathf.Sin(GuardClock*.71f);
            float circle=Mathf.Sin(GuardClock+score.gather*Mathf.PI);
            var main=score.main+new Vector3(.005f*circle,.007f*inhale,-.004f*circle);
            var free=score.free+new Vector3(-.009f*circle,.004f*inhale,.005f*circle);
            switch(id){
                case 49:
                    main+=new Vector3(.031f*circle,.022f*inhale,-.014f*circle);
                    free+=new Vector3(-.026f*circle,-.025f*inhale,.008f*circle);
                    break;
                case 50: case 60:
                    // A lifted knee is answered by a closing glove.
                    free+=new Vector3(-.017f,.024f,.008f)*Mathf.Pow(.5f+.5f*Mathf.Cos(GuardClock),3);
                    break;
                case 51:
                    // Alternate pressure over the insteps while the hands
                    // check the belt line. Keep the broad stance planted.
                    main+=new Vector3(.023f*circle,-.019f*inhale,-.013f*circle);
                    free+=new Vector3(-.029f*circle,.018f*inhale,.011f*circle);
                    pose.chest+=new Vector3(.012f*inhale,-.009f*circle,.009f*circle)*mix;
                    pose.hip+=1.5f*circle*mix;
                    break;
                case 52: case 54: case 59:
                    // A sleeve check, frame or level change starts with one hand.
                    float reach=Ramp(-.5f,.82f,circle);
                    free.x+=.021f*reach;
                    main.y+=.019f*(1-reach);
                    break;
                case 58:
                    free+=new Vector3(.022f*circle,.009f*inhale,0);
                    main.x-=.012f*circle;
                    break;
            }
            pose.weapon+=main*mix;
            pose.guard+=free*mix;
            pose.elbow+=new Vector3(main.x*.61f,main.y*.49f,-.011f*inhale)*mix;
            pose.offElbow+=new Vector3(free.x*.63f,free.y*.45f,.012f*circle)*mix;
            pose.shoulder+=mix*(score.angle+.82f*circle);
            pose.gaze.z-=score.angle*.0016f*mix;
        }

        // Remember each button independently. A jab, a kick and another
        // jab should not replay the first jab. Advance only when an action
        // starts, irrespective of render rate, pauses and hit-stop. Editor
        // reviews may supply a new Attack object for every sampled frame.
        int leadPass,secondPass,weaponPass,strokePass;
        char activeButton;
        bool tracingStroke;
        float lastStrokeAge;
        void TrackExchange(Attack action,float age){
            if(blendIn<=0){
                leadPass=secondPass=weaponPass=strokePass=0;
                tracingStroke=false;
            }
            if(action==null||action.ranged){tracingStroke=false;return;}
            if(!tracingStroke||activeButton!=action.key||age+.001f<lastStrokeAge){
                tracingStroke=true;activeButton=action.key;
                int advance=action.answer||action.riposte||action.step<0?2:1;
                switch(action.key){
                    case 's':
                        strokePass=secondPass;
                        secondPass=(secondPass+advance)%3;break;
                    case 'd':
                        strokePass=weaponPass;
                        weaponPass=(weaponPass+advance)%3;break;
                    default:
                        strokePass=leadPass;
                        leadPass=(leadPass+advance)%3;break;
                }
            }
            lastStrokeAge=age;
        }

        // One entry from guard, one compact return, one renewed attack.
        // The moving elbow and collecting hand describe curved tracks in
        // space. The main hand reaches the same contact with all three.
        // All distances below are millimetres in the fighter's facing space.
        void CarryStroke(ref BodyTake pose,int slot,int pass,float u,float peak,
                         float room,float side,bool gathering){
            float main=AccentCurve(u,peak);
            float early=AccentCurve(u,.34f),late=AccentCurve(u,.68f);
            float sweep=late-early;
            float draw=gathering?1:-1;
            float lead=pass==1?-1:1;
            float thrust=pass==2?1:pass==1?-.72f:.18f;
            float circle=draw*sweep*lead;
            float check=draw*main*thrust;
            float level=slot==1?.61f:slot==0?.82f:1;
            float lift=0,cast=0,blade=0,tuck=0,free=0,cover=0;
            float turn=0,load=0,bank=0;
            switch(balance.form){
                case GuardForm.Wall:
                    // Close behind the rim before reopening the point.
                    cover=43*early-21*late;free=34*check;cast=-41*circle;
                    lift=14*check;blade=19*circle;turn=4*check;load=14*check;break;
                case GuardForm.Shield:
                    free=38*circle;cover=38*main*lead+16*check;
                    lift=31*circle;cast=-26*check;turn=5*circle;bank=13*check;break;
                case GuardForm.Pike: case GuardForm.Point:
                    // Withdraw along the shaft, then disengage around an
                    // opposing point without sweeping through the torso.
                    blade=29*circle;cast=46*check;lift=16*circle-12*main*lead;
                    free=balance.form==GuardForm.Point?-41*check:19*check;
                    cover=16*circle;turn=-4*check;load=19*check;break;
                case GuardForm.Axe:
                    // Carry the axe around the outside and catch its descent
                    // with the shoulder. The shield leads the return.
                    cast=-32*main*lead;lift=49*check+38*circle;
                    blade=-37*circle;turn=6*circle;load=19*check;
                    cover=24*main;free=-31*check;bank=12*circle;break;
                case GuardForm.Sabre:
                    cast=21*check;lift=34*circle;blade=42*check-23*sweep;
                    cover=23*circle;free=-21*check;turn=6*check;bank=13*circle;break;
                case GuardForm.Longsword:
                    // High set, cross-body return and a lower central entry.
                    blade=(fighter.number==17?18:34)*circle;
                    lift=48*check-28*circle;cast=32*circle;
                    tuck=24*check;turn=4*circle;load=16*check;break;
                case GuardForm.Pole: case GuardForm.Staff:
                    cast=41*check;lift=46*circle;blade=35*main*lead;
                    tuck=-28*circle;turn=6*circle;bank=17*check;break;
                case GuardForm.Dagger: case GuardForm.Rifle:
                    // Protect the weapon side. The check clears the line.
                    cast=-24*circle;blade=17*check;lift=-23*check;
                    free=42*circle;cover=26*early;turn=4*check;bank=14*circle;break;
                case GuardForm.Boxer:
                    // Slip off the centreline behind a high opposite glove.
                    bank=25*circle;cast=48*check;lift=18*circle;
                    free=-34*check;cover=23*late;turn=6*circle;break;
                case GuardForm.Kicker:
                    bank=20*check;blade=-42*circle;lift=-32*check;
                    free=27*circle;cover=37*main;turn=7*circle;break;
                case GuardForm.Wrestler:
                    cast=38*check;free=42*circle;lift=-32*circle;cover=31*check;
                    bank=13*circle;load=22*check;turn=3*check;break;
                case GuardForm.Flow:
                    bank=29*circle;blade=43*circle;free=-35*circle;
                    lift=46*check;cover=-38*check;turn=7*circle;break;
                case GuardForm.Karate:
                    cast=44*circle;free=-46*circle;lift=-21*check;
                    cover=29*check;turn=6*check;load=12*circle;break;
            }
            // Shift before extending. Reverse the hand order on extraction,
            // and leave a linked pair's wrist separation to the prop solver.
            float scale=level*room*.001f;
            pose.root+=new Vector3(load,-.19f*(Mathf.Sqrt(16+load*load)-4),bank*side)*scale;
            pose.chest+=new Vector3(load*.53f,0,-bank*side*.63f)*scale;
            pose.hip+=.21f*turn*side*level*room;
            pose.shoulder+=.68f*turn*side*level*room;
            pose.weapon+=new Vector3(cast,lift,blade*side)*scale;
            pose.guard+=new Vector3(free,cover,-tuck*side)*scale;
            pose.elbow+=new Vector3(cast*.47f,lift*.44f,(blade*.64f-tuck)*side)*scale;
            pose.offElbow+=new Vector3(free*.48f,cover*.67f,tuck*side)*scale;
        }

        // A smooth pulse in either half of the original beat. Both ends
        // have zero velocity. Protect a window either side of the contact.
        static float AccentCurve(float u,float peak){
            return Ramp(0,peak,u)*Ramp(1,peak,u);
        }
        // A smooth acceleration into and out of a turn. Both speed and
        // acceleration vanish at the boundary of the protected contact.
        static float EasePhase(float x){
            x=Mathf.Clamp01(x);
            return x*x*x*(10+x*(6*x-15));
        }
        static float WeightCurve(float t,float apex){
            return EasePhase(t<apex?t/apex:(1-t)/(1-apex));
        }
        void CommandTransfer(ref BodyTake pose,CombatMove m,float u,float room,float sign,bool preparing){
            var route=Repertoire.Approach(m);
            var contact=Repertoire.Action(m,balance.form);
            var step=preparing?route.entry:route.exit;
            var strike=preparing?contact.entry:contact.exit;
            // The rear leg loads before the arm on a committed swing. For
            // a stop, the hands arrive first and gather back to cover quickly.
            bool check=m.defense==GuardKind.Parry||m.defense==GuardKind.Check;
            bool draw=m.defense==GuardKind.Retreat||m.defense==GuardKind.Slip;
            float inertia=Mathf.Clamp01((m.hit-6)*.052f+(m.push-13)*.006f);
            float beat=Mathf.Clamp(.46f+.105f*inertia-.067f*(balance.cadence-1)
                +(check?-.078f:draw?.041f:0)+(m.ranged?-.043f:0),.32f,.63f);
            if(!preparing)beat=.37f+.19f*inertia+(draw?-.041f:0);
            float stride=Mathf.Clamp(balance.step*2.4f,.65f,1.2f);
            float width=Mathf.Clamp(balance.width*3,.63f,1.3f);
            float form=balance.form==GuardForm.Wall||balance.form==GuardForm.Rifle?.56f:
                       balance.form==GuardForm.Pike||balance.form==GuardForm.Point?.72f:
                       balance.form==GuardForm.Flow||balance.form==GuardForm.Sabre?1.18f:1;
            float gather=room*WeightCurve(u,preparing?.32f:.65f);
            float load=room*WeightCurve(u,beat-.08f);
            float lift=room*WeightCurve(u,beat+.02f);
            float trail=room*WeightCurve(u,beat+(check?-.044f:.12f));
            float guard=room*WeightCurve(u,beat+(preparing?-.082f:.078f));
            float angle=(m.yaw<0?-1:1)*sign;
            float travel=preparing?1:-1;
            var weight=step.weight*(.53f*gather)+strike.weight*(.44f*load);
            weight.x*=stride;
            weight.y*=m.lower?.55f:1;
            weight.z=sign*form*(weight.z+.00037f*m.side*load);
            pose.root+=weight;
            pose.chest+=new Vector3(weight.x*.35f,weight.y*.17f,-weight.z*.63f);
            float wind=sign*form*(step.yaw*gather*.25f+strike.yaw*lift*.32f);
            pose.shoulder+=wind;
            pose.hip+=sign*form*(step.yaw*gather*.11f+strike.yaw*load*.16f);
            // Keep both hands on their respective sides. The forearm leads
            // the arc, the grip comes through, and the free hand counters.
            var tool=step.hand*(gather*.56f)+strike.hand*(trail*.66f);
            var free=step.free*(gather*.64f)+strike.free*(guard*.63f);
            // When a rear-hip weapon strike follows the same footwork as a
            // shorter cut, draw across the hip and let the heavier arc run
            // on. A short check instead stays compact behind the forearm.
            if(m.weapon&&!m.ranged&&(m.slot&3)==3){
                tool.x-=.023f*travel*load;
                tool.z+=.021f*angle*travel*trail;
                free.y+=.014f*guard;
                pose.hip-=angle*2.4f*load;
            }else if(m.weapon&&!m.ranged&&(m.slot&3)==0){
                tool.x+=.017f*guard;
                free.y-=.012f*gather;
            }
            tool.z=(tool.z*sign+.0017f*m.yaw*travel*(trail-.47f*load))*form;
            tool.y+=.00098f*m.pitch*travel*trail;
            free.z=sign*(free.z-m.side*.00047f*guard)*form;
            free.y+=guard*(balance.guard*.001f+(m.lower?.012f:0));
            if(m.ranged){tool*=.40f;free*=.53f;}
            if(m.defense==GuardKind.Shield)tool.z=Mathf.Min(0,tool.z);
            pose.weapon+=tool;
            pose.guard+=free;
            pose.elbow+=new Vector3(.43f*tool.x,.56f*tool.y,.66f*tool.z+.018f*angle*lift);
            pose.offElbow+=new Vector3(.54f*free.x,.67f*free.y,.58f*free.z-.012f*angle*load);
            // The sole solver applies the step only off the floor. A loaded
            // knee turns with the transfer while the anchored shoe stays put.
            var stepArc=new Vector3(.019f*m.step*stride,.007f*width,.00069f*m.side*sign)*gather;
            var knee=new Vector3(.009f*load,0,.014f*angle*lift)*width;
            if((m.step<0)==preparing){
                pose.rear+=stepArc;pose.knee+=knee;
            }else{
                pose.front+=stepArc;pose.backKnee+=knee;
            }
        }
        void IndividualStrike(ref BodyTake pose,Attack action,int slot,int beat,float t,float gain){
            int id=fighter.number;
            if(id<1||id>Repertoire.cast.Length||gain<=0||sourcePose||classic)return;
            ref readonly var score=ref Repertoire.cast[id-1];
            // A numbered lower command uses the leg's actual preparation
            // rather than a donor's secondary pull, shove or hook.
            var arc=action.technique?.lower==true?Repertoire.Action(action.technique,balance.form):
                slot==0?score.opener:slot==1?score.secondary:score.finish;
            bool preparing=t<1;
            // On a chain the collecting hand travels toward the next preparation.
            // Reflect the lateral pathway only. Keep grip ownership unchanged.
            bool returning=((beat+action.Chain-1)&1)!=0;
            float sign=returning?-1:1;
            float u=preparing?t/.895f:(t-1.075f)/.925f;
            if(u<=0||u>=1)return;
            float peak=preparing?score.gather:score.release;
            peak+=slot==0?-.046f:slot==2?.041f:0;
            if(action.riposte||action.answer)peak-=.047f;
            if(returning)peak-=preparing?.038f:.019f;
            peak=Mathf.Clamp(peak,.24f,.72f);
            float room=gain*(filmOpponent!=null?.73f:1);
            if(action.Count>1||action.Chain>1)room*=.82f;
            if(action.technique!=null){
                CommandTransfer(ref pose,action.technique,u,room,sign,preparing);
            }
            if(action.ranged){
                if(action.technique!=null)StrokeArc(ref pose,action.technique,u,room,sign,preparing,action.linkBeat);
                return;
            }
            int pass=(strokePass+beat)%3;
            CarryStroke(ref pose,slot,pass,u,peak,room,sign,preparing);
            var key=preparing?arc.entry:arc.exit;
            // Feet and strike clocks remain fixed. Transfer load through
            // the hips first, then the rib cage, elbow, wrist and free hand.
            float baseWeight=room*AccentCurve(u,peak-.09f);
            float trunk=room*AccentCurve(u,peak);
            float follow=room*AccentCurve(u,peak+.104f);
            float lead=room*AccentCurve(u,peak-.045f);
            var mass=key.weight;
            mass.z*=sign;
            var hand=key.hand;
            var free=key.free;
            hand.z*=sign;free.z*=sign;
            float yaw=key.yaw*sign;
            // Some guards have an early counter-motion before the larger
            // release. Offset the hands or torso without reversing playback.
            float counter=room*AccentCurve(u,preparing?.22f:.77f);
            if(!preparing&&beat+1<action.Count){
                hand=Vector3.Lerp(hand,score.main,.34f);
                free=Vector3.Lerp(free,score.free,.32f);
            }
            float recoil=preparing?1:-1;
            switch(id){
                case 1: case 2: case 8:
                    if(slot==2)pose.guard.y+=.019f*lead;
                    // Keep the point steady across a shield-led advance.
                    hand.y*=.42f;
                    break;
                case 13: case 22:
                    if(slot==2){
                        pose.guard+=counter*new Vector3(.028f,.019f,.006f);
                        pose.elbow.z-=.042f*trunk*sign;
                        if(id==22&&!preparing)pose.weapon.y+=.037f*counter;
                    }
                    break;
                case 16: case 23:
                    if(slot==2)pose.chest.x+=.019f*(counter-.62f*trunk)*recoil;
                    break;
                case 17:
                    // Gather down the centre, clear the point and draw it back.
                    pose.weapon.y-=.028f*counter;
                    pose.elbow.z+=.023f*lead;
                    pose.offElbow.z-=.018f*lead;
                    break;
                case 34: case 35: case 102:
                    if(slot==2){
                        pose.weapon.z-=.036f*trunk*sign*recoil;
                        pose.chest.z+=.018f*counter*sign;
                    }
                    break;
                case 40:
                    if(slot==2){pose.guard.x-=.047f*lead;pose.guard.y+=.032f*counter;}
                    break;
                case 49: case 53:
                    // A withdrawing hand and extending palm move in opposition.
                    pose.guard.x-=.032f*counter*recoil;
                    pose.weapon.x+=.024f*counter*recoil;
                    break;
                case 50: case 60:
                    if(slot==1){pose.guard.y+=.025f*lead;pose.weapon.x-=.028f*trunk;}
                    break;
                case 51:
                    pose.guard.x+=.042f*lead;
                    pose.weapon.x+=.036f*follow;
                    mass.z*=.4f;yaw*=.43f;
                    break;
                case 52: case 54: case 59:
                    if(slot==1){
                        pose.guard.y+=.036f*trunk;
                        pose.weapon.y-=.029f*follow;
                        pose.chest.x+=.018f*counter*recoil;
                    }
                    break;
                case 55: case 56:
                    if(slot==1){
                        pose.chest.z-=(id==55?.034f:.014f)*lead*recoil;
                        pose.guard.z+=.037f*trunk*recoil;
                        pose.weapon.z-=.033f*lead*recoil;
                    }
                    break;
                case 58:
                    pose.gaze.z+=.018f*(slot==1?trunk:-counter)*recoil;
                    break;
                case 70: case 105: case 106: case 107: case 108: case 111: case 113:
                    if(slot==2&&!preparing){
                        pose.weapon.y-=.028f*follow;
                        pose.elbow.y-=.017f*counter;
                    }
                    break;
            }
            pose.hip+=yaw*.29f*baseWeight;
            pose.shoulder+=yaw*.65f*trunk;
            pose.root+=mass*baseWeight;
            pose.chest+=new Vector3(mass.x*.53f,mass.y*.41f,-mass.z*.73f)*trunk;
            pose.gaze+=new Vector3(-mass.x*.26f,0,-mass.z*.29f)*lead;
            pose.elbow+=new Vector3(hand.x*.65f,hand.y*.56f,hand.z*1.12f)*trunk;
            pose.offElbow+=new Vector3(free.x*.54f,free.y*.49f,free.z*1.35f)*lead;
            pose.weapon+=hand*follow;
            pose.guard+=free*lead;
            if(action.technique!=null)StrokeArc(ref pose,action.technique,u,room,sign,preparing,action.linkBeat);
        }
    }
}
