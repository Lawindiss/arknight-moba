#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Sampled from the F_Muzzle bone after applying both skeletons' constraints.
        internal static readonly Vector2[] Tips125={new Vector2(3.8827f,8.1455f),new Vector2(3.5150f,8.6831f),new Vector2(3.2969f,8.9521f),new Vector2(3.2089f,9.0572f),new Vector2(3.1046f,9.1647f),new Vector2(3.2174f,9.0493f),new Vector2(3.6295f,8.5573f),new Vector2(3.8924f,8.1480f),new Vector2(3.7506f,8.3294f),new Vector2(3.4053f,8.7331f),new Vector2(3.2314f,8.8778f),new Vector2(3.1952f,8.8669f),new Vector2(3.1448f,8.8682f),new Vector2(3.3006f,8.6568f),new Vector2(3.7239f,8.0740f),new Vector2(3.9879f,7.5902f),new Vector2(3.8841f,7.7313f),new Vector2(3.5965f,8.1319f),new Vector2(3.4546f,8.2888f),new Vector2(3.4289f,8.3032f),new Vector2(3.3822f,8.3525f),new Vector2(3.5155f,8.1962f),new Vector2(3.8864f,7.6722f),new Vector2(4.1109f,7.2773f),new Vector2(3.9994f,7.5406f),new Vector2(3.6988f,8.0745f),new Vector2(3.5226f,8.3583f),new Vector2(3.4542f,8.4924f),new Vector2(3.3610f,8.6503f),new Vector2(3.4562f,8.5913f),new Vector2(3.8176f,8.1590f),new Vector2(4.0387f,7.8396f),new Vector2(3.9496f,7.5080f),new Vector2(3.7640f,7.9339f),new Vector2(3.5705f,8.2860f),new Vector2(3.4283f,8.4963f),new Vector2(3.3595f,8.5607f),new Vector2(3.3442f,8.5164f),new Vector2(3.3478f,8.4142f),new Vector2(3.3534f,8.2891f),new Vector2(3.3733f,8.1423f),new Vector2(3.4373f,7.9460f),new Vector2(3.5646f,7.6895f),new Vector2(3.7410f,7.3845f),new Vector2(3.9202f,7.0867f),new Vector2(4.0534f,6.8906f),new Vector2(4.1111f,6.8854f),new Vector2(4.0803f,7.0988f),new Vector2(3.9595f,7.4739f),new Vector2(3.7738f,7.8995f),new Vector2(3.5808f,8.2496f),new Vector2(3.4394f,8.4574f),new Vector2(3.3708f,8.5212f),new Vector2(3.3543f,8.4809f),new Vector2(3.3554f,8.3875f),new Vector2(3.3575f,8.2748f),new Vector2(3.3733f,8.1423f),new Vector2(3.4331f,7.9605f),new Vector2(3.5567f,7.7170f),new Vector2(3.7300f,7.4217f),new Vector2(3.9075f,7.1285f),new Vector2(4.0408f,6.9318f),new Vector2(4.0996f,6.9235f),new Vector2(4.0698f,7.1341f),new Vector2(2.5127f,9.5763f),new Vector2(2.5802f,9.7210f),new Vector2(2.6358f,9.8608f),new Vector2(2.6829f,9.9872f),new Vector2(2.7249f,10.0912f),new Vector2(2.7660f,10.1638f),new Vector2(2.8096f,10.1987f),new Vector2(2.8584f,10.1914f),new Vector2(2.9147f,10.1012f),new Vector2(2.9797f,9.9607f),new Vector2(3.0540f,9.7776f),new Vector2(3.1371f,9.5549f),new Vector2(3.2276f,9.2981f),new Vector2(3.3235f,9.0130f),new Vector2(3.4227f,8.7049f),new Vector2(3.5230f,8.3818f),new Vector2(3.6215f,8.0531f),new Vector2(3.7157f,7.7293f),new Vector2(3.8033f,7.5480f),new Vector2(3.8822f,7.4254f),new Vector2(3.9506f,7.3318f),new Vector2(4.0076f,7.2714f),new Vector2(4.0527f,7.2466f),new Vector2(4.0854f,7.2590f),new Vector2(4.1055f,7.3083f),new Vector2(4.1128f,7.3927f),new Vector2(4.1072f,7.4801f),new Vector2(4.0885f,7.5784f),new Vector2(4.0565f,7.6991f),new Vector2(4.0109f,7.8382f),new Vector2(3.9524f,7.9895f),new Vector2(3.8827f,8.1455f)};
        struct Pulse125
        {
            public CombatEvent e;
            public Vector3 source,contact;
        }
        readonly List<Pulse125> water125=new List<Pulse125>(24);
        int lastWater125;
        readonly Dictionary<string,Vector3> tips125=new Dictionary<string,Vector3>(2);
        bool springActive125;
        void SyncSpring125(float now)
        {
            springActive125=false;
            foreach(var u in snapshot.units??Array.Empty<Unit>())
                if(u!=null && u.alive && (u.Ram125||u.Rider125)){springActive125=true;break;}
            for(int i=water125.Count-1;i>=0;i--)
            {
                var e=water125[i].e;
                if(now-e.time>1.4f || e.time>now+.01f)water125.RemoveAt(i);
            }
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null||e.id<=lastWater125||e.hero!="eyja"||e.slot!=2)continue;
                if(e.type!="springBite125" && e.type!="springRush125" && e.type!="springHit125" && e.type!="springLand125" &&
                   e.type!="springBoard125" && e.type!="springPop125" && e.type!="springJet125" && e.type!="springOff125" && e.type!="springFire125")continue;
                lastWater125=e.id;
                if(now-e.time>1.36f)continue;
                var owner=Visible(e.from);
                Vector3 origin=Ground(new Vector2(e.ox,e.oz));
                if(e.type=="springFire125")
                {
                    var up=camera.transform.up;var right=camera.transform.right;
                    origin=owner?.drawReady125==true?owner.wandDraw125:origin+up*8.24f+right*(owner!=null&&owner.face<0?-3.4f:3.4f);
                }
                if(e.type=="springOff125"&&tips125.TryGetValue(e.from,out var prior))
                {origin=prior;tips125.Remove(e.from);}
                if(water125.Count>=48)water125.RemoveAt(0);
                water125.Add(new Pulse125{e=e,source=origin,contact=Ground(new Vector2(e.x,e.z))+camera.transform.up*(Visible(e.to)?.kind=="hero"?2.55f:1.55f)});
            }
            springActive125|=water125.Count>0;
            if(springActive125){PrepareInk124("eyja");hasInk124=true;}
        }
        void ClearSpring125(){lastWater125=0;water125.Clear();tips125.Clear();springActive125=false;}
        void Riding125(Unit u,Vector3 p,float t,float now)
        {
            var s=u.spring125;
            float v=Mathf.Clamp01(t*8)*Mathf.Clamp01((s.end-now)*5);
            if(v<.01f)return;
            var frame=nativeCells125[(int)Stream125.Water];
            var tip=u.drawReady125?u.wandDraw125:p+up124*8+right124*(u.face<0?-3.4f:3.4f);
            tips125[u.id]=tip;
            Mist125(Stream125.Halo,p,t%frame.w,.89f,v*.92f,-21);
            Mist125(Stream125.Water,p,t%frame.w,.87f,v*1.25f,8094);
            Mist125(Stream125.Tip,tip,t%frame.w,.75f,v*.94f,8095);
            if(u.id==viewer)
            {
                for(int j=0;j<12;j++)
                {
                    float a=j*Tau124/12;
                    low124.Arc(p,Vector3.right,Vector3.forward,16,.113f,a,.436f,Sky,.57f*v,7);
                    low124.Arc(p,Vector3.right,Vector3.forward,15.96f,.19f,a,.048f,Ice,.91f*v,2);
                }
            }
        }
        // Telegraphs only: the dash width, the recast clock and the two reach rings.
        void Lamb125(Unit u,Vector3 p,float t,float now)
        {
            var s=u.spring125;
            if(s.phase==1)
            {
                var d=new Vector3(s.dx,0,s.dz);var side=new Vector3(-s.dz,0,s.dx);
                float len=Mathf.Min(6.5f,16*t);
                for(int j=0;j<2;j++)
                {
                    float sign=j==0?-1:1;
                    Vector3 a=p+side*.83f*sign;
                    for(int k=1;k<=12;k++)
                    {
                        float r=k/12f;
                        var b=p+side*sign*(.83f+1.42f*r+.16f*Mathf.Sin(t*17+5*r))-d*len*r;
                        low124.Band(a,b,side*.58f,Sky,.65f*(1-r));
                        low124.Band(a,b,side*.18f,Ice,1-r);

                        a=b;
                    }
                }

            }
            else
            {
                float left=Mathf.Clamp01((s.end-now)/5f);
                low124.Arc(p,Vector3.right,Vector3.forward,2.3f,.31f,0,Tau124,Ink,.69f,38);
                low124.Arc(p,Vector3.right,Vector3.forward,2.26f,.2f,1.57f,Tau124*left,u.team==team?Sky:Coral,.98f,38);
                if(u.team==team)
                    for(int k=0;k<8;k++)low124.Arc(p,Vector3.right,Vector3.forward,8,.095f,k*Tau124/8,.37f,Sky,.52f,6);

            }
        }
        void DrawSpring125(float now)
        {
            if(snapshot.units!=null)foreach(var u in snapshot.units)
            {
                if(u==null||!u.alive||(!u.Ram125&&!u.Rider125))continue;
                var p=u.drawReady125?u.ramDraw125:Place124(u);
                if(!OnScreen(p,17))continue;
                float age=Mathf.Max(0,now-u.spring125.start);
                if(u.Rider125)Riding125(u,p,age,now);
                else Lamb125(u,p,age,now);
            }
            for(int i=0;i<water125.Count;i++)
            {
                var item=water125[i];var e=item.e;
                float t=now-e.time;if(t<0||t>=1.36f)continue;
                var dest=Ground(new Vector2(e.x,e.z));
                if(!OnScreen(dest,12)&&!OnScreen(item.source,12))continue;
                switch(e.type)
                {
                    case "springRush125":
                        Mist125(Stream125.Start,item.source+up124*1.7f,t,.92f,1.8f); break;
                    case "springBite125":
                        Mist125(Stream125.Start,item.source+up124*2.2f,t*1.48f,.65f,1.48f); break;
                    case "springPop125":
                        Mist125(Stream125.Small,item.contact,t,.78f,1.13f); break;
                    case "springBoard125":
                        Jet125(item.source+up124*3,dest+up124*5.2f,t,.82f);
                        Mist125(Stream125.Splash,dest+up124*2.5f,t,.155f,.92f); break;
                    case "springOff125":
                        Mist125(Stream125.Settle,dest,t,.85f,.95f,-21);
                        Mist125(Stream125.End,dest,t,.87f,1.28f,8094);
                        Mist125(Stream125.LastTip,item.source,t,.7f,.92f,8095); break;
                    case "springLand125":
                        Mist125(Stream125.Splash,dest+up124*1.5f,t,.146f,1.05f); break;
                    case "springHit125":
                    case "springJet125":
                        Mist125(Stream125.Hit,item.contact,t,.94f,1.03f); break;
                    case "springFire125":
                        // Follow targets through flight only. Do not drag an impact along with a moving target.
                        if(t<.15f)
                        {
                            var focus=Visible(e.to);
                            if(focus?.alive!=true)break;
                            item.contact=Place124(focus)+up124*(focus.kind=="hero"?2.55f:1.55f);
                            water125[i]=item;
                        }
                        Jet125(item.source,item.contact,t,.96f);break;
                }
            }
        }
    }
}
#endif
