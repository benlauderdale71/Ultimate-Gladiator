using System;
using System.IO;
using System.Web.Script.Serialization;
using Gladiators;
class Compare {
 static void Main() {
   Fighter[] f=new JavaScriptSerializer().Deserialize<Roster>(File.ReadAllText("../../../Unity/Assets/Resources/Roster.json")).fighters;
   int count=0, errors=0, guards=0;
   var seen=new System.Collections.Generic.HashSet<string>();
   foreach(string test in File.ReadLines("reference.txt")){
     var args=test.Split(' '); var seq=args[2];
     bool guard=args[3]=="guard";
     if(guard) guards++;
     if(!seen.Add(string.Join(" ",args,0,4)))throw new InvalidDataException("Duplicate scenario "+test);
     Duel d=new Duel(f[int.Parse(args[0])],f[int.Parse(args[1])]);
     d.left.x=seq=="e"?-2.3f:-.55f; d.right.x=-d.left.x;
     if(seq=="f")d.left.energy=100;
     for(int i=0;i<60;i++){
       char k=i<seq.Length?seq[i]:' ';
       d.Step(new InputFrame{a=k=='a',s=k=='s',d=k=='d',e=k=='e',f=k=='f'},new InputFrame{guard=guard});
     }
     var result=string.Join(" ",args[0],args[1],seq,args[3],d.right.hp,d.right.armor,d.left.energy,d.right.energy,(int)Math.Floor(d.right.guard+.5f));
     if(result!=test) {errors++; if(errors<15)Console.WriteLine("MISMATCH "+test+" vs "+result);}
     count++;
   }
   Console.WriteLine("Scenarios="+count+" guarded="+guards+" errors="+errors);
   Environment.ExitCode = errors == 0 && count == 5600 && guards == 2800 ? 0 : 1;
 }
}
