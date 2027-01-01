#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal sealed partial class CrystalFinale
        {
            // The render order changes as the slivers cross in flight. Store each centre in view
            // space, but integrate, bounce and rotate in world space before projecting the faces.
            struct Chip
            {
                internal Vector3 start,velocity,axis,centre;
                internal Quaternion basis;
                internal float size,spin,length,radius,age,groundTime;
                internal bool stone;
            }
            const float HalfG=22.0f;
            readonly Chip[] chips=new Chip[82];
            readonly int[] order=new int[82];
            readonly Vector3[] ring=new Vector3[4];
            readonly Vector3 keyLight=new Vector3(-.442f,.767f,-.465f);
            Quaternion toView;

            void BuildDebris()
            {
                toView=Quaternion.Inverse(rotation);
                for(int i=0;i<chips.Length;i++)
                {
                    float a=i*2.399963f+.48f*Unit(i+913);
                    Vector3 v=new Vector3(Cos(a),0,Sin(a));
                    Vector3 side=new Vector3(-v.z,0,v.x);
                    bool stone=i>=54;
                    bool large=i<13;
                    float scale=large?.82f+.69f*Unit(i+35):.105f+.45f*Unit(330+i);
                    float y=stone?.86f:gemRise+(Unit(i+642)-.5f)*3.3f*gemScale;
                    float speed=(large?8f:stone?3.5f:10f)+(stone?8:15)*Unit(530+i);
                    Vector3 velocity=v*speed+Vector3.up*((stone?4:-4)+(stone?6:19)*Unit(i+280));
                    float groundTime=(velocity.y+Sqrt(velocity.y*velocity.y+4*HalfG*(y-.27f)))/(2*HalfG);
                    chips[i]=new Chip
                    {
                        start=v*((stone?3.0f:.48f)+1.34f*Unit(i+890))+Vector3.up*y,
                        velocity=velocity,
                        axis=(v*(Unit(i+230)-.5f)+side+(Unit(i+610)-.5f)*Vector3.up*2).normalized,
                        basis=Quaternion.AngleAxis(15+360*Unit(i+307),v)*Quaternion.AngleAxis(360*Unit(i+587),side),
                        size=scale*(stone?.96f:Max(.83f,gemScale)),
                        radius=.37f+.23f*Unit(760+i),
                        length=stone?.78f:(.82f+1.02f*Unit(224+i)),
                        spin=(i%2==0?-1:1)*(120+(large?300:840)*Unit(3+i)),
                        groundTime=groundTime,
                        stone=stone
                    };
                    order[i]=i;
                }
            }

            static Vector3 Travel(Chip s,float t)
            {
                float t0=Min(s.groundTime,t);
                Vector3 p=s.start+s.velocity*t0-Vector3.up*(HalfG*t0*t0);
                if(t>s.groundTime)
                {
                    float rest=t-t0;
                    float rebound=(2*HalfG*t0-s.velocity.y)*(s.stone?.24f:.33f);
                    p.x+=s.velocity.x*Min(rest,.36f)*.38f;
                    p.z+=s.velocity.z*Min(rest,.36f)*.38f;
                    p.y+=Max(0,rest*(rebound-HalfG*rest));
                }
                return p;
            }

            void Fly(float d,float alpha)
            {
                // The initial impulse gets three crisp frames, then time stretches around the glass.
                float t=.64f*d+.099f*(1-Exp(-13f*d))+.31f*Max(0,d-.55f);
                for(int i=0;i<chips.Length;i++)
                {
                    ref Chip c=ref chips[i];
                    c.age=Max(0,t-(c.stone?.081f:.032f)*Unit(i+631));
                    c.centre=toView*Travel(c,c.age);
                }
                for(int i=1;i<order.Length;i++)
                {
                    int k=order[i],j=i-1;
                    while(j>=0 && chips[order[j]].centre.z<chips[k].centre.z){order[j+1]=order[j];j--;}
                    order[j+1]=k;
                }
                Vector2 North=(Vector2)(toView*Vector3.up);
                foreach(int i in order)
                {
                    ref Chip c=ref chips[i];
                    float age=c.age;
                    if(age<=0)continue;
                    float rest=Max(0,age-c.groundTime);
                    float opacity=alpha*(1-Ease(.16f,.69f,rest));
                    Vector2 p=ground+(Vector2)c.centre;
                    float size=c.size*Clamp(1-c.centre.z*.038f,.66f,1.61f);
                    if(Abs(p.x)>wide+size*2 || Abs(p.y)>span+size*2 || opacity<.01f)continue;
                    if(i<19 || c.stone)
                    {
                        var y=Travel(c,age).y;
                        Haze(p-North*y,size*1.13f,size*.65f,A(Color.black,opacity*.47f*Clamp01(1-y/16)),10);
                    }
                    if(!c.stone && age<.63f)
                    {
                        float heat=(1-Ease(.07f,.61f,age))*opacity;
                        var from=ground+(Vector2)(toView*Travel(c,Max(0,age-.106f)));
                        Ray(p,from-p,size*.48f,A(hue,heat*.76f));
                        Haze(p,size*1.72f,size*1.72f,A(hue,.64f*heat),14);
                    }
                    Quaternion r=toView*Quaternion.AngleAxis(c.spin*(age-.75f*rest),c.axis)*c.basis;
                    Vector3 spine=r*(Vector3.up*size);
                    var a=spine*c.length;
                    var b=-spine*(c.stone?.54f:.67f);
                    var u=r*(Vector3.right*(size*c.radius));
                    var v=r*(Vector3.forward*(size*c.radius));
                    ring[0]=u+spine*.13f;
                    ring[1]=v*.83f;
                    ring[2]=-u*.84f-spine*.21f;
                    ring[3]=-v*1.15f+spine*.19f;
                    for(int k=0;k<4;k++)
                    {
                        var x=ring[k];
                        var y=ring[(k+1)&3];
                        Facet(p,x,a,y,c.stone,age,opacity,size);
                        Facet(p,x,y,b,c.stone,age,opacity,size);
                    }
                    if(!c.stone && i<24)
                    {
                        float shine=Pow(Max(0,Cos(i*31.7f+age*11)),26)*opacity;
                        if(shine>.06f)Flare(p+(Vector2)a,size*2.7f,size*1.38f,ice,shine);
                    }
                }
            }

            void Facet(Vector2 p,Vector3 x,Vector3 apex,Vector3 z,bool stone,float age,float alpha,float size)
            {
                Vector3 n=Vector3.Cross(apex-x,z-x);
                if(n.z>=0)return;
                n.Normalize();
                float l=Clamp01(.32f+Vector3.Dot(n,keyLight)*.74f);
                Color shadow=stone?Hex(0x121522):Color.Lerp(Hex(0x0e071d),ink,.7f);
                Color baseColor=stone?Color.Lerp(Hex(0x61586a),Hex(0xc9b394),l):hue;
                Color tint=Color.Lerp(shadow,baseColor,Clamp01(l*1.29f));
                Color edge=Color.Lerp(tint,stone?Hex(0xffeed0):hot,Clamp01(.22f+l*l));
                float flash=Max(0,1-age*4.6f);
                var tip=Color.Lerp(edge,ice,Clamp01(l*l*.7f+flash*.72f));
                Vector2 a=p+(Vector2)x,b=p+(Vector2)apex,c=p+(Vector2)z;
                Tri(a,b,c,A(Color.Lerp(shadow,tint,.72f),alpha),A(tip,alpha),A(tint,alpha));
                if(size>.32f && !stone)
                {
                    if(l>.46f)Stroke(b,c,.026f*size,A(ice,alpha*(.29f+.61f*l)));
                    Stroke(a,c,.023f*size,A(hot,alpha*.54f));
                }
            }
        }
    }
}
#endif
