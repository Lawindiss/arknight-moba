using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static bool WardItemP0(string kind)=>kind=="supportWard" || kind=="ward" ||
            kind=="controlWard" || kind=="farWard";

        bool AimingWardP0=>aiming=="item160" && localView?.fieldHints2510==true &&
            WardItemP0(itemAim30?.active);

        bool TryWardPressP0(Rect area,Vector2 cursor,bool desktop)
        {
            if(aiming!=null || localView?.fieldHints2510!=true || battlefield==null ||
                battlefield.HeroesOnly || !string.IsNullOrEmpty(localView.winner))return false;
            var me=InputCaster();
            if(me?.alive!=true)return false;
            var ward=battlefield.PickWardP0(area,cursor,me.team,desktop);
            if(ward==null)return false;
            float dx=ward.x-me.x,dz=ward.z-me.z;
            if(dx*dx+dz*dz>me.range*me.range)
            {
                EquipmentNotice30("靠近侦察眼后再攻击");
                return true;
            }
            ResetCursorAttack();
            ResetTouchAttack(true);
            // Send the exact visible id. A vanished ward never retargets an
            // enemy, issues a move, or leaves coordinates in a chase command.
            Order(new BattleOrder{type="wardAttackP0",target=ward.id});
            return true;
        }
    }

    public sealed partial class Battlefield
    {
        static readonly Color WardAllyP0=new Color32(79,237,201,255);
        static readonly Color WardHostileP0=new Color32(255,125,86,255);
        static readonly Color WardInkP0=new Color32(9,24,35,238);

        // The snapshot contains only the owner's wards and detected enemy
        // wards. Never cache a marker past a delta, death or replay seek.
        bool LiveWardP0(WorldEffect w)=>w!=null && w.hp>0 && w.end>current.time &&
            !string.IsNullOrEmpty(w.id) && (w.team=="A" || w.team=="E");

        Vector2 WardPointP0(Rect area,WorldEffect w)=>GroundScreen(area,w.x,w.z)-new Vector2(0,10);

        internal WorldEffect PickWardP0(Rect area,Vector2 pointer,string team,bool desktop)
        {
            if(current?.fieldHints2510!=true || current.wards160==null)return null;
            float distance=desktop?13*13:22*22;
            WorldEffect best=null;
            foreach(var w in current.wards160)
            {
                if(!LiveWardP0(w) || w.team==team)continue;
                var pt=WardPointP0(area,w);
                float d=(pt-pointer).sqrMagnitude;
                if(area.Contains(pt) && d<distance){best=w;distance=d;}
            }
            return best;
        }

        void DrawWardsP0(Rect area,string team,bool mini,Rect blocked=default,Rect map=default)
        {
            if(current?.fieldHints2510!=true || !(current.wards160?.Length>0))return;
            BeginIndicator();
            try
            {
                foreach(var w in current.wards160)
                {
                    if(!LiveWardP0(w))continue;
                    var pt=mini?MapAnchor(area,w.x,w.z):WardPointP0(area,w);
                    if(!area.Contains(pt) || blocked.Contains(pt) || map.Contains(pt))continue;
                    var tint=w.team==team?WardAllyP0:WardHostileP0;
                    float r=mini?3.7f:8;
                    var left=pt-Vector2.right*r;
                    var right=pt+Vector2.right*r;
                    var top=pt-Vector2.up*r*.68f;
                    var bottom=pt+Vector2.up*r*.68f;
                    if(!mini)Edge(bottom,pt+Vector2.up*10,tint,1.5f);
                    Tri(left,top,right,WardInkP0);Tri(left,right,bottom,WardInkP0);
                    Stroke(left,top,1.6f,tint);Stroke(top,right,1.6f,tint);
                    Stroke(right,bottom,1.6f,tint);Stroke(bottom,left,1.6f,tint);
                    if(mini)continue;
                    Stroke(pt-Vector2.up*1.5f,pt+Vector2.up*1.5f,3,tint);
                    for(int j=0;j<3;j++){
                        var a=pt+new Vector2(-8+6*j,-9);
                        Stroke(a,a+Vector2.right*4,3,j<w.hp?tint:WardInkP0);
                    }
                }
            }
            finally { GL.End(); GL.PopMatrix(); }
        }

        // Same radius cap and nearest walkable wall lip used for flash.
        // A projected point beyond the cast radius must never spend a charge.
        internal bool WardLandingP0(Unit me,string kind,Vector2 point,out Vector2 landing)
        {
            float reach=kind=="farWard"?500:16;
            var start=SkillPosition(me);
            landing=FlashDestination(start+Vector2.ClampMagnitude(point-start,reach));
            return (landing-start).sqrMagnitude<=reach*reach+.0001f && SkillClear(landing);
        }

        void DrawWardAimP0(Rect area,Unit me,string kind,Vector2? pointer)
        {
            if(me?.alive!=true)return;
            var ground=Vector3.zero;
            bool hasPoint=pointer.HasValue && TryGroundPoint(area,pointer.Value,out ground);
            var landing=Vector2.zero;
            bool legal=hasPoint && WardLandingP0(me,kind,new Vector2(ground.x,ground.z),out landing);
            float reach=kind=="farWard"?500:16;
            float sight=kind=="farWard"?9:12;
            IndicatorHint=hasPoint && !legal?"投影落点不可用，重新选择":
                $"布眼距离 {reach:0}    视野 {sight:0}    "+(hasPoint?"确认落点":"选择落点");
            BeginIndicator();
            try
            {
                if(reach<500)Circle(SkillPosition(me),reach,new Color32(147,212,255,180));
                if(hasPoint)
                {
                    var tint=legal?WardAllyP0:WardHostileP0;
                    var center=GroundScreen(area,landing.x,landing.y);
                    if(legal)Circle(landing,sight,tint);
                    Edge(center-new Vector2(6,6),center+new Vector2(6,6),tint);
                    Edge(center-new Vector2(6,-6),center+new Vector2(6,-6),tint);
                }
            }
            finally { GL.End(); GL.PopMatrix(); }

            void Circle(Vector2 origin,float radius,Color tint)
            {
                var last=GroundScreen(area,origin.x+radius,origin.y);
                for(int i=1;i<=64;i++)
                {
                    float a=i*(Mathf.PI/32);
                    var next=GroundScreen(area,origin.x+radius*Mathf.Cos(a),origin.y+radius*Mathf.Sin(a));
                    if(area.Contains(last) && area.Contains(next))Stroke(last,next,1.5f,tint);
                    last=next;
                }
            }
        }
    }
}
