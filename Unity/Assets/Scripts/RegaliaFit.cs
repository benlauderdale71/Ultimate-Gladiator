using UnityEngine;
namespace Gladiators
{
    // Rest-space silhouette corrections for the original costumes. Use the
    // fitted pupil spacing as the ruler. Positive Z points out of the face.
    // The fitted crest and beard follow the head's existing motion.
    internal static class RegaliaFit
    {
        static float S(float lo,float hi,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,x));
        static float G(float x,float y)=>Mathf.Exp(-x*x-y*y);

        // Spartan uses a separate fitted head when fully equipped. The bowl,
        // folded edges and rims must transform together. Coordinates here are
        // Unity metres around the temple pivot, not the legacy eye frame.
        internal static Vector3 HopliteVertex(int layer,Vector3 v){
            float y=v.y*1000,z=-v.z*1000,x=Mathf.Abs(v.x)*1000;
            if(layer==2){
                float slit=S(4,21,x)*S(71,53,x)*S(48,84,z);
                float cheek=S(-7,-77,y)*S(35,88,z);
                float lift=G((y+18)/17,0)*7.8f-G((y-11)/16,0)*4.2f;
                v.y+=.001f*(lift*slit-10*cheek);
                v.x*=1-.36f*cheek*S(79,24,x);
                v.z-=.004f*cheek;
            }else if(layer==3){
                // The portrait has a short beard inside the cheek guards.
                // Compress the tips without moving the brows or upper roots.
                float tuck=S(-52,-134,y);
                v.y+=.027f*tuck;
                v.z+=.009f*tuck;
                v.x*=1-.19f*tuck;
            }else if(layer==4){
                float fan=S(133,226,y);
                v.x*=1+.21f*fan;
                v.y+=.028f*fan;
            }
            return v;
        }

        public static Vector3 Offset(int id,Vector3 p)
        {
            float x=p.x,w=Mathf.Abs(x),y=p.y,z=p.z;
            if(y< (id==13?-285:-212)||w>250||z< -309||z>155)return Vector3.zero;
            float upper=S(12,68,y);
            float brow=S(4,17,y)*S(51,28,y)*S(-44,8,z);
            float front=S(-49,-6,z);
            float lower=S(-39,-93,y)*S(-199,-140,y)*S(122,67,w)*front;
            float dx=0,dy=0,dz=0;
            switch(id){
                case 0: // Corinthian bronze, a narrow cheek opening and swept horsehair.
                    float crest=S(120,243,y);
                    float cheek=S(-5,-45,y)*S(-140,-97,y)*S(88,49,w)*front;
                    float rim=G((w-33)/31,(y+19)/10)*front;
                    dx=x*(-.081f*cheek-.042f*upper-.109f*crest);
                    dy=6.1f*rim-5.2f*brow+crest*(.062f*(y-156)-.058f*z);
                    dz=4.6f*rim+5.3f*brow+5.5f*cheek+5*upper-15*crest;
                    break;
                case 1: // Shorten the tall crescent above the crown without
                        // moving the helmet seat, eye line or fitted menpo.
                    float horns=S(98,242,y);
                    dx=-.119f*x*horns;dy=-39*horns;
                    break;
                case 2: // More compact ear cups, less spherical helmet crown.
                    dx=-.062f*x*S(-27,50,y)*S(57,96,w);
                    dy=-.066f*(y-40)*upper;
                    dz=5.7f*brow;
                    break;
                case 3: // Steeper skull cap and a tapered, heavy beard.
                    float beard=S(-46,-90,y)*S(-208,-153,y)*S(131,75,w)*S(-12,16,z);
                    float nasal=G(x/14,(y+12)/38)*S(16,33,z);
                    dx=x*(.029f*upper-.211f*beard-.086f*nasal);
                    dy=14.7f*S(59,173,y)-3.3f*brow-10.5f*beard*G(x/59,(y+121)/67);
                    dz=6.1f*nasal-3*upper+beard*(4.9f+1.83f*Mathf.Cos(x*.19f+.04f*y));
                    break;
                case 4: // Low brass cap with an upturned brim.
                    dx=-x*upper*.047f;
                    dy=-20*S(105,205,y)+3*upper*S(78,106,w);dz=5.3f*brow;
                    break;
                case 5: // Campaign bascinet, raised woolly edges under the chin.
                    dx=.082f*x*lower;
                    dy=-28*S(82,181,y)-4*brow-6.6f*lower;
                    dz=8.4f*brow+5.2f*lower;
                    break;
                case 6: // Flare the lateral crest and pick up the neck rim.
                    dx=.063f*x*S(76,189,y);dy=7.5f*upper*S(80,176,w)-3.8f*brow;
                    dz=6.5f*brow;
                    break;
                case 7: // Narrow the tied cloth and broaden the chin.
                    dx=x*(.038f*lower-.038f*upper);dy=-8*S(106,195,y);
                    dz=2.9f*lower;
                    break;
                case 8: // Bring the fan forward and in against the left rear wrap.
                    // The lowest pleats overlap the crown in height. Follow the
                    // oblique seam so the root, fan and binding move together.
                    float fanTie=S(206,382,y-.67f*z-.44f*x);
                    dx=-.068f*x*upper+38*fanTie;
                    dy=-24*S(121,263,y)+11*lower-24*fanTie;
                    dz=2.1f*lower+40*fanTie;
                    break;
                case 9: // Compact felt cap, asymmetric tilt. Tuck the beard at the neck.
                    dx=x*(-.178f*upper-.104f*lower);
                    dy=-78*S(52,235,y)+.046f*x*upper+13*lower;
                    dz=-10*lower;
                    break;
                case 10: // Wider feather fan flanking the existing carved face.
                    dx=x*.078f*S(51,117,w)*S(-84,45,y);dy=10*upper;
                    break;
                case 11: // Tighten the winged hair knots to the central topknot.
                    dx=-.493f*x*S(41,121,y);dy=6.2f*S(61,157,y);
                    dz=-.102f*(z+55)*upper;
                    break;
                case 12: // Arc of the turban above the mail. Longer whiskers.
                    dx=.056f*x*upper-.062f*x*lower;
                    dy=13*S(51,119,y)-8*lower;dz=5.1f*lower;
                    break;
                case 13: // The old beard and chest are one shell. Cut in beneath the
                         // chin and roll the lower portion back into the plaid.
                    float throat=S(-84,-159,y)*S(-285,-171,y)*S(160,73,w)*S(-162,6,z);
                    float jaw=S(-35,-108,y)*S(-223,-132,y)*S(144,91,w)*S(-162,-36,z);
                    float mane=S(-66,36,y)*S(48,83,w);
                    float sideburn=S(33,72,w)*S(-44,-86,y)*S(-193,-132,y)*S(-136,-53,z);
                    dx=x*(-.32f*jaw+.124f*upper+.073f*mane);
                    dy=7*upper-11*mane+9*jaw+8*sideburn;
                    dz=-66*throat-6*jaw-18*sideburn+.094f*x*upper;
                    break;
                case 14: // Narrow crown shoulders of the lacquered guard helmet.
                    float wing=S(86,157,y)*S(27,87,w);
                    dx=-x*(.062f*upper+.193f*wing);
                    dy=-32*S(74,205,y)-6*wing;dz=6*brow+16*wing;
                    break;
                case 15: // Taller rear and sloping felt front.
                    dy=upper*(.042f*x-.062f*z)-23*S(60,263,y);dx=.043f*x*upper;
                    break;
                case 16: // Sweep back the tip of the plume.
                    float quill=S(111,272,y);
                    dx=21*quill;dy=-17*quill-4*brow;dz=5*brow-24*quill;
                    break;
                case 17: // Give the head ties a rounder crown.
                    float neck=S(-96,-134,y)*S(-206,-162,y)*S(85,50,w)*S(-137,-75,z);
                    dx=.028f*x*upper;dy=14*upper;dz=.028f*(z+50)*upper+8*neck;
                    break;
                case 18: // Lower the bun onto the back of the skull.
                    dx=-.043f*x*upper;dy=-14*S(89,218,y);dz=-11*upper;
                    break;
                case 19: // Preserve the shoulder ornament as the hair lifts.
                    float hair=upper*S(159,114,w);
                    dy=11*hair;dx=.067f*x*hair;dz=5*hair;
                    break;
            }
            // Very narrow UV triangles cross the headset and plume bases.
            float strength=id==2||id==16?.47f:id==9?.8f:1;
            return new Vector3(dx,dy,dz)*strength*S(250,205,w)*S(-309,-264,z)*S(155,133,z)*(id==13?1:S(-212,-187,y));
        }
    }
}
