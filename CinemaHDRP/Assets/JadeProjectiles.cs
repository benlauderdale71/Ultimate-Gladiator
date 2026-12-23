using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace Gladiators
{
    public sealed partial class Equipment
    {
        // The held prop is hidden at release. Its authored geometry and the
        // current HDRP materials remain valid until the next recast.
        internal Transform JadeProp => spare;
        internal Vector3 JadeMuzzle {
            get {
                float height = !Pistol ? .084f : number==45 || number==69 || number==112 ? .088f : .078f;
                return grip.TransformPoint(V(0,height,-spare.GetComponent<MeshFilter>().sharedMesh.bounds.min.z));
            }
        }
    }

    public sealed partial class JadePlayer
    {
        // ScreenTest hides the arcade effect sheet. Keep these objects outside
        // its hierarchy, independent of the hand as soon as a weapon leaves it.
        sealed class Flight
        {
            internal readonly Transform root = new GameObject("Jade | flight").transform;
            internal readonly MeshFilter mesh;
            internal readonly MeshRenderer surface;
            internal Projectile shot;
            internal Vector3 release, pivot;

            internal Flight()
            {
                mesh = root.gameObject.AddComponent<MeshFilter>();
                surface = root.gameObject.AddComponent<MeshRenderer>();
                surface.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
            internal void Hide()
            {
                root.gameObject.SetActive(false);
                shot = null;
            }
        }

        readonly List<Flight> flights = new();
        readonly Attack[] lastDischarge = new Attack[2];
        int activeFlights;
        Mesh flareShape;
        Material tracer, flash;

        Flight NextFlight(Projectile shot=null)
        {
            // A flash can disappear while the other fighter's weapon is in
            // flight. Keep that weapon's release point attached to its shot.
            int index = activeFlights;
            while(index<flights.Count && flights[index].shot!=shot) index++;
            if(index==flights.Count && shot!=null){
                index = activeFlights;
                while(index<flights.Count && flights[index].shot!=null) index++;
            }
            if(index==flights.Count) flights.Add(new Flight());
            var f = flights[index];
            flights[index] = flights[activeFlights];
            flights[activeFlights++] = f;
            if(!f.root.gameObject.activeSelf) f.root.gameObject.SetActive(true);
            return f;
        }

        // A tapered core for the flash and a narrower exposure streak for
        // the bullet. Both are in world space so a shield can occlude them.
        void PrepareFlash()
        {
            if(flareShape) return;
            const int sides = 12;
            var points = new Vector3[sides+2];
            var triangles = new int[sides*6];
            points[1] = Vector3.up;
            for(int i=0;i<sides;i++){
                float a = 2*Mathf.PI*i/sides;
                float radius = (i&1)==0 ? 1 : .63f;
                points[i+2] = new Vector3(radius*Mathf.Cos(a),.27f,radius*Mathf.Sin(a));
                int k = i*6, next = 2+(i+1)%sides;
                triangles[k] = 0; triangles[k+1] = i+2; triangles[k+2] = next;
                triangles[k+3] = 1; triangles[k+4] = next; triangles[k+5] = i+2;
            }
            flareShape = new Mesh{name="Jade | flash core",vertices=points,triangles=triangles};
            flareShape.RecalculateNormals();
            flareShape.UploadMeshData(true);
            Material Glow(string name, Color color){
                var m = new Material(Shader.Find("HDRP/Lit")){name=name};
                m.SetColor("_BaseColor",Color.black);
                m.SetColor("_EmissiveColor",color);
                m.SetFloat("_EmissiveExposureWeight",1);
                HDMaterial.ValidateMaterial(m);
                return m;
            }
            flash = Glow("Jade | muzzle",new Color(2850,1110,245));
            tracer = Glow("Jade | tracer",new Color(840,390,93));
        }

        void Flare(Flight f,Material glow,Vector3 start,Vector3 direction,float length,float radius)
        {
            if(f.mesh.sharedMesh != flareShape || f.surface.sharedMaterial != glow){
                f.mesh.sharedMesh = flareShape;
                f.surface.sharedMaterials = new[]{glow};
                f.surface.shadowCastingMode = ShadowCastingMode.Off;
            }
            f.root.SetPositionAndRotation(start,Quaternion.FromToRotation(Vector3.up,direction));
            f.root.localScale = new Vector3(radius,length,radius);
        }

        void SyncProjectiles()
        {
            activeFlights = 0;
            var duel = actors.Match;
            if(!duel.finished){
                ShowFlight(0,duel.left,duel.right);
                ShowFlight(1,duel.right,duel.left);
            }
            for(int i=activeFlights;i<flights.Count;i++)
                if(flights[i].root.gameObject.activeSelf) flights[i].Hide();
        }

        void ShowFlight(int side,Combatant source,Combatant target)
        {
            // A close shot can leave the barrel and settle within the same
            // displayed frame. Cue its flash from the actual release tick.
            var attack = source.attack;
            bool discharge = attack!=null && attack.ranged && attack.key=='e' &&
                source.fighter.distance.kind=="bullet" && attack.age>=attack.hit &&
                attack.age<attack.hit+4 && lastDischarge[side]!=attack;
            if(!discharge && source.projectiles.Count==0) return;
            var actor = actors.Principal(side);
            var prop = actor.Gear.JadeProp;
            if(!prop) return;
            if(discharge && prop.gameObject.activeInHierarchy){
                lastDischarge[side] = attack;
                PrepareFlash();
                var forward = prop.TransformVector(Vector3.back).normalized;
                Flare(NextFlight(),flash,actor.Gear.JadeMuzzle,forward,.146f,.028f);
            }
            var from = actor.root.position;
            var to = actors.Principal(1-side).root.position;
            var lane = Vector3.ProjectOnPlane(to-from,Vector3.up).normalized;
            var normal = Vector3.Cross(lane,Vector3.up);
            // Read the same tick, arc and remaining distance as Duel.Collect.
            // The release height offset decays as the projectile crosses the
            // lane. This also preserves the camera orbit and lateral footwork.
            for(int i=0;i<source.projectiles.Count;i++){
                var z = source.projectiles[i];
                var f = NextFlight(z);
                bool firearm = z.kind=="bullet";
                bool spinning = z.kind=="axe" || z.kind=="stone";
                if(f.shot!=z){
                    if(firearm){
                        PrepareFlash();
                        f.release = actor.Gear.JadeMuzzle;
                    }else{
                        f.mesh.sharedMesh = prop.GetComponent<MeshFilter>().sharedMesh;
                        f.surface.sharedMaterials = prop.GetComponent<MeshRenderer>().sharedMaterials;
                        f.surface.shadowCastingMode = ShadowCastingMode.On;
                        var bounds = f.mesh.sharedMesh.bounds;
                        f.pivot = spinning ? bounds.center : Vector3.up*bounds.max.y;
                        f.root.localScale = prop.lossyScale;
                        f.release = prop.position + lane*(f.pivot.y*f.root.localScale.y);
                    }
                    f.shot = z;
                }
                float travelled = Mathf.Max(0,z.distance-72);
                float remaining = Mathf.Max(0,(target.x-z.x)*z.direction*110);
                float t = travelled/Mathf.Max(1,travelled+remaining);
                var point = Vector3.Lerp(f.release,to-lane*.12f,t);
                point.y = (z.y*110+33)/197 + (1-t)*(f.release.y-(z.startY*110+33)/197);
                var axis = lane*Mathf.Abs(Mathf.Cos(z.angle)) + Vector3.up*Mathf.Sin(z.angle);
                if(firearm){
                    float length = Mathf.Min(.155f,Vector3.Distance(point,f.release));
                    Flare(f,tracer,point-axis*length,axis,length,.0045f);
                }else{
                    var pose = Quaternion.LookRotation(normal,axis);
                    if(spinning) pose = Quaternion.AngleAxis(-29.2f*z.age,normal)*pose*Quaternion.Euler(0,90,0);
                    var offset = pose*Vector3.Scale(f.pivot,f.root.localScale);
                    f.root.SetPositionAndRotation(point-offset,pose);
                }
            }
        }

        void ReleaseProjectiles()
        {
            foreach(var f in flights) if(f.root) Destroy(f.root.gameObject);
            flights.Clear();
            if(flareShape) Destroy(flareShape);
            if(flash) Destroy(flash);
            if(tracer) Destroy(tracer);
        }
    }
}
