using System;
using System.IO;
using System.Web.Script.Serialization;
using Gladiators;

class DuelTest {
  static int count, failures;
  static InputFrame neutral = new InputFrame(), guard = new InputFrame { guard=true };
  static Fighter[] roster;
  static void Test(bool ok, string name) { count++; if(!ok) { Console.WriteLine("FAIL "+name); failures++; } }
  // Preserve authored sequences and their exact contact ticks. CommandTest
  // exercises live keyboard edges and chains across the full roster.
  static InputFrame Key(char k) { return new InputFrame {authoredReplay=true,a=k=='a',s=k=='s',d=k=='d',e=k=='e',f=k=='f'}; }
  static Duel Make(int id, int other, float x=.55f) { Duel d=new Duel(roster[id], roster[other], 42); d.left.x=-x; d.right.x=x; return d; }
  static void Advance(Duel d,int n) { for(int i=0;i<n;i++) d.Step(neutral,neutral); }
  static void Stats(Combatant c) {
    if(!(0<=c.hp&&c.hp<=100 && 0<=c.armor&&c.armor<=100 && 0<=c.guard&&c.guard<=100 && 0<=c.energy&&c.energy<=100 && c.phase>=0&&c.phase<=1 && c.clip>=0&&(c.clip<10||c.clip==11&&c.Down) && c.y>=0 && Math.Abs(c.x)<=5.01f)) throw new Exception("out of range "+c.fighter.title+" clip="+c.clip+" phase="+c.phase+" hp="+c.hp+" guard="+c.guard+" x="+c.x);
    foreach(Projectile z in c.projectiles) if(float.IsNaN(z.x+z.y+z.angle)) throw new Exception("bad shot");
  }
  static void Main() {
    roster=new JavaScriptSerializer().Deserialize<Roster>(File.ReadAllText("../../../Unity/Assets/Resources/Roster.json")).fighters;
    Test(roster.Length==20,"roster");
    foreach(Fighter f in roster) {
      int id=f.id;
      Duel duel;
      duel=Make(id,1,64f/110f);
      duel.training=true;duel.left.energy=100;
      int contacts=0;
      duel.OnContact+=delegate(Duel.ContactReport h) {
        if(h.source.fighter==f && h.special && h.damage>0 && h.zone.Length>0 && h.move==f.specialName)contacts++;
      };
      duel.Step(Key('f'),neutral);
      Advance(duel,105);
      Test(contacts>0,"practice special contact "+f.title);
      Advance(duel,120);
      Test(duel.right.hp==100&&duel.right.armor==100&&duel.left.energy==100,"practice restore "+f.title);
      Test(duel.left.phase!=0&&duel.ticksRemaining==3600&&!duel.finished,"practice clock "+f.title);
      foreach(Combo c in f.combos) {
        duel=Make(id,0);
        foreach(char k in c.keys) duel.Step(Key(k),neutral);
        Advance(duel,53);
        Test(duel.left.hits==c.keys.Length && duel.left.message==c.name,"combo "+f.title+" "+c.keys+" "+duel.left.hits+" "+duel.left.message);
        Test(duel.right.armor<100&&duel.left.energy>30,"damage/meter "+f.title);
      }
      foreach(char k in "asd") {
        duel=Make(id,0);
        Move move=f.normals.Get(k);
        duel.Step(Key(k),neutral);
        Advance(duel,move.hit-1);
        Test(duel.right.hp==100 && duel.left.clip==4+"asd".IndexOf(k),"startup "+f.title+k);
        Advance(duel,1);
        Test(duel.right.hp<100 && duel.freeze>0 && duel.right.hitFlash>0,"impact "+f.title+k);
        float hp=duel.right.hp;
        Advance(duel,30);
        Test(duel.right.hp==hp,"no double impact "+f.title+k);
      }
      duel=Make(id,0,2.3f);
      duel.Step(Key('e'),neutral);
      Advance(duel,f.distance.hit);
      Test(duel.left.clip==7 && duel.left.projectile!=null && duel.left.projectile.kind==f.distance.kind && duel.left.rangeCooldown==f.distance.cooldown,"shot "+f.title);
      Advance(duel,45);
      Test(duel.right.hp<100 && duel.left.projectile==null,"range hit "+f.title);
      duel.Step(Key('e'),neutral);
      Test(duel.left.clip!=7,"cooldown "+f.title);
      duel=Make(id,0);
      duel.Step(Key('f'),neutral);
      Test(duel.left.energy==30 && duel.left.clip==0,"low meter "+f.title);
      duel.left.energy=100;
      duel.Step(Key('f'),neutral);
      Test(duel.left.energy==0 && duel.left.clip==8 && duel.left.message==f.specialName,"special "+f.title);
      Advance(duel,f.special.beats[f.special.beats.Length-1]+22);
      Test(duel.left.hits==f.special.beats.Length,"all beats "+f.title+" "+duel.left.hits+"/"+f.special.beats.Length);
      duel=Make(id,0);
      duel.Step(Key('a'),guard);
      for(int i=0;i<f.normals.a.hit;i++) duel.Step(neutral,guard);
      Test(duel.right.hp==100 && duel.right.armor==100 && duel.right.guard<100 && duel.left.hits==0,"guard "+f.title);
      duel=Make(id,0,2.4f);
      duel.Step(new InputFrame{jump=true,right=true},neutral);
      Advance(duel,15);
      Test(duel.left.y>.7f && duel.left.clip==3,"jump "+f.title);
      Advance(duel,30);
      Test(duel.left.y==0&&duel.left.clip==0,"landing "+f.title);
      float x=duel.left.x;
      duel.Step(new InputFrame{dash=true},neutral);
      Advance(duel,f.dash);
      Test(duel.left.x>x+.4f,"dash "+f.title);
      duel=Make(id,0,2.4f);
      duel.Step(Key('a'),neutral); duel.Step(Key('s'),neutral); duel.Step(Key('d'),neutral);
      Advance(duel,40);
      Test(duel.left.clip==0 && duel.right.hp==100,"whiff "+f.title);
    }
    Duel d=Make(0,1);
    d.Step(Key('a'),neutral); Advance(d,5); d.Step(neutral,guard);
    Test(d.right.message=="PARRY" && d.right.guard==100 && d.left.clip==9,"parry");
    d=Make(3,0); d.right.guard=1; d.Step(Key('d'),guard);
    for(int i=0;i<roster[3].normals.d.hit;i++) d.Step(neutral,guard);
    Test(d.right.guard==0 && !d.right.blocking && d.right.message=="GUARD BREAK","guard break");
    Advance(d,27); Test(d.right.guard==45,"guard restore");
    d=Make(0,0); d.Step(Key('a'),neutral); Advance(d,6);
    d.Step(Key('s'),neutral);d.Step(Key('d'),neutral);Advance(d,36);
    Test(d.left.hits==3,"buffer during freeze");
    d=Make(0,0); d.left.hp=d.right.hp=1; d.Step(Key('a'),Key('a')); Advance(d,6);
    Test(d.finished&&d.winner==0&&d.left.clip==9&&d.right.clip==9&&d.left.phase==1&&d.right.phase==1,"double KO");
    d=Make(0,0); d.left.hp=90; Advance(d,3600); Test(d.finished&&d.winner==-1&&d.ticksRemaining==0,"timeout");
    int ko=0, userwins=0, cpuwins=0, frames=0;
    foreach(Fighter a in roster) foreach(Fighter b in roster) {
      d=new Duel(a,b,a.id*100+b.id);
      for(int t=0;t<6000&&!d.finished;t++){
        InputFrame input=new InputFrame{right=true,dash=t%100==0,jump=t%180==18,a=t%46==3,s=t%46==9,d=t%46==16,e=t%180==162,f=t%120==28,guard=t%46>=34};
        d.Step(input);
        Stats(d.left);Stats(d.right);
        if(d.right.x-d.left.x<.9635f) throw new Exception("crossing");
        frames++;
      }
      Test(d.finished,"ai finished");
      Test(d.left.hp<100 || d.right.hp<100,"engaged");
      if(d.winner>0)userwins++; if(d.winner<0)cpuwins++;
      if(d.left.hp==0||d.right.hp==0)ko++;
    }
    for(int i=0;i<roster.Length;i++) for(int j=0;j<roster.Length;j++){
      Duel film=Make(i,j,255f/110);
      film.simulation=true;
      film.ticksRemaining=1;
      for(int t=0;t<18000 && !film.finished;t++) film.Watch();
      Test(film.finished && film.ticksRemaining==1 && Math.Min(film.left.hp,film.right.hp)==0,
           "simulation death "+i+" vs "+j);
    }
    Console.WriteLine("Checks="+count+" failures="+failures+" AI battles=400 KO="+ko+" scriptedwins="+userwins+" cpuwins="+cpuwins+" frames="+frames);
    Environment.ExitCode=failures>0?1:0;
  }
}
