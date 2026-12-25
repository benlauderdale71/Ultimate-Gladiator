using UnityEngine;

namespace Gladiators
{
    internal sealed partial class FighterView {
        internal bool jadeVerified;
        internal FilmSurface.Touch jadeTouch;
    }
    public sealed partial class BattleArena
    {
        // Reference mode is used only by the editor's comparative pose test.
        internal bool jadeReference;
        JadeSteel steel;
        int contactSamples, failures, through, eventCount, postFight;
        float maxPair, maxBoard, maxWeapons, maxBlade, maxEdge, maxSweep, maxHold, maxStep, maxOwn, maxOwnSweep;
        Vector3 plantedOffset;
        internal void ResetContacts(){
            // Recasting can retain one principal. A verified pilot strike
            // must never be applied to that fighter's next opponent.
            left.jadeVerified=right.jadeVerified=false;
            left.jadeTouch=right.jadeTouch=default;
            steel=new JadeSteel();
            maxPair=maxBoard=maxWeapons=maxBlade=maxEdge=maxSweep=maxHold=maxStep=maxOwn=maxOwnSweep=0;
            contactSamples=failures=through=eventCount=postFight=0;
        }

        float JadeEdgeGap(FilmSurface edge,FilmSurface target,Vector3 offset,bool againstLeft,bool trial=false){
            if(!edge.weapon)return 1;
            var a=edge.hilt+offset;var b=edge.mid+offset;var c=edge.tip+offset;
            if(trial)steel.TrialPoints(!againstLeft,ref a,ref b,ref c);
            float blade=edge.axe?.065f:.026f;
            float gap=target.Trace(a,b,c,edge.axe,false,true).gap;
            gap=Mathf.Min(gap,JadeWeaponBody(againstLeft,a,b,.023f));
            gap=Mathf.Min(gap,JadeWeaponBody(againstLeft,b,c,blade));
            for(int i=0;i<steel.Parts(!againstLeft);i++){
                steel.Part(!againstLeft,i,out var p,out var q,out float radius);
                gap=Mathf.Min(gap,JadeWeaponBody(againstLeft,p+offset,q+offset,radius));
            }
            return gap;
        }
        internal float TrialBodies(bool refresh=false){
            if(refresh)PrepareBodies();
            var l=left.surface;var r=right.surface;
            return Mathf.Min(JadeEdgeGap(l,r,Vector3.zero,false,true),JadeEdgeGap(r,l,Vector3.zero,true,true));
        }
        float Edges(Vector3 delta){
            var l=left.surface;var r=right.surface;
            return Mathf.Min(JadeEdgeGap(l,r,delta,false),JadeEdgeGap(r,l,-delta,true));
        }
        // Find the smallest step that frees *all* the constrained surfaces.
        // Signed distance along the line between the hips preserves the order
        // of the actors even if a head has gone past the face of the shield.
        void SeparatePair(bool includeEdges,bool sweep=false){
            PrepareBodies();
            if(includeEdges)steel.Sync(left,right);
            float Gap(Vector3 d){
                float feet=JadeBodyGap(d);
                if(!includeEdges)return feet;
                float all=Mathf.Min(feet,Edges(d));
                return sweep?Mathf.Min(all,steel.PairGap(d)):all;
            }
            float start=Gap(Vector3.zero);
            if(start>=-.002f)return;
            var outwards=left.surface.origin-right.surface.origin;
            outwards.y=0;
            if(outwards.sqrMagnitude<.01f)outwards=Vector3.left;
            outwards.Normalize();
            var shift=Vector3.zero;
            float best=start;
            // Prefer moving along the line of engagement. Search to either
            // side for a cheaper correction at a wrist or a sliding rim.
            // Keep all solve passes inside the same stride budget. Reaching
            // a distant clear spot in one tick produces a visible foot jump.
            const float budget=.104f;
            var used=clearanceOffset-plantedOffset;
            for(int direction=0;direction<9;direction++){
                float degrees=direction==0?0:((direction+1)/2)*24*(direction%2==0?-1:1);
                var dir=Quaternion.AngleAxis(degrees,Vector3.up)*outwards;
                if(dir.x>0)continue;
                float along=Vector3.Dot(used,dir);
                float available=2*(Mathf.Sqrt(Mathf.Max(0,budget*budget-used.sqrMagnitude+along*along))-along);
                if(available<.001f)continue;
                float low=0,high=Mathf.Min(available,Mathf.Max(.009f,-start+.004f));
                for(int expand=0;expand<7;expand++){
                    var candidate=dir*high;
                    float gap=Gap(candidate);
                    if(gap>=.002f){
                        for(int j=0;j<6;j++){
                            float test=(low+high)*.5f;
                            if(Gap(dir*test)>=.002f)high=test;else low=test;
                        }
                        candidate=dir*high;
                        if(best<.001f || candidate.sqrMagnitude<shift.sqrMagnitude*.89f){
                            shift=candidate;best=.002f;
                        }
                        break;
                    }
                    if(gap>best){best=gap;shift=candidate;}
                    if(high>=available || (best>=.001f && high>shift.magnitude))break;
                    low=high;high=Mathf.Min(available,high+Mathf.Max(.014f,-gap+.006f,high*.58f));
                }
                if(best>=.001f && shift.sqrMagnitude<.0036f)break;
            }
            if(shift.sqrMagnitude<.000001f)return;
            var corrected=Vector3.ClampMagnitude(clearanceOffset+shift*.5f,.63f);
            var step=corrected-clearanceOffset;
            if(step.x>.001f)return;
            maxStep=Mathf.Max(maxStep,step.magnitude,(corrected-plantedOffset).magnitude);
            left.root.localPosition+=step;right.root.localPosition-=step;
            clearanceOffset=corrected;
            left.surface.Read(left);right.surface.Read(right);
        }

        // Damage uses the same surfaces as separation. A short check cannot
        // hit with the idle blade, nor can a kick land with the planted foot.
        void TestStrike(bool viking){
            var source=viking?left:right;
            var target=viking?right:left;
            var body=viking?jadeLeft:jadeRight;
            var other=viking?jadeRight:jadeLeft;
            var attack=(viking?duel.left:duel.right).attack;
            if(attack==null)return;
            source.jadeVerified=true;
            var hit=new FilmSurface.Touch{gap=1};
            void Try(Vector3 a,Vector3 b,float r){
                var candidate=target.surface.Nearest(a,b,r,false);
                float gap=JadeWeaponBody(!viking,a,b,r);
                if(candidate.kind==FilmSurface.Kind.Body)candidate.gap=Mathf.Min(gap,candidate.gap);
                if(candidate.gap<hit.gap)hit=candidate;
            }
            void Limb(int index){
                var link=body.links[index];
                Try(link.a,link.b,link.radius);
            }
            if(source.BladeAttack(attack)){
                for(int i=viking?2:1;i<steel.Parts(viking);i++){
                    steel.Part(viking,i,out var a,out var b,out float r);
                    Try(a,b,r);
                }
                if(source.JadeIntercept(attack,out var caught))hit=caught;
            }else if(attack.key=='s'){
                for(int s=0;s<2;s++){
                    var shin=body.links[body.shin[s]];
                    if(shin.b.y<.19f && shin.a.y<.60f)continue;
                    Limb(body.shin[s]);Limb(body.boot[s]);
                }
            }else if(body.shield){
                float distance=JadeAgainstBoard(other,body,Vector3.zero);
                hit=target.surface.Nearest(body.boss,body.boss,body.bossRadius,false);
                hit.gap=distance;
                hit.point=source.surface.Disc(hit.point);
            }else{
                for(int s=0;s<2;s++){
                    Limb(body.wrist[s]);
                    int elbow=s==0?13:7;
                    Try(source.surface.joint[elbow],source.surface.joint[elbow+1],.08f);
                }
            }
            source.jadeTouch=hit;
        }
        void ResolveJadeContact(){
            if(steel==null)ResetContacts();
            plantedOffset=clearanceOffset;
            SeparatePair(false);
            if(!duel.finished){
                left.ClearDressedGuard(right);
                right.ClearDressedGuard(left);
            }
            // The hand and steel corrections change dressed endpoints. Check
            // them again before damage, death poses and camera rotation.
            steel.Resolve(duel,left,right);
            SeparatePair(true);
            for(int pass=0;pass<5 && steel.InContact(duel,left,right);pass++){
                steel.Resolve(duel,left,right,false);
                SeparatePair(true,pass>=1);
                // Leave a subsequent swept pass to re-fit a changing bind.
                // Clear the dressed body before searching for a shared step.
                if((pass==1 || pass==3) && steel.InContact(duel,left,right)){
                    steel.FreeBoard(duel,left,right);
                    SeparatePair(true);
                }
            }
            // The opposing blade may have moved the axe back onto the
            // shield on the last pass. Search for a tangent along either
            // rim without allowing the axe to cross the opposing steel.
            if(steel.InContact(duel,left,right) && steel.OwnGap<-.002f){
                steel.UnpinAxe(duel,left,right);
                SeparatePair(true,true);
            }
            // A fitted sleeve can present a different envelope once the
            // actors have stepped apart. Recheck the final dressed surfaces.
            PrepareBodies();
            steel.Sync(left,right);
            if(Edges(Vector3.zero)<-.002f)SeparatePair(true,true);
            if(steel.InContact(duel,left,right)&&Mathf.Max(steel.SteelResidual,steel.ShieldResidual)>.003f){
                steel.HoldParry(duel,left,right);
                SeparatePair(true,true);
            }
            if(steel.KeepSide(duel,left,right,this))SeparatePair(true,true);
            steel.Commit(duel,left,right);
            left.jadeVerified=right.jadeVerified=false;
            if(duel.PendingFilmHit){
                PrepareBodies();
                TestStrike(true);TestStrike(false);
            }
        }

        void AuditJadePose(){
            if(intro>0||steel==null)return;
            PrepareBodies();
            if(jadeReference)steel.Sync(left,right);
            JadeBodyMetrics(Vector3.zero,out float body,out float board,out float shields);
            float edge=Edges(Vector3.zero);
            float gap=Mathf.Min(Mathf.Min(body,board),Mathf.Min(shields,edge));
            if(duel.finished){maxHold=Mathf.Max(maxHold,-gap);postFight++;}
            maxPair=Mathf.Max(maxPair,-body);maxBoard=Mathf.Max(maxBoard,-board);
            maxBlade=Mathf.Max(maxBlade,-edge);
            if(!jadeReference){
                maxOwn=Mathf.Max(maxOwn,-steel.OwnGap);
                maxOwnSweep=Mathf.Max(maxOwnSweep,steel.OwnResidual);
                maxWeapons=Mathf.Max(maxWeapons,-steel.SteelGap);
                maxEdge=Mathf.Max(maxEdge,-steel.ShieldGap);
                maxSweep=Mathf.Max(maxSweep,steel.SteelResidual,steel.ShieldResidual);
                eventCount+=steel.Corrections;
            }
            contactSamples++;
            if(gap<-.02f)failures++;
            if(board<-.03f)through++;
        }
        internal string ContactSummary(){
            return $"reference={jadeReference} poses={contactSamples} holdPoses={postFight} over20mm={failures} boardOver30mm={through} max mm body={1000*maxPair:F1} bodyShield={1000*maxBoard:F1} weaponBody={1000*maxBlade:F1} steel={1000*maxWeapons:F1} weaponShield={1000*maxEdge:F1} axeOwn={1000*maxOwn:F1} sweep={1000*maxSweep:F1} ownSweep={1000*maxOwnSweep:F1} hold={1000*maxHold:F1} step={1000*maxStep:F1} deflections={eventCount}";
        }
    }
}
