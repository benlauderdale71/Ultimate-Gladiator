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
            {7,4,-12,13,-30,-13,-6,-8,-3,16,47,12,-22,0},
            {25,18,-51,57,-110,-33,-23,-32,-11,63,169,55,-57,-1},
            {47,41,-101,122,-205,-16,-47,-62,-23,122,284,118,-53,1},
            {69,69,-145,190,-294,54,-77,-90,-34,174,350,189,-10,4},
            {90,101,-178,239,-383,135,-114,-118,-39,216,392,261,26,9},
            {109,132,-204,266,-459,189,-154,-144,-39,248,417,325,16,13},
            {127,159,-226,272,-513,210,-189,-165,-40,270,403,378,-41,16},
            {144,183,-245,253,-545,189,-214,-179,-46,285,339,417,-141,18},
            {159,204,-261,229,-564,82,-228,-192,-51,294,262,443,-286,17},
            {171,225,-275,210,-573,-115,-235,-210,-52,300,185,462,-413,14},
            {184,244,-287,179,-579,-281,-242,-230,-48,303,71,476,-492,9},
            {197,261,-295,133,-582,-370,-253,-251,-37,306,-53,475,-533,4},
            {210,274,-301,88,-582,-436,-264,-273,-19,307,-141,467,-526,1},
            {223,281,-305,49,-580,-472,-271,-296,-2,308,-196,465,-480,0},
            {235,286,-307,9,-577,-473,-275,-318,12,309,-225,457,-404,0},
            {246,291,-308,-29,-575,-463,-279,-339,20,309,-232,435,-290,2},
            {254,296,-309,-51,-573,-454,-281,-354,22,309,-226,411,-183,3},
            {8,-2,13,9,-30,-51,1,-2,-5,8,-13,-17,-17,1},
            {30,-8,51,35,-111,-191,6,-8,-20,30,-57,-62,-50,5},
            {58,-13,96,73,-197,-333,10,-13,-38,55,-134,-115,-89,9},
            {84,-17,133,122,-250,-425,13,-14,-56,72,-221,-150,-146,11},
            {104,-18,158,182,-267,-482,14,-13,-73,81,-293,-162,-199,13},
            {118,-18,170,243,-253,-491,15,-11,-88,83,-342,-163,-210,14},
            {126,-19,172,298,-210,-452,18,-9,-97,78,-361,-158,-175,15},
            {128,-21,164,348,-137,-382,23,-3,-104,69,-378,-153,-108,13},
            {126,-24,148,376,-48,-301,28,6,-107,57,-413,-158,8,11},
            {122,-31,126,386,32,-224,32,18,-105,41,-426,-155,162,9},
            {116,-43,102,397,82,-169,32,31,-96,21,-407,-138,264,4},
            {109,-59,81,404,98,-162,34,45,-84,1,-373,-120,319,-4},
            {101,-74,65,393,80,-201,39,60,-68,-19,-336,-103,385,-12},
            {95,-87,56,359,31,-256,43,74,-50,-37,-299,-82,451,-18},
            {90,-100,54,309,-50,-312,43,88,-34,-50,-264,-69,481,-24},
            {85,-112,58,248,-163,-379,42,101,-22,-53,-253,-93,461,-30},
            {82,-118,64,200,-251,-442,43,110,-16,-50,-264,-140,423,-36},
            {-3,-1,2,-5,-39,-7,2,1,-2,-4,-9,80,3,4},
            {-11,-5,8,-25,-133,-24,6,6,-5,-15,-40,286,16,14},
            {-22,-12,14,-60,-220,-59,11,14,-5,-27,-85,447,35,27},
            {-29,-18,21,-116,-283,-118,15,24,-2,-32,-126,515,54,36},
            {-33,-26,31,-175,-328,-177,18,34,2,-30,-167,544,45,41},
            {-35,-35,42,-231,-360,-215,18,42,5,-25,-205,558,-32,45},
            {-36,-41,54,-293,-392,-246,19,49,10,-17,-229,562,-146,47},
            {-36,-45,68,-339,-425,-292,19,55,15,-10,-236,563,-224,45},
            {-32,-48,84,-376,-463,-350,21,61,21,-2,-238,558,-262,38},
            {-26,-48,101,-413,-503,-404,22,69,26,8,-243,544,-298,29},
            {-20,-47,117,-448,-537,-455,25,76,32,17,-240,521,-344,18},
            {-12,-47,131,-488,-561,-518,29,83,38,21,-237,492,-380,4},
            {-3,-46,144,-525,-578,-594,37,90,43,21,-232,463,-397,-9},
            {5,-45,154,-563,-588,-667,50,98,49,16,-218,441,-389,-18},
            {13,-46,163,-607,-594,-721,63,107,56,9,-203,426,-362,-24},
            {21,-47,169,-649,-597,-757,79,115,64,0,-180,420,-332,-28},
            {27,-49,172,-674,-598,-775,93,120,70,-7,-155,415,-306,-29},
            {1,-1,-3,9,5,-13,1,1,4,6,19,-18,30,-1},
            {3,-2,-10,34,16,-48,5,5,18,24,86,-51,85,-4},
            {8,-3,-21,73,14,-77,9,13,36,50,170,-62,95,-6},
            {13,-1,-31,113,1,-61,9,25,54,83,208,-50,27,-7},
            {17,2,-43,142,-20,78,7,44,69,123,193,-19,-130,-8},
            {20,5,-56,164,-48,222,6,67,80,167,143,31,-390,-7},
            {24,8,-69,210,-40,197,4,96,87,211,44,64,-655,-5},
            {26,10,-83,252,-17,141,2,126,90,249,-98,50,-796,-3},
            {26,12,-97,243,-25,156,1,154,94,275,-224,-4,-846,-1},
            {21,11,-111,226,-22,177,1,181,99,290,-310,-49,-870,0},
            {13,8,-124,231,-12,194,2,205,106,298,-371,-72,-883,1},
            {3,5,-135,235,-22,210,2,223,113,303,-418,-82,-888,2},
            {-9,0,-144,242,-32,217,3,234,120,305,-443,-83,-890,6},
            {-23,-7,-153,238,-49,206,6,241,127,307,-454,-114,-890,10},
            {-34,-12,-156,205,-103,164,12,245,134,308,-462,-156,-891,16},
            {-44,-17,-157,142,-201,115,20,247,140,308,-465,-173,-891,21},
            {-52,-21,-157,77,-282,79,27,247,144,309,-466,-176,-892,24},
            {-4,-2,-1,7,-2,-19,-6,-2,0,-3,22,-2,-9,-1},
            {-14,-8,-3,16,6,-57,-22,-4,-3,-12,82,-3,-21,-3},
            {-25,-14,-9,0,44,-74,-44,1,-7,-23,145,11,-35,-6},
            {-37,-18,-16,-44,100,-75,-62,20,-14,-33,167,53,-80,-7},
            {-51,-20,-24,-109,164,-82,-76,51,-20,-42,139,116,-143,-6},
            {-68,-23,-34,-189,231,-66,-83,90,-23,-52,72,198,-184,-3},
            {-88,-24,-45,-274,296,3,-85,133,-28,-61,6,271,-169,4},
            {-111,-25,-56,-364,361,92,-82,170,-31,-65,10,311,-81,12},
            {-137,-27,-68,-451,424,176,-76,198,-27,-67,81,336,64,23},
            {-165,-28,-80,-521,476,301,-69,222,-20,-67,166,360,207,36},
            {-197,-25,-90,-565,509,461,-62,241,-13,-68,269,384,315,47},
            {-231,-15,-94,-581,527,592,-55,255,-4,-71,394,405,430,58},
            {-262,2,-93,-580,534,675,-53,267,5,-74,514,422,552,69},
            {-284,24,-87,-576,529,733,-57,279,12,-77,602,440,660,76},
            {-297,48,-73,-586,513,774,-67,292,16,-82,653,458,738,77},
            {-301,68,-57,-613,488,803,-81,308,17,-86,674,470,785,72},
            {-300,80,-46,-634,468,825,-93,321,17,-89,676,476,810,67},
            {-14,-3,-3,-25,7,-47,3,-5,-1,-2,-3,-18,-32,4},
            {-59,-12,-13,-103,19,-170,15,-21,-2,-9,-6,-76,-122,18},
            {-123,-21,-28,-196,22,-288,35,-43,-6,-22,1,-146,-243,40},
            {-189,-25,-42,-251,23,-385,63,-67,-11,-36,19,-208,-374,69},
            {-247,-25,-56,-270,32,-497,97,-90,-18,-48,47,-290,-500,105},
            {-292,-20,-64,-284,21,-585,134,-110,-24,-58,84,-373,-585,142},
            {-323,-11,-62,-316,-39,-639,173,-127,-32,-67,153,-425,-615,173},
            {-343,1,-54,-357,-135,-686,213,-139,-41,-77,247,-457,-611,194},
            {-356,15,-40,-406,-244,-737,251,-140,-49,-85,314,-480,-590,204},
            {-364,26,-25,-466,-346,-783,283,-131,-56,-92,351,-494,-575,206},
            {-369,27,-11,-515,-418,-820,307,-112,-64,-97,371,-497,-592,204},
            {-375,20,0,-538,-464,-846,322,-85,-74,-97,357,-500,-629,203},
            {-381,8,7,-545,-497,-859,329,-55,-83,-91,327,-513,-655,199},
            {-387,-12,13,-545,-522,-863,327,-27,-85,-84,298,-528,-663,187},
            {-393,-36,19,-536,-540,-862,322,2,-80,-77,240,-536,-657,170},
            {-398,-58,26,-506,-556,-859,319,34,-74,-70,178,-540,-662,156},
            {-401,-71,30,-466,-567,-858,318,57,-70,-65,167,-542,-692,146},
            {-6,1,-7,10,-15,3,-2,7,0,1,2,52,9,5},
            {-22,4,-28,13,-73,6,-7,30,-1,7,-12,191,30,19},
            {-41,2,-56,1,-148,19,-12,66,-1,22,-67,316,-10,39},
            {-60,-4,-83,11,-194,64,-16,106,-2,47,-148,372,-47,59},
            {-82,-10,-110,20,-229,97,-18,148,-5,81,-241,391,30,76},
            {-107,-12,-134,-15,-275,69,-19,193,-12,120,-352,389,52,92},
            {-132,-13,-157,-55,-322,43,-17,236,-20,158,-462,385,-57,108},
            {-159,-12,-177,-58,-368,64,-9,274,-27,186,-543,413,-156,117},
            {-187,-9,-195,-71,-407,94,5,303,-32,207,-589,446,-205,112},
            {-214,-7,-213,-126,-429,138,22,328,-32,225,-606,458,-255,96},
            {-242,-7,-230,-193,-435,182,40,349,-26,240,-618,462,-312,78},
            {-270,-11,-246,-262,-427,206,60,368,-18,252,-636,467,-343,64},
            {-297,-18,-259,-332,-399,256,81,383,-12,260,-646,472,-323,51},
            {-323,-26,-270,-394,-353,352,98,396,-8,267,-643,475,-260,40},
            {-349,-31,-279,-434,-294,457,109,406,-8,272,-636,469,-178,31},
            {-372,-29,-286,-467,-230,556,111,415,-15,277,-633,446,-58,22},
            {-385,-22,-290,-501,-185,630,106,420,-25,281,-634,413,63,17},
            {-16,4,-1,19,6,61,-2,16,0,-4,-39,-9,-12,3},
            {-62,17,0,69,10,220,-8,64,-3,-17,-138,-24,-27,11},
            {-123,43,9,140,-10,349,-19,127,-7,-37,-234,-18,-10,15},
            {-179,74,27,247,-52,375,-36,186,-15,-62,-323,36,50,7},
            {-229,103,50,370,-99,316,-53,239,-27,-94,-435,162,128,-12},
            {-270,120,74,463,-136,194,-65,283,-41,-123,-517,299,180,-41},
            {-305,122,93,531,-139,74,-74,321,-53,-140,-555,377,182,-77},
            {-336,117,104,589,-100,-1,-86,352,-55,-154,-577,432,173,-108},
            {-360,115,109,630,-43,-23,-101,377,-55,-168,-587,479,229,-133},
            {-378,117,108,652,11,-22,-120,396,-61,-177,-600,510,298,-151},
            {-392,122,107,659,51,-32,-141,410,-74,-181,-624,526,293,-163},
            {-402,128,109,653,48,-50,-156,419,-90,-181,-636,531,298,-173},
            {-410,134,116,640,-10,-120,-166,425,-102,-181,-639,530,389,-177},
            {-417,139,123,625,-94,-274,-173,429,-110,-183,-650,528,483,-175},
            {-422,141,128,602,-161,-468,-177,432,-116,-189,-663,529,535,-166},
            {-426,137,128,570,-188,-626,-179,434,-117,-198,-670,530,579,-146},
            {-429,130,126,535,-187,-700,-180,435,-115,-205,-673,525,616,-126},
            {4,4,-12,10,6,28,0,-8,2,14,-3,0,44,0},
            {16,15,-45,36,33,96,3,-30,6,54,-11,-2,166,0},
            {33,25,-87,66,84,166,8,-59,10,105,-9,0,304,2},
            {51,35,-126,90,146,221,15,-86,12,150,6,26,405,4},
            {72,45,-161,106,212,257,24,-109,13,187,21,72,439,5},
            {94,50,-190,102,273,269,30,-127,13,218,38,122,394,6},
            {119,50,-214,70,325,257,33,-142,13,243,60,175,324,6},
            {145,44,-234,21,376,229,36,-154,14,263,91,233,266,5},
            {171,36,-249,-31,425,184,38,-162,17,278,122,279,211,5},
            {196,32,-262,-78,464,126,38,-164,21,289,147,297,158,5},
            {218,30,-272,-120,494,74,31,-161,25,297,163,288,108,6},
            {238,30,-280,-160,517,10,22,-154,27,302,162,252,45,8},
            {255,33,-287,-208,535,-66,17,-142,30,306,157,203,-29,11},
            {270,36,-292,-264,548,-133,11,-130,32,308,170,168,-106,14},
            {281,40,-296,-312,556,-188,3,-119,34,309,204,155,-202,16},
            {290,43,-300,-354,562,-235,-7,-111,37,309,234,151,-299,18},
            {296,46,-302,-387,566,-269,-13,-104,39,309,247,147,-356,18},
            {1,3,-23,-8,6,22,-1,0,1,21,8,-13,-1,1},
            {2,10,-90,-29,22,74,-4,2,2,83,28,-40,-10,4},
            {2,16,-165,-55,39,128,-7,7,1,154,38,-56,-15,9},
            {2,13,-218,-78,47,185,-10,12,-1,207,29,-46,9,13},
            {-1,6,-253,-96,53,238,-12,18,1,245,24,-16,50,17},
            {-6,1,-276,-108,58,278,-14,25,7,271,25,16,97,21},
            {-11,-2,-290,-118,56,318,-14,32,14,287,19,38,160,24},
            {-16,-3,-299,-132,41,347,-14,41,20,297,12,45,225,25},
            {-22,-5,-303,-151,22,370,-13,51,21,303,17,40,266,24},
            {-30,-9,-306,-172,3,388,-12,62,17,306,38,26,284,22},
            {-41,-14,-308,-194,-20,384,-12,74,11,308,75,-15,298,20},
            {-53,-21,-309,-212,-44,367,-12,85,7,309,125,-72,309,16},
            {-67,-23,-309,-228,-58,348,-12,95,5,310,189,-116,309,11},
            {-83,-16,-310,-252,-50,309,-12,105,4,310,254,-142,312,7},
            {-99,-7,-310,-263,-33,246,-13,115,7,310,293,-153,329,4},
            {-116,-3,-310,-246,-13,176,-12,125,11,310,300,-163,354,3},
            {-128,-1,-310,-229,11,126,-11,132,14,310,294,-180,378,4},
            {0,3,-45,70,9,105,-2,4,6,-30,47,-24,84,-1},
            {6,12,-166,267,45,384,-8,18,24,-116,189,-93,321,-2},
            {25,23,-259,460,112,646,-13,49,46,-202,348,-164,563,-8},
            {64,35,-294,568,195,787,-9,99,65,-254,458,-193,720,-10},
            {113,39,-305,642,289,852,1,162,76,-282,532,-177,812,3},
            {162,28,-308,709,397,880,15,226,77,-295,591,-127,858,20},
            {207,15,-309,755,478,892,27,281,70,-302,657,-45,880,29},
            {253,9,-310,778,522,897,29,325,59,-305,715,72,891,31},
            {297,9,-310,789,550,899,24,360,50,-307,750,193,896,27},
            {338,13,-310,795,571,900,17,387,41,-308,770,301,898,20},
            {372,18,-310,797,583,900,15,407,37,-309,782,399,899,13},
            {399,17,-310,798,591,900,20,420,38,-309,789,477,900,9},
            {417,8,-310,798,596,900,36,429,40,-309,793,528,900,10},
            {427,-3,-310,798,598,900,54,433,38,-310,795,559,900,15},
            {432,-7,-310,799,599,900,64,436,25,-310,797,580,900,21},
            {435,-3,-310,799,600,900,63,438,9,-310,798,591,900,26},
            {437,3,-310,799,600,900,56,439,-1,-310,798,595,900,28},
            {20,-1,10,-4,1,-27,1,-16,2,-5,0,-4,5,1},
            {77,-5,41,-2,-20,-110,2,-63,8,-19,-5,-11,19,3},
            {142,-10,84,34,-77,-210,5,-122,14,-41,-19,-12,4,5},
            {192,-10,122,85,-152,-265,7,-174,16,-65,-35,2,-71,6},
            {231,-6,149,112,-226,-291,10,-220,11,-86,-49,22,-160,7},
            {260,-1,165,137,-273,-348,13,-260,0,-108,-48,40,-214,9},
            {282,6,172,166,-296,-435,16,-297,-13,-134,17,93,-212,13},
            {300,14,174,177,-319,-524,20,-330,-24,-166,167,209,-142,19},
            {314,23,174,185,-354,-590,24,-356,-34,-195,335,336,-33,28},
            {326,29,169,196,-391,-636,29,-374,-41,-216,445,416,23,38},
            {336,32,160,185,-417,-673,36,-386,-41,-228,488,453,-40,43},
            {346,33,146,146,-443,-694,43,-393,-31,-233,491,467,-169,48},
            {353,33,129,91,-469,-700,48,-398,-17,-235,479,466,-272,53},
            {359,30,108,18,-491,-702,53,-401,-2,-232,457,448,-333,53},
            {364,25,85,-55,-509,-708,61,-404,13,-226,423,413,-381,49},
            {367,23,58,-115,-521,-722,70,-405,25,-216,381,362,-431,43},
            {368,24,33,-154,-527,-736,76,-406,32,-206,350,316,-464,39},
            {-5,0,-5,26,1,76,-2,6,1,-1,31,2,30,-2},
            {-17,2,-19,102,3,265,-8,25,4,-4,109,9,135,-9},
            {-27,5,-39,198,9,459,-18,49,9,-9,183,20,299,-17},
            {-30,7,-61,286,32,614,-26,74,15,-16,214,47,460,-22},
            {-26,8,-83,372,81,712,-35,99,21,-26,198,92,584,-24},
            {-16,7,-105,450,150,769,-46,123,27,-37,123,140,677,-24},
            {-2,6,-127,513,229,815,-57,147,33,-51,-18,200,743,-22},
            {17,6,-149,557,303,849,-69,173,40,-67,-209,269,787,-19},
            {40,8,-167,580,358,870,-81,199,48,-84,-401,327,816,-16},
            {66,11,-183,588,400,882,-90,224,58,-101,-549,371,832,-14},
            {92,12,-200,590,440,888,-97,247,70,-117,-645,403,842,-15},
            {117,13,-219,589,478,893,-102,269,83,-130,-702,423,849,-21},
            {143,13,-236,584,508,896,-105,289,98,-142,-736,434,854,-29},
            {167,13,-250,579,528,898,-107,308,112,-154,-757,442,856,-34},
            {190,14,-263,576,541,899,-108,324,127,-163,-771,445,854,-37},
            {212,16,-274,574,550,899,-108,340,143,-169,-780,440,853,-40},
            {227,17,-280,575,557,900,-107,350,155,-173,-785,433,852,-41},
            {-16,0,-4,-36,25,-135,7,-8,-1,0,20,-17,-29,7},
            {-64,0,-17,-155,90,-461,31,-34,-5,1,92,-61,-92,29},
            {-127,3,-33,-321,153,-703,74,-67,-11,4,207,-105,-137,60},
            {-184,9,-45,-463,181,-809,124,-93,-18,8,314,-146,-170,93},
            {-229,15,-51,-572,167,-854,170,-108,-26,11,382,-183,-217,130},
            {-263,22,-53,-654,116,-874,205,-110,-33,13,415,-218,-273,166},
            {-288,31,-55,-704,49,-885,227,-99,-42,13,423,-246,-345,190},
            {-307,44,-60,-733,-15,-891,240,-81,-52,16,433,-282,-408,203},
            {-321,57,-70,-751,-76,-894,252,-65,-60,23,468,-344,-439,205},
            {-332,64,-82,-762,-133,-896,272,-52,-59,27,500,-403,-436,195},
            {-343,61,-95,-769,-176,-897,297,-41,-55,28,517,-431,-410,180},
            {-353,53,-106,-772,-224,-897,316,-33,-50,24,544,-427,-389,169},
            {-363,40,-110,-771,-301,-897,328,-26,-45,17,581,-404,-390,169},
            {-373,24,-110,-768,-394,-897,339,-14,-40,10,608,-387,-394,173},
            {-383,8,-106,-762,-473,-897,352,2,-35,3,624,-392,-395,173},
            {-392,-7,-99,-749,-527,-898,365,24,-30,-2,633,-409,-404,168},
            {-399,-17,-94,-736,-551,-897,372,41,-27,-6,637,-421,-412,162},
            {5,-2,-2,19,-12,-25,7,0,0,0,0,0,-12,0},
            {19,-7,-10,81,-49,-112,27,1,0,0,-1,1,-34,0},
            {33,-11,-21,157,-103,-242,50,1,0,0,0,3,-54,0},
            {47,-15,-30,199,-172,-374,65,1,0,0,9,8,-109,0},
            {57,-16,-37,210,-257,-479,71,1,0,1,23,16,-180,1},
            {61,-14,-43,208,-338,-563,69,1,0,1,36,29,-206,2},
            {58,-12,-50,201,-405,-650,66,0,0,2,46,46,-198,6},
            {49,-9,-58,184,-456,-720,65,-3,-1,4,64,65,-219,12},
            {37,-9,-65,153,-495,-766,64,-8,-2,7,98,84,-270,21},
            {21,-12,-73,104,-524,-801,63,-15,-5,11,154,92,-314,33},
            {2,-17,-80,36,-545,-821,68,-26,-10,16,242,83,-381,49},
            {-21,-23,-88,-58,-560,-829,84,-40,-15,19,341,53,-468,73},
            {-47,-31,-97,-175,-570,-835,108,-54,-19,20,428,19,-533,104},
            {-75,-40,-106,-290,-577,-843,136,-70,-21,17,506,0,-572,139},
            {-105,-49,-117,-391,-580,-846,165,-85,-23,13,587,-25,-592,174},
            {-138,-59,-127,-457,-583,-847,194,-101,-25,7,659,-58,-595,206},
            {-164,-68,-133,-486,-584,-854,214,-111,-26,1,697,-81,-594,226},
            {2,-3,-34,74,-9,95,6,4,0,-40,27,-2,104,5},
            {10,-8,-129,287,-42,370,21,16,-1,-147,129,-21,392,17},
            {28,-14,-219,510,-84,640,30,32,-8,-235,332,-81,661,25},
            {56,-20,-268,650,-116,788,27,48,-17,-277,543,-178,799,21},
            {93,-26,-291,729,-128,853,20,70,-20,-296,666,-265,858,12},
            {144,-28,-302,768,-80,879,14,103,-16,-304,732,-311,881,-1},
            {207,-30,-306,784,38,890,12,144,-7,-307,769,-325,892,-14},
            {274,-30,-308,791,176,895,14,195,5,-309,785,-316,896,-23},
            {333,-33,-309,793,314,898,19,249,13,-310,792,-273,898,-22},
            {376,-39,-310,795,444,899,21,298,12,-310,796,-180,899,-18},
            {403,-46,-310,797,529,900,17,340,-1,-310,798,-20,900,-13},
            {420,-52,-310,798,569,900,10,371,-21,-310,799,183,900,-7},
            {429,-54,-310,799,586,900,0,395,-37,-310,800,361,900,-6},
            {434,-52,-310,799,595,900,-11,413,-45,-310,800,477,900,-11},
            {437,-48,-310,800,598,900,-21,425,-43,-310,800,533,900,-17},
            {439,-43,-310,800,599,900,-29,432,-35,-310,800,561,900,-19},
            {439,-38,-310,800,600,900,-32,435,-26,-310,800,574,900,-20},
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
        internal static int ReactionWindow(Duel.ContactReport h,bool film){
            int family=ResistanceTake(h);
            if(family<0||h.technique==null)return family;
            // Retain calibrated contact paths during weapon cinematics.
            if(film&&(!h.source.fighter.unarmed||!h.target.fighter.unarmed))return family;
            var m=h.technique;
            // Use the same report on both sides. Select the transfer by the
            // height of the strike, the implement and the lever in use.
            int row;
            switch(family){
                case 0:row=h.zone=="LEGS"?2:m.lower?3:m.impact==ImpactKind.Blunt?1:0;break;
                case 1:row=h.armored?3:h.zone=="LEGS"?2:m.weapon?1:0;break;
                // Throws and sweeps have already been routed to PairWork.
                // A bind twists against a fixed arm. A grip takes the slack.
                case 2:row=m.stroke=="neck"?3:m.stroke=="bind"?2:m.stroke=="grip"?1:0;break;
                default:row=h.disarmed?3:m.lower?2:m.weapon?1:0;break;
            }
            return family+4*row;
        }
        void BeginResistance(Duel.ContactReport h,bool defending,float force){
            resistanceTake=ReactionWindow(h,filmOpponent!=null);
            resistanceTime=0;
            // Both halves of the same contact use the same clock. A parry
            // unwinds faster than a body lock. Reverse the torque on the receiver.
            resistanceRate=h.parried?1.24f:h.disarmed?.84f:h.blocked?1.09f:
                Mathf.Lerp(1.08f,.81f,Mathf.Clamp01(h.damage/32f));
            resistanceTwist=(defending?-1:1)*(h.key=='s'||h.key=='f'?-1:1)*
                (h.zone=="LEGS"?1.6f:h.parried?3.7f:2.4f);
            resistanceGain=resistanceTake<0?0:Mathf.Min(1,force)*((resistanceTake&3)==2?.46f:.83f);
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

