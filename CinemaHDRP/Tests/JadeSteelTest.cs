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
    sealed class Duel {internal Combatant left,right;internal int FilmFrame;}
    sealed class FilmSurface {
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
