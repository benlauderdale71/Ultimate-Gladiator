using System;
using System.IO;
using System.Web.Script.Serialization;
using Gladiators;
class Compare {
 static void Main() {
   Fighter[] f=new JavaScriptSerializer().Deserialize<Roster>(File.ReadAllText("../../../Unity/Assets/Resources/Roster.json")).fighters;
   int count=0, errors=0, guards=0, extended=0, misses=0, contacts=0, ranged=0, blocks=0, finishers=0;
   var seen=new System.Collections.Generic.HashSet<string>();
   foreach(string test in File.ReadLines("reference.txt")){
     var args=test.Split(' '); var seq=args[2];
     bool guard=args[3]=="guard";
     if(guard) guards++;
     bool far=args[9]=="extended";
     if(far)extended++;
     if(!seen.Add(string.Join(" ",args,0,4)+" "+args[9]))throw new InvalidDataException("Duplicate scenario "+test);
     Duel d=new Duel(f[int.Parse(args[0])],f[int.Parse(args[1])]);
     d.left.x=far?(seq=="e"?-371f:-100.5f)/110f:seq=="e"?-2.3f:-.55f; d.right.x=-d.left.x;
     if(seq=="f")d.left.energy=100;
     d.OnContact+=delegate(Duel.ContactReport h){
       contacts++;
       if(h.ranged)ranged++;
       if(h.blocked)blocks++;
       if(h.finisher)finishers++;
       Fighter source=d.left.fighter;
       if(h.source!=d.left || h.target!=d.right || h.chain<1 || h.chain>seq.Length ||
          h.special!=(h.key=='f') || h.ranged!=(h.key=='e'||source.ranged&&(h.special||h.key=='d')) ||
          h.armored || (h.parried&&!h.blocked) || (h.zone!="TORSO"&&h.zone!="HEAD"&&h.zone!="LEGS"))
         throw new InvalidDataException("Bad reaction metadata "+test);
       if(h.special && (h.pose!=source.special.poses[h.beat] || h.finisher!=(h.beat==source.special.beats.Length-1)))
         throw new InvalidDataException("Incorrect special contact "+test);
       if(!h.special && h.finisher && (seq.Length!=h.chain || h.key!=seq[seq.Length-1]))
         throw new InvalidDataException("Incorrect finisher contact "+test);
     };
     for(int i=0;i<60;i++){
       char k=i<seq.Length?seq[i]:' ';
       // The comparison fixture was recorded using the browser's original layout.
       d.Step(new InputFrame{authoredReplay=true,a=k=='a',s=k=='s',d=k=='d',e=k=='e',f=k=='f'},new InputFrame{guard=guard});
     }
     if(far&&!guard&&d.right.hp==100)misses++;
     var result=string.Join(" ",args[0],args[1],seq,args[3],d.right.hp,d.right.armor,d.left.energy,d.right.energy,(int)Math.Floor(d.right.guard+.5f),args[9]);
     if(result!=test) {errors++; if(errors<15)Console.WriteLine("MISMATCH "+test+" vs "+result);}
     count++;
   }
   Console.WriteLine("Scenarios="+count+" guarded="+guards+" extended="+extended+" extended open misses="+misses+" errors="+errors);
   Console.WriteLine("Contacts="+contacts+" ranged="+ranged+" blocks="+blocks+" finishers="+finishers);
   Environment.ExitCode = errors == 0 && count == 11200 && guards == 5600 && extended == 5600 && misses>0 && misses<2800 ? 0 : 1;
 }
}
