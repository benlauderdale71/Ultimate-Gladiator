using UnityEngine;

namespace Gladiators
{
    // Palette, height above the sole in millimetres and repeats around
    // the body, matched to the unposed suits. These are costume choices.
    // The integer index is the publication number, independent of donor rig.
    internal static class CostumeFinish
    {
        enum Border { Binding, Fret, Stud, Petal, Step, Braid, Lacing, Saddle, Cord, Training, Twill, Webbing }
        readonly struct Hem
        {
            internal readonly Vector4 dye, registration;
            internal Hem(Border border, int rgb, int height, int count)
            {
                var c=new Color32((byte)(rgb>>16),(byte)((rgb>>8)&255),(byte)(rgb&255),255);
                var tint=((Color)c).linear;
                dye=new Vector4(tint.r,tint.g,tint.b,(float)border);
                registration=new Vector4(.001f*height,count,.243f,1f);
            }
        }
        static readonly Hem[] stitch={
            default,
            new Hem(Border.Fret, 0xC69A58, 678, 27), // 1 Spartan
            new Hem(Border.Fret, 0xD1A769, 632, 31), // 2 Athenian Hoplite
            new Hem(Border.Stud, 0xBBA16B, 637, 30), // 3 Roman Legionary
            new Hem(Border.Stud, 0xD6A450, 648, 36), // 4 Roman Gladiator
            new Hem(Border.Petal, 0xC49650, 844, 23), // 5 Persian Immortal
            new Hem(Border.Step, 0xB17637, 392, 29), // 6 Egyptian Medjay
            new Hem(Border.Fret, 0xB9874A, 659, 26), // 7 Macedonian Phalangite
            new Hem(Border.Petal, 0xB78351, 674, 26), // 8 Carthaginian Warrior
            new Hem(Border.Braid, 0xC89C65, 647, 21), // 9 Celtic Warrior
            new Hem(Border.Step, 0xC69250, 686, 25), // 10 Assyrian Warrior
            new Hem(Border.Stud, 0xB1764B, 770, 28), // 11 Scythian Warrior
            new Hem(Border.Step, 0xCAA570, 694, 26), // 12 Thracian Warrior
            new Hem(Border.Braid, 0xB39B6C, 815, 22), // 13 Viking Berserker
            new Hem(Border.Stud, 0xAA9469, 758, 35), // 14 Crusader Knight
            new Hem(Border.Binding, 0x884B39, 674, 29), // 15 Knights Templar
            new Hem(Border.Binding, 0x49454A, 662, 34), // 16 Teutonic Knight
            new Hem(Border.Lacing, 0xC44B31, 762, 38), // 17 Samurai
            new Hem(Border.Binding, 0x414A59, 826, 28), // 18 Ninja
            new Hem(Border.Lacing, 0xAA7349, 735, 34), // 19 Mongol Warrior
            new Hem(Border.Petal, 0xB68730, 799, 25), // 20 Mamluk Warrior
            new Hem(Border.Petal, 0xC59141, 749, 30), // 21 Rajput Warrior
            new Hem(Border.Braid, 0xD3A157, 597, 24), // 22 Varangian Guard
            new Hem(Border.Binding, 0x7F8169, 661, 27), // 23 Scottish Highlander
            new Hem(Border.Stud, 0xA38B62, 721, 25), // 24 English Billman
            new Hem(Border.Lacing, 0xBD9048, 773, 32), // 25 Chinese Imperial Guard
            new Hem(Border.Petal, 0xC89341, 662, 23), // 26 Ottoman Janissary
            new Hem(Border.Step, 0xC68244, 784, 22), // 27 Aztec Jaguar Warrior
            new Hem(Border.Step, 0xC69E61, 695, 26), // 28 Aztec Eagle Warrior
            new Hem(Border.Step, 0xE8C077, 603, 20), // 29 Inca Warrior
            new Hem(Border.Step, 0x965335, 654, 24), // 30 Maya Warrior
            new Hem(Border.Binding, 0x785039, 814, 29), // 31 Apache Warrior
            new Hem(Border.Step, 0xC69059, 695, 27), // 32 Comanche Warrior
            new Hem(Border.Binding, 0xCF9366, 741, 38), // 33 Lakota Warrior
            new Hem(Border.Binding, 0xAF8B5B, 711, 22), // 34 Maori Warrior
            new Hem(Border.Binding, 0xA78560, 730, 24), // 35 Hawaiian Koa Warrior
            new Hem(Border.Binding, 0x8A6042, 803, 23), // 36 Zulu Warrior
            new Hem(Border.Binding, 0xB46B4F, 677, 28), // 37 Maasai Warrior
            new Hem(Border.Step, 0xC3894B, 806, 27), // 38 Dahomey Agojie
            new Hem(Border.Stud, 0xB68356, 718, 33), // 39 Spanish Conquistador
            new Hem(Border.Petal, 0xB08247, 704, 22), // 40 French Musketeer
            new Hem(Border.Stud, 0xD2AA6F, 740, 30), // 41 Polish Winged Hussar
            new Hem(Border.Binding, 0xB38034, 772, 25), // 42 Swiss Guard
            new Hem(Border.Binding, 0xB3936C, 845, 27), // 43 Caribbean Pirate
            new Hem(Border.Braid, 0xB0885B, 783, 28), // 44 Cossack
            new Hem(Border.Saddle, 0x94623A, 838, 24), // 45 American Gunslinger
            new Hem(Border.Cord, 0xD1AC68, 884, 30), // 46 American Revolutionary Soldier
            new Hem(Border.Cord, 0xD8C48E, 892, 24), // 47 British Redcoat
            new Hem(Border.Cord, 0xC1995B, 856, 28), // 48 Napoleonic Imperial Guard
            new Hem(Border.Binding, 0x59452C, 509, 29), // 49 Shaolin Monk
            new Hem(Border.Training, 0xE7C886, 653, 33), // 50 Muay Thai Fighter
            new Hem(Border.Training, 0xC9A861, 718, 36), // 51 Sumo Wrestler
            new Hem(Border.Training, 0xC7C0B4, 795, 34), // 52 Judo Master
            new Hem(Border.Training, 0xBCB4A9, 761, 30), // 53 Karate Master
            new Hem(Border.Training, 0x3C5C91, 782, 39), // 54 Brazilian Jiu-Jitsu Fighter
            new Hem(Border.Training, 0xDBB690, 846, 42), // 55 Capoeira Fighter
            new Hem(Border.Training, 0xD5D2CA, 752, 29), // 56 Taekwondo Master
            new Hem(Border.Binding, 0x8D6640, 641, 31), // 57 Pankration Fighter
            new Hem(Border.Training, 0x685B4C, 806, 28), // 58 Bare-Knuckle Boxer
            new Hem(Border.Training, 0xE4C8AB, 659, 36), // 59 Catch Wrestler
            new Hem(Border.Training, 0xD4A572, 663, 30), // 60 Lethwei Fighter
            new Hem(Border.Twill, 0x6B5A43, 788, 31), // 61 WWI Doughboy
            new Hem(Border.Twill, 0x8A805D, 793, 38), // 62 British Tommy
            new Hem(Border.Twill, 0x727650, 795, 32), // 63 WWII Army Ranger
            new Hem(Border.Twill, 0x5E674E, 785, 34), // 64 WWII Marine Raider
            new Hem(Border.Twill, 0x837459, 753, 36), // 65 British Commando
            new Hem(Border.Twill, 0x6C7555, 767, 39), // 66 Soviet Red Army Soldier
            new Hem(Border.Twill, 0x65705E, 746, 30), // 67 German Fallschirmjager
            new Hem(Border.Twill, 0xA28148, 766, 35), // 68 Japanese Imperial Soldier
            new Hem(Border.Twill, 0x604C3D, 804, 38), // 69 French Resistance Fighter
            new Hem(Border.Twill, 0x917959, 778, 33), // 70 Gurkha
            new Hem(Border.Webbing, 0x485852, 998, 29), // 71 Navy SEAL
            new Hem(Border.Webbing, 0x8F734D, 1036, 27), // 72 Delta Force
            new Hem(Border.Webbing, 0x4F563D, 1014, 28), // 73 Green Beret
            new Hem(Border.Webbing, 0x5E6045, 1023, 30), // 74 Army Ranger
            new Hem(Border.Webbing, 0x745F47, 1030, 26), // 75 Marine Raider
            new Hem(Border.Webbing, 0x89734D, 1017, 27), // 76 Air Force Pararescue
            new Hem(Border.Webbing, 0x393E44, 988, 32), // 77 SAS
            new Hem(Border.Webbing, 0x404840, 999, 29), // 78 SBS
            new Hem(Border.Webbing, 0x5F624B, 1027, 27), // 79 Spetsnaz
            new Hem(Border.Webbing, 0x313845, 1001, 33), // 80 GIGN
            new Hem(Border.Webbing, 0x293544, 1017, 30), // 81 GSG 9
            new Hem(Border.Webbing, 0x45493E, 1028, 29), // 82 JTF 2
            new Hem(Border.Webbing, 0xB09C7D, 1030, 28), // 83 SASR
            new Hem(Border.Webbing, 0x535C45, 999, 27), // 84 Sayeret Matkal
            new Hem(Border.Webbing, 0x666252, 1018, 29), // 85 GROM
            new Hem(Border.Webbing, 0x4D5643, 1047, 30), // 86 KSK
            new Hem(Border.Webbing, 0x47545B, 1011, 31), // 87 MARCOS
            new Hem(Border.Webbing, 0x75654F, 1019, 28), // 88 Para SF
            new Hem(Border.Webbing, 0x2A303B, 1021, 30), // 89 BOPE
            new Hem(Border.Training, 0x596374, 854, 39), // 90 UDT/SEAL
            new Hem(Border.Webbing, 0x647063, 1041, 32), // 91 Special Forces Group
            new Hem(Border.Webbing, 0x6F6756, 1032, 31), // 92 NZSAS
            new Hem(Border.Webbing, 0x585E43, 1010, 29), // 93 Kopassus
            new Hem(Border.Webbing, 0x323B4B, 986, 27), // 94 COMSUBIN
            new Hem(Border.Webbing, 0x65705E, 1015, 26), // 95 Jaegerkorpset
            new Hem(Border.Webbing, 0xB4BCBD, 1038, 28), // 96 FSK
            new Hem(Border.Webbing, 0x4F5A47, 1011, 29), // 97 SOG
            new Hem(Border.Webbing, 0x846E48, 1045, 31), // 98 Special Forces Brigade
            new Hem(Border.Training, 0x515865, 830, 41), // 99 Snow Leopard Commando Unit
            new Hem(Border.Webbing, 0x876E4B, 1017, 30), // 100 Special Service Group
            new Hem(Border.Step, 0xB0834E, 761, 28), // 101 Nubian Spearman
            new Hem(Border.Lacing, 0xBCA471, 776, 36), // 102 Onna-bugeisha
            new Hem(Border.Saddle, 0xAB7444, 703, 28), // 103 Cheyenne Warrior
            new Hem(Border.Binding, 0xA48463, 756, 29), // 104 Kiowa Warrior
            new Hem(Border.Binding, 0x8E5E42, 787, 31), // 105 Shawnee Warrior
            new Hem(Border.Binding, 0x95523F, 765, 27), // 106 Mohawk Warrior
            new Hem(Border.Binding, 0x896846, 741, 26), // 107 Cherokee Warrior
            new Hem(Border.Binding, 0x8A6541, 765, 31), // 108 Chickasaw Warrior
            new Hem(Border.Binding, 0x805D43, 752, 29), // 109 Seminole Warrior
            new Hem(Border.Saddle, 0xC29967, 691, 30), // 110 Blackfeet Warrior
            new Hem(Border.Saddle, 0xB0885B, 672, 33), // 111 Crow Warrior
            new Hem(Border.Binding, 0xA68651, 745, 29), // 112 Pawnee Warrior
            new Hem(Border.Saddle, 0xAB7D48, 685, 33), // 113 Osage Warrior
            new Hem(Border.Saddle, 0xBD8B5B, 710, 29), // 114 Nez Perce Warrior
        };
        static readonly int trimId=Shader.PropertyToID("_TrimDye");
        static readonly int fitId=Shader.PropertyToID("_TrimFit");
        internal static void Bind(Material surface,int number){
            if(!surface||number<=0||number>=stitch.Length)return;
            PortraitFit.Apply(surface,number);
            surface.SetVector(trimId,stitch[number].dye);
            var fit=stitch[number].registration;
            // Match the wider waist turn on the heavyweight's indigo wrap.
            if(number==51)fit.z=.391f;
            surface.SetVector(fitId,fit);
        }
    }
}
