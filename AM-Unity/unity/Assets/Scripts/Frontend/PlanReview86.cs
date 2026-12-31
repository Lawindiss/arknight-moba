#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        FrontPlan86 frontPlan86;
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
            if(!Ready86())return false;
            frontPlan86=FrontPlan86.Open(PlayerPlans59.Root(),frontRules,frontCatalog,options.hero);
            if(frontPlan86==null)return false;
            CloseRecipe();
            frontPlan86.shop.BindRecipes(recipes);
            query86="";filter86=0;heroScroll86=itemScroll86=Vector2.zero;
            return true;
        }

        void Save86(bool activate,bool system=false)
        {
            if(Ready86() && frontPlan86!=null && frontPlan86.catalog==frontCatalog &&
                frontPlan86.root==PlayerPlans59.Root())frontPlan86.Commit(activate,system);
        }

        bool DrawPlanEntry86(float width,float height,float edge)
        {
            if(!Ready86() || TouchInterface){frontPlan86=null;return false;}
            if(frontPlan86!=null && (frontPlan86.catalog!=frontCatalog || frontPlan86.root!=planPath86))
                frontPlan86=null;
            if(width<760 || height<420)
            {
                if(frontPlan86==null)return false;
                PrtsGround(width,height);
                if(PrtsButton(new Rect(12,12,226,32),"返回编成   /   请放大窗口后再配装"))frontPlan86=null;
                return true;
            }
            if(frontPlan86==null)return false;
            DrawPlan86(edge,width,height);
            return true;
        }

        bool Action86(Rect r,string label,bool enabled,bool primary=false)
        {
            if(enabled)return PrtsButton(r,label,primary);
            DeployFill(r,PrtsGrey);
            GUI.Label(r,label,depTab);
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
            float right=x+w-306,mid=x+142,mw=right-mid-10,top=54,h=height-top-44;
            PrtsGround(width,height);
            DeployFill(new Rect(0,0,width,42),PrtsBlack);
            GUI.Label(new Rect(x,1,61,40),"PRTS",prLogo);
            GUI.Label(new Rect(x+63,1,128,40),"装备 / 配装",depTitle);
            GUI.Label(new Rect(x+193,2,225,40),"本机配装   /   3 套方案",prAccent);
            if(escape || PrtsButton(new Rect(x+w-104,7,104,28),"返回编成"))
            {
                if(escape)e.Use();
                GUI.FocusControl(null);frontPlan86=null;return;
            }
            DeployFill(new Rect(x,top,132,h),PrtsBlack);
            DeployFill(new Rect(mid,top,mw,h),PrtsBlack);
            DeployFill(new Rect(right,top,306,h),PrtsBlack);
            GUI.Label(new Rect(x+9,top,118,36),"干员  /  "+plan.operators.Count,depWhite);
            float heroH=h-40;
            heroScroll86=GUI.BeginScrollView(new Rect(x+5,top+35,122,heroH),heroScroll86,
                new Rect(0,0,102,plan.operators.Count*29),false,false);
            for(int i=0;i<plan.operators.Count;i++)
            {
                if(i*29+29<heroScroll86.y || i*29>heroScroll86.y+heroH)continue;
                var hero=plan.operators[i];
                if(PrtsButton(new Rect(0,i*29,102,27),hero.LobbyName,hero==plan.hero) && hero!=plan.hero)
                {
                    plan.SwitchHero(hero);
                    GUI.FocusControl(null);
                    itemScroll86=Vector2.zero;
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

            float a=right+9;
            GUI.Label(new Rect(a,top,146,31),plan.hero.LobbyName,depWhite);
            GUI.Label(new Rect(a+148,top,140,31),"使用中   "+plan.Active,prAccent);
            for(int i=0;i<3;i++)
                if(PrtsButton(new Rect(a+i*97,top+32,94,25),"方案 "+(i+1),i==plan.slot) && i!=plan.slot)
                {plan.Select(i);GUI.FocusControl(null);}
            GUI.Label(new Rect(a,top+61,60,26),"方案名称",prName);
            plan.name=Edit86(new Rect(a+62,top+61,226,26),Name86,plan.name,24);
            float row=(h-208)/6;
            for(int i=0;i<6;i++)
            {
                var entry=i<plan.items.Count?plan.shop.Find(plan.items[i]):null;
                var r=new Rect(a,top+93+i*row,288,row-2);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {UiSound(UiCue.Toggle);plan.selected=entry!=null && i!=plan.selected?i:-1;GUI.FocusControl(null);}
                if(e.type!=EventType.Repaint)continue;
                DeployFill(r,PrtsGrey);
                if(plan.selected==i)PrtsFrame(r,PrtsCyan,1.5f);
                GUI.Label(new Rect(a+6,r.y,22,r.height),"0"+(i+1),prSub);
                if(entry==null)continue;
                GUI.Label(new Rect(a+30,r.y,179,r.height),entry.entry.name,prName);
                GUI.Label(new Rect(a+218,r.y,68,r.height),entry.price,prAccent);
            }
            float b=top+h-115;
            GUI.Label(new Rect(a,b,288,23),"标价合计   "+plan.Price+" 源石锭    /    不含合成抵扣",prAccent);
            int pick=plan.selected;
            bool writable=!plan.shelf.locked;
            if(Action86(new Rect(a,b+24,70,24),"前移",pick>0))plan.Move(-1);
            if(Action86(new Rect(a+73,b+24,70,24),"后移",pick>=0 && pick+1<plan.items.Count))plan.Move(1);
            if(Action86(new Rect(a+146,b+24,70,24),"移除",pick>=0))plan.Move(0);
            if(Action86(new Rect(a+219,b+24,69,24),"清空",plan.CanSave))plan.Draft(true,false);
            if(Action86(new Rect(a,b+51,94,24),"复制推荐",writable && plan.systemItems!=null))plan.Draft(false,false);
            if(Action86(new Rect(a+97,b+51,94,24),"复制旧版",writable && plan.shelf.legacy!=null))plan.Draft(false,true);
            if(Action86(new Rect(a+194,b+51,94,24),plan.systemItems==null?"停用方案":"恢复推荐",writable && plan.shelf.active!=PlanShelf80.Recommended))Save86(true,true);
            if(Action86(new Rect(a,b+78,114,29),"保存",plan.CanSave))Save86(false);
            if(Action86(new Rect(a+118,b+78,170,29),"保存并启用",plan.CanSave,true))Save86(true);
            DeployFill(new Rect(0,height-36,width,36),PrtsBlack);
            GUI.Label(new Rect(x,height-36,w,36),plan.hint,prName);
        }
    }
}
#endif
