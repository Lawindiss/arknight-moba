using System;
using System.Collections.Generic;
using AshRules;
using UnityEngine;
using Branch=AshLan.EquipmentRecipes.Branch;
using RecipeItem=AshLan.EquipmentRecipes.Entry;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color RecipeBase=new Color32(20,22,25,255), RecipeTile=new Color32(51,56,61,255),
            RecipeLine=new Color32(136,155,168,255), RecipeText=new Color32(209,215,219,255),
            RecipeAccent=new Color32(53,229,191,255);
        GUIStyle recipeFont,recipeCopy;
        readonly GUIContent recipeContent=new GUIContent();
        RecipePage recipePage;

        sealed class RecipePage
        {
            internal ShopCatalog shop;
            internal RecipeItem current;
            internal readonly List<(RecipeItem item,int page)> history=new List<(RecipeItem,int)>();
            internal readonly List<RecipeItem> upgrades=new List<RecipeItem>();
            internal int page;
            internal Vector2 textScroll,graphScroll;
            internal EquipmentQuote quote;
            internal Branch root;

            internal void Show(RecipeItem next,int firstPage=0)
            {
                current=next;
                upgrades.Clear();
                foreach(var entry in next.upgrades)if(shop.CanOffer(entry))upgrades.Add(entry);
                page=firstPage;
                root=null;
                textScroll=graphScroll=Vector2.zero;
            }
        }

        void RecipeLabel(Rect r,string text,int size,Color color,bool left=false,bool bold=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(recipeFont==null)recipeFont=new GUIStyle(GUI.skin.label){
                wordWrap=false,clipping=TextClipping.Clip,padding=new RectOffset(),richText=false};
            recipeFont.fontSize=size;
            recipeFont.fontStyle=bold && !Application.isMobilePlatform?FontStyle.Bold:FontStyle.Normal;
            recipeFont.normal.textColor=color;
            recipeFont.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            GUI.Label(r,text,recipeFont);
        }

        bool RecipeButton(Rect r,string text,bool selected=false,bool enabled=true)
        {
            bool pressed=GUI.Button(r,GUIContent.none,GUIStyle.none) && enabled;
            if(pressed){GUI.FocusControl(null);UiSound(UiCue.Toggle);}
            bool hover=enabled && !TouchInterface && r.Contains(Event.current.mousePosition);
            DeployFill(r,!enabled?RecipeBase:selected?RecipeAccent:hover?RecipeLine:RecipeTile);
            RecipeLabel(r,text,r.width<42?11:12,!enabled?RecipeLine:selected?Ink:Color.white,false,selected);
            return pressed;
        }

        void DrawShopFilters(ShopCatalog shop,ref int category,Rect area)
        {
            float h=(area.height-4)*.5f;
            var tabs=ShopCatalog.Categories;
            float step=(area.width+2)/tabs.Length;
            for(int i=0;i<tabs.Length;i++)
                if(RecipeButton(new Rect(area.x+i*step,area.y,step-2,h),tabs[i],i==category))category=i;
            DrawRefinements(shop,new Rect(area.x,area.yMax-h,area.width,h));
        }

        void DrawRefinements(ShopCatalog shop,Rect area)
        {
            float y=area.y,h=area.height;
            bool FilterTab(Rect r,string label,bool on)
            {
                if(shop!=shopCatalog)return RecipeButton(r,label,on);
                return ShopTab(r,label,on);
            }
            if(shop==shopCatalog)DeployFill(area,ShopSea);
            int tier=shop.Tier,order=shop.SortPrice;
            bool active=shop.ActiveOnly;
            float w=(area.width-10)/7;
            string stat=shop.Stat==0?"属性":EquipmentRecipes.Stats[shop.Stat];
            if(FilterTab(new Rect(area.x,y,w-3,h),stat,shop.choosingStat || shop.Stat!=0))
                shop.choosingStat=!shop.choosingStat;
            for(int i=0;i<ShopCatalog.Tiers.Length;i++)
            {
                var tab=new Rect(area.x+(i+1)*w,y,w-2,h);
                if(FilterTab(tab,ShopCatalog.Tiers[i],tier==i))tier=i;
            }
            float x=area.x+5*w+4;
            if(FilterTab(new Rect(x,y,w,h),"主动",active))active=!active;
            if(FilterTab(new Rect(x+w+3,y,w+3,h),order==0?"价格":order>0?"低价先":"高价先",order!=0))
                order=order==0?1:order>0?-1:0;
            shop.Refine(tier,active,order);
        }

        bool DrawStatMenu(ShopCatalog shop,Rect view)
        {
            if(!shop.choosingStat)return false;
            float w=view.width/4,h=Mathf.Min(45,view.height/4);
            for(int i=0;i<EquipmentRecipes.Stats.Length;i++)
                if(RecipeButton(new Rect(view.x+i%4*w,view.y+i/4*h,w-3,h-3),EquipmentRecipes.Stats[i],shop.Stat==i))
                    shop.SetStat(i);
            return true;
        }

        void OpenRecipe(ShopCatalog shop,string id,bool manual=true)
        {
            var entry=shop.Recipes?.Find(id);
            if(entry==null)return;
            if(manual){GUI.FocusControl(null);storeTextFocused=false;}
            editorHint=null;
            recipePage=new RecipePage{shop=shop};
            recipePage.Show(entry);
            if(manual)UiSound(UiCue.Select);
        }

        void CloseRecipe()=>recipePage=null;
        void BackRecipe()
        {
            var page=recipePage;
            if(page==null)return;
            int i=page.history.Count-1;
            if(i<0){CloseRecipe();return;}
            var previous=page.history[i];
            page.history.RemoveAt(i);
            page.Show(previous.item,previous.page);
        }

        void DrawRecipePanel(Rect panel,Unit me,ShopCatalog shop)
        {
            var page=recipePage;
            if(page==null || page.shop!=shop)return;
            var entry=page.current;
            var row=shop.Find(entry.id);
            bool available=shop.CanOffer(entry);
            double factor=ShopFactor(me);
            int list=(int)Math.Ceiling(entry.cost*factor),due=list;
            bool blocked=false;
            var quote=available?QuoteShopCard(row.entry,me,out due,out blocked):null;
            if(page.root==null || page.quote!=quote)
            {
                page.quote=quote;
                page.root=new Branch(entry,quote);
            }
            float x=panel.x,y=panel.y,w=panel.width;
            bool back=page.history.Count>0;
            if(back && ShopTab(new Rect(x,y,64,30),"‹ 上一级",false)){BackRecipe();return;}
            float lead=back?68:0;
            DeployFill(new Rect(x+lead,y+9,3,13),MarketMint);
            RecipeLabel(new Rect(x+lead+8,y,w-lead-68,30),detailsOnly?"装备信息":page.upgrades.Count==0?"合成路径":"可合成为",12,Color.white,true,true);
            if(w-lead>214)RecipeLabel(new Rect(x+lead+68,y+1,85,30),detailsOnly?"INFO":"BLUEPRINT",9,ShopMist,true,true);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(ActiveBook127 && available && ShopTab(new Rect(panel.xMax-57,y,57,30),"图鉴",false))
                OpenBook127(entry.id);
#endif
            y+=31;
            RecipeItem next=null;
            float foot=panel.yMax-61;
            if(!detailsOnly)
            {
                int count=page.upgrades.Count;
                if(count>0)
                {
                    int slots=Mathf.Max(1,(int)((w-56)/38));
                    int pages=(count+slots-1)/slots;
                    page.page=Mathf.Clamp(page.page,0,pages-1);
                    if(pages>1)
                    {
                        if(ShopTab(new Rect(x,y,26,35),"‹",false))page.page=Mathf.Max(0,page.page-1);
                        if(ShopTab(new Rect(panel.xMax-26,y,26,35),"›",false))page.page=Mathf.Min(pages-1,page.page+1);
                    }
                    for(int i=0;i<slots && page.page*slots+i<count;i++)
                    {
                        var upgrade=page.upgrades[page.page*slots+i];
                        var r=new Rect(x+(pages>1?28:0)+i*38,y,35,35);
                        if(GUI.Button(r,GUIContent.none,GUIStyle.none))next=upgrade;
                        ShopTile(r,upgrade,false);
                    }
                    y+=40;
                }

                DeployFill(new Rect(x,y,w,1),ShopButtonGrey);
                var root=page.root;
                float room=Mathf.Max(60,foot-y-48);
                float pitch=Mathf.Clamp((room-6)/root.levels,52,84);
                float graphHeight=Mathf.Min(room,root.levels*pitch+6);
                float canvas=Mathf.Max(w,root.leaves*35f);
                if(canvas>w)pitch=Mathf.Max(52,(graphHeight-22)/root.levels);
                if(root.levels*pitch+5>graphHeight && canvas<=w)canvas=w-18;
                var blueprint=new Rect(x,y,w,graphHeight);
                MarketGridPaper(blueprint,ShopNight,new Color(1,1,1,.047f));
                PrtsShade(blueprint,new Color32(30,103,83,45));
                page.graphScroll=GUI.BeginScrollView(new Rect(x,y,w,graphHeight),page.graphScroll,
                    new Rect(0,0,canvas,root.levels*pitch+5));
                DrawRecipeBranch(root,canvas/root.leaves,5,pitch,pitch-10,factor,true,ref next);
                GUI.EndScrollView();
                y+=graphHeight;
            }
            DeployFill(new Rect(x,y,w,1),ShopButtonGrey);
            y+=5;
            ShopTile(new Rect(x,y,38,38),entry,false);
            RecipeLabel(new Rect(x+46,y,w-85,20),entry.name,14,Color.white,true,true);
            RecipeLabel(new Rect(x+w-37,y,37,20),QualityNames[QualityIndex(entry.cost)],11,EquipmentQualityColor(entry.cost));
            RecipeLabel(new Rect(x+46,y+19,w-46,19),entry.category+"  ·  "+entry.tier+"     "+list+" 源石锭"+
                (list>due?"    已抵扣 "+(list-due):""),11,list>due?RecipeAccent:RecipeText,true);
            y+=45;
            if(foot-y>=24)
            {
                recipeContent.text=row?.entry.desc??entry.description;
                float tw=w-GUI.skin.verticalScrollbar.fixedWidth-4;
                var body=new Rect(0,0,tw,shopBody.CalcHeight(recipeContent,tw));
                page.textScroll=GUI.BeginScrollView(new Rect(x,y,w,foot-y),page.textScroll,body);
                GUI.Label(body,recipeContent,shopBody);
                GUI.EndScrollView();
            }
            var btn=new Rect(x,foot+24,w,37);
            if(!available)RecipeLabel(btn,entry.hidden?"任务进阶  ·  不可购买":"当前模式不可选",13,ShopGold);
            else
            {
                bool enough=me.gold>=due;
                var spells=me.summons?.Length==2?me.summons:options?.summons;
                string restriction=EquipmentState30.PurchaseRequirement(entry.needsSmite,entry.quest,entry.support,spells,me);
                string message=restriction??(blocked?(quote.Conflict?"互斥或限购":"装备栏已满"):
                    !enough?"还差 "+Mathf.CeilToInt(due-me.gold)+" 源石锭":list>due?"已计入背包材料":"");
                if(editorHint!=null && Time.unscaledTime<editorHintUntil)message=editorHint;
                RecipeLabel(new Rect(x,foot,w,23),message,12,ShopGold);
                bool enabled=!blocked && enough && restriction==null;
                if(GUI.Button(btn,GUIContent.none,GUIStyle.none) && enabled)RequestShopPurchase(row.entry,me,due,false);
                bool hover=enabled && !TouchInterface && btn.Contains(Event.current.mousePosition);
                DeployFill(btn,enabled?(hover?MarketMint:MarketGreen):ShopButtonGrey);
                MarketSlashes(new Rect(btn.xMax-46,btn.y+2,45,btn.height-4),new Color(0,0,0,.16f));
                DrawMark(new Rect(btn.x+9,btn.center.y-10,20,20),Mark.Credit,hover?ShopNight:RecipeText);
                RecipeLabel(btn,(list>due?"合成    ":"购买    ")+due+" 源石锭",15,hover?ShopNight:Color.white,false,true);
            }
            if(next!=null)
            {
                bagSlot=-1;
                if(page.history.Count==24)page.history.RemoveAt(0);
                page.history.Add((entry,page.page));
                editorHint=null;
                page.Show(next);
                UiSound(UiCue.Select);
            }
        }

        bool DrawRecipePage(ShopCatalog shop,float width,float height)
        {
            var page=recipePage;
            if(page==null || page.shop!=shop)return false;
            var entry=page.current;
            if(shop.Recipes?.Find(entry.id)!=entry){CloseRecipe();return false;}
            var row=shop.Find(entry.id);
            bool available=shop.CanOffer(entry);
            const double factor=1;
            int list=entry.cost;
            if(page.root==null)page.root=new Branch(entry,null);
            const float top=0;
            DeployFill(new Rect(0,top,width,height-top),RecipeBase);
            Rect safe=MobileSafe(new Rect(0,0,width,height));
            float total=Mathf.Min(1110,safe.width-20),x=safe.center.x-total/2;
            float y=Mathf.Max(top,safe.y)+6,bottom=safe.yMax-9;
            float sidebar=Mathf.Clamp(total*.30f,205,310),grid=total-sidebar-10;
            if(RecipeButton(new Rect(x,y,91,34),"返回配装")){CloseRecipe();return true;}
            if(RecipeButton(new Rect(x+97,y,74,34),"上一级",false,page.history.Count>0))
            {BackRecipe();return true;}
            RecipeLabel(new Rect(x+185,y,total-325,34),"合成树    /    "+entry.name,16,Color.white,true,true);
            RecipeLabel(new Rect(x+total-140,y,140,34),"备战配装",13,BattleGold);
            y+=42;
            var graph=new Rect(x,y,grid,bottom-y-84);
            var info=new Rect(x+grid+10,y,sidebar,bottom-y);
            DeployFill(graph,new Color32(20,30,41,255));
            RecipeLabel(new Rect(x+10,y,grid-20,26),"点击材料查看配方与升级方向",11,RecipeText,true);
            RecipeItem next=null;
            var root=page.root;
            var viewport=new Rect(x+3,y+28,grid-6,graph.height-31);
            float canvas=Mathf.Max(viewport.width,root.leaves*65f);
            float room=viewport.height-(canvas>viewport.width?18:0);
            float pitch=Mathf.Clamp((room+16)/root.levels,66,115);
            float nodeHeight=pitch-16;
            float contentHeight=Mathf.Max(room,root.levels*pitch-16);
            if(contentHeight>room && canvas<=viewport.width)canvas=Mathf.Max(1,viewport.width-GUI.skin.verticalScrollbar.fixedWidth-2);
            page.graphScroll=GUI.BeginScrollView(viewport,page.graphScroll,new Rect(0,0,canvas,contentHeight));
            float startY=Mathf.Max(0,(room-root.levels*pitch+16)/2);
            DrawRecipeBranch(root,canvas/root.leaves,startY,pitch,nodeHeight,factor,true,ref next);
            if(root.levels==1 && startY>32)
                RecipeLabel(new Rect(0,startY+nodeHeight+6,canvas,23),entry.hidden?"此材料由任务获得":"无需合成材料",12,RecipeText);
            GUI.EndScrollView();
            DrawRecipeUpgrades(page,new Rect(x,bottom-78,grid,78),factor,ref next);

            DeployFill(info,RecipeTile);
            DeployFill(new Rect(info.x,info.y,info.width,2),RecipeAccent);
            float left=info.x+12,w=info.width-24;
            var icon=new Rect(left,y+13,42,42);
            ShopTile(icon,entry,false);
            RecipeLabel(new Rect(left+51,y+9,w-51,25),entry.name,
                Mathf.Clamp((int)((w-51)/Mathf.Max(1,entry.name.Length)),10,15),Color.white,true,true);
            RecipeLabel(new Rect(left+51,y+34,w-51,22),entry.category+"  /  "+entry.tier,12,RecipeAccent,true);
            RecipeLabel(new Rect(left,y+62,w,24),"标价  "+list+"  源石锭",13,BattleGold,true);
            DeployFill(new Rect(left,y+92,w,1),RecipeLine);
            var copy=new Rect(left,y+100,w,Mathf.Max(28,info.height-184));
            if(recipeCopy==null)recipeCopy=new GUIStyle(GUI.skin.label){
                wordWrap=true,richText=false,alignment=TextAnchor.UpperLeft,fontSize=13,padding=new RectOffset()};
            recipeCopy.normal.textColor=RecipeText;
            recipeContent.text=row?.entry.desc??entry.description;
            float textWidth=w-GUI.skin.verticalScrollbar.fixedWidth-3;
            var textRect=new Rect(0,0,textWidth,recipeCopy.CalcHeight(recipeContent,textWidth));
            page.textScroll=GUI.BeginScrollView(copy,page.textScroll,textRect,false,false);
            GUI.Label(textRect,recipeContent,recipeCopy);
            GUI.EndScrollView();
            var button=new Rect(left,bottom-48,w,37);
            if(!available)
                RecipeLabel(button,entry.hidden?"任务进阶  ·  不可购买":"当前模式不可选",13,BattleGold);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            else if(frontPlan86?.shop==shop &&
                RecipeButton(button,frontPlan86.selected>=0?"替换选中装备":"加入配装",true,!frontPlan86.shelf.locked))
            {
                frontPlan86.Place(entry.id);
                CloseRecipe();
            }
#endif
            if(next!=null && next!=entry)
            {
                if(page.history.Count==24)page.history.RemoveAt(0);
                page.history.Add((entry,page.page));
                editorHint=null;
                page.Show(next);
                UiSound(UiCue.Select);
            }
            return true;
        }

        void DrawRecipeIcon(RecipeItem item,Rect rect)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var icon=media?.VisibleIcon(item.id);
            if(icon!=null)GUI.DrawTexture(rect,icon,ScaleMode.ScaleToFit);
            else RecipeLabel(rect,item.name.Substring(0,Math.Min(1,item.name.Length)),14,RecipeAccent);
        }

        void DrawRecipeBranch(Branch node,float unit,float y,float pitch,float h,double factor,bool root,ref RecipeItem next)
        {
            float cx=node.center*unit;
            bool compact=recipePage.shop==shopCatalog;
            float size=Mathf.Min(Mathf.Min(root?48:36,h-15),unit*node.leaves-8);
            float top=y+(h-size-15)/2;
            var icon=new Rect(Mathf.Round(cx-size/2),Mathf.Round(top),size,size);
            if(node.children.Count>0)
            {
                float junction=Mathf.Round(y+h+(pitch-h)/2);
                float first=node.children[0].center*unit,last=node.children[node.children.Count-1].center*unit;
                DeployFill(new Rect(Mathf.Round(cx),icon.yMax+15,1,junction-icon.yMax-14),RecipeLine);
                DeployFill(new Rect(Mathf.Round(first),junction,Mathf.Round(last)-Mathf.Round(first)+1,1),RecipeLine);
                foreach(var part in node.children)
                {
                    float childSize=Mathf.Min(Mathf.Min(36,h-15),unit*part.leaves-8);
                    DeployFill(new Rect(Mathf.Round(part.center*unit),junction,1,
                        Mathf.Round(y+pitch+(h-childSize-15)/2)-junction),part.credited?RecipeAccent:RecipeLine);
                    DrawRecipeBranch(part,unit,y+pitch,pitch,h,factor,false,ref next);
                }
            }
            float hit=Mathf.Min(unit*node.leaves-1,Mathf.Max(size+8,42));
            if(!root && GUI.Button(new Rect(cx-hit/2,y,hit,h+4),GUIContent.none,GUIStyle.none))next=node.item;
            if(Event.current.type!=EventType.Repaint)return;
            ShopTile(icon,node.item,root,node.credited);
            string price=node.credited?"已抵扣":node.covered?"已包含":node.item.hidden?"任务":
                ((int)Math.Ceiling(node.item.cost*factor)).ToString();
            RecipeLabel(new Rect(cx-unit*node.leaves/2,icon.yMax+1,unit*node.leaves,15),
                compact?price:node.item.name+"  "+price,unit<44?10:12,node.credited?RecipeAccent:root?ShopGold:Color.white,false,root);
        }

        void DrawRecipeUpgrades(RecipePage page,Rect r,double factor,ref RecipeItem next)
        {
            DeployFill(r,RecipeTile);
            int count=page.upgrades.Count;
            int slots=Mathf.Max(1,(int)((r.width-150)/85));
            int pages=Mathf.Max(1,(count+slots-1)/slots);
            page.page=Mathf.Clamp(page.page,0,pages-1);
            RecipeLabel(new Rect(r.x,r.y+12,76,24),"可合成为",12,Color.white);
            RecipeLabel(new Rect(r.x,r.y+38,76,22),count==0?"无后续":(page.page+1)+" / "+pages,11,RecipeText);
            if(count==0)
            {
                RecipeLabel(new Rect(r.x+80,r.y,r.width-86,r.height),"当前目录没有更高阶的合成目标",12,RecipeText);
                return;
            }
            if(RecipeButton(new Rect(r.x+76,r.y+8,30,62),"‹",false,page.page>0))page.page--;
            if(RecipeButton(new Rect(r.xMax-36,r.y+8,30,62),"›",false,page.page+1<pages))page.page++;
            float step=(r.width-150)/slots;
            for(int i=0;i<slots && page.page*slots+i<count;i++)
            {
                var item=page.upgrades[page.page*slots+i];
                var tile=new Rect(r.x+110+i*step,r.y+6,step-4,66);
                if(GUI.Button(tile,GUIContent.none,GUIStyle.none))next=item;
                DeployFill(tile,!TouchInterface && tile.Contains(Event.current.mousePosition)?RecipeLine:RecipeBase);
                ShopTile(new Rect(tile.center.x-14,tile.y+3,28,28),item,false);
                RecipeLabel(new Rect(tile.x,tile.y+31,tile.width,18),item.name,
                    Mathf.Clamp((int)(tile.width/Mathf.Max(1,item.name.Length)),9,12),Color.white);
                RecipeLabel(new Rect(tile.x,tile.y+49,tile.width,16),Math.Ceiling(item.cost*factor)+" 源石锭",11,BattleGold);
            }
        }
    }
}
