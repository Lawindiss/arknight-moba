#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal sealed partial class CrystalFinale
        {
            GUIStyle title,sub,skipHint;
            bool sideCaption,largeCaption;
            internal void CaptionStyle(bool sidebar,bool large)
            {
                sideCaption=sidebar;
                largeCaption=large;
            }
            float LabelIn=>Ease(Result-.05f,Result+.37f,time);
            float LabelOut=>1-Ease(End-.25f,End,time);
            float UnitSize=>Min(span,wide*.83f);

            void Letterbox()
            {
                var dark=Hex(0x05090e);
                float y=span*(1-.105f*Ease(0,.41f,time));
                for(int s=-1;s<=1;s+=2)
                {
                    Vector2 l=new Vector2(-wide,span*s),r=new Vector2(wide,span*s);
                    Vector2 edge=Y*y*s;
                    Quad(l,r,edge+X*wide,edge-X*wide,dark,dark);
                    Stroke(edge-X*wide,edge+X*wide,.025f,A(ice,.27f));
                }
            }

            void Insignia()
            {
                float u=UnitSize;
                float dt=time-Result;
                float reveal=Ease(-.18f,.19f,dt);
                float scale=1+.18f*(1-reveal);
                float k=reveal*LabelOut;
                Color metal=Hex(won?0xffd17e:0xff7969);
                Color edge=Hex(won?0xb4fff9:0xffb390);
                Color bright=Hex(won?0xfff4d4:0xffd5c8);
                Color deep=Hex(0x050a13);
                Haze(Vector2.zero,wide*1.5f,span*1.16f,A(deep,k*.96f),48);
                var centre=Y*(u*.38f);
                Glow(centre,u*.96f,metal,k*.47f,.76f);
                float diamonds=Ease(-.16f,.31f,dt);
                var tip=centre+Y*(u*.163f*scale);
                var foot=centre-Y*(u*.136f*scale);
                float w=u*.110f*scale;
                // Cut-glass insignia. The lower half splits away on a defeat.
                for(int side=-1;side<=1;side+=2)
                {
                    Vector2 right=X*side,corner=centre+right*w;
                    Vector2 off=won?Vector2.zero:(right-Y)*u*.022f*diamonds;
                    Vector2 top=centre+Y*.097f*u*scale;
                    Vector2 bottom=centre-Y*.086f*u*scale;
                    Vector2 elbow=centre+right*.061f*u*scale;
                    Quad(tip,corner,elbow,top,A(bright,k),A(metal,k*.77f));
                    Quad(corner+off,foot+off,bottom+off,elbow+off,A(metal,k),A(deep,k));
                    Tri(top,elbow,bottom,A(deep,k),A(deep,k),A(metal,.77f*k));
                    Stroke(tip,corner,u*.003f,A(Color.white,k));
                    Stroke(centre+right*u*.119f,centre+Y*u*.181f,u*.002f,A(bright,k*.69f));
                    float sign=won?1:-1;
                    for(int j=0;j<3;j++)
                    {
                        float open=Ease(.018f*j-.12f,.35f+.035f*j,dt);
                        Vector2 root=centre+right*u*(.103f-j*.018f)-Y*u*(.018f+j*.039f)*sign;
                        Vector2 apex=root+u*open*(right*(.315f-.061f*j)+Y*sign*(.108f-.025f*j));
                        Vector2 inner=root+(.051f*right-Y*sign*.014f)*u;
                        Tri(root,inner,apex,A(metal,.74f*k),A(bright,.92f*k),A(edge,k*.15f));
                        Stroke(root,apex,u*.0027f,A(bright,k*.67f*open));
                    }
                    var lineStart=centre+right*.17f*u;
                    float reach=Min(wide*.74f,1.11f*u)*Ease(.02f,.56f,dt);
                    var lineEnd=centre+right*reach;
                    if(reach>.22f*u)
                    {
                        Ray(lineStart,lineEnd-lineStart,.0038f*u,A(bright,.93f*k));
                        Dot(lineEnd,.0084f*u,A(metal,k),1.4f);
                    }
                    float below=-.206f*u;
                    Vector2 p=Y*below+right*u*.217f;
                    Ray(p,right*(.405f*u*diamonds),u*.0035f,A(metal,k));
                    Dot(p,u*.008f,A(bright,k));
                    for(int j=0;j<4;j++)
                    {
                        float t=(.994f-.052f*j)*u;
                        var vt=new Vector2(t*side,0);
                        var col=A(metal,(.11f+.05f*j)*k);
                        Stroke(vt+Y*u*.086f,vt-Y*u*.078f-right*u*.054f,.009f*u,col);
                    }
                }
                float pop=Flux(dt,-.08f,.11f,.14f,.51f);
                Dot(centre,.036f*u,A(bright,k),1.64f);
                Flare(centre,u*(.66f+.67f*pop),u*(.084f+.21f*pop),metal,(.68f+.28f*pop)*k);
                Flare(tip,u*.62f,u*.193f,bright,.97f*pop);
                for(int i=0;i<46;i++)
                {
                    float x=.23f+1.04f*Unit(532+i);
                    float y=Repeat(Unit(853+i)+dt*(.11f+.30f*Unit(755+i)),1);
                    float opacity=(1-Abs(2*y-1))*(.34f+.36f*Sin(i*125+dt*5));
                    var p=u*new Vector2(x*(i%2==0?1:-1),(y-.5f)*(won?1:-1));
                    Dot(p,u*(.0016f+.0042f*Unit(31+i)),A(metal,k*opacity),1.7f);
                }
            }
            static GUIStyle Type(Font font,int pixels,FontStyle weight)
            {
                var s=new GUIStyle
                {
                    font=font,fontSize=pixels,fontStyle=weight,alignment=TextAnchor.MiddleCenter,
                    clipping=TextClipping.Overflow,wordWrap=false,richText=false
                };
                s.normal.textColor=Color.white;
                return s;
            }
            static readonly string[] WinText={"作","战","胜","利"},LoseText={"作","战","失","败"};
            void Captions(Font font)
            {
                var old=GUI.color;
                var oldText=GUI.contentColor;
                float w=Screen.width,h=Screen.height,u=Min(h,w*.83f);
                GUI.contentColor=Color.white;
                if(title==null || title.fontSize!=RoundToInt(u*.096f))
                {
                    title=Type(font,RoundToInt(u*.096f),FontStyle.Bold);
                    sub=Type(font,RoundToInt(u*.024f),FontStyle.Bold);
                    skipHint=Type(font,Clamp(RoundToInt(h*(largeCaption?.021f:.018f)),13,28),FontStyle.Normal);
                }
                try
                {
                    if(time>=Result-.05f)
                    {
                        float intro=LabelIn,k=LabelOut,dt=time-Result;
                        var letters=won?WinText:LoseText;
                        for(int i=0;i<letters.Length;i++)
                        {
                            float fly=Ease(i*.038f-.05f,i*.038f+.30f,dt);
                            float x=w*.5f+(i-1.5f)*u*(.120f+.031f*(1-intro)+.012f*(1-k));
                            float y=h*.5f+u*(.002f+.033f*(1-fly));
                            var box=new Rect(x-u*.08f,y-u*.078f,u*.16f,u*.16f);
                            GUI.color=A(Color.black,.91f*k*fly);GUI.Label(box,letters[i],title);
                            box.y-=u*.005f;
                            GUI.color=A(Hex(won?(sideCaption?0xe4fbff:0xfff4dc):0xffece4),k*fly);GUI.Label(box,letters[i],title);
                        }
                        GUI.color=A(Hex(won?0xffd17e:0xff9183),k*Ease(.14f,.44f,dt));
                        GUI.Label(new Rect(0,h*.5f+.073f*u,w,.06f*u),
                            won?"V  I  C  T  O  R  Y":"D  E  F  E  A  T",sub);
                    }
                    if(CanSkip)
                    {
                        float opacity=Ease(Impact+.32f,Impact+.53f,time)*LabelOut;
                        float bw=skipHint.fontSize*12f;
                        var strip=new Rect(w-bw-h*.024f,h*.925f,bw,h*.055f);
                        GUI.color=A(Hex(0x0f2230),.84f*opacity);
                        GUI.DrawTexture(strip,Texture2D.whiteTexture);
                        GUI.color=A(Hex(sideCaption?0x00c4e8:0xf5ac45),opacity);
                        GUI.DrawTexture(new Rect(strip.x,strip.y,Max(2,h*.003f),strip.height),Texture2D.whiteTexture);
                        GUI.color=A(Color.white,opacity);
                        GUI.Label(strip,Application.isMobilePlatform?"点击跳过  »":"空格 / 点击跳过  »",skipHint);
                    }
                }
                finally {GUI.color=old;GUI.contentColor=oldText;}
            }
        }
    }
}
#endif
