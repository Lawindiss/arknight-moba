using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Independent of the match shop. This directory has no order or inventory context.
        readonly ShopCatalog equipmentIndex=new ShopCatalog();
        readonly Stack<ContentEntry> equipmentParents=new Stack<ContentEntry>();
        string equipmentQuery="";
        int equipmentCategory;
        Vector2 equipmentScroll,materialScroll;
        ContentEntry equipmentDetail;
        GUIStyle materialText;
        readonly GUIContent materialDescription=new GUIContent();
        const string EquipmentField="hall-equipment-search";

        void OpenEquipment()
        {
            equipmentIndex.Ensure(frontCatalog.items);
            equipmentIndex.BindRecipes(recipes);
            equipmentScroll=materialScroll=Vector2.zero;
            equipmentQuery="";
            equipmentCategory=0;
            equipmentDetail=null;
            equipmentParents.Clear();
        }

        void FilterEquipment()
        {
            var hero=RosterHero(options.hero);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(planDirectory && frontPlan86!=null)hero=frontPlan86.hero;
#endif
            equipmentIndex.Filter(equipmentCategory,hero?.recommended?.Length>0?hero.build:null);
            if(!equipmentIndex.Search(equipmentQuery))return;
            equipmentParents.Clear();
            equipmentScroll=materialScroll=Vector2.zero;
            var results=equipmentIndex.matches;
            equipmentDetail=results.Count>0?results[0].entry:null;
        }

        void EquipmentBack()
        {
            if(equipmentParents.Count>0)
            {
                equipmentDetail=equipmentParents.Pop();
                materialScroll=Vector2.zero;
                return;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(planDirectory){planDirectory=false;GUI.FocusControl(null);return;}
#endif
            PreviousPage();
        }

        Rect EquipmentWindow(Rect area,float total,ref Vector2 scroll,int pane)
        {
            var view=DeckScrollTrack(area,total,ref scroll,pane);
            var e=Event.current;
            if(GUI.enabled && e.type==EventType.ScrollWheel && area.Contains(e.mousePosition))
            {
                scroll.y=Mathf.Clamp(scroll.y+e.delta.y*29,0,Mathf.Max(0,total-view.height));
                e.Use();
            }
            return view;
        }

        void EquipmentIcon(Rect box,ContentEntry item)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeployFill(box,HallInk);
            var icon=media?.VisibleIcon(item.id);
            if(icon!=null)GUI.DrawTexture(box,icon,ScaleMode.ScaleToFit);
            else DrawMark(InsetBox(box,box.width*.22f),Mark.Loadout,HallCyan);
            DrawQualityBar(box,item.cost);
        }

        void DrawEquipment(HallLayout ui)
        {
            float w=ui.width,h=ui.height;
            bool compact=TouchInterface || Screen.width<1150;
            float edge=52,top=108,bottom=h-103;
            var category=new Rect(edge,top,compact?215:198,bottom-top);
            var detail=new Rect(w-edge-(compact?372:328),top,compact?372:328,bottom-top);
            var middle=new Rect(category.xMax+22,top,detail.x-category.xMax-44,bottom-top);
            if(HallButton(new Rect(0,25,179,68),"‹    返回",HallInk,Color.white,22))
            {EquipmentBack();return;}
            SkyText(new Rect(201,22,230,73),"采购中心",34,HallInk,LeftText);
            SkyText(new Rect(379,32,403,62),"TACTICAL SUPPLY",16,HallGray,LeftText);
            SkyText(new Rect(w-edge-430,23,430,66),GameSummary(),19,HallGray,RightText);
            HallShadow(category);
            DeployFill(category,HallInk);
            DrawMark(new Rect(edge+18,top+23,35,35),Mark.Loadout,HallCyan);
            SkyText(new Rect(edge+65,top,142,80),"战术装备",23,Color.white,LeftText);
            float step=Mathf.Min(56,(category.height-151)/ShopCatalog.Categories.Length);
            for(int i=0;i<ShopCatalog.Categories.Length;i++)
            {
                var r=new Rect(edge,top+84+i*step,category.width,step-1);
                if(HallHit(r)){equipmentCategory=i;GUI.FocusControl(null);}
                bool on=i==equipmentCategory;
                if(on || SkyOver(r))DeployFill(r,on?new Color32(17,77,100,255):new Color32(30,55,72,255));
                if(on)DeployFill(new Rect(r.x,r.y,5,r.height),HallCyan);
                SkyText(new Rect(r.x+24,r.y,r.width-35,r.height),i==0?"全部装备":ShopCatalog.Categories[i],
                    compact?22:19,on?Color.white:Body,LeftText,on);
            }
            if(HallButton(new Rect(edge+12,bottom-64,category.width-24,52),"重置筛选",new Color32(36,60,78,255),Body,19))
            {equipmentQuery="";equipmentCategory=0;GUI.FocusControl(null);}
            var field=new Rect(middle.x,top,Mathf.Min(511,middle.width-340),53);
            equipmentQuery=HallTextField(field,equipmentQuery,EquipmentField,50);
            if(equipmentQuery.Length==0 && GUI.GetNameOfFocusedControl()!=EquipmentField)
                SkyText(InsetHorizontal(field,16),"搜索装备名称、分类或效果",19,HallGray,LeftText,false);
            if(HallHit(new Rect(field.xMax+5,top,52,53))){equipmentQuery="";GUI.FocusControl(null);}
            DrawMark(new Rect(field.xMax+19,top+15,22,22),equipmentQuery.Length>0?Mark.Close:Mark.Adjust,HallGray);
            FilterEquipment();
            int count=equipmentIndex.matches.Count;
            SkyText(new Rect(field.xMax+62,top,130,53),count+" 件",20,HallInk,LeftText);
            SkyText(new Rect(middle.xMax-180,top,180,53),"按分类浏览   /   标价",17,HallGray,RightText,false);
            var grid=new Rect(middle.x,top+64,middle.width,middle.height-64);
            DrawEquipmentGrid(grid,compact);
            HallShadow(detail);
            DeployFill(detail,new Color32(246,249,251,255));
            if(equipmentDetail!=null)DrawEquipmentDetail(detail);
            else SkyText(detail,"没有匹配的装备",21,HallGray);
            var action=new Rect(w-edge-222,bottom+23,222,54);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(planDirectory)
            {
                SkyText(new Rect(edge,bottom+15,w-edge*2-240,69),frontPlan86.hint,20,HallInk,LeftText);
                var current=equipmentDetail;
                bool allowed=current!=null && !frontPlan86.shelf.locked && frontPlan86.shop.Find(current.id)!=null;
                if(HallButton(action,allowed?(frontPlan86.selected<0?"加入方案":"替换所选装备"):"仅可查看",
                    allowed?HallOrange:HallGray,Color.white) && allowed && frontPlan86.Place(current.id))
                {planDirectory=false;GUI.FocusControl(null);}
                return;
            }
#endif
            SkyText(new Rect(edge,bottom+16,650,34),"装备图鉴   /   仅供查询",21,HallInk,LeftText);
            SkyText(new Rect(edge,bottom+50,650,29),"标价单位为源石锭，实际购买与合成请进入对局。",16,HallGray,LeftText,false);
            if(HallButton(action,"前往备战    ›",HallInk,Color.white,20))Navigate(HallPage.Loadout);
        }

        void DrawEquipmentGrid(Rect area,bool compact)
        {
            var results=equipmentIndex.matches;
            if(results.Count==0)
            {
                SkyText(area,"没有找到装备，试试其他关键词或重置筛选",23,HallGray);
                return;
            }
            int columns=Mathf.Clamp(Mathf.FloorToInt((area.width-9)/(compact?132:101)),4,compact?7:9);
            const float gap=8;
            float row=compact?173:151;
            int rows=(results.Count+columns-1)/columns;
            var view=EquipmentWindow(area,rows*row-gap,ref equipmentScroll,7);
            float step=(area.width-9+gap)/columns;
            int first=Mathf.FloorToInt(equipmentScroll.y/row);
            int last=Mathf.Min(rows,Mathf.CeilToInt((equipmentScroll.y+view.height)/row));
            // A clip group re-reads the OS pointer. Preserve injected test coordinates in group space.
            var pointer=Event.current.mousePosition;
            GUI.BeginGroup(view);
            Event.current.mousePosition=pointer-view.position;
            for(int i=first*columns;i<Mathf.Min(last*columns,results.Count);i++)
            {
                var item=results[i];
                var r=new Rect(i%columns*step,i/columns*row-equipmentScroll.y,step-gap,row-gap);
                if(HallHit(r))
                {
                    equipmentDetail=item.entry;
                    equipmentParents.Clear();
                    materialScroll=Vector2.zero;
                    GUI.FocusControl(null);
                }
                if(Event.current.type!=EventType.Repaint)continue;
                bool selected=item.entry==equipmentDetail;
                DeployFill(r,selected?HallInk:Color.white);
                float size=compact?83:65;
                EquipmentIcon(new Rect(r.center.x-size*.5f,r.y+16,size,size),item.entry);
                SkyText(new Rect(r.x+3,r.yMax-56,r.width-6,28),item.entry.name,
                    Mathf.Clamp(Mathf.FloorToInt((r.width-6)/Mathf.Max(1,item.entry.name.Length)),12,compact?21:17),
                    selected?Color.white:HallInk);
                SkyText(new Rect(r.x,r.yMax-31,r.width,26),"◆ "+item.entry.cost,compact?19:16,selected?HallCyan:HallGray);
                if(selected || SkyOver(r))Glass(r,selected?HallBlue:HallCyan,0,3);
                if(selected)DrawMark(new Rect(r.xMax-21,r.y+4,16,16),Mark.Check,HallCyan);
            }
            GUI.EndGroup();
            Event.current.mousePosition=pointer;
        }

        void DrawEquipmentDetail(Rect r)
        {
            var item=equipmentDetail;
            var spec=recipes?.Find(item.id);
            float x=r.x+21,w=r.width-42;
            DeployFill(new Rect(r.x,r.y,r.width,214),HallInk);
            EquipmentIcon(new Rect(r.center.x-45,r.y+23,90,90),item);
            SkyText(new Rect(x,r.y+121,w,45),item.name,Mathf.Min(28,(int)w/Mathf.Max(1,item.name.Length)),Color.white);
            SkyText(new Rect(x,r.y+168,w,30),item.category+"     "+spec?.tier+(item.unique?"    /    唯一":""),18,HallCyan);
            if(equipmentParents.Count>0 && HallButton(new Rect(r.x+9,r.y+8,80,42),"‹ 上级",HallGray,Color.white,17))
            {EquipmentBack();return;}
            SkyText(new Rect(x,r.y+214,w,60),"标价",20,HallInk,LeftText);
            SkyText(new Rect(x,r.y+214,w,60),item.cost+" 源石锭",20,HallInk,RightText);
            DeployFill(new Rect(x,r.y+271,w,1),HallLine);
            materialText??=DeployStyle(18,HallGray);
            materialDescription.text=item.desc??"";
            float textHeight=materialText.CalcHeight(materialDescription,w-10);
            var parts=spec?.parts;
            int rows=parts?.Count??0;
            var area=new Rect(x,r.y+286,w,r.height-302);
            var view=EquipmentWindow(area,textHeight+62+Mathf.Max(rows,1)*61,ref materialScroll,8);
            var pointer=Event.current.mousePosition;
            GUI.BeginGroup(view);
            Event.current.mousePosition=pointer-view.position;
            float y=-materialScroll.y;
            GUI.Label(new Rect(0,y,w-10,textHeight),materialDescription,materialText);
            y+=textHeight+12;
            SkyText(new Rect(0,y,w,44),"合成树",23,HallInk,LeftText);
            y+=47;
            if(rows==0)SkyText(new Rect(0,y,w,43),"无需合成材料",18,HallGray,LeftText,false);
            for(int i=0;i<rows;i++)
            {
                var part=parts[i];
                var next=equipmentIndex.Find(part.id)?.entry;
                var box=new Rect(0,y+i*61,w-10,55);
                if(next!=null && HallHit(box))
                {
                    equipmentParents.Push(item);
                    equipmentDetail=next;
                    materialScroll=Vector2.zero;
                    break;
                }
                DeployFill(box,next!=null && SkyOver(box)?HallLine:new Color32(223,232,238,255));
                if(next!=null)EquipmentIcon(new Rect(7,box.y+6,43,43),next);
                SkyText(new Rect(61,box.y+3,box.width-68,26),part.name,17,HallInk,LeftText);
                SkyText(new Rect(61,box.y+28,box.width-68,23),part.cost+" 源石锭",16,HallGray,LeftText,false);
            }
            GUI.EndGroup();
            Event.current.mousePosition=pointer;
        }
    }
}
