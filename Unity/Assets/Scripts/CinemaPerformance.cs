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
            var aim=opponent.Mark(a,filmOpponent.direction,filmOpponent.blocking&&opponent.shield,fighter.Rig);
            insideMark=root.InverseTransformPoint(aim+opponentStep);
            if(fighter.unarmed||linked)return;
            // A check or shield bash moves the free hand, never the hilt.
            // Respect the reach of the arm, especially on a missed lunge.
            bool bash=gear.HasShield&&(a.key=='a'||a.key=='s'&&fighter.moves[1]=="Bash");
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
            if(a==null){
                // Cover the threatened line and tuck the non-striking side.
                float pressure=Mathf.Max(filmCover,ReadPressure()*.77f);
                float high=filmOpponent.attack?.line==1?.085f:filmOpponent.attack?.line==3?-.12f:0;
                var shell=new Vector3(lead?.226f:.153f,.146f+high,-side*.082f);
                return Vector3.Lerp(reach,shell,pressure);
            }
            if(a.ranged||insideWeight<=0)return reach;
            bool grapple=Direction.form==Form.Clinch&&(a.key=='s'||a.key=='e');
            bool working=lead==(a.key=='a'||a.key=='e');
            if(!working&&!grapple)
                return Vector3.Lerp(reach,new Vector3(.158f,.126f,-.064f*side),insideWeight*.86f);
            var contact=insideMark-shoulder-Vector3.right*(grapple?.061f:.092f);
            bool hook=a.key=='s'&&fighter.moves[1]=="Hook"||a.key=='d'&&fighter.moves[2]=="Hook";
            float approach=Ramp(.29f*a.hit,a.hit,linkAge);
            if(grapple)contact.z+=side*.11f;
            else if(hook){
                contact.z+=side*.229f*Mathf.Sin(Mathf.PI*approach);
                contact.y+=.067f*approach;
            }else if(a.key=='a')contact.y+=.091f;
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
            float breath=Mathf.Sin(stanceTime*(1.95f+filmWear*1.69f)+d.guard*.31f);
            float drift=filmPivot*(1-.46f*filmGuard);
            float pad=filmWear*(1-caution);
            // During a change of measure, the hips draw back first. The
            // shoulders follow a fraction later and keep the point on line.
            bool tight=d.form==Form.Boxing||d.form==Form.Tight||d.form==Form.Kicking;
            bool heavy=d.form==Form.Wall||d.form==Form.Maul||d.form==Form.Clinch;
            float tempo=(tight?5.7f:heavy?3.1f:4.25f)*(1-.27f*filmWear);
            float cycle=stanceTime*tempo+.51f*fighter.number+.48f*breath;
            float test=Mathf.Sin(cycle)*(1-caution)*(1-probe)*(1-retreat);
            float slip=Mathf.Sign(d.turn)*retreat;
            var threat=filmOpponent.attack;
            bool threatenedLow=threat!=null&&(threat.line==3||threat.key=='s'&&Duel.LowSecondary(filmOpponent.fighter.Rig));
            float sink=threatenedLow?.01f:threat!=null&&threat.line==1?.056f:.024f;
            float guardHeight=(threatenedLow?-9:threat!=null&&threat.line==1?10:3)*caution;
            goal+=weight*new Vector3(
                d.lean+.059f*probe-.092f*retreat-.032f*caution+test*(heavy?.016f:.032f),
                -d.depth-.051f*low-.029f*retreat-sink*caution+.005f*breath-.016f*pad-(tight?.021f:.012f)*test*test,
                .038f*drift+.061f*slip+.012f*test);
            bend+=weight*(-6*low+7*retreat-3.6f*pad-2.1f*filmGuard-2.6f*test-3*caution);
            turnGoal+=weight*(d.turn+6*drift+7*slip-5*test-d.turn*probe);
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
                bool step=a.dashed||a.step>0;
                if(a.riposte||a.answer)m.Add(load,-2.5f,-1,1.3f*side,2,5*side,-2,7);
                if(step)m.Add(press,2.6f,-1.2f,0,-1,0,0);
                if(a.withdrawing||a.step<0)m.Add(carry,-3.3f,-.3f,-.9f*side,2,0,0,7);
                if(a.Chain>1)m.Add(load,1.2f,-.6f,1.3f*side,0,-5*side,4*side,4);
                bool secondary=a.key=='s'&&a.finisher==null;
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

