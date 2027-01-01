using System;
using AshRules;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class VisionInventory
    {
        public string trinket;
        public float trinketCd,controlCd,scan;
        public int controls;
        public bool shop;
    }

    [Serializable] public sealed class EquipmentState30
    {
        public VisionInventory vision;
        public float[] delay;
        public int refill;
        public float stasis;
        public bool questDone;
        public int smiteP0, healP0, jungleP0;

        internal static string Block(Unit me,int index,ContentEntry item)
        {
            if(index==6 || index==7)
            {
                var kit=me?.gear30?.vision;
                if(kit==null || item?.id==null || item.id!=(index==6?kit.trinket:"arena_2055"))return "饰品已更换";
                if(index==7 && kit.controls<=0)return "请先在泉水购买真眼";
                float cd=index==6?kit.trinketCd:kit.controlCd;
                if(cd>0)return "冷却中 "+Math.Ceiling(cd)+" 秒";
            }
            else if(me?.items==null || (uint)index>=6 || index>=me.items.Length ||
                item?.id==null || me.items[index]!=item.id)return "装备栏已变化，请重新选择";
            string kind=item.active;
            if(!me.alive && kind!="redemption")return "阵亡时无法使用这件装备";
            var state=me.gear30;
            if(state?.stasis>0)return "凝滞中，无法使用装备";
            if(me.stun>0 && kind!="cleanse" && kind!="mikael")return "受控中，无法使用装备";
            if(index<6 && state?.delay!=null && index<state.delay.Length && state.delay[index]>0)
                return "冷却中 "+Math.Ceiling(state.delay[index])+" 秒";
            if(kind=="refill" && state?.refill==0)return "充能已耗尽，请回泉水补充";
            if(me.level>0 && me.level<9 && (kind=="farWard" || kind?.EndsWith("Elixir",StringComparison.Ordinal)==true))
                return "达到 9 级后可使用";
            return null;
        }

        internal static int Sale(int price,double factor) =>
            (int)Math.Ceiling(price*Math.Min(1,factor))*7/10;

        internal static string PurchaseBlock(RuleCatalog rules,string id,string[] spells,Unit me)
        {
            if(rules==null)return null;
            var it=rules.GetItem(id);
            return PurchaseRequirement((bool?)it["needsSmite"]==true,(bool?)it["quest160"]==true,
                (int?)it["effects160"]?["support"]>0,spells,me);
        }

        internal static string PurchaseRequirement(bool needsSmite,bool quest,bool support,string[] spells,Unit me)
        {
            if(needsSmite && spells?.Length==2 && Array.IndexOf(spells,"smite")<0)
                return "携带惩戒后才能购买";
            if(quest)
                return me.items!=null && Array.IndexOf(me.items,"arena_3867")>=0?null:"需要先获得至宝指环";
            if(me.gear30?.questDone==true && support)return "本局辅助任务已完成";
            return null;
        }

        // The PC activeEquipment194 dock selects a visible hero near the cursor.
        // Do not let the core fallback silently cast on the caster or a different team.
        internal static Unit Target(string kind,Unit me,Unit[] visible,Point point,string pickedId=null)
        {
            if(me==null || visible==null || point==null)return null;
            bool hostile=kind=="gunblade";
            float best=4*4;
            Unit chosen=null;
            foreach(var u in visible)
            {
                if(u?.kind!="hero" || !u.alive || string.IsNullOrEmpty(u.id) || (u.team==me.team)==hostile ||
                    pickedId!=null && u.id!=pickedId ||
                    kind=="vow" && u.id==me.id)continue;
                float dx=u.x-me.x,dz=u.z-me.z;
                // An explicit touch must still refer to this visible, legal unit.
                // Only an unclaimed ground point may search its four-unit radius.
                if(pickedId!=null)return dx*dx+dz*dz<=20*20?u:null;
                if(dx*dx+dz*dz>20.001f*20.001f)continue;
                dx=u.x-point.x;dz=u.z-point.z;
                float d=dx*dx+dz*dz;
                if(d<=best){best=d;chosen=u;}
            }
            return chosen;
        }
    }

    public partial class Unit { public EquipmentState30 gear30; }

    internal sealed partial class ShopCatalog
    {
        RuleCatalog heldRules30;
        internal void IndexHeld30(RuleCatalog rules)
        {
            if(training || rules==null || ReferenceEquals(heldRules30,rules))return;
            heldRules30=rules;
            // Only augment the inventory lookup. Never append transformed items to the shop.
            foreach(string id in rules.ItemIds)
            {
                if(byId.ContainsKey(id))continue;
                var row=rules.GetItem(id);
                if((bool?)row["hidden160"]!=true)continue;
                byId[id]=new Item(new ContentEntry{id=id,name=(string)row["name"],cost=(int?)row["cost"]??0,
                    desc=ContentEntry.Currency((string)row["desc"]),category=(string)row["category"],active=(string)row["effects160"]?["active"]});
            }
        }
    }

    public sealed partial class LanClient
    {
        string itemOwner30;
        ContentEntry itemAim30;
        bool PcItems30=>PcSettingsSupported && !TouchInterface;
        string AimMessage30()
        {
            string kind=itemAim30?.active;
            string action=kind=="vow"?"选择其他友方干员":kind=="mikael"?"选择友方干员":
                kind=="gunblade"?"选择可见敌方干员":"选择施放位置";
            return itemAim30?.name+"    "+action+"    右键或 Esc 取消";
        }

        void EquipmentNotice30(string message)
        {
            if(store)ShopMessage(message);
            cooldownTip=message;
            cooldownTipUntil=Time.unscaledTime+1.5f;
        }

        void CommitItem30(Point at,string pickedId)
        {
            var me=InputCaster();
            var item=itemAim30;
            string reason=me?.id!=itemOwner30?"施放者已变化，请重新选择":EquipmentState30.Block(me,slot,item);
            if(reason!=null){aiming=null;EquipmentNotice30(reason);return;}
            if(at==null || !float.IsFinite(at.x) || !float.IsFinite(at.z))return;
            if(AimingWardP0)
            {
                if(!battlefield.WardLandingP0(me,item.active,new Vector2(at.x,at.z),out var landing))
                {
                    EquipmentNotice30("布眼落点超距或不可通行，请重新选择");
                    return;
                }
                // Submit the displayed point. The host resolves and validates it
                // again against its current walls and caster position.
                at=new Point{x=landing.x,z=landing.y};
            }
            Unit target=null;
            if(shopCatalog.Find(item.id)?.use==ShopCatalog.Use.Unit)
            {
                target=EquipmentState30.Target(item.active,me,localView.units,at,pickedId);
                if(target==null)
                {
                    EquipmentNotice30(item.active=="gunblade"?"请选择范围内的可见敌方干员":"请选择范围内的友方干员");
                    return;
                }
            }
            var p=new Point{x=target?.x??at.x,z=target?.z??at.z,target=target?.id};
            aiming=null;cooldownTipUntil=0;
            Order(new BattleOrder{type="item160",i=slot,slot=slot,p=p,target=target?.id,x=p.x,z=p.z});
        }
    }
}
