#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
namespace AshLan
{
    public sealed partial class OperatorMotion
    {
        internal bool tuned257;
        internal string stance257;
        float bowUntil257,hammerAt257,dormant257,awaken257;
        bool skillLeft257,aim257;
        internal bool lowAim257,lowBasic257;
        internal static bool AimsDown257(float x,float z)=>z<-.01f && z<-.48f*Mathf.Abs(x);
        void Reset257()
        {
            bowUntil257=hammerAt257=dormant257=awaken257=0;
            aim257=lowAim257=lowBasic257=false;stance257=null;
        }
        internal bool Facing257(int row,bool basis)=>row>=3&&aim257?skillLeft257:basis;
        void MotionEvent257(Unit u,CombatEvent e)
        {
            if(e.type=="skill"&&(uint)e.slot<3)
            {
                bool axis=Mathf.Abs(e.dirX)+Mathf.Abs(e.dirZ)>.01f;
                float dx=axis?e.dirX:e.x-u.x;
                lowAim257=e.slot==1&&AimsDown257(dx,axis?e.dirZ:e.z-u.z);
                aim257=u.hero=="typhon"&&e.slot!=0&&Mathf.Abs(dx)>.03f;
                skillLeft257=dx<0;
            }
            if(u.hero=="typhon")
            {
                if(e.type=="attackWindup188")lowBasic257=AimsDown257(e.x-u.x,e.z-u.z);
                if(e.type=="attack"&&e.attackLaunched188&&e.slot==2)bowUntil257=e.time+.56f;
                if(e.type=="attackWindup188" || e.type=="attackCancel188")bowUntil257=0;
            }
            if(e.type!="mudrock1512")return;
            if(e.action=="cast")
            {
                if(e.slot==1)hammerAt257=e.time+e.duration;
                if(e.slot==2)dormant257=e.time+e.duration;
            }
            if(e.action=="hammer")hammerAt257=e.time;
            if(e.action=="rise"){dormant257=0;awaken257=e.time+.51f;}
            if(e.action=="cancel"){actionRow=-1;hammerAt257=dormant257=awaken257=0;}
        }
        // The bow clip wraps over its release at 0.033 s. Start on the draw in
        // the last third, wrap through the shot, and stop before the second draw.
        Pose Bow257(AttackMotion188 atk,float now)
        {
            if(now<atk.launchAt)
            {
                float p=Mathf.InverseLerp(atk.startedAt,atk.launchAt,now);
                return new Pose(2,.655f+.34f*p,.34f/Mathf.Max(.001f,atk.launchAt-atk.startedAt),.999f);
            }
            float elapsed=now-atk.launchAt;
            if(now<bowUntil257)return new Pose(5,.022f+.76f*elapsed, .76f,.45f);
            float length=Mathf.Clamp(atk.endAt-atk.launchAt,.16f,.58f);
            return new Pose(2,.044f+.49f*Mathf.Clamp01(elapsed/length),.49f/length,.534f);
        }
        bool Pose257(Unit u,float now,out Pose frame)
        {
            frame=default;stance257=null;
            float age=now-actionStart;
            if(u.hero=="typhon"&&actionRow>=3)
            {
                if(actionRow==4 && age<.43f){frame=new Pose(4,.043f+age*1.19f,1.19f,.56f);return true;}
                if(actionRow==3&&age<.42f){frame=new Pose(3,age/.42f,1/.42f);return true;}
                if(actionRow==5&&age<.40f){frame=new Pose(5,.70f+age*.71f,.71f,.999f);return true;}
                actionRow=-1;
            }
            if(u.hero=="mudrock")
            {
                if(dormant257>now)
                {
                    // Crouch in place until the authority emits rise.
                    float progress=1-Mathf.Clamp01((dormant257-now)*.5f);
                    if(progress<.39f)
                    {
                        stance257="mudrock-begin";
                        frame=new Pose(5,progress/.39f,1/.78f);
                    }
                    else
                    {
                        stance257="mudrock-sleep";
                        frame=new Pose(5,(progress-.39f)/.61f,1/1.22f);
                    }
                    return true;
                }
                if(awaken257>now)
                {
                    stance257="mudrock-awake";
                    frame=new Pose(5,Mathf.Clamp01(1-(awaken257-now)/.51f),1/.51f);
                    return true;
                }
                if(hammerAt257>0 && now-hammerAt257<.39f)
                {
                    if(now<hammerAt257)
                        frame=new Pose(4,.708f*Mathf.Clamp01(1-(hammerAt257-now)/.24f),.708f/.24f,.709f);
                    else frame=new Pose(4,.71f+(now-hammerAt257)*.73f,.78f);
                    return true;
                }
                // Q is a guard, not a free swing (the legacy atlas aliases its idle row).
                if(actionRow>=3)actionRow=-1;
            }
            if(u.hero=="gdglow"&&actionRow>=3)
            {
                if(actionRow==3&&age<.51f){frame=new Pose(3,.13f+1.15f*age,1.15f,.72f);return true;}
                if(actionRow==4&&age<.94f){frame=new Pose(4,age/1.06f,1/1.06f);return true;}
                if(actionRow==5&&age<4.15f){frame=new Pose(5,age/4.15f,1/4.15f);return true;}
                actionRow=-1;
            }
            return false;
        }
    }
}
#endif
