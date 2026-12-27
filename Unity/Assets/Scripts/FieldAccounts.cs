using System;
using System.IO;
using UnityEngine;
namespace Gladiators {
    public sealed partial class BattleArena {
        [Serializable] sealed class Record {
            public int number=0;
            public string[] headings=null,details=null;
            public string period="",origin="",practice="",tactics="",limits="",source="",judgment="",reading="",additional="";
        }
        [Serializable] sealed class RecordSet {public Record[] entries=null;}
        Record[] records;
        Record Lookup(Fighter f){
            if(records==null){
                var rows=JsonUtility.FromJson<RecordSet>(Resources.Load<TextAsset>("FieldRecords").text).entries;
                if(rows.Length!=book.entries.Length-20)throw new InvalidDataException("Incomplete field histories");
                records=new Record[book.entries.Length+1];
                foreach(var row in rows){
                    if(row.number<1||row.number>=records.Length||records[row.number]!=null||
                        book.slots[row.number-1]<20||string.IsNullOrWhiteSpace(row.judgment)||!row.reading.StartsWith("https://",StringComparison.Ordinal))
                        throw new InvalidDataException("Profile index "+row.number);
                    records[row.number]=row;
                }
            }
            return records[f.number]??throw new InvalidDataException("Missing history "+f.title);
        }
        static string Strategy(string key){
            switch(key){
                case "wall":return "Hold ground and make the rival commit first. A long guard absorbs the opening exchange but repeated pressure can break it. Watch for a pause before answering.";
                case "brace":return "Set the feet before spending a heavy attack. A missed commitment costs time. If the opponent moves away, recover balance and shorten the next entry.";
                case "rush":return "Close early and use the first contact to keep the rival busy. A retreating opponent can draw that first advance short. Save enough space to recover.";
                case "parry":return "Watch the start of a committed move and answer during recovery. A rival who varies the interval between attacks can tempt an early response.";
                case "reach":return "Keep the opponent at the outer edge of contact. When the gap collapses, a shorter interruption buys room to reestablish distance.";
                case "flow":return "Vary the interval between contacts. A short opening can disguise the longer return. Repetition makes that change of rhythm easier to anticipate.";
                case "exit":return "Leave space after contact and observe the pursuit. A second entry works best against a rival still moving. The arena edge removes the escape route.";
                default:return "Use the change in elevation to disturb the opponent’s timing. The landing is predictable once the move begins, so avoid repeating it at a fixed interval.";
            }
        }
        Chronicle FieldAccount(Fighter f,Lineage e){
            var r=Lookup(f);
            var story=PreviewAccount(f,e);
            var controls=story.chapters;
            string region=r.period.StartsWith(e.origin+",",StringComparison.OrdinalIgnoreCase)
                ?r.period:e.origin+"     /     "+r.period;
            story.period=r.period;
            story.reference=r.reading;
            story.additional=r.additional;
            string evidence="Group history. Individual tactics are reconstructed.   /   "+r.source;
            Chapter History(string title,string body)=>new Chapter{title=title,body=body,section=region,notes=evidence};
            var a=f.cpu;
            var light=CombatBook.Get(f,0);
            var heavy=CombatBook.Get(f,1);
            int msec=Mathf.RoundToInt(a.delay*1000f/60);
            int reserve=Mathf.RoundToInt(f.endurance*100);
            controls[0].notes=string.IsNullOrEmpty(e.arenaNote)?
                "The arcade interpretation combines historical inspiration with the moves available in this build.":e.arenaNote;
            controls[0].section="Arena interpretation     /     "+e.origin;
            story.chapters=new[]{
                History("People and period",r.origin),
                History("Training and kit",r.practice),
                History("Fighting tradition",r.tactics),
                History("Limits and reversals",r.limits),
                new Chapter{title="Awareness and experience",section="Interpretation     /     "+r.period,
                    body=r.judgment+"\n\nIn this game, compare "+light.name+" ("+light.hit+" frames, reach "+light.range+") with "+heavy.name+" ("+heavy.hit+" frames, reach "+heavy.range+"). "+
                        (light.range>heavy.range?"Use the lighter attack to measure distance before closing.":heavy.range>light.range?"Test the longer attack from just outside the shorter move's reach.":"With equal reach, compare the recovery time after a miss."),notes="An inference from the role and setting. Experience, mental state and stamina varied between individuals. The source provides historical context."},
                controls[0],
                new Chapter{title="Decisions under pressure",section="Simulation     /     Attention and timing",
                    body=Strategy(f.trait)+"\n\nThe arcade fighter's base decision interval is "+a.delay+" game steps, about "+msec+" milliseconds. The simulation also weighs distance, target coverage and recent attacks. "+heavy.name+" on S reaches "+heavy.range+" units. It takes "+heavy.hit+" frames to make contact.",
                    notes="This describes programmed behavior. No historical source establishes a common mental state or reaction time for the group."},
                new Chapter{title="Effort and recovery",section="Simulation     /     Guard endurance",
                    body="Guard endurance     "+reserve+"% of baseline\n\nIncoming pressure is divided by "+f.endurance.ToString("F2")+" before rounding. A load of 20 would cost roughly "+Mathf.RoundToInt(20/f.endurance)+" points of guard at close range. Armor and remaining health are separate.\n\n"+heavy.name+" carries "+heavy.recovery+" recovery frames. "+light.name+" carries "+light.recovery+". A longer recovery leaves the rival more time to move after a miss.",
                    notes="Guard is a game resource. A person’s aerobic endurance, combat experience and fatigue cannot be reconstructed from a unit name."},
                controls[1],controls[2]
            };
            if(r.details!=null&&r.details.Length>0){
                if(r.headings==null||r.headings.Length!=8||r.details.Length!=8)throw new InvalidDataException("History sections "+r.number);
                var basic=story.chapters;
                story.chapters=new Chapter[18];
                Array.Copy(basic,story.chapters,4);
                for(int i=0;i<8;i++){
                    var page=History(r.headings[i],r.details[i]);
                    if(i>=6){page.section="Interpretation     /     "+e.name;page.notes="A reading of the historical conditions for this fictional fighter. No standardized reaction times or endurance scores survive.";}
                    story.chapters[4+i]=page;
                }
                Array.Copy(basic,4,story.chapters,12,6);
            }
            return story;
        }
    }
}
