#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using UnityEngine;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {

        // E resolves the whole cone immediately. The spear is a short-lived
        // imprint of that cast, never a delayed projectile or a second hit.
        void Arrow124(Vector2 origin,Vector2 aim,float reach,float t)
        {
            if(!(reach>0 && reach<40))return;
            var root=Ground(origin);
            if(!OnScreen(root,reach+2))return;
            var rot=Billboard(aim);
            var x=rot*Vector3.right;
            var y=rot*Vector3.up;
            var end=Ground(origin+aim*reach);
            float length=Vector3.Dot(end-root,x);
            if(length<.1f)return;
            float alpha=1-Mathf.SmoothStep(0,1,(t-.31f)/.69f);
            float phase=1-(1-t)*(1-t)*(1-t);
            var d=high124;
            // Ground pressure wave, bounded by the real two 30 degree rays.
            float heading=Mathf.Atan2(aim.y,aim.x);
            Vector3 prev=Vector3.zero;
            for(int i=0;i<=28;i++)
            {
                float a=heading+Mathf.PI*(i-14)/84;
                var v=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                var rim=Ground(origin+v*reach);
                if(i>0)
                {
                    low124.Tri(prev,root,rim,Iris,alpha*.14f,0);
                    low124.Face(rim,prev,Vector3.Lerp(root,prev,.986f),Vector3.Lerp(root,rim,.986f),Lilac,alpha*.63f,0);
                    low124.Face(rim,prev,Vector3.Lerp(root,prev,.86f),Vector3.Lerp(root,rim,.86f),Violet,alpha*.2f,0);
                }
                if(i==0||i==28)
                {
                    var w=new Vector3(-v.y,0,v.x);
                    low124.Band(root,rim,w*.18f,Plum,.03f,alpha*.68f);
                    low124.Band(root,rim,w*.075f,Rose,.04f,alpha*.91f);
                }
                prev=rim;
            }
            // Full profile at contact, then a brief forward stretch and optical afterimage.
            var tip=root+up124*2.15f+x*(length*(.862f+.138f*phase));
            float up=Mathf.Clamp01(Vector3.Dot(x,up124));
            float l=Mathf.Max(2,length*(.78f-.093f*t*t)-1.32f*up);
            var nock=tip-x*l;
            var throat=tip-x*2.96f;
            float power=alpha*(1-.31f*t);
            d.Light(nock,tip,y*1.97f,Violet,power*.75f);
            d.Light(nock+x*.87f,tip,y*.73f,Iris,power);
            d.Band(nock,throat+x*.89f,y*.43f,Ink124.Void,alpha);
            d.Band(nock,throat+x*.89f,y*.29f,Violet,alpha);
            d.Band(nock,throat+x*.89f,y*.17f,Rose,alpha);
            d.Band(nock,throat+x*.89f,y*.086f,Star,alpha);

            for(int side=-1;side<=1;side+=2)
            {
                var u=y*side;
                // Recurved head, a darker spine and two separate bevels per face.
                var barb=tip-x*3.95f+u*1.31f;
                var neck=tip-x*2.81f;
                d.Tri(tip+x*.24f,barb-x*.39f+u*.14f,neck-x*.56f,Ink124.Void,alpha);
                d.Tri(tip+x*.09f,barb,neck-x*.31f,side>0?Rose:Iris,alpha);
                d.Tri(tip,barb+x*.16f-u*.14f,neck,side>0?Iris:Plum,alpha);
                d.Tri(tip,tip-x*2.33f+u*.47f,neck,side>0?Pearl:Lilac,alpha);
                d.Tri(tip,neck,neck-x*.7f+u*.23f,Star,alpha);
                d.Tri(tip-x*2.41f+u*.51f,barb-x*1.53f+u*.16f,barb-x*.38f-u*.19f,Iris,alpha*.93f,.04f);
                d.Band(barb-x*.8f+u*.22f,barb+x*.32f-u*.15f,u*.079f,Glint,.05f,alpha);
                // Split vanes at the nock; open gaps keep all three teeth legible in motion.
                for(int j=0;j<3;j++)
                {
                    var f=nock+x*(j*.79f);
                    var a=f-x*(.98f-.15f*j)+u*(1.04f-.14f*j);
                    var b=a+x*(.84f-.07f*j);
                    d.Face(a,f,f+x*1.05f,b,Shadow,alpha,alpha);
                    d.Face(a+x*.063f,f+x*.12f,f+x*.85f,b-u*.065f,side==1?Lilac:Violet,alpha,alpha);
                    d.Tri(a,f+x*.51f,b,j==0?Glint:Rose,alpha);
                    d.Band(a,f+x*.18f,u*.079f,Pearl,alpha);
                }
                for(int j=0;j<7;j++)
                {
                    float pos=Mathf.Repeat(j*.381966f+.6f*phase,1);
                    var a=nock+x*(pos*(l-2)-1.25f)+u*(.76f+.46f*(j%4)+.49f*t);
                    float s=power*Mathf.Sin(Mathf.PI*pos);
                    d.Band(a-x*(2+j%3),a,u*(j%2==0?.084f:.051f),j%2==0?Rose:Iris,0,s);
                    d.Gem(a,x*.25f,u*.079f,j%2==0?Pearl:Glint,s);
                }
                d.Band(nock-x*.6f+u*1.19f,throat+u*.34f,u*.095f,Lilac,0,power*.86f);
                d.Gem(throat-x*1.1f+u*.62f,x*.41f-u*.182f,u*.12f,Lilac,alpha);
            }
            d.Gem(throat,x*.98f,y*.5f,Plum,alpha);
            d.Gem(throat,x*.71f,y*.365f,Rose,alpha);
            d.Gem(throat,x*.46f,y*.205f,Star,alpha);
            d.Star(throat,x*.97f,y*1.43f,Star,alpha*.77f);
            d.Star(nock+x*1.96f,x*.92f,y*.98f,Pearl,alpha*.86f);
            d.Soft(tip-x*.22f,x*.87f,y*.7f,Rose,alpha*.68f);
        }

        void ShardHit124(Vector3 ground,Quaternion rot,float t)
        {
            if(!OnScreen(ground,5))return;
            var p=ground+up124*1.96f;
            var x=rot*Vector3.right;
            var y=rot*Vector3.up;
            var d=high124;
            float grow=1-(1-t)*(1-t),alpha=1-t*t;
            d.Soft(p,x*2.55f,y*2.15f,Plum,alpha*.64f);
            d.Soft(p,x*1.55f,y*1.39f,Iris,alpha*.89f);
            for(int i=0;i<7;i++)
            {
                float a=Tau124*i/7+.31f;
                var v=x*Mathf.Cos(a)+y*Mathf.Sin(a);
                var u=y*Mathf.Cos(a)-x*Mathf.Sin(a);
                var q=p+v*(.14f+grow*(i%2==0?2.36f:1.65f))+x*(t*.67f);
                d.Gem(q,v*(.73f-.34f*t),u*.14f,Shadow,alpha);
                d.Tri(q-v*.5f,q+v*.75f,q+u*.139f,i%2==0?Lilac:Glint,alpha);
                d.Band(q-v*.53f,q+v*.41f,u*.068f,Pearl,alpha*.31f,alpha);
            }
            d.Star(p,x*(1.88f-t),y*(1.5f-t),Pearl,1-t);
        }
    }
}
#endif
