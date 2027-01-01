#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static AshLan.Ink124;
using Cue=AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        void Bolt4(Vector3 p,Vector3 d,float run,int slot,float now)
        {
            var n=Perp4(d);
            float turn=Bearing3(d);
            bool heavy=slot==2;
            float w=heavy?1.46f:slot==0?1.2f:1;
            var root=p-d*Max(run,.91f);
            int color=heavy?0xff1524:0xff6034;
            Beam4(43,root,p,1.89f*w,0x7a071d,.76f,Air4-6);
            Beam4(201,root,p,2.91f*w,color,.98f,Air4-5);
            Beam4(52,root,p,.71f*w,0xffb34e,.96f,Air4-4);
            if(heavy){
                float f=Sin(now*41);
                for(int i=-1;i<=1;i+=2){
                    var trail=root+n*(.74f+.27f*f)*i;
                    Beam4(43,trail,p,.76f,0xff291a,.86f,Air4-3,.33f*i);
                }
                Place4(196,p-2.37f*d,3.52f,3.52f,turn,Hue4(0xff332a,.9f),Air4-2);
            }
            Place4(199,p-.95f*w*d,3.21f*w,1.74f*w,turn,Hue4(0xff462e),Air4);
            Place4(201,p-.46f*d,3.83f*w,1.57f*w,turn,Hue4(0xffe2af),Air4+1);
            Place4(2,p,1.63f*w,1.46f*w,0,Hue4(0xffdcc0,.73f),Air4+2);
        }
        void Sight4(Vector3 p,float now,float left)
        {
            float a=Clamp01(left*4);
            float u=Repeat(now*1.28f,1);
            Film4(158,p+up124*1.22f,7.8f,5.6f,.19f+.13f*Sin(5*now),a,Veil4);
            Place4(198,p,6.67f,6.67f,now*44,Hue4(0xff251d,.83f*a),Floor4,true);
            for(int j=0;j<3;j++){
                var w=Tau4*j/3+now*.88f;
                var at=p+Compass4(w)*3.27f+up124*(.47f+u*.49f);
                Place4(199,at,1.56f,.83f,Bearing3(p-at),Hue4(0xff3019,a),Veil4);
            }
        }
        void Piercer4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;
            int slot=e.audioSlot;
            bool r=slot==2;
            Vector3 d=Forward4(s.a,s.b),v=Aim4(d),n=Perp4(v);
            float turn=Bearing3(d),k=Fade4(t,.062f,.42f)*a;
            var c=s.b+up124*2.03f;var hand=s.a+d*1.86f+up124*2.16f;
            if(e.type=="hit"){
                float size=r?8.9f:6.8f;
                Film4(slot==0?157:160,c,size,size,t,k*1.38f,Air4,turn);
                Place4(108,c,size*.77f,size*.77f,turn+15*t,Hue4(0xff4415,.88f*k),Air4-2);
                if(r||slot==0){
                    Place4(198,c,5.08f,5.07f,t*75,Hue4(0xff541e,k),Air4-3);
                    Beam4(199,c-d*3.3f,c+d*2.14f,1.93f,0xff2f0b,k,Air4);
                    Beam4(201,c-d*3.54f,c+d*3.33f,2.17f,0xffecd0,k,Air4+1);
                }
                Scatter4(201,c,Rad4(turn),2.74f,r?6.88f:4.16f,.59f,t,0xff5423,a,11,Air4+2,1.32f,2.17f,e.id);
                Scatter4(54,c,Rad4(turn),4.41f,4.3f,.36f,t,0x2c1312,a,8,Air4,1.21f,1.23f,e.id);
                Shine4(c,r?4.98f:3.37f,0xff351b,k);
                return;
            }
            if(e.type=="attack" && !r||e.type=="schwarzShot149m"){
                Film4(r?161:slot==0?156:159,hand,r?7.2f:5.6f,r?6.24f:4.9f,t,r?k:.68f*k,Air4,turn);
                Place4(137,hand,3.46f,2.56f,turn,Hue4(0xf84d22,k),Air4+1);
                Beam4(199,hand-d*.58f,hand+d*(2.98f-1.95f*t),1.66f,0xff4417,k,Air4-2);
                if(r||slot==0){
                    Tile4(146,hand-d*t*1.21f+up124*1.72f*t,4.37f,4.37f,0,Min(15,(int)(t*16)),4,4,Hue4(0xb5897c,k*.85f),Veil4);
                    Place4(196,hand,3.58f,3.42f,turn,Hue4(0xffb77b,k),Air4+1);
                }
                return;
            }
            if(e.type!="skill")return;
            if(slot==1){
                var origin=s.a+up124*.92f;var end=p+up124*1.31f;
                Place4(165,origin,5.21f,5.31f,t*60,Hue4(0xed5e38,k),Floor4,true);
                Place4(79,origin,4.76f,3.29f,turn,Hue4(0x942829,k),Floor4+1,true);
                float q=Ease4(t*2.17f);
                Beam4(47,origin-d,end,3.76f,0x362934,k,Veil4+1,.39f);
                Beam4(184,origin-d*2,end,2.89f,0x65171c,k,Veil4+2);
                for(int j=0;j<4;j++){
                    float u=(t-j*.053f)*1.35f;if(u<0||u>=1)continue;
                    Vector3 pos=Vector3.Lerp(origin,end,(.05f+.23f*j)*q)+up124*(.48f+u*2.13f)-d*(1.32f*u);
                    float w=2.99f+u*2.39f;
                    Tile4(146,pos,w,w,.46f*j+.68f*t,Min(15,(int)(16*u)),4,4,Hue4(j%2==0?0x242333:0x643539,k*.74f),Veil4+3);
                }
                Scatter4(201,origin,Rad4(turn+180),1.93f,3.62f,.47f,t,0xf44f2d,a,13,Air4,1.26f);
            }else if(r){
                Film4(161,p+up124*2.31f,9.24f,9.21f,t,k,Air4-3);
                Place4(198,p+up124*2.13f,9-3*t,9-3*t,t*186,Hue4(0xff362a,k),Veil4);
                Scatter4(199,p+up124*2,0,Tau4,5.2f,.61f,1-t,0xff513b,a,11,Air4,0,1.57f);
            }
        }
    }
}
#endif
