using UnityEngine;

namespace Gladiators {
    internal sealed partial class FighterView {
        sealed partial class FieldBody {
#if JADE_HDRP
            Texture2D visorTint;
#endif
            Mesh shieldPanel;
            Material shieldGlass;
            MeshRenderer shieldRenderer;
            // Wrap around the measured helmet and stay forward of the nose.
            // Coordinates are metres from slot 80's bind-space head pivot.
            static Vector3 ShieldPoint(float x,float t){
                float sq=x*x;
                float width=Mathf.Lerp(.106f,.115f,t);
                float depth=Mathf.Lerp(.196f-.089f*sq*sq,.214f-.016f*sq-.079f*sq*sq*sq,t);
                return new Vector3(x*width,Mathf.Lerp(-.018f+.013f*sq,.144f-.012f*sq,t),-depth);
            }
            void BindGignShield(){
#if JADE_HDRP
                var transparent=Resources.Load<Material>("LitVariants/Grounding");
                if(!transparent){Debug.LogWarning("Missing Jade transparent material for face shield");return;}
#else
                var shader=Resources.Load<Shader>("Faceguard");
                if(!shader||!shader.isSupported)return;
#endif
                const int cols=32,glassRows=4,rows=glassRows+1;
                var points=new Vector3[(cols+1)*(rows+1)];
                var uv=new Vector2[points.Length];
                var triangles=new int[cols*rows*6];
                int index=0;
                for(int y=0;y<=rows;y++)for(int x=0;x<=cols;x++){
                    int i=y*(cols+1)+x;
                    uv[i]=new Vector2(x/(float)cols,y/(float)glassRows);
                    points[i]=ShieldPoint(uv[i].x*2-1,uv[i].y);
                    // The last row turns inward into the helmet rather than
                    // ending just in front of it. UV > 1 uses the opaque trim.
                    if(y>glassRows){points[i].x*=.81f;points[i].y+=.009f;points[i].z+=.045f;}
                    if(x==0||y==0)continue;
                    triangles[index++]=i-cols-2;triangles[index++]=i-1;triangles[index++]=i;
                    triangles[index++]=i-cols-2;triangles[index++]=i;triangles[index++]=i-cols-1;
                }
                shieldPanel=new Mesh{name="GIGN curved face shield",vertices=points,uv=uv,triangles=triangles};
                shieldPanel.RecalculateNormals();
                shieldPanel.UploadMeshData(true);
#if JADE_HDRP
                // Clone the prebuilt HDRP transparent variant. The generic material
                // converter is opaque and would cover the operator's entire face.
                shieldGlass=new Material(transparent){name="GIGN clear visor"};
                const int size=128;
                visorTint=new Texture2D(size,size,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp};
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float side=Mathf.Abs(2f*x/(size-1)-1);
                    bool frame=y<3||y>121||x<3||x>124;
                    visorTint.SetPixel(x,y,frame?new Color(.025f,.035f,.042f,.96f):
                        new Color(.10f,.17f,.21f,.16f+.31f*side*side*side));
                }
                visorTint.Apply(true,true);
                shieldGlass.SetColor("_UnlitColor",Color.white);
                shieldGlass.SetTexture("_UnlitColorMap",visorTint);
                shieldGlass.SetFloat("_CullMode",0);shieldGlass.SetFloat("_CullModeForward",0);
#else
                shieldGlass=new Material(shader);
#endif
                shieldRenderer=DesktopAssets.Part(surface.transform,"Face shield",shieldPanel,shieldGlass).GetComponent<MeshRenderer>();
                shieldRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            void PoseGignShield(Matrix4x4 face,bool hidden){
                if(!shieldRenderer)return;
                shieldRenderer.enabled=!hidden&&surface.enabled&&!surface.forceRenderingOff;
                shieldRenderer.transform.SetLocalPositionAndRotation(face.MultiplyPoint3x4(bind[head]),face.rotation);
            }
            void ReleaseGignShield(){
#if JADE_HDRP
                if(visorTint)UnityEngine.Object.Destroy(visorTint);
#endif
                if(shieldPanel)UnityEngine.Object.Destroy(shieldPanel);
                if(shieldGlass)UnityEngine.Object.Destroy(shieldGlass);
            }
            enum Weave { Linen, WoolCoat, Hide, Brocade, Canvas, Jersey, Grapple, Bronze, Steel, Mail, Tactical }

            // Front-projected landmarks in millimetres relative to each rig's
            // head pivot. Index by historical publication number, never donor
            // or selector position. Z is forward as in vertex10. The visor of
            // the Hussar stays opaque even though the head joint is in its crest.
            void FitPortrait(){
                void Register(Weave kit,int lx,int ly,int lz,int rx,int ry,int rz){
                    float scale=Mathf.Clamp((rx-lx)/64f,.81f,1.48f);
                    float aperture=identity==41?0:identity==2||identity==46||identity==81?.62f:
                        identity==62||identity==96?.68f:identity==51?.79f:1;
                    material.SetVector("_FieldL",new Vector4(lx,ly,lz,scale));
                    material.SetVector("_FieldR",new Vector4(rx,ry,rz,aperture));
                    // Physical repeat in metres for wool, linen, jacquard,
                    // cotton and leather. Secondary layers follow local
                    // pigment, relief and body position in the shader.
                    var layout=new Vector4(0,.268f,0,0);
                    switch(kit){
                        case Weave.Bronze:layout=new Vector4(0,.263f,1,0);break;
                        case Weave.Steel: layout=new Vector4(1,.31f,2,0);break;
                        case Weave.Mail: layout=new Vector4(0,.247f,3,0);break;
                        case Weave.Hide: layout=new Vector4(2,.222f,0,0);break;
                        case Weave.Brocade: layout=new Vector4(5,.355f,0,0);break;
                        case Weave.WoolCoat: layout=new Vector4(1,.335f,0,0);break;
                        case Weave.Canvas: layout=new Vector4(0,.212f,0,1);break;
                        case Weave.Jersey: layout=new Vector4(4,.169f,0,0);break;
                        case Weave.Grapple: layout=new Vector4(4,.335f,0,2);break;
                        case Weave.Tactical: layout=new Vector4(4,.195f,0,3);break;
                    }
                    material.SetVector("_FieldKit",layout);
                }
                switch(identity){
                    case 2: Register(Weave.Bronze, -33,61,86, 22,61,86);break; // ATHENIAN HOPLITE
                    case 4: Register(Weave.Bronze, -36,96,121, 22,96,121);break; // ROMAN GLADIATOR
                    case 6: Register(Weave.Linen, -45,55,116, 27,52,123);break; // EGYPTIAN MEDJAY
                    case 7: Register(Weave.Bronze, -31,86,94, 29,86,94);break; // MACEDONIAN PHALANGITE
                    case 8: Register(Weave.Bronze, -32,56,104, 34,56,104);break; // CARTHAGINIAN WARRIOR
                    case 9: Register(Weave.WoolCoat, -40,108,141, 33,107,142);break; // CELTIC WARRIOR
                    case 10: Register(Weave.Bronze, -29,83,87, 32,83,87);break; // ASSYRIAN WARRIOR
                    case 11: Register(Weave.Mail, -31,95,120, 30,95,120);break; // SCYTHIAN WARRIOR
                    case 12: Register(Weave.WoolCoat, -29,66,101, 38,66,102);break; // THRACIAN WARRIOR
                    case 15: Register(Weave.Mail, -33,98,91, 33,99,92);break; // KNIGHTS TEMPLAR
                    case 16: Register(Weave.Steel, -34,73,117, 35,73,117);break; // TEUTONIC KNIGHT
                    case 18: Register(Weave.Linen, -33,79,110, 33,79,111);break; // NINJA
                    case 22: Register(Weave.Mail, -36,67,109, 27,67,108);break; // VARANGIAN GUARD
                    case 24: Register(Weave.WoolCoat, -42,38,190, 40,37,191);break; // ENGLISH BILLMAN
                    case 28: Register(Weave.Hide, -34,62,101, 24,62,101);break; // AZTEC EAGLE
                    case 29: Register(Weave.Brocade, -35,91,108, 34,91,108);break; // INCA WARRIOR
                    case 30: Register(Weave.Brocade, -34,93,125, 35,92,125);break; // MAYA WARRIOR
                    case 31: Register(Weave.Linen, -33,65,99, 31,64,101);break; // APACHE WARRIOR
                    case 32: Register(Weave.Hide, -34,69,97, 36,70,97);break; // COMANCHE WARRIOR
                    case 33: Register(Weave.Brocade, -33,121,115, 40,121,115);break; // LAKOTA WARRIOR
                    case 35: Register(Weave.Linen, -36,48,88, 29,47,89);break; // HAWAIIAN KOA
                    case 37: Register(Weave.WoolCoat, -38,48,113, 29,48,114);break; // MAASAI WARRIOR
                    case 39: Register(Weave.Steel, -31,107,133, 38,106,132);break; // CONQUISTADOR
                    case 41: Register(Weave.Steel, -32,-195,129, 32,-195,129);break; // WINGED HUSSAR
                    case 42: Register(Weave.Steel, -48,119,133, 21,119,135);break; // SWISS GUARD
                    case 43: Register(Weave.WoolCoat, -41,88,140, 29,88,141);break; // CARIBBEAN PIRATE
                    case 44: Register(Weave.WoolCoat, -26,87,119, 37,87,118);break; // COSSACK
                    case 45: Register(Weave.Hide, -32,63,89, 32,63,89);break; // GUNSLINGER
                    case 46: Register(Weave.WoolCoat, -28,97,93, 32,98,92);break; // REVOLUTIONARY SOLDIER
                    case 47: Register(Weave.WoolCoat, -33,74,112, 32,77,112);break; // BRITISH REDCOAT
                    case 48: Register(Weave.WoolCoat, -34,58,96, 27,60,102);break; // IMPERIAL GUARD
                    case 49: Register(Weave.Linen, -35,63,117, 35,63,117);break; // SHAOLIN MONK
                    case 50: Register(Weave.Jersey, -46,92,124, 24,92,128);break; // MUAY THAI
                    case 51: Register(Weave.Jersey, -47,31,169, 51,29,170);break; // SUMO WRESTLER
                    case 52: Register(Weave.Grapple, -39,80,111, 41,81,109);break; // JUDO MASTER
                    case 53: Register(Weave.Jersey, -34,109,125, 32,109,126);break; // KARATE MASTER
                    case 54: Register(Weave.Grapple, -35,72,106, 34,72,106);break; // BRAZILIAN JIU-JITSU
                    case 55: Register(Weave.Jersey, -32,105,122, 31,106,123);break; // CAPOEIRA
                    case 56: Register(Weave.Jersey, -35,87,96, 33,86,99);break; // TAEKWONDO
                    case 57: Register(Weave.Brocade, -35,93,130, 37,97,131);break; // PANKRATION
                    case 58: Register(Weave.Jersey, -44,88,140, 23,91,140);break; // BARE-KNUCKLE BOXER
                    case 59: Register(Weave.Jersey, -31,111,122, 34,110,121);break; // CATCH WRESTLER
                    case 60: Register(Weave.Jersey, -47,101,143, 30,101,147);break; // LETHWEI
                    case 61: Register(Weave.Canvas, -37,88,116, 31,90,116);break; // WWI DOUGHBOY
                    case 62: Register(Weave.Canvas, -27,96,114, 31,96,115);break; // BRITISH TOMMY
                    case 63: Register(Weave.Canvas, -33,103,124, 34,102,122);break; // WWII ARMY RANGER
                    case 64: Register(Weave.Canvas, -38,78,119, 37,78,119);break; // WWII MARINE RAIDER
                    case 65: Register(Weave.Canvas, -35,104,122, 32,105,123);break; // BRITISH COMMANDO
                    case 66: Register(Weave.Canvas, -35,121,134, 31,121,134);break; // RED ARMY SOLDIER
                    case 67: Register(Weave.Canvas, -38,95,118, 28,96,118);break; // FALLSCHIRMJaGER
                    case 68: Register(Weave.WoolCoat, -38,101,125, 33,100,127);break; // JAPANESE IMPERIAL SOLDIER
                    case 69: Register(Weave.WoolCoat, -32,96,95, 31,97,94);break; // FRENCH RESISTANCE
                    case 70: Register(Weave.Canvas, -35,99,137, 34,99,139);break; // GURKHA
                    case 72: Register(Weave.Tactical, -32,13,121, 35,12,122);break; // DELTA FORCE
                    case 73: Register(Weave.Tactical, -43,68,111, 39,68,111);break; // GREEN BERET
                    case 74: Register(Weave.Tactical, -36,42,126, 35,42,126);break; // ARMY RANGER
                    case 75: Register(Weave.Tactical, -39,84,125, 27,85,126);break; // MARINE RAIDER
                    case 76: Register(Weave.Tactical, -36,89,142, 39,89,144);break; // AIR FORCE PARARESCUE
                    case 77: Register(Weave.Tactical, -41,100,130, 27,100,130);break; // SAS
                    case 78: Register(Weave.Tactical, -42,78,121, 27,78,121);break; // SBS
                    case 79: Register(Weave.Tactical, -34,36,99, 32,35,99);break; // SPETSNAZ
                    case 80: Register(Weave.Tactical, -39,97,134, 32,98,134);break; // GIGN
                    case 81: Register(Weave.Tactical, -29,80,76, 28,80,76);break; // GSG 9
                    case 82: Register(Weave.Tactical, -37,99,140, 37,99,140);break; // JTF 2
                    case 83: Register(Weave.Tactical, -34,105,123, 35,107,124);break; // SASR
                    case 84: Register(Weave.Tactical, -32,47,101, 32,46,100);break; // SAYERET MATKAL
                    case 85: Register(Weave.Tactical, -39,100,135, 29,100,136);break; // GROM
                    case 86: Register(Weave.Tactical, -47,100,126, 34,99,129);break; // KSK
                    case 87: Register(Weave.Tactical, -37,110,140, 43,111,140);break; // MARCOS
                    case 88: Register(Weave.Tactical, -33,71,101, 32,71,101);break; // PARA SF
                    case 89: Register(Weave.Tactical, -32,110,130, 36,110,130);break; // BOPE
                    case 90: Register(Weave.Jersey, -32,33,41, 32,34,42);break; // UDT/SEAL
                    case 91: Register(Weave.Tactical, -38,52,79, 29,51,79);break; // SPECIAL FORCES GROUP
                    case 92: Register(Weave.Tactical, -41,115,134, 31,115,133);break; // NZSAS
                    case 93: Register(Weave.Tactical, -34,102,118, 30,103,118);break; // KOPASSUS
                    case 94: Register(Weave.Tactical, -42,99,124, 27,100,125);break; // COMSUBIN
                    case 95: Register(Weave.Tactical, -33,69,123, 34,70,124);break; // JaGERKORPSET
                    case 96: Register(Weave.Tactical, -32,48,127, 31,48,125);break; // FSK
                    case 97: Register(Weave.Tactical, -34,100,99, 37,100,98);break; // SOG
                    case 98: Register(Weave.Tactical, -47,75,138, 29,75,139);break; // SPECIAL FORCES BRIGADE
                    case 99: Register(Weave.Tactical, -36,28,100, 36,29,100);break; // SNOW LEOPARD COMMANDO
                    case 100: Register(Weave.Tactical, -38,99,120, 30,98,121);break; // SPECIAL SERVICE GROUP
                    case 103: Register(Weave.Hide, -26,102,131, 42,103,132);break; // CHEYENNE WARRIOR
                    case 104: Register(Weave.WoolCoat, -36,71,107, 33,71,107);break; // KIOWA WARRIOR
                    case 105: Register(Weave.Linen, -41,121,137, 34,121,136);break; // SHAWNEE WARRIOR
                    case 106: Register(Weave.Linen, -36,94,115, 34,95,115);break; // MOHAWK WARRIOR
                    case 107: Register(Weave.Hide, -35,109,99, 33,109,100);break; // CHEROKEE WARRIOR
                    case 108: Register(Weave.Linen, -40,87,106, 30,87,105);break; // CHICKASAW WARRIOR
                    case 109: Register(Weave.WoolCoat, -44,105,137, 26,106,136);break; // SEMINOLE WARRIOR
                    case 110: Register(Weave.Hide, -39,50,105, 38,51,103);break; // BLACKFEET WARRIOR
                    case 111: Register(Weave.Hide, -29,66,103, 38,66,101);break; // CROW WARRIOR
                    case 112: Register(Weave.WoolCoat, -37,88,133, 32,89,133);break; // PAWNEE WARRIOR
                    case 113: Register(Weave.Hide, -30,89,126, 37,87,126);break; // OSAGE WARRIOR
                    case 114: Register(Weave.WoolCoat, -37,111,136, 33,111,137);break; // NEZ PERCE WARRIOR
                    default:Register(Weave.Linen,-32,75,107,32,75,107);break;
                }
            }

            void FitExpression(FighterView v){
                material.SetFloat("_Blink",v.eyelids);
                material.SetVector("_ExpressionPulse",v.ExpressionPulse);
                material.SetVector("_FocusOffset",new Vector4(v.gaze.x,v.gaze.y,0,0));
                material.SetFloat("_Effort",v.effort);
            }

            // Interpolate the actual skinning influences across UV seams. A
            // single fixed height puts the neck of a tall fighter into the
            // helmet and cuts the chin off a fighter with a lower head pivot.
            void FitMaterials(){
                var weightsByBone=new Vector4[bind.Length];
                weightsByBone[head]=new Vector4(1,0,0,0);
                weightsByBone[neck]=new Vector4(.55f,0,0,0);
                for(int s=0;s<2;s++){
                    for(int j=arm[s]+2;j<fingerEnd[s];j++)weightsByBone[j].y=1;
                    weightsByBone[arm[s]+1].y=.16f;
                    weightsByBone[leg[s]+2].z=weightsByBone[leg[s]+3].z=1;
                    weightsByBone[leg[s]+1].z=.09f;
                    weightsByBone[arm[s]].w=weightsByBone[arm[s]+1].w=1;
                    weightsByBone[leg[s]+1].w=1;
                }
                var region=new Vector4[source.Length];
                for(int i=0;i<region.Length;i++){
                    for(int k=4*i;k<4*i+4;k++){
                        if(weights[k]!=0)region[i]+=weightsByBone[joints[k]]*(weights[k]/255f);
                    }
                }
                mesh.SetUVs(2,normal);
                mesh.SetUVs(3,region);
                // Reuse the existing fighter arrays, including mip chains.
                // The donor skin was previously the only one bound to the loom.
                material.SetTexture("_Loom",bolt);
                material.SetTexture("_Chasing",DetailRoll());
                material.SetFloat("_Fighter",identity+20);
                FitPortrait();
                CostumeFinish.Bind(material,identity);
                var p=bind[head];
                float breadth=Mathf.Clamp(Mathf.Abs(bind[arm[0]].x-bind[arm[1]].x)*.26f,.083f,.126f);
                material.SetVector("_Skull",new Vector4(p.x,p.y,-p.z,breadth));
                // Separate bare feet from tanned boots. Expose arms and
                // shins only where both the cut and the dye permit it.
                bool barefoot=(identity>=50&&identity<=60&&identity!=58&&identity!=59)||identity==35||identity==37||identity==28||identity==29||identity==30||identity==18;
                bool bareArms=barefoot||identity==2||identity==4||identity==6||identity==8||identity==9||
                    identity==12||identity==27||identity==28||identity==30||identity==34||
                    identity==36||identity==38||identity==58||identity==59||identity==64||identity==77||identity==81||identity==89||identity==90||identity==101||identity==103||identity==104||identity==107||identity==108||identity==111;
                material.SetVector("_Cut",new Vector4(barefoot?1:0,bareArms?1:0,identity>=61&&identity<=100?1:0,0));
            }
        }
    }
}
