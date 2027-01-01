#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        FrontPlan86 frontPlan86;
        enum PlanChange { None, Close, Hero, Slot }
        PlanChange planChange;
        int pendingPlanSlot;
        ContentEntry pendingPlanHero;
        bool planDirectory;

        void RequestPlanChange(PlanChange change,int slot=0,ContentEntry hero=null)
        {
            GUI.FocusControl(null);
            pendingPlanSlot=slot;
            pendingPlanHero=hero;
            planChange=change;
            if(!frontPlan86.Dirty)ApplyPlanChange();
        }

        void ApplyPlanChange()
        {
            switch(planChange)
            {
                case PlanChange.Close:
                    frontPlan86=null;
                    break;
                case PlanChange.Slot:
                    frontPlan86.Select(pendingPlanSlot);
                    break;
                case PlanChange.Hero:
                    if(!frontPlan86.SwitchHero(pendingPlanHero))frontPlan86.hint="读取失败，已保留当前草稿";
                    else itemScroll86=Vector2.zero;
                    break;
            }
            planChange=PlanChange.None;
            pendingPlanHero=null;
        }

        void DrawPlanConfirmation(float w,float h)
        {
            DeployFill(new Rect(0,0,w,h),new Color32(4,14,23,189));
            var box=new Rect(w*.5f-265,h*.5f-100,530,200);
            DeployFill(box,Color.white);
            DeployFill(new Rect(box.x,box.y,box.width,4),HallBlue);
            float x=box.x+24,y=box.y+18;
            SkyText(new Rect(x,y,480,38),"保留当前配装的修改？",22,HallInk,LeftText);
            SkyText(new Rect(x,y+47,480,29),frontPlan86.hero.name+"   /   方案 "+(frontPlan86.slot+1)+
                "      仅保存本方案，不切换启用项。",15,HallGray,LeftText,false);
            SkyText(new Rect(x,y+78,480,24),frontPlan86.hint,13,HallGray,LeftText,false);
            if(MenuEscape() || HallButton(new Rect(x,y+115,148,43),"继续编辑",HallLine,HallInk,16))
            {
                if(MenuEscape())Event.current.Use();
                planChange=PlanChange.None;
                pendingPlanHero=null;
                return;
            }
            if(HallButton(new Rect(x+160,y+115,148,43),"放弃修改",HallInk,Color.white,16))
            {ApplyPlanChange();return;}
            if(HallButton(new Rect(x+320,y+115,162,43),"保存并继续",HallBlue,Color.white,16) &&
                Save86(false))ApplyPlanChange();
        }
        string query86="";
        Vector2 heroScroll86,itemScroll86;
        int filter86;
        GUIStyle edit86;
        const string Name86="ash-loadout-name-86",Search86="ash-loadout-search-86";

        // Format the currency for the editor without mutating the battle shop.
        // Only an eligible local player or a separately rooted QA instance may save plans.
        string planPath86,planLastRoot86;
        bool planReady86;
        bool FrontStorage86()
        {
            if(!planReady86 || planLastRoot86!=PlayerPlans59.TestRoot)
            {
                planLastRoot86=PlayerPlans59.TestRoot;
                planPath86=PlayerPlans59.Root();
                planReady86=true;
            }
            return !string.IsNullOrEmpty(planPath86) && System.IO.Path.IsPathRooted(planPath86);
        }

        bool Ready86()=>FrontStorage86() &&
            frontReady && terminalEntered &&
            !busy && !frontTransition && !webSetup && room==null && nativeRoom==null &&
            localView==null && draftView==null && !library && playingReplay==null &&
            frontRules!=null && frontCatalog?.items!=null && frontCatalog.heroes!=null;

        bool Open86()
        {
            if(TouchInterface || !Ready86())return false;
            planChange=PlanChange.None;
            planDirectory=false;
            frontPlan86=FrontPlan86.Open(PlayerPlans59.Root(),frontRules,frontCatalog,options.hero);
            if(frontPlan86==null)return false;
            CloseRecipe();
            frontPlan86.shop.BindRecipes(recipes);
            query86="";filter86=0;heroScroll86=itemScroll86=Vector2.zero;
            return true;
        }

        bool Save86(bool activate,bool system=false)
        {
            return Ready86() && frontPlan86!=null && frontPlan86.catalog==frontCatalog &&
                frontPlan86.root==PlayerPlans59.Root() && frontPlan86.Commit(activate,system);
        }

        bool DrawPlanEntry86(float width,float height,float edge)
        {
            if(!Ready86() || TouchInterface)
            {
                frontPlan86=null;
                planDirectory=false;
                return false;
            }
            if(frontPlan86!=null && (frontPlan86.catalog!=frontCatalog || frontPlan86.root!=planPath86))
            {
                frontPlan86=null;
                planDirectory=false;
            }
            if(width<760 || height<420)
            {
                if(frontPlan86==null)return false;
                PrtsGround(width,height);
                if(PrtsButton(new Rect(12,12,226,32),"返回编成   /   请放大窗口后再配装"))frontPlan86=null;
                return true;
            }
            if(frontPlan86==null)return false;
            if(planDirectory)
            {
                if(MenuEscape())
                {
                    Event.current.Use();
                    if(GUI.GetNameOfFocusedControl()==EquipmentField)GUI.FocusControl(null);
                    else EquipmentBack();
                    return true;
                }
                var ui=new HallLayout(width,height);
                var before=GUI.matrix;
                try
                {
                    GUI.matrix=before*Matrix4x4.Scale(new Vector3(ui.scale,ui.scale,1));
#if UNITY_STANDALONE_WIN
                    ProjectHallSmokePointer(ui.scale,Vector2.zero);
#endif
                    DeployFill(new Rect(0,0,ui.width,ui.height),new Color32(210,222,229,255));
                    DrawEquipment(ui);
                }
                finally { GUI.matrix=before; }
                return true;
            }
            if(planChange==PlanChange.None)DrawPlan86(edge,width,height);
            else
            {
                if(Event.current.type==EventType.Repaint)DrawPlan86(edge,width,height);
                DrawPlanConfirmation(width,height);
            }
            return true;
        }

        bool Action86(Rect r,string label,bool enabled,bool primary=false)
        {
            if(enabled)return HallButton(r,label,primary?HallOrange:HallInk,Color.white,13);
            DeployFill(r,HallLine);
            SkyText(r,label,12,HallGray);
            return false;
        }

        string Edit86(Rect field,string key,string text,int limit)
        {
            if(edit86==null)edit86=new GUIStyle(GUI.skin.textField){fontSize=12,richText=false};
            GUI.SetNextControlName(key);
            return GUI.TextField(field,text,limit,edit86);
        }

        void DrawPlan86(float edge,float width,float height)
        {
            InitPrts();
            var plan=frontPlan86;
            var e=Event.current;
            bool escape=e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape;
            if(escape && !string.IsNullOrEmpty(Input.compositionString))escape=false;
            if(recipePage!=null && recipePage.shop==plan.shop)
            {
                if(escape){e.Use();BackRecipe();return;}
                if(DrawRecipePage(plan.shop,width,height))return;
            }
            if(escape && plan.shop.choosingStat){e.Use();plan.shop.choosingStat=false;return;}
            float w=Mathf.Min(1080,width-edge*2),x=(width-w)*.5f;
            float slots=x+142,mid=slots+316,mw=x+w-mid,top=54,h=height-top-44;
            BoardBackdrop(new Rect(0,0,width,height));
            SkyText(new Rect(x,3,110,46),"配装方案",21,HallInk,LeftText);
            SkyText(new Rect(x+110,6,129,43),"BUILD PLANS",12,HallGray,LeftText);
            if(plan.Dirty)SkyText(new Rect(x+249,6,147,43),"未保存的草稿",14,HallBlue,LeftText);
            if(HallButton(new Rect(x+w-230,7,111,36),"采购中心",HallBlue,Color.white,14))
            {
                GUI.FocusControl(null);
                OpenEquipment();
                planDirectory=true;
                return;
            }
            if(escape || HallButton(new Rect(x+w-110,7,110,36),"返回备战",HallInk,Color.white,14))
            {
                if(escape)e.Use();
                RequestPlanChange(PlanChange.Close);return;
            }
            HallPanel(new Rect(x,top,132,h),true);
            HallPanel(new Rect(mid,top,mw,h),true);
            HallPanel(new Rect(slots,top,306,h));
            GUI.Label(new Rect(x+9,top,118,36),"干员  /  "+plan.operators.Count,depWhite);
            float heroH=h-40;
            heroScroll86=GUI.BeginScrollView(new Rect(x+5,top+35,122,heroH),heroScroll86,
                new Rect(0,0,102,plan.operators.Count*29),false,false);
            for(int i=0;i<plan.operators.Count;i++)
            {
                if(i*29+29<heroScroll86.y || i*29>heroScroll86.y+heroH)continue;
                var hero=plan.operators[i];
                if(PrtsButton(new Rect(0,i*29,102,27),hero.name,hero==plan.hero) && hero!=plan.hero)
                {
                    RequestPlanChange(PlanChange.Hero,hero:hero);
                }
            }
            GUI.EndScrollView();

            GUI.Label(new Rect(mid+9,top,47,36),"装备",depWhite);
            query86=Edit86(new Rect(mid+51,top+6,mw-96,25),Search86,query86,48);
            if(PrtsButton(new Rect(mid+mw-40,top+6,33,25),"清空")){query86="";GUI.FocusControl(null);}
            DrawShopFilters(plan.shop,ref filter86,new Rect(mid+6,top+37,mw-12,54));
            plan.shop.Filter(filter86,plan.systemItems);
            if(plan.shop.Search(query86))itemScroll86=Vector2.zero;
            var found=plan.shop.matches;
            float itemH=h-102,rowW=mw-33;
            if(!DrawStatMenu(plan.shop,new Rect(mid+6,top+96,mw-12,itemH)))
            {
                itemScroll86=GUI.BeginScrollView(new Rect(mid+6,top+96,mw-12,itemH),itemScroll86,
                    new Rect(0,0,rowW,found.Count*38),false,false);
                for(int i=0;i<found.Count;i++)
                {
                    float y=i*38;
                    if(y+38<itemScroll86.y || y>itemScroll86.y+itemH)continue;
                    var item=found[i];
                    var r=new Rect(0,y,rowW-52,36);
                    if(PrtsButton(new Rect(rowW-50,y,50,36),"合成树"))OpenRecipe(plan.shop,item.entry.id);
                    if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                    {UiSound(UiCue.Select);plan.Place(item.entry.id);GUI.FocusControl(null);}
                    if(e.type!=EventType.Repaint)continue;
                    DeployFill(r,r.Contains(e.mousePosition)?ShopButtonGrey:PrtsGrey);
                    var icon=media?.VisibleIcon(item.entry.id);
                    if(icon!=null)GUI.DrawTexture(new Rect(3,y+3,30,30),icon,ScaleMode.ScaleToFit);
                    DrawQualityBar(new Rect(2,y+2,32,32),item.entry.cost);
                    GUI.Label(new Rect(40,y,r.width-96,36),item.entry.name,prName);
                    GUI.Label(new Rect(r.width-56,y,54,36),item.price,prAccent);
                }
                GUI.EndScrollView();
                if(found.Count==0 && RecipeButton(new Rect(mid+10,top+99,mw-20,34),"没有匹配装备，点此重置筛选"))
                {
                    query86="";filter86=0;plan.shop.SetStat(0);plan.shop.Refine(0,false,0);
                }
            }

#if UNITY_STANDALONE_WIN
            // EndScrollView restores the native cursor, so re-project synthetic test taps.
            ProjectHallSmokePointer(1,Vector2.zero);
#endif
            float a=slots+9;
            SkyText(new Rect(a,top,147,31),plan.hero.LobbyName,15,HallInk,LeftText);
            SkyText(new Rect(a+142,top,146,31),"使用中   "+plan.Active,12,HallBlue,RightText);
            for(int i=0;i<3;i++)
                if(PrtsButton(new Rect(a+i*97,top+32,94,25),"方案 "+(i+1),i==plan.slot) && i!=plan.slot)
                {RequestPlanChange(PlanChange.Slot,i);}
            SkyText(new Rect(a,top+61,60,26),"方案名称",13,HallInk,LeftText);
            plan.name=Edit86(new Rect(a+62,top+61,226,26),Name86,plan.name,24);
            float row=(h-208)/6;
            for(int i=0;i<6;i++)
            {
                var entry=i<plan.items.Count?plan.shop.Find(plan.items[i]):null;
                var r=new Rect(a,top+93+i*row,288,row-2);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {UiSound(UiCue.Toggle);plan.selected=entry!=null && i!=plan.selected?i:-1;GUI.FocusControl(null);}
                if(e.type!=EventType.Repaint)continue;
                DeployFill(r,plan.selected==i?new Color32(192,232,245,255):HallLine);
                if(plan.selected==i)PrtsFrame(r,HallBlue,1.5f);
                SkyText(new Rect(a+6,r.y,22,r.height),"0"+(i+1),12,HallGray);
                if(entry==null)continue;
                SkyText(new Rect(a+32,r.y,167,r.height),entry.entry.name,13,HallInk,LeftText);
                SkyText(new Rect(a+194,r.y,87,r.height),entry.price,12,HallGray,RightText);
            }
            float b=top+h-115;
            SkyText(new Rect(a,b,288,23),"标价合计   "+plan.Price+" 源石锭    /    不含合成抵扣",12,HallGray,LeftText);
            int pick=plan.selected;
            bool writable=!plan.shelf.locked;
            if(Action86(new Rect(a,b+24,70,24),"前移",pick>0))plan.Move(-1);
            if(Action86(new Rect(a+73,b+24,70,24),"后移",pick>=0 && pick+1<plan.items.Count))plan.Move(1);
            if(Action86(new Rect(a+146,b+24,70,24),"移除",pick>=0))plan.Move(0);
            if(Action86(new Rect(a+219,b+24,69,24),"清空",plan.CanSave))plan.Draft(true,false);
            if(Action86(new Rect(a,b+51,94,24),"复制推荐",writable && plan.systemItems!=null))plan.Draft(false,false);
            if(Action86(new Rect(a+97,b+51,94,24),"复制旧版",writable && plan.shelf.legacy!=null))plan.Draft(false,true);
            if(Action86(new Rect(a+194,b+51,94,24),plan.systemItems==null?"停用方案":"恢复推荐",writable && plan.shelf.active!=PlanShelf80.Recommended))Save86(true,true);
            if(Action86(new Rect(a,b+78,114,29),"仅保存",plan.CanSave))Save86(false);
            if(Action86(new Rect(a+118,b+78,170,29),"保存并启用",plan.CanSave,true))Save86(true);
            SkyText(new Rect(x,height-39,w,36),plan.hint,14,HallInk,LeftText);
        }
    }
}
#endif
