using UnityEngine;

namespace Gladiators {
    public sealed partial class Equipment {
        // Dismounted game loadouts. No regalia, clan devices or painted medicine
        // designs are assigned to an invented individual.
        bool PlainsKit => number>=31&&number<=33 || number>=103&&number<=114;
        bool TradeAxe => number==105||number==107||number==111;
        bool Hardwood => number==106||number==108||number==113;
        bool BeltBlade => number==109||number==112;
        float FieldLength => TradeAxe?(number==111?.453f:number==107?.395f:.422f):
            Hardwood?(number==113?.642f:number==108?.557f:.518f):
            BeltBlade?(number==109?.284f:.312f):Reach[id];
        Vector3 FieldEdge(float t){
            float r=FieldLength;
            if(TradeAxe)return V(0,r*t,.128f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.76f,1,t)));
            if(Hardwood)return V(0,r*t,.076f*Mathf.Pow(t,5));
            return Y(r*t);
        }
        void Hatchet(float h){
            int wood=number==105?0xa46e41:number==111?0x67371c:0x79492a;
            Rod(wood,Y(-.149f),Y(h+.041f),.014f,.0195f,20);
            Wrap(-.084f,.083f,Hide,.0155f);
            Band(-.126f,.015f,.009f,Russet);
            Rod(Iron,Y(h-.032f),Y(h+.032f),.024f,.023f,20);
            WireRing(Y(h+.032f),Vector3.up,.0209f,.00125f,Steel,32);
            Rod(wood,Y(h+.032f),Y(h+.033f),.018f,-1,20);
            Block(Iron,V(0,h,-.026f),.039f,.051f,.034f);
            for(int q=0;q<2;q++){
                float side=q==0?-1:1;
                Vector3 Face(float y,float t){
                    float edge=.13f-.012f*y*y;
                    return V(side*Mathf.Lerp(.021f,.00055f,Mathf.Sqrt(t)),h+y*(.026f+.036f*t)-.009f*t,t*edge);
                }
                for(int i=0;i<20;i++){
                    float a=-1+(i+q)*.1f,b=-1+(i+1-q)*.1f;
                    Panel(Iron,Face(a,0),Face(a,.88f),Face(b,.88f),Face(b,0));
                    Panel(Steel,Face(a,.88f),Face(a,1),Face(b,1),Face(b,.88f));
                }
            }
            for(int q=-1;q<=1;q+=2){
                float y=h+q*.026f;
                Panel(Iron,V(-.021f,y,0),V(.021f,y,0),V(.00055f,y+q*.036f-.009f,.118f),V(-.00055f,y+q*.036f-.009f,.118f));
            }
        }
        void FieldWeapon(){
            float h=FieldLength;
            if(TradeAxe){Hatchet(h);return;}
            if(Hardwood){
                int tone=number==113?0x64331d:number==108?0x894f2b:0x4f2816;
                Vector3 Shaft(float t)=>V(0,t*h,.048f*t*t*t*t);
                Rod(tone,Y(-.135f),Y(0),.018f,.016f,20);
                for(int i=0;i<16;i++){
                    float t=i/16f;
                    Rod(tone,Shaft(t),Shaft(t+.0625f),.016f+.019f*t*t,.016f+.019f*(t+.0625f)*(t+.0625f),20);
                }
                Wrap(-.094f,.083f,Hide,.017f);
                float ball=number==108?.068f:number==106?.059f:.053f;
                Orb(tone,V(0,h-.021f,.087f),ball,ball,ball);
                for(int j=0;j<4;j++)Band(.137f+j*.013f,.019f,.006f,j%2==0?Russet:Hide);
                Orb(tone,Y(-.136f),.023f,.015f,.024f);
                return;
            }
            if(BeltBlade){
                Rod(Wood,Y(-.101f),Y(.079f),.018f,.016f,20);
                for(int i=-1;i<=1;i++)Rod(Brass,V(-.018f,.053f*i,0),V(.018f,.053f*i,0),.0028f);
                Band(.068f,.019f,.007f,Iron);
                Blade(false,Row(.076f,-.014f,.019f,.004f),Row(h*.68f,-.014f,.018f,.0036f),
                      Row(h*.86f,-.013f,.011f,.0026f),Row(h,-.007f,-.006f,.0003f));
                return;
            }
            float tail=id==7?-.392f:-.57f,head=h-(.172f+.013f*(number%5));
            Rod(number%2==0?Ash:Wood,Y(tail),Y(head+.012f),.014f,.012f,20);
            Wrap(-.113f,.106f,Hide,.015f);
            Band(tail+.01f,.015f,.018f,Hide);
            Point(head,h,.019f+.003f*(number%4));
            for(int j=0;j<12;j++)Band(head-.064f+j*.0055f,.0145f,.0049f,j%4==0?Russet:Hide);
            // Join the binding courses without changing the reach or hand span.
            for(int s=-1;s<=1;s+=2)for(int j=0;j<11;j++){
                float y=head-.064f+j*.0055f;
                float k=(j%2==0?1:-1)*.0037f;
                Rod(Hide,V(.0141f*s,y,k),V(.0141f*s,y+.0055f,-k),.001f,-1,6);
            }
        }
        void BuffaloHide(){
            float radius=number==111?.238f:number==32||number==104?.249f:number==103?.295f:.27f;
            int color=number==103?0x997053:number==110?0x7b5436:number==111?0x654334:number==114?0x9d7854:0x87613f;
            Vector3 Skin(float r,float a)=>V(r*radius*C(a),r*radius*S(a),.039f*(1-r*r)+r*.0024f*S(7*a));
            // Both sides of a curved shield can be seen during a parry. Keep
            // separate vertices on the reverse so normals point toward the hand.
            int lining=number==103||number==114?0x775438:0x62452e;
            Vector3 Inside(float r,float angle)=>Skin(r,angle)-V(0,0,.006f);
            // V reverses Z. The outer fan therefore winds toward -Z. Share
            // normals across the full disk to avoid a false star at the hub.
            for(int side=0;side<2;side++){
                bool outside=side==0;
                var triangles=Face(outside?color:lining);
                int hub=Vertex(outside?Skin(0,0):Inside(0,0));
                for(int step=1;step<=22;step++){
                    int start=vertices.Count;
                    float r=step/22f;
                    for(int i=0;i<80;i++){
                        float a=Tau*i/80;
                        var p=outside?Skin(r,a):Inside(r,a);
                        Vertex(p+V(0,0,.0008f*r*S(11*a+r*4)*C(13*r-a*3)));
                    }
                    for(int i=0;i<80;i++){
                        int a=start+i,b=start+(i+1)%80;
                        if(step==1)Tri(triangles,hub,outside?b:a,outside?a:b);
                        else if(outside){
                            Tri(triangles,a-80,b,a);
                            Tri(triangles,a-80,b-80,b);
                        }else{
                            Tri(triangles,a-80,a,b);
                            Tri(triangles,a-80,b,b-80);
                        }
                    }
                }
            }
            for(int i=0;i<80;i++){
                float a=Tau*i/80,b=Tau*(i+1)/80;
                Rod(Russet,Inside(.945f,a),Inside(.945f,b),.0035f,-1,6);
                if(i%2==0)Rod(0xba8e61,Inside(.932f,b),Inside(1,a)-V(0,0,.004f),.0024f,-1,6);
                Rod(Hide,Skin(1,a),Skin(1,b),.008f,-1,8);
                if(i%2==0)Rod(0xc09465,Skin(.933f,a),Skin(1,b)+V(0,0,.009f),.0026f,-1,6);
                // Rolled hide edge and the return through the lacing holes.
                // Leave the central field free of invented tribal devices.
                var lip=V(0,0,.0013f);
                Rod(Hide,Skin(.908f,a)+lip,Skin(.908f,b)+lip,.00195f,-1,5);
                if(i%2==0){
                    var eye=Skin(.933f,a)+V(0,0,.001f);
                    WireRing(eye,Vector3.back,.0047f,.0013f,Russet,12);
                    Rod(0xc09465,eye,eye+V(0,0,.0027f),.0024f,-1,6);
                }
            }
            Rod(Hide,V(0,-.096f,-.119f),V(0,.096f,-.119f),.016f);
            for(int s=-1;s<=1;s+=2){
                var pad=Inside(.126f/radius,s*Mathf.PI*.5f);
                Rod(Hide,V(0,.083f*s,-.119f),pad-V(0,0,.004f),.013f,.018f);
                Orb(Russet,pad-V(0,0,.004f),.035f,.029f,.006f);
                for(int k=-1;k<=1;k+=2)
                    Rod(Hide,pad+V(.019f*k,-.014f,-.008f),pad+V(.019f*k,.014f,-.008f),.0032f);
            }
        }
        // The trail samples the same spine as the surface. A short blade must
        // never leave the long sweep of its animation donor on the screen.
        float PeriodLength {
            get {
                switch(number){
                    case 11:return .488f;
                    case 12:return .544f;
                    case 39:return .892f;
                    case 41:return .858f;
                    case 43:return .729f;
                    case 45:return .321f;
                    case 46:return .63f;
                    case 47:return .676f;
                    case 48:return .651f;
                    case 65:return .252f;
                    case 69:return .233f;
                    case 70:return .368f;
                    default:return 0;
                }
            }
        }
        float Bend(float u){
            switch(number){
                case 12:return .091f*u*u;
                case 41:return -.136f*u*u;
                case 43:return -.081f*u*u;
                case 46:return -.025f*u*u;
                case 47:return -.053f*u*u;
                case 48:return -.045f*u*u;
                case 70:return -.018f*S(4.1f*u)+.067f*u*u;
                default:return 0;
            }
        }
        Vector3 PeriodEdge(float t){
            float y=t*PeriodLength;
            return V(0,y,Bend(Mathf.InverseLerp(.081f,PeriodLength,y)));
        }
        void PeriodBlade(){
            bool knife=number==45||number==65||number==69||number==70;
            bool shortSword=number==11||number==12;
            bool hanger=number>=46&&number<=48;
            int guard=hanger?Brass:shortSword?Bronze:Iron;
            int handle=number==65?Ink:number==70||number==45||number==69?Wood:number>=47&&number<=48?Brass:Hide;
            float radius=knife?.016f:.018f;
            if(hanger||number==65){
                Rod(handle,Y(-.075f),Y(.073f),radius,-1,20);
                int rings=number==65?23:15;
                for(int i=1;i<rings;i++)Band(-.075f+.148f*i/rings,radius+.0017f,.003f,handle);
            }else Wrap(-.073f,.073f,handle,radius);
            if(knife){
                for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k++){
                    if(number!=65)Orb(Brass,V(s*radius,k*.043f,0),.002f,.0034f,.0034f);
                }
                if(number==70){
                    Band(-.069f,.024f,.012f,Brass);Band(.009f,.021f,.008f,Wood);
                    Rod(Wood,Y(-.088f),Y(-.067f),.029f,.021f,20);
                    Band(.068f,.02f,.018f,Brass);
                }else{
                    Band(-.075f,.018f,.009f,guard);
                    Block(guard,Y(.072f),.025f,.008f,number==45?.101f:number==65?.072f:.048f);
                }
            }else if(shortSword){
                for(int s=-1;s<=1;s+=2){
                    Rod(guard,Y(.073f),V(0,.056f,s*.049f),.016f,.008f);
                    Orb(guard,V(0,.06f,s*.035f),.013f,.017f,.019f);
                }
                Rod(guard,V(0,-.08f,-.041f),V(0,-.08f,.041f),.011f);
                Band(-.066f,.021f,.011f,guard);
            }else{
                float width=number==39?.122f:.079f;
                Rod(guard,V(0,.073f,-width),V(0,.073f,width),.009f,-1,18);
                for(int s=-1;s<=1;s+=2){
                    var cap=V(0,.073f,s*(width-.015f));
                    WireRing(cap,Vector3.forward,.009f,.0015f,hanger?Bronze:Brass,24);
                    WireRing(cap+V(0,0,-.005f*s),Vector3.forward,.009f,.001f,Steel,24);
                }
                for(int s=-1;s<=1;s+=2)Orb(guard,V(0,.073f,s*width),.011f,.011f,.014f);
                Orb(guard,Y(-.083f),.023f,.028f,.026f);
                for(int s=-1;s<=1;s+=2){
                    var rose=V(.0212f*s,-.083f,0);
                    WireRing(rose,Vector3.right*s,.009f,.00115f,hanger?Bronze:Brass,48,6);
                    Orb(Brass,V(.023f*s,-.083f,0),.0016f,.0039f,.0039f);
                }
                if(number!=39){
                    Vector3 Bow(float u,float edge=0){
                        float rise=S(Mathf.PI*u);
                        return V(edge*rise,-.083f*C(Mathf.PI*u),.006f+.073f*u+.053f*rise);
                    }
                    for(int j=0;j<20;j++){
                        float t=j/20f,w=(j+1)/20f;
                        Rod(guard,Bow(t),Bow(w),.007f,-1,10);
                        if(number==43){
                            for(int s=-1;s<=1;s+=2){
                                Panel(Iron,Bow(t),Bow(w),Bow(w,.046f*s),Bow(t,.046f*s));
                                Rod(Brass,Bow(t,.046f*s),Bow(w,.046f*s),.003f,-1,8);
                            }
                        }
                    }
                }else{
                    for(int i=0;i<32;i++){
                        Vector3 Ring(float t)=>V(.046f*S(t),.077f,.067f*C(t));
                        Rod(Iron,Ring(Tau*i/32),Ring(Tau*(i+1)/32),.0045f,-1,8);
                    }
                }
            }
            Band(.078f,.019f,.011f,guard);
            bool doubleEdge=number==11||number==39||number==65;
            float widthAtRoot=number==65?.011f:number==69?.014f:shortSword?.025f:number==70?.022f:number==39?.018f:.02f;
            var rows=new Vector4[13];
            for(int i=0;i<rows.Length;i++){
                float u=i/12f,y=Mathf.Lerp(.081f,PeriodLength,u);
                float spine=Bend(u);
                float w=widthAtRoot*(1-(doubleEdge?.64f:.18f)*u);
                if(number==70)w*=.76f+.87f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,.68f,u));
                if(number==41||number==43)w*=1+.25f*S(u*u*Mathf.PI);
                float point=Mathf.InverseLerp(number==45?.64f:number==65?.42f:.772f,1,u);
                float back=w*(1-point),edge=w*(1-point*point);
                if(number==45)back=w*(1-Mathf.Sqrt(point));
                if(doubleEdge)edge=back;
                rows[i]=Row(y,spine-back-.0002f,spine+edge+.0002f,Mathf.Lerp(.0056f,.0004f,u*u));
            }
            Blade(doubleEdge,rows);
        }
        void Handgun(){
            bool cylinder=number==45||number==112;
            int handle=cylinder?Wood:Ink;
            Rod(handle,V(0,-.074f,-.033f),V(0,.057f,.003f),.024f,.022f,18);
            Block(handle,V(0,-.006f,-.012f),.036f,.126f,.044f,-15);
            for(int s=-1;s<=1;s+=2){
                Orb(Steel,V(s*.024f,-.021f,-.018f),.002f,.004f,.004f);
                for(int i=0;i<7;i++)Rod(Hide,V(s*.021f,-.048f+.01f*i,-.036f+.002f*i),
                    V(s*.021f,-.044f+.01f*i,-.003f+.002f*i),.0011f,-1,6);
            }
            float end=cylinder?.244f:.141f;
            if(cylinder){
                Rod(Iron,V(0,.077f,-.014f),V(0,.077f,.062f),.031f,-1,36);
                for(int i=0;i<6;i++){
                    var v=V(.029f*S(i*Tau/6),.077f+.029f*C(i*Tau/6),0);
                    Rod(Ink,v+V(0,0,.009f),v+V(0,0,.059f),.004f,-1,12);
                }
                Block(Iron,V(0,.107f,.03f),.024f,.008f,.113f);
                Rod(Steel,V(.012f,.069f,.059f),V(.012f,.069f,.207f),.005f,-1,12);
                Rod(Iron,V(0,.09f,-.009f),V(0,.126f,-.043f),.009f,.005f);
            }else Block(Iron,V(0,.081f,.043f),.038f,.042f,.178f);
            Rod(Iron,V(0,.088f,.058f),V(0,.088f,end),.013f,-1,24);
            Rod(Ink,V(0,.088f,end),V(0,.088f,end+.002f),.007f,-1,18);
            Block(Steel,V(0,.106f,end-.018f),.005f,.012f,.014f);
            Block(Iron,V(0,.053f,.026f),.036f,.018f,.097f);
            for(int i=0;i<16;i++){
                Vector3 Hoop(float t)=>V(0,.034f-.023f*S(t),.042f+.024f*C(t));
                Rod(cylinder?Brass:Iron,Hoop(i*Tau/16),Hoop((i+1)*Tau/16),.003f,-1,8);
            }
        }
        // Game heraldry. Follow the bronze dome without copying Sparta's emblem.
        void ShieldInlay(float radius,float crown){
            Vector3 Surface(float x,float y)=>V(x,y,.003f+crown*(1-(x*x+y*y)/(radius*radius)));
            if(number==2){
                for(int side=-1;side<=1;side+=2)for(int i=0;i<14;i++){
                    float u=i/14f,t=(i+1)/14f;
                    Vector3 Stem(float a)=>Surface(side*.202f*S(a*2.79f),-.223f+.442f*a);
                    Rod(0x213941,Stem(u),Stem(t),.006f,-1,7);
                    if(i%2==0)continue;
                    var p=Stem(u);
                    for(int leaf=-1;leaf<=1;leaf+=2){
                        float dx=side*leaf*.052f,dy=.054f;
                        Panel(0x2c5047,p,Surface(p.x+dx*.21f,p.y+dy*.72f),
                            Surface(p.x+dx,p.y+dy),Surface(p.x+dx*.8f,p.y+dy*.22f));
                    }
                }
            }else{
                for(int j=0;j<64;j++){
                    float a=Tau*j/64,b=Tau*(j+1)/64;
                    Vector3 PointAt(float t,float r)=>Surface(.147f*C(t)+r*C(t),.059f+(.147f+r)*S(t));
                    Panel(0x75342b,PointAt(a,0),PointAt(b,0),PointAt(b,.026f),PointAt(a,.026f));
                }
                for(int s=-1;s<=1;s+=2)Rod(0x75342b,Surface(0,-.078f),Surface(s*.151f,-.206f),.014f);
            }
        }
    }
}
