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
            panorama=new Material(shader);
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
            elapsed=cutTime=axisAngle=0;impactTime=-10;take=0;cutAt=2.65f;sequence=0;
            aim=Vector3.up*1.1f;
            intro=83;laneL=laneR=0;clearanceOffset=Vector3.zero;
            left.surface.valid=right.surface.valid=false;
        }
        void ExitFilm(){
            if(!inFilm)return;
            inFilm=false;location.gameObject.SetActive(false);lens.enabled=false;
            eye.orthographic=true;eye.nearClipPlane=.3f;eye.farClipPlane=24;
            eye.transform.rotation=Quaternion.identity;plate.gameObject.SetActive(true);
            shadowL.gameObject.SetActive(true);shadowR.gameObject.SetActive(true);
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
#if JADE_HDRP
            if(!duel.finished || jadeReference)
#endif
                clearanceOffset=Vector3.MoveTowards(clearanceOffset,Vector3.zero,dt*.42f);
            markL+=clearanceOffset;markR-=clearanceOffset;
        }
        // Costumes and fitted gloves can displace a weapon a final few
        // centimetres after the grip solve. Search the floor plane for the
        // smallest useful separation, then carry it into the next foot plant.
        void RelieveOverlap(){
            var l=left.surface;var r=right.surface;
            if(duel.finished||(!l.weapon&&!r.weapon))return;
            float Clearance(Vector3 delta){
                float gap=1;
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
#if JADE_HDRP
            const float trigger=-.009f, settle=-.005f;
#else
            const float trigger=-.018f, settle=-.011f;
#endif
            if(best>trigger)return;
            Vector3 shift=Vector3.zero;
            for(int i=0;i<7&&best<settle;i++){
                var next=shift;
                // Search around the current plant in both lateral directions.
                // Score the displacement that can actually be applied at the
                // limit, otherwise repeated corrections push into the clamp.
                for(int k=-4;k<=4;k++){
                    var step=shift+Quaternion.AngleAxis(k*36,Vector3.up)*Vector3.left*.014f;
                    if(step.x>.018f||step.sqrMagnitude>.098f*.098f)continue;
                    step=2*(Vector3.ClampMagnitude(clearanceOffset+step*.5f,.104f)-clearanceOffset);
                    float score=Clearance(step);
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
                            test=2*(Vector3.ClampMagnitude(clearanceOffset+test*.5f,.104f)-clearanceOffset);
                            float score=Clearance(test);
                            if(score>best+.0002f){next=test;best=score;}
                        }
                        if(best>settle)break;
                    }
                }
                if(next==shift)break;
                shift=next;
            }
            var newOffset=Vector3.ClampMagnitude(clearanceOffset+shift*.5f,.104f);
            var change=newOffset-clearanceOffset;
            if(change.sqrMagnitude<.000001f)return;
            left.root.localPosition+=change;right.root.localPosition-=change;
            clearanceOffset=newOffset;
            l.Read(left);r.Read(right);
        }
        void ResolvePair(){
            left.surface.Read(left);right.surface.Read(right);
#if JADE_HDRP
            if(!jadeReference)ResolveJadeContact();
            else
#endif
            {
            RelieveOverlap();
            if(!duel.finished){
                left.ClearDressedGuard(right);
                right.ClearDressedGuard(left);
#if JADE_HDRP
                // A wrist adjustment can pivot the far end of a two-handed
                // blade into the torso. Test the final fitted endpoints too.
                RelieveOverlap();
#endif
            }
            }
#if JADE_HDRP
            AuditJadePose();
#endif
            left.hasStrikePoint=right.hasStrikePoint=false;
            if(!duel.PendingFilmHit)return;
            duel.SettleFilmHits(left,right);
            if(!duel.finished)return;
            if(duel.winner>0)wins++;else if(duel.winner<0)losses++;
            result=105;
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
