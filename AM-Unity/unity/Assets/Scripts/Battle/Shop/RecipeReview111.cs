#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool showLinks111;
        ShopLinks111 links111;
        readonly GUIContent copy111=new GUIContent();
        string textId111,priceText111,hoverId111,hoverText111;
        double priceFactor111;
        GUIStyle title111,detail111;
        Vector2 scroll111;
        int priceDue111=-1,priceFull111=-1;
        bool blocked111;

        void ResetReview111()
        {
            links111?.Reset();CloseBook127();
            showLinks111=false;
            textId111=hoverId111=null;
            scroll111=Vector2.zero;
        }

        float GridHeight111(float height,Unit me)
        {
            showLinks111=prtsStore && store && room==null && nativeRoom==null &&
                localMatch!=null && ActiveShop59() && me!=null && me.id==LocalId && me.kind=="hero" &&
                frontRules!=null && !TouchInterface;
            if(!showLinks111)return height-120;
            if(links111==null || !ReferenceEquals(links111.Rules,frontRules))links111=new ShopLinks111(frontRules,shopCatalog);
            if(!links111.Pinned)
            {
                if(shopCatalog.matches.Count==0)links111.Reset();
                else links111.Select(shopCatalog.matches[0].entry.id,false);
            }
            return height-120-ShopLinks111.Height(height)-6;
        }

        static Rect LookupRect111(ref Rect buy)
        {
            var lookup=new Rect(buy.x,buy.y,21,buy.height);
            buy.xMin+=23;
            return lookup;
        }

        void PaintLookup111(Rect rect,string id)
        {
            bool current=links111.Current?.Id==id;
            bool hover=rect.Contains(Event.current.mousePosition);
            DeployFill(rect,current?PrtsCyan:hover?BattleHover:ShopButtonGrey);
            BattleLabel(rect,"查",prtsShopButton,current?PrtsBlack:Color.white);
        }

        void DrawLinks111(Rect area,Unit me)
        {
            if(!showLinks111)return;
            if(title111==null)
            {
                title111=TerminalText(12,Color.white,true);
                title111.clipping=TextClipping.Clip;
                title111.wordWrap=false;
                detail111=new GUIStyle(shopBody){fontSize=11,wordWrap=true,clipping=TextClipping.Clip};
            }
            bool paint=Event.current.type==EventType.Repaint;
            float split=area.x+ShopLinks111.Left(area.width);
            if(paint)
            {
                DeployFill(area,ShopSlate);
                DeployFill(new Rect(area.x,area.y,area.width,1),ShopButtonGrey);
                DeployFill(new Rect(area.x,area.y+1,3,37),PrtsCyan);
                DeployFill(new Rect(split,area.y+8,1,area.height-16),ShopButtonGrey);
            }
            if(links111.Current==null)
            {
                BattleLabel(new Rect(area.x+12,area.y,area.width-24,area.height),
                    "合成查询    /    搜索装备，点「查」查看材料和升级方向。",prName,BattleDim);
                return;
            }

            float x=area.x+9, y=area.y+6;
            var item=shopCatalog.Find(links111.Current.Id);
            if(item==null){links111.Reset();return;}
            var e=item.entry;
            float col=split-x-7;
            var back=new Rect(split-46,y,39,20);
            if(ShopButton(back,"返回",links111.Depth>0))links111.Back();
            if(textId111!=e.id)
            {
                textId111=e.id;
                // The one-line attribute summary shares the original bag description.
                // Remove only its redundant stock suffix in this compact copy.
                const string stock="作为属性或合成组件使用。";
                var description=Item127(e.id)?.brief??e.desc??e.category??"";
                if(description.Length>stock.Length && description.EndsWith(stock,StringComparison.Ordinal))
                    description=description.Substring(0,description.Length-stock.Length);
                copy111.text=(item.use!=ShopCatalog.Use.Passive?"主动装备  ·  ":"")+description;
                scroll111=Vector2.zero;
                priceDue111=-1;
            }
            if(paint)
            {
                var icon=media.VisibleIcon(e.id);
                var frame=new Rect(x,y,31,31);
                DeployFill(frame,PrtsBlack);
                if(icon)GUI.DrawTexture(frame,icon,ScaleMode.ScaleToFit);
                float nameWidth=back.x-x-39;
                title111.fontSize=Mathf.Clamp((int)(nameWidth/Mathf.Max(1,e.name.Length)),9,12);
                BattleLabel(new Rect(x+36,y,nameWidth,18),e.name,title111,Color.white);
                QuoteShopCard(e,me,out int due,out bool blocked);
                int list=ShopCatalog.PurchaseCost(e,null,frontRules,ShopFactor(me));
                if(priceDue111!=due || priceFull111!=list || blocked!=blocked111)
                {
                    priceDue111=due;priceFull111=list;blocked111=blocked;
                    priceText111=due<list?"补差 "+due+"   抵扣 "+(list-due):"标价 "+list+" 源石锭";
                    if(blocked)priceText111+="  ·  受限";
                }
                BattleLabel(new Rect(x+36,y+19,col-36,17),
                    links111.Current.ReadOnly?"任务进阶  ·  仅查看":priceText111,prName,BattleGold);
            }
            var text=new Rect(x,y+39,col,area.height-51);
            if(detail111.CalcHeight(copy111,text.width)<=text.height)
                BattleLabel(text,copy111.text,detail111,PrtsPale);
            else
            {
                float width=text.width-GUI.skin.verticalScrollbar.fixedWidth-3;
                var content=new Rect(0,0,width,detail111.CalcHeight(copy111,width));
                scroll111=GUI.BeginScrollView(text,scroll111,content,false,true);
                BattleLabel(content,copy111.text,detail111,PrtsPale);
                GUI.EndScrollView();
            }

            var node=links111.Current;
            string hovered=null;
            float top=area.y+(area.height-94)*.5f;
            DrawLinkRow111(node,area,split+8,top+2,true,ref hovered);
            DrawLinkRow111(node,area,split+8,top+38,false,ref hovered);
            var more=new Rect(area.xMax-82,top+74,74,20);
            if(ActiveBook127 && ShopButton(more,"完整详情",true,true))OpenBook127(e.id);
            if(!paint)return;
            if(hovered!=null)
            {
                double f=ShopFactor(me);
                if(hovered!=hoverId111 || f!=priceFactor111)
                {
                    hoverId111=hovered;priceFactor111=f;
                    var row=shopCatalog.Find(hovered).entry;
                    hoverText111=row.name+(links111.Has(hovered)?
                        "  /  标价 "+ShopCatalog.PurchaseCost(row,null,frontRules,f):"  /  任务进阶");
                }
            }
            BattleLabel(new Rect(split+9,top+73,area.xMax-split-92,18),
                hovered==null?"点图标查合成    /    右键装备看详情":hoverText111,
                prName,hovered==null?BattleDim:BattleGold);
        }

        void DrawLinkRow111(ShopLinks111.Node node,Rect area,float x,float y,bool parts,ref string hovered)
        {
            var row=parts?node.Parts:node.Results;
            int slots=ShopLinks111.Slots(area.width,row.Count);
            int pages=ShopLinks111.Pages(row.Count,slots);
            int page=links111.Fit(parts,slots);
            float start=x+55;
            bool paint=Event.current.type==EventType.Repaint;
            if(paint)
            {
                string title=parts?"合成所需":"可合成";
                BattleLabel(new Rect(x,y,54,pages>1?18:32),title,prName,parts?PrtsPale:PrtsCyan);
                if(pages>1)BattleLabel(new Rect(x,y+17,54,14),(page+1)+" / "+pages,prThin,BattleDim);
            }
            if(row.Count==0)
            {
                BattleLabel(new Rect(start,y,area.xMax-start-6,32),parts?"无需材料":"无后续升级",prName,BattleDim);
                return;
            }
            if(pages>1)
            {
                if(ShopButton(new Rect(start,y+2,22,28),"<",page>0))links111.Fit(parts,slots,-1);
                start+=26;
                if(ShopButton(new Rect(start+slots*36,y+2,22,28),">",page+1<pages))links111.Fit(parts,slots,1);
            }
            for(int i=0;i<slots && page*slots+i<row.Count;i++)
            {
                int index=page*slots+i;
                string id=row[index];
                var tile=new Rect(start+36*i,y,32,32);
                if(GUI.Button(tile,GUIContent.none,GUIStyle.none) && links111.Visit(parts,index))UiSound(UiCue.Toggle);
                if(!paint)continue;
                bool over=tile.Contains(Event.current.mousePosition);
                if(over)hovered=id;
                DeployFill(tile,PrtsBlack);
                var icon=media.VisibleIcon(id);
                if(icon)GUI.DrawTexture(new Rect(tile.x+2,tile.y+2,28,28),icon,ScaleMode.ScaleToFit);
                PrtsFrame(tile,over?PrtsCyan:ShopButtonGrey,over?2:1);
            }
        }
    }
}
#endif
