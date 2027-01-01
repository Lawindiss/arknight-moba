using UnityEngine;
using Newtonsoft.Json.Linq;

namespace AshLan
{
    public partial class Unit
    {
        // Remaining server seconds. Legacy rooms omit all three fields.
        public float nearlLock2513,nearlRecast2513,nearlDash2513;
    }

    internal static class SunCharge
    {
        internal const float Reach=10f,Radius=1.7f,Window=5f;
        internal static readonly AimShape Guide=new AimShape{shape="line",range=Reach,radius=Radius,color="#ffd885"};
        internal static string Description(bool solo,float standardShield) =>
            "一段 · 全图选择可选中的敌方干员，无视视野，预警3秒后传送至其附近。等待时可移动、普攻及施法。受到有效攻击（含小兵、野怪、护盾吸收）、目标阵亡或不可选中、无合法落点均会取消。消耗100法力，落地或取消后冷却"+(solo?"110/95/80":"120/105/90")+"秒。"
            +"\n天降震击 · 落地对半径6.5内敌人造成100/175/250（+65%攻击力）物理伤害，眩晕0.65/0.8/0.95秒。获得"+(standardShield>0?Mathf.RoundToInt(standardShield*100)+"%":solo?"28%":"25%")+"最大生命护盾，10秒内普攻附加目标最大生命3%的真实伤害（建筑除外）。收枪0.36秒，移动可转向，无法普攻或施放一技能与大招。"
            +"\n二段 · 收枪后5秒内可免费施放一次骑枪突进。沿指定方向在0.28秒内突进最多10单位，遇墙或首名敌方干员停止，对拦截者造成70/115/160（+55%攻击力）物理伤害。一段冷却照常计算。";
        internal static bool Active(Unit me)=>me?.hero=="nearl2" && me.alive;
        internal static bool Brace(Unit me)=>Active(me) && me.nearlLock2513>0;
        internal static bool Moving(Unit me)=>Active(me) && me.nearlDash2513>0;
        internal static bool Ready(Unit me)=>Active(me) && me.nearlRecast2513>0 && !Brace(me) && !Moving(me);
        internal static bool Blocked(Unit me,int index)=>(index==0 || index==2) && (Brace(me) || Moving(me));
    }

    public sealed partial class Battlefield
    {
        // Preview only. The authority resolves collisions again while advancing
        // the charge. Never query roster positions or use a hidden actor.
        Unit ChargePreview(Unit me,Vector2 origin,Vector2 dir,ref Vector2 end,float radius=SunCharge.Radius)
        {
            Unit first=null;
            float best=end.magnitude;
            foreach(var a in actors.Values)
            {
                if(!SkillVisible(a))continue;
                var u=a.unit;
                if(u.kind!="hero" || !SkillEnemy(u,me) || u.hexMirror206)continue;
                var offset=SkillPosition(u)-origin;
                float along=Vector2.Dot(offset,dir);
                if(along<0)continue;
                float side=offset.x*dir.y-offset.y*dir.x;
                float span=radius*radius-side*side;
                if(span<0)continue;
                float hit=Mathf.Max(0,along-Mathf.Sqrt(span));
                if(hit>best || hit==best && first!=null)continue;
                // The host also checks the line between first contact and
                // the target. Exclude intervening walls using visible map data.
                var contact=dir*hit;
                int steps=Mathf.CeilToInt((offset-contact).magnitude/.4f);
                bool blocked=false;
                for(int i=1;i<steps;i++)
                    if(!SkillClear(origin+Vector2.Lerp(contact,offset,i/(float)steps)))
                    {blocked=true;break;}
                if(blocked)continue;
                best=hit;
                first=u;
            }
            if(first!=null)end=dir*best;
            return first;
        }
    }

    public sealed partial class LanClient
    {
        // Keep the armed phase stable even if a cooldown reset arrives between
        // pressing and releasing a touch, key or mouse button.
        bool armedCharge;
        NumberCaption chargeWindow2513;
        float chargeHintReach;
        string chargePrompt;

        JToken NearlUltimate(Unit me)=>SkillGuide(ActiveOperator(me),2)?.Parameters?.Mechanism;

        string ChargeHint(Unit me)
        {
            if(SunCharge.Brace(me))return "收枪中    移动可转向    暂不能普攻、施放一技能或突进";
            if(SunCharge.Moving(me))return "骑枪突进中";
            if(!SunCharge.Ready(me))return null;
            float reach=(float?)NearlUltimate(me)?["dashRange"]??SunCharge.Reach;
            if(chargePrompt==null || chargeHintReach!=reach)
            {
                chargeHintReach=reach;
                chargePrompt=$"再次施放大招    骑枪突进    最远 {reach:0.##}    免费    ";
                chargeWindow2513=default;
            }
            return chargeWindow2513.Get(Mathf.CeilToInt(me.nearlRecast2513),chargePrompt," 秒内可施放");
        }

        void DrawChargeBadge(Rect rect,Unit me,int index)
        {
            if(!SunCharge.Active(me))return;
            if(SunCharge.Blocked(me,index))
            {
                Glass(rect,DockInk,TouchInterface?100:3);
                ReturnLabel(rect,SunCharge.Brace(me)?"收枪":"突进");
            }
            else if(index==2 && SunCharge.Ready(me))
            {
                Glass(rect,BattleGold,TouchInterface?100:3,1.5f);
                ReturnLabel(rect,"二段");
                var track=new Rect(rect.x+3,rect.yMax-5,rect.width-6,3);
                Glass(track,DockInk,1);
                float window=(float?)NearlUltimate(me)?["recastWindow"]??SunCharge.Window;
                track.width*=window>0?Mathf.Clamp01(me.nearlRecast2513/window):0;
                Glass(track,BattleGold,1);
            }
        }
    }
}
