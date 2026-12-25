// CheckJadeSteel.ps1 compiles this alongside the actual contact implementation.
// None of the scene adapters are called. Moving segments are supplied directly
// in the shared pre-camera frame, or in the moving board's coordinates.
using System;
using UnityEngine;

namespace Gladiators
{
    internal sealed partial class JadeSteel
    {
        static void Require(bool condition,string name,int index,Constraint hit){
            if(!condition)throw new Exception(
                $"{name}, sample {index}: depth {hit.depth}, time {hit.time}, normal ({hit.normal.x}, {hit.normal.y}, {hit.normal.z})");
        }
        static void Main(){
            var solver=new JadeSteel();
            solver.sweep=true;
            solver.now.board.rotation=Quaternion.identity;
            solver.now.board.radius=.39f;
            Bar Axe(Vector3 p)=>new Bar(p+Vector3.up*.28f,p-Vector3.up*.28f,.023f);
            Bar Blade(Vector3 p)=>new Bar(p+Vector3.right*.07f,p-Vector3.right*.07f,.015f);
            var plate=new Bar(Vector3.zero,Vector3.zero,.021f);
            Constraint c=default;
            int tested=0;
            // 23 mm haft + 15 mm sword + 2 mm clearance. The actors approach
            // from opposite sides and end completely clear of each other.
            for(int i=1;i<=41;i++){
                float d=.05f+i*.017f;
                c=default;
                solver.Trace(Axe(Vector3.forward*d),Axe(Vector3.back*d),
                    Blade(Vector3.back*d),Blade(Vector3.forward*d),1,1,false,ref c);
                Require(Math.Abs(c.depth-(.04f+2*d))<.0001f&&c.normal.z>.999f&&
                    !c.shield&&c.time>0&&c.time<.5f,"opposing weapon sweep",i,c);

                // Large world-space displacement with invariant relative clearance.
                c=default;
                solver.Trace(Axe(Vector3.forward*d),Axe(Vector3.back*d),Blade(Vector3.forward*(d+.065f)),
                    Blade(Vector3.forward*(-d+.065f)),1,1,false,ref c);
                Require(c.depth==0,"matched motion",i,c);

                // The board uses a 21 mm half thickness plus blade and clearance.
                c=default;
                solver.Trace(plate,plate,Blade(Vector3.forward*d),Blade(Vector3.back*d),-1,1,true,ref c);
                Require(Math.Abs(c.depth-(.038f+d))<.0002f&&c.normal.z<-.99f&&c.shield&&
                    c.time>0&&c.time<.5f,"shield face crossing",i,c);
                c=default;
                solver.Trace(plate,plate,Blade(new Vector3(0,.39f+d,0)),
                    Blade(new Vector3(0,.39f-d,0)),-1,1,true,ref c);
                Require(c.depth>=.03f+d&&c.normal.y<-.97f&&c.shield,"sliding into rim",i,c);
                c=default;
                solver.Trace(plate,plate,Blade(new Vector3(0,.429f,d)),
                    Blade(new Vector3(0,.429f,-d)),-1,1,true,ref c);
                Require(c.depth==0,"1 mm outside rim margin",i,c);
                tested+=5;
            }
            for(int i=1;i<=200;i++){
                float d=.04f+i*.004f;
                var center=new Vector3(.09f,.03f,.02f);
                float yaw=i*.14f;
                var normal=new Vector3(Mathf.Sin(yaw),0,Mathf.Cos(yaw));
                var tangent=new Vector3(-normal.z,0,normal.x);
                var start=center+d*normal;
                var stop=center-d*normal;
                c=default;
                var axis=new Bar(center-tangent*.06f,center+tangent*.06f,.015f);
                solver.Trace(Axe(start),Axe(stop),axis,axis,1,1,false,ref c);
                Require(Vector3.Dot(c.normal,normal)>.999f&&Math.Abs(c.depth-(.04f+d))<.001f,
                    "rotated weapon crossing",i,c);
                c=default;
                var b0=Blade(new Vector3(-.11f,.02f,d));
                var b1=Blade(new Vector3(.21f,.09f,-d));
                solver.Trace(plate,plate,b0,b1,-1,1,true,ref c);
                Require(Math.Abs(c.depth-(.038f+d))<.0002f&&c.normal.z<-.999f,
                    "oblique shield face",i,c);
                tested+=2;
            }
            // A weapon already spanning the board must leave on its
            // wielder's side, even with the two hands on opposite faces.
            solver.sweep=false;
            foreach(float side in new[]{-1f,1f}){
                solver.now.left.grip=Vector3.forward*(side*.35f);
                solver.now.right.grip=-solver.now.left.grip;
                var shaft=new Bar(new Vector3(-.14f,.04f,.161f),new Vector3(.08f,.11f,-.217f),.023f);
                foreach(int owner in new[]{-3,-1}){
                    c=default;
                    solver.Trace(plate,plate,shaft,shaft,owner,0,true,ref c);
                    float expectedSide=owner==-3?side:-side;
                    float expectedDepth=.046f+(expectedSide>0?.217f:.161f);
                    Require(c.shield&&c.normal.z*expectedSide<-.999f&&Math.Abs(c.depth-expectedDepth)<.0001f,
                        "withdraw towards owning grip",owner,c);
                    tested++;
                }
            }
            // Try a buried shaft and poll together. Test the whole prop
            // against a tilted and translated board after the correction.
            for(int i=0;i<120;i++){
                float yaw=i*.07f;
                var board=new Board{valid=true,center=new Vector3(.3f,.75f,-.02f),radius=.39f,thickness=.021f,
                    rotation=new Quaternion(0,Mathf.Sin(yaw),0,Mathf.Cos(yaw))};
                float side=i%2==0?1:-1;
                Vector3 Point(float x,float y,float z)=>board.World(new Vector3(x,y,z*side));
                var tool=new Tool{count=2,grip=Point(.08f,.02f,.083f),turn=Quaternion.identity};
                var before=tool.grip;
                float depth=.01f+(i%20)*.003f;
                tool.bars[0]=new Bar(Point(-.05f,-.1f,.13f),Point(.22f,.24f,-depth),.024f);
                tool.bars[1]=new Bar(Point(.2f,.22f,-depth),Point(.31f,.14f,-depth),.032f);
                var first=(tool.bars[0].b-tool.bars[0].a).magnitude;
                Require(tool.FreeBoard(board),"clear two bars",i,default);
                Require((tool.grip-before).magnitude<=.06801f&&
                    Mathf.Abs((tool.bars[0].b-tool.bars[0].a).magnitude-first)<.00001f,"rigid and bounded",i,default);
                var normal=board.rotation*Vector3.forward*side;
                for(int j=0;j<tool.count;j++){
                    var bar=tool.bars[j];
                    Require(Mathf.Min(Vector3.Dot(bar.a-board.center,normal),Vector3.Dot(bar.b-board.center,normal))
                        >=board.thickness+bar.r+Margin-.00001f,"whole tool outside face",i,default);
                }
                tested++;
            }
            // A tool aligned to the rim can clear laterally even if a move
            // beyond either face would exceed the wrist travel allowance.
            for(int i=0;i<24;i++){
                float a=i*Mathf.PI/12;
                var board=new Board{valid=true,center=Vector3.zero,radius=.39f,thickness=.021f,rotation=Quaternion.identity};
                var p=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*.408f;
                var tool=new Tool{count=1,grip=p,turn=Quaternion.identity};
                tool.bars[0]=new Bar(p-Vector3.forward*.26f,p+Vector3.forward*.26f,.024f);
                Require(tool.FreeBoard(board),"free at rim",i,default);
                var line=tool.bars[0];
                var near=line.At(ToDisc(line,board));
                Require((near-board.Disc(near)).magnitude>=.04699f,"rim clearance",i,default);
                tested++;
            }
            var jammed=new Tool{count=1,grip=Vector3.zero,turn=Quaternion.identity};
            jammed.bars[0]=new Bar(Vector3.forward*.5f,Vector3.back*.5f,.024f);
            Require(!jammed.FreeBoard(new Board{valid=true,rotation=Quaternion.identity,radius=.39f,thickness=.021f})
                &&jammed.grip==Vector3.zero&&jammed.turn.w==1,"reject unbounded correction",0,default);
            tested++;
            Console.WriteLine($"{tested} JadeSteel swept geometry tests passed. No scene or hand pose was evaluated.");
        }
    }

    // Compile-only contracts for the unrelated game and native scene methods
    // in JadeSteel.cs. These adapters never perform a collision calculation.
    public sealed partial class Equipment {
        Transform grip,shield;
        internal bool DoubleGrip=>throw new NotSupportedException();
    }
    sealed class Attack {internal int age,hit;}
    sealed class Fighter {internal int id;}
    sealed class Combatant {internal Fighter fighter;internal bool blocking;internal Attack attack;}
    sealed class BattleArena {
        internal float TrialBodies(bool refresh=false)=>throw new NotSupportedException();
    }
    sealed class Duel {internal Combatant left,right;internal int FilmFrame;}
    sealed class FilmSurface {
        internal Vector3 origin;
        internal enum Kind {Body,Shield,Steel}
        internal struct Touch {
            internal int part;
            internal Kind kind;
            internal Vector3 point,normal,edge;
            internal float gap;
        }
        internal bool valid,shield,weapon;
        internal Vector3 hilt;
        internal void Read(FighterView v)=>throw new NotSupportedException();
    }
    internal sealed partial class FighterView {
        sealed class Body {
            internal void RefitGuard(FighterView v,Matrix4x4 pose,Quaternion q)=>throw new NotSupportedException();
        }
        internal FilmSurface surface;
        internal Equipment Gear=>throw new NotSupportedException();
        Transform root;
        Body fieldBody;
        Equipment gear;
        int bones;
        Vector3[] solvedGrip;
        Matrix4x4[] pose;
        float skinDelta;
        bool BladeAttack(Attack a)=>throw new NotSupportedException();
        static Matrix4x4 Around(Vector3 p,Quaternion q,Vector3 d)=>throw new NotSupportedException();
        void MoveHilt(Matrix4x4 pose,bool linked)=>throw new NotSupportedException();
        void SkinFrame(bool overlap)=>throw new NotSupportedException();
    }
}
