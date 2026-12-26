using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        internal Combatant filmOpponent;
        static short[] cinemaSamples;
        static void BindCinemaTakes(){
            if(cinemaSamples!=null)return;
            using(var stream=Read("Desktop/CinemaTakes")){
                var data=new short[114*4*33*BodyChannels];
                if(stream.BaseStream.Length!=data.Length*2)throw new System.IO.InvalidDataException("Cinema motion channel count");
                for(int i=0;i<data.Length;i++)data[i]=stream.ReadInt16();
                cinemaSamples=data;
            }
        }

        // Publication numbers index the stance, while fighter.id indexes the clips.
        // These are animation directions, not claims about historical technique.
        enum Form { Wall, Point, Edge, Maul, Sabre, Staff, Tight, Boxing, Kicking, Clinch, Flow }
        readonly struct Bearing {
            public readonly Form form;
            public readonly float lean,depth,turn,guard,gather;
            public Bearing(Form form,int lean,int depth,int turn,int guard,int gather){
                this.form=form;this.lean=lean*.001f;this.depth=depth*.001f;
                this.turn=turn;this.guard=guard;this.gather=gather*.01f;
            }
        }
        // Forward load and knee compression (mm), shoulder and hand angles (deg),
        // then the point of maximum windup as a percentage of preparation time.
        static readonly Bearing[] filmDirections={
            new Bearing(Form.Wall   ,  7, 12,  4, -4, 57), // 1 Spartan
            new Bearing(Form.Point  , -9, 10, -4,  6, 63), // 2 Athenian Hoplite
            new Bearing(Form.Wall   , 17, 16,  3, -7, 69), // 3 Roman Legionary
            new Bearing(Form.Wall   , -9,  6, -5,  7, 47), // 4 Roman Gladiator
            new Bearing(Form.Point  , -4,  4, -3,  4, 60), // 5 Persian Immortal
            new Bearing(Form.Staff  ,  9, 11,  4,  6, 48), // 6 Egyptian Medjay
            new Bearing(Form.Point  , 12,  9, -5,  2, 70), // 7 Macedonian Phalangite
            new Bearing(Form.Wall   ,  9, 15,  6,  4, 54), // 8 Carthaginian Warrior
            new Bearing(Form.Maul   , 19, 13,  5, 12, 44), // 9 Celtic Warrior
            new Bearing(Form.Staff  ,  5, 15, -3, -4, 58), // 10 Assyrian Warrior
            new Bearing(Form.Sabre  , -8,  8, -5, -6, 67), // 11 Scythian Warrior
            new Bearing(Form.Sabre  , 12,  6,  5,  8, 46), // 12 Thracian Warrior
            new Bearing(Form.Maul   ,  8, 19,  4, 10, 38), // 13 Viking Berserker
            new Bearing(Form.Edge   , -5,  5, -2,  8, 53), // 14 Crusader Knight
            new Bearing(Form.Edge   ,  8,  8,  3, -6, 61), // 15 Knights Templar
            new Bearing(Form.Edge   ,  4, 13,  5, 10, 43), // 16 Teutonic Knight
            new Bearing(Form.Edge   , -9, 11, -4, -7, 69), // 17 Samurai
            new Bearing(Form.Edge   ,-14, 21,  6,  4, 54), // 18 Ninja
            new Bearing(Form.Sabre  , 13, 10, -3,  8, 65), // 19 Mongol Warrior
            new Bearing(Form.Sabre  ,-12,  6, -6,  7, 53), // 20 Mamluk Warrior
            new Bearing(Form.Sabre  , -6,  8,  4,  9, 60), // 21 Rajput Warrior
            new Bearing(Form.Maul   ,  4, 13,  6,  2, 49), // 22 Varangian Guard
            new Bearing(Form.Edge   ,  2,  8,  6, 11, 36), // 23 Scottish Highlander
            new Bearing(Form.Staff  ,  8, 12, -5, -3, 52), // 24 English Billman
            new Bearing(Form.Sabre  , -8, 14,  3, -6, 66), // 25 Chinese Imperial Guard
            new Bearing(Form.Sabre  , 13,  6, -4, -7, 59), // 26 Ottoman Janissary
            new Bearing(Form.Maul   , 11, 18,  5,  9, 41), // 27 Aztec Jaguar Warrior
            new Bearing(Form.Maul   , 17, 12,  2, -4, 49), // 28 Aztec Eagle Warrior
            new Bearing(Form.Maul   ,  4, 19, -4,  7, 38), // 29 Inca Warrior
            new Bearing(Form.Point  , -6, 10,  4,  6, 59), // 30 Maya Warrior
            new Bearing(Form.Point  ,-11, 14, -5,  4, 68), // 31 Apache Warrior
            new Bearing(Form.Point  , 16, 16,  5, -7, 52), // 32 Comanche Warrior
            new Bearing(Form.Point  , -7,  6, -3, -6, 71), // 33 Lakota Warrior
            new Bearing(Form.Staff  , 11, 16, -5,  5, 48), // 34 Māori Warrior
            new Bearing(Form.Staff  , -4, 12,  6, -8, 57), // 35 Hawaiian Koa Warrior
            new Bearing(Form.Wall   , 18, 19,  5, -9, 62), // 36 Zulu Warrior
            new Bearing(Form.Point  , 13,  6, -6,  9, 64), // 37 Maasai Warrior
            new Bearing(Form.Sabre  ,  8, 18, -4,  6, 51), // 38 Dahomey Agojie
            new Bearing(Form.Point  , 12, 13, -6,  3, 53), // 39 Spanish Conquistador
            new Bearing(Form.Point  ,-16,  2, -7,  4, 73), // 40 French Musketeer
            new Bearing(Form.Sabre  , 12,  9,  6, 10, 47), // 41 Polish Winged Hussar
            new Bearing(Form.Staff  ,  4, 15, -4,  5, 44), // 42 Swiss Guard
            new Bearing(Form.Sabre  ,  8, 12,  3,  7, 59), // 43 Caribbean Pirate
            new Bearing(Form.Sabre  ,-11,  7, -5, -8, 64), // 44 Cossack
            new Bearing(Form.Tight  , -6,  8, -4,  7, 61), // 45 American Gunslinger
            new Bearing(Form.Sabre  ,-10,  8,  4, -5, 61), // 46 American Revolutionary Soldier
            new Bearing(Form.Point  , 11, 10, -6,  2, 63), // 47 British Redcoat
            new Bearing(Form.Sabre  ,  7, 15,  3, 10, 44), // 48 Napoleonic Imperial Guard
            new Bearing(Form.Flow   ,  8, 15, -4,  6, 61), // 49 Shaolin Monk
            new Bearing(Form.Boxing , 10, -4,  6,  8, 65), // 50 Muay Thai Fighter
            new Bearing(Form.Clinch , 18, 13, -6, -7, 46), // 51 Sumo Wrestler
            new Bearing(Form.Clinch , -7, 10,  5,  5, 66), // 52 Judo Master
            new Bearing(Form.Kicking, -9, 13, -6, -7, 72), // 53 Karate Master
            new Bearing(Form.Clinch , 11, 21,  5, -9, 62), // 54 Brazilian Jiu-Jitsu Fighter
            new Bearing(Form.Flow   ,-11, 18,  5, -5, 42), // 55 Capoeira Fighter
            new Bearing(Form.Kicking,-16, -7, -7,  4, 68), // 56 Taekwondo Master
            new Bearing(Form.Clinch ,  9, 17,  3,  7, 55), // 57 Pankration Fighter
            new Bearing(Form.Boxing , -6, 14, -6,  6, 71), // 58 Bare-Knuckle Boxer
            new Bearing(Form.Clinch , 19, 21,  2, -8, 51), // 59 Catch Wrestler
            new Bearing(Form.Boxing , 13,  5,  4, 10, 57), // 60 Lethwei Fighter
            new Bearing(Form.Tight  , 11, 13,  3, -5, 48), // 61 WWI Doughboy
            new Bearing(Form.Tight  ,  8,  9, -4,  6, 54), // 62 British Tommy
            new Bearing(Form.Tight  , 14, 16, -3, -7, 63), // 63 WWII Army Ranger
            new Bearing(Form.Tight  ,  6, 10,  5,  4, 60), // 64 WWII Marine Raider
            new Bearing(Form.Tight  ,-10, 18, -5, -4, 69), // 65 British Commando
            new Bearing(Form.Tight  , 10, 11,  6,  6, 58), // 66 Soviet Red Army Soldier
            new Bearing(Form.Tight  , 12, 14, -4,  7, 52), // 67 German Fallschirmjäger
            new Bearing(Form.Tight  , 17, 12,  4, -6, 61), // 68 Japanese Imperial Soldier
            new Bearing(Form.Tight  ,-13, 12, -6, -8, 58), // 69 French Resistance Fighter
            new Bearing(Form.Sabre  ,  5, 16,  5,  8, 53), // 70 Gurkha
            new Bearing(Form.Tight  ,  7, 16,  3, -6, 66), // 71 Navy SEAL
            new Bearing(Form.Tight  , -8, 11, -4,  4, 72), // 72 Delta Force
            new Bearing(Form.Tight  ,  4, 14,  4, -6, 58), // 73 Green Beret
            new Bearing(Form.Tight  , 16, 15, -4,  7, 64), // 74 Army Ranger
            new Bearing(Form.Tight  , 12, 21,  5,  5, 50), // 75 Marine Raider
            new Bearing(Form.Tight  ,  4,  9,  6, -4, 59), // 76 Air Force Pararescue
            new Bearing(Form.Tight  ,-11, 16, -5, -6, 71), // 77 SAS
            new Bearing(Form.Tight  ,-14, 19,  4, -8, 65), // 78 SBS
            new Bearing(Form.Tight  , 18, 17,  6, 10, 48), // 79 Spetsnaz
            new Bearing(Form.Tight  ,  9, 13,  5,  7, 61), // 80 GIGN
            new Bearing(Form.Tight  , 12, 11, -4,  6, 53), // 81 GSG 9
            new Bearing(Form.Tight  , -7, 13, -6,  5, 69), // 82 JTF 2
            new Bearing(Form.Tight  ,-11, 12,  4, -5, 63), // 83 SASR
            new Bearing(Form.Tight  ,  8, 17,  5,  8, 62), // 84 Sayeret Matkal
            new Bearing(Form.Tight  , 17, 21,  3, -6, 59), // 85 GROM
            new Bearing(Form.Tight  ,  6, 15, -5,  7, 54), // 86 KSK
            new Bearing(Form.Tight  ,-12, 16,  6, -6, 67), // 87 MARCOS
            new Bearing(Form.Tight  , 13, 17, -5,  9, 56), // 88 Para SF
            new Bearing(Form.Tight  , 10, 20,  5,  4, 55), // 89 BOPE
            new Bearing(Form.Tight  ,  4, 18, -6, -8, 61), // 90 UDT/SEAL
            new Bearing(Form.Tight  , -8, 12,  6,  7, 70), // 91 Special Forces Group
            new Bearing(Form.Tight  ,-11, 18, -4, -9, 66), // 92 NZSAS
            new Bearing(Form.Tight  , 15, 19,  5,  8, 51), // 93 Kopassus
            new Bearing(Form.Tight  ,  5, 16, -5, -7, 64), // 94 COMSUBIN
            new Bearing(Form.Tight  ,  8, 10, -6,  4, 68), // 95 Jaegerkorpset
            new Bearing(Form.Tight  , 11, 14,  3, -6, 60), // 96 FSK
            new Bearing(Form.Tight  , -9, 16, -4,  7, 69), // 97 SOG
            new Bearing(Form.Tight  , 13, 18,  5, -4, 53), // 98 Special Forces Brigade
            new Bearing(Form.Tight  , 15, 14, -5,  6, 57), // 99 Snow Leopard Commando Unit
            new Bearing(Form.Tight  , 18, 18,  6, -8, 54), // 100 Special Service Group
            new Bearing(Form.Point  , 13,  9, -5,  4, 63), // 101 Nubian Spearman
            new Bearing(Form.Staff  , -9, 12,  6,  9, 46), // 102 Onna-bugeisha
            new Bearing(Form.Wall   ,  6, 14,  5,  4, 61), // 103 Cheyenne Warrior
            new Bearing(Form.Point  , 17, 14, -4, -5, 56), // 104 Kiowa Warrior
            new Bearing(Form.Maul   ,-11, 13,  4,  9, 49), // 105 Shawnee Warrior
            new Bearing(Form.Maul   , -8, 17, -4,  8, 54), // 106 Mohawk Warrior
            new Bearing(Form.Maul   , 10, 14,  6, -5, 45), // 107 Cherokee Warrior
            new Bearing(Form.Maul   ,  5, 21,  3,  9, 37), // 108 Chickasaw Warrior
            new Bearing(Form.Tight  , -8, 15, -6, -7, 65), // 109 Seminole Warrior
            new Bearing(Form.Wall   , 12, 13,  5, -6, 64), // 110 Blackfeet Warrior
            new Bearing(Form.Maul   ,  7, 17, -5,  7, 47), // 111 Crow Warrior
            new Bearing(Form.Tight  , -7,  9,  5,  8, 68), // 112 Pawnee Warrior
            new Bearing(Form.Maul   ,  8, 15,  6, 11, 36), // 113 Osage Warrior
            new Bearing(Form.Point  , -6,  5, -7,  7, 69), // 114 Nez Perce Warrior
        };
        Bearing Direction=>filmDirections[fighter.number-1];

        // Pair the defensive performance with the actual incoming beat.
        // Motion.Add takes centimetres at the pelvis and degrees at the
        // shoulders. Foot placement and grip travel are in metres.
        struct PartnerMotion {
            internal Motion body;
            internal Vector3 rear,lead,shield;
            internal float weight,beat,redirect,jam,tuck;
        }
        // CMU 22/23. Each row holds simultaneous local-space deltas for
        // both bodies. Do not substitute a mirrored copy for the partner.
        static readonly short[,] ResponseKeys={
            // Paired response keys
            {7,4,-12,562,-600,-526,-6,-8,-3,16,800,514,-864,0},
            {25,18,-51,800,-600,-900,-23,-32,-11,63,800,600,-900,-1},
            {47,41,-105,800,-600,-635,-47,-63,-23,129,800,600,-900,1},
            {69,70,-157,800,-600,900,-78,-92,-34,197,800,600,-389,4},
            {91,103,-203,800,-600,900,-115,-121,-39,267,800,600,900,9},
            {112,137,-245,800,-600,900,-157,-150,-39,310,800,600,619,13},
            {131,170,-287,800,-600,900,-196,-173,-40,310,800,600,-900,16},
            {150,199,-310,800,-600,900,-224,-190,-46,310,800,600,-900,18},
            {166,228,-310,800,-600,900,-240,-206,-52,310,800,600,-900,17},
            {181,258,-310,800,-600,-900,-248,-229,-53,310,800,600,-900,14},
            {196,290,-310,800,-600,-900,-257,-255,-49,310,800,600,-900,9},
            {212,320,-310,800,-600,-900,-270,-285,-37,310,-800,600,-900,4},
            {229,345,-310,800,-600,-900,-283,-319,-19,310,-800,600,-900,1},
            {246,361,-310,800,-600,-900,-292,-359,-2,310,-800,600,-900,0},
            {262,373,-310,368,-600,-900,-298,-403,12,310,-800,600,-900,0},
            {277,380,-310,-800,-600,-900,-302,-440,20,310,-800,600,-900,2},
            {289,380,-310,-800,-600,-900,-305,-440,22,310,-800,600,-900,3},
            {8,-2,13,376,-600,-900,1,-2,-5,8,-553,-600,-671,1},
            {30,-8,51,800,-600,-900,6,-8,-20,30,-800,-600,-900,5},
            {59,-13,100,800,-600,-900,10,-13,-38,55,-800,-600,-900,9},
            {85,-17,142,800,-600,-900,13,-14,-56,73,-800,-600,-900,11},
            {106,-18,174,800,-600,-900,14,-13,-74,83,-800,-600,-900,13},
            {121,-18,192,800,-600,-900,15,-11,-89,85,-800,-600,-900,14},
            {130,-19,194,800,-600,-900,18,-9,-100,80,-800,-600,-900,15},
            {132,-21,182,800,-600,-900,23,-3,-107,70,-800,-600,-900,13},
            {130,-24,161,800,-600,-900,28,6,-110,57,-800,-600,319,11},
            {125,-32,134,800,600,-900,32,18,-108,41,-800,-600,900,9},
            {119,-44,106,800,600,-900,33,31,-98,21,-800,-600,900,4},
            {112,-59,83,800,600,-900,34,45,-86,1,-800,-600,900,-4},
            {103,-75,66,800,600,-900,39,60,-69,-19,-800,-600,900,-12},
            {97,-89,57,800,600,-900,43,75,-50,-37,-800,-600,900,-18},
            {91,-103,54,800,-600,-900,43,90,-34,-50,-800,-600,900,-24},
            {86,-115,59,800,-600,-900,42,103,-22,-53,-800,-600,900,-30},
            {83,-122,65,800,-600,-900,43,113,-16,-50,-800,-600,900,-36},
            {-3,-1,2,-212,-600,-270,2,1,-2,-4,-371,600,137,4},
            {-11,-5,8,-800,-600,-900,6,6,-5,-15,-800,600,626,14},
            {-22,-12,14,-800,-600,-900,11,14,-5,-27,-800,600,900,27},
            {-29,-18,21,-800,-600,-900,15,24,-2,-32,-800,600,900,36},
            {-33,-26,31,-800,-600,-900,18,34,2,-30,-800,600,900,41},
            {-35,-35,42,-800,-600,-900,18,42,5,-25,-800,600,-900,45},
            {-36,-41,55,-800,-600,-900,19,49,10,-17,-800,600,-900,47},
            {-36,-45,69,-800,-600,-900,19,56,15,-10,-800,600,-900,45},
            {-33,-48,86,-800,-600,-900,21,62,21,-2,-800,600,-900,38},
            {-26,-48,105,-800,-600,-900,22,70,26,8,-800,600,-900,29},
            {-20,-48,123,-800,-600,-900,25,77,32,17,-800,600,-900,18},
            {-12,-47,139,-800,-600,-900,29,84,38,21,-800,600,-900,4},
            {-3,-46,155,-800,-600,-900,37,91,43,21,-800,600,-900,-9},
            {5,-45,169,-800,-600,-900,50,100,49,16,-800,600,-900,-18},
            {13,-46,181,-800,-600,-900,64,109,56,9,-800,600,-900,-24},
            {21,-47,189,-800,-600,-900,80,118,65,0,-800,600,-900,-28},
            {27,-49,194,-800,-600,-900,94,123,71,-7,-800,600,-900,-29},
            {1,-1,-3,360,212,-536,1,1,4,6,793,-600,900,-1},
            {3,-2,-10,800,600,-900,5,5,18,24,800,-600,900,-4},
            {8,-3,-21,800,568,-900,9,13,36,50,800,-600,900,-6},
            {13,-1,-31,800,44,-900,9,25,54,85,800,-600,900,-7},
            {17,2,-44,800,-600,900,7,44,70,131,800,-600,-900,-8},
            {20,5,-57,800,-600,900,6,68,81,187,800,600,-900,-7},
            {24,8,-71,800,-600,900,4,97,88,258,800,600,-900,-5},
            {26,10,-85,800,-600,900,2,129,92,310,-800,600,-900,-3},
            {26,12,-101,800,-600,900,1,161,96,310,-800,-177,-900,-1},
            {21,11,-116,800,-600,900,1,192,102,310,-800,-600,-900,0},
            {13,8,-131,800,-504,900,2,222,109,310,-800,-600,-900,1},
            {3,5,-144,800,-600,900,2,246,117,310,-800,-600,-900,2},
            {-9,0,-157,800,-600,900,3,261,124,310,-800,-600,-900,6},
            {-23,-7,-167,800,-600,900,6,270,132,310,-800,-600,-900,10},
            {-34,-12,-172,800,-600,900,12,277,140,310,-800,-600,-900,16},
            {-44,-17,-173,800,-600,900,20,280,147,310,-800,-600,-900,21},
            {-52,-21,-173,800,-600,900,27,279,151,310,-800,-600,-900,24},
            // End paired response
        };
        float resistanceTime,resistanceGain,resistanceRate,resistanceTwist;
        int resistanceTake;
        bool resistanceReceiver;
        internal static int ResistanceTake(Duel.ContactReport h){
            if(h.ranged||h.source==null||h.target==null||h.finisher)return -1;
            float distance=Mathf.Abs(h.source.x-h.target.x);
            if(distance>1.64f)return -1;
            var impact=h.technique?.impact;
            if(h.parried||h.disarmed||impact==ImpactKind.Disarm)return 3;
            if(impact==ImpactKind.Throw||impact==ImpactKind.Sweep)return -1;
            if(impact==ImpactKind.Lock||h.technique?.defense==GuardKind.Clinch)return 2;
            if(h.blocked||h.armored)return 1;
            return distance<1.24f&&h.damage>0?0:-1;
        }
        void BeginResistance(Duel.ContactReport h,bool defending,float force){
            resistanceTake=ResistanceTake(h);
            resistanceTime=0;
            // Both halves of the same contact use the same clock. A parry
            // unwinds faster than a body lock. Reverse the torque on the receiver.
            resistanceRate=h.parried?1.24f:h.disarmed?.84f:h.blocked?1.09f:
                Mathf.Lerp(1.08f,.81f,Mathf.Clamp01(h.damage/32f));
            resistanceTwist=(defending?-1:1)*(h.key=='s'||h.key=='f'?-1:1)*
                (h.zone=="LEGS"?1.6f:h.parried?3.7f:2.4f);
            resistanceGain=resistanceTake<0?0:Mathf.Min(1,force)*(resistanceTake==2?.46f:.83f);
            resistanceReceiver=defending;
        }
        internal static Vector3 ResponseSample(int take,bool receiver,float u,out Vector3 turn,out float elbow){
            float cursor=Mathf.Clamp01(u)*16;
            int key=Mathf.Min(15,(int)cursor),i=take*17+key,j=receiver?7:0;
            float t=cursor-key;
            float weight=.01f*Ramp(0,.14f,u)*Ramp(1,.64f,u);
            float Read(int c)=>Mathf.Lerp(ResponseKeys[i,j+c],ResponseKeys[i+1,j+c],t)*weight;
            turn=new Vector3(Read(3),Read(4),Read(5));
            elbow=Read(6);
            return new Vector3(Read(0),Read(1),Read(2));
        }
        void PlayResistance(Combatant actor,float dt,ref Motion body){
            if(resistanceGain<=0)return;
            resistanceTime+=dt*(120f/64f)*resistanceRate;
            if(resistanceTime>=1||actor.Down||actor.hp<=0||actor.y>0){resistanceGain=0;return;}
            Vector3 shift=ResponseSample(resistanceTake,resistanceReceiver,resistanceTime,out var turn,out float elbow);
            float recoil=Mathf.Sin(resistanceTime*Mathf.PI);
            // Couple the shoulder to the planted hip, stagger loading and
            // recovery across the two actors without shifting the contact tick.
            var bearing=Direction;
            float load=Ramp(0,.21f,resistanceTime)*Ramp(.75f,.34f,resistanceTime);
            float unwind=Ramp(.23f,.60f,resistanceTime)*Ramp(1,.60f,resistanceTime);
            float impulse=(resistanceReceiver?-1f:1f)*(load-.43f*unwind);
            shift.x+=impulse*(.008f+.38f*bearing.lean);
            shift.y-=load*(.003f+.16f*bearing.depth);
            shift.z+=impulse*bearing.turn*.00065f;
            turn.y+=impulse*.22f*bearing.turn;
            turn.x+=impulse*.14f*bearing.guard;
            elbow+=impulse*(resistanceReceiver?-1.3f:1.6f);
            turn.z+=resistanceTwist*recoil*recoil;
            body.Add(resistanceGain,shift.x,shift.y,shift.z,turn.x,turn.z,elbow,0,0,turn.y);
        }
        PartnerMotion partner,partnerRate;
        void PlayPartner(Combatant actor,float age,float dt){
            if(dt<=0)return;
            PartnerMotion next=default;
            var attack=actor.attack;
            var incoming=filmOpponent.attack;
            float w=actor.hp<=0||actor.y>0?0:actor.responseWeight;
            if(attack!=null)w*=Ramp(Mathf.Max(2,attack.hit*.63f),0,age);
            next.weight=w;
            if(w>0){
                int line=incoming?.line??0;
                if(line<0&&incoming.key=='s'&&Duel.LowSecondary(filmOpponent.fighter.Rig))line=3;
                float side=actor.responseSide;
                float level=line==1?1:line==3?-1:0;
                float time=incoming!=null?incoming.age-incoming.hit:6;
                float turn=Ramp(-5,1,time);
                float give=Ramp(-1,3,time)*Ramp(10,3,time);
                float reach=1-.76f*give;
                next.tuck=-(3+level)*w;
                switch(actor.response){
                    case Response.Catch:
                        // Present the rim, take load on a bent elbow, then
                        // transfer the weight to the rear leg at the bind.
                        next.body.Add(w,2-6*give,-3.2f-2*give,1.9f,-4+5*give,7-5*give,2,5+5*level);
                        next.rear=new Vector3(-.087f,0,-.046f)*w;
                        next.shield=new Vector3(.078f*reach,.018f+.077f*level,-.047f)*w;
                        break;
                    case Response.Beat:
                        // The hand starts outside the cut. It closes across
                        // the line just before contact, then sheds the edge.
                        next.body.Add(w,-2.2f,-2.8f,side*(1+4*turn),-2,
                            side*(7-14*turn),6+7*level,4,0,-side*6);
                        next.beat=w;
                        next.redirect=w*side*(2*turn-1);
                        next.lead=new Vector3(.04f,0,.09f*side)*w;
                        break;
                    case Response.Slip:
                        // Roll under a high blow. For a leg attack unweight
                        // the lead foot instead of ducking into the cut.
                        bool low=line==3;
                        next.body.Add(w,low?-5:-1,low?0:line==1?-8:-4,6.8f*side,low?4:-6,
                            -side*(6+4*turn),5,8,0,-side*8);
                        next.lead=new Vector3(low?-.129f:.029f,0,.104f*side)*w;
                        next.rear=new Vector3(-.051f,0,.067f*side)*w;
                        break;
                    case Response.Pull:
                        // Rear heel drops first, point clears the chin, the
                        // front foot gathers underneath on the return.
                        next.body.Add(w,-6,-1.2f,-2*side,8,-5*side,7,4);
                        next.rear=Vector3.left*(.081f*w);
                        next.lead=Vector3.left*(.127f*w*turn);
                        break;
                    case Response.Jam:
                        next.body.Add(w,4.3f,-5.3f,2.8f,-6,8,-3,8);
                        next.jam=w*reach;
                        next.shield=new Vector3(.094f,.012f,-.039f)*next.jam;
                        next.lead=new Vector3(.105f,0,.044f)*w;
                        break;
                }
            }
            if(attack!=null&&!attack.ranged&&actor.y<=0){
                float step=Ramp(0,attack.hit*.56f,age)*Ramp(attack.total,attack.LastBeat+1,age);
                float gather=step*Ramp(.76f*attack.hit,attack.LastBeat+2,age);
                switch(attack.passage){
                    case Passage.ShieldPress:
                        next.lead+=new Vector3(.052f,0,.059f)*step;
                        next.shield+=new Vector3(.054f,.038f,-.025f)*(step-gather);
                        break;
                    case Passage.DrawCut:
                        next.rear+=new Vector3(-.09f,0,-.068f)*step;
                        next.lead.x-=.079f*gather;
                        break;
                    case Passage.LongPoint:
                        next.lead.x+=.076f*step;
                        next.rear.x+=.088f*gather;
                        break;
                    case Passage.Rush:
                        next.rear.x+=.114f*gather;
                        break;
                    case Passage.Clinch:
                        next.rear.z-=.085f*step;
                        next.lead.z+=.085f*step;
                        break;
                    case Passage.Combination:
                        if(attack.Chain%2==0)next.rear.x+=.081f*step;
                        else next.lead.x+=.051f*step;
                        break;
                    case Passage.StopHit:
                        next.lead.z+=Mathf.Clamp(filmPivot*2.4f,-1,1)*.086f*step;
                        break;
                }
            }
            // Rebalance both actors against the same threat clock. A shift
            // starts at the planted hip and reaches the shoulder on contact.
            // Leave authored throws, broken guards and actual hits to their rigs.
            if(incoming!=null&&!incoming.ranged&&w>0&&!actor.Down&&actor.stun==0&&actor.hp>0){
                float gap=Mathf.Abs(actor.x-filmOpponent.x)*110f;
                float pressure=Ramp(incoming.range+32,incoming.range-6,gap);
                float u=incoming.age-incoming.hit;
                float load=Ramp(-9,-2,u)*Ramp(7,0,u)*pressure*w;
                float meet=Ramp(-3,1,u)*Ramp(8,2,u)*pressure*w;
                float angle=actor.responseSide;
                float mass=Mathf.Clamp((filmOpponent.fighter.stats.strength+32f)/
                    (fighter.stats.strength+32f),.73f,1.29f);
                float lean=actor.response==Response.Pull||actor.response==Response.Slip?-1:.56f;
                next.body.Add(load,1.85f*lean,-1.32f,1.64f*angle,-2.25f*lean,
                    3.4f*angle,2.7f,2.6f);
                next.body.Add(meet*mass,-2.4f,-1.45f,-.83f*angle,2.65f,-4.1f*angle,-1.2f,2.4f);
                next.rear+=new Vector3(-.038f,0,-.019f*angle)*(load*mass);
            }
            PlayResistance(actor,dt,ref next.body);
            // The body is filtered in Choreograph. The independent hand
            // targets must also ease when a follow-up interrupts a block.
#if JADE_HDRP
            if(actor.jadeScore!=0)JadePartner(actor,age,ref next);
#endif
            float k=1-Mathf.Exp(-dt*39);
            next.shield=Vector3.Lerp(partner.shield,next.shield,k);
            next.beat=Mathf.Lerp(partner.beat,next.beat,k);
            next.redirect=Mathf.Lerp(partner.redirect,next.redirect,k);
            next.jam=Mathf.Lerp(partner.jam,next.jam,k);
            FollowPoint(ref partner.lead,ref partnerRate.lead,next.lead,49,dt);
            FollowPoint(ref partner.rear,ref partnerRate.rear,next.rear,45,dt);
            Settle(ref partner.tuck,ref partnerRate.tuck,next.tuck,38,dt);
            next.lead=partner.lead;next.rear=partner.rear;next.tuck=partner.tuck;
            partner=next;
        }

        // Connect the successive blows. Load and finish depend on the
        // passage, while CinemaAction supplies the individual weapon style.
        void PlayPassage(ref Motion m,Attack a,float t,float side){
            float set=Ramp(0,.42f,t)*Ramp(.94f,.42f,t);
            float go=Ramp(.28f,.85f,t)*Ramp(1.37f,.92f,t);
            float exit=Ramp(.92f,1.35f,t)*Ramp(2,1.35f,t);
            switch(a.passage){
                case Passage.ShieldPress:
                    m.Add(set,2,-2,2,-3,6,-4,8);
                    m.Add(go,1,-1,1,-1,-4,0,3);
                    m.Add(exit,-2,-1,1,2,5,3,6);
                    break;
                case Passage.DrawCut:
                    m.Add(set,1,0,-3,1,5,5);
                    m.Add(go,0,-1,3,-3,-4,1);
                    m.Add(exit,-5,-2,4,3,-7,-5,6);
                    break;
                case Passage.LongPoint:
                    m.Add(set,-3,-2,-2,2,4,-3);
                    m.Add(go,4,-2,-1,-3,-6,2,-3);
                    m.Add(exit,-4,1,0,3,4,1,6);
                    break;
                case Passage.Rush:
                    m.Add(set,2,-4,side*3,-5,4*side,2,6);
                    m.Add(go,2,1,-side*2,1,-4*side,2);
                    m.Add(exit,1,-2,-side*3,-2,2*side,4,6);
                    break;
                case Passage.Clinch:
                    m.Add(set,1,-4,2,-4,4,2,4);
                    m.Add(go,2,-2,-3,-3,-6,2,4);
                    m.Add(exit,-1,1,-2,3,-4,5,4);
                    break;
                case Passage.Combination:
                    m.Add(set,1,-1,3*side,-2,5*side,2,3);
                    m.Add(go,1,-1,-2*side,-1,-3*side,-2,1);
                    m.Add(exit,0,-2,-3*side,1,-5*side,3,5);
                    break;
                case Passage.StopHit:
                    float angle=Mathf.Clamp(filmPivot*2.4f,-1,1);
                    m.Add(set,-1,-3,5*angle,-2,-6*angle,4,7);
                    m.Add(go,3,-1,3*angle,-3,4*angle,1);
                    m.Add(exit,-2,0,angle,1,2,2,7);
                    break;
            }
        }

        // Shoulder-relative targets for the inside exchange. Snapshot the
        // mark here, before the worker samples the mesh or either actor is
        // moved to the final camera-space orientation for this frame.
        float insideWeight;
        Vector3 insideMark;
        void CloseStrike(bool linked){
            insideWeight=0;
            var a=filmStrike;
            if(filmOpponent==null||a==null||a.ranged||opponent==null||!opponent.valid||BladeAttack(a))return;
            float age=linkAge;
            insideWeight=Ramp(.26f*a.hit,a.hit-.43f,age)*Ramp(a.hit+Mathf.Min(8,(a.total-a.hit)*.63f),a.hit+1,age);
            if(insideWeight<=0)return;
            bool peel=a.technique?.impact==ImpactKind.Disarm;
            // Keep the release line of a successful grip break for its short
            // follow-through. An empty hand should not snap to the chest.
            if(!peel||!a.connected||!filmOpponent.disarmed){
                var aim=opponent.Mark(a,filmOpponent.direction,filmOpponent.blocking&&opponent.shield,fighter.Rig);
                insideMark=root.InverseTransformPoint(aim+opponentStep);
            }
            if(fighter.unarmed||lostWeapon||linked||a.technique?.lower==true)return;
            // A check or shield bash moves the free hand, never the hilt.
            // Respect the reach of the arm, especially on a missed lunge.
            bool bash=gear.HasShield&&(a.technique!=null?a.technique.defense==GuardKind.Shield:
                a.key=='a'||a.key=='s'&&fighter.moves[1]=="Bash");
            if(a.key!='a'&&!bash&&!(a.key=='s'&&fighter.moves[1]=="Punch"))return;
            Vector3 present=(leftHand*pose[bones]).GetColumn(3);
            var shoulder=upper.MultiplyPoint3x4(Joint(6));
            var reach=insideMark-Vector3.right*(bash?.157f:.094f)-shoulder;
            float arm=Vector3.Distance(bindPoints[6],bindPoints[7])+Vector3.Distance(bindPoints[7],bindPoints[8]);
            var offset=shoulder+Vector3.ClampMagnitude(reach,arm)-present;
            leftHand=Matrix4x4.Translate(Vector3.ClampMagnitude(offset,.169f)*insideWeight)*leftHand;
        }

        Vector3 EmptyHand(Vector3 reach,Vector3 shoulder,bool lead){
            var a=filmStrike;
            float side=lead?1:-1;
            // Maintain the inside check through the start of the reply.
            var check=lead?new Vector3(.427f,.041f,-.134f):new Vector3(.191f,.155f,.068f);
            if(a==null){
                // Cover the threatened line and tuck the non-striking side.
                float pressure=Mathf.Max(filmCover,ReadPressure()*.77f);
                float high=filmOpponent.attack?.line==1?.085f:filmOpponent.attack?.line==3?-.12f:0;
                var shell=new Vector3(lead?.226f:.153f,.146f+high,-side*.082f);
                var cover=Vector3.Lerp(reach,shell,pressure);
                return Vector3.Lerp(cover,check,partner.jam);
            }
            reach=Vector3.Lerp(reach,check,partner.jam);
            if(a.ranged||insideWeight<=0)return reach;
            bool grapple=a.technique!=null?ControlStroke(a.technique):Direction.form==Form.Clinch&&(a.key=='s'||a.key=='e');
            bool working=lead==(a.key=='a'||a.key=='e');
            if(!working&&!grapple)
                return Vector3.Lerp(reach,new Vector3(.158f,.126f,-.064f*side),insideWeight*.86f);
            var contact=insideMark-shoulder-Vector3.right*(grapple?.061f:.092f);
            bool hook=a.key=='s'&&fighter.moves[1]=="Hook"||a.key=='d'&&fighter.moves[2]=="Hook";
            float approach=Ramp(.29f*a.hit,a.hit,linkAge);
            if(a.technique?.impact==ImpactKind.Disarm){
                float close=Ramp(.19f,lead?.75f:.97f,approach);
                float release=Ramp(a.hit+1,a.hit+6,linkAge);
                contact.z+=side*(.121f-.070f*close)+.048f*release;
                contact.y+=side*.031f-.083f*release;
                contact.x-=.074f*(1-close)+.106f*release;
            }else if(grapple){
                // Frame both shoulders, then pull the near arm in. Stagger
                // the second hand so both forearms do not close at once.
                float frame=Ramp(0,lead?.51f:.87f,approach);
                float pull=Ramp(a.hit,a.hit+5,linkAge);
                contact.z+=side*(.166f-.058f*frame);
                contact.y+=lead?.066f:-.056f;
                contact.x-=.094f*(1-frame)+.11f*pull;
            }
            else if(hook){
                contact.z+=side*.229f*Mathf.Sin(Mathf.PI*approach);
                contact.y+=.067f*approach;
            }else if(a.key=='a'){
                contact.y+=.091f;
                contact.z+=side*.064f*Mathf.Sin(Mathf.PI*approach);
            }else if(a.passage==Passage.Rush||a.passage==Passage.Combination){
                contact.y-=.136f*Mathf.Sin(Mathf.PI*approach);
                contact.z+=side*.074f*Mathf.Sin(Mathf.PI*approach);
            }
            contact.x=Mathf.Max(.108f,contact.x);
            return Vector3.Lerp(reach,contact,insideWeight);
        }

        // Re-time the load and return around the exact hit. Both ends and the
        // contact have zero timing displacement. Never re-time the physics tick.
        float CapturePhase(float phase,Attack a){
            float t=phase<=1?phase:phase-1;
            float skew=phase<=1?(.55f-Direction.gather)*2.5f:(Direction.gather-.5f)*1.8f;
            if(a.riposte||a.answer)skew+=.23f;
            if(a.Chain>1)skew+=phase<=1?.16f:-.12f;
            return phase+Mathf.Clamp(skew,-.63f,.63f)*t*(1-t);
        }
        void CinemaStrike(ref BodyTake next,Attack action,int slot,float phase,float strength){
            var c=ReadTake(fighter.id*4+slot,CapturePhase(phase,action),strength,cinemaSamples);
            float release=Ramp(.015f,.48f,Mathf.Abs(phase-1));
            // Keep the planted ankle and the calibrated weapon line near contact.
            // Let the CMU recording drive the weight transfer and bend planes.
            c.root*=.91f;c.gaze*=.82f;c.chest*=.77f;
            c.shoulder*=.47f+.31f*release;c.hip*=.69f;
            c.weapon*=.79f*release;c.guard*=gear.HasShield?.47f:.67f;
            // Plant() only accepts these channels while the sole is airborne.
            c.front*=.61f*release;c.rear*=.53f*release;
            c.weapon+=next.weapon*(1-release);
            next.Blend(c,.78f);
        }

        float defenseTime,defenseMix;
        bool hadDefense;
        void CinemaDefense(ref BodyTake next,Combatant actor,float dt){
            bool active=actor.blocking||filmSlip>.045f||actor.guarded&&actor.stun>0;
            if(active&&!hadDefense)defenseTime=0;
            hadDefense=active;
            defenseMix=Mathf.MoveTowards(defenseMix,active?1:0,dt*(active?15:7));
            if(defenseMix<=0)return;
            // Weight arrives rapidly, then the planted guard softens. A held
            // block does not restart the capture each time the pose cycles.
            defenseTime=Mathf.Min(2,defenseTime+dt*(defenseTime<1?5.8f+Direction.gather*2.3f:2.1f));
            var c=ReadTake(fighter.id*4+3,defenseTime,defenseMix,cinemaSamples);
            c.front=c.rear=Vector3.zero;
            c.root*=.88f;c.gaze*=.72f;c.chest*=.67f;
            c.shoulder*=.63f;c.hip*=.6f;
            c.weapon*=.53f;c.guard*=gear.HasShield?.57f:.74f;
            next=c;
        }

        // Only act on a visible attack. The character reads the approach after
        // the weapon has begun moving and never looks ahead into the AI plan.
        float ReadPressure(){
            var threat=filmOpponent.attack;
            if(threat==null||threat.ranged)return 0;
            return Ramp(1,Mathf.Max(3,threat.hit*.71f),threat.age)*
                   Ramp(threat.LastBeat+8,threat.LastBeat,threat.age);
        }
        void CinemaGuard(ref Vector3 goal,ref float arm,ref float off,ref float bend,ref float turnGoal,float weight){
            var d=Direction;
            float high=Mathf.Max(0,filmFeint),low=Mathf.Max(0,-filmFeint);
            float probe=low+high;
            float caution=ReadPressure()*(1-probe);
            float retreat=filmSlip;
            float cover=gear.HasShield?1.18f:fighter.unarmed?1:.72f;
            float breath=inhale;
            float drift=filmPivot*(1-.46f*filmGuard);
            float pad=filmWear*(1-caution);
            // During a change of measure, the hips draw back first. The
            // shoulders follow a fraction later and keep the point on line.
            bool tight=d.form==Form.Boxing||d.form==Form.Tight||d.form==Form.Kicking;
            bool heavy=d.form==Form.Wall||d.form==Form.Maul||d.form==Form.Clinch;
            float tempo=(tight?5.7f:heavy?3.1f:4.25f)*(1-.27f*filmWear);
            float cycle=stanceTime*tempo+.51f*fighter.number+.48f*breath;
            // Shift pressure over the front foot, then draw the shoulder
            // back on a delayed beat. Keep these cues out of active blocks.
            float free=(1-caution)*(1-probe)*(1-retreat);
            float test=Mathf.Sin(cycle)*free;
            float roll=Mathf.Sin(cycle-.58f)*free*(1-filmGuard);
            float brace=Mathf.Max(0,roll)*(heavy?1:.45f);
            float slip=Mathf.Sign(d.turn)*retreat;
            var threat=filmOpponent.attack;
            bool threatenedLow=threat!=null&&(threat.line==3||threat.key=='s'&&Duel.LowSecondary(filmOpponent.fighter.Rig));
            float sink=threatenedLow?.01f:threat!=null&&threat.line==1?.056f:.024f;
            float guardHeight=(threatenedLow?-9:threat!=null&&threat.line==1?10:3)*caution;
            goal+=weight*new Vector3(
                d.lean+.059f*probe-.092f*retreat-.032f*caution+test*(heavy?.016f:.032f),
                -d.depth-.051f*low-.029f*retreat-sink*caution+.005f*breath-.016f*pad-.009f*brace-(tight?.021f:.012f)*test*test,
                .038f*drift+.061f*slip+.012f*test+(tight?.018f:.008f)*roll);
            bend+=weight*(-6*low+7*retreat-3.6f*pad-2.1f*filmGuard-2.6f*test-3*caution);
            turnGoal+=weight*(d.turn+6*drift+7*slip-3*test-3*roll-d.turn*probe);
            arm+=weight*(d.guard+14*high-9*low-5*pad+guardHeight+.87f*breath-3*test);
            off+=weight*((6.3f*filmGuard+7*caution+6*retreat+7*probe+guardHeight+3*test)*cover-2.9f*pad);
        }

        // Pressure changes the trajectory before contact and during extraction.
        // Units in Motion.Add are centimetres at the pelvis, degrees elsewhere.
        void CinemaAction(ref Motion m,Attack a,float age){
            if(a==null||a.ranged)return;
            var d=Direction;
            for(int i=0;i<a.Count;i++){
                int hit=a.Beat(i);
                float start=i==0?0:.5f*(a.Beat(i-1)+hit);
                float end=i==a.Count-1?a.total:.5f*(a.Beat(i+1)+hit);
                if(age<=start||age>=end)continue;
                float t=age<hit?Mathf.InverseLerp(start,hit,age):1+Mathf.InverseLerp(hit,end,age);
                float Pulse(float from,float top,float to)=>Ramp(from,top,t)*Ramp(to,top,t);
                float load=Pulse(0,d.gather,.94f)*(a.Chain>1?.63f:1);
                float carry=Pulse(1.04f,1.32f,1.87f);
                float cover=Pulse(1.21f,1.69f,2);
                float press=Pulse(.52f,.95f,1.49f);
                float side=((i+a.Chain)&1)==1?1:-1;
                PlayPassage(ref m,a,t,side);
                // Recover into the next guard only after the scored beat.
                // A hook rolls under a reply. A point withdraws down its
                // own line. A shield bearer covers the weapon shoulder.
                float reset=Pulse(1.12f,1.52f,1.96f);
                if(fighter.unarmed){
                    if(d.form==Form.Clinch)m.Add(reset,.9f,-1.6f,0,2,0,-3,4);
                    else if(a.line!=3)m.Add(reset,-.7f,-1.2f,1.4f*side,-2,-5*side,3,6);
                }else if(CarriesShield)m.Add(reset,-.85f,-.48f,.4f,1,4*side,-3,8);
                else if(a.line==2)m.Add(reset,-1.5f,0,0,2,-2*side,4,-2);
                bool step=a.dashed||a.step>0;
                if(a.riposte||a.answer)m.Add(load,-2.5f,-1,1.3f*side,2,5*side,-2,7);
                if(step)m.Add(press,2.6f,-1.2f,0,-1,0,0);
                if(a.withdrawing||a.step<0)m.Add(carry,-3.3f,-.3f,-.9f*side,2,0,0,7);
                if(a.Chain>1)m.Add(load,1.2f,-.6f,1.3f*side,0,-5*side,4*side,4);
                bool secondary=a.key=='s'&&a.finisher==null;
                // The command layer already handles weight transfer by
                // leg path and support side in both cameras. Do not mix in
                // the donor's secondary action or repeat that transfer here.
                if(a.technique?.lower==true)continue;
                bool leg=secondary&&(fighter.moves[1]=="Kick"||fighter.moves[1]=="Knee"||fighter.moves[1]=="Boot");
                if(leg){
                    bool knee=fighter.moves[1]=="Knee";
                    // Load the supporting hip, then counterbalance the shin.
                    m.Add(load,-2.6f,-2.4f,2.3f,3,-7,3,7);
                    m.Add(press,knee?3:-2,1,2.8f,knee?-4:6,-8,-4,9);
                    m.Add(carry,-1.2f,-.9f,-1,-1,7,5,7);
                    continue;
                }
                if(a.key=='a'&&gear.HasShield){
                    m.Add(load,-1.8f,-1.6f,.7f,1,-4,2,5);
                    m.Add(press,3.7f,-1.8f,1.5f,-4,9,-6,3);
                    m.Add(carry,-1,0,-1,1,4,3,7);
                    continue;
                }
                // Each weapon line starts at the feet. A high blow rises
                // out of the legs. A low one travels under the guard without
                // asking the wrist alone to reach the opponent's knee.
                if(a.line==1){
                    m.Add(load,-2,-3,1,2,4,6);
                    m.Add(press,1.8f,3.8f,-1.2f,3,-4,2);
                    m.Add(carry,1,-1,-1,-4,-5,-6);
                }else if(a.line==2){
                    bool point=d.form==Form.Point||d.form==Form.Staff;
                    m.Add(load,-2,-2,-2,2,point?6:-12,-5,7);
                    m.Add(press,point?4:2,-3,1.8f,-5,point?-8:13,1);
                    m.Add(carry,-2,-1,2.5f,-1,point?2:12,8,4);
                }else if(a.line==3){
                    m.Add(load,-1,-2,-1,-2,6,-4);
                    m.Add(press,1,-8,2.2f,-9,-5,-7,8);
                    m.Add(carry,-1,-3,2,-3,-9,-5,4);
                }else if(fighter.unarmed){
                    // Separate a lead check from the rear cross. Keep the
                    // other shoulder tucked on the return through guard.
                    float lead=a.key=='a'||a.key=='e'?1:-1;
                    m.Add(load,-1.4f,-1.3f,-2*lead,1,-7*lead,3,4);
                    m.Add(press,2.6f,-1,1.5f*lead,-4,10*lead,3,2);
                    m.Add(carry,-1.8f,-2,2*lead,2,4*lead,4,5);
                }
                switch(d.form){
                    case Form.Wall:
                        m.Add(load,-1.6f,-1.1f,.9f,1,4,-4,9);
                        m.Add(carry,-1.7f,-.6f,-.9f,0,-3,2,7);break;
                    case Form.Point:
                        m.Add(load,-2.6f,-.5f,0,1,4,-2,2);
                        m.Add(press,1.6f,-.5f,0,-1,0,0);
                        m.Add(carry,-3.1f,.3f,0,2,-4,-3,3);break;
                    case Form.Edge:
                        m.Add(load,-1.5f,.8f,1.1f,2,5,9,0,4);
                        m.Add(carry,1.2f,-1.9f,-1.2f,-3,-6,-8,0,-5);break;
                    case Form.Maul:
                        m.Add(load,-2,-1.8f,1.9f,3,6,10,4,4,7);
                        m.Add(carry,1,-2.7f,-2,-3,-7,-9,2,-5,-8);break;
                    case Form.Sabre:
                        m.Add(load,-1,.7f,2*side,0,7*side,5*side,3,3,5*side);
                        m.Add(carry,-2,-1,-2*side,-1,-6*side,-7*side,6,-4,-8*side);break;
                    case Form.Staff:
                        m.Add(load,-2.2f,-1.3f,1.6f*side,1,6*side,4*side,0,3,6*side);
                        m.Add(carry,-1.4f,-1,-1.5f*side,0,-6*side,-3*side,0,-5,-5*side);break;
                    case Form.Tight:
                        m.Add(load,-1,-1.1f,1.1f*side,-2,5*side,-4,8);
                        m.Add(carry,-1.3f,-.6f,-1.4f*side,0,-4*side,4,7);break;
                    case Form.Boxing:
                        m.Add(load,-1.4f,-1,1.7f*side,-1,7*side,3,7);
                        m.Add(carry,-1,-1.3f,-2.1f*side,-2,-7*side,4,6);break;
                    case Form.Kicking:
                        m.Add(load,-2,-1.8f,0,1,6,3,6);
                        m.Add(carry,-2.4f,.8f,0,2,-5,2,4);break;
                    case Form.Clinch:
                        m.Add(load,1.4f,-2.8f,.9f,-3,4,1,3);
                        m.Add(carry,secondary?-2.7f:1.9f,-.5f,-1.4f,-1,-5,3,4);break;
                    case Form.Flow:
                        m.Add(load,-1.8f,-2,2.6f*side,-2,7*side,5,2);
                        m.Add(carry,1.6f,-1,-2.6f*side,2,-6*side,-2,4);break;
                }
                m.Add(cover,-d.lean*75,-.5f,0,1,d.turn*.58f,d.guard*.52f,4);
            }
        }
    }
}

