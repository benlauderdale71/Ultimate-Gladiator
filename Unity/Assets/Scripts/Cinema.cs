using UnityEngine;
namespace Gladiators {
    public sealed partial class BattleArena {
        Transform location,ring;
        Mesh vault;
        FilmLens lens;
        Material ground,panorama,stone,film;
        float elapsed,cutAt,cutTime,axisAngle,impactTime;
        int take,sequence,previousGrade;
        bool inFilm,previousArt,previousCapture;
        Vector3 aim;
        readonly int[] marks={Shader.PropertyToID("_Step0"),Shader.PropertyToID("_Step1"),Shader.PropertyToID("_Step2"),Shader.PropertyToID("_Step3")};

        void CreateSet(){
            var shader=Resources.Load<Shader>("FilmStage");
            location=Make("Location");
            ground=new Material(shader);ground.SetFloat("_Kind",1);
            stone=new Material(shader);stone.SetFloat("_Kind",2);
            // The opaque floor and gallery occlude most of the sphere. Submit it last
            // within the opaque range so those pixels fail the depth test before shading.
            panorama=new Material(shader){renderQueue=(int)UnityEngine.Rendering.RenderQueue.Geometry+100};
            var floor=Primitive(PrimitiveType.Plane,location,ground,"Fighting surface");
            floor.localScale=new Vector3(2.6f,1,2.6f);
            floor.localPosition=Vector3.down*.012f;
            var horizon=Primitive(PrimitiveType.Sphere,location,panorama,"Panorama");
            horizon.localScale=Vector3.one*25;
            horizon.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            ring=new GameObject("Roman vaulted gallery").transform;
            ring.SetParent(location,false);
            using(var r=StudioArt.Read("Vault")){
                int count=r.ReadInt32(),indices=r.ReadInt32();
                var v=new Vector3[count];var uv=new Vector2[count];var colors=new Color[count];
                for(int i=0;i<count;i++){
                    v[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    colors[i]=Color.white*(r.ReadSingle()<.5f?1:.13f);r.ReadSingle();
                }
                var tri=new int[indices];for(int i=0;i<indices;i++)tri[i]=r.ReadInt32();
                vault=new Mesh{name="Barrel vault",vertices=v,uv=uv,colors=colors,triangles=tri};
                vault.RecalculateNormals();
            }
            for(int i=0;i<20;i++){
                Quaternion q=Quaternion.AngleAxis(i*18,Vector3.up);
                var t=DesktopAssets.Part(ring,"Gallery "+i,vault,stone);
                t.localPosition=q*Vector3.forward*8.18f-Vector3.up*.03f;
                t.localRotation=q*Quaternion.Euler(0,180,0);
                t.localScale=Vector3.one*.528f;
            }
            film=new Material(Resources.Load<Shader>("FilmLens"));
            lens=eye.gameObject.AddComponent<FilmLens>();lens.grade=film;
        }
        void EnterFilm(){
            if(!inFilm){
                previousGrade=grade;previousArt=illustrated;previousCapture=capture;
                // Auto uses the display resolution. Explicit UHD, offline
                // captures and reproducible tests keep the exact UHD target.
                autoFilm=filmAtDisplay=grade==0&&!verifying;
                grade=3;ApplyQuality();illustrated=false;capture=true;
            }
#if JADE_HDRP
            inFilm=true;
#else
            if(!location)CreateSet();
            inFilm=true;location.gameObject.SetActive(true);lens.enabled=true;
            stone.mainTexture=ground.mainTexture=panorama.mainTexture=photo;
            ring.gameObject.SetActive(arena==3||arena==4);
            DressCinemaSet();SetGround();
#endif
            cutSeed=player*13+cpu*31+arena*7;subjectSide=0;actionTime=-10;parry=legStrike=false;
            plate.gameObject.SetActive(false);
            eye.orthographic=false;eye.nearClipPlane=.055f;eye.farClipPlane=36;
            elapsed=cutTime=axisAngle=0;impactTime=-10;take=0;cutAt=2.27f;sequence=0;
            aim=Vector3.up*1.1f;
            intro=83;laneL=laneR=0;clearanceOffset=Vector3.zero;
            left.surface.valid=right.surface.valid=false;
        }
        void ExitFilm(){
            if(!inFilm)return;
            inFilm=false;
#if !JADE_HDRP
            location.gameObject.SetActive(false);lens.enabled=false;
#endif
            eye.orthographic=true;eye.nearClipPlane=.3f;eye.farClipPlane=24;
            eye.transform.rotation=Quaternion.identity;plate.gameObject.SetActive(true);
            shadowL.gameObject.SetActive(true);shadowR.gameObject.SetActive(true);
            autoFilm=filmAtDisplay=false;
            grade=previousGrade;illustrated=previousArt;capture=previousCapture;ApplyQuality();
            left.filmGuard=right.filmGuard=left.filmWear=right.filmWear=0;
        }
        void ReleaseCinema(){
            if(!location)return;
            DisposeCinemaSet();Destroy(earth);Destroy(relief);
            Destroy(vault);Destroy(ground);Destroy(panorama);Destroy(stone);Destroy(film);
        }
        float laneL,laneR,pairFacing;
        Vector3 clearanceOffset;
        Vector3 markL,markR;
        // Step around the opponent rather than orbiting both about a fixed
        // spot. Reorient the hips toward the opponent after a sidestep.
        void PlanPair(float dt){
            elapsed+=dt;
            if(duel.FreeFloor){
                // Render the same two floor points used by the combat clock.
                // Solve weapons in the pair's frame, then StagePair restores world space.
                float u=duel.finished?1:Alpha;
                axisAngle=Mathf.Lerp(duel.wasAxis,duel.Axis,u);
                var inverse=Quaternion.AngleAxis(-axisAngle,Vector3.up);
                Vector3 Local(Duel.GroundPoint before,Duel.GroundPoint now){
                    return inverse*new Vector3(Mathf.Lerp(before.x,now.x,u),0,Mathf.Lerp(before.z,now.z,u));
                }
                pairFacing=0;
                if(!duel.finished)clearanceOffset=Vector3.MoveTowards(clearanceOffset,Vector3.zero,dt*.42f);
                markL=Local(duel.wasL,duel.footL)+clearanceOffset;
                markR=Local(duel.wasR,duel.footR)-clearanceOffset;
                return;
            }
            axisAngle=Mathf.LerpAngle(axisAngle,duel.Axis,1-Mathf.Exp(-6*dt));
            float Lane(Combatant p,float lane){
                if(duel.finished)return lane;
                float side=duel.Pivot(p);
                float slip=duel.Slip(p);
                float speed=side*(.87f+slip*.38f)-lane*(p.attack==null?.78f:1.6f);
                return Mathf.Clamp(lane+speed*dt,-.57f,.57f);
            }
            laneL=Lane(duel.left,laneL);laneR=Lane(duel.right,laneR);
            float x=VisualX(priorL),y=VisualX(priorR);
            float centre=(x+y)*.5f*DrawScale;
            float gap=PositionX(y)-PositionX(x);
            float offset=Mathf.Clamp(laneR-laneL,-.53f*gap,.53f*gap);
            float distance=Mathf.Sqrt(Mathf.Max(0,gap*gap-offset*offset));
            pairFacing=-Mathf.Atan2(offset,distance)*Mathf.Rad2Deg;
            float mid=(laneL+laneR)*.5f;
            markL=new Vector3(centre-distance*.5f,0,mid-offset*.5f);
            markR=new Vector3(centre+distance*.5f,0,mid+offset*.5f);
            if(!duel.finished)
                clearanceOffset=Vector3.MoveTowards(clearanceOffset,Vector3.zero,dt*.42f);
            markL+=clearanceOffset;markR-=clearanceOffset;
        }
        const float ResidualLimit=.306f;
        void ShiftPair(Vector3 next){
            var change=next-clearanceOffset;
            left.root.localPosition+=change;right.root.localPosition-=change;
            clearanceOffset=next;
            left.surface.Read(left);right.surface.Read(right);
        }
        // Costumes and fitted gloves can displace a weapon a final few
        // centimetres after the grip solve. Search the floor plane for the
        // smallest useful separation, then carry it into the next foot plant.
        void RelieveOverlap(bool fitted=false,bool residual=false){
            var l=left.surface;var r=right.surface;
            if(!fitted&&(duel.finished||(!l.weapon&&!r.weapon)))return;
            // Reject a trial step as soon as one surface fails its required
            // separation. Steps used to calculate a distance still evaluate
            // the exact minimum, including both directions of a board catch.
            float Clearance(Vector3 delta,float stop=float.NegativeInfinity){
                float gap=1;
                if(fitted)return l.FittedGap(r,delta,stop);
                if(l.weapon){
                    gap=r.Trace(l.hilt+delta,l.mid+delta,l.tip+delta,l.axe,false,true).gap;
                    if(r.AcrossGuard(l.hilt+delta,l.mid+delta,l.tip+delta))
                        gap=Mathf.Min(gap,r.Trace(l.hilt+delta,l.mid+delta,l.tip+delta,l.axe,false).gap);
                }
                if(r.weapon){
                    gap=Mathf.Min(gap,l.Trace(r.hilt-delta,r.mid-delta,r.tip-delta,r.axe,false,true).gap);
                    if(l.AcrossGuard(r.hilt-delta,r.mid-delta,r.tip-delta))
                        gap=Mathf.Min(gap,l.Trace(r.hilt-delta,r.mid-delta,r.tip-delta,r.axe,false).gap);
                }
                return gap;
            }
            float best=Clearance(Vector3.zero);
            float trigger=fitted?.0002f:-.009f, settle=fitted?.001f:-.005f;
            if(best>trigger)return;
            // Reserve 16 mm per foot only for a trapped grip after the
            // final wrist pass. The fit still searches for the shortest step.
            float limit=fitted?(residual?ResidualLimit:.29f):.104f;
            Vector3 shift=Vector3.zero;
            for(int i=0;i<7&&best<settle;i++){
                var next=shift;
                // Search around the current plant in both lateral directions.
                // Score the displacement that can actually be applied at the
                // limit, otherwise repeated corrections push into the clamp.
                for(int k=-4;k<=4;k++){
                    var step=shift+Quaternion.AngleAxis(k*36,Vector3.up)*Vector3.left*.014f;
                    if(step.x>.018f||step.sqrMagnitude>.098f*.098f)continue;
                    step=2*(Vector3.ClampMagnitude(clearanceOffset+step*.5f,limit)-clearanceOffset);
                    float score=Clearance(step,best);
                    if(score>best){next=step;best=score;}
                }
                if(next==shift&&best<-.037f){
                    // At the middle of a segment the distance field can be
                    // flat, or the two blades can ask for opposing steps.
                    // Try a short arc past the saddle, bounded to the same
                    // 49 mm per performer as the incremental search.
                    for(int ring=1;ring<=3;ring++){
                        for(int k=-3;k<=3;k++){
                            var test=Quaternion.AngleAxis(k*32,Vector3.up)*Vector3.left*(ring*.032f);
                            test=2*(Vector3.ClampMagnitude(clearanceOffset+test*.5f,limit)-clearanceOffset);
                            float score=Clearance(test,best+.0002f);
                            if(score>best+.0002f){next=test;best=score;}
                        }
                        if(best>settle)break;
                    }
                }
                if(next==shift)break;
                shift=next;
            }
            // The nearer edge of a shield and a trapped glove can demand
            // opposing corrections. The local gradient then points into a
            // dead end. Find the shortest clearing step on a fan of escape
            // paths, preferring withdrawal over a wide lateral jump.
            if(fitted&&best<trigger){
                float cost=float.PositiveInfinity;
                for(int i=0;i<=12;i++){
                    int ray=(i+1)/2;
                    float angle=(i%2==0?-1:1)*ray*15;
                    var axis=Quaternion.AngleAxis(angle,Vector3.up)*Vector3.left;
                    float lo=0,hi=.015f;
                    for(int n=0;n<9;n++){
                        Vector3 Test(float x)=>2*(Vector3.ClampMagnitude(clearanceOffset+axis*(.5f*x),limit)-clearanceOffset);
                        var candidate=Test(hi);
                        float gap=Clearance(candidate);
                        if(gap>=settle){
                            for(int j=0;j<6;j++){
                                float mid=(lo+hi)*.5f;
                                if(Clearance(Test(mid),settle)>=settle)hi=mid;else lo=mid;
                            }
                            candidate=Test(hi);
                            float score=candidate.sqrMagnitude*(1+.045f*ray);
                            if(score<cost){cost=score;best=settle;shift=candidate;}
                            break;
                        }
                        if(gap>best){shift=candidate;best=gap;}
                        if(hi>=.34f||hi*hi>=cost)break;
                        lo=hi;hi=Mathf.Min(.34f,hi+Mathf.Max(.012f,-gap+.003f,hi*.56f));
                    }
                }
            }
            // A broad search gets past a saddle between crossed edges.
            // Refine back toward the old plants to avoid moving either
            // foot 7 mm for a contact requiring a fraction of that.
            if(fitted&&best>=settle){
                float lo=0,hi=1;
                for(int k=0;k<7;k++){
                    float t=(lo+hi)*.5f;
                    if(Clearance(shift*t,settle)>=settle)hi=t;else lo=t;
                }
                shift*=hi;
            }
            var newOffset=Vector3.ClampMagnitude(clearanceOffset+shift*.5f,limit);
            var change=newOffset-clearanceOffset;
            if(change.sqrMagnitude<(fitted?.00000001f:.000001f))return;
            ShiftPair(newOffset);
        }
        void ResolvePair(){
            left.surface.Read(left);right.surface.Read(right);
#if JADE_HDRP
            if(PilotPair){
                if(!jadeReference)ResolveJadeContact();
                else{
                    RelieveOverlap();
                    if(!duel.finished){
                        left.ClearDressedGuard(right);
                        right.ClearDressedGuard(left);
                        RelieveOverlap();
                    }
                }
                AuditJadePose();
            }
            else
#endif
            {
                // Solve the two hand frames first. A later wrist adjustment
                // can reintroduce overlap with the first fighter's glove,
                // so only distribute the remaining clearance at the feet
                // once both dressed poses have been read back.
                if(!duel.finished){
                    left.ClearDressedGuard(right,true);
                    right.ClearDressedGuard(left,true);
                }
                RelieveOverlap(true);
                // A glove pinned between the board and a crossing edge can
                // have no clear solution at the original grip position.
                // Retry the wrist in its new frame only for unresolved
                // contacts. Avoid disturbing open exchanges.
                if(!duel.finished){
                    var l=left.surface;var r=right.surface;
                    var a=l.FittedTouch(r);
                    bool retryLeft=a.gap<-.0002f;
                    if(retryLeft)left.ClearDressedGuard(right,true,true);
                    var b=r.FittedTouch(l);
                    bool retryRight=b.gap<-.0002f;
                    if(retryRight)right.ClearDressedGuard(left,true,true);
                    // Opposing wrist adjustments can carry the board. Only
                    // reuse measurements while their two poses are unchanged.
                    if(retryLeft||retryRight)a=l.FittedTouch(r);
                    if(retryRight)b=r.FittedTouch(l);
                    // A shallow catch must not trigger a multi-centimetre
                    // escape. Solve large constraints first, remeasure, then
                    // cap the final rim adjustment to 2 mm per actor. This
                    // pose-only adjustment must not steer the next plant.
                    if(a.gap<-.001f||b.gap<-.001f){
                        RelieveOverlap(true,true);
                        a=l.FittedTouch(r);b=r.FittedTouch(l);
                    }
                    if((a.gap<0||b.gap<0)&&l.TryFineStep(r,a,b,out var step)&&
                       (clearanceOffset+step).sqrMagnitude<=ResidualLimit*ResidualLimit){
                        var plant=clearanceOffset;
                        ShiftPair(plant+step);
                        clearanceOffset=plant;
                    }else if(a.gap<0||b.gap<0){
                        // A wrist behind a board can rule out every safe
                        // step. Resolve the tangent at the weapon instead.
                        if(a.gap<0)left.Gear.SeatRim(left,right,a);
                        if(b.gap<0)right.Gear.SeatRim(right,left,r.FittedTouch(l));
                        if(l.TryBladeExit(r,out var exit)){
                            var plant=clearanceOffset;
                            ShiftPair(plant+exit);
                            clearanceOffset=plant;
                        }
                    }
                }
            }
            left.hasStrikePoint=right.hasStrikePoint=false;
            if(!duel.PendingFilmHit)return;
            duel.SettleFilmHits(left,right);
            if(!duel.finished)return;
            FinishRound();
        }
        readonly Vector4[] castVolumes=new Vector4[14];
        static readonly int CastID=Shader.PropertyToID("_CastVolumes");
        void StagePair(float dt){
            var rotation=Quaternion.Euler(0,axisAngle,0);
            for(int i=0;i<2;i++){
                var t=i==0?left.root:right.root;
                t.localPosition=rotation*t.localPosition;
                t.localRotation=rotation*t.localRotation;
            }
            // FilmSurface records the final skinned anchors before the arena turn.
            // Keep these in world coordinates so switching cameras is continuous.
            for(int side=0;side<2;side++){
                var view=side==0?left:right;
                var body=view.surface;
                var joints=body.joint;
                float scale=view.fighter.stature;
                float build=view.fighter.number==51?1.34f:1;
                void Put(int slot,Vector3 pos,float r){
                    var p=rotation*pos;
                    castVolumes[7*side+slot]=new Vector4(p.x,p.y,p.z,r*scale);
                }
                Put(0,body.origin,1);
                Put(1,Vector3.Lerp(joints[0],joints[3],.34f),.183f*build);
                Put(2,Vector3.Lerp(joints[3],joints[4],.28f),.211f*build);
                Put(3,joints[5],.122f);
                Put(4,Vector3.Lerp(joints[7],joints[8],.66f),.087f);
                Put(5,Vector3.Lerp(joints[13],joints[14],.66f),.087f);
                Put(6,body.boss,body.shield?.268f:0);
            }
            Shader.SetGlobalVectorArray(CastID,castVolumes);
            shadowL.gameObject.SetActive(false);shadowR.gameObject.SetActive(false);
#if !JADE_HDRP
            for(int i=0;i<4;i++){
                var f=(i<2?left:right).Sole(i%2);
                ground.SetVector(marks[i],new Vector4(f.x,f.z,1-Mathf.SmoothStep(0,1,Mathf.Max(0,f.y)/.32f),0));
            }
#endif
        }
    }
    internal sealed partial class FighterView {
        internal float filmGuard,filmWear,filmFeint,filmSlip,filmPivot;
    }
}
