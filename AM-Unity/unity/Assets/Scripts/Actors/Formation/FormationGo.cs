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
        // The visual outer edge is the real square. Do not treat the radius
        // of the circle through the four corners as a spell radius.
        // Opposing ink washes converge under the real square. They are not tokens.
        void Inlay4(Vector3 p,float half,float age,float fade,bool danger)
        {
            float s=Clamp01(age/.97f);
            float open=Ease4(s*1.83f),pulse=fade*Fade4(s,.18f,.46f);
            if(pulse<.012f)return;
            for(int i=0;i<2;i++){
                float yaw=i*PI+open*1.91f+.64f;
                float rad=half*(.35f+.41f*open);
                int tint=i==0?0x17272a:0xf5ebca;
                Sweep4(76,p,yaw,2.81f,rad,half*.43f,.014f,0,tint,.71f*pulse,-43,-.21f*half);
                Sweep4(186,p,yaw+.6f,2.32f,rad*.88f,half*.31f,.07f,0,tint,.66f*pulse,-42,-.22f*half);
                Sweep4(45,p,yaw+.23f,2.64f,rad,half*.071f,.08f,0,danger?0xff9754:0xffde95,.92f*pulse,-37,-.21f*half);
                if(rich4)for(int j=0;j<4;j++){
                    float v=(j*.37f+age*.68f)%1f;
                    Vector3 w=p+Compass4(yaw+.67f+v*1.55f)*half*(.69f-.54f*v);
                    Place4(203,w,1.38f,.93f,48+j*32,Hue4(danger?0xff9968:0xffea99,Fade4(v)*pulse),-36,true);
                }
            }
        }
        void Table4(Vector3 p,float halfExtent,float age,bool casting,string side)
        {
            bool danger=side!=team;
            float k=casting?.63f:.91f;
            float f=Ease4(age*(casting?1.2f:2.75f));
            float u=Repeat(age*.96f,1);
            int hue=danger?0xff875d:0xffda7d;
            float r=halfExtent;
            float alpha=casting?k:Clamp01(age*8+.37f)*k;
            // The old board supplies the 13x13 grid and true border.
            // Use the inner fillets for the motifs. No texture crosses the play edge.
            if(!casting){
                if(age<1f)Inlay4(p,r,age,k,danger);
                Place4(78,p,r*1.97f,r*1.97f,0,Hue4(0x0b1e1b,.61f*k),-48,true);
                Film4(95,p,1.36f*r,1.36f*r,.32f+.14f*Sin(age*2),.74f*k,-38,age*7,true);
                if(age<1.4f){
                    Film4(93,p,1.97f*r,1.97f*r,age/1.4f,k*1.28f,-35,0,true);
                    Film4(94,p,1.85f*r,1.85f*r,age/1.4f,k,-33,0,true);
                }
            }
            for(int i=0;i<4;i++){
                float sx=(i==1||i==2)?1:-1,sz=i>=2?1:-1;
                var corner=p+new Vector3(sx,0,sz)*(r-1.28f);
                var d=i%2==0?Vector3.right*-sx:Vector3.forward*-sz;
                Vector3 to=corner+d*((2*r-2.56f)*f);
                float w=casting?1.56f:2.37f;
                Place4(56,corner,w*1.73f,w*1.73f,0,Hue4(hue,alpha*.62f),-37,true);
                Place4(203,corner,w,w,0,Hue4(0xfff2d6,alpha),-36,true);
                Place4(54,corner,w*.43f,w*.43f,0,Hue4((i&1)==0?0x1d2132:0xfff5de,alpha),-35,true);
                if(age<1.1f)Beam4(76,corner,to,.89f,hue,alpha*Clamp01(1.1f-age),-38);
                if(!casting&&rich4){
                    var spark=Vector3.Lerp(corner,to,u);
                    Place4(67,spark,2.22f,2.22f,u*90,Hue4(hue,k*Fade4(u)),Veil4);
                }
            }
        }
        void Stones4()
        {
            if(!Ready4("wang"))return;
            int n=0;
            foreach(var u in snapshot.units??Array.Empty<Unit>()){
                if(!room4||n>=28)break;
                if(u==null||!u.alive||!(u.chess23||u.kind=="chess167")||u.team!=team)continue;
                var p=Place124(u);
                if(!OnScreen(p,4))continue;
                bool white=u.color167=="white"||u.name=="白棋";
                float r=white?2.5f:1.25f;
                // Existing live contact distances in the joint build. Allies only.
                Place4(16,p,2*r,2*r,0,Hue4(white?0x98ffeb:0xffc762,.47f),Floor4,true);n++;
            }
        }
    }
}
#endif
