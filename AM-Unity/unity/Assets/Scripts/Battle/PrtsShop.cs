#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.Globalization;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color ShopSlate=new Color32(34,39,44,255);
        static readonly Color ShopButtonGrey=new Color32(61,69,76,255);
        static readonly Color ShopDisabled=new Color32(43,48,53,255);
        bool prtsStore;
        GUIStyle prtsShopButton,prtsShopName,prtsShopSearch;
        NumberCaption prtsMatchCount;
        readonly Dictionary<int,string> prtsPrices=new Dictionary<int,string>();

        void DrawPrtsStore(Unit me,float width,float height,bool training,string[] recommended)
        {
            InitPrts();
            if(prtsShopButton==null)
            {
                prtsShopButton=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
                prtsShopName=TerminalText(11,Color.white,false,TextAnchor.MiddleCenter);
                prtsShopSearch=new GUIStyle(shopSearch);
                prtsShopSearch.normal.background=prtsShopSearch.hover.background=
                    prtsShopSearch.active.background=prtsShopSearch.focused.background=null;
                prtsShopSearch.normal.textColor=prtsShopSearch.hover.textColor=
                    prtsShopSearch.active.textColor=prtsShopSearch.focused.textColor=Color.white;
            }
            // Keep the normal combat navigation above the shop and cap the grid on wide displays.
            float w=Mathf.Min(1120,width-24),left=(width-w)*.5f;
            float x=left+w-276,grid=w-296;
            var body=new Rect(0,34,width,height-34);
            DeployFill(body,PrtsBlack);
            PrtsShade(body,new Color32(50,59,64,130));
            var search=new Rect(left+161,44,grid-161-92,26);
            bool focus=storeTextFocused || search.Contains(Event.current.mousePosition);
            DeployFill(search,PrtsBlack);
            DeployFill(new Rect(search.x,search.yMax-1,search.width,1),focus?PrtsCyan:ShopButtonGrey);
            if(Event.current.type==EventType.MouseDown && !search.Contains(Event.current.mousePosition))
                GUI.FocusControl(null);
            GUI.SetNextControlName(ShopSearchControl);
            query=GUI.TextField(search,query,80,prtsShopSearch);
            RememberStoreFocus(GUI.GetNameOfFocusedControl());
            if(query.Length==0 && !storeTextFocused)
                BattleLabel(new Rect(search.x+8,44,search.width-10,26),"搜索装备名称 / ID",prName,BattleDim);
            if(ShopButton(new Rect(search.xMax+2,44,25,26),"×",query.Length>0))query="";
            var tabs=ShopCatalog.Categories;
            float pitch=(grid+2)/tabs.Length;
            for(int i=0;i<tabs.Length;i++)
                if(ShopButton(new Rect(left+pitch*i,78,pitch-2,26),tabs[i],true,i==shopCategory))shopCategory=i;
            shopCatalog.Filter(shopCategory,recommended);
            if(shopCatalog.Search(query))storeScroll=Vector2.zero;

            if(Event.current.type==EventType.Repaint)
            {
                GUI.Label(new Rect(left,37,54,39),"PRTS",prLogo);
                DeployFill(new Rect(left,68,43,2),PrtsCyan);
                double factor=ShopFactor(me);
                string title=training?"训练商店":factor==1?"装备商店":
                    "商店 ×"+factor.ToString("0.##",CultureInfo.InvariantCulture);
                BattleLabel(new Rect(left+54,39,102,22),title,prName,factor==1?Color.white:BattleGold);
                GUI.Label(new Rect(left+54,57,103,15),"EQUIPMENT  /  SHOP",prSub);
                BattleLabel(new Rect(search.xMax+30,43,62,26),prtsMatchCount.Get(shopCatalog.matches.Count,""," 件"),prtsShopButton,PrtsPale);
            }
            // Empty bags still have details to show before the first hover.
            if(previewItem==null && !(me.items?.Length>0) && shopCatalog.matches.Count>0)
                previewItem=shopCatalog.matches[0].entry.id;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            float rows111=GridHeight111(height,me);
            DrawShopGrid(new Rect(left,112,grid,rows111),me,training,recommended);
            if(showLinks111)DrawLinks111(new Rect(left,118+rows111,grid,ShopLinks111.Height(height)),me);
#else
            DrawShopGrid(new Rect(left,112,grid,height-120),me,training,recommended);
#endif
            if(training)
            {
                DrawShopSection(new Rect(x-10,43,286,56));
                BattleLabel(new Rect(x,46,266,48),"泉水内或阵亡时可交易，合成自动抵扣零件。",battleText,BattleDim);
            }
            else DrawShopPlan(x,49,me);
            DrawShopBag(x,training?112:250,height,me);
        }

        // The original card owns input, filtering, quotes and virtual scrolling. Paint only visible rows.
        void PaintPrtsShopCard(Rect card,Rect buy,ShopCatalog.Item item,EquipmentQuote quote,int cost,
            int position,bool recommended,bool hover,bool available,bool blocked)
        {
            var e=item.entry;
            bool overBuy=buy.Contains(Event.current.mousePosition);
            bool planned=position>=0 && position<ShopNumbers.Length;
            bool active=hover || overBuy;
            DeployFill(card,active?BattleHover:planned?new Color32(41,58,68,255):ShopSlate);
            if(active)PrtsFrame(card,PrtsCyan);
            else DeployFill(new Rect(card.x,card.y,card.width,1),planned?PrtsCyan:ShopButtonGrey);
            var tile=new Rect(card.center.x-22,card.y+4,44,44);
            DeployFill(tile,PrtsBlack);
            var icon=media.VisibleIcon(e.id);
            if(icon)GUI.DrawTexture(tile,icon,ScaleMode.ScaleToFit);
            if(planned || recommended)
            {
                var badge=new Rect(card.x,card.y,18,17);
                DeployFill(badge,planned?PrtsCyan:BattleGold);
                GUI.Label(badge,planned?ShopNumbers[position]:"荐",prLight);
            }
            if(item.use!=ShopCatalog.Use.Passive)
                BattleLabel(new Rect(tile.xMax,card.y+3,card.xMax-tile.xMax,15),"主动",prTab,BattleBlue);
            prtsShopName.fontSize=Mathf.Clamp((int)((card.width-5)/Mathf.Max(1,e.name.Length)),8,11);
            BattleLabel(new Rect(card.x+1,card.y+48,card.width-2,21),e.name,prtsShopName,Color.white);
            DeployFill(buy,available?overBuy?Color.white:BattleGold:PrtsBlack);
            bool upgrade=quote?.Cost<e.cost;
            int key=upgrade?~cost:cost;
            if(!prtsPrices.TryGetValue(key,out var price))
                prtsPrices[key]=price=(upgrade?"补差  ":"购买  ")+cost;
            BattleLabel(buy,blocked?quote.Conflict?"互斥":"已满":price,prtsShopButton,
                blocked?BattleDim:available?PrtsBlack:BattleGold);
        }
    }
}
#endif
