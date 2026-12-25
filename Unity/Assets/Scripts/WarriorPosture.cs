namespace Gladiators
{
    // Authored animation targets. Index by Bloodlines publication number,
    // which survives changes in selector order, rig reuse and roster slots.
    // These describe the game's performances, not measured historical poses.
    internal readonly struct WarriorPosture
    {
        // Degrees of flexion from a straight supporting leg. Walk is the
        // loaded leg at midstance, leaving the swinging knee free to fold.
        internal readonly GuardForm form;
        internal readonly float knee, walk;
        // Degrees forward, full lateral and fore/aft ankle spacing in local
        // metres, and torso angle from square towards the rig's lead side.
        internal readonly float lean, width, length, blade;
        // Cadence multiplier, one footfall in local metres and guard bias
        // in degrees at the shoulder (positive raises the hands).
        internal readonly float cadence, step, guard;

        WarriorPosture(int knee, int walking, int lean, int widthCm, int lengthCm,
                       int blade, int ratePercent, int stepCm, int guard, GuardForm form=GuardForm.Shield)
        {
            this.form=form;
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

        // Research and limits for each row are in Unity/Stance-Evidence.md.
        static readonly WarriorPosture[] profiles={
            new WarriorPosture(16, 9, 4, 30, 34, 15, 90, 31, 7, GuardForm.Wall), // 1 Spartan
            new WarriorPosture(15, 8, 3, 29, 38, 22, 97, 35, 5, GuardForm.Wall), // 2 Athenian hoplite
            new WarriorPosture(15, 8, 4, 30, 32, 15, 104, 33, 8, GuardForm.Wall), // 3 Roman legionary
            new WarriorPosture(20, 10, 4, 28, 42, 33, 102, 39, 8, GuardForm.Shield), // 4 Roman gladiator
            new WarriorPosture(13, 7, 2, 26, 38, 21, 99, 39, 1, GuardForm.Pike), // 5 Persian Immortal
            new WarriorPosture(14, 7, 3, 27, 36, 21, 107, 43, 3, GuardForm.Shield), // 6 Egyptian Medjay
            new WarriorPosture(14, 9, 5, 25, 37, 17, 87, 28, -6, GuardForm.Pike), // 7 Macedonian phalangite
            new WarriorPosture(17, 9, 4, 32, 33, 14, 94, 34, 6, GuardForm.Wall), // 8 Carthaginian
            new WarriorPosture(16, 8, 4, 31, 39, 24, 105, 45, 3, GuardForm.Axe), // 9 Celtic warrior
            new WarriorPosture(16, 9, 6, 30, 34, 16, 92, 30, 4, GuardForm.Pike), // 10 Assyrian
            new WarriorPosture(14, 7, 3, 26, 34, 31, 113, 40, 1, GuardForm.Dagger), // 11 Scythian
            new WarriorPosture(17, 8, 4, 27, 41, 31, 109, 46, 2, GuardForm.Sabre), // 12 Thracian
            new WarriorPosture(17, 9, 5, 34, 38, 22, 95, 44, 5, GuardForm.Axe), // 13 Viking berserker
            new WarriorPosture(14, 7, 3, 30, 39, 20, 94, 40, 1, GuardForm.Longsword), // 14 Crusader
            new WarriorPosture(15, 8, 3, 31, 34, 14, 91, 34, 4, GuardForm.Longsword), // 15 Templar
            new WarriorPosture(16, 8, 4, 32, 39, 22, 91, 38, 10, GuardForm.Longsword), // 16 Teutonic knight
            new WarriorPosture(12, 6, 1, 23, 34, 8, 104, 39, -2, GuardForm.Longsword), // 17 Samurai
            new WarriorPosture(15, 8, 4, 26, 36, 20, 112, 39, -5, GuardForm.Longsword), // 18 Ninja
            new WarriorPosture(13, 7, 2, 29, 36, 27, 108, 44, 3, GuardForm.Sabre), // 19 Mongol
            new WarriorPosture(14, 7, 2, 27, 42, 32, 106, 46, 2, GuardForm.Sabre), // 20 Mamluk
            new WarriorPosture(16, 8, 3, 29, 42, 29, 104, 45, 6, GuardForm.Sabre), // 21 Rajput
            new WarriorPosture(16, 9, 4, 33, 37, 18, 88, 38, 9, GuardForm.Axe), // 22 Varangian Guard
            new WarriorPosture(15, 8, 3, 31, 45, 23, 93, 48, 3, GuardForm.Longsword), // 23 Scottish Highlander
            new WarriorPosture(16, 9, 5, 29, 44, 28, 95, 39, -4, GuardForm.Pole), // 24 English billman
            new WarriorPosture(14, 7, 2, 28, 35, 21, 101, 39, 4, GuardForm.Sabre), // 25 Chinese Imperial Guard
            new WarriorPosture(15, 7, 3, 26, 34, 23, 108, 37, 0, GuardForm.Sabre), // 26 Ottoman Janissary
            new WarriorPosture(19, 9, 5, 31, 40, 26, 102, 44, 8, GuardForm.Sabre), // 27 Jaguar
            new WarriorPosture(16, 8, 4, 29, 38, 22, 108, 43, 6, GuardForm.Sabre), // 28 Eagle
            new WarriorPosture(17, 9, 4, 33, 33, 17, 96, 36, 5, GuardForm.Axe), // 29 Inca
            new WarriorPosture(15, 8, 3, 28, 40, 24, 102, 41, 4, GuardForm.Shield), // 30 Maya
            new WarriorPosture(14, 7, 2, 27, 38, 27, 107, 42, 2, GuardForm.Shield), // 31 Apache
            new WarriorPosture(15, 8, 4, 28, 40, 24, 109, 47, 4, GuardForm.Shield), // 32 Comanche
            new WarriorPosture(14, 7, 2, 29, 37, 28, 103, 41, 5, GuardForm.Shield), // 33 Lakota
            new WarriorPosture(18, 9, 4, 33, 41, 30, 104, 43, 1, GuardForm.Staff), // 34 Maori
            new WarriorPosture(16, 8, 3, 31, 43, 28, 100, 45, -2, GuardForm.Staff), // 35 Hawaiian Koa
            new WarriorPosture(17, 9, 5, 30, 36, 19, 109, 43, 9, GuardForm.Shield), // 36 Zulu
            new WarriorPosture(12, 7, 2, 26, 42, 25, 101, 46, 4, GuardForm.Shield), // 37 Maasai
            new WarriorPosture(15, 8, 3, 28, 36, 22, 108, 41, 2, GuardForm.Sabre), // 38 Agojie
            new WarriorPosture(16, 8, 3, 27, 40, 31, 101, 41, 3, GuardForm.Point), // 39 Conquistador
            new WarriorPosture(18, 8, 3, 21, 49, 43, 102, 42, -1, GuardForm.Point), // 40 Musketeer
            new WarriorPosture(14, 7, 3, 30, 43, 30, 99, 45, 6, GuardForm.Sabre), // 41 Winged Hussar
            new WarriorPosture(17, 8, 4, 33, 46, 25, 91, 34, 2, GuardForm.Pole), // 42 Swiss Guard
            new WarriorPosture(17, 8, 4, 36, 30, 20, 107, 36, 3, GuardForm.Sabre), // 43 Pirate
            new WarriorPosture(13, 6, 2, 26, 42, 36, 111, 47, 4, GuardForm.Sabre), // 44 Cossack
            new WarriorPosture(10, 6, 1, 29, 22, 23, 105, 42, -8, GuardForm.Dagger), // 45 Gunslinger
            new WarriorPosture(13, 7, 2, 28, 37, 29, 103, 41, 1, GuardForm.Sabre), // 46 Revolutionary soldier
            new WarriorPosture(15, 7, 1, 23, 41, 36, 98, 35, 3, GuardForm.Point), // 47 Redcoat
            new WarriorPosture(14, 7, 2, 29, 35, 20, 94, 36, 5, GuardForm.Sabre), // 48 Imperial Guard
            new WarriorPosture(18, 8, 3, 34, 43, 26, 108, 43, 5, GuardForm.Flow), // 49 Shaolin
            new WarriorPosture(12, 7, 0, 29, 31, 11, 106, 33, 14, GuardForm.Kicker), // 50 Muay Thai
            new WarriorPosture(33, 16, 12, 55, 17, 3, 81, 27, -5, GuardForm.Wrestler), // 51 Sumo
            new WarriorPosture(14, 7, 3, 34, 18, 9, 101, 31, 6, GuardForm.Wrestler), // 52 Judo
            new WarriorPosture(17, 8, 1, 26, 47, 34, 109, 42, 1, GuardForm.Karate), // 53 Karate
            new WarriorPosture(24, 11, 10, 39, 30, 15, 97, 32, 3, GuardForm.Wrestler), // 54 Brazilian jiu-jitsu
            new WarriorPosture(22, 10, 6, 44, 38, 25, 113, 49, 5, GuardForm.Flow), // 55 Capoeira
            new WarriorPosture(14, 7, 0, 23, 43, 42, 119, 44, -3, GuardForm.Kicker), // 56 Taekwondo
            new WarriorPosture(21, 10, 6, 36, 33, 19, 98, 38, 7, GuardForm.Wrestler), // 57 Pankration
            new WarriorPosture(12, 7, 2, 26, 42, 39, 106, 37, 6, GuardForm.Boxer), // 58 Bare-knuckle boxer
            new WarriorPosture(26, 12, 12, 40, 34, 17, 95, 33, 1, GuardForm.Wrestler), // 59 Catch wrestler
            new WarriorPosture(16, 8, 4, 32, 30, 13, 105, 34, 12, GuardForm.Boxer), // 60 Lethwei
            new WarriorPosture(16, 8, 5, 31, 33, 16, 95, 35, 6, GuardForm.Dagger), // 61 Doughboy
            new WarriorPosture(15, 8, 3, 33, 28, 13, 94, 33, 7, GuardForm.Dagger), // 62 Tommy
            new WarriorPosture(17, 8, 6, 29, 39, 21, 109, 46, 4, GuardForm.Dagger), // 63 WWII Ranger
            new WarriorPosture(16, 8, 4, 32, 34, 19, 106, 42, 5, GuardForm.Dagger), // 64 WWII Marine Raider
            new WarriorPosture(13, 7, 4, 26, 38, 29, 111, 43, 0, GuardForm.Dagger), // 65 British Commando
            new WarriorPosture(17, 9, 5, 34, 31, 12, 94, 36, 5, GuardForm.Rifle), // 66 Red Army
            new WarriorPosture(18, 8, 6, 31, 37, 18, 105, 46, 2, GuardForm.Rifle), // 67 Fallschirmjaeger
            new WarriorPosture(15, 7, 5, 26, 38, 17, 108, 39, 4, GuardForm.Dagger), // 68 Imperial soldier
            new WarriorPosture(11, 6, 2, 27, 28, 31, 110, 44, -5, GuardForm.Dagger), // 69 French Resistance
            new WarriorPosture(16, 8, 4, 30, 38, 26, 104, 41, 0, GuardForm.Axe), // 70 Gurkha
            new WarriorPosture(18, 10, 7, 35, 30, 11, 101, 38, 6, GuardForm.Rifle), // 71 Navy SEAL
            new WarriorPosture(14, 7, 4, 29, 32, 23, 109, 35, 8, GuardForm.Dagger), // 72 Delta Force
            new WarriorPosture(13, 8, 5, 28, 33, 14, 101, 44, 2, GuardForm.Rifle), // 73 Green Beret
            new WarriorPosture(16, 9, 7, 29, 36, 13, 111, 46, 4, GuardForm.Rifle), // 74 Army Ranger
            new WarriorPosture(17, 10, 6, 35, 29, 9, 97, 40, 7, GuardForm.Rifle), // 75 Marine Raider
            new WarriorPosture(15, 9, 5, 36, 25, 7, 96, 34, 5, GuardForm.Rifle), // 76 Pararescue
            new WarriorPosture(13, 7, 4, 27, 36, 22, 108, 39, 3, GuardForm.Dagger), // 77 SAS
            new WarriorPosture(16, 8, 4, 33, 34, 20, 113, 42, 1, GuardForm.Dagger), // 78 SBS
            new WarriorPosture(18, 10, 8, 34, 32, 10, 99, 40, 5, GuardForm.Rifle), // 79 Spetsnaz
            new WarriorPosture(16, 9, 5, 37, 24, 5, 93, 32, 9, GuardForm.Rifle), // 80 GIGN
            new WarriorPosture(17, 9, 6, 34, 30, 8, 98, 36, 8, GuardForm.Rifle), // 81 GSG 9
            new WarriorPosture(15, 8, 5, 30, 32, 18, 107, 38, 6, GuardForm.Dagger), // 82 JTF 2
            new WarriorPosture(12, 7, 3, 26, 40, 27, 108, 48, 0, GuardForm.Dagger), // 83 SASR
            new WarriorPosture(15, 8, 4, 30, 35, 20, 110, 41, 4, GuardForm.Dagger), // 84 Sayeret Matkal
            new WarriorPosture(17, 9, 6, 30, 38, 14, 112, 45, 5, GuardForm.Rifle), // 85 GROM
            new WarriorPosture(18, 10, 7, 35, 30, 12, 94, 37, 6, GuardForm.Rifle), // 86 KSK
            new WarriorPosture(14, 8, 4, 31, 39, 22, 112, 45, 2, GuardForm.Dagger), // 87 MARCOS
            new WarriorPosture(17, 9, 5, 28, 38, 17, 115, 47, 3, GuardForm.Dagger), // 88 Para SF
            new WarriorPosture(18, 10, 6, 37, 26, 6, 92, 31, 9, GuardForm.Rifle), // 89 BOPE
            new WarriorPosture(14, 8, 4, 30, 32, 12, 109, 40, 6, GuardForm.Rifle), // 90 UDT/SEAL
            new WarriorPosture(13, 7, 3, 27, 33, 21, 112, 37, 5, GuardForm.Dagger), // 91 Special Forces Group
            new WarriorPosture(13, 7, 4, 28, 38, 24, 111, 44, 2, GuardForm.Dagger), // 92 NZSAS
            new WarriorPosture(16, 8, 6, 28, 36, 16, 116, 45, 4, GuardForm.Dagger), // 93 Kopassus
            new WarriorPosture(15, 8, 4, 32, 36, 19, 105, 42, 3, GuardForm.Dagger), // 94 COMSUBIN
            new WarriorPosture(15, 9, 6, 26, 42, 27, 102, 47, 0, GuardForm.Dagger), // 95 Jaegerkorpset
            new WarriorPosture(17, 9, 5, 36, 28, 8, 95, 35, 7, GuardForm.Rifle), // 96 FSK
            new WarriorPosture(14, 7, 3, 29, 34, 22, 108, 40, 6, GuardForm.Dagger), // 97 SOG
            new WarriorPosture(17, 9, 6, 34, 35, 12, 100, 41, 5, GuardForm.Rifle), // 98 Special Forces Brigade
            new WarriorPosture(18, 9, 6, 32, 36, 16, 112, 43, 4, GuardForm.Dagger), // 99 Snow Leopard
            new WarriorPosture(16, 9, 6, 30, 37, 14, 114, 44, 5, GuardForm.Rifle), // 100 Special Service Group
            new WarriorPosture(15, 8, 3, 29, 38, 23, 100, 41, 4, GuardForm.Shield), // 101 Nubian spearman
            new WarriorPosture(15, 7, 2, 26, 40, 35, 103, 42, -3, GuardForm.Pole), // 102 Onna-bugeisha
            new WarriorPosture(17, 8, 5, 33, 41, 20, 101, 43, 7, GuardForm.Shield), // 103 Cheyenne
            new WarriorPosture(16, 8, 5, 29, 37, 25, 109, 45, 5, GuardForm.Shield), // 104 Kiowa
            new WarriorPosture(14, 7, 2, 27, 36, 31, 111, 44, 0, GuardForm.Axe), // 105 Shawnee
            new WarriorPosture(16, 8, 3, 31, 36, 26, 102, 40, 6, GuardForm.Axe), // 106 Mohawk
            new WarriorPosture(16, 8, 3, 30, 37, 23, 106, 42, 2, GuardForm.Axe), // 107 Cherokee
            new WarriorPosture(18, 9, 4, 36, 32, 18, 96, 36, 6, GuardForm.Axe), // 108 Chickasaw
            new WarriorPosture(13, 6, 3, 26, 31, 29, 113, 41, -3, GuardForm.Dagger), // 109 Seminole
            new WarriorPosture(17, 8, 4, 34, 35, 18, 100, 38, 8, GuardForm.Shield), // 110 Blackfeet
            new WarriorPosture(16, 8, 4, 32, 35, 25, 105, 39, 5, GuardForm.Shield), // 111 Crow
            new WarriorPosture(13, 7, 2, 28, 33, 27, 108, 40, 1, GuardForm.Dagger), // 112 Pawnee
            new WarriorPosture(19, 9, 5, 35, 39, 21, 95, 40, 5, GuardForm.Axe), // 113 Osage
            new WarriorPosture(15, 7, 3, 28, 46, 30, 103, 47, 4, GuardForm.Shield)  // 114 Nez Perce
        };
    }
}
