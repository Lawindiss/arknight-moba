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
        void Note4(Vector3 loc,float size,float turn,int index,float a,int layer=Air4)
        {
            Tile4(116,loc,size*.81f,size,turn,(index&3),2,2,Hue4(0xffefff,a),layer);
        }
        void EchoShot4(Vector3 p,Vector3 d,float run,float now)
        {
            float angle=Bearing3(d);
            Beam4(114,p-d*Max(1.2f,run),p,2.57f,0xcc88ff,.97f,Air4-2,.21f);
            Beam4(113,p-d*Max(1.2f,run),p,1.87f,0xffd3ff,1);
            Place4(2,p,2.97f,2.97f,0,Hue4(0xbc7ff5,.82f),Air4);
            Note4(p,2.14f,.23f*Sin(now*12),1,1,Air4+1);
            Place4(111,p,1.51f,1.63f,angle,Hue4(0xfbbfff,.93f),Air4+2);
        }
        void Aria4(Story4 s,Vector3 p,float t,float a)
        {
            var e=s.e;float turn=Bearing3(s.b-s.a);
            int slot=e.audioSlot;
            float k=Fade4(t,.09f,.42f)*a;
            var c=s.b+up124*2.12f;
            bool ult=slot==2;
            if(e.type=="hit"||e.type=="v23burst"){
                float size=slot<0?5.69f:ult?7.59f:6.52f;
                int id=slot<0?91:slot==0?80:ult?87:83;
                Film4(id,c,size,size,t,k*1.16f,Air4,turn+12);
                Place4(2,c,size*.73f,size*.73f,0,Hue4(ult?0x633dff:0xa636db,k*.48f),Air4-1);
                if(ult||slot==1)Film4(86,s.b+up124*1.34f,size,size,t,k,Veil4);
                if(t<.92f)Note4(c+right124*(-1.42f+t*.46f)+up124*(t*2.39f),1.34f,-.47f+.55f*t,e.id,k,Air4+1);
                Scatter4(67,c,1.67f,4.7f,size*.62f,.48f,t,0xcb9aff,a,9,Air4+1,.83f,1,e.id);
                return;
            }
            if(e.type=="v23wave"){
                var origin=s.a+up124*2.11f;
                var dir=Aim4(c-origin);
                var normal=Perp4(dir);
                float b=e.pulse1511==1?1:-1;
                float f=Ease4(t*2.19f);
                var start=Vector3.Lerp(origin,c,t*t*.91f);
                var end=Vector3.Lerp(origin,c,f);
                Beam4(114,start,end,4.86f,0xb88dfd,k,Air4-3,b*.35f,.23f);
                Beam4(117,start,end,3.83f,0xcd8bff,k,Air4-2,b*.38f);
                Beam4(113,start,end,3.84f,0xdbadff,k,Air4-1,.43f*b,.15f);
                Beam4(113,start,end,2.11f,0xfedeff,k,Air4,.12f*b);
                for(int j=0;j<3;j++){
                    var m=Vector3.Lerp(start,end,(j+1)*.25f)+normal*(b*(1.35f-.61f*j)+t);
                    Note4(m,1.37f,-.24f+.47f*t,j+e.id,k);
                }
                Film4(79,end,7.39f,6.2f,t,k,Air4+2,turn);
                return;
            }
            if(e.type=="v23field"){
                float r=e.radius*(.16f+.83f*Ease4(t));
                float pulse=k*(ult?1.04f:.75f);
                Film4(ult?88:86,s.b,2*r,2*r,t,pulse,Floor4,0,true);
                if(ult && rich4){
                    for(int i=0;i<4;i++){
                        var at=s.b+Compass4(i*PI*.5f+.77f)*(r*.69f)+up124*1.47f;
                        Film4(88,at,9.9f,12.37f,t,pulse*.81f,Veil4+1);
                    }
                }
                Sweep4(113,s.b,t*3,Tau4,r,2.85f,.66f,0,0xd49aff,pulse,Veil4);
                Sweep4(117,s.b,-t*3,Tau4,r*.97f,4.38f,.75f,.12f,0xf497ff,pulse*.78f,Veil4+1);
                Place4(66,s.b,2*r,2*r,t*155,Hue4(0xe0ccff,.56f*k),Floor4,true);
                return;
            }
            if(e.type=="attack"||e.type=="skill"){
                bool basic=e.type=="attack";
                Film4(basic?90:slot==0?79:slot==1?82:85,p+up124*2.07f,8.36f,8.36f,t,k,Air4,turn);
                if(!basic&&slot!=0){
                    float radius=ult?18:11.5f;
                    float u=t/.69f;if(u>=1)return;
                    float r=radius*(.19f+.81f*Ease4(u));
                    Place4(66,s.b,2*r,2*r,-u*90,Hue4(0xc481ff,k*.84f),Floor4,true);
                    Film4(86,s.b,1.73f*r,1.73f*r,u,k*.94f,Floor4+1,0,true);
                }
            }
        }
        // Stage scenery bends around the real combat circle. The backdrop and
        // waveform sit below actors, inside the persistent ally/enemy boundary.
        // One mesh per material for the whole stage, independent of camera yaw.
        void Curtain4(Vector3 p,float r,float age,float a,bool large)
        {
            if(!rich4 || r<=.1f || a<.01f)return;
            int groups=large?6:4;
            float lift=large?1.26f:.65f;
            float turn=age*(large?.23f:-.33f);
            float beat=Pow(.5f+.5f*Cos(Tau4*age),2.24f);
            if(large){
                // Place backlit theatre wings and hanging light shafts in a
                // narrow annulus. Never place a billboard across a target.
                float spin=turn+Tau4/(2*groups);
                for(int pass=0;pass<2;pass++){
                    for(int i=0;i<12;i++){
                        float phase=spin+i*Tau4/12;
                        float spread=.51f;
                        float high=lift*(3.36f+1.22f*Cos(i*2.62f+age*3.2f)+1.76f*beat);
                        for(int j=0;j<=9;j++){
                            float u=j/9f,crest=Sin(PI*u);
                            var dir=Compass4(phase+spread*(u-.5f));
                            var pin=p+dir*r*(.86f+.02f*pass);
                            float height=high*(.67f+.33f*crest);
                            NodeE(pin-dir*.52f,u,.005f,2,false);
                            NodeE(pin+dir*.28f+Vector3.up*height,u,.995f,2,j>0);
                        }
                    }
                    Finish4(pass==0?2:21,Hue4(pass==0?0x321055:0xdba7ff,a*(pass==0?.84f:.39f)),Veil4-3+pass);
                }
            }
            for(int pass=0;pass<2;pass++){
                for(int i=0;i<groups;i++){
                    float mid=turn+Tau4*(i+.5f)/groups;
                    for(int j=0;j<=13;j++){
                        float u=j/13f;
                        float phi=turn+Tau4*(i+u)/groups;
                        var dir=Compass4(phi);
                        float edge=Max(0,Sin(u*PI));
                        float high=lift*(.64f+.36f*Sin(3*age+mid)+.35f*beat);
                        float root=r*(pass==0?.81f:.845f);
                        var low=p+dir*root+Vector3.up*(pass==0?.08f:.38f);
                        var bottom=low-dir*((pass==0?.13f:.032f)*r*edge);
                        var top=low+dir*((pass==0?.05f:.023f)*r*edge)+
                            Vector3.up*(edge*high*(pass==0?4.1f:2.97f)+.27f);
                        float band=pass==0&&i%2==0?.5f:0;
                        NodeE(bottom,u,band+.009f,2,false);
                        NodeE(top,u,band+(pass==0?.491f:.991f),2,j>0);
                    }
                }
                Finish4(pass==0?114:113,Hue4(pass==0?0x9881f5:0xe4b6ff,a*(pass==0?.93f:.92f)),Veil4+pass);
            }
            // Actual four-note sprites, one batched pass. Rise on alternating
            // beats so the inner stage stays free for attacks and other heroes.
            for(int i=0;i<groups;i++){
                float life=Repeat(age*.9f+.37f*i,1),f=Sin(life*PI);
                var radial=Compass4(turn+Tau4*(i+.38f)/groups+.13f*life);
                var tip=p+radial*(r*.845f)+Vector3.up*(lift*(1.61f+3.21f*life));
                float scale=f*(large?3.09f:1.61f);
                var axis=Screen4(.18f*Sin(i+age*2));
                int cell=(i+1)%4;
                Cell4(tip,axis,Perp4(axis),.84f*scale,scale,.003f+.5f*(cell&1),.003f+.5f*(1-cell/2),.494f,.494f);
            }
            Finish4(116,Hue4(0xffedff,a),Veil4+3);
        }
        void Stage4(WorldEffect f,Vector3 p,float now)
        {
            float age=now-f.start;
            bool ult=f.i==2;
            float fade=Clamp01(age*5)*Clamp01((f.end-now)*5)*(f.owner==viewer?.81f:.65f);
            float radius=f.r;
            float pulse=Repeat(age,1);
            float yaw=age*(ult?.46f:-.58f);
            float baseR=radius*.87f;
            Curtain4(p,radius,age,fade,ult);
            int h=ult?0x8755ff:0xce79fd;
            Place4(2,p+up124*.16f,2*radius,2*radius,0,Hue4(h,fade*.24f),Floor4-6,true);
            for(int i=0;i<3;i++){
                float phi=yaw+Tau4*i/3;
                Sweep4(117,p,phi,2.05f,baseR,1.9f+.68f*Sin(phi*4+age*11),.18f,.28f,h,fade*.86f,Floor4);
                if(ult)Sweep4(114,p,phi,1.89f,radius*.75f,3.76f,.37f,.43f,0xab81ff,fade*.73f,Floor4-1);
                if(!rich4&&i>0)continue;
                float q=Repeat(pulse+i*.33f,1);
                var pos=p+Compass4(phi)*baseR+up124*(.72f+2.26f*q);
                Place4(67,pos,1.72f,1.95f,42+15*q,Hue4(0xc3a5fe,fade*Fade4(q,.22f,.62f)),Veil4);
            }
        }
    }
}
#endif
