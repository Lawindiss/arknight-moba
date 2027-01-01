#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal sealed partial class CrystalFinale
        {
            // The breaking lines branch on the facets, not on a screen-sized texture.
            void Fissures(float pressure)
            {
                float detail=Ease(.47f,.84f,time);
                if(detail<=0)return;
                for(int i=0;i<8;i++)
                {
                    float a=.13f+PI*.25f*i+Unit(313+i)*.19f;
                    var f=Dir(a);var n=new Vector2(-f.y,f.x);
                    float progress=Ease(.36f+.29f*Unit(412+i),.90f+.22f*Unit(75+i),time);
                    Vector2 p=focus;
                    for(int k=1;k<=5;k++)
                    {
                        int id=i*19+k;
                        float m=Clamp01(progress*5-k+1);
                        if(m<=0)break;
                        var u=f*(k*.401f)+n*((Unit(id)-.5f)*.51f);
                        u.y*=duel?.82f:1.20f;
                        Vector2 end=Vector2.Lerp(p,focus+u*gemScale,m);
                        float w=(.072f-k*.008f)*gemScale;
                        Stroke(p,end,w*5,A(ink,.74f*detail));
                        Stroke(p,end,w*3,A(hot,(.25f+.42f*pressure)*detail));
                        Stroke(p,end,w,A(ice,detail));
                        if(k==3 || k==2 && (i&1)==0)
                        {
                            var off=end+(.38f*f+(.3f+Unit(id+89)*.29f)*n)*gemScale*m;
                            Stroke(end,off,w*.63f,A(ice,detail));
                        }
                        p=end;
                    }
                    Haze(p,.30f,.30f,A(hot,detail*.9f),10);
                    if(i%3==1)Flare(p,.8f,.40f,hot,progress*detail);
                }
            }

            void Charge()
            {
                float t=Ease(.21f,Impact,time),a=Flux(time,.1f,.51f,1.11f,Impact),s=gemScale;
                if(t<=0 || (far && time<.20f))return;
                // Etched concentric seals contract toward the heart as its pulse accelerates.
                float r=(duel?6.35f:6.9f)+1.7f*(1-t);
                var plinth=ground+Y*.48f;
                Arc(plinth,r,.23f,A(hue,.48f*a),.825f,0,2*PI,0);
                Arc(plinth,r+.08f,.033f,A(ice,.9f*a),.825f);
                Arc(plinth,r+.38f,.024f,A(hot,.55f*a),.825f);
                for(int i=0;i<12;i++)
                {
                    float theta=(2*PI*i)/12+t*.62f;
                    var v=Dir(theta,.825f);
                    Arc(plinth,r+.54f,.091f,A(i%3==0?ice:hot,.93f*a),.825f,theta+.04f,.31f);
                    var c=plinth+v*(r+.52f);
                    var across=Dir(theta+PI/2,.825f);
                    if(i%3==0)
                    {
                        Quad(c+v*.47f,c+across*.2f,c-v*.47f,c-across*.2f,A(ice,a),A(hue,a));
                        Flare(c,1.55f,.80f,hot,a);
                    }
                    else Stroke(c,c+v*.23f,.064f,A(ice,.63f*a));
                }
                float pulse=Ease(.50f,1.19f,time);
                Glow(focus,(4.0f+1.85f*pulse)*s,hue,.74f*t,1.08f);
                for(int i=0;i<54;i++)
                {
                    float f=Repeat((time*.93f+.23f*t+Unit(205+i))*1.47f,1);
                    float opacity=a*Flux(f,0,.12f,.78f,1);
                    Vector2 v=Dir(2*PI*Unit(i+70)+f*.38f), tangent=new Vector2(-v.y,v.x);
                    float offset=Lerp(12,1.68f,f)*s;
                    Vector2 p=focus+v*offset;
                    float w=.021f+.053f*Unit(269+i);
                    var col=i%4==0?ice:hot;
                    Ray(p,(v-.33f*tangent)*(.5f+Unit(10+i)*1.3f),w,A(col,opacity));
                    Dot(p,w*.67f,A(ice,opacity));
                    if(i%6==0)Haze(p,.38f,.38f,A(hue,.67f*opacity),12);
                }
                Fissures(pulse);
                float shaft=Ease(.65f,1.23f,time);
                float burst=Ease(1.14f,Impact,time);
                float flash=Flux(time,.61f,.71f,.72f,.84f)*.56f;
                float power=Max(shaft,flash);
                Glow(focus,s*(2.6f+pulse*2),hot,power*.96f,1.15f);
                Ray(focus,Y*span*1.6f,.59f*power,A(hot,power*.79f));
                Ray(focus,-Y*span*1.6f,.29f*power,A(hue,power*.65f));
                Flare(focus,s*(2.2f+11*power),s*(2.1f+7.5f*power),hot,power);
                // Brief inward snap before the first frame of the fracture.
                Glow(focus,6.8f*burst,ice,burst);
                Dot(focus,s*(.14f+burst*.44f),A(ice,power),1.48f);
            }

            void Front(float d,Vector2 center,float squash,float extra,float factor)
            {
                float t=Clamp01(d/.94f);
                float o=factor*(1-Ease(.18f,.97f,t));
                if(o<=0 || d<0)return;
                float r=extra+19*(1-Pow(1-t,2.6f));
                Arc(center,r,2.18f,A(hue,.57f*o),squash,0,2*PI,0);
                Arc(center,r,.22f,A(ice,o),squash,0,2*PI,0);
                Arc(center,r+.74f,.044f,A(hot,o*.8f),squash);
                for(int i=0;i<19;i++)
                {
                    float a=i*2*PI/19+t*.17f;
                    float len=.08f+.24f*Unit(560+i);
                    Arc(center,r+.37f+Unit(i+91)*.26f,.118f,A(hot,.87f*o),squash,a,len);
                    Arc(center,r-.28f,.28f,A(ice,.76f*o),squash,a+.18f,len*.70f,0);
                }
            }

            void Burst(float d)
            {
                float blast=Exp(-6.2f*d),glare=Exp(-3.46f*d),heat=Exp(-1.64f*d);
                float fade=1-Ease(.77f,2.09f,d);
                if(fade<=0)return;
                Vector2 pit=ground+Y*.55f;
                Haze(pit,10.2f,7.8f,A(Hex(0x0d1019),.70f*fade));
                if(duel || !site.standing)
                {
                    Arc(pit,4.75f,1.0f,A(ink,.76f*fade),.82f,0,2*PI,0);
                    Arc(pit,4.84f,.11f,A(hot,.68f*fade),.82f);
                    for(int i=0;i<8;i++)Arc(pit,4.46f,.34f,A(hue,.55f*fade),.82f,i*PI/4,.57f);
                }
                // Crumbling foundation and an optical wave propagate at different speeds.
                for(int i=0;i<28;i++)
                {
                    float h=Unit(i+200),r=(1-Exp(-3.25f*d))*(4.7f+4*h);
                    float a=6.283185f*Unit(440+i)+.24f*d;
                    Vector2 p=pit+Dir(a,.79f)*r+Y*(1.6f*h*d);
                    float size=(1.1f+1.65f*h)*(.5f+d);
                    float o=fade*Flux(d,.02f,.28f,.58f,1.59f);
                    Haze(p,size*1.33f,size,A(Color.Lerp(Hex(0x1d1a29),ink,.47f),.54f*o),14);
                    Haze(p+Y*.25f,size,.71f*size,A(Color.Lerp(Hex(0x9e96a4),hot,glare),o*.21f),14);
                }
                Front(d,pit,.78f,3.72f,1);
                Front(d-.085f,focus,.44f,2,.71f);
                var star=Vector2.Lerp(focus,pit,Ease(.05f,.82f,d)*.88f);
                Glow(star,17,hue,1.57f*heat);
                Glow(pit,8.3f,hot,fade*.86f,.77f);
                float column=Pow(1-Clamp01(d/1.04f),1.55f);
                for(int i=-1;i<=1;i++)
                {
                    var f=star+X*(i*.92f*column);
                    float k=i==0?1:.44f;
                    Ray(f,Y*span*2.8f,4.65f*column*k,A(hue,column*.95f));
                    Ray(f,Y*span*2.8f,.75f*column*k,A(ice,column));
                    Ray(f,-Y*span*1.67f,2.45f*column*k,A(hot,glare));
                }
                for(int i=0;i<54;i++)
                {
                    float a=i*2.399963f;
                    Vector2 ray=Dir(a,.91f);
                    float speed=Unit(i+65),len=2.3f+speed*17;
                    var cut=i%5==0?ice:i%3==0?hot:hue;
                    var f=focus+ray*(d*(10+speed*12));
                    Ray(f,ray*len,(.16f+.54f*Unit(77+i))*glare,A(cut,.93f*glare));
                    Ray(f,ray*len,.076f,A(ice,glare));
                }
                Glow(star,10.6f,ice,1.8f*glare,1.13f);
                Glints(d,fade);
                Fly(d,fade);
                Flare(star,28.6f,17.9f,hot,Min(1,glare*1.94f));
                Flare(pit,7.7f,1.41f,hot,.68f*fade);
                Haze(focus,16.2f*blast,13.8f*blast,A(ice,.92f*blast));
                Fade(A(ice,blast*.30f));
            }

            void Glints(float d,float fade)
            {
                for(int i=0;i<174;i++)
                {
                    float w=Unit(879+i);
                    float t=d-.1f*Unit(715+i);
                    if(t<0)continue;
                    Vector2 r=Dir(i*2.399963f+.15f*w,.80f);
                    float fly=1-Exp(-(2.6f+w)*t);
                    Vector2 v=r*(5.5f+Unit(601+i)*22.3f);
                    float gravity=Unit(920+i)*13f;
                    Vector2 now=focus+v*fly+Y*t*(2.0f-gravity*t);
                    if(Abs(now.x)>wide+3 || Abs(now.y)>span+3)continue;
                    var tail=((1-fly)*v-Y*(gravity*t*.17f))*.23f;
                    Color tip=i%5==0?ice:i%3==0?hue:hot;
                    float k=(1-Ease(.27f,.70f+.52f*w,t))*fade;
                    if(k<=0)continue;
                    Ray(now,-tail,(.032f+.071f*w),A(tip,k));
                    Dot(now,.013f+.061f*w,A(ice,k),1.33f);
                    if(i%8==1)Flare(now,.50f,.33f,hot,k);
                }
                for(int i=0;i<79;i++)
                {
                    float t=d-.23f*Unit(997+i);
                    if(t<0)continue;
                    float h=Unit(1197+i);
                    var p=ground+Dir(i*2.399963f,.47f)*((3+11*Unit(i+126))*(1-Exp(-3*t)))+
                        new Vector2(.56f*Sin(i*62+t*2.4f),t*(.64f+h*9.8f));
                    float alpha=fade*Ease(0,.28f,t)*(.64f+.36f*Sin(8*t+i));
                    float size=.036f+.080f*Unit(i+920);
                    Haze(p,size*4,size*4,A(hue,alpha*.62f),8);
                    Dot(p,size,A(i%3==1?ice:hot,alpha),1.55f);
                }
            }
        }
    }
}
#endif
