using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
            // The selector and the body scan have different poses and lenses.
            // These are art-directed changes to the scan at 64 mm eye spacing,
            // in millimetres. Never stretch the camera image over the mesh.
            readonly struct HeadCut {
                internal readonly int brow,cheek,jaw,chin,length,bridge,crease,scan,crown,build;
                internal HeadCut(int brow,int cheek,int jaw,int chin,int length,int bridge,
                    int crease,int scan,int crown,int build){
                    this.brow=brow;this.cheek=cheek;this.jaw=jaw;this.chin=chin;this.length=length;
                    this.bridge=bridge;this.crease=crease;this.scan=scan;this.crown=crown;this.build=build;
                }
            }
            static HeadCut HeadFor(int n){
                // Brow shelf, malar prominence, gonial width, chin advance and drop,
                // nose projection, cheek hollow, relief plate, crown height, shoulders.
                switch(n){
                    case 2: return new HeadCut( 4, 1,-2, 1, 3,-2, 4, 0, 1, 5); // ATHENIAN HOPLITE
                    case 4: return new HeadCut( 0, 0, 0, 0, 0, 0, 0, 0, 0, 3); // ROMAN GLADIATOR
                    case 6: return new HeadCut( 7, 5, 9, 6, 5, 2, 4, 2,-5, 7); // EGYPTIAN MEDJAY
                    case 7: return new HeadCut( 4, 4, 6, 5, 4, 3, 4, 1, 1, 5); // MACEDONIAN PHALANGITE
                    case 8: return new HeadCut( 3, 3,-3, 5, 3, 5, 3, 1, 4, 4); // CARTHAGINIAN WARRIOR
                    case 9: return new HeadCut( 5, 6, 7, 5, 7, 3, 5, 0, 6, 6); // CELTIC WARRIOR
                    case 10: return new HeadCut( 4, 4,-5, 0, 3, 1, 4, 0, 0, 4); // ASSYRIAN WARRIOR
                    case 11: return new HeadCut( 4, 5, 6, 2, 4,-1, 5, 0, 1, 5); // SCYTHIAN WARRIOR
                    case 12: return new HeadCut( 5, 4, 1, 1, 4, 2, 4, 1, 3, 2); // THRACIAN WARRIOR
                    case 15: return new HeadCut( 3, 3,-4,-2,-4, 1, 4, 0,-4, 6); // KNIGHTS TEMPLAR
                    case 16: return new HeadCut( 2, 6, 9, 5, 6, 4, 6, 1, 2, 7); // TEUTONIC KNIGHT
                    case 18: return new HeadCut( 8, 6, 9, 8, 5, 6, 5, 3,-6, 4); // NINJA
                    case 22: return new HeadCut( 5, 6,-3, 6, 9, 4, 6, 1,-3, 8); // VARANGIAN GUARD
                    case 24: return new HeadCut( 5, 4,-9, 6, 3, 4, 6, 1,-7, 6); // ENGLISH BILLMAN
                    case 28: return new HeadCut( 0, 4, 5, 4, 4, 0, 2, 3, 3, 3); // AZTEC EAGLE
                    case 29: return new HeadCut( 7, 4, 1, 1, 9, 1, 4, 2, 3, 8); // INCA WARRIOR
                    case 30: return new HeadCut( 6, 8,12, 6, 7, 3, 6, 3,-4, 7); // MAYA WARRIOR
                    case 31: return new HeadCut( 7, 5, 8, 6, 7, 3, 4, 3, 2, 4); // APACHE WARRIOR
                    case 32: return new HeadCut( 8, 7,12, 6, 7, 2, 6, 3, 3, 7); // COMANCHE WARRIOR
                    case 33: return new HeadCut( 5, 6, 6, 1, 1, 1, 4, 3, 0, 3); // LAKOTA WARRIOR
                    case 35: return new HeadCut( 6, 7, 9, 7, 4, 4, 3, 2,-3, 9); // HAWAIIAN KOA
                    case 37: return new HeadCut( 7, 6, 8, 3, 6, 2, 4, 2,-4, 4); // MAASAI WARRIOR
                    case 39: return new HeadCut( 4, 5, 6, 5, 6, 2, 5, 0, 5, 6); // CONQUISTADOR
                    case 41: return new HeadCut( 0, 0, 0, 0, 0, 0, 0, 0, 0, 3); // WINGED HUSSAR
                    case 42: return new HeadCut( 4, 6, 3, 6, 5, 1, 5, 0, 0, 5); // SWISS GUARD
                    case 43: return new HeadCut( 6, 7, 2, 5, 4, 2, 7, 2,-6, 3); // CARIBBEAN PIRATE
                    case 44: return new HeadCut( 6, 5, 7, 6, 3, 4, 6, 1, 1, 6); // COSSACK
                    case 45: return new HeadCut( 5, 6, 4, 5, 5,-4, 5, 0, 1, 4); // GUNSLINGER
                    case 46: return new HeadCut( 2, 4, 3, 1,-2,-5, 5, 1,-1, 3); // REVOLUTIONARY SOLDIER
                    case 47: return new HeadCut( 4, 5,10, 7, 4, 3, 5, 0, 1, 7); // BRITISH REDCOAT
                    case 48: return new HeadCut( 2, 6, 6, 5, 2, 3, 5, 1, 1, 4); // IMPERIAL GUARD
                    case 49: return new HeadCut( 8, 7, 4, 9, 6, 6, 9, 1,-5,-3); // SHAOLIN MONK
                    case 50: return new HeadCut( 5, 5,-3, 3, 6, 4, 5, 0,10, 6); // MUAY THAI
                    case 52: return new HeadCut( 7, 8, 6, 9, 5, 4, 7, 3,-2,11); // JUDO MASTER
                    case 53: return new HeadCut( 8, 6, 7, 9, 6, 5, 7, 3, 1, 7); // KARATE MASTER
                    case 54: return new HeadCut( 4, 6, 5, 7, 5, 6, 6, 0,-4, 8); // BRAZILIAN JIU-JITSU
                    case 55: return new HeadCut( 7, 7, 8, 4, 4,-2, 5, 2,-9, 9); // CAPOEIRA
                    case 56: return new HeadCut( 8, 5, 6, 6, 6, 2, 5, 3,-8, 7); // TAEKWONDO
                    case 57: return new HeadCut( 5, 6,10, 9, 8, 5, 5, 0, 5,11); // PANKRATION
                    case 58: return new HeadCut( 7, 5, 7, 8, 9, 6, 6, 1, 4,12); // BARE-KNUCKLE BOXER
                    case 59: return new HeadCut( 6, 6, 5, 1, 6, 1, 5, 0, 7, 9); // CATCH WRESTLER
                    case 60: return new HeadCut( 5, 5, 3, 6, 4, 3, 5, 3,-7, 6); // LETHWEI
                    case 61: return new HeadCut( 6, 6, 3, 6, 6, 1, 6, 1, 1, 6); // WWI DOUGHBOY
                    case 62: return new HeadCut( 2, 2, 4, 0, 4,-3, 2, 0, 2, 4); // BRITISH TOMMY
                    case 63: return new HeadCut( 4, 6, 5, 5, 3,-1, 6, 1, 2, 6); // WWII ARMY RANGER
                    case 64: return new HeadCut( 3, 7, 8, 5, 5, 0, 8, 0, 4, 8); // WWII MARINE RAIDER
                    case 65: return new HeadCut( 4, 5, 7, 4, 6, 3, 6, 1, 0, 7); // BRITISH COMMANDO
                    case 66: return new HeadCut( 4, 4, 2, 1, 3,-3, 6, 1,-2, 5); // RED ARMY SOLDIER
                    case 67: return new HeadCut( 4, 5,-1, 3, 5,-2, 5, 0,-1, 4); // FALLSCHIRMJaGER
                    case 68: return new HeadCut( 5, 5, 6, 4, 6, 3, 4, 3, 3, 5); // JAPANESE IMPERIAL SOLDIER
                    case 69: return new HeadCut( 6, 7,10, 4, 6, 1, 5, 0,-4, 4); // FRENCH RESISTANCE
                    case 70: return new HeadCut( 5, 6, 8, 5, 4,-1, 4, 3, 1, 7); // GURKHA
                    case 72: return new HeadCut( 6, 4, 3, 7, 9, 6, 5, 1, 3, 7); // DELTA FORCE
                    case 73: return new HeadCut( 6, 6, 7, 8,12, 4, 7, 0, 2, 9); // GREEN BERET
                    case 74: return new HeadCut( 4, 6, 6, 5, 3, 0, 6, 0, 2, 5); // ARMY RANGER
                    case 75: return new HeadCut( 4, 7, 5, 4, 5, 4, 7, 0, 1, 7); // MARINE RAIDER
                    case 76: return new HeadCut( 4, 5, 4, 8, 4, 4, 6, 1, 1, 5); // AIR FORCE PARARESCUE
                    case 77: return new HeadCut( 7, 6,10, 7, 8, 5, 6, 1,-7,10); // SAS
                    case 78: return new HeadCut( 5, 6, 8, 5, 6, 3, 5, 0,-6, 5); // SBS
                    case 79: return new HeadCut( 5, 7,10, 6, 8, 2, 7, 1, 1, 7); // SPETSNAZ
                    case 80: return new HeadCut( 4, 6, 5, 3, 4, 4, 7, 1, 2, 7); // GIGN
                    case 81: return new HeadCut( 2, 2, 4, 1, 3, 0, 2, 1, 1, 4); // GSG 9
                    case 82: return new HeadCut( 5, 6, 5, 8,10, 5, 6, 0, 3, 7); // JTF 2
                    case 83: return new HeadCut( 3, 7, 8, 5, 7, 2, 7, 0, 2, 5); // SASR
                    case 84: return new HeadCut( 4, 6, 2, 4, 5, 4, 6, 0, 1, 4); // SAYERET MATKAL
                    case 85: return new HeadCut( 3, 5, 5, 7, 6, 4, 5, 1, 2, 8); // GROM
                    case 86: return new HeadCut( 3, 5, 4, 3, 4, 1, 7, 1, 3, 6); // KSK
                    case 87: return new HeadCut( 6, 6, 6, 6, 6, 2, 5, 0, 1, 6); // MARCOS
                    case 88: return new HeadCut( 4, 5, 8, 4, 4, 1, 4, 1, 2, 5); // PARA SF
                    case 89: return new HeadCut( 3, 5, 3, 1, 3,-1, 6, 0, 3, 4); // BOPE
                    case 90: return new HeadCut( 5, 5, 6, 5, 6, 4, 5, 3, 2, 6); // UDT/SEAL
                    case 91: return new HeadCut( 3, 6, 4, 6, 6, 2, 6, 3, 1, 6); // SPECIAL FORCES GROUP
                    case 92: return new HeadCut( 5, 6,-2, 7, 6, 5, 6, 1,-2, 7); // NZSAS
                    case 93: return new HeadCut( 6, 6, 4, 6, 4, 2, 5, 3, 1, 5); // KOPASSUS
                    case 94: return new HeadCut( 3, 6,10, 6, 7, 2, 5, 1, 1, 6); // COMSUBIN
                    case 95: return new HeadCut( 6, 6, 5, 4, 5, 2, 5, 0, 2, 7); // JaGERKORPSET
                    case 96: return new HeadCut( 3, 4, 5, 1, 3,-3, 4, 3, 1, 5); // FSK
                    case 97: return new HeadCut( 4, 6, 6, 7, 6, 3, 5, 0, 1, 6); // SOG
                    case 98: return new HeadCut( 2, 5, 9, 6, 4, 5, 5, 1, 3, 6); // SPECIAL FORCES BRIGADE
                    case 99: return new HeadCut( 8, 7, 6, 6, 5, 6, 7, 3,-4, 6); // SNOW LEOPARD COMMANDO
                    case 100: return new HeadCut( 5, 5, 7, 6, 5, 2, 6, 0, 2, 7); // SPECIAL SERVICE GROUP
                    case 103: return new HeadCut( 6, 7, 4, 4, 4, 3, 5, 3, 3, 5); // CHEYENNE WARRIOR
                    case 104: return new HeadCut( 6, 7, 6, 4, 6, 4, 6, 3, 2, 7); // KIOWA WARRIOR
                    case 105: return new HeadCut( 9, 7, 9, 7, 8, 6, 8, 3, 1, 9); // SHAWNEE WARRIOR
                    case 106: return new HeadCut( 7, 7, 8, 5, 4, 2, 5, 3,-3, 6); // MOHAWK WARRIOR
                    case 107: return new HeadCut( 6, 6, 7, 1, 2,-2, 8, 1, 1, 4); // CHEROKEE WARRIOR
                    case 108: return new HeadCut( 7, 6,-2, 4, 6, 3, 8, 3,-6, 6); // CHICKASAW WARRIOR
                    case 109: return new HeadCut( 7, 5, 7, 6, 4, 1, 8, 1, 2, 6); // SEMINOLE WARRIOR
                    case 110: return new HeadCut( 8, 6, 8, 8, 7, 5, 6, 3,-1, 5); // BLACKFEET WARRIOR
                    case 111: return new HeadCut( 7, 7, 8, 6, 4, 5, 6, 3,-7, 6); // CROW WARRIOR
                    case 112: return new HeadCut( 6, 7, 5, 3, 5, 2, 7, 3,-5, 8); // PAWNEE WARRIOR
                    case 113: return new HeadCut( 8, 6, 7, 5, 5, 6, 7, 3, 5, 8); // OSAGE WARRIOR
                    case 114: return new HeadCut( 8, 6, 8, 8, 5, 4, 7, 1, 1, 5); // NEZ PERCE WARRIOR
                    default:return default; // Sumo uses its own topology and cloth surface.
                }
            }

            // Sample measured facial depth with the same registration as the
            // studio scans. Retain the donor's primary silhouette and oral seam.
            static float SurfaceDepth(short[] chart,int page,float x,float y){
                x=Mathf.Clamp(x+80,0,159.999f);y=Mathf.Clamp(y+120,0,191.999f);
                int u=(int)x,v=(int)y,index=(page*193+v)*161+u;
                float a=x-u,b=y-v;
                return .01f*((1-b)*((1-a)*chart[index]+a*chart[index+1])
                    +b*((1-a)*chart[index+161]+a*chart[index+162]));
            }
            static float Zone(float a,float b){return Mathf.Exp(-(a*a+b*b));}

            // The source export made translucent wisps into opaque sheets. Work
            // on complete connected shells, welding exact UV seams first. Never
            // cut a triangle out of the continuous scalp, face or garment.
            // Run once on load, before fitting the normals or the cloth solver.
            static int[] FitHeadPieces(int id,int[] indices,Vector3[] vertices,Vector3[] normals,Vector3 skull){
                if(id!=22 && id!=56 && id!=69 && id!=113)return indices;
                var parents=new int[vertices.Length];
                var first=new Dictionary<Vector3,int>();
                int Root(int i){
                    while(i!=parents[i]){
                        parents[i]=parents[parents[i]];
                        i=parents[i];
                    }
                    return i;
                }
                for(int i=0;i<parents.Length;i++){
                    if(!first.TryGetValue(vertices[i],out int anchor))first[vertices[i]]=anchor=i;
                    parents[i]=anchor;
                }
                for(int t=0;t<indices.Length;t+=3){
                    int root=Root(indices[t]);
                    parents[Root(indices[t+1])]=root;
                    parents[Root(indices[t+2])]=root;
                }
                var bounds=new Dictionary<int,Bounds>();
                var population=new Dictionary<int,int>();
                for(int i=0;i<parents.Length;i++){
                    int root=parents[i]=Root(i);
                    var p=vertices[i]-skull;
                    if(!bounds.TryGetValue(root,out var box)){
                        box=new Bounds(p,Vector3.zero);
                        population[root]=0;
                    }
                    box.Encapsulate(p);
                    bounds[root]=box;
                    population[root]++;
                }
                if(id==22){
                    // The imported fan is an independent shell sitting on a
                    // complete scalp. Tuck the base into the crown, round the
                    // sides and keep the part and the scalp's weights intact.
                    foreach(var pair in bounds){
                        var b=pair.Value;
                        if(b.min.y<.136f||b.max.y>.342f||b.size.x<.215f||b.size.x>.265f||
                           b.size.z>.063f||Mathf.Abs(b.center.x)>.022f)continue;
                        var scale=new Vector3(.313f,.417f,1.49f);
                        var middle=skull+b.center;
                        var target=skull+new Vector3(-.0045f,.207f,.002f);
                        for(int i=0;i<parents.Length;i++){
                            if(parents[i]!=pair.Key)continue;
                            var q=Vector3.Scale(vertices[i]-middle,scale);
                            vertices[i]=target+q;
                            var n=normals[i];
                            normals[i]=new Vector3(n.x/scale.x,n.y/scale.y,n.z/scale.z).normalized;
                        }
                    }
                    return indices;
                }
                var remove=new HashSet<int>();
                foreach(var pair in bounds){
                    var b=pair.Value;
                    if(population[pair.Key]>96)continue;
                    var lo=b.min;var hi=b.max;
                    if(id==56 && lo.y>.184f && hi.y<.236f && lo.x>-.089f && hi.x<-.046f &&
                       lo.z>-.018f && hi.z<.048f)remove.Add(pair.Key);
                    if(id==69 && lo.y>-.038f && hi.y<.16f && lo.x>-.20f && hi.x<.20f &&
                       lo.z>-.03f && hi.z<.205f)remove.Add(pair.Key);
                    if(id==113 && lo.y>.146f && hi.y<.269f && lo.x>-.116f && hi.x<.13f &&
                       lo.z>-.17f && hi.z<.09f)remove.Add(pair.Key);
                }
                if(remove.Count==0)return indices;
                var result=new List<int>(indices.Length);
                for(int t=0;t<indices.Length;t+=3){
                    if(remove.Contains(parents[indices[t]]))continue;
                    result.Add(indices[t]);result.Add(indices[t+1]);result.Add(indices[t+2]);
                }
                return result.ToArray();
            }

            // The Osage export has a torn open surface beneath the detached
            // hair cards. Reuse the unreferenced vertices for a closed crown
            // with a tucked lower edge. The source arrays and the baked
            // lighting file keep their existing indices and lengths.
            static int[] RestoreCrown(int[] indices,Vector3[] vertices,Vector3[] normals,Vector3 skull,
                Vector2[] uv,byte[] joints,byte[] weights,int headIndex,out int[] slots){
                const int around=48,rows=14;
                int needed=around*rows+1;
                var used=new bool[vertices.Length];
                foreach(int i in indices)used[i]=true;
                var free=new List<int>(needed);
                int reference=-1;
                float nearest=float.PositiveInfinity;
                var origin=skull+new Vector3(.0095f,.088f,-.126f);
                const float mm=.001046875f;
                for(int i=0;i<vertices.Length;i++){
                    if(!used[i]){
                        if(free.Count<needed&&vertices[i].y>skull.y+.145f)free.Add(i);
                        continue;
                    }
                    var local=(vertices[i]-origin)/mm;
                    var d=(local-new Vector3(-70,53,82)).sqrMagnitude;
                    if(d<nearest){nearest=d;reference=i;}
                }
                slots=free.ToArray();
                if(slots.Length!=needed||reference<0){slots=null;return indices;}
                var tint=uv[reference];
                var centre=origin+mm*new Vector3(7,43,81);
                void Vertex(int k,Vector3 p,Vector3 n){
                    int i=free[k];
                    vertices[i]=centre+mm*p;
                    normals[i]=n.normalized;
                    uv[i]=tint+new Vector2(p.x,p.z)*.000011f;
                    for(int j=0;j<4;j++){
                        joints[i*4+j]=(byte)headIndex;
                        weights[i*4+j]=(byte)(j==0?255:0);
                    }
                }
                for(int row=0;row<rows;row++){
                    float angle=Mathf.PI*.5f*row/rows;
                    float rise=Mathf.Sin(angle),radius=Mathf.Cos(angle);
                    float taper=row==0?.81f:row==1?.94f:1;
                    for(int j=0;j<around;j++){
                        float a=2*Mathf.PI*j/around;
                        float x=Mathf.Cos(a)*radius,z=Mathf.Sin(a)*radius;
                        float wave=1.36f*Mathf.Sin(11*a+row*.59f)+.83f*Mathf.Cos(7*a-row);
                        var p=new Vector3(x*(83+wave)*taper,96*rise+wave*radius,z*(99+wave)*taper);
                        Vertex(row*around+j,p,new Vector3(x/83,rise/96,z/99));
                    }
                }
                Vertex(needed-1,new Vector3(0,96,0),Vector3.up);
                var result=new List<int>(indices.Length+(2*rows-1)*around*3);
                result.AddRange(indices);
                for(int row=0;row<rows;row++)for(int j=0;j<around;j++){
                    int a=row*around+j,b=row*around+(j+1)%around;
                    int top=row==rows-1?needed-1:a+around;
                    result.Add(free[a]);result.Add(free[top]);result.Add(free[b]);
                    if(row==rows-1)continue;
                    result.Add(free[b]);result.Add(free[top]);result.Add(free[b+around]);
                }
                return result.ToArray();
            }

            // Work in the actor's eye frame. Leave eyes and the brows under
            // the brim fixed. These changes move the actual silhouette.
            // The Teutonic scan has a central ridge and a recessed rim at
            // eye level. Blend to a single dome, leaving the ear and lids fixed.
            static float KnightContour(Vector3 p,out Vector3 offset){
                offset=p-new Vector3(0,10,94);
                float temple=Ramp(42,50,Mathf.Abs(p.x))*Ramp(90,52,p.z)*Ramp(24,9,Mathf.Abs(p.y-3));
                return Mathf.Max(Ramp(45,94,p.y),temple*.88f);
            }
            static Vector3 HatAndHair(int id,Vector3 p){
                float x=Mathf.Abs(p.x),y=p.y,z=-p.z;
                if(id==16){
                    float blend=KnightContour(p,out var d);
                    float r=new Vector3(d.x/78,d.y/102,d.z/110).magnitude;
                    return d*(blend*(1/Mathf.Max(.6f,r)-1));
                }
                if(id==69){
                    float crown=Ramp(44,100,y)*Ramp(173,145,y)*Ramp(-241,-166,z);
                    float curl=Ramp(74,122,x)*Ramp(-143,-83,y)*Ramp(64,4,y)*Ramp(-32,-99,z);
                    float wave=Mathf.Sin(y*.106f+.042f*z+1.8f*Mathf.Sign(p.x));
                    float bend=wave+Mathf.Sin(.17f*y+.089f*z)*.44f;
                    float front=Ramp(38,88,z)*Ramp(13,47,y);
                    return new Vector3(-13*crown+curl*(4*bend-.105f*p.x),
                        -4*crown+.074f*p.x*crown+curl*(3*wave-8)+front*7,
                        front*18+curl*(5*bend-8));
                }
                if(y< -10||x>230||z< -305)return Vector3.zero;
                if(id==22){
                    float wrap=Ramp(10,30,y)*Ramp(86,52,y)*Ramp(-88,2,z);
                    return new Vector3(0,0,wrap*11);
                }
                if(id==46||id==47||id==48){
                    float brim=Ramp(23,60,z)*Ramp(10,23,y)*Ramp(109,46,y);
                    if(id==47)brim=Ramp(23,67,z)*Ramp(-7,8,y)*Ramp(89,46,y);
                    if(id==48)brim=Ramp(18,66,z)*Ramp(-10,0,y)*Ramp(86,39,y);
                    float top=Ramp(42,101,y);
                    return new Vector3((id==46?-.061f:.023f)*p.x*top,
                        brim*(id==48?24:12)+top*(id==46?9:-4)+.047f*top*p.x,
                        brim*3-3*top);
                }
                if(id==61||id==62){
                    // Shallow, flared steel brim of the two early field helmets.
                    float breadth=Mathf.Sqrt(x*x+(z+72)*(z+72));
                    float edge=Ramp(94,141,breadth)*Ramp(10,19,y)*Ramp(88,49,y);
                    float plate=Ramp(38,163,y);
                    return new Vector3(edge*.153f*p.x,edge*12-plate*15,-edge*.145f*(z+72));
                }
                if(id==111||id==112){
                    float tied=Ramp(59,133,y)*Ramp(4,-63,z);
                    float twist=Mathf.Sin(.063f*y+.018f*z);
                    return tied*new Vector3((id==111?-.30f:-.11f)*p.x+3*twist,
                        -18*Ramp(125,238,y),.15f*(z+147)+3*twist);
                }
                if(id==113){
                    // Bring protruding remnants of the old crest under the
                    // crown. Scale only the outermost points, never the root.
                    var offset=p-new Vector3(7,43,81);
                    var radial=new Vector3(offset.x/83,offset.y/96,offset.z/99);
                    float r=radial.magnitude;
                    float ease=Ramp(62,95,y)*Ramp(1.01f,1.17f,r);
                    return -offset*(ease*Mathf.Min(.23f,Mathf.Max(0,r-1.01f)/Mathf.Max(.01f,r)));
                }
                if(id==6||id==50||id==52||id==53||id==54||id==55||id==56||id==57||
                   id==59||id==60||id==77){
                    float top=Ramp(51,97,y)*Ramp(-215,-138,z);
                    // Sweep a different crown ridge for each unhelmeted cut.
                    float skew=id==6?-.42f:id==50?.19f:id==52?-.21f:id==53?.56f:id==54?-.61f:.08f;
                    float strand=p.x+skew*(z+45)+.08f*(y-80);
                    float wave=Mathf.Sin(.151f*strand+.069f*z)+.47f*Mathf.Cos(.274f*strand-.119f*z);
                    float ridge=Zone((strand-28*skew)/28,(z+25)/72);
                    float volume=id==50||id==52||id==53||id==55?1:.47f;
                    float front=Ramp(-88,-8,z);
                    return top*volume*new Vector3(4*wave+3*front+skew*8*ridge,
                        6+2.6f*wave+3*front+3.6f*ridge,-front*(5+2.4f*wave+1.4f*ridge));
                }
                return Vector3.zero;
            }
            static Vector3 CranialForm(int id,in HeadCut shape,Vector3 p,short[] scan,short[] charts){
                float x=Mathf.Abs(p.x),y=p.y,z=-p.z;
                float side=p.x/Mathf.Sqrt(p.x*p.x+36);
                if(id==4||id==41){
                    // Full mask. Model the flared guard, helmet bowl and crest
                    // instead of changing facial features under the visor.
                    float bowl=Zone((x-74)/47,(y-34)/68)*Ramp(-182,-75,z);
                    float cheek=Zone((x-59)/39,(y+49)/38)*Ramp(-55,7,z);
                    float top=Ramp(48,200,y);
                    return new Vector3(side*(5*bowl+(id==4?6:3)*cheek)+p.x*top*(id==41?.066f:-.032f),
                        top*(id==41?-17:-8)-3*cheek,-5*bowl-6*cheek);
                }
                float gate=Ramp(-152,-83,y)*Ramp(-157,-72,z)*Ramp(94,54,z);
                // Hair silhouettes stay clear of hats and helmets. A temple
                // fade separates the tied hair from the upper ear.
                float cap=Ramp(30,102,y)*Ramp(-229,-120,z)*Ramp(154,82,x)*Ramp(304,184,y);
                Vector3 change=new Vector3(0,shape.crown*cap,0);
                if(id==55||id==56||id==57||id==60||id==59||id==77){
                    // Break the smooth, uniform bowl of the cropped hair.
                    float wave=Mathf.Sin(.13f*p.x+.053f*z)+.55f*Mathf.Sin(.29f*p.x-.097f*z);
                    // Use the crown, bridge and jaw profile to place the part and
                    // comb direction. Attenuate across the ear and hairline.
                    float flow=(shape.jaw<0?-1:1)*(.22f+.035f*shape.bridge);
                    float part=p.x+flow*z-2.2f*shape.crown;
                    float lockHeight=1.55f*Mathf.Sin(.225f*part+.018f*z);
                    float comb=cap*Ramp(95,68,x)*Ramp(63,29,z);
                    change.x+=comb*flow*4.8f;
                    change.y+=comb*(lockHeight-2.5f*Zone(part/7,(z+22)/97));
                    change.y+=cap*(.038f*p.x+1.7f*wave);
                    change.z-=cap*Ramp(-66,-15,z)*(3+1.1f*wave);
                }
                if(gate<=0||y>64||x>112)return change;
                bool helmet=id<=15&&id!=6&&id!=9||id==28||id==35||id>=46&&id<=48||
                    id>=61&&id<=67&&id!=65||id==72||id>=74&&id<=76||id>=80&&id<=82||
                    id==84||id==85||id==86||id==89||id==90||id==91||id==96||id==97;
                bool whisker=id==2||id==8||id==9||id==10||id==12||id==15||
                    id==22||id==24||id==29||id==43||id==73||id==92;
                // Preserve the cornea and lid registration on both sides.
                float q=x-32;
                float orbit=Ramp(1,3.14f,Mathf.Sqrt(q*q/196+y*y/29));
                float face=gate*orbit*Ramp(helmet?67:96,helmet?46:67,x)*Ramp(helmet?24:59,helmet?10:31,y);
                if(id==28)face*=Ramp(-8,-33,y);
                if(id==16||id==46||id==62||id==81||id==96)face*=Ramp(-3,-23,y);
                if(face<=0)return change;
                float front=Ramp(-52,-12,z);
                float chin=Zone(x/27,(y+84)/21);
                float sideJaw=Zone((x-53)/23,(y+65)/30);
                float cheekbone=Zone((x-40)/20,(y+22)/15);
                float hollow=Zone((x-44)/17,(y+49)/18);
                float nasal=Zone(x/13,(y+25)/23);
                float ridge=Zone((x-23)/22,(y-12-.13f*(x-26))/11);
                float lip=Zone(x/20,(y+59)/6);
                // Lateral cheek and chin planes follow the individual cut.
                // Fade the asymmetry before the eye sockets or lip seal.
                float tilt=side*Mathf.Clamp(shape.bridge*.12f+shape.crease*.09f,-1,1);
                float zygoma=Zone((x-42)/18,(y+26-.25f*(x-42))/10);
                float tendon=Zone((x-46+.23f*(y+52))/8,(y+52)/19);
                float brow=shape.brow*ridge;
                float jawDrop=Ramp(-36,-96,y)*Ramp(-144,-111,y);
                float dx=shape.jaw*sideJaw+.76f*shape.cheek*cheekbone-.63f*shape.crease*hollow;
                float dy=-shape.length*jawDrop+1.19f*cheekbone-.20f*brow*front;
                float h=shape.chin*chin+shape.cheek*cheekbone+brow-.85f*shape.crease*hollow+shape.bridge*nasal;
                // Narrow glabella and nasolabial depressions give the orbital rim
                // and lips moving shadows. Keep the beard volume independent.
                float furrow=Zone((x-18+.41f*(y+37))/5,(y+51)/16);
                h+=front*((1.65f+.54f*tilt)*zygoma-(.73f+.24f*tilt)*tendon);
                dx+=front*(.66f*zygoma+(.84f+.46f*tilt)*tendon);
                dy+=front*tilt*(1.4f*zygoma-.92f*chin);
                h-=.47f*shape.crease*furrow+.29f*shape.brow*Zone(x/5,(y-13)/13);
                // Eye-space millimetres. Separate the alar wing, cheek
                // transition and lower eyelid using the fitted face profile.
                // The orbital mask and lip seal remain the registration frame.
                float wing=Zone((x-13)/7,(y+33)/6);
                float ala=Zone((x-17)/4,(y+35)/9);
                float trough=Zone((x-29)/16,(y+12+.13f*(x-29))/4.8f);
                float lift=Zone((x-36)/19,(y+17)/7);
                float fullness=Mathf.Clamp(.76f+.072f*shape.bridge,.38f,1.33f);
                // Separate the lower lip, chin pad and masseter plane. Shape
                // parameters are sampled from this fighter's fitted profile.
                float fold=Zone(x/15,(y+71+.012f*x*x)/5.5f);
                float pad=Zone(x/19,(y+82)/10);
                float angle=Zone((x-47)/13,(y+62-.35f*(x-45))/17);
                float templeHollow=Zone((x-54)/9,(y-8)/21);
                // Upper lip columns, mouth corner and the brow-to-nose plane.
                  // Keep the mouth seal and the orbital anchors untouched.
                  float column=Zone((x-5)/3.9f,(y+44)/6);
                  float philtrum=Zone(x/3.5f,(y+43)/6.5f);
                  float corner=Zone((x-24)/5,(y+59+.18f*(x-24))/8);
                  float arch=Zone((x-32)/18,(y-17+.21f*(x-32))/6);
                  h+=front*((.53f+.082f*shape.brow)*arch+
                      (whisker?0:(.54f*column-.44f*philtrum)*fullness-(.42f+.063f*shape.crease)*corner));
                  // Oblique cheek plane beneath the orbit and a soft transition
                // from the masseter to the corner of the mouth. Preserve lids.
                float archLine=y+21+.30f*(x-39)-.49f*shape.cheek;
                float cheekRidge=Zone((x-43)/18,archLine/10);
                float under=Zone((x-41)/16,(archLine+14)/11);
                float muscle=Zone((x-54+.20f*(y+55))/13,(y+53)/19);
                float cheekGain=Mathf.Clamp(1+.093f*shape.cheek,.55f,1.55f);
                h+=front*cheekGain*(1.62f*cheekRidge-1.31f*under+.73f*muscle);
                dx+=front*(.82f*cheekRidge+muscle*(1.08f+.10f*shape.jaw));
                if(!whisker){
                    float groove=Zone((x-18+.45f*(y+43))/4.5f,(y+44)/12);
                    h-=front*groove*Mathf.Clamp(.85f+.14f*shape.crease,.37f,1.5f);
                }
                float jawScale=Mathf.Clamp(1+.066f*shape.jaw,.53f,1.45f);
                dx+=jawScale*(1.28f*angle-.92f*templeHollow);
                h+=front*jawScale*(1.45f*pad-.95f*fold-.61f*templeHollow+.74f*angle);
                dy-=front*.59f*jawScale*pad;
                dx+=front*(.94f*fullness*wing-.51f*ala);
                h+=front*(1.44f*fullness*wing-.86f*ala+(.47f+.046f*shape.cheek)*lift
                    -(.51f+.059f*shape.crease)*trough);
                if(whisker){
                    float beard=Ramp(-29,-68,y)*Ramp(99,55,x);
                    h=Mathf.Lerp(h,.6f*shape.chin-.16f*shape.crease*hollow,beard);
                    dx+=beard*(shape.jaw>0?2:-2)*Ramp(27,76,x);
                }else{
                    dy-=.39f*shape.crease*Zone((x-21)/10,(y+57)/11);
                    dx+=.26f*shape.cheek*Zone((x-14)/6,(y+34)/8);
                }
                float weight=front*Ramp(56,35,x)*Ramp(27,15,y)*Ramp(-94,-73,y)*(1-.88f*lip);
                if(whisker)weight*=Ramp(-47,-23,y);
                if(weight>0){
                    float u=p.x*(1-.014f*shape.cheek*nasal),v=y+.19f*shape.length*chin;
                    float plate=SurfaceDepth(charts,shape.scan,u,v);
                    float depth=SurfaceDepth(scan,0,u,v);
                    float error=Mathf.Lerp(depth,plate,.47f)-z;
                    // Do not pull a projecting helmet or a recessed mouth wall
                    // onto the face. Retain the fighter's own major planes.
                    h+=weight*Ramp(29,13,Mathf.Abs(error))*Mathf.Clamp(.38f*error,-4.5f,4.5f);
                }
                return change+face*new Vector3(side*dx,dy,-front*h);
            }
            // Work in the eye frame, beyond the face mask. These beards are
            // part of the scan, so the field must fade back out at the cloak
            // and gorget, including across texture islands on the same lock.
            static Vector3 GroomField(int id,Vector3 p){
                float x=Mathf.Abs(p.x),y=p.y,z=-p.z;
                if(x>188||y< -263||z< -244)return Vector3.zero;
                if(y>32){
                    if(id==9){
                        // Celtic forelock swept across the brow.
                        float cap=Ramp(32,99,y)*Ramp(-198,-89,z);
                        float crest=Zone((p.x-9)/42,(z+36)/47);
                        float wave=Mathf.Sin(.194f*p.x+.098f*z)+.53f*Mathf.Sin(.34f*p.x-.15f*z);
                        return cap*new Vector3(12+.026f*p.x,8*crest+2.8f*wave-6,-11*crest-2*wave);
                    }
                    if(id==12){
                        // The tips of the Thracian fur cap flare out from
                        // the bowl. Broaden the tufts and round both ends.
                        float tip=Ramp(101,200,y)*Ramp(21,53,x);
                        float tuft=Ramp(100,151,y)*Ramp(-178,-99,z)*Ramp(-10,-49,z)*Ramp(21,53,x);
                        float s=Mathf.Sign(p.x);
                        return new Vector3(tuft*(.22f*(p.x-65*s)+1.3f*Mathf.Sin(.25f*y))-12*s*tip,
                            -24*tip+1.24f*tuft*Mathf.Sin(.27f*p.x),-.24f*tuft*(z+90));
                    }
                    return Vector3.zero;
                }
                if(y> -27)return Vector3.zero;
                float close=id==24?1:id==22?.75f:id==10?.68f:id==12?.57f:.48f;
                float outer=Ramp(188,106,x);
                float neck=Ramp(-93,-18,z)*Ramp(-263,-161,y);
                float beard=Ramp(-27,-83,y)*neck*outer;
                float tipWeight=Ramp(-75,-170,y);
                float side=Ramp(12,74,x);
                // Keep a fuller centre below the lip and shape the lower
                // edge in cascades whose ridges converge toward the tip.
                float lockX=p.x*(1+.0017f*(-y-90))+.064f*y+3*Mathf.Sin(.073f*y);
                float lockHeight=Mathf.Sin(.257f*lockX)+.58f*Mathf.Cos(.46f*lockX+.056f*y);
                float pull=id==9?6:id==8?14:id==10?20:id==12?12:id==22?20:22;
                float taper=id==9?1-.66f*tipWeight:1+.22f*tipWeight;
                float dx=-Mathf.Sign(p.x)*pull*side*taper+.64f*lockHeight;
                float dy=(id==24?13:id==12?16:id==9?10:8)*tipWeight+close*side*5
                       +2.3f*lockHeight*tipWeight;
                float dz=close*(side*7-3)+tipWeight*(id==24?-4:3)-1.8f*lockHeight;
                if(id==24){
                    // Break the broad jaw into two swept, tapered locks.
                    float jaw=Ramp(-55,-138,y);
                    float cleft=Ramp(23,3,x)*jaw;
                    // Bring the cheek shelf into the lower mandible. Fade the
                    // adjustment below the lip, clear of the eye and ear.
                    float temple=Ramp(-32,-67,y)*Ramp(-184,-121,y);
                    dx-=Mathf.Sign(p.x)*side*(jaw*10+temple*8);
                    dy+=temple*side*5;
                    dy+=jaw*(side*9+3.2f*lockHeight)+6*cleft;
                    dz+=jaw*(5*side-1.7f*lockHeight)+4*cleft;
                }
                return beard*new Vector3(dx,dy,dz);
            }

            static Vector3 ShoulderForm(int id,in HeadCut shape,Vector3 p,Vector3 pivot){
                // Shape deltoid and rib volume. The fingers, elbow, hem and
                // collar attachments remain at their original locations.
                float x=Mathf.Abs(p.x),y=p.y-pivot.y,z=p.z-pivot.z;
                if(x>.437f||Mathf.Abs(z)>.314f||y<-.351f||y>.124f)return Vector3.zero;
                float mask=Ramp(.437f,.33f,x)*Ramp(.314f,.211f,Mathf.Abs(z))*Ramp(-.351f,-.206f,y)*Ramp(.124f,.026f,y);
                float shoulder=Zone((x-.224f)/.093f,(y+.011f)/.103f);
                float ribs=Zone((x-.104f)/.13f,(y+.123f)/.114f);
                float neck=Zone((x-.095f)/.055f,(y-.046f)/.086f);
                // Shape the deltoid and rib cage separately while leaving sockets fixed.
                float gain=.001f*shape.build*mask;
                shoulder*=1f+.035f*shape.jaw;
                if(id>=71&&id<=100)
                    shoulder+=Mathf.Clamp(.071f*shape.cheek,-.25f,.25f)*Zone((x-.189f)/.069f,(y+.025f)/.057f);
                ribs*=1f+.045f*shape.cheek;
                neck*=1f+.04f*shape.length;
                // Ease from the neck into the clavicle and blade of the scapula.
                // Use the fitted head and build coefficients, never a rig-wide scale.
                float clavicle=Zone((x-.132f)/.097f,(y+.012f+.17f*x)/.034f);
                float blade=Zone((x-.143f)/.079f,(y+.089f)/.106f);
                // Taper the lower ribs into the oblique. Broader builds get a
                // deeper lateral plane without changing shoulder attachments.
                float flank=Zone((x-.148f)/.062f,(y+.207f+.26f*(x-.148f))/.092f);
                float sternum=Zone(x/.034f,(y+.113f)/.108f);
                float ribsDepth=flank*(.0019f+.00032f*Mathf.Clamp(shape.build,-3,3))-.0017f*sternum;
                float relief=mask*(.0028f*clavicle+.0031f*blade+ribsDepth)*Ramp(.027f,.127f,Mathf.Abs(z));
                // Diagonal strain across the deltoid and sleeve with a wider
                  // crease on padded uniforms. Fade out before the arm seam.
                  float wrap=Zone((x-.244f)/.077f,(y+.054f)/.094f);
                  float bias=shape.length*.18f+shape.jaw*.066f;
                  float fold=Mathf.Sin((y+.32f*x)*96f+z*23f+bias);
                  float thickness=id>=71&&id<=100?.0023f:.0013f;
                  relief+=mask*wrap*thickness*fold*Ramp(.022f,.096f,Mathf.Abs(z));
                  // Cloth pulls from the axilla toward the waist. Keep the
                  // shoulder seam and centre of the chest independent.
                  float seam=Zone((x-.158f+.24f*(y+.16f))/.068f,(y+.164f)/.083f);
                  float tension=(y+.48f*x+.09f*z)*79+bias+shape.build*.15f;
                  relief+=mask*seam*thickness*Ramp(.031f,.107f,Mathf.Abs(z))*
                      (Mathf.Sin(tension)+.38f*Mathf.Sin(2*tension+.4f));
                  // Back yoke drapes toward the middle, with a paired return
                  // fold across the shoulder blade and a shallower front seam.
                  float slack=Mathf.Clamp(.84f-.054f*shape.build,.51f,1.16f);
                  float crease=(y+.052f-.41f*(x-.16f)+.82f*(x-.16f)*(x-.16f))/.017f;
                  float dart=Zone((x-.156f)/.097f,crease)-.72f*Zone((x-.15f)/.091f,crease+1.41f);
                  relief+=mask*slack*dart*Ramp(.042f,.112f,Mathf.Abs(z))*(z>0?.0034f:.0016f);
                  // Front and back have distinct load paths. Keep displacement
                  // continuous across coincident armour and garment UV borders.
                  float bulk=Ramp(-4,6,shape.build);
                  float chest=Zone((x-.097f)/.083f,(y+.116f-.18f*x)/.061f);
                  float lowerEdge=Zone((x-.102f)/.094f,(y+.172f-.25f*x)/.024f);
                  float scapula=Zone((x-.136f+.19f*(y+.13f))/.062f,(y+.105f)/.091f);
                  float spine=Zone(x/.032f,(y+.132f)/.148f);
                  float ventral=(.0038f+.0032f*bulk)*chest-.0021f*lowerEdge;
                  float dorsal=(.004f+.002f*bulk)*scapula-.0027f*spine;
                  relief+=mask*Ramp(.036f,.109f,Mathf.Abs(z))*(z<0?ventral:dorsal);
                  var contour=new Vector3(0,relief*.27f,relief*Mathf.Sign(z)*(1+.06f*shape.cheek));
                return contour+gain*new Vector3(p.x/.218f*(shoulder+.68f*neck+.31f*ribs),
                    .64f*shoulder+.28f*neck,z/.144f*(.72f*ribs+.64f*shoulder));
            }

            // The boxer scan has two narrow cords but no linen underneath.
            // Follow the centre of each wrist between the forearm and thumb
            // root. The wrap ends before the metacarpals and finger joints.
            static Vector3 BoxerBinding(Vector3 p){
                float x=Mathf.Abs(p.x);
                if(x<=.587f||x>=.708f||p.y<1.3f)return Vector3.zero;
                float thickness=Ramp(.587f,.612f,x)*Ramp(.708f,.694f,x);
                float centre=.056f-.011f*Ramp(.61f,.696f,x);
                var radial=new Vector3(0,p.y-1.38f,p.z-centre);
                return radial.normalized*(.0038f*thickness);
            }

            // The monk presents the whole palm. In this scan the knuckle row
            // runs diagonally across the back of each hand. Follow its four
            // metacarpals, leaving the sleeve and fingertip contacts fixed.
            static Vector3 MonkHand(Vector3 p){
                float x=1000*Mathf.Abs(p.x),z=-1000*p.z,h=1000*p.y-1411;
                if(x<=690||x>=829||Mathf.Abs(h)>=56||Mathf.Abs(z)>106)return Vector3.zero;
                float dorsal=Ramp(0,13,h);
                float palm=Ramp(-2,-16,h);
                float extent=Ramp(690,714,x)*Ramp(811,792,x)*Ramp(56,40,Mathf.Abs(h))
                            *Ramp(41,19,z)*Ramp(-98,-81,z);
                float Finger(float root,float width,float spread){
                    float u=x-root,v=z-width-spread*u;
                    return 2.35f*Zone(u/13,v/9)+1.07f*Zone((u+31)/32,v/4.7f)
                           -.58f*Zone((u-13)/5,v/10);
                }
                float knuckles=Finger(772,7,.16f)+Finger(779,-21,.06f)
                             +Finger(779,-42,-.095f)+Finger(765,-70,-.19f);
                float thenar=Zone((x-732-.41f*z)/23,(z-5)/19);
                float pad=Zone((x-752)/29,(z+60)/18);
                float arch=Zone((x-753-.16f*z)/18,(z+24)/24);
                float crease=Zone((x-767-.13f*z+.0021f*z*z)/4.2f,(z+26)/48);
                float height=dorsal*knuckles+palm*(1.2f*arch+.73f*crease-2.48f*thenar-1.36f*pad);
                return Vector3.up*(height*extent*.001f);
            }

            // A brow ridge can fold a thin triangle against a protected eyelid.
            // Project just the affected triangles onto a minimum signed area.
            // Apply one displacement to all copies of a UV seam. Eyes and
            // untouched vertices are fixed during projection.
            static void PreserveLids(int[] triangles,Vector3[] points,Vector3[] temp){
                Dictionary<Vector3,Vector3> edited=null;
                for(int pass=0;pass<8;pass++){
                    edited?.Clear();
                    for(int t=0;t<triangles.Length;t+=3){
                        int i=triangles[t],j=triangles[t+1],k=triangles[t+2];
                        bool u=!temp[i].Equals(points[i]),v=!temp[j].Equals(points[j]),w=!temp[k].Equals(points[k]);
                        if(!u&&!v&&!w)continue;
                        var n=Vector3.Cross(points[j]-points[i],points[k]-points[i]);
                        float area=n.sqrMagnitude;
                        if(area<1e-18f)continue;
                        var f=Vector3.Cross(temp[j]-temp[i],temp[k]-temp[i]);
                        float projected=Vector3.Dot(n,f);
                        if(projected>=.22f*area)continue;
                        var a=u?Vector3.Cross(temp[j]-temp[k],n):Vector3.zero;
                        var b=v?Vector3.Cross(temp[k]-temp[i],n):Vector3.zero;
                        var c=w?Vector3.Cross(temp[i]-temp[j],n):Vector3.zero;
                        float grant=(.32f*area-projected)/Mathf.Max(1e-32f,a.sqrMagnitude+b.sqrMagnitude+c.sqrMagnitude);
                        if(edited==null)edited=new Dictionary<Vector3,Vector3>();
                        if(u)edited[points[i]]=temp[i]+grant*a;
                        if(v)edited[points[j]]=temp[j]+grant*b;
                        if(w)edited[points[k]]=temp[k]+grant*c;
                    }
                    if(edited==null||edited.Count==0)return;
                    for(int i=0;i<points.Length;i++)
                        if(edited.TryGetValue(points[i],out var point))temp[i]=point;
                }
            }

            static void FitFieldSurface(int id,int[] triangles,Vector3[] points,Vector3[] normals,Vector3[] temp,
                Vector3 eyes,float unit,Vector3 shoulders,short[] scan,short[] charts){
                var cut=HeadFor(id);if(cut.build==0)return;
                float scale=unit*.001f;
                for(int i=0;i<points.Length;i++){
                    var p=points[i];
                    var mm=(p-eyes)/scale;
                    var delta=ShoulderForm(id,cut,p,shoulders);
                    if(id==49)delta+=MonkHand(p);
                    if(id==58)delta+=BoxerBinding(p);
                    if(mm.y> -153&&mm.y<400&&Mathf.Abs(mm.x)<230&&Mathf.Abs(mm.z)<306)
                        delta+=scale*(CranialForm(id,cut,mm,scan,charts)+HatAndHair(id,mm));
                    if(id==8||id==9||id==10||id==12||id==22||id==24){
                        delta+=scale*GroomField(id,mm);
                        delta=Vector3.ClampMagnitude(delta,.0308f);
                    }
                    if(id==16||id==69||id==111||id==113)delta=Vector3.ClampMagnitude(delta,.0308f);
                    temp[i]=p+delta;
                }
                PreserveLids(triangles,points,temp);
                var a0=new Vector3[points.Length];
                var a1=new Vector3[points.Length];
                for(int t=0;t<triangles.Length;t+=3){
                    int i=triangles[t],j=triangles[t+1],k=triangles[t+2];
                    var a=Vector3.Cross(points[j]-points[i],points[k]-points[i]);
                    var b=Vector3.Cross(temp[j]-temp[i],temp[k]-temp[i]);
                    a0[i]+=a;a0[j]+=a;a0[k]+=a;
                    a1[i]+=b;a1[j]+=b;a1[k]+=b;
                }
                // Parallel transport the original normal by the geometric
                // change. Retain the hard edges of armour and UV islands.
                for(int i=0;i<points.Length;i++){
                    points[i]=temp[i];
                    if(id==16){
                        float weight=KnightContour((points[i]-eyes)/scale,out var d);
                        if(weight>0){
                            var smooth=new Vector3(d.x/(78*78),d.y/(102*102),d.z/(110*110)).normalized;
                            normals[i]=(normals[i]*(1-weight)+smooth*weight).normalized;
                            continue;
                        }
                    }
                    Vector3 a=a0[i],b=a1[i];
                    float len=Mathf.Sqrt(a.sqrMagnitude*b.sqrMagnitude);
                    if(len<1e-17f)continue;
                    float dot=Vector3.Dot(a,b)/len;
                    if(dot<.43f||dot>.9999999f)continue;
                    Vector3 axis=Vector3.Cross(a,b)/len;
                    Vector3 shift=Vector3.Cross(axis,normals[i]);
                    normals[i]=(normals[i]+shift+Vector3.Cross(axis,shift)/(1+dot)).normalized;
                }
            }
        }
    }
}
