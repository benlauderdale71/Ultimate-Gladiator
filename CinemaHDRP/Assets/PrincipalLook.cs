using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using Object = UnityEngine.Object;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        internal Material PrincipalSkin => FieldModel ? fieldBody.surface.sharedMaterial : skin;
        internal Material RigSkin => skin;
        internal Vector4 PrincipalEyes {
            get {
                if(!FieldModel)return eyes;
                var m=PrincipalSkin;
                var l=m.GetVector("_FieldL");var r=m.GetVector("_FieldR");
                var p=m.GetVector("_Skull")*1000;
                return new Vector4(p.x+l.x,p.x+r.x,p.y+(l.y+r.y)*.5f,p.z+l.z);
            }
        }
        internal float SecondDepth => FieldModel ? PrincipalSkin.GetVector("_Skull").z*1000+
            PrincipalSkin.GetVector("_FieldR").z : otherEye;
        internal float PrincipalSole => shoeCut;
        internal Vector3[] GroomAxes => directions;
        internal Matrix4x4 CollarTop => dynamicPose ? skull * pose[headIndex] : pose[headIndex];
        internal Matrix4x4 CollarBase => dynamicPose ? upper * pose[3] : pose[3];
    }

    // The source rig retains its material references for texture streaming and
    // simulation. Only switch the rendering slots of this performance.
    internal sealed class PrincipalLook : IDisposable
    {
        readonly FighterView actor;
        readonly Shader lit;
        readonly Material bake;
        readonly Dictionary<Renderer, Material[]> slots = new();
        readonly Dictionary<Material, Material> finishes = new();
        readonly Dictionary<Mesh, Vector2[]> savedUV = new();
        readonly Dictionary<Mesh, int[]> savedTriangles = new();
        readonly Dictionary<int,Material> equipment = new();
        readonly List<MeshFilter> dynamicSurfaces = new();
        Mesh groom;
        Mesh collar;
        Vector3[] folds;
        Vector4[] groomDirections;
        readonly List<Object> owned = new();
        readonly RenderTexture[] skinMaps = new RenderTexture[4];
        static readonly string[] maps = { "_BaseColorMap", "_MaskMap", "_NormalMap", "_SubsurfaceMaskMap" };
        Material face, complexion, collarHide;
        Mesh portraitMesh;
        bool complete;

        internal PrincipalLook(FighterView actor)
        {
            this.actor = actor;
            lit = Shader.Find("HDRP/Lit");
            var shader = Resources.Load<Shader>("PrincipalAtlas");
            if (!lit || !shader || !shader.isSupported)
                throw new InvalidOperationException("Missing HDRP character shader or atlas passes.");
            bake = Own(new Material(shader));
            bake.SetFloat("_Rig",actor.fighter.number==17?1:actor.fighter.number==13?3:10);
            bake.SetFloat("_WardrobeRig",actor.fighter.Rig);
            bake.SetFloat("_Identity",actor.fighter.number);
            CostumeFinish.Bind(bake,actor.fighter.number);
            // Transfer the fitted material layout, rather than borrowing the
            // colour response of the animation donor for every expansion rig.
            Material skin=actor.PrincipalSkin;
            bool field=actor.FieldModel;
            bake.SetFloat("_Field", field ? 1 : 0);
            bake.SetVector("_Kit",field?skin.GetVector("_FieldKit"):new Vector4(0,.244f,0,0));
            bake.SetVector("_Cut",field?skin.GetVector("_Cut"):Vector4.zero);
            bake.SetFloat("_Dress",field?skin.GetFloat("_Dress"):0);
            var l=field?skin.GetVector("_FieldL"):Vector4.zero;
            var r=field?skin.GetVector("_FieldR"):Vector4.zero;
            bake.SetVector("_EyeFit",field?new Vector4((l.y-r.y)*.5f,(r.y-l.y)*.5f,l.w,r.w):new Vector4(0,0,1,1));
            bake.SetVector("_Tile",field?Vector4.zero:skin.GetVector("_PortraitTile"));
            bake.SetTexture("_Portrait", Scan("PortraitDetail",768));
            bake.SetTexture("_Relief", Scan("FacialRelief",384));
            bake.SetTexture("_Pores", StudioArt.Map("Pores"));
            string weave = actor.fighter.Rig == 3 ? "Twill" : "Linen";
            bake.SetTexture("_Weave",StudioArt.Map(weave));
            bake.SetTexture("_WeaveNormal",StudioArt.Map(weave+"N"));
            bake.SetTexture("_Leather",StudioArt.Map("Hide"));
            bake.SetTexture("_LeatherN",StudioArt.Map("HideGrain"));
            bake.SetTexture("_Etching",FighterView.DetailRoll());
            bake.SetTexture("_Loom", skin.GetTexture("_Loom"));
        }

        Texture2D Scan(string name, int size)
        {
            var scan = Shader.GetGlobalTexture(name == "PortraitDetail" ? "_PortraitMap" : "_ScanRelief") as Texture2D;
            if (scan) return scan;
            scan = Own(new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                { name = name, wrapMode = TextureWrapMode.Clamp });
            scan.SetPixelData(DesktopAssets.Bytes(name),0);
            scan.Apply(true,true);
            return scan;
        }

        T Own<T>(T item) where T : Object
        {
            owned.Add(item);
            return item;
        }

        internal void Apply()
        {
            if (slots.Count == 0)
                foreach (var r in actor.root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var f = r.GetComponent<MeshFilter>();
                    if (!f || !f.sharedMesh) continue;
                    if (actor.FieldModel && (r.transform==actor.root || r.forceRenderingOff))continue;
                    // The visor is already an HDRP transparent material, owned by FieldBody.
                    if(actor.fighter.number==80 && f.sharedMesh.name=="GIGN curved face shield")continue;
                    var originals = r.sharedMaterials;
                    slots.Add(r, originals);
                    if (actor.fighter.number == 13 && f.sharedMesh.name == "Shield")
                        ChartShield(f.sharedMesh, originals);
                    var applied = (Material[]) originals.Clone();
                    for (int i = 0; i < applied.Length; ++i)
                        if (originals[i]) applied[i] = Convert(originals[i], f);
                    if (f.sharedMesh == portraitMesh && complexion && f.sharedMesh.subMeshCount == 2)
                        applied = new[] { face, complexion };
                    r.sharedMaterials = applied;
                }
            if (face && !actor.FieldModel && complete != actor.FullMaps) FitBody(portraitMesh);
            if (actor.fighter.number==13 && collarHide) FitCollar(collarHide);
            if (groom)
            {
                groom.RecalculateNormals();
                var axes = actor.GroomAxes;
                for (int i = 0; i < axes.Length; i++)
                {
                    var axis = axes[i];
                    groomDirections[i] = new Vector4(axis.x,axis.y,axis.z,1);
                }
                groom.SetTangents(groomDirections);
            }
            foreach (var f in dynamicSurfaces)
                if (f && f.gameObject.activeInHierarchy && f.sharedMesh) f.sharedMesh.RecalculateTangents();
        }

        Material Convert(Material source, MeshFilter filter)
        {
            string name = source.shader.name;
            var mesh = filter.sharedMesh;
            bool clothing = name == "Gladiators/Tailored equipment";
            if (source == actor.PrincipalSkin || clothing || name == "Gladiators/Lamellar" || name == "Gladiators/BootLeather")
                dynamicSurfaces.Add(filter);
            if (!clothing && finishes.TryGetValue(source, out Material cached)) return cached;

            Material result = Own(new Material(lit) { name = actor.fighter.title + " / " + source.name });
            if (!clothing) finishes[source] = result;
            result.SetFloat("_DoubleSidedEnable", 1);
            result.SetFloat("_DoubleSidedNormalMode", 1);
            result.SetFloat("_EnableGeometricSpecularAA", 1);
            result.SetFloat("_SpecularAAScreenSpaceVariance", .12f);
            result.SetFloat("_SpecularAAThreshold", .16f);
            result.SetFloat("_NormalMapSpace", 0);
            result.SetColor("_BaseColor", Color.white);
            if (source == actor.PrincipalSkin)
            {
                face = result;
                portraitMesh=mesh;
                complexion = Complexion();
                FitBody(mesh);
            }
            else if (name == "Gladiators/Lamellar")
                Atlas(result, Texture2D.whiteTexture, 1, 1024);
            else if (name == "Gladiators/Menpo")
            {
                result.SetTexture("_BaseColorMap",source.mainTexture);
                result.SetTexture("_MaskMap",source.GetTexture("_MaskMap"));
            }
            else if (clothing)
            {
                var palette = Textile(mesh);
                bake.SetTexture("_Textile", palette);
                Atlas(result, Texture2D.whiteTexture, 2, 2048);
                Object.Destroy(palette);
            }
            else if (name == "Gladiators/BootLeather")
            {
                // Hedeby supplies an authored leather chart. The other fitted
                // last uses the measured local width and heel-to-toe axis.
                var uv = mesh.uv;
                savedUV[mesh] = (Vector2[])uv.Clone();
                var historic = mesh.uv3;
                if (historic.Length == uv.Length) mesh.uv = historic;
                else
                {
                    for (int i = 0; i < uv.Length; i++) uv[i].x = .5f + uv[i].x*5.6f;
                    mesh.uv = uv;
                }
                Atlas(result,Texture2D.whiteTexture,3,1024);
            }
            else if (name == "Gladiators/Armaments" && source.HasProperty("_Surface"))
                Hardware(source,result);
            else if (name == "Gladiators/Fibres") Groom(mesh,result);
            else
            {
                Color tint = source.HasProperty("_Color") ? source.color : new Color(.22f,.19f,.16f);
                float metal = source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0;
                float polish = source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : .34f;
                result.SetColor("_BaseColor", tint);
                result.SetFloat("_Metallic", metal);
                result.SetFloat("_Smoothness", polish);
            }
            HDMaterial.ValidateMaterial(result);
            return result;
        }

        // The original scan has an opening under the Viking's beard. Tuck
        // a folded leather collar underneath both the mantle and helmet.
        // Interpolate the two posed frames so turning the head does not
        // collapse or shear the collar's cross-section.
        void FitCollar(Material hide)
        {
            const int sides=48, rows=16, stride=sides+1;
            if (!collar)
            {
                folds = new Vector3[stride*(rows+1)];
                var uv = new Vector2[folds.Length];
                var triangles = new List<int>(sides*rows*6);
                for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= sides; i++)
                {
                    int k = j*stride+i;
                    uv[k] = new Vector2(3f*i/sides,(float)j/rows);
                    if (i == sides || j == rows) continue;
                    triangles.Add(k); triangles.Add(k+stride); triangles.Add(k+1);
                    triangles.Add(k+1); triangles.Add(k+stride); triangles.Add(k+stride+1);
                }
                collar = Own(new Mesh { name = "Hedeby collar" });
                collar.MarkDynamic();
                collar.vertices = folds;
                collar.uv = uv;
                collar.SetTriangles(triangles,0,false);
                var leather = Own(new Material(hide) { name = "Smoked leather lining" });
                leather.SetColor("_BaseColor",new Color(.203f,.147f,.113f));
                leather.SetFloat("_SmoothnessRemapMax",.73f);
                leather.SetFloat("_NormalScale",.65f);
                var lining = Own(new GameObject("Fitted collar"));
                lining.transform.SetParent(actor.root,false);
                lining.AddComponent<MeshFilter>().sharedMesh = collar;
                lining.AddComponent<MeshRenderer>().sharedMaterial = leather;
            }
            var chest = actor.CollarBase;
            var skull = actor.CollarTop;
            var edge = chest.MultiplyPoint3x4(new Vector3(0,1.391f,.012f));
            var nape = skull.MultiplyPoint3x4(new Vector3(0,1.576f,.017f));
            var a = chest.rotation;
            var b = skull.rotation;
            for (int j = 0; j <= rows; j++)
            {
                float t = (float)j/rows;
                var frame = Quaternion.Slerp(a,b,Mathf.SmoothStep(0,1,t));
                var centre = Vector3.Lerp(edge,nape,t);
                float flare = (1-t)*(1-t);
                for (int i = 0; i <= sides; i++)
                {
                    float angle = (i % sides)*(Mathf.PI*2/sides);
                    float roll = .004f*Mathf.Sin(25*t+.97f*Mathf.Sin(3*angle));
                    float x = -Mathf.Sin(angle)*(.094f+.052f*flare+roll);
                    float z = Mathf.Cos(angle)*(.108f+.044f*flare+roll);
                    folds[j*stride+i] = centre+frame*new Vector3(x,0,z);
                }
            }
            collar.SetVertices(folds);
            collar.RecalculateNormals();
            collar.RecalculateTangents();
            collar.RecalculateBounds();
        }

        void Groom(Mesh mesh, Material result)
        {
            // The simulation supplies seven points per ribbon. Give each
            // guide its own root pigment and a directional root-to-tip ramp.
            groom = mesh;
            groomDirections = new Vector4[mesh.vertexCount];
            var uv = mesh.uv;
            savedUV[mesh] = (Vector2[])uv.Clone();
            var arc = new List<Vector3>();
            mesh.GetUVs(1,arc);
            int columns = Mathf.NextPowerOfTwo(Mathf.CeilToInt(Mathf.Sqrt(mesh.vertexCount / 7f)));
            var palette = new Texture2D(columns,columns,TextureFormat.RGBAHalf,false,true)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int v = 0; v < mesh.vertexCount; v += 7)
            {
                int row = (v / 7) / columns, col = (v / 7) % columns;
                palette.SetPixel(col,row,new Color(uv[v].x,uv[v].y,arc[v].y,arc[v].z));
                for (int k = v; k < v + 7; k++)
                    uv[k] = new Vector2((col + .5f) / columns,
                        (row + .14f + .72f * Mathf.Clamp01(arc[k].x)) / columns);
            }
            palette.Apply(false,true);
            mesh.uv = uv;
            bake.SetTexture("_Textile", palette);
            bake.SetTexture("_Strands", StudioArt.Map("Strands"));
            bake.SetTexture("_Gloss", StudioArt.Map("Gloss"));
            bake.SetFloat("_Columns", columns);
            Atlas(result,actor.PrincipalSkin.mainTexture,8,columns);
            Object.Destroy(palette);
            result.SetFloat("_MaterialID",2);
            result.SetFloat("_Anisotropy",.43f);
            result.SetFloat("_Smoothness",.34f);
            result.SetFloat("_Metallic",0);
        }

        Material Complexion()
        {
            var template = Resources.Load<Material>("LitVariants/Complexion");
            if (template) return Own(new Material(template) { name = actor.fighter.title + " / Skin" });
            Debug.LogWarning("Missing the Skin diffusion profile. Using standard HDRP Lit on exposed faces.");
            return null;
        }

        // Retain ankle overlap while removing the original shoe underneath.
        // A second submesh on the live skinned surface isolates the face for
        // HDRP diffusion. The armour and weapon materials remain metallic.
        void FitSurfaces(Mesh mesh)
        {
            if (savedTriangles.ContainsKey(mesh)) return;
            var bind = new List<Vector3>();
            mesh.GetUVs(1,bind);
            var original = mesh.triangles;
            var kept = new List<int>(original.Length);
            var exposed = new List<int>();
            var eyes = actor.PrincipalEyes;
            var centre = new Vector3(.5f*(eyes.x+eyes.y), eyes.z, -.5f*(eyes.w+actor.SecondDepth));
            float scale = 64f/Mathf.Max(1,eyes.y-eyes.x);
            float cut = actor.fighter.number == 17 ? -18 : -62;
            for (int i = 0; i < original.Length; i += 3)
            {
                int a = original[i], b = original[i+1], c = original[i+2];
                if (!actor.FieldModel && Mathf.Max(bind[a].y, Mathf.Max(bind[b].y, bind[c].y)) < actor.PrincipalSole) continue;
                var p = ((bind[a]+bind[b]+bind[c])*(1000f/3f)-centre)*scale;
                bool skin = complexion && actor.fighter.number!=41 && Mathf.Abs(p.x) < 65 && p.y > cut && p.y < 38 && p.z > -42 && p.z < 34;
                var target = skin ? exposed : kept;
                target.Add(a); target.Add(b); target.Add(c);
            }
            savedTriangles.Add(mesh, original);
            mesh.subMeshCount = exposed.Count > 0 ? 2 : 1;
            mesh.SetTriangles(kept, 0, false);
            if (exposed.Count > 0) mesh.SetTriangles(exposed,1,false);
            Debug.Log($"Jade: {actor.fighter.title} fitted {exposed.Count/3} facial triangles for HDRP skin diffusion.");
        }

        // Paint and board joints cross the seams between shield wedges.
        void ChartShield(Mesh mesh, Material[] parts)
        {
            var p = mesh.vertices;
            var uv = mesh.uv;
            savedUV[mesh] = (Vector2[])uv.Clone();
            for (int k = 0; k < parts.Length; k++)
            {
                var part = parts[k];
                if (!part || !part.HasProperty("_Surface") || part.GetFloat("_Surface") != 2) continue;
                foreach (int i in mesh.GetTriangles(k))
                    uv[i] = new Vector2(.5f+p[i].x/.8f, .5f+p[i].y/.8f);
            }
            mesh.uv = uv;
            mesh.RecalculateTangents();
        }

        void Hardware(Material source, Material result)
        {
            int finish = Mathf.RoundToInt(source.GetFloat("_Surface"));
            int craft=Mathf.RoundToInt(source.GetVector("_Workshop").x);
            int part = finish == 1 || craft==9 ? 4 : finish == 2 ? 5 :
                finish == 3 || craft==4 || craft==5 || finish==6 ? 7 : 6;
            bool edge = part==7 && source.GetFloat("_Glossiness") > .75f;
            // Separate polished brass, blackened iron, exposed skin, nails and
            // matte polymer. Only pieces of the same finish can share a mask.
            int key=part+10*finish+100*craft+(edge?10000:0);
            if (equipment.TryGetValue(key, out var swatch))
            {
                for (int i = 0; i < 3; i++) result.SetTexture(maps[i], swatch.GetTexture(maps[i]));
            }
            else
            {
                bake.SetFloat("_Honed", edge ? 1 : 0);
                bake.SetVector("_Finish",new Vector4(finish,craft,source.GetFloat("_Metallic"),source.GetFloat("_Glossiness")));
                Atlas(result, source.mainTexture, part, part == 5 ? 1536 : 512);
                equipment.Add(key, result);
                if(finish==5 && !collarHide)collarHide=result;
            }
            var tint = source.color;
            if (part == 7)
            {
                // Dark ferrous pieces still return a substantial specular lobe.
                if(craft!=3 && craft!=4 && craft!=6)
                    tint = Color.Lerp(tint, new Color(.66f,.68f,.71f),craft==5?.21f:.39f);
                if (edge && finish!=6) tint = new Color(.916f,.93f,.95f);
            }
            result.SetColor("_BaseColor",tint);
        }

        void FitBody(Mesh mesh)
        {
            var skin = actor.PrincipalSkin;
            var source = skin.mainTexture;
            bake.SetTexture("_MR", skin.GetTexture("_Metal"));
            bake.SetTexture("_Tangent", skin.GetTexture("_Detail"));
            bake.SetFloat("_OtherEye", actor.SecondDepth);
            bake.SetVector("_Eyes", actor.PrincipalEyes);
            FitSurfaces(mesh);
            var chart = RenderTexture.GetTemporary(2048,2048,16,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            var zones = RenderTexture.GetTemporary(2048,2048,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            try
            {
                var previous=RenderTexture.active;
                bool srgb=GL.sRGBWrite;
                try
                {
                    GL.sRGBWrite=false;
                    Graphics.SetRenderTarget(new[]{chart.colorBuffer,zones.colorBuffer},chart.depthBuffer);
                    GL.Clear(true,true,Color.clear);
                    if(!bake.SetPass(0))throw new InvalidOperationException("Cannot project fitted character atlas.");
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                        Graphics.DrawMeshNow(mesh,Matrix4x4.identity,sub);
                }
                finally { RenderTexture.active=previous; GL.sRGBWrite=srgb; }
#if UNITY_EDITOR
                if(System.IO.File.Exists("Logs/CheckAtlas.flag")){
                    var request=AsyncGPUReadback.Request(chart,0,TextureFormat.RGBAFloat);
                    request.WaitForCompletion();
                    if(request.hasError)Debug.LogError("Jade atlas readback failed for "+actor.fighter.number);
                    else{
                        var texels=request.GetData<Color>();
                        int covered=0, waist=0; float high=0;
                        for(int j=0;j<texels.Length;j+=17){
                            var v=texels[j]; if(v.a<.32f)continue;
                            covered++;high=Mathf.Max(high,v.g);
                            if(v.g>.61f&&v.g<.84f)waist++;
                        }
                        // Some original suits replace the entire torso. Their
                        // remaining skin chart only contains exposed areas.
                        var bind=new List<Vector3>(); mesh.GetUVs(1,bind);
                        int waistIndices=0;
                        foreach(int id in mesh.triangles){
                            if(bind[id].y>.61f&&bind[id].y<.84f)waistIndices++;
                        }
                        Debug.Log($"Jade atlas {actor.fighter.number} covered={covered} waist={waist} waistIndices={waistIndices} height={high:F3}");
                        if(covered<1000 || (waistIndices>300 && waist==0))
                            Debug.LogError("Incomplete fitted body chart for "+actor.fighter.number);
                    }
                }
#endif
                // Run once per atlas bake, never on the animated frames.
                // The bind position and material tag must come from the same
                // covered pixel. Do not let the initial cleared chart bleed
                // through the seams of the face, arms or singlet.
                var edge=RenderTexture.GetTemporary(chart.width,chart.height,0,chart.format,RenderTextureReadWrite.Linear);
                var tags=RenderTexture.GetTemporary(zones.width,zones.height,0,zones.format,RenderTextureReadWrite.Linear);
                try{
                    GL.sRGBWrite=false;
                    chart.wrapMode=zones.wrapMode=edge.wrapMode=tags.wrapMode=TextureWrapMode.Clamp;
                    chart.filterMode=zones.filterMode=FilterMode.Point;
                    edge.filterMode=tags.filterMode=FilterMode.Bilinear;
                    bake.SetTexture("_Textile",zones);
                    bake.SetFloat("_PadRegions",0);
                    Graphics.Blit(chart,edge,bake,2);
                    bake.SetFloat("_PadRegions",1);
                    Graphics.Blit(chart,tags,bake,2);
                    bake.SetTexture("_Body",edge);
                    bake.SetTexture("_Textile",tags);
                    Atlas(face, source, 0, Mathf.Clamp(source.width,2048,4096));
                }finally{
                    RenderTexture.active=previous;GL.sRGBWrite=srgb;
                    RenderTexture.ReleaseTemporary(edge);
                    RenderTexture.ReleaseTemporary(tags);
                }
                if (complexion) HDMaterial.ValidateMaterial(complexion);
                complete = actor.FullMaps;
            }
            finally
            {
                bake.SetTexture("_Body",null);
                bake.SetTexture("_Textile",null);
                RenderTexture.ReleaseTemporary(chart);
                RenderTexture.ReleaseTemporary(zones);
            }
        }

        void Atlas(Material output, Texture tex, int part, int resolution)
        {
            bake.SetFloat("_Part", part);
            var previous = RenderTexture.active;
            bool srgb = GL.sRGBWrite;
            try
            {
                int count = part == 8 ? 1 : part == 0 && complexion ? 4 : 3;
                for (int i = 0; i < count; i++)
                {
                    int size = i == 0 ? resolution : Math.Min(2048,resolution);
                    var format = i == 3 ? RenderTextureFormat.R8 : RenderTextureFormat.ARGB32;
                    var map = Own(new RenderTexture(size,part == 8 ? size * 4 : size,0,format,
                        i == 0 ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear)
                    {
                        name = output.name + " " + maps[i],
                        wrapMode = part == 4 || part == 6 || part == 7 ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                        useMipMap = part != 8, autoGenerateMips = part != 8,
                        anisoLevel = part == 8 ? 1 : 8,
                        filterMode = part == 8 ? FilterMode.Bilinear : FilterMode.Trilinear
                    });
                    bake.SetFloat("_Mode", i);
                    GL.sRGBWrite = map.sRGB;
                    Graphics.Blit(tex, map, bake, 1);
                    if (i < 3) output.SetTexture(maps[i], map);
                    if (part != 0) continue;
                    if (complexion) complexion.SetTexture(maps[i], map);
                    if (skinMaps[i]) Object.Destroy(skinMaps[i]);
                    skinMaps[i] = map;
                }
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = srgb;
            }
        }

        Texture2D Textile(Mesh mesh)
        {
            var palette = new Texture2D(8,8,TextureFormat.RGBA32,false,true)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var uv = mesh.uv;
            savedUV[mesh] = (Vector2[])uv.Clone();
            var panels = new List<Vector4>();
            mesh.GetUVs(1,panels);
            var colours = mesh.colors32;
            var bins = new Dictionary<Color32,int>();
            for (int i = 0; i < uv.Length; i++)
            {
                Vector4 p = panels[i];
                Color32 c = colours[i];
                c.a = (byte)Mathf.RoundToInt(p.z + 8 * p.w);
                if (!bins.TryGetValue(c, out int index))
                {
                    bins.Add(c, index = Math.Min(bins.Count, 63));
                    palette.SetPixel(index % 8, index / 8, c);
                }
                uv[i] = new Vector2((index % 8 + .025f + .95f * Mathf.Clamp01(p.x)) / 8,
                                    (index / 8 + .025f + .95f * Mathf.Clamp01(p.y)) / 8);
            }
            palette.Apply(false,true);
            mesh.uv = uv;
            return palette;
        }

        public void Dispose()
        {
            foreach (var p in slots) if (p.Key) p.Key.sharedMaterials = p.Value;
            foreach (var p in savedUV) if (p.Key) p.Key.uv = p.Value;
            foreach (var p in savedTriangles)
                if (p.Key) { p.Key.subMeshCount = 1; p.Key.SetTriangles(p.Value,0,false); }
            foreach (var item in owned) if (item) Object.Destroy(item);
            owned.Clear();
        }
    }
}
