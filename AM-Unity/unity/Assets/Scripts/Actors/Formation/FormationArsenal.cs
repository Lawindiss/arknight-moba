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
        // A compact silhouette for each throwing weapon, assembled with the
        // source materials. The head position always comes from the current shot.
        void Forge4(Vector3 p,Vector3 d,float a,int slot,float now)
        {
            var n=Perp4(d);float w=Bearing3(d);
            bool spear=slot==2, hot=slot==1, axe=slot==0;
            int glow=axe?0x7be4ff:hot?0xff641a:spear?0xffca7c:0x738aff;
            int edge=axe?0xa8f5ff:hot?0xffe37f:spear?0xffdaa4:0xa8c2ff;
            float len=hot?1.65f:spear?3.78f:2.1f;
            var tail=p-d*len;
            Place4(2,p,2.71f,2.58f,w,Hue4(glow,.58f*a),Air4-5);
            Beam4(54,tail,p,.43f,0x231b24,a,Air4-1);
            Beam4(52,tail+n*.09f,p+n*.09f,.22f,edge,a,Air4);
            if(axe){
                // Double scalloped frost blade and socket around the rotating handle.
                for(int i=-1;i<=1;i+=2){
                    var face=p+n*.74f*i;
                    Place4(138,face,1.2f,1.63f,w-90*i,Hue4(0x153447,a),Air4+1);
                    Place4(138,face+n*.14f*i,1.16f,1.53f,w-90*i,Hue4(0x75caff,a),Air4+2);
                    Place4(171,face+n*.35f*i,.82f,1.61f,w-90*i,Hue4(0xd9fdff,a),Air4+3);
                }
                Place4(205,p,.92f,.81f,w,Hue4(0xc4f6ff,a),Air4+3);
            }else{
                Place4(54,p-d*.35f,spear?3.74f:2.05f,spear?1.03f:.67f,w,Hue4(0x271a18,a),Air4);
                Place4(188,p-d*.14f,spear?3.79f:1.89f,spear?.98f:.71f,w,Hue4(edge,a),Air4+1);
                Place4(52,p,spear?2.69f:1.54f,spear?.74f:.43f,w,Hue4(0xfffbd3,a),Air4+2);
                Place4(205,p-d*(spear?1.27f:.86f),.69f,spear?1.74f:1,w,Hue4(glow,a),Air4+1);
                if(spear)Place4(196,p-d,3.62f,3.2f,w,Hue4(0xffb955,a),Air4+3);
            }
        }
        void Catapult4(Vector3 p,Vector3 d,float run,float now,int slot)
        {
            float w=Bearing3(d);
            Vector3 trail=p-d*Max(1,run);
            int hue=slot==0?0x44b9ff:slot==1?0xff3f0e:slot==2?0xff943b:0x4177ff;
            bool r=slot==2;float size=r?3.3f:1.63f;
            Beam4(184,trail,p,size,hue,.95f,Air4-4,.27f,-.17f);
            Beam4(183,trail,p,size*.87f,hue,.84f,Air4-3,.19f);
            if(slot==0){
                Place4(160,p,3.57f,3.41f,now*870,Hue4(0x9deaff,.77f),Air4-1);
                Forge4(p,Screen4(Rad4(w+now*934)),1,slot,now);
            }else{
                if(slot==1)Tile4(170,p-d*.86f,3.19f,2.63f,0,2+FloorToInt(now*52)%8,4,4,Hue4(0xffad68,.96f),Air4-2);
                if(r)Beam4(47,trail-d,p-d*.75f,3.46f,0x5e402f,.82f,Air4-6,.27f,.37f);
                Forge4(p,d,1,slot,now);
            }
        }
        void Arming4(Vector3 p,float now)
        {
            Film4(150,p+up124*1.41f,7.12f,6.35f,.49f+.27f*Sin(now*5),.9f,Veil4);
            for(int i=0;i<2;i++){
                float q=Repeat(now*1.7f+i*.5f,1);
                var mark=p+up124*(.41f+q*3.32f)+right124*(i==0?2.44f:-2.51f);
                Tile4(170,mark,2.19f,2.61f,.2f,Min(15,2+(int)(q*12)),4,4,Hue4(0xff7d34,Fade4(q)*.89f),Veil4+1);
            }
        }
        void Arsenal4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;int slot=e.audioSlot;
            bool r=slot==2,q=slot==0,hot=slot==1;
            float k=Fade4(t,.081f,.39f)*a;
            Vector3 d=Forward4(s.a,s.b);
            var m=s.a+up124*1.85f+d*1.47f;
            float angle=Bearing3(d);
            if(e.type=="hit"){
                var c=s.b+up124*1.98f;
                int id=q?147:hot?149:r?153:155;
                float size=r?10.25f:q?7.82f:hot?5.72f:6.16f;
                int hue=q?0x63d9ff:hot?0xff6123:r?0xffb34f:0x627dff;
                Film4(id,c,size,size,t,1.21f*k,r?Veil4:Air4,r?90:angle);
                if(q){
                    for(int i=-1;i<=1;i++){
                        var tip=s.b+right124*i*1.36f+up124*(Ease4(t*2.5f)*(i==0?3.77f:2.42f));
                        Beam4(54,s.b,tip,1.31f,0x368bdd,k,Air4-4);
                        Beam4(54,s.b,tip+up124*.51f,.75f,0xc7ffff,k,Air4-3);
                    }
                    Place4(66,s.b,6.61f,6.61f,0,Hue4(hue,k),Floor4,true);
                }
                if(r){
                    Place4(196,c,6.12f,6.03f,angle,Hue4(0xffb337,k),Air4-2);
                    Film4(152,c,10.5f,10.33f,t,k,Veil4+2);
                    Beam4(45,c-d*4.8f,c+d*5.27f,.75f,0xffe0a7,k,Air4);
                }
                Scatter4(q?54:188,c,Rad4(angle),4.11f,r?5.66f:3.61f,.57f,t,hue,a,hot?6:12,Air4+1,1.4f,q?.53f:1.75f,e.id);
                Shine4(c,r?5.5f:hot?2.47f:3.28f,hue,k);
            }
            if(e.type=="attack"){
                var tip=p+up124*1.72f+d*1.59f;
                if(hot)Film4(148,tip,6.1f,6.42f,t,k*.9f,Air4,angle);
                else Film4(155,tip,4.83f,4.83f,t,k*.77f,Air4,angle);
            }
            if(e.type=="skill"){
                if(q)Film4(145,m,8,9,t,k,Air4-2);
                if(hot){
                    Film4(148,p+up124*2.37f,8,8,t,k,Air4-2);
                    Scatter4(188,p+up124*.83f,1.53f,2.99f,4.97f,.46f,t,0xff5b25,a,15,Air4,1.64f);
                }
                if(r){
                    Film4(151,m,10.88f,10.6f,t,k,Veil4,angle);
                    float f=Clamp01(t/.47f);
                    if(f<1)Forge4(m+d*(1-f)*1.56f,Aim4(d),Fade4(f),2,e.time);
                }
            }
            if(e.type=="ceobeShot149w"){
                if(r){
                    Film4(152,m,9.56f,9.56f,t,k,Air4-1,angle);
                    Film4(153,m-d*.81f,6.27f,6.27f,t,k,Veil4,angle);
                    Scatter4(188,m,Rad4(angle+180),2.76f,4.24f,.38f,t,0xffb060,a,13);
                }else Place4(160,m,4.66f,4.66f,angle-270*t,Hue4(0x35a8ff,k),Air4-2);
            }
        }
    }
}
#endif
