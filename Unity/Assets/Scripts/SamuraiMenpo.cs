using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Gladiators
{
    internal sealed partial class FighterView
    {
        Menpo menpo;

        // The visor's original rolled edge clears the eye plane by only 4 mm.
        // Raise its front and blend back to the fixed bowl and temple fittings.
        // These coordinates use mm above the eyes and forward of the pupils.
        static float KabutoLift(float x,float y,float z) =>
            17*Ramp(18,74,z)*Ramp(-3,4,y)*Ramp(65,41,y)*Ramp(107,65,Mathf.Abs(x));

        // The original scan includes a closed red wrap and a bare nose. Tuck
        // both under the relief, leaving the eyelids and helmet opening intact.
        // Apply to both the original cage and the dressed preview.
        static Vector3 UnderMenpo(Vector3 delta)
        {
            Vector3 p = delta * 1000;
            float fall = Ramp(1, 17, -p.y) * Ramp(120, 104, -p.y);
            float jaw = Ramp(74, 48, Mathf.Abs(p.x)) * Ramp(40, 8, p.z);
            return Vector3.forward * (.016f * fall * jaw);
        }

        // One rigid shell and one draw, including the gilded inserts. Both
        // pipelines read the same albedo and packed metallic/AO/gloss maps.
        sealed class Menpo
        {
            internal readonly MeshRenderer renderer;
            readonly Mesh shell;
            readonly Material lacquer;
            readonly Texture2D pigment, finish;
            readonly Transform mount;

            // Right half-section measurements in mm from the pupil midpoint.
            // +X lateral, +Y down, +Z out. Contours follow the folded upper rim,
            // nose, swept cheek ridge, snarling lips, cleft chin and return.
            static readonly short[,] sections = {
                {0,5,20,   7,7,13,   14,10,5,  20,13,2,  27,16,1, 34,17,1, 44,15,2, 55,11,-6,  67,6,-23,  74,5,-42},
                {0,6,30,   7,8,23,   14,11,14, 20,14,10, 27,17,8, 34,18,8, 44,16,8, 55,12,1,   67,7,-13,  75,6,-37},
                {0,10,31,  7,12,24,  14,16,14, 20,18,9,  27,21,8, 34,22,9, 44,20,9, 56,16,3,   68,11,-12, 76,11,-36},
                {0,24,42,  7,24,35,  14,25,24, 20,27,16, 27,30,17,34,31,19,45,29,16,56,24,10,  69,18,-6,  77,17,-35},
                {0,35,48,  7,34,43,  14,33,34, 20,34,26, 27,36,18,34,37,14,45,36,11,56,30,5,   68,24,-9,  77,23,-34},
                {0,39,47,  7,38,43,  14,37,34, 20,38,24, 27,40,16,34,41,11,45,40,5, 56,35,-1,  68,29,-13, 77,28,-33},
                {0,45,31,  7,43,27,  14,42,23, 20,42,21, 27,43,20,34,44,15,45,44,7, 56,40,-1,  67,34,-14, 76,32,-32},
                {0,49,28,  7,48,27,  14,47,26, 20,46,25, 27,46,23,34,46,18,44,48,8, 55,44,1,   66,39,-13, 75,37,-32},
                {0,53,32,  7,52,31,  14,52,30, 20,51,28, 27,50,24,34,48,19,43,51,8, 54,49,1,   65,44,-13, 74,41,-32},
                {0,56,19,  7,56,18,  14,56,16, 20,55,15, 27,54,14,34,52,16,42,55,9, 53,54,-1,  64,49,-14, 73,46,-33},
                {0,66,10,  7,66,9,   14,66,8,  20,65,7,  27,64,8, 34,62,12,41,63,6, 52,61,-5,  63,56,-19, 71,51,-36},
                {0,74,15,  7,74,15,  14,75,14, 20,76,12, 27,77,9, 33,76,5, 40,72,0, 50,68,-10, 61,62,-23, 69,56,-38},
                {0,77,23,  7,77,22,  14,78,20, 20,79,16, 26,80,11,32,80,5, 39,77,-2,48,73,-12, 59,67,-26, 67,61,-40},
                {0,81,21,  7,81,21,  14,82,19, 20,83,16, 26,84,11,31,84,5, 38,82,-3,46,78,-13, 57,72,-28, 65,65,-42},
                {0,86,16,  7,86,17,  14,87,16, 20,88,13, 25,89,10,30,89,4, 37,86,-4,44,83,-15, 54,76,-30, 63,69,-43},
                {0,92,22,  7,94,25,  14,96,22, 19,98,18, 24,99,11,29,98,5, 35,95,-5,42,90,-18, 52,82,-32, 60,74,-45},
                {0,105,24, 7,106,24, 13,107,21,18,108,17,23,108,10,28,106,0,33,102,-9,39,97,-21,49,88,-34, 57,79,-46},
                {0,113,13, 7,113,13, 12,113,12,17,113,8, 22,112,3,27,110,-4,32,106,-14,38,100,-24,47,92,-37,55,83,-48},
                {0,112,-7, 6,112,-8, 11,112,-9,16,112,-11,21,111,-14,26,108,-17,31,104,-22,37,99,-30,46,91,-41,53,82,-52}
            };

            static Vector3 Knot(int x, int y)
            {
                y = Mathf.Clamp(y, 0, 18);
                int i = 3 * Mathf.Min(9, Mathf.Abs(x));
                return new Vector3(x < 0 ? -sections[y,i] : sections[y,i], sections[y,i+1], sections[y,i+2]);
            }
            static Vector3 Cubic(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float t) =>
                b + .5f*t*((c-a) + t*((2*a-5*b+4*c-d) + t*(3*(b-c)+d-a)));

            static Vector3 Surface(float u, float v)
            {
                int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
                Vector3 Row(int y) => Cubic(Knot(i-1,y), Knot(i,y), Knot(i+1,y), Knot(i+2,y), u-i);
                return Cubic(Row(j-1), Row(j), Row(j+1), Row(j+2), v-j);
            }

            // The guard and teeth share a texture with a reserved strip at
            // the bottom for the gold. No material changes as the head turns.
            const int Size = 256;
            const float Gold = .9375f;
            // Six points along each ridge of the existing kabuto in bind space.
            // This cap covers holes in the scanned visor without covering skin.
            static readonly float[,] bill = {
                {0,5,77.8f, 17.4f,5,76.9f, 35.2f,5.9f,70.3f, 53,5.9f,62.8f, 68.9f,7.8f,50.6f, 81.1f,9.6f,34.6f},
                {0,16.2f,71.2f, 16.4f,16.2f,69.3f, 34.2f,16.2f,63.7f, 50.2f,16.2f,56.2f, 65.2f,18.1f,44, 76.4f,19,30},
                {0,28.4f,59, 15.5f,28.4f,58.1f, 32.4f,28.4f,52.5f, 47.4f,27.5f,45, 60.5f,27.5f,35.6f, 72,28,21},
                {0,37.8f,44,14.5f,38.7f,42.1f,29.5f,38.7f,37.5f,44.5f,38.7f,30,57,38.7f,20,68,37,9}
            };
            internal static void Geometry(List<Vector3> points, List<Vector2> chart, List<int> faces)
            {
                void Add(Vector3 p, float u, float v)
                {
                    points.Add(new Vector3(p.x,-p.y,-p.z)*.001f);
                    chart.Add(new Vector2(u,v));
                }
                void Quad(int a,int b,int c,int d)
                {
                    faces.Add(a);faces.Add(b);faces.Add(c);
                    faces.Add(b);faces.Add(d);faces.Add(c);
                }
                const int across=90, down=72;
                for(int y=0;y<=down;y++)
                for(int x=0;x<=across;x++)
                {
                    float u=(float)x/across,v=(float)y/down;
                    int a=points.Count;
                    Add(Surface(18*u-9,18*v),u,v*.875f);
                    if(x<across && y<down)Quad(a,a+1,a+across+1,a+across+2);
                }
                // Curved, tapering inserts. Root and tip return into the
                // casting. Squared central teeth flank two long hooked canines.
                void Insert(int side, float x, float y, float z, float width, float length, bool tusk)
                {
                    int start=points.Count;
                    const int sides=12, rings=8;
                    for(int row=0; row<rings; row++)
                    {
                        float t=(float)row/rings;
                        float f=tusk ? 1-t*t : 1-.13f*t-.8f*Ramp(.71f,1,t);
                        float depth=tusk ? 3.7f : 2.5f;
                        for(int k=0;k<sides;k++)
                        {
                            float angle=k*2*Mathf.PI/sides;
                            float dx=Mathf.Sin(angle),dz=Mathf.Cos(angle);
                            if(!tusk){dx=Mathf.Clamp(1.16f*dx,-1,1);dz=Mathf.Clamp(1.16f*dz,-1,1);}
                            float centre=side*(x-(tusk?2.6f*t*t:0));
                            float span=tusk?t:t+.088f*Ramp(.5f,.875f,t);
                            var p=new Vector3(centre+dx*width*f,y+length*span,
                                z+dz*depth*f-(tusk?5*t*t:.55f*t)-side*dx*width*f*x*.016f);
                            Add(p,.5f,Gold+.03125f*(t-.5f));
                            int a=start+row*sides+k,b=start+row*sides+(k+1)%sides;
                            if(row==rings-1){
                                faces.Add(length>0?a:b);faces.Add(length>0?b:a);faces.Add(start+rings*sides);
                            }
                            else if(length>0) Quad(a,b,a+sides,b+sides);
                            else Quad(a,a+sides,b,b+sides);
                        }
                    }
                    Add(new Vector3(side*(x-(tusk?2.6f:0)),y+length,z-(tusk?5:.55f)),.5f,Gold+.015625f);
                    for(int k=1;k<sides-1;k++){
                        faces.Add(start);
                        faces.Add(start+k+(length>0?1:0));
                        faces.Add(start+k+(length>0?0:1));
                    }
                }
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<4;i++)
                    {
                        float x=3.15f+6.3f*i;
                        Insert(side,x,52-i*.35f,26.2f-.010f*x*x,2.91f,8.1f-.2f*i,false);
                        Insert(side,x,78+i*.55f,17.8f-.012f*x*x,2.75f,-5.0f,false);
                    }
                    Insert(side,29,49.6f,20.2f,3.86f,18.4f,true);
                }

                // Gilt lip above a deep indigo lacquered bill. Use the same
                // head frame, pigment strip and material as the lower plates.
                const float brass=.67f, night=.91f, bright=.105f;
                Vector3 Brim(int side,int row)
                {
                    int col=3*Mathf.Abs(side);
                    float x=bill[row,col]*Mathf.Sign(side),y=bill[row,col+1],z=bill[row,col+2];
                    return new Vector3(x,-y-KabutoLift(x,y,z),z);
                }
                int visor=points.Count;
                for(int row=0;row<8;row++)
                for(int side=-5;side<=5;side++)
                {
                    var edge=Brim(side,0);
                    var upper=Brim(side,1);
                    var p=row==0?edge+new Vector3(0,1.3f,-2):
                          row==1?edge+new Vector3(0,1.3f,1):
                          row==2?edge+new Vector3(0,-1,1.9f):
                          row==3?edge+new Vector3(0,-1.7f,1.6f):
                          row==4?upper+new Vector3(0,-.9f,1.8f):
                          row==5?Brim(side,2)+new Vector3(0,-1.5f,2):
                          row==6?Brim(side,3)+new Vector3(0,-1,1):
                          Brim(side,3)+new Vector3(0,-1,-6);
                    Add(p,row<3?brass:night,Gold);
                    int a=visor+row*11+side+5;
                    if(side<5 && row<7)Quad(a,a+11,a+1,a+12);
                }
                // Set the fasteners in the local slope of the brow. The centre
                // lozenge repeats the motif on the crest.
                for(int col=-3;col<=3;col++){
                    if(Mathf.Abs(col)==2)continue;
                    var low=Brim(col,1)+new Vector3(0,-.9f,1.8f);
                    var high=Brim(col,2)+new Vector3(0,-1.5f,2);
                    var centre=Vector3.Lerp(low,high,.3f);
                    var up=(high-low).normalized;
                    var outwards=Vector3.Cross(up,Brim(col+1,1)-Brim(col-1,1)).normalized;
                    var right=Vector3.Cross(outwards,up);
                    float radius=col==0?4.8f:2.2f;
                    int apex=points.Count,segments=col==0?4:10;
                    Add(centre+outwards*1.9f,bright,Gold);
                    for(int k=0;k<segments;k++){
                        float angle=2*Mathf.PI*k/segments;
                        Add(centre+radius*(right*Mathf.Sin(angle)+up*Mathf.Cos(angle))-.45f*outwards,brass,Gold);
                        faces.Add(apex);faces.Add(apex+1+k);faces.Add(apex+1+(k+1)%segments);
                    }
                }
                // A rolled, beaded crest boss with a raised lozenge. The back
                // seats inside the original crest socket at the base of the horns.
                int boss=points.Count;
                const int steps=48;
                void Ring(int row,float radius,float z,float tone,bool diamond=false)
                {
                    for(int i=0;i<steps;i++){
                        float a=i*(2*Mathf.PI/steps),dx=Mathf.Sin(a),dy=Mathf.Cos(a);
                        float r=diamond?radius/(Mathf.Abs(dx)+Mathf.Abs(dy)):radius;
                        float bead=row==3 && (i&1)==1?.74f:0;
                        Add(new Vector3(r*dx,-69-r*dy,z+bead),tone,Gold);
                        int j=boss+row*steps+i,k=boss+row*steps+(i+1)%steps;
                        if(row>0)Quad(j-steps,k-steps,j,k);
                    }
                }
                Ring(0,18,16,night);Ring(1,19,24,night);
                Ring(2,18,28,brass);Ring(3,16,30,bright);
                Ring(4,14,29,brass);Ring(5,13,27,night);
                Ring(6,11,28,night);Ring(7,10,30,brass,true);
                Ring(8,8,32,bright,true);Ring(9,6,31,brass,true);
                int centreIndex=points.Count;
                Add(new Vector3(0,-69,34),bright,Gold);
                for(int i=0;i<steps;i++){
                    faces.Add(centreIndex-steps+i);
                    faces.Add(centreIndex-steps+(i+1)%steps);
                    faces.Add(centreIndex);
                }
            }

            internal static void Paint(Color32[] rgb, Color32[] map)
            {
                uint state=171703;
                for(int y=0;y<Size;y++)
                for(int x=0;x<Size;x++)
                {
                    int i=y*Size+x;
                    float a=Mathf.Abs((x+.5f)*(18f/Size)-9), b=(y+.5f)*(18f/(Size*.875f));
                    // Keep the grain bound to the shell and mip-filter it at fight distance.
                    state=unchecked(1664525u*state+1013904223u);
                    float grain=(state>>24)*(1f/255)-.5f;
                    if(b>18)
                    {
                        if(x>=192){
                            rgb[i]=new Color32(34,36,49,255);
                            map[i]=new Color32(28,246,255,141);
                            continue;
                        }
                        if(x<56||x>=152){
                            float gold=x<56?1:.83f;
                            rgb[i]=new Color32((byte)(252*gold),(byte)(186*gold),(byte)(92*gold),255);
                            map[i]=new Color32(166,255,255,177);
                            continue;
                        }
                        float gilt=.67f+.16f*Ramp(.91f,.94f,(y+.5f)/Size);
                        rgb[i]=new Color32((byte)(249*gilt),(byte)(210*gilt),(byte)(136*gilt),255);
                        map[i]=new Color32(128,255,255,159);
                        continue;
                    }
                    float rim=Mathf.Min(b,Mathf.Min((9-a)*2.4f,18-b));
                    float edge=Ramp(.84f,.39f,rim);
                    float cheek=Ramp(1.8f,3.5f,a)*Ramp(8,6,a)*BellCurve((b-3.2f)*.83f,0);
                    // An arched mouth opening, rolled vermilion lip and
                    // recessed nasal vents follow the raised cheek ridges.
                    float nostril=BellCurve((a-1.43f)/.97f,(b-4.86f+.42f*(a-1.43f))/.49f);
                    float cheekFold=BellCurve((b-4.95f+.37f*(a-4f))/.26f,(a-5.24f)/2.45f);
                    float u=a/5.48f,v=Mathf.Abs(b-10.03f-.19f*u+.5f*u*u)/1.96f;
                    float lip=Mathf.Sqrt(Mathf.Sqrt(u*u*u*u+v*v*v*v));
                    float mouth=Ramp(1.04f,.95f,lip);
                    float black=Mathf.Max(mouth,Ramp(.21f,.41f,nostril));
                    float crease=.22f*BellCurve((b-14)*1.7f,0)+.18f*BellCurve((b-6)*1.6f,0)+.22f*cheekFold;
                    float roll=BellCurve((lip-1.1f)/.078f,0)+.66f*BellCurve((rim-.47f)/.115f,0);
                    float mottling=Mathf.Sin(7.13f*a+4.33f*b)*Mathf.Sin(1.6f*a-8.31f*b);
                    float dye=Mathf.Clamp(.81f+.14f*cheek+.12f*grain-.28f*edge-crease-.23f*Ramp(5.7f,9,a)
                        +.16f*roll+.058f*mottling,.18f,1.25f);
                    float shine=.632f+.13f*grain+.084f*cheek-.23f*crease+.069f*roll+.032f*mottling;
                    rgb[i]=Color32.Lerp(new Color32((byte)(181*dye),(byte)(29*dye),(byte)(32*dye),255),
                        new Color32(16,8,11,255),black);
                    map[i]=new Color32(8,(byte)(255-122*black-111*crease),255,(byte)(255*Mathf.Lerp(shine,.24f,black)));
                }
            }

            internal Menpo(Transform parent)
            {
                var points=new List<Vector3>(9050);
                var uv=new List<Vector2>(9050);
                var indices=new List<int>(52500);
                Geometry(points,uv,indices);
                shell=new Mesh{name="Samurai • menpo"};
                shell.SetVertices(points);shell.SetUVs(0,uv);shell.SetTriangles(indices,0);
                shell.RecalculateNormals();shell.UploadMeshData(false);
                var rgb=new Color32[Size*Size];var map=new Color32[Size*Size];
                Paint(rgb,map);
                Texture2D Swatch(Color32[] colors,bool linear)
                {
                    var t=new Texture2D(Size,Size,TextureFormat.RGBA32,true,linear)
                        {wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4};
                    t.SetPixels32(colors);t.Apply(true,true);
                    return t;
                }
                pigment=Swatch(rgb,false);finish=Swatch(map,true);
                lacquer=new Material(Resources.Load<Shader>("Menpo")){name="Vermilion lacquer and gold"};
                lacquer.mainTexture=pigment;lacquer.SetTexture("_MaskMap",finish);
                var go=new GameObject("Samurai • lacquered face guard");
                mount=go.transform;mount.SetParent(parent,false);
                go.AddComponent<MeshFilter>().sharedMesh=shell;
                renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=lacquer;
            }
            internal void Pose(Matrix4x4 head, Vector3 eyes)
            {
                mount.SetLocalPositionAndRotation(head.MultiplyPoint3x4(eyes),head.rotation);
                mount.localScale=head.lossyScale;
            }
            internal void Release()
            {
                Object.Destroy(shell);Object.Destroy(lacquer);
                Object.Destroy(pigment);Object.Destroy(finish);
            }
        }
    }
}
