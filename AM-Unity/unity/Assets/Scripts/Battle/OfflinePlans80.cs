#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        PlanShelf80 shelf80;
        readonly PlanShelf80.Plan[] scratch80=new PlanShelf80.Plan[3];
        int slot80=-1;
        string name80;
        bool Pending80=>edit59!=null || restoring59!=null;

        void EndShelf80()
        {
            shelf80=null;
            slot80=-1;
            name80=null;
            System.Array.Clear(scratch80,0,3);
        }

        bool LocalShelf80(Unit me)=>shelf80!=null && localMatch!=null && room==null &&
            nativeRoom==null && Owner59(me) && ActiveShop59() && shelf80.hero==me.hero;

        void Select80(int next)
        {
            if(slot80>=0)scratch80[slot80]=new PlanShelf80.Plan(name80,shopDraft.ToArray());
            slot80=next;
            var pick=scratch80[next]??shelf80.slots[next];
            name80=pick?.name??("方案 "+(next+1));
            shopDraft.Clear();
            if(pick!=null)shopDraft.AddRange(pick.items);
            draftEdited=shopDraft.Count>0;
            buildSlot=-1;
            editorHint=null;
        }

        void Copy80(string[] source)
        {
            if(source==null || source.Length==0)return;
            shopDraft.Clear();
            shopDraft.AddRange(source);
            buildSlot=-1;
            draftEdited=true;
            ShopMessage("已复制到草稿，尚未保存");
        }

        bool Submit80(bool reset,bool activate)
        {
            if(!LocalShelf80(InputCaster()) || shelf80.locked || slot80<0 || Pending80)return false;
            var plan=reset?null:new PlanShelf80.Plan(name80?.Trim(),shopDraft.ToArray());
            if(!reset && !PlanShelf80.Valid(PlanCatalog59,plan))
            { ShopMessage("请输入有效名称并选择 1 至 6 件可购买装备");return false; }
            if(!activate)
            {
                if(reset || shelf80.active==slot80)return false;
                bool ok=shelf80.Save(PlanCatalog59,slot80,plan,false);
                ShopMessage(ok?"仅保存到本机，未改变本局方案":"保存失败，原方案已保留");
                return ok;
            }

            // Never send labels, slots or local preferences to the simulation.
            var order=new BattleOrder{type="customBuild171",op=reset?"default":null,items=plan?.items};
            edit59=new PlanEdit59{order=order,before=InputCaster().customBuild171,sent=localView.time,
                ticket=++planTicket59,stream=webSync,book80=shelf80,slot80=reset?-1:slot80,plan80=plan};
            Order(order);
            return true;
        }

        void Confirm80(PlanEdit59 edit,Unit me)
        {
            if(!LocalShelf80(me) || edit.book80!=shelf80 || !edit.accepted ||
               !PlayerPlans59.Same(me.customBuild171,edit.plan80?.items))return;
            bool ok=shelf80.Save(PlanCatalog59,edit.slot80,edit.plan80,true);
            ShopMessage(ok?(edit.slot80<0?"已使用系统推荐，保留已存方案":"已确认保存并启用"):
                "本局已应用，本机保存失败");
        }

        // Use only the existing plan header, guidance and auto-buy caption rectangles.
        void ShelfHeader80(float x,float y,Unit me)
        {
            bool ready=!Pending80 && !shelf80.locked;
            string slot=slot80==0?"方案 1 / 3 ›":slot80==1?"方案 2 / 3 ›":"方案 3 / 3 ›";
            if(ShopButton(new Rect(x,y,77,23),slot,ready))Select80((slot80+1)%3);
            var field=new Rect(x+82,y,104,23);
            DeployFill(field,DockTile);
            GUI.SetNextControlName("ash-plan-name-80");
            name80=GUI.TextField(field,name80,24,prtsStore?prtsShopSearch:shopSearch);
            if(GUI.GetNameOfFocusedControl()=="ash-plan-name-80")storeTextFocused=true;
            if(ShopButton(new Rect(x+191,y,75,23),"恢复推荐",ready && (shelf80.active!=PlanShelf80.Recommended || me.customBuild171?.Length>0)))
                Submit80(true,true);
        }

        string ShelfHint80(Unit me)
        {
            if(shelf80.locked)return "本机方案不可读，已保留原文件";
            if(Pending80)return "等待本局确认";
            if(!PlayerPlans59.Same(me.customBuild171,shelf80.Selected))return "本局出装与本机方案不同，请重新确认";
            return shelf80.active switch {
                PlanShelf80.Legacy=>"使用中 旧版　点方案切换，点名称改名",
                PlanShelf80.Recommended=>"使用中 系统推荐　点方案切换，点名称改名",
                0=>"使用中 方案 1　点方案切换，点名称改名",
                1=>"使用中 方案 2　点方案切换，点名称改名",
                _=>"使用中 方案 3　点方案切换，点名称改名"
            };
        }

        void ShelfControls80(float x,float y,Unit me)
        {
            bool ready=!Pending80 && !shelf80.locked;
            if(ShopButton(new Rect(x+100,y+137,53,23),"仅保存",ready && shopDraft.Count>0 && slot80!=shelf80.active))
                Submit80(false,false);
            if(ShopButton(new Rect(x+156,y+137,53,23),"复制推荐",ready && BattleHero(me.hero)?.build?.Length>0))
                Copy80(BattleHero(me.hero).build);
            if(ShopButton(new Rect(x+212,y+137,54,23),"复制旧版",ready && shelf80.legacy!=null))
                Copy80(shelf80.legacy);
        }
    }
}
#endif
