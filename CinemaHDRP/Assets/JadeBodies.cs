using UnityEngine;

namespace Gladiators
{
    // All distances are in metres before the common stage rotation.
    // Build once per completed pose. Candidate offsets never move Unity objects.
    internal sealed class JadeEnvelope
    {
        internal struct Link
        {
            internal Vector3 a, b, centre;
            internal float radius, bound;
        }
        internal readonly Link[] links = new Link[44];
        internal int count;
        internal readonly int[] wrist=new int[2], shin=new int[2], boot=new int[2];
        internal bool shield;
        internal Vector3 board, outward, boss;
        internal float rim, thickness, bossRadius;
        internal void Add(Vector3 a, Vector3 b, float radius)
        {
            links[count++] = new Link { a=a, b=b, centre=(a+b)*.5f, radius=radius,
                bound=(a-b).magnitude*.5f+radius };
        }
    }

    internal sealed partial class FighterView
    {
        internal void FitJadeEnvelope(JadeEnvelope body, FilmSurface other)
        {
            var j = surface.joint;
            var model = root.localToWorldMatrix;
            float s = model.MultiplyVector(Vector3.up).magnitude;
            bool viking = fighter.Rig == 3;
            body.count = 0;
            Vector3 World(Vector3 p) => model.MultiplyPoint3x4(p);
            void Link(Vector3 a, Vector3 b, float r) => body.Add(a,b,r*s);

            // Use fitted garment rings, including the projecting waist and
            // cuirass. Keep the legs independent below the skirt.
            Link(j[9], j[15], .137f);
            Link(j[0], j[2], .177f);
            Link(j[2], j[4], .179f);
            Link(j[6], j[12], .129f);
            if (grid != null && clothing && clothing.enabled)
            {
                for (int row = 6; row < Levels; row += 4)
                {
                    int first = row*AroundBody;
                    Vector3 c = Vector3.zero;
                    for (int i=0; i<AroundBody; i++) c += grid[first+i];
                    c /= AroundBody;
                    for (int i=0; i<AroundBody; i+=AroundBody/4)
                    {
                        Vector3 p = grid[first+i];
                        Vector3 centre = p - (p-c).normalized*.073f;
                        Link(World(centre),World(centre),.111f);
                    }
                }
            }

            // The facial joint is between the eyes, not at the skull centre.
            // These metric anchors follow the actual helmet transform, including
            // the two thin, high wings above the Samurai's kabuto.
            var helmet = dynamicPose ? skull * pose[headIndex] : pose[headIndex];
            Vector3 Head(float x,float y,float z) => World(helmet.MultiplyPoint3x4(new Vector3(x,y,-z)));
            Vector3 jaw = viking ? Head(0,1.574f,.078f) : Head(0,1.514f,.054f);
            Vector3 cap = viking ? Head(0,1.698f,.047f) : Head(0,1.594f,.009f);
            Link(j[4],jaw,.108f);
            Link(jaw,cap,viking?.136f:.129f);
            Link(j[5],jaw,.059f);
            for(int side=0; side<2; side++)
            {
                float sign = side==0 ? -1 : 1;
                if (!viking)
                {
                    Link(Head(sign*.087f,1.641f,.082f),Head(sign*.161f,1.833f,.037f),.027f);
                    Link(Head(sign*.104f,1.569f,-.04f),Head(sign*.117f,1.475f,-.065f),.066f);
                }
                int arm = side==0 ? 12 : 6;
                int hip = arm+3;
                Vector3 shoulder = j[arm], elbow = j[arm+1], wrist = j[arm+2];
                if (armFinish && armFinish.enabled)
                {
                    Vector3 Ring(int row)
                    {
                        int i=(side*Bands+row)*Facets;
                        return World((cuffPoints[i]+cuffPoints[i+Facets/2])*.5f);
                    }
                    var proximal = Ring(0);
                    wrist = Ring(Bands-1);
                    // The actual fitted forearm can be offset from the elbow landmark.
                    Link(elbow,proximal,.086f);
                    Link(proximal,wrist,viking?.083f:.077f);
                }
                else Link(elbow,wrist,.081f);
                Link(shoulder,elbow,.097f);
                Link(shoulder,Vector3.Lerp(shoulder,elbow,.27f),viking?.145f:.123f);
                body.wrist[side]=body.count;
                Link(wrist,sockets[1-side].position,.065f);
                if (plates != null)
                {
                    var panel = plates[side].pos;
                    // Three overlapping shoulder lames, 41 columns by 13 rows.
                    for (int k=0;k<3;k+=2)
                    {
                        int start = (k*13+6)*41;
                        Link(World(panel[start+4]),World(panel[start+36]),.052f);
                    }
                }
                Link(j[hip],j[hip+1],.118f);
                body.shin[side]=body.boot[side]=body.count;
                Link(j[hip+1],j[hip+2],.086f);
                if(shoePose!=null)
                {
                    int heelCount=0,toeCount=0;
                    Vector3 heel=Vector3.zero,toe=Vector3.zero;
                    for(int k=0;k<shoePose.Length;k++)
                    {
                        if(shoeSides[k]!=side || shoeBind[k].y>.052f)continue;
                        if(bootPattern[k].y<.2f){heel+=shoePose[k];heelCount++;}
                        if(bootPattern[k].y>.8f){toe+=shoePose[k];toeCount++;}
                    }
                    if(heelCount>0 && toeCount>0){
                        body.boot[side]=body.count;
                        Link(World(heel/heelCount+Vector3.up*.02f),World(toe/toeCount+Vector3.up*.02f),.064f);
                    }
                }
            }

            body.shield = surface.shield;
            if(!body.shield)return;
            gear.ShieldAxes(out var x,out var y);
            var normal=Vector3.Cross(x,y).normalized;
            // Face the protected side away from the opponent. Do not choose
            // a side from the opponent's head, which may already be inside.
            if(Vector3.Dot(normal,other.origin-surface.origin)<0)normal=-normal;
            body.outward=normal;
            body.board=surface.boss-normal*(.009f*s);
            body.rim=Mathf.Max(x.magnitude,y.magnitude)+.016f*s;
            body.thickness=.02f*s;
            body.boss=surface.boss+normal*(.008f*s);
            body.bossRadius=.087f*s;
        }
    }

    public sealed partial class BattleArena
    {
        readonly JadeEnvelope jadeLeft = new JadeEnvelope();
        readonly JadeEnvelope jadeRight = new JadeEnvelope();

        void PrepareBodies()
        {
            left.FitJadeEnvelope(jadeLeft,right.surface);
            right.FitJadeEnvelope(jadeRight,left.surface);
        }

        static float JadeSegmentGap(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float radius)
        {
            Vector3 u=b-a,v=d-c,w=a-c;
            float uu=u.sqrMagnitude,vv=v.sqrMagnitude,uv=Vector3.Dot(u,v);
            float uw=Vector3.Dot(u,w),vw=Vector3.Dot(v,w);
            float den=uu*vv-uv*uv;
            float s=den>1e-12f?Mathf.Clamp01((uv*vw-vv*uw)/den):0;
            float t=vv>1e-10f?Mathf.Clamp01((vw+uv*s)/vv):0;
            s=uu>1e-10f?Mathf.Clamp01((uv*t-uw)/uu):0;
            return (w+u*s-v*t).magnitude-radius;
        }

        // The reported clearance saturates at 12 cm. Separating bounding
        // spheres cull distant pairs before the finite-segment test.
        static float JadeAgainstBody(JadeEnvelope target,Vector3 a,Vector3 b,
                                     Vector3 centre,float radius,float bound,float best)
        {
            for(int i=0;i<target.count;i++)
            {
                ref var other=ref target.links[i];
                float limit=bound+other.bound+best;
                if(limit<=0 || (centre-other.centre).sqrMagnitude>=limit*limit)continue;
                best=Mathf.Min(best,JadeSegmentGap(a,b,other.a,other.b,radius+other.radius));
            }
            return best;
        }

        float JadeWeaponBody(bool againstLeft,Vector3 a,Vector3 b,float radius) =>
            JadeAgainstBody(againstLeft?jadeLeft:jadeRight,a,b,(a+b)*.5f,radius,
                radius+(b-a).magnitude*.5f,.12f);

        // Signed clearance from a finite capsule to the face and rim.
        // A limb behind a planted board must return to the outward face
        // or escape around its edge. Never reward moving through its back.
        static float JadeBoardLink(JadeEnvelope shield,Vector3 a,Vector3 b,float radius,float best)
        {
            Vector3 n=shield.outward;
            Vector3 p=a-shield.board,d=b-a;
            float z=Vector3.Dot(p,n)-shield.thickness,dz=Vector3.Dot(d,n);
            if(Mathf.Min(z,z+dz)-radius>=best)return best;
            p-=n*(z+shield.thickness); d-=n*dz;
            float dd=d.sqrMagnitude,pd=Vector3.Dot(p,d);
            float closest=dd>1e-10f?Mathf.Clamp01(-pd/dd):0;
            float edge=(p+d*closest).magnitude-shield.rim;
            if(edge-radius>=best)return best;

            // Minimise the convex signed distance along the link. Its
            // one-sided derivative brackets the minimum even across a rim.
            float lo=dz>=0?0:closest,hi=dz>=0?closest:1;
            for(int k=0;k<11 && hi-lo>.0005f;k++)
            {
                float t=(lo+hi)*.5f;
                float length=(p+d*t).magnitude;
                float dr=(pd+dd*t)/Mathf.Max(1e-6f,length);
                float r=length-shield.rim,h=z+dz*t;
                float derivative=r>0 && h>0?r*dr+h*dz:r>h?dr:dz;
                if(derivative>0)hi=t;else lo=t;
            }
            float m=.5f*(lo+hi);
            float radial=(p+d*m).magnitude-shield.rim,plane=z+dz*m;
            float signed=radial>0 && plane>0?Mathf.Sqrt(radial*radial+plane*plane):Mathf.Max(radial,plane);
            return Mathf.Min(best,signed-radius);
        }

        static float JadeAgainstBoard(JadeEnvelope target,JadeEnvelope shield,Vector3 shift)
        {
            if(!shield.shield)return .12f;
            Vector3 boss=shield.boss-shift;
            float best=JadeAgainstBody(target,boss,boss,boss,shield.bossRadius,shield.bossRadius,.12f);
            for(int i=0;i<target.count;i++)
            {
                ref var part=ref target.links[i];
                best=JadeBoardLink(shield,part.a+shift,part.b+shift,part.radius,best);
            }
            return best;
        }

        // Project two finite circular boards onto separating axes. The boss
        // projects beyond the rim plane and receives its own pair of tests.
        static float JadeBoards(JadeEnvelope a,JadeEnvelope b,Vector3 delta)
        {
            if(!a.shield || !b.shield)return .12f;
            Vector3 v=a.board+delta-b.board;
            float Support(JadeEnvelope s,Vector3 n)
            {
                float axis=Mathf.Abs(Vector3.Dot(n,s.outward));
                return s.thickness*axis+s.rim*Mathf.Sqrt(Mathf.Max(0,1-axis*axis));
            }
            float Project(Vector3 axis)
            {
                if(axis.sqrMagnitude<1e-9f)return -100;
                axis.Normalize();
                return Mathf.Abs(Vector3.Dot(v,axis))-Support(a,axis)-Support(b,axis);
            }
            float gap=Mathf.Max(Project(a.outward),Project(b.outward));
            gap=Mathf.Max(gap,Project(Vector3.Cross(a.outward,b.outward)));
            gap=Mathf.Max(gap,Project(Vector3.ProjectOnPlane(v,a.outward)));
            gap=Mathf.Max(gap,Project(Vector3.ProjectOnPlane(v,b.outward)));
            gap=Mathf.Max(gap,Project(v));
            Vector3 x=a.boss+delta,y=b.boss-delta;
            gap=JadeBoardLink(b,x,x,a.bossRadius,gap);
            gap=JadeBoardLink(a,y,y,b.bossRadius,gap);
            return Mathf.Min(gap,(x-b.boss).magnitude-a.bossRadius-b.bossRadius);
        }

        void JadeBodyMetrics(Vector3 delta,out float bodyBody,out float bodyShield,out float shieldShield)
        {
            bodyBody=.12f;
            for(int i=0;i<jadeLeft.count;i++)
            {
                ref var part=ref jadeLeft.links[i];
                bodyBody=JadeAgainstBody(jadeRight,part.a+delta,part.b+delta,
                    part.centre+delta,part.radius,part.bound,bodyBody);
            }
            bodyShield=Mathf.Min(JadeAgainstBoard(jadeRight,jadeLeft,-delta),
                                 JadeAgainstBoard(jadeLeft,jadeRight,delta));
            shieldShield=JadeBoards(jadeLeft,jadeRight,delta);
        }

        float JadeBodyGap(Vector3 delta)
        {
            JadeBodyMetrics(delta,out var body,out var shield,out var boards);
            return Mathf.Min(body,Mathf.Min(shield,boards));
        }
    }
}
