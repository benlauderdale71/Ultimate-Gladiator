using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        internal float filmAxis;
        internal readonly FilmSurface surface=new FilmSurface();
        FilmSurface opponent;
        Vector3 opponentStep;
        internal void SetMeasure(Combatant actor,float age,FighterView other,Vector3 position){
            surface.BeginSweep();
            opponent=other.surface;
            opponentStep=position-opponent.origin;
            var a=actor.attack;
            if(!opponent.valid||a==null||!BladeAttack(a)){FilmContact(Vector3.zero,0);return;}
            float offset=age-a.hit;
            var goal=opponent.Mark(a,-actor.direction,filmOpponent.blocking,fighter.Rig)+opponentStep;
            float weight=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-Mathf.Min(7,a.hit*.70f),0,offset))*
                Mathf.SmoothStep(1,0,Mathf.InverseLerp(.75f,5,offset));
            // Do not pull a missed attack back onto an escaping opponent.
            float gap=Mathf.Abs(actor.x-filmOpponent.x)*110;
            weight*=1-Mathf.InverseLerp(a.range,a.range+15,gap);
            FilmContact(goal,weight);
        }

        sealed partial class FieldBody {
            // A fitted costume may narrow the reach or resettle a long pole
            // after the base rig has posed. Correct the actual socket and
            // the two grip targets together, before solving either elbow.
            internal void CheckCarry(FighterView v){
                if(v.filmOpponent==null||!v.surface.weapon||v.clip==11)return;
                for(int i=0;i<6;i++){
                    var grip=v.gear.FilmGrip;
                    var mid=v.gear.FilmPoint(.77f);
                    // A late costume fit must never put a cleared blade back
                    // through the board just to gain a few mm at the torso.
                    bool bodyOnly=i>=2&&!v.opponent.AcrossGuard(grip,mid,v.gear.Tip);
                    var hit=v.opponent.Trace(grip,mid,v.gear.Tip,v.gear.IsHammer,false,bodyOnly);
                    if(hit.gap>=-.006f)break;
                    var p=v.root.InverseTransformPoint(grip);
                    var arm=v.root.InverseTransformVector(hit.edge-grip);
                    var push=v.root.InverseTransformVector(hit.normal*(.004f-hit.gap));
                    var turn=arm.sqrMagnitude>.02f?Quaternion.RotateTowards(Quaternion.identity,
                        Quaternion.FromToRotation(arm,arm+Vector3.ProjectOnPlane(push,arm)),12):Quaternion.identity;
                    var correction=Around(p,turn,Vector3.ClampMagnitude(push-(turn*arm-arm),.026f));
                    MoveCarry(v,correction,turn);
                }
            }
            void MoveCarry(FighterView v,Matrix4x4 correction,Quaternion turn){
                bool both=identity==7||identity==10||identity==24||identity==42||
                    v.fighter.Rig==1||v.fighter.Rig==5||v.fighter.Rig==11||v.fighter.Rig==13||v.fighter.Rig==18;
                readyMain=correction*readyMain;
                if(both)readyOff=correction*readyOff;
                if(identity==7||identity==10)heldPole=correction*heldPole;
                for(int k=both?0:1;k<3;k++){
                    if(k==2&&v.pose[v.bones+2].m13<.01f)continue;
                    var socket=v.sockets[k];
                    socket.SetLocalPositionAndRotation(correction.MultiplyPoint3x4(socket.localPosition),turn*socket.localRotation);
                }
            }
            internal void RefitGuard(FighterView v,Matrix4x4 adjust,Quaternion turn){
                MoveCarry(v,adjust,turn);
                for(int s=0;s<2;s++)PlaceArm(v,s,lastChest,lastDrop,0);
                DressMesh(v,lastBody);
            }
        }

        // The shield and an expansion spear can both move after their
        // donor skeletons have been posed. A normal push at the centre of
        // the board has no useful direction. Try small rotations about the
        // actual grip, testing BOTH segments on the final dressed opponent.
        // Keep the smallest clearing motion, and refit the hands with it.
        internal void ClearDressedGuard(FighterView other,bool includeSteel=false,bool pinned=false,bool beforeDress=false){
            if(!surface.weapon||clip==11||gear.RifleActive||(!engaged&&!includeSteel))return;
            var b=other.surface;
            var grip=surface.hilt;
            var mid=surface.mid-grip;
            var tip=surface.tip-grip;
            if((grip-b.origin).sqrMagnitude>7.84f||tip.sqrMagnitude<.0025f)return;
            float initial=b.Trace(grip,surface.mid,surface.tip,surface.axe,includeSteel).gap;
            // The dedicated Jade pair has its own swept-steel solver. For
            // other pairings test the opposing tool here too. It may have
            // moved during the second fighter's elbow and cloth pass.
            if(initial>=(includeSteel?.0002f:-.009f))return;
            var shaft=tip.normalized;
            var across=Vector3.Cross(shaft,Mathf.Abs(shaft.y)<.8f?Vector3.up:Vector3.right).normalized;
            var vertical=Vector3.Cross(shaft,across);
            float best=initial;
            Quaternion turn=Quaternion.identity;
            Vector3 shift=Vector3.zero;
            for(int ring=0;ring<=7;ring++){
                float angle=includeSteel?ring*(.5f+.5f*ring):ring*4;
                int samples=ring==0?1:12;
                for(int i=0;i<samples;i++){
                    float arc=i*(Mathf.PI/6);
                    var axis=across*Mathf.Cos(arc)+vertical*Mathf.Sin(arc);
                    var q=Quaternion.AngleAxis(angle,axis);
                    var m=q*mid;var t=q*tip;
                    var hit=b.Trace(grip,grip+m,grip+t,surface.axe,includeSteel);
                    Vector3 delta=Vector3.zero;
                    // After clearing a limb the limiting surface may
                    // switch to the rim or the opposing edge. Constrain
                    // the total wrist correction, not each separate push.
                    int attempts=pinned?5:includeSteel?3:1;
                    for(int pass=0;pass<attempts&&hit.gap<.001f;pass++){
                        var candidate=Vector3.ClampMagnitude(delta+hit.normal*(.002f-hit.gap),pinned?.082f:.042f);
                        if((candidate-delta).sqrMagnitude<1e-9f)break;
                        delta=candidate;
                        var moved=grip+delta;
                        hit=b.Trace(moved,moved+m,moved+t,surface.axe,includeSteel);
                    }
                    float penalty=angle*.00033f+delta.magnitude*.16f;
                    float score=Mathf.Min(.001f,hit.gap)-penalty*(includeSteel?.29f:1f);
                    if(score<=best)continue;
                    best=score;turn=q;shift=delta;
                }
                float nextAngle=includeSteel?angle+ring+1:angle+4;
                if(best>=.001f-nextAngle*.00033f*(includeSteel?.29f:1f))break;
            }
            // The hilt can rest in a saddle between the shield and a
            // forearm. If normal pushes cancel, slide the grip sideways
            // and check the entire blade again, without another foot jump.
            if(pinned&&best<0){
                var seed=turn;
                for(int ring=1;ring<=3;ring++){
                    for(int k=0;k<12;k++){
                        float arc=k*Mathf.PI/6;
                        var axis=across*Mathf.Cos(arc)+vertical*Mathf.Sin(arc);
                        var delta=axis*(ring*.021f);
                        var q=seed;
                        for(int t=0;t<4;t++){
                            var g=grip+delta;
                            var hit=b.Trace(g,g+q*mid,g+q*tip,surface.axe,true);
                            float score=Mathf.Min(.001f,hit.gap)-.035f*delta.magnitude;
                            if(score>best){turn=q;shift=delta;best=score;}
                            if(hit.gap>=.001f)break;
                            var push=hit.normal*(.002f-hit.gap);
                            var radius=hit.edge-g;
                            if(radius.sqrMagnitude>.01f){
                                var rotate=Quaternion.RotateTowards(Quaternion.identity,
                                    Quaternion.FromToRotation(radius,radius+push),8);
                                q=rotate*q;
                                push-=rotate*radius-radius;
                            }
                            delta=Vector3.ClampMagnitude(delta+push,.082f);
                        }
                    }
                    if(best>=0)break;
                }
            }
            if(best<=initial+(includeSteel?.0001f:.001f))return;
            var qLocal=Quaternion.Inverse(root.rotation)*turn*root.rotation;
            var adjust=Around(root.InverseTransformPoint(grip),qLocal,root.InverseTransformVector(shift));
            if(fieldBody!=null)fieldBody.RefitGuard(this,adjust,qLocal);
            else{
                bool joined=fighter.Rig==1||fighter.Rig==5||fighter.Rig==11||fighter.Rig==13||fighter.Rig==18;
                MoveHilt(adjust,joined);
                for(int k=0;k<2;k++)solvedGrip[k]=pose[bones+k].GetColumn(3);
                // During the first pass the sockets and bone poses are already
                // current. The scheduled pair skin will include this change.
                if(beforeDress){surface.Read(this,true);return;}
                // Cloth and spring time already advanced once this frame.
                float previous=skinDelta;
                try{skinDelta=0;SkinFrame(false);}finally{skinDelta=previous;}
            }
            surface.Read(this);
        }

        void MoveHilt(Matrix4x4 rotate,bool linked){
            rightHand=rotate*rightHand;
            if(linked)leftHand=rotate*leftHand;
            for(int k=linked?0:1;k<3;k++){
                ref var socket=ref pose[bones+k];
                if(k==2&&socket.m13<.01f)continue;
                socket=rotate*socket;
                sockets[k].SetLocalPositionAndRotation(socket.GetColumn(3),socket.rotation);
            }
        }

        // The opponent may have driven a knee or a shield into the cut
        // since the last sample. Fit to the *current* frame before skinning,
        // keeping the handle, fists and both sockets on one rigid transform.
        internal void FinalGuard(FighterView other){
            var target=other.surface;
            if(!surface.weapon||!engaged||clip==11||(surface.origin-target.origin).sqrMagnitude>7.84f)return;
            var linked=fighter.Rig==1||fighter.Rig==5||fighter.Rig==11||fighter.Rig==13||fighter.Rig==18;
            bool changed=false;
            float budget=.108f,turn=38;
            for(int i=0;i<7;i++){
                bool bodyOnly=i>=4&&!target.AcrossGuard(surface.hilt,surface.mid,surface.tip);
                var hit=target.Trace(surface.hilt,surface.mid,surface.tip,surface.axe,false,bodyOnly);
                if(hit.gap>=-.003f)break;
                Vector3 offset=hit.normal*(.004f-hit.gap);
                Vector3 lever=root.InverseTransformVector(hit.edge-surface.hilt);
                Vector3 push=root.InverseTransformVector(offset);
                var q=Quaternion.identity;
                if(lever.sqrMagnitude>.014f&&turn>.01f){
                    var tangent=Vector3.ProjectOnPlane(push,lever);
                    q=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(lever,lever+tangent),turn);
                    turn-=Quaternion.Angle(Quaternion.identity,q);
                }
                var shift=Vector3.ClampMagnitude(push-(q*lever-lever),Mathf.Max(0,budget));
                budget-=shift.magnitude;
                var rotate=Around(root.InverseTransformPoint(surface.hilt),q,shift);
                MoveHilt(rotate,linked);
                changed=true;
                surface.hilt=gear.FilmGrip;surface.mid=gear.FilmPoint(.77f);surface.tip=gear.Tip;
            }
            if(!changed)return;
            // Recompute the wrist landmarks used for skinning and diagnostics.
            for(int k=0;k<2;k++)solvedGrip[k]=pose[bones+k].GetColumn(3);
            FilmJoints(surface.joint,true);
            surface.PrepareLinks();
        }

        // Descending cuts can cross a forearm in a single frame. Sweep the
        // blade from its last rendered pose in the moving defender's frame.
        // Remove only the inward part of the motion, allowing a draw cut to
        // slide along a surface. Transfer the correction to both hands on a
        // long hilt before the elbow and the glove meshes are fitted.
        void LimitFilmPenetration(bool linked,float dt){
            if(filmOpponent==null||fighter.unarmed||opponent==null||!opponent.valid||!surface.weapon||
                clip==7||dt<=0||(root.position-opponent.origin-opponentStep).sqrMagnitude>7.84f)return;
            var tool=pose[bones+2];
            if(tool.m13<.01f)tool=pose[bones+1];
            var world=root.localToWorldMatrix;
            var inverse=root.worldToLocalMatrix;
            var edge=gear.FilmEdge(.77f);var point=gear.FilmEdge(1);
            bool broad=gear.IsHammer;
            bool steel=opponent.weapon;
            float travel=.087f,bend=33;
            for(int pass=0;pass<5;pass++){
                var m=world*rightHand*tool;
                Vector3 grip=m.GetColumn(3),a=grip-opponentStep;
                Vector3 b=m.MultiplyPoint3x4(edge)-opponentStep,c=m.MultiplyPoint3x4(point)-opponentStep;
                var hit=opponent.Trace(a,b,c,broad,steel);
                float depth=.003f-hit.gap;
                Vector3 push=hit.normal*depth,lever=hit.edge-a;
                if(pass==0){
                    float span=Mathf.Max((c-surface.tip).magnitude,(b-surface.mid).magnitude);
                    int steps=Mathf.Clamp(Mathf.CeilToInt(span/.052f),1,14);
                    for(int j=1;j<steps;j++){
                        float t=j/(float)steps;
                        var start=Vector3.Lerp(surface.hilt,a,t);
                        var near=opponent.Trace(start,Vector3.Lerp(surface.mid,b,t),
                            Vector3.Lerp(surface.tip,c,t),broad,steel);
                        if(near.gap>0||near.normal.sqrMagnitude<.5f)continue;
                        var ray=Vector3.Lerp(surface.tip,c,t)-start;
                        float u=Mathf.Clamp01(Vector3.Dot(near.edge-start,ray)/Mathf.Max(.0001f,ray.sqrMagnitude));
                        Vector3 next=Vector3.Lerp(a,c,u);
                        float inward=-Vector3.Dot(next-near.edge,near.normal);
                        if(inward<=.001f)continue;
                        push=near.normal*(inward-near.gap);
                        lever=next-a;depth=push.magnitude;break;
                    }
                }
                if(depth<=.002f||push.sqrMagnitude<.000001f)break;
                var radius=inverse.MultiplyVector(lever);
                var correction=inverse.MultiplyVector(push);
                var rot=Quaternion.identity;
                if(radius.sqrMagnitude>.009f&&bend>0){
                    var tangent=Vector3.ProjectOnPlane(correction,radius);
                    rot=Quaternion.RotateTowards(Quaternion.identity,Quaternion.FromToRotation(radius,radius+tangent*.88f),bend);
                    bend-=Quaternion.Angle(Quaternion.identity,rot);
                }
                var shift=Vector3.ClampMagnitude(correction-(rot*radius-radius),Mathf.Max(0,travel));
                travel-=shift.magnitude;
                var delta=Around(inverse.MultiplyPoint3x4(grip),rot,shift);
                rightHand=delta*rightHand;
                if(linked)leftHand=delta*leftHand;
            }
        }
    }

    public sealed partial class Duel {
        internal bool PendingFilmHit=>deferContact&&contacts.Count!=0;
        // A seed alone does not describe the fitted poses sampled by a live
        // camera. A completed recording keeps those measurements, including
        // misses. Playback still runs the original AI, hit windows and damage.
        internal sealed class FilmRecord {
            struct Sample {
                internal int tick,slot,beat,owner;
                internal char key;
                internal bool shot;
                internal FilmSurface.Touch touch;
            }
            struct End {
                internal int tick,winner,consumed;
                internal float hpL,hpR;
            }
            readonly System.Collections.Generic.List<Sample> samples=new System.Collections.Generic.List<Sample>(256);
            readonly System.Collections.Generic.List<End> ends=new System.Collections.Generic.List<End>(3);
            int next,round;
            internal int Count=>samples.Count;
            internal bool playing,complete,failed;
            internal void Begin(bool play){
                if(!play){samples.Clear();ends.Clear();complete=false;}
                next=round=0;playing=play;failed=play&&!complete;
            }
            internal FilmSurface.Touch Measure(int tick,int owner,int slot,int beat,char key,bool shot,FilmSurface.Touch seen){
                if(failed)return seen;
                if(!playing){
                    // Limit pathological sessions without disrupting live play.
                    if(samples.Count>=32768){failed=true;return seen;}
                    samples.Add(new Sample{tick=tick,owner=owner,slot=slot,beat=beat,key=key,shot=shot,touch=seen});
                    return seen;
                }
                if(next>=samples.Count){failed=true;return seen;}
                var saved=samples[next++];
                if(saved.tick!=tick||saved.owner!=owner||saved.slot!=slot||saved.beat!=beat||
                   saved.key!=key||saved.shot!=shot){failed=true;return seen;}
                return saved.touch;
            }
            internal void CloseRound(Duel duel,bool last){
                if(failed)return;
                if(!playing){
                    if(ends.Count>=16){failed=true;return;}
                    ends.Add(new End{tick=duel.FilmFrame,winner=duel.winner,consumed=samples.Count,
                        hpL=duel.left.hp,hpR=duel.right.hp});
                    complete=last;
                    return;
                }
                if(round>=ends.Count){failed=true;return;}
                var expected=ends[round++];
                failed=expected.tick!=duel.FilmFrame||expected.winner!=duel.winner||
                    expected.hpL!=duel.left.hp||expected.hpR!=duel.right.hp||
                    expected.consumed!=next||(round==ends.Count)!=last;
            }
        }
        internal FilmRecord recording;
        FilmSurface.Touch RecordTouch(Contact hit,FilmSurface.Touch seen){
            if(recording==null)return seen;
            return recording.Measure(filmTick,hit.attacker==left?0:1,hit.attack.technique?.slot??-1,
                                     hit.beat,hit.attack.key,hit.shot!=null,seen);
        }
        // Freeze the line once, on release. A moving target can intercept the
        // path or clear it. Neither camera motion nor later shoulder movement
        // may steer an in-flight projectile. Resolve every segment, even when
        // both endpoints lie outside the original target-width test.
        static FilmSurface.Touch Flight(Projectile shot,FighterView source,FighterView target){
            var angle=source.filmAxis;
            var rotation=Quaternion.Euler(0,angle,0);
            float span=Mathf.Max(1,shot.aimDistance-72);
            if(shot.filmTravel==0){
                var launch=source.Gear.ReleasePoint(shot.kind=="bullet");
                var b=target.surface;
                var aim=shot.attack.line==1?b.joint[5]:shot.attack.line==3?
                    Vector3.Lerp(b.joint[10],b.joint[16],.5f):Vector3.Lerp(b.joint[0],b.joint[4],.64f);
                var velocity=rotation*(aim-launch)/span;
                var p=rotation*launch;
                shot.launchX=p.x;shot.launchY=p.y;shot.launchZ=p.z;
                shot.filmX=p.x;shot.filmY=p.y;shot.filmZ=p.z;
                shot.filmDX=velocity.x;shot.filmDY=velocity.y;shot.filmDZ=velocity.z;
                shot.filmTravel=72;shot.filmAxis=angle;
            }
            var start=new Vector3(shot.filmX,shot.filmY,shot.filmZ);
            var end=start+new Vector3(shot.filmDX,shot.filmDY,shot.filmDZ)*(shot.distance-shot.filmTravel);
            float Arc(float distance){
                float t=(distance-72)/span;
                return shot.arc*t*(1-t)/197f;
            }
            end.y+=Arc(shot.distance)-Arc(shot.filmTravel);
            var from=Quaternion.Euler(0,-shot.filmAxis,0)*start;
            var to=Quaternion.Inverse(rotation)*end;
            shot.filmX=end.x;shot.filmY=end.y;shot.filmZ=end.z;
            shot.filmTravel=shot.distance;shot.filmAxis=angle;
            var touch=FilmSurface.Miss;
            float radius=shot.kind=="bullet"?.007f:shot.kind=="axe"?.056f:shot.kind=="stone"?.033f:.018f;
            target.surface.Sweep(ref touch,from,from,to,to,radius,false);
            return touch;
        }
        static int ContactZone(int part)=>part==0?1:part>=8&&part<=11?3:part>=4&&part<=7?4:2;
        // In the live film a range check only opens the hit window. Give
        // both blows a chance to land before either reaction cancels a move.
        internal void SettleFilmHits(FighterView l,FighterView r){
            // Compact in place. Both sweeps see the same posed bodies and
            // equipment, even on a simultaneous parry, throw or disarm.
            int accepted=0;
            for(int i=0;i<contacts.Count;i++){
                var hit=contacts[i];
                var source=hit.attacker==left?l:r;
                var target=source==l?r:l;
                var m=hit.attack.technique;
                FilmSurface.Touch touch;
                if(hit.shot!=null){
                    touch=RecordTouch(hit,Flight(hit.shot,source,target));
                    if(touch.gap>0||hit.target.Down)continue;
                    hit.attacker.shots.Remove(hit.shot);
                }else{
                    bool blade=source.BladeAttack(hit.attack);
                    bool disarm=m?.impact==ImpactKind.Disarm;
#if JADE_HDRP
                    if(source.jadeVerified&&!disarm)touch=source.surface.weapon?source.jadeTouch:FilmSurface.Miss;
                    else
#endif
                    if(m!=null)touch=source.MeleeTouch(m,target,hit.target.blocking);
                    else if(blade)touch=target.surface.BladeContact(source.surface,hit.target.blocking);
                    else {
                        // Legacy scripted rehearsal has no technique metadata.
                        contacts[accepted++]=hit;continue;
                    }
                    touch=RecordTouch(hit,touch);
                    // The swept surface already includes weapon and limb radii. A second
                    // reach allowance made visible air score as a hit. Leave only a small
                    // tolerance for the separation between the proxy and the dressed mesh.
                    const float limit=.005f;
                    if(!(touch.gap<=limit)){
                        hit.attack.struck=hit.beat-1;
                        // An exhausted window is an honest miss. Adjust the
                        // next approach rather than scoring at extended range.
                        if(!rehearsal&&hit.attack.age-hit.attack.Beat(hit.beat)>=(hit.attack.key=='a'?1:2)){
                            var side=Side(hit.attacker);
                            side.closeNext=true;
                            if(!disarm)side.measure=System.Math.Max(108,side.measure-4);
                        }
                        continue;
                    }
                }
                source.strikePoint=touch.point;source.hasStrikePoint=true;source.contactGap=touch.gap;
                var actual=hit;
                actual.caught=touch.kind!=FilmSurface.Kind.Body;
                if(!actual.caught)actual.contactZone=ContactZone(touch.part);
                contacts[accepted++]=actual;
            }
            ResolveContacts(accepted,true,false);
            contacts.Clear();
            if(left.hp>0&&right.hp>0)return;
            finished=true;winner=System.Math.Sign(left.hp-right.hp);
            left.blocking=right.blocking=false;
            left.vx=right.vx=0;
        }
    }
    internal sealed partial class FighterView {
        internal Vector3 strikePoint;
        internal float contactGap;
        internal bool hasStrikePoint;
    }
}
