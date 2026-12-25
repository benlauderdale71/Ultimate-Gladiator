using UnityEngine;

namespace Gladiators {
    // Anchors measured in the selector's original 352 px squares. They are
    // independent of the rig landmarks, which live in millimetres. Only use
    // local contrast from the illustration, never its light direction.
    internal static class PortraitFit {
        readonly struct Fit {
            internal readonly Vector4 pupils,lower,skin,kit;
            static Vector4 Sample(int rgb,float value){
                var c=((Color)new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255)).linear;
                return new Vector4(c.r,c.g,c.b,value);
            }
            internal Fit(int x,int y,int u,int v,int mx,int my,int lines,int style,int complexion,int textile){
                pupils=new Vector4(x,y,u,v);
                lower=new Vector4(mx,my,lines*.2f,style);
                skin=Sample(complexion,Mathf.Clamp01(((u-x)-16f)/13f));
                kit=Sample(textile,1);
            }
        }
        // Eye centres, lip line, facial crease strength, grooming, cheek
        // sample and clothing sample. Style 8 protects masks and helmets.
        static readonly Fit[] fits={
            new Fit(190, 96, 223, 97, 208, 131, 2, 8, 0x785C42, 0x463229), // 1 Spartan
            new Fit(206, 91, 233, 93, 223, 125, 3, 4, 0xB27761, 0x3A3436), // 2 Athenian Hoplite
            new Fit(180, 95, 211, 95, 197, 126, 2, 0, 0xA16C53, 0x682D27), // 3 Roman Legionary
            new Fit(211, 110, 240, 108, 227, 144, 3, 8, 0x6D4F36, 0x4E2F26), // 4 Roman Gladiator
            new Fit(169, 81, 200, 83, 189, 116, 3, 4, 0xBF876D, 0x433935), // 5 Persian Immortal
            new Fit(179, 84, 204, 85, 194, 111, 1, 0, 0x92543C, 0x442B24), // 6 Egyptian Medjay
            new Fit(187, 91, 214, 92, 205, 122, 2, 0, 0xBE836B, 0x552B2E), // 7 Macedonian Phalangite
            new Fit(187, 96, 215, 96, 202, 136, 4, 5, 0xAA6F55, 0x4A2F2F), // 8 Carthaginian Warrior
            new Fit(178, 78, 203, 78, 190, 106, 2, 4, 0xB7765D, 0x3E2A20), // 9 Celtic Warrior
            new Fit(202, 85, 225, 87, 216, 120, 3, 4, 0xC28269, 0x2A2C33), // 10 Assyrian Warrior
            new Fit(204, 70, 231, 71, 220, 104, 2, 2, 0xB77F64, 0x4C3830), // 11 Scythian Warrior
            new Fit(197, 79, 224, 79, 216, 114, 3, 4, 0xBD8068, 0x313338), // 12 Thracian Warrior
            new Fit(174, 76, 204, 75, 190, 110, 4, 4, 0x98614C, 0x43383C), // 13 Viking Berserker
            new Fit(178, 61, 209, 62, 197, 96, 5, 6, 0xAC7665, 0x514037), // 14 Crusader Knight
            new Fit(185, 59, 215, 59, 202, 94, 3, 4, 0xB07763, 0x523933), // 15 Knights Templar
            new Fit(188, 48, 219, 50, 206, 82, 2, 2, 0xC08972, 0x38373F), // 16 Teutonic Knight
            new Fit(160, 103, 188, 102, 175, 134, 2, 8, 0x7E5142, 0x343139), // 17 Samurai
            new Fit(193, 59, 220, 60, 207, 96, 1, 0, 0xB57C60, 0x252934), // 18 Ninja
            new Fit(198, 79, 226, 79, 211, 114, 2, 2, 0xB3785F, 0x46332A), // 19 Mongol Warrior
            new Fit(222, 69, 244, 70, 241, 105, 3, 4, 0xAE7866, 0x423732), // 20 Mamluk Warrior
            new Fit(176, 70, 209, 70, 198, 102, 3, 4, 0xC38C75, 0x36333B), // 21 Rajput Warrior
            new Fit(192, 93, 224, 90, 209, 128, 3, 4, 0xAD725B, 0x463135), // 22 Varangian Guard
            new Fit(177, 63, 210, 56, 200, 96, 3, 1, 0xA76B59, 0x3F2E27), // 23 Scottish Highlander
            new Fit(177, 74, 204, 76, 193, 103, 3, 4, 0xB98774, 0x382C25), // 24 English Billman
            new Fit(186, 110, 215, 109, 200, 145, 3, 2, 0xB47660, 0x3E2D2E), // 25 Chinese Imperial Guard
            new Fit(199, 98, 226, 97, 214, 130, 3, 3, 0xB4795D, 0x552922), // 26 Ottoman Janissary
            new Fit(220, 103, 249, 104, 238, 136, 2, 8, 0xA56B57, 0x543122), // 27 Aztec Jaguar Warrior
            new Fit(201, 105, 227, 105, 215, 135, 2, 8, 0xA76D58, 0x45291F), // 28 Aztec Eagle Warrior
            new Fit(201, 78, 231, 77, 223, 110, 3, 4, 0xA9725F, 0x52291F), // 29 Inca Warrior
            new Fit(202, 90, 233, 93, 219, 126, 1, 0, 0x91604F, 0x503A32), // 30 Maya Warrior
            new Fit(174, 58, 204, 59, 193, 92, 2, 0, 0xBA7F6A, 0x554135), // 31 Apache Warrior
            new Fit(203, 65, 232, 68, 220, 100, 2, 0, 0xB97C65, 0x472B21), // 32 Comanche Warrior
            new Fit(173, 57, 205, 57, 195, 90, 2, 0, 0xC8927C, 0x232839), // 33 Lakota Warrior
            new Fit(207, 68, 238, 70, 222, 104, 3, 7, 0xAC7963, 0x462F23), // 34 Maori Warrior
            new Fit(183, 91, 212, 92, 201, 123, 3, 1, 0xB27860, 0x5D3422), // 35 Hawaiian Koa Warrior
            new Fit(189, 73, 216, 74, 205, 108, 3, 4, 0xB27155, 0x4D3025), // 36 Zulu Warrior
            new Fit(177, 69, 202, 68, 190, 101, 2, 1, 0x854D38, 0x412521), // 37 Maasai Warrior
            new Fit(193, 99, 221, 102, 203, 137, 2, 0, 0xA1634D, 0x33262B), // 38 Dahomey Agojie
            new Fit(193, 70, 221, 70, 206, 107, 3, 4, 0xB97E6F, 0x4A3223), // 39 Spanish Conquistador
            new Fit(181, 81, 202, 84, 194, 108, 2, 2, 0xB4826C, 0x2C2B35), // 40 French Musketeer
            new Fit(190, 102, 209, 104, 199, 131, 3, 8, 0xA76A54, 0x47342E), // 41 Polish Winged Hussar
            new Fit(181, 64, 210, 68, 200, 100, 3, 2, 0xBA7E6C, 0x532D32), // 42 Swiss Guard
            new Fit(176, 59, 211, 57, 198, 95, 5, 6, 0x795347, 0x533D34), // 43 Caribbean Pirate
            new Fit(199, 71, 225, 69, 213, 101, 2, 0, 0xA97C6A, 0x51272C), // 44 Cossack
            new Fit(189, 67, 223, 70, 206, 107, 4, 5, 0xA56654, 0x6A6164), // 45 American Gunslinger
            new Fit(184, 62, 216, 65, 203, 96, 2, 0, 0xBA7F6C, 0x212738), // 46 American Revolutionary Soldier
            new Fit(184, 76, 215, 75, 205, 109, 3, 0, 0x9F685A, 0x7D2223), // 47 British Redcoat
            new Fit(167, 94, 197, 95, 185, 128, 3, 1, 0xA56B5C, 0x222433), // 48 Napoleonic Imperial Guard
            new Fit(162, 58, 190, 61, 175, 96, 5, 0, 0x956955, 0x5C3408), // 49 Shaolin Monk
            new Fit(167, 84, 193, 83, 177, 119, 2, 2, 0x98644A, 0x513124), // 50 Muay Thai Fighter
            new Fit(193, 79, 221, 77, 206, 109, 4, 0, 0x976E60, 0x2E2F3F), // 51 Sumo Wrestler
            new Fit(220, 75, 246, 76, 223, 111, 2, 1, 0x8C5A44, 0x8C7D73), // 52 Judo Master
            new Fit(160, 77, 192, 76, 175, 112, 4, 1, 0x94624A, 0x91837D), // 53 Karate Master
            new Fit(194, 77, 221, 77, 201, 115, 4, 5, 0x9B6653, 0x1E2231), // 54 Brazilian Jiu-Jitsu Fighter
            new Fit(186, 87, 210, 85, 197, 121, 2, 0, 0x67402F, 0x56382B), // 55 Capoeira Fighter
            new Fit(159, 67, 188, 63, 172, 104, 1, 0, 0xA5755D, 0x92847E), // 56 Taekwondo Master
            new Fit(198, 81, 225, 77, 206, 117, 2, 1, 0x976750, 0x4A2F20), // 57 Pankration Fighter
            new Fit(181, 70, 212, 67, 198, 106, 3, 4, 0x8B5B4C, 0x583828), // 58 Bare-Knuckle Boxer
            new Fit(185, 66, 212, 68, 198, 103, 1, 0, 0xA06F5D, 0x342722), // 59 Catch Wrestler
            new Fit(192, 83, 222, 83, 198, 125, 2, 1, 0x86563C, 0x411D1F), // 60 Lethwei Fighter
            new Fit(169, 68, 205, 68, 189, 106, 2, 0, 0x986555, 0x482A21), // 61 WWI Doughboy
            new Fit(219, 51, 238, 52, 232, 87, 3, 4, 0xB37664, 0x483627), // 62 British Tommy
            new Fit(168, 84, 205, 90, 182, 126, 2, 0, 0x8C5B4A, 0x413328), // 63 WWII Army Ranger
            new Fit(221, 67, 251, 76, 230, 110, 4, 0, 0x916053, 0x4B413B), // 64 WWII Marine Raider
            new Fit(162, 69, 199, 69, 180, 113, 2, 0, 0x966351, 0x483321), // 65 British Commando
            new Fit(174, 83, 207, 90, 183, 125, 2, 0, 0x9C6154, 0x3E372B), // 66 Soviet Red Army Soldier
            new Fit(124, 65, 141, 66, 129, 105, 1, 0, 0xC38B7E, 0x4C483F), // 67 German Fallschirmjager
            new Fit(195, 48, 221, 53, 220, 83, 3, 2, 0xC18870, 0x533813), // 68 Japanese Imperial Soldier
            new Fit(155, 73, 190, 62, 183, 102, 3, 4, 0xB98374, 0x42302D), // 69 French Resistance Fighter
            new Fit(177, 67, 215, 68, 202, 103, 3, 3, 0xB8775D, 0x4F3F32), // 70 Gurkha
            new Fit(158, 70, 196, 79, 167, 115, 2, 1, 0xBA8070, 0x34363A), // 71 Navy SEAL
            new Fit(173, 67, 207, 62, 201, 104, 3, 4, 0xB17865, 0x564234), // 72 Delta Force
            new Fit(198, 70, 228, 71, 220, 110, 5, 5, 0xB27C68, 0x4B3F35), // 73 Green Beret
            new Fit(179, 77, 211, 66, 206, 114, 3, 4, 0xA26E5A, 0x4F4639), // 74 Army Ranger
            new Fit(166, 84, 201, 83, 185, 124, 3, 1, 0xB17A64, 0x3E372C), // 75 Marine Raider
            new Fit(224, 93, 252, 93, 226, 128, 2, 0, 0x956656, 0x3F3930), // 76 Air Force Pararescue
            new Fit(104, 68, 129, 68, 114, 109, 3, 4, 0xA27565, 0x292A30), // 77 SAS
            new Fit(167, 81, 203, 87, 178, 126, 2, 0, 0xA87564, 0x343237), // 78 SBS
            new Fit(227, 77, 261, 88, 233, 126, 3, 1, 0xA0715C, 0x5B4438), // 79 Spetsnaz
            new Fit(194, 101, 224, 100, 204, 141, 2, 0, 0x8A5F4E, 0x2C2F3B), // 80 GIGN
            new Fit(194, 70, 228, 68, 224, 111, 4, 5, 0xBC8571, 0x463F43), // 81 GSG 9
            new Fit(166, 79, 207, 85, 182, 131, 4, 5, 0xB97E6B, 0x443C33), // 82 JTF 2
            new Fit(182, 106, 213, 120, 172, 152, 3, 4, 0x835143, 0x564334), // 83 SASR
            new Fit(113, 90, 137, 91, 126, 135, 3, 1, 0xAC7A68, 0x4D483E), // 84 Sayeret Matkal
            new Fit(184, 74, 215, 80, 206, 114, 3, 4, 0xAE7B69, 0x453B31), // 85 GROM
            new Fit(192, 80, 232, 85, 210, 124, 4, 5, 0xA16E5E, 0x373738), // 86 KSK
            new Fit(173, 64, 211, 69, 192, 100, 3, 3, 0xA87264, 0x3E3E46), // 87 MARCOS
            new Fit(190, 67, 224, 75, 201, 108, 3, 3, 0xBE9079, 0x574D3E), // 88 Para SF
            new Fit(180, 75, 205, 81, 181, 111, 2, 0, 0x966752, 0x3E312B), // 89 BOPE
            new Fit(193, 67, 223, 73, 213, 107, 2, 0, 0xB7856F, 0x4B3C33), // 90 UDT/SEAL
            new Fit(195, 91, 228, 95, 202, 133, 2, 0, 0xA16C55, 0x423A32), // 91 Special Forces Group
            new Fit(186, 62, 221, 65, 201, 103, 3, 4, 0xA67264, 0x625246), // 92 NZSAS
            new Fit(183, 56, 219, 65, 200, 99, 3, 2, 0xB9826D, 0x43413C), // 93 Kopassus
            new Fit(184, 64, 216, 68, 199, 105, 3, 1, 0xB07967, 0x1D222C), // 94 COMSUBIN
            new Fit(202, 69, 239, 75, 218, 113, 3, 1, 0xAF786B, 0x49433E), // 95 Jgerkorpset
            new Fit(210, 72, 244, 78, 232, 115, 2, 0, 0xA26D59, 0x666064), // 96 FSK
            new Fit(126, 77, 156, 77, 141, 116, 2, 1, 0xAC7562, 0x403C33), // 97 SOG
            new Fit(163, 78, 197, 78, 180, 112, 3, 0, 0x835446, 0x463328), // 98 Special Forces Brigade
            new Fit(179, 94, 209, 92, 192, 131, 2, 0, 0xA36E58, 0x232B3A), // 99 Snow Leopard Commando Unit
            new Fit(198, 56, 218, 56, 220, 89, 2, 1, 0xB58576, 0x5C4E3F), // 100 Special Service Group
            new Fit(179, 62, 207, 63, 199, 91, 2, 0, 0x9A6954, 0x46342C), // 101 Nubian Spearman
            new Fit(175, 85, 204, 85, 191, 119, 1, 0, 0xAD735B, 0x432929), // 102 Onna-bugeisha
            new Fit(189, 43, 213, 42, 206, 74, 2, 0, 0xAD775F, 0x524239), // 103 Cheyenne Warrior
            new Fit(172, 57, 196, 52, 186, 92, 2, 0, 0x8C5B47, 0x402C2E), // 104 Kiowa Warrior
            new Fit(182, 47, 209, 47, 201, 79, 4, 0, 0xB47C6C, 0x2F3845), // 105 Shawnee Warrior
            new Fit(175, 42, 201, 43, 193, 70, 2, 0, 0xAF7861, 0x412D27), // 106 Mohawk Warrior
            new Fit(179, 50, 203, 50, 194, 80, 5, 0, 0xAA7361, 0x4A3329), // 107 Cherokee Warrior
            new Fit(196, 56, 218, 55, 209, 84, 4, 0, 0xA16955, 0x463635), // 108 Chickasaw Warrior
            new Fit(193, 65, 214, 65, 205, 96, 4, 0, 0x9B6653, 0x2C2831), // 109 Seminole Warrior
            new Fit(188, 39, 213, 41, 201, 71, 4, 0, 0xAA7663, 0x3E2F2A), // 110 Blackfeet Warrior
            new Fit(212, 58, 232, 59, 227, 87, 3, 0, 0xB07C6A, 0x363031), // 111 Crow Warrior
            new Fit(189, 63, 212, 62, 204, 96, 4, 0, 0xA46A53, 0x252A35), // 112 Pawnee Warrior
            new Fit(183, 57, 208, 59, 195, 87, 5, 0, 0x996554, 0x492D25), // 113 Osage Warrior
            new Fit(193, 46, 216, 46, 207, 78, 2, 0, 0xB37C69, 0x54342A), // 114 Nez Perce Warrior
        };
        static readonly int marks=Shader.PropertyToID("_CourtMarks"),jaw=Shader.PropertyToID("_CourtJaw"),
            swatch=Shader.PropertyToID("_CourtSkin"),fabric=Shader.PropertyToID("_CourtCloth"),
            detail=Shader.PropertyToID("_CourtImage");
        internal static void Apply(Material m,int number){
            if(number<1||number>fits.Length)return;
            CastStudy.Apply(m,number);
            var f=fits[number-1];
            var tex=ArenaHud.LikenessSource;
            m.SetTexture(detail,tex);
            m.SetVector(marks,f.pupils);
            m.SetVector(jaw,f.lower);
            m.SetVector(swatch,f.skin);
            var kit=f.kit;kit.w=number;
            m.SetVector(fabric,kit);
        }
    }
}
