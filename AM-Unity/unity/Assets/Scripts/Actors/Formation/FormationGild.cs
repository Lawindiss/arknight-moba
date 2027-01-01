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
        Coin4[] oldCoins4,currentCoins4;
        float coinAt4=float.NegativeInfinity,coinStep4;
        void Track4(Snapshot view)
        {
            if(coinAt4!=view.time){
                coinStep4=view.time-coinAt4;
                oldCoins4=coinStep4>0&&coinStep4<=.101f?currentCoins4:null;
                currentCoins4=view.coins4;
                coinAt4=view.time;
            }
            running4|=view.gifts4?.Length>0||view.coins4?.Length>0;
        }
        // One silhouette strip per visible bottle. The black glass, gold sleeve and
        // glint share the passes of the original diamond. No added scene objects.
        static readonly float[] BottleY4={0,.055f,.12f,.57f,.63f,.71f,.75f,.90f,.94f,1};
        static readonly float[] BottleX4={.33f,.41f,.43f,.43f,.38f,.21f,.16f,.16f,.19f,.19f};
        void Champagne4(Vector3 floor,float scale,float drift,int pass,bool live){
            float a=.148f+.055f*drift;
            var side=Screen4(a);var axis=Perp4(side);var at=floor+up124*.117f;
            if(pass==3){
                for(int i=0;i<BottleY4.Length;i++){
                    float v=BottleY4[i];
                    var center=at+axis*(v*2.43f*scale);
                    var edge=side*(scale*BottleX4[i]*1.29f);
                    NodeE(center-edge,.33f,.43f+.14f*v,2,false);
                    NodeE(center+edge,.67f,.43f+.14f*v,2,i!=0);
                }
            }else if(pass==4){
                Cell4(at+axis*scale*.84f,side,axis,1.08f*scale,.88f*scale,.32f,.34f,.38f,.32f);
                Cell4(at+axis*scale*2.14f,side,axis,.48f*scale,.68f*scale,.41f,.41f,.18f,.18f);
                Cell4(at+axis*scale*1.42f,side,axis,.92f*scale,.1f*scale,.39f,.44f,.22f,.12f);
                Cell4(at+axis*scale*.89f-side*scale*.4f,side,axis,.082f*scale,1.11f*scale,.42f,.42f,.16f,.16f);
            }else if(live){
                var glint=Screen4(drift*.42f);
                Cell4(at+axis*scale*2.37f,glint,Perp4(glint),1.23f*scale,1.73f*scale);
            }
        }
        void CoinView4(float now,float elapsed)
        {
            if(!Ready4("swire2"))return;
            // Six material passes for a full trap group. Budget no longer scales
            // with each trap, and moving projectiles have priority over ornament.
            if(snapshot.gifts4?.Length>0){
                for(int pass=0;pass<6;pass++){
                    if(!room4 || (!rich4 && (pass==1 || pass==2)))continue;
                    int n=0;
                    foreach(var g in snapshot.gifts4){
                        if(g==null||g.remaining<=elapsed||n>=64)continue;
                        var center=To4(g.x,g.z);if(!OnScreen(center,4))continue;
                        float scale=Clamp01((g.remaining-elapsed)*4);
                        float f=Sin(now*4+g.x);n++;
                        if(pass==0){
                            Cell4(center,Vector3.right,Vector3.forward,5.52f,5.52f);continue;
                        }
                        if(pass==1){
                            Cell4(center,Vector3.right,Vector3.forward,2.67f,2.67f);continue;
                        }
                        if(pass==2){
                            Cell4(center,right124,up124,3.33f,3.33f);continue;
                        }
                        scale*=g.armed?1:.71f;
                        Champagne4(center,scale,f,pass,g.armed);
                    }
                    switch(pass){
                        case 0:Finish4(16,Hue4(0xffd576,.54f),Floor4);break;
                        case 1:Finish4(203,Hue4(0xfff2cd,.83f),Floor4+1);break;
                        case 2:Finish4(2,Hue4(0xffca60,.39f),Veil4);break;
                        case 3:Finish4(205,Hue4(0x1e3039,.97f),Veil4+1);break;
                        case 4:Finish4(205,Hue4(0xffe096),Veil4+2);break;
                        case 5:Finish4(207,Hue4(0xffea95),Veil4+3);break;
                    }
                }
            }

            foreach(var coin in snapshot.coins4??Array.Empty<Coin4>()){
                if(coin==null || !room4 || coin.remaining<=elapsed)continue;
                var pos=To4(coin.x,coin.z);
                if(!OnScreen(pos,5))continue;
                if(oldCoins4!=null&&elapsed<coinStep4){
                    foreach(var previous in oldCoins4){
                        if(previous==null||previous.id!=coin.id||previous.owner!=coin.owner)continue;
                        pos=Vector3.Lerp(To4(previous.x,previous.z),pos,elapsed/coinStep4);break;
                    }
                }
                var target=pos+up124*2;
                var d=Aim4(new Vector3(coin.dx,0,coin.dz));
                float swing=Abs(Sin(now*31+coin.x*.17f));
                Beam4(210,target-d*3.65f,target,1.2f,0xffdb7b,1,Air4-3);
                Beam4(43,target-d*3,target,1.76f,0xffb629,.84f,Air4-4);
                Place4(128,target,.74f+1.03f*swing,1.83f,-18,Hue4(0xfffb9a,.98f),Air4);
                Place4(203,target,.65f+.85f*swing,1.66f,-18,Hue4(0xfffcf2,.96f),Air4+1);
                Place4(207,target+up124*.54f,1.11f,1.17f,31,Hue4(0xffffdc),Air4+2);
            }
        }
        void Gild4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;int h=e.audioSlot;
            Vector3 d=Forward4(s.a,s.b);
            float k=Fade4(t,.083f,.43f)*a,angle=Bearing3(d);
            if(e.type=="attack"){
                var m=p+up124*1.68f+d*1.66f;
                Film4(167,m,6.21f,6.2f,t,k*1.24f,Air4,angle);
                Beam4(210,m,s.b+up124*1.92f,1.81f,0xffe497,k,Air4-1,.78f,.32f);
                Sweep4(134,p,Atan2(d.z,d.x)+t-.35f,2.34f,3.33f,1.31f,1.11f,1.87f,0xffd878,k,Air4);
            }
            if(e.type=="hit"){
                var c=s.b+up124*2.01f;
                Film4(h<0?168:166,c,6.73f,6.73f,t,k*1.19f,Air4,angle);
                Scatter4(205,c,Rad4(angle),5.3f,3.59f,.55f,t,0xffda80,a,11,Air4+1,1.38f,.8f,e.id);
                if(h==2){
                    Beam4(210,c-d*1.74f,c+d*2.32f,1.35f,0xffdf89,k,Air4-2);
                    Shine4(c,2.47f,0xffc43e,k);
                }
            }
            if(e.type=="skill"){
                if(h==0){
                    Film4(162,p+up124*1.74f,8.45f,8.45f,t,k,Veil4);
                }else if(h==1){
                    Film4(164,s.b,8.44f,8.37f,t,k,Floor4,0,true);
                    Film4(170,s.b+up124*1.33f,8.12f,8.12f,t,k,Veil4);
                }else{
                    Film4(165,p+up124*1.85f,9.58f,9.58f,t,k,Air4-2,angle);
                    Film4(169,p+up124*1.43f,8.46f,8.46f,t,k,Veil4);
                    for(int j=0;j<6;j++){
                        float w=Tau4*j/6+4*t;
                        var m=p+Compass4(w)*(2.2f+1.67f*(1-t))+up124*(1.84f+.69f*Sin(w));
                        Place4(128,m,1.21f*Abs(Cos(w)),1.24f,w*19,Hue4(0xffffc4,k),Veil4+1);
                        Place4(203,m,.89f*Abs(Cos(w)),.96f,w*19,Hue4(0xffef9a,k),Veil4+2);
                    }
                }
            }
            if(e.action=="heal"){
                var u=Visible(e.to);if(u?.alive!=true)return;
                var center=Place124(u);
                Film4(163,center+up124*.9f,9.41f,8.81f,t,k,Air4-2);
                for(int i=0;i<4;i++){
                    float w=i*PI*.5f+2.6f*t;
                    var m=center+Compass4(w)*2.41f+up124*(.68f+3.47f*t);
                    Place4(163,m,1.28f,1.28f,0,Hue4(0x74f6c9,k),Air4);
                    Place4(2,m,2.26f,2.26f,0,Hue4(0x4afed1,k*.43f),Air4-1);
                }
                Sweep4(210,center,4*t,5.98f,2.79f,1.14f,1.07f,1.61f,0xffe6a1,k);
            }
            if(e.action=="explode"){
                var center=s.b;
                float scale=2*e.radius;
                Film4(166,center+up124*1.24f,scale*1.38f,scale*1.38f,t,k,Air4);
                Place4(208,center,scale,scale,t*42,Hue4(0xffbf56,k),Floor4,true);
                Film4(170,center+up124*1.39f,scale*1.44f,scale*1.46f,t,k,Veil4);
                Scatter4(206,center+up124*1.19f,1.57f,4.37f,3.75f,.99f,t,0xffc14e,a,16,Air4,2.17f,1);
                Scatter4(207,center+up124*.66f,1.57f,4.13f,3.44f,.78f,t,0xfff3be,a,9,Air4+1,2.86f,1);
                Shine4(center+up124,4.6f,0xffd873,k);
            }
            if(e.action=="shot"){
                var at=s.a+up124*2.11f+d*1.48f;
                Film4(165,at,4.72f,4.72f,t,k,Air4,angle);
                Scatter4(207,at,Rad4(angle),2.78f,2.76f,.38f,t,0xffdc8f,a,7,Air4,1,1,e.id);
            }
        }
    }
}
#endif
