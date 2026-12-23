namespace Gladiators
{
    // Authored animation targets. Index by Bloodlines publication number,
    // which survives changes in selector order, rig reuse and roster slots.
    // These describe the game's performances, not measured historical poses.
    internal readonly struct WarriorPosture
    {
        // Degrees of flexion from a straight supporting leg. Walk is the
        // loaded leg at midstance, leaving the swinging knee free to fold.
        internal readonly float knee, walk;
        // Degrees forward, full lateral and fore/aft ankle spacing in local
        // metres, and torso angle from square towards the rig's lead side.
        internal readonly float lean, width, length, blade;
        // Cadence multiplier, one footfall in local metres and guard bias
        // in degrees at the shoulder (positive raises the hands).
        internal readonly float cadence, step, guard;

        WarriorPosture(int knee, int walking, int lean, int widthCm, int lengthCm,
                       int blade, int ratePercent, int stepCm, int guard)
        {
            this.knee=knee;
            walk=walking;
            this.lean=lean;
            width=widthCm*.01f;
            length=lengthCm*.01f;
            this.blade=blade;
            cadence=ratePercent*.01f;
            step=stepCm*.01f;
            this.guard=guard;
        }

        internal static WarriorPosture For(int number)
        {
            if(number>=1 && number<=profiles.Length)return profiles[number-1];
            // A preview of a raw donor rig can precede Bloodlines.Load.
            return new WarriorPosture(15,8,3,29,32,16,100,41,0);
        }

        static readonly WarriorPosture[] profiles={
            //                         Guard knee, walk knee, lean, width, depth, blade, rate, step, hand
            // Ancient guards. Pike and shield carriers favour a shorter advance.
            new WarriorPosture(20,10, 6, 33,39, 19,  94,34,  7), //   1 Spartan
            new WarriorPosture(16, 8, 3, 29,43, 25,  99,37,  4), //   2 Athenian hoplite
            new WarriorPosture(14, 7, 4, 30,29, 11, 102,32,  8), //   3 Roman legionary
            new WarriorPosture(19, 9, 2, 27,41, 29, 105,42,  4), //   4 Roman gladiator
            new WarriorPosture(12, 6, 2, 25,45, 31,  97,42,  0), //   5 Persian Immortal
            new WarriorPosture(15, 7, 3, 26,38, 22, 109,46, -3), //   6 Egyptian Medjay
            new WarriorPosture(14, 8, 5, 26,37, 16,  89,29, -5), //   7 Macedonian phalangite
            new WarriorPosture(18, 9, 5, 34,33, 14,  92,35,  6), //   8 Carthaginian
            new WarriorPosture(17, 8, 6, 32,40, 23, 104,50,  2), //   9 Celtic warrior
            new WarriorPosture(19,10, 5, 35,37, 17,  91,33,  5), //  10 Assyrian
            new WarriorPosture(13, 6, 1, 24,35, 35, 115,43, -4), //  11 Scythian
            new WarriorPosture(18, 8, 4, 28,39, 27, 108,48,  1), //  12 Thracian

            // Two-handed centre guards stay taller than charging axe guards.
            new WarriorPosture(18, 9, 6, 37,37, 21,  90,49,  6), //  13 Viking berserker
            new WarriorPosture(15, 8, 3, 32,40, 17,  89,40,  2), //  14 Crusader
            new WarriorPosture(14, 7, 2, 33,32, 12,  87,35,  5), //  15 Templar
            new WarriorPosture(19,10, 5, 36,35, 14,  84,32,  8), //  16 Teutonic knight
            new WarriorPosture(12, 6, 1, 22,37,  6, 104,35, -4), //  17 Samurai
            new WarriorPosture(21,11, 7, 28,42, 26, 119,43, -5), //  18 Ninja
            new WarriorPosture(13, 6, 0, 30,34, 29, 108,44,  3), //  19 Mongol
            new WarriorPosture(12, 6, 1, 26,40, 32, 110,46,  1), //  20 Mamluk
            new WarriorPosture(16, 8, 2, 28,43, 28, 105,45,  5), //  21 Rajput
            new WarriorPosture(17, 9, 4, 36,32, 13,  86,38,  9), //  22 Varangian Guard
            new WarriorPosture(16, 7, 3, 34,44, 24,  88,51, -1), //  23 Scottish Highlander
            new WarriorPosture(17, 9, 6, 30,46, 30,  93,38, -6), //  24 English billman
            new WarriorPosture(13, 6, 1, 27,35, 23, 100,40,  4), //  25 Chinese Imperial Guard
            new WarriorPosture(15, 7, 4, 26,33, 18, 103,39,  0), //  26 Ottoman Janissary

            // Staff, shield, club and short blade performances.
            new WarriorPosture(20, 9, 5, 31,42, 25, 108,48,  7), //  27 Jaguar
            new WarriorPosture(17, 8, 7, 28,41, 21, 114,52,  5), //  28 Eagle
            new WarriorPosture(19,10, 4, 36,31, 16,  95,36,  8), //  29 Inca
            new WarriorPosture(16, 7, 3, 27,40, 31, 110,46, -2), //  30 Maya
            new WarriorPosture(14, 7, 2, 25,37, 33, 116,45, -4), //  31 Apache
            new WarriorPosture(18, 8, 6, 27,43, 23, 114,53,  3), //  32 Comanche
            new WarriorPosture(13, 6, 1, 28,39, 29, 107,44,  4), //  33 Lakota
            new WarriorPosture(21,10, 4, 38,39, 26,  98,45,  1), //  34 Maori
            new WarriorPosture(18, 9, 3, 32,45, 34, 104,46, -5), //  35 Hawaiian Koa
            new WarriorPosture(17, 8, 6, 30,40, 20, 112,55,  8), //  36 Zulu
            new WarriorPosture(10, 5, 1, 23,43, 27, 104,54,  1), //  37 Maasai
            new WarriorPosture(16, 8, 5, 26,38, 21, 116,47,  5), //  38 Agojie

            // A long, narrow rapier line contrasts with compact sidearms.
            new WarriorPosture(15, 8, 3, 28,39, 30,  96,40,  3), //  39 Conquistador
            new WarriorPosture(19, 8, 1, 18,55, 47, 105,39, -2), //  40 Musketeer
            new WarriorPosture(14, 7, 4, 30,41, 27,  98,50,  6), //  41 Winged Hussar
            new WarriorPosture(16, 8, 4, 33,42, 24,  90,35, -3), //  42 Swiss Guard
            new WarriorPosture(18, 9, 5, 34,35, 22, 109,41,  1), //  43 Pirate
            new WarriorPosture(14, 6, 2, 27,42, 35, 111,49,  4), //  44 Cossack
            new WarriorPosture( 9, 5, 0, 28,22, 24, 108,42, -9), //  45 Gunslinger
            new WarriorPosture(13, 7, 2, 27,36, 30, 105,44, -1), //  46 Revolutionary soldier
            new WarriorPosture(11, 6, 1, 25,31, 22,  97,36,  2), //  47 Redcoat
            new WarriorPosture(13, 7, 2, 30,30, 16,  93,38,  4), //  48 Imperial Guard

            // The grapplers lower into a ready base and rise between entries.
            // Kickers remain light on the front leg. Blading is independent of width.
            new WarriorPosture(18, 8, 2, 30,44, 28, 111,46,  4), //  49 Shaolin
            new WarriorPosture(12, 7, 0, 27,32, 10, 108,34, 14), //  50 Muay Thai
            new WarriorPosture(32,16,11, 56,14,  0,  80,27, -6), //  51 Sumo
            new WarriorPosture(17, 9, 5, 38,21,  9, 101,33,  5), //  52 Judo
            new WarriorPosture(19, 8, 1, 26,49, 34, 110,43, -1), //  53 Karate
            new WarriorPosture(26,12,10, 39,31, 15,  98,32,  1), //  54 Brazilian jiu-jitsu
            new WarriorPosture(23,10, 7, 43,38, 26, 114,51,  4), //  55 Capoeira
            new WarriorPosture(14, 7,-2, 21,46, 45, 122,45, -7), //  56 Taekwondo
            new WarriorPosture(22,11, 7, 37,32, 17,  96,38,  7), //  57 Pankration
            new WarriorPosture(15, 8, 2, 28,39, 36, 109,36,  9), //  58 Bare-knuckle boxer
            new WarriorPosture(28,13,12, 41,35, 18,  94,34, -2), //  59 Catch wrestler
            new WarriorPosture(16, 8, 4, 32,31, 11, 104,35, 12), //  60 Lethwei

            // Different approach tempos and defensive bases for the field rigs.
            new WarriorPosture(17, 9, 5, 32,29, 12,  95,35,  6), //  61 Doughboy
            new WarriorPosture(15, 8, 3, 34,27,  9,  97,34,  7), //  62 Tommy
            new WarriorPosture(18, 9, 7, 29,40, 20, 110,48,  3), //  63 WWII Ranger
            new WarriorPosture(16, 8, 5, 31,35, 17, 105,43,  4), //  64 WWII Marine Raider
            new WarriorPosture(14, 7, 4, 26,37, 27, 113,44, -2), //  65 British Commando
            new WarriorPosture(18, 9, 4, 35,30,  8,  93,37,  5), //  66 Red Army
            new WarriorPosture(19, 8, 6, 30,38, 16, 107,51,  1), //  67 Fallschirmjaeger
            new WarriorPosture(15, 7, 6, 25,36, 15, 111,41,  2), //  68 Imperial soldier
            new WarriorPosture(11, 6, 1, 26,27, 33, 113,46, -7), //  69 French Resistance
            new WarriorPosture(17, 8, 3, 30,39, 28, 107,42,  0), //  70 Gurkha

            // Modern close guards use the roster's authored pressure, counter,
            // hold, reach and withdrawal roles to vary their silhouette and rhythm.
            new WarriorPosture(18, 9, 6, 32,34, 13, 106,38,  5), //  71 Navy SEAL
            new WarriorPosture(14, 7, 4, 30,31, 21, 109,36,  7), //  72 Delta Force
            new WarriorPosture(15, 8, 4, 29,36, 18, 105,45,  2), //  73 Green Beret
            new WarriorPosture(17, 9, 7, 28,39, 15, 112,47,  4), //  74 Army Ranger
            new WarriorPosture(19,10, 6, 36,32, 10,  96,38,  7), //  75 Marine Raider
            new WarriorPosture(16, 8, 4, 35,27,  6,  98,36,  6), //  76 Pararescue
            new WarriorPosture(13, 7, 3, 27,37, 24, 110,40,  3), //  77 SAS
            new WarriorPosture(15, 7, 5, 28,40, 23, 114,46,  0), //  78 SBS
            new WarriorPosture(20,10, 8, 33,37, 12, 103,44,  6), //  79 Spetsnaz
            new WarriorPosture(16, 9, 5, 36,25,  5,  92,32,  9), //  80 GIGN
            new WarriorPosture(18, 9, 5, 35,32, 11,  96,35,  8), //  81 GSG 9
            new WarriorPosture(14, 7, 3, 29,34, 22, 108,39,  5), //  82 JTF 2
            new WarriorPosture(12, 6, 2, 26,42, 29, 110,49, -1), //  83 SASR
            new WarriorPosture(17, 8, 5, 30,35, 19, 111,42,  3), //  84 Sayeret Matkal
            new WarriorPosture(19, 9, 7, 31,40, 14, 109,49,  4), //  85 GROM
            new WarriorPosture(17, 9, 5, 34,33, 13,  93,38,  6), //  86 KSK
            new WarriorPosture(14, 7, 4, 27,41, 26, 112,48,  1), //  87 MARCOS
            new WarriorPosture(18, 8, 5, 28,39, 16, 115,50,  2), //  88 Para SF
            new WarriorPosture(20,11, 6, 37,27,  7,  91,31, 10), //  89 BOPE
            new WarriorPosture(16, 8, 4, 31,33, 17, 112,40,  5), //  90 UDT/SEAL
            new WarriorPosture(12, 6, 2, 28,34, 20, 111,37,  4), //  91 Special Forces Group
            new WarriorPosture(13, 7, 3, 27,39, 25, 113,43,  1), //  92 NZSAS
            new WarriorPosture(18, 9, 8, 28,37, 14, 117,45,  3), //  93 Kopassus
            new WarriorPosture(15, 8, 4, 30,38, 21, 104,43,  2), //  94 COMSUBIN
            new WarriorPosture(13, 6, 2, 25,45, 32, 103,47, -1), //  95 Jaegerkorpset
            new WarriorPosture(17, 9, 4, 37,29,  8,  94,34,  7), //  96 FSK
            new WarriorPosture(14, 7, 2, 29,36, 24, 107,41,  6), //  97 SOG
            new WarriorPosture(18, 9, 6, 34,36, 11,  99,40,  5), //  98 Special Forces Brigade
            new WarriorPosture(23,11, 8, 33,39, 17, 110,44,  2), //  99 Snow Leopard
            new WarriorPosture(17, 8, 7, 30,36, 16, 114,42,  5), // 100 Special Service Group

            // Lance, polearm, hatchet, club and knife entries.
            new WarriorPosture(13, 6, 2, 27,44, 26, 100,47,  4), // 101 Nubian spearman
            new WarriorPosture(16, 7, 2, 26,48, 33, 103,42, -4), // 102 Onna-bugeisha
            new WarriorPosture(17, 9, 4, 34,37, 18,  98,39,  7), // 103 Cheyenne
            new WarriorPosture(16, 8, 6, 28,44, 24, 112,53,  4), // 104 Kiowa
            new WarriorPosture(14, 6, 2, 26,38, 30, 115,47, -1), // 105 Shawnee
            new WarriorPosture(15, 7, 2, 30,39, 27, 105,43,  6), // 106 Mohawk
            new WarriorPosture(17, 8, 4, 31,37, 24, 109,46,  1), // 107 Cherokee
            new WarriorPosture(19, 9, 5, 36,34, 18,  97,39,  7), // 108 Chickasaw
            new WarriorPosture(13, 6, 3, 24,34, 31, 118,44, -3), // 109 Seminole
            new WarriorPosture(18, 9, 4, 33,36, 17, 100,40,  8), // 110 Blackfeet
            new WarriorPosture(16, 8, 4, 30,41, 26, 111,47,  5), // 111 Crow
            new WarriorPosture(13, 7, 2, 27,35, 29, 110,42,  0), // 112 Pawnee
            new WarriorPosture(20,10, 5, 35,38, 21,  96,41,  6), // 113 Osage
            new WarriorPosture(14, 7, 2, 26,47, 32, 104,48,  1)  // 114 Nez Perce
        };
    }
}
