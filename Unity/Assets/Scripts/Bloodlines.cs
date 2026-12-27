using System;
using System.IO;
using UnityEngine;

namespace Gladiators
{
    // Publication numbers are permanent. Slots 0..19 keep the saved game's original
    // identities. A third key selects the body, motion tracks and equipment sockets.
    [Serializable] internal sealed class Lineage
    {
        public int number,rig,strength,agility,skill,armor;
        // Baked shape of the approved asset. A balance change or a new
        // equipment rating must never lengthen limbs or rescale sockets.
        public float heightScale,buildScale;
        public string name,origin,label,trait,cloth,sash,special,tip,arenaNote;
        public string[] strikes;
        public bool bespoke;
        // Cycle in seconds, hip offsets in mm, yaw and both arm biases in degrees.
        public float[] guard;
    }

    [Serializable] internal sealed class Bloodlines
    {
        public Lineage[] entries;
        [NonSerialized] public int[] slots;
        internal static readonly string[] Pages={"ANCIENT","MEDIEVAL","TRADITIONS","EARLY MODERN","MARTIAL ARTS","WORLD WARS","MODERN I","MODERN II","BONUS","NATIONS"};
        internal static readonly int[] Start={0,12,26,35,45,57,67,82,97,99,114};
        // Reunite Apache, Comanche and Lakota with the twelve new entries.
        // This permutation affects browsing only. Saved IDs, asset keys and
        // deterministic matchup seeds retain their publication numbers.
        internal static int Position(int n)=>n<31||n>102?n-1:n<=33?n+68:n-4;
        internal static int Publication(int i)=>i<30||i>=102?i+1:i>=99?i-68:i+4;
        public static int Page(int number){
            int p=Position(number);
            for(int i=0;i<Pages.Length;i++)if(p<Start[i+1])return i;
            throw new ArgumentOutOfRangeException(nameof(number));
        }
        public static Bloodlines Load(Roster roster){
            var book=JsonUtility.FromJson<Bloodlines>(Resources.Load<TextAsset>("Bloodlines").text);
            if(roster.fighters.Length!=20 || book.entries.Length!=Start[Pages.Length])
                throw new InvalidDataException("Base rigs or historical index missing");
            int size=book.entries.Length,next=roster.fighters.Length;
            book.slots=new int[size];
            var result=new Fighter[size];
            for(int i=0;i<size;i++){
                var e=book.entries[i];
                if(e.number!=i+1||e.rig<0||e.rig>=20||string.IsNullOrEmpty(e.origin))
                    throw new InvalidDataException("Incorrect historical slot "+(i+1));
                var original=roster.fighters[e.rig];
                bool variant=!string.IsNullOrEmpty(e.label);
                int slot=variant?next++:e.rig;
                if(slot>=size||result[slot]!=null||original.id!=e.rig)throw new InvalidDataException("Duplicate slot "+slot);
                // Deep copy attacks, routes and CPU settings. A shared template must
                // never let a later fighter change the stats of a previous one.
                var f=variant?JsonUtility.FromJson<Fighter>(JsonUtility.ToJson(original)):original;
                f.id=slot; f.number=e.number; f.model=e.rig;
                if(variant)Equip(f,e);
                f.styleTip="A   "+CombatBook.Get(f,0).name+"     /     S   "+CombatBook.Get(f,1).name+
                    "\nD   "+CombatBook.Get(f,2).name+"     /     F   "+CombatBook.Get(f,3).name;
                f.tip="E   "+f.distance.name+"     /     Q   "+f.specialName+"  (full meter)";
                book.slots[i]=slot;result[slot]=f;
            }
            if(next!=size||Array.IndexOf(result,null)>=0)throw new InvalidDataException("Incomplete roster");
            roster.fighters=result;
            return book;
        }
        static int Coverage(int original,float scale)=>Mathf.Clamp(Mathf.RoundToInt(original*scale),0,99);
        static void Equip(Fighter f,Lineage e){
            if(e.strength<1||e.agility<1||e.skill<1||e.armor<1||e.tip.Length<45)
                throw new InvalidDataException("Missing combat design "+e.number);
            if(e.guard==null||e.guard.Length!=6||e.guard[0]<2||e.guard[0]>8)
                throw new InvalidDataException("Missing stance "+e.number);
            f.guardPose=e.guard;f.bespoke=e.bespoke;
            f.title=e.label;f.trait=e.trait;
            f.specialName=e.special.ToUpperInvariant();
            f.cloth=e.cloth; f.sash=e.sash;
            f.unarmed=e.strikes!=null&&e.strikes.Length==4;
            var s=f.stats;
            float ratio=(float)e.armor/Math.Max(1,s.armor);
            s.head=Coverage(s.head,ratio);s.torso=Coverage(s.torso,ratio);s.legs=Coverage(s.legs,ratio);
            s.strength=e.strength;s.skill=e.skill;s.agility=e.agility;s.armor=e.armor;
            bool heavy=f.trait=="brace",rush=f.trait=="rush",wall=f.trait=="wall",counter=f.trait=="parry";
            bool reach=f.trait=="reach",flow=f.trait=="flow",escape=f.trait=="exit",leap=f.trait=="leap";
            f.style=heavy?"Braced entry":rush?"Drive forward":wall?"Hold ground":counter?"Late counter":
                reach?"Outer range":flow?"Change tempo":escape?"Break contact":"Air entry";
            if(!(e.heightScale>=.8f&&e.heightScale<=1.25f&&e.buildScale>=.7f&&e.buildScale<=1.4f))
                throw new InvalidDataException("Missing fitted body scales "+e.number);
            f.stature=e.heightScale;
            f.build=e.buildScale;
            f.speed=3.55f+s.agility*.023f-s.armor*.004f+(rush?.2f:0);
            f.dashSpeed=10.2f+s.agility*.052f+(rush?1.25f:0);
            f.accel=.65f+s.agility*.0074f+(flow?.14f:0);
            f.jump=10.9f+s.agility*.045f+(leap?1.3f:0);
            f.endurance=.72f+s.strength*.0031f+(wall?.17f:heavy?.11f:0);
            f.back=escape?1.08f:counter?.97f:wall?.72f:.82f;
            f.approach=rush?6:reach?2:4;
            var d=f.normals.d;
            if(e.number==24||e.number==42){
                f.distance.name="Javelin";
                f.prop=e.number==24?"Bill":"Halberd";f.moves[2]=f.prop;d.type="cut";
            }
            if(e.number==29){f.prop=f.moves[2]="Mace";d.type="blunt";}
            if(e.number==35)f.prop=f.moves[2]="Long staff";
            if(e.number>=61&&e.number<=70&&e.rig==2){f.distance.name="Rifle";s.material="Field uniform";}
            // An animation donor supplies contact timing. Keep the weapon, dress
            // and effective reach with the individual fighter.
            void Sidearm(string name,int reachUnits,string material,string secondary=null){
                f.prop=f.moves[2]=name;
                d.range=reachUnits;f.special.reach=reachUnits+11;
                s.material=material;
                if(secondary!=null)f.distance.name=secondary;
            }
            switch(e.number){
                case 4:s.material="Helmet and arm guard";f.distance.name="Arena javelin";break;
                case 7:s.material="Cuirass and helmet";break;
                case 11:Sidearm("Akinakes",169,"Scale armor","Javelin");break;
                case 12:Sidearm("Short sword",171,"Cloak and shield","Javelin");break;
                case 15:s.material="Mail and surcoat";break;
                case 16:s.material="Mail and plate";break;
                case 18:s.material="Travel clothes";break;
                case 24:s.material="Padded jack";break;
                case 30:s.material="Padded cotton";break;
                case 31:case 33:s.material="Hide and cloth";break;
                case 32:case 37:f.distance.name="Throwing spear";break;
                case 35:s.material="Woven cloth";break;
                case 39:Sidearm("Side sword",201,"Steel and padding");break;
                case 41:Sidearm("Hussar saber",196,"Half armor");break;
                case 42:s.material="Steel breastplate";break;
                case 43:Sidearm("Cutlass",176,"Linen and wool");break;
                case 45:Sidearm("Bowie knife",158,"Work clothes","Revolver");break;
                case 46:Sidearm("Hanger",184,"Continental coat","Flint pistol");break;
                case 47:Sidearm("Hanger",187,"Wool coat","Flint pistol");break;
                case 48:Sidearm("Briquet",182,"Guard coat","Flint pistol");break;
                case 65:Sidearm("Dagger",161,"Battledress");d.type="pierce";break;
                case 69:Sidearm("Utility knife",153,"Civilian coat","Service pistol");break;
                case 103:Sidearm("Lance",202,"Hide shield","Cast spear");d.type="pierce";break;
                case 104:Sidearm("Short lance",174,"Hide shield","Cast spear");d.type="pierce";break;
                case 105:Sidearm("Tomahawk",165,"Linen and wool","Thrown hatchet");d.type="cut";f.distance.kind="axe";f.distance.type="cut";break;
                case 106:Sidearm("Ball club",179,"Linen and wool","Thrown hatchet");d.type="blunt";f.distance.kind="axe";f.distance.type="cut";break;
                case 107:Sidearm("Trade axe",169,"Hunting frock","Flint pistol");d.type="cut";break;
                case 108:Sidearm("Wood club",183,"Shirt and hide","Thrown hatchet");d.type="blunt";f.distance.kind="axe";f.distance.type="cut";break;
                case 109:Sidearm("Belt knife",150,"Cotton layers","Flint pistol");d.type="pierce";break;
                case 110:Sidearm("Short lance",180,"Hide shield","Cast spear");d.type="pierce";break;
                case 111:Sidearm("Trade axe",171,"Hide shield","Thrown hatchet");d.type="cut";f.distance.kind="axe";f.distance.type="cut";break;
                case 112:Sidearm("Belt knife",154,"Wool coat","Revolver");d.type="pierce";break;
                case 113:Sidearm("War club",192,"Cloth and hide","Thrown hatchet");d.type="blunt";f.distance.kind="axe";f.distance.type="cut";break;
                case 114:Sidearm("Lance",209,"Hide shield","Cast spear");d.type="pierce";break;
                case 70:Sidearm("Kukri",169,"Field uniform");break;
            }
            if(f.unarmed){
                f.prop="Unarmed";s.material="Training kit";s.head=0;s.torso=e.armor;s.legs=e.armor/2;
                f.moves=new[]{e.strikes[0],e.strikes[1],e.strikes[2]};
                f.normals.a.range=135;f.normals.s.range=e.rig==7?166:142;
                d.range=reach?171:151;d.type="blunt";
                var step=f.distance;step.kind="entry";step.name=e.strikes[3];step.range=155;
                step.damage=10;step.type="blunt";step.pose=4;step.hit=12;step.recovery=19;
                step.push=42;step.stun=16;step.cooldown=92;step.speed=0;step.arc=0;
                f.special.reach=163;f.special.close=15;
                if(e.number==51){step.push=94;f.special.knock=123;}
                if(e.number==52||e.number==54||e.number==59){f.special.lift=5;step.stun=22;}
            }
            d.range+=reach?8:rush?-3:0;
            d.damage=Mathf.Clamp(10+Mathf.RoundToInt((s.strength-70)/7f)+(heavy?1:0),9,16);
            d.push+=heavy?10:wall?6:0;
            f.normals.a.damage=flow?6:5;f.normals.s.damage=rush?8:7;
            f.special.knock+=heavy?16:flow?-10:0;
            // Preserve the baked contact frames. Vary recovery, approach and effective
            // distance without displacing contact from the weapon's authored arc.
            var routes=new[]{"asd","sda","dad","asa","saa","das","ads","ssd","dsa","sad"};
            int first=(e.agility+e.number)%routes.Length;
            int second=(first+1+e.skill%8)%routes.Length;
            for(int i=0;i<2;i++){
                var c=f.combos[i];c.keys=routes[i==0?first:second];
                c.name=(e.special.Split(' ')[0]+(i==0?" OPENING":" RETURN")).ToUpperInvariant();
                c.damage=12+(s.skill-78)/6+i;c.push+=rush?7:0;
            }
            var ai=f.cpu;
            ai.space=Mathf.Clamp(d.range-(reach?24:rush?48:36),119,202);
            ai.delay=Mathf.Clamp(19-s.skill/9+(heavy?2:counter?-1:0),7,14);
            ai.guard=wall?.32f:counter?.29f:rush?.115f:.19f;
            ai.rush=rush?.72f:leap?.63f:escape?.36f:.47f;
            ai.attack=Mathf.Clamp(.50f+s.skill*.0038f+(flow?.06f:0),.69f,.96f);
        }
    }

    public sealed partial class BattleArena
    {
        Bloodlines book;
        [Serializable] sealed class Assessments {public Chronicle[] profiles;}
        Assessments assessments;
        internal int sheet;
        internal int GridSlot(int index)=>book.slots[Bloodlines.Publication(index)-1];
        internal string Homeland(Fighter f)=>book.entries[f.number-1].origin;
        internal int PageSize=>Bloodlines.Start[sheet+1]-Bloodlines.Start[sheet];
        internal int At(int position)=>book.slots[Bloodlines.Publication(Bloodlines.Start[sheet]+position)-1];
        internal int Relative(int id,int direction){
            int n=roster.fighters.Length;
            return book.slots[Bloodlines.Publication((Bloodlines.Position(roster.fighters[id].number)+direction+n)%n)-1];
        }
        internal void Turn(int change){sheet=(sheet+change+Bloodlines.Pages.Length)%Bloodlines.Pages.Length;}
        Chronicle ReadAccount(int id){
            var f=roster.fighters[id];
            if(id>=20)return FieldAccount(f,book.entries[f.number-1]);
            string path=id==0?"SpartanProfile":"Histories/"+id.ToString("D2");
            var file=Resources.Load<TextAsset>(path);
            if(!file)throw new InvalidDataException("Missing fighter profile "+path);
            var story=JsonUtility.FromJson<Chronicle>(file.text);
            if(assessments==null)assessments=JsonUtility.FromJson<Assessments>(Resources.Load<TextAsset>("CombatProfiles").text);
            var extra=assessments.profiles[id];
            if(story.chapters.Length!=19||extra.title!=f.title||extra.id!=id||extra.chapters.Length!=5)
                throw new InvalidDataException("Profile mismatch "+id);
            var arenaPage=story.chapters[18];Array.Resize(ref story.chapters,24);
            // Preserve the historical introduction. The resource's original
            // controls describe the archived three-button choreography.
            string intro=id==0?
                "Let the opponent come to the shield. Compare a check at close quarters with a spear thrust at longer range. In the Armory, turn the fighter sideways to compare the reach and the protection of the shield.":
                arenaPage.body.Split('\n')[0].TrimEnd();
            string links=StrokeBuffer.Label(5)+"     "+CombatBook.Get(f,5).name+"\n"+
                StrokeBuffer.Label(21)+"     "+CombatBook.Get(f,21).name;
            arenaPage.body=intro+"\n\n"+f.styleTip+"\n"+f.tip+"\n\n"+links+
                "\n\nIn means toward the rival. Out means away. Press L at selection or F1 during a bout to see all 56 techniques.";
            if(id==0)arenaPage.notes="The moves, timing and damage are interpretations for the game. Earlier chapters identify the historical sources.";
            Array.Copy(extra.chapters,0,story.chapters,18,5);story.chapters[23]=arenaPage;
            return story;
        }
        static Chronicle PreviewAccount(Fighter f,Lineage e){
            string group=Bloodlines.Pages[Bloodlines.Page(e.number)];
            string label=e.name;
            string action=f.unarmed?"Close entry":f.distance.kind=="bullet"?"Sidearm or rifle":"Thrown weapon";
            string header="Arcade preview     /     "+group+"     /     "+e.origin;
            var a=f.stats;
            string Strike(int slot){
                var m=CombatBook.Get(f,slot);
                return StrokeBuffer.Label(slot)+"     "+m.name+"     /     "+m.hit+" frames";
            }
            string tip=e.number==95?e.tip.Replace("reach bonus on D","reach of S"):e.tip;
            return new Chronicle{id=f.id,title=f.title,period=e.origin.ToUpperInvariant()+"     /     "+group,
                chapters=new[]{
                    new Chapter{title="Fighting style",section=header,
                        body=label+"   /   "+f.style+"\n\n"+tip+"\n\n"+(f.unarmed?"E closes the gap without a projectile.":"S uses the "+f.prop.ToLowerInvariant()+". E uses the "+f.distance.name.ToLowerInvariant()+".")+
                            "\n\nUse A and S for upper-body attacks. Use D and F for lower-body attacks. Open the move guide with L at selection or F1 during a bout.",
                        notes="These weapons and timings describe the arena loadout."},
                    new Chapter{title="Moves and timing",section="Training     /     First contact in game frames",
                        body=Strike(0)+"\n"+Strike(1)+"\n"+Strike(2)+"\n"+Strike(3)+"\nE     "+f.distance.name+"     /     "+f.distance.hit+" frames\nQ     "+f.specialName+"     /     "+f.special.beats.Length+" beats\n\n"+Strike(5)+"\n"+Strike(21)+"\n\nIn means toward the rival. Out means away.",
                        notes=action+" on E. The game advances at 60 steps per second. Q uses a full meter."},
                    new Chapter{title="Combat ratings",section="Arcade rules     /     "+label,
                        body="Strength     "+a.strength+"\nAgility     "+a.agility+"\nSkill     "+a.skill+"\nArmor     "+a.armor+"\n\n"+a.material+"\nCoverage     /     Head "+a.head+"     /     Body "+a.torso+"     /     Legs "+a.legs,
                        notes="These values balance the arcade match. They do not rate a culture, military unit or historical individual."}
                }};
        }
    }
}
