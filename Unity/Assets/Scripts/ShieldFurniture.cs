using UnityEngine;

namespace Gladiators
{
    public sealed partial class Equipment
    {
        // Publication number selects the fittings. The donor alone cannot
        // distinguish a dhal from a pelte or a Plains shield from a Zulu one.
        bool ShieldKit=>!Bare&&(id==0||id==3||id==4||id==6||id==7||id==8||id==17);
        internal bool BracedBoard=>ShieldKit&&(id==0||number==11||number==12||number==41);
        float BoardWidth=>PlainsKit?(number==111?.238f:number==32||number==104?.249f:number==103?.295f:.27f):
            number==6?.224f:number==9?.234f:number==37?.267f:
            id==0?.41f:id==3?.39f:id==6?.282f:id==7?.23f:id==4?.265f:id==17?.31f:.242f;
        float BoardHeight=>PlainsKit?BoardWidth:number==6?.416f:number==9?.418f:number==37?.476f:
            id==6?.488f:id==7?.541f:BoardWidth;
        bool ShapedBoard=>number==6||number==9||number==37;
        bool Transverse=>number==9||id==6;
        Vector3 BoardHand=>id==0?V(-.318f,0,-.091f):number==11?V(-.146f,0,-.089f):number==12?V(-.159f,0,-.089f):
            number==41?V(-.036f,0,-.087f):PlainsKit?V(0,BoardWidth*.65f,-.091f):V(0,0,-.119f);
        Vector3 BoardAxis=>Transverse||PlainsKit?Vector3.right:Vector3.up;
        float BoardBore=>id==0?.0175f:.016f;
        internal HandleSection BoardContact(){
            var anchor=shield.parent;
            var turn=anchor.localRotation*shield.localRotation;
            var p=anchor.localPosition+anchor.localRotation*shield.localPosition+turn*BoardHand;
            return new HandleSection{center=p,axis=turn*BoardAxis,radius=BoardBore,low=-.084f,high=.084f};
        }

        // Both grips are rigid in board space. Twist the board around the
        // fist-to-elbow line using the captured up vector. The loop must
        // follow the actual off arm even after a second dressed guard solve.
        internal void AlignBoard(Vector3 hand,Vector3 elbow){
            if(!BracedBoard||!shield)return;
            var x=(elbow-hand).normalized;
            if(x.sqrMagnitude<.5f)return;
            var anchor=shield.parent;
            var inverse=Quaternion.Inverse(anchor.localRotation);
            x=inverse*x;
            var y=Vector3.ProjectOnPlane(Vector3.up,x);
            if(y.sqrMagnitude<.001f)y=Vector3.Cross(Vector3.forward,x);
            var rotation=Quaternion.LookRotation(Vector3.Cross(x,y),y);
            var offset=inverse*(hand-anchor.localPosition)-rotation*BoardHand;
            shield.SetLocalPositionAndRotation(offset,rotation);
        }

        // The fist centre is offset from the forearm. After the wrist has
        // seated, intersect the wrist-to-elbow segment with the sphere of
        // possible band centres about the fist. Rotate the whole board into
        // place without translating the grasp or moving either bone.
        internal void FitBand(Vector3 hand,Vector3 wrist,Vector3 elbow){
            float reach=BandStation-BoardHand.x;
            var span=elbow-wrist;
            float length=span.magnitude;
            if(length<.001f)return;
            var axis=span/length;
            var offset=wrist-hand;
            float along=Vector3.Dot(offset,axis);
            float perpendicular=(offset-axis*along).sqrMagnitude;
            float distance=Mathf.Sqrt(Mathf.Max(0,reach*reach-perpendicular))-along;
            var station=wrist+axis*Mathf.Clamp(distance,0,length);
            AlignBoard(hand,station);
        }

        // An armband is an open arch fastened through the lining at both
        // feet. Two nested skins and a bound edge leave the bore hollow.
        float BandStation=>BoardHand.x+(id==0?.274f:number==11?.225f:number==12?.211f:.186f);
        void ArmBand(){
            float x=BandStation;
            float span=id==0?.081f:.074f, width=id==0?.045f:.029f;
            int metal=id==0?Bronze:Hide;
            Vector3 OnArch(float t,float side,float pad){
                float a=t*Mathf.PI;
                return new Vector3(x+side*width,(span+pad)*C(a),BoardHand.z+(span+pad)*S(a));
            }
            for(int j=0;j<32;j++){
                float a=j/32f,b=(j+1)/32f;
                Panel(metal,OnArch(b,-1,0),OnArch(b,1,0),OnArch(a,1,0),OnArch(a,-1,0));
                Panel(Hide,OnArch(a,-1,-.005f),OnArch(a,1,-.005f),OnArch(b,1,-.005f),OnArch(b,-1,-.005f));
                for(int d=-1;d<=1;d+=2){
                    Rod(id==0?Brass:Russet,OnArch(a,d,-.002f),OnArch(b,d,-.002f),.0038f,-1,8);
                    if(j%2==0)Rod(id==0?Iron:Ash,OnArch(a,d*.76f,.0006f),OnArch(b,d*.76f,.0006f),.0013f,-1,6);
                }
            }
            for(int s=-1;s<=1;s+=2){
                var basePoint=BackPlate(x,s*(span+.025f));
                var end=new Vector3(x,s*span,BoardHand.z);
                Block(metal,(basePoint+end)*.5f,2*width,.008f,Mathf.Abs(basePoint.z-end.z)+.004f);
                Block(metal,basePoint+Vector3.forward*.003f,2*width+.006f,.068f,.011f);
                for(int d=-1;d<=1;d+=2){
                    Rod(metal,end+Vector3.right*(d*width*.52f),basePoint+Vector3.right*(d*width*.52f),.007f);
                    Orb(id==0?Brass:Iron,basePoint+new Vector3(d*width*.61f,s*.018f,.01f),.007f,.007f,.004f);
                }
            }
        }
        Vector3 BackPlate(float x,float y){
            if(ShapedBoard){
                float u=x/(BoardWidth-.007f);
                return V(x,y,(number==9?.032f:.044f)*(1-u*u)-.012f);
            }
            float r2=(x*x+y*y)/(BoardWidth*BoardWidth);
            float depth=PlainsKit?.039f*(1-r2)-.006f:id==6?.013f-1.12f*x*x:id==7?.004f:
                (id==0?.059f:id==3?.008f:.043f)*(1-r2)-.025f;
            return V(x,y,depth);
        }
        void BoardHardware(){
            if(BracedBoard)ArmBand();
            var grip=BoardHand;
            var axis=BoardAxis;
            bool strap=PlainsKit||number==21||number==30||number==19||BracedBoard;
            int core=strap?Hide:Wood;
            Rod(core,grip-axis*.088f,grip+axis*.088f,BoardBore,-1,20);
            for(int j=-8;j<=8;j++){
                var start=grip+axis*(j*.009f);
                Rod(j%3==0?Russet:Hide,start,start+axis*.0077f,BoardBore+.0007f,BoardBore+.0001f,16);
            }
            for(int s=-1;s<=1;s+=2){
                var end=grip+axis*(s*.085f);
                Rod(core,end,end+axis*(s*.006f),BoardBore+.002f,-1,18);
                if(PlainsKit){
                    // Gather the suspension thong at the upper edge, with a
                    // folded return down the reverse. No forearm cuff.
                    var ear=BackPlate(s*BoardWidth*.67f,BoardWidth*.49f);
                    var fold=BackPlate(s*BoardWidth*.48f,-BoardWidth*.48f)+Vector3.forward*.016f;
                    var mid=BackPlate(0,-BoardWidth*.67f)+Vector3.forward*.019f;
                    Rod(Hide,end,ear,.011f,.009f,10);
                    Rod(Hide,end,fold,.008f,-1,10);
                    Rod(Hide,fold,mid,.008f,-1,10);
                    Orb(Russet,ear,.023f,.024f,.012f);
                    Rod(Ash,ear-Vector3.up*.018f,ear+Vector3.up*.018f,.0028f);
                    continue;
                }
                bool twin=number==21||number==19||number==30||number==41;
                for(int d=twin?-1:1;d<=1;d+=2){
                    float spacing=number==21||number==41?.07085f:.067f;
                    var xy=twin?new Vector3(spacing*d,spacing*s,0):grip+axis*(s*.121f);
                    var seat=BackPlate(xy.x,xy.y);
                    int fastener=id==0||id==6||id==8?Brass:strap||id==7||id==17?Russet:Iron;
                    if(strap){
                        var shoulder=Vector3.Lerp(end,seat,.43f)+new Vector3(twin?d*.009f:0,s*.01f,.012f);
                        Rod(Hide,end,shoulder,.010f,-1,12);
                        Rod(Hide,shoulder,seat,.010f,-1,12);
                        WireRing(seat+Vector3.forward*.01f,Vector3.right,.013f,.0029f,fastener,20);
                    }else Rod(number==9?Bronze:id==3?Iron:Wood,end,seat,.014f,.019f,16);
                    Orb(fastener,seat,.022f,.022f,.008f);
                    Orb(id==7||id==17?Hide:Bronze,seat+Vector3.forward*.008f,.008f,.008f,.004f);
                }
            }
            if(number==21||number==41)
                Block(Hide,BackPlate(0,0)+Vector3.forward*.014f,.114f,.107f,.024f);
        }

        // Three non-circular boards. The Egyptian hide follows a flat foot
        // and arched head. The two ovals vary in curvature and reinforcement.
        void LongBoard(){
            bool celt=number==9, egypt=number==6;
            const int rows=60,cols=28;
            float width=BoardWidth-.007f,height=BoardHeight-.007f;
            Vector3 Point(float u,float t,float lift=0){
                float a=t*Mathf.PI*.5f;
                float x=egypt?(1-.091f*(1+t)*.5f):Mathf.Max(.001f,C(a));
                float y=egypt?height*t-.123f*u*u*Mathf.Pow((t+1)*.5f,3):height*S(a);
                float crown=(celt?.032f:.044f)*(1-u*u)*(egypt?1:x);
                return V(width*x*u,y,crown+lift);
            }
            int rim=celt?Bronze:Hide;
            for(int j=0;j<rows;j++){
                float a=2f*j/rows-1,b=2f*(j+1)/rows-1;
                for(int k=0;k<cols;k++){
                    float u=2f*k/cols-1,v=2f*(k+1)/cols-1;
                    int tone=celt?0x936039:egypt?0x884d30:u<0?0x312826:0x943a25;
                    Panel(tone,Point(u,a),Point(u,b),Point(v,b),Point(v,a));
                    Panel(celt?Wood:0x784529,Point(u,a,-.012f),Point(v,a,-.012f),Point(v,b,-.012f),Point(u,b,-.012f));
                }
                for(int s=-1;s<=1;s+=2){
                    Rod(rim,Point(s,a,-.006f),Point(s,b,-.006f),.007f,-1,10);
                    if(celt){
                        Rod(Brass,Point(.952f*s,a,.001f),Point(.952f*s,b,.001f),.0019f,-1,7);
                    }else{
                        Rod(Ash,Point(.955f*s,a,-.013f),Point(.955f*s,b,-.013f),.005f,-1,8);
                        Rod(Russet,Point(.943f*s,a,.002f),Point(s,b,-.003f),.0028f,-1,7);
                    }
                }
                if(number==37){
                    // Red and dark fields with a stitched central band. Keep
                    // the pattern illustrative without assigning a lineage.
                    for(int s=-1;s<=1;s+=2){
                        float edge=.126f*s;
                        Rod(Ivory,Point(edge,a,.002f),Point(edge,b,.002f),.0023f,-1,7);
                    }
                    if(j%3==0){
                        float end=a+6f/rows;
                        int sign=j%6==0?1:-1;
                        var left=Point(-.106f,a,.002f);
                        var right=Point(.106f,a,.002f);
                        var top=Point(.106f*sign,end,.002f);
                        Tri(Face(Ivory),Vertex(left),Vertex(top),Vertex(right));
                    }
                }
                if(celt){
                    float w=.012f+.032f*Bell(a/.19f);
                    Rod(Bronze,Point(0,a,.003f),Point(0,b,.003f),w,.012f+.032f*Bell(b/.19f),18);
                    Rod(Brass,Point(0,a,w+.002f),Point(0,b,.014f+.032f*Bell(b/.19f)),.002f,-1,8);
                }
            }
            if(egypt){
                for(int s=-1;s<=1;s+=2)
                    for(int k=0;k<cols;k++){
                        float a=2f*k/cols-1,b=2f*(k+1)/cols-1;
                        Rod(Hide,Point(a,s,-.006f),Point(b,s,-.006f),.0075f,-1,10);
                        Rod(Ash,Point(a,s*.971f,-.013f),Point(b,s*.971f,-.013f),.005f,-1,8);
                    }
            }
            if(celt){
                Orb(Bronze,Point(0,0,.014f),.087f,.149f,.061f);
                for(int s=-1;s<=1;s+=2){
                    Orb(Brass,Point(0,s*.806f,.01f),.025f,.025f,.012f);
                    WireRing(Point(0,s*.806f,.014f),Vector3.back,.026f,.003f,Bronze,32);
                    Orb(Brass,Point(s*.54f,0,.003f),.009f,.009f,.005f);
                }
            }
        }
#if UNITY_EDITOR && !JADE_HDRP
        internal Vector3 GlovePoint=>leftGlove.position;
        internal void RecordBoard(System.IO.TextWriter report,int clip,int frame,Vector3 palm,Vector3 elbow,Vector3 wrist){
            var style=BracedBoard?"brace":PlainsKit?"suspension":Transverse?"crossbar":
                number==21||number==19||number==30?"loops":number==36?"stave":"central";
            float error=Vector3.Distance(shield.InverseTransformPoint(palm),BoardHand);
            float miss=0,along=0;
            if(BracedBoard){
                var e=shield.InverseTransformPoint(elbow);
                var w=shield.InverseTransformPoint(wrist);
                along=Mathf.Abs(e.x-w.x)<.00001f?-1:(BandStation-w.x)/(e.x-w.x);
                var p=Vector3.Lerp(w,e,along);
                miss=Vector3.Distance(p,new Vector3(BandStation,0,BoardHand.z));
            }
            report.WriteLine(System.FormattableString.Invariant($"{number},{clip},{frame},{style},{BoardWidth*2:F4},{BoardHeight*2:F4},{1000*error:F3},{1000*miss:F3},{along:F3}"));
        }
#endif
    }
#if UNITY_EDITOR && !JADE_HDRP
    internal sealed partial class FighterView
    {
        sealed partial class FieldBody {
            internal Vector3 ShieldPalm(float bore){
                int hand=arm[1]+2;
                var center=holdPoint[1]+Quaternion.Inverse(handFrame[1])*new Vector3(-(bore-.018f)*.52f,-(bore-.018f)*.82f,0);
                return transform[hand].MultiplyPoint3x4(bind[hand]+center);
            }
        }
        internal void ReviewBoard(System.IO.TextWriter report,int sample,Vector3[] joints){
            if(!gear.HasShield)return;
            Vector3 palm=gear.GlovePoint, elbow=joints[7],wrist=joints[8];
            if(fieldBody!=null){
                palm=root.TransformPoint(fieldBody.ShieldPalm(gear.BoardContact().radius));
                elbow=joints[13];wrist=joints[14];
            }else if(HeroOn){
                palm=hands[1].position;elbow=root.TransformPoint(elbows[1]);wrist=root.TransformPoint(wristCenter[1]);
            }
            gear.RecordBoard(report,clip,sample,palm,elbow,wrist);
        }
    }
#endif
}
