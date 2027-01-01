using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        enum HallDialog { None, Roster, Party, Shop, Comms, Network, Custom, News }
        static readonly string[] HallDialogTitles={"","临时队伍","队伍组成","采购中心","通讯中心","联机组队","自定义房间","终端公告"};
        HallDialog hallDialog;
        const int ShopHeight=680;
        int hallListPage,shopSelection,commSection;
        bool hallRosterEdited;
        readonly List<string> stagedRoster=new List<string>(4);
        readonly List<ContentEntry> hallChoices=new List<ContentEntry>();
        Vector2 hallItemScroll;
        GUIStyle hallDescription;
        string hallQuery;
        readonly List<ContentEntry> hallResults=new List<ContentEntry>();
        readonly GUIContent hallDetail=new GUIContent();

        GUIStyle hallInput;
        string HallTextField(Rect r,string value,string field,int length=256)
        {
            if(hallInput==null)
            {
                hallInput=TerminalText(20,HallInk);
                hallInput.padding=new RectOffset(14,14,0,0);
            }
            DeployFill(r,Color.white);
            Glass(r,GUI.GetNameOfFocusedControl()==field?HallBlue:HallLine,0,2);
            GUI.SetNextControlName(field);
            return GUI.TextField(r,value,length,hallInput);
        }

        void OpenHallDialog(HallDialog page)
        {
            GUI.FocusControl(null);
            notice="";
            hallDialog=page;
            commSection=0;
            hallChoices.Clear();
            switch(page)
            {
                case HallDialog.Roster:
                    stagedRoster.Clear();
                    stagedRoster.AddRange(hallRoster);
                    foreach(var id in stagedRoster)hallChoices.Add(RosterHero(id));
                    foreach(var hero in frontCatalog.heroes)
                        if(!hero.unavailable && !stagedRoster.Contains(hero.id))hallChoices.Add(hero);
                    break;
                case HallDialog.Shop:
                    var build=RosterHero(options.hero)?.build;
                    if(build!=null)
                        foreach(var id in build)
                        {
                            var item=Array.Find(frontCatalog.items,x=>x.id==id);
                            if(item!=null && !hallChoices.Contains(item))hallChoices.Add(item);
                        }
                    foreach(var item in frontCatalog.items)
                        if(!hallChoices.Contains(item))hallChoices.Add(item);
                    break;
                case HallDialog.Network:
                    SetConnectionTab(0);
                    hallRoomMode=options.draft?1:options.map=="prts-duel149h"?2:0;
                    break;
                case HallDialog.Custom:
                    customMapIndex=Mathf.Max(0,Array.FindIndex(frontCatalog.maps,x=>x.id==options.map));
                    customDraft=options.draft;
                    break;
                case HallDialog.News:
                    PlayerPrefs.SetString(HallPref("news"),Application.version);
                    PlayerPrefs.Save();
                    break;
            }
            FilterHallChoices("");
        }

        void FilterHallChoices(string query)
        {
            hallQuery=query;
            hallResults.Clear();
            hallListPage=shopSelection=0;
            trackingRosterSwipe=false;
            hallItemScroll=Vector2.zero;
            var term=query.Trim();
            foreach(var choice in hallChoices)
            {
                if(term.Length==0 || choice.name.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0 ||
                    (choice.search??choice.category??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0 ||
                    choice.id.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0)
                    hallResults.Add(choice);
            }
        }

        void CloseHallDialog()
        {
            if(hallDialog==HallDialog.None)return;
            if(hallDialog==HallDialog.Network)webSetup=internetSetup=lanSetup=false;
            if(Event.current!=null)GUI.FocusControl(null);
            hallDialog=HallDialog.None;
            notice="";
        }

        void DrawHallDialog(HallLayout ui)
        {
            var all=new Rect(0,0,ui.width,ui.height);
            DeployFill(all,new Color32(5,17,31,209));
            float height=hallDialog==HallDialog.News?410:hallDialog==HallDialog.Roster?550:
                hallDialog==HallDialog.Shop?ShopHeight:620;
            var box=new Rect(all.center.x-454,all.center.y-height*.5f,908,height);
            if(Event.current.type==EventType.MouseDown && !box.Contains(Event.current.mousePosition))
            {
                Event.current.Use();
                CloseHallDialog();
                return;
            }
            HallShadow(box,2);
            var before=GUI.matrix;
            GUI.matrix=before*Matrix4x4.Translate(box.position);
#if UNITY_STANDALONE_WIN
            ProjectHallSmokePointer(ui.scale,box.position);
#endif
            try
            {
                DeployFill(new Rect(0,0,908,height),new Color32(237,241,243,255));
                DeployFill(new Rect(0,0,908,86),HallInk);
                DeployFill(new Rect(0,0,7,86),HallCyan);
                SkyText(new Rect(43,0,730,86),HallDialogTitles[(int)hallDialog],31,Color.white,LeftText);
                var close=new Rect(812,0,96,86);
                DrawMark(SkySquare(close.center,30),Mark.Close,SkyOver(close)?HallCyan:Color.white);
                if(HallHit(close)){CloseHallDialog();return;}
                switch(hallDialog)
                {
                    case HallDialog.Roster:DrawHallRoster();break;
                    case HallDialog.Shop:DrawHallShop();break;
                    case HallDialog.Comms:DrawHallComms();break;
                    case HallDialog.Party:DrawHallParty();break;
                    case HallDialog.Network:DrawHallNetwork();break;
                    case HallDialog.Custom:DrawHallCustom();break;
                    case HallDialog.News:
                        SkyText(new Rect(45,112,820,54),"联机组队",26,HallInk,LeftText);
                        SkyText(new Rect(45,165,820,54),"进入对战终端，选择公网房间、局域网或网页互通。",22,HallGray,LeftText,false);
                        SkyText(new Rect(45,223,820,42),"客户端版本   "+Application.version,18,HallGray,LeftText,false);
                        if(HallButton(new Rect(460,307,403,64),"前往对战终端",HallBlue,Color.white))Navigate(HallPage.Terminal);
                        break;
                }
            }
            finally {GUI.matrix=before;}
        }

        bool HallChip(Rect r,string text,bool on=false)
        {
            return HallButton(r,text,on?new Color32(20,76,97,255):HallLine,on?Color.white:HallInk,18);
        }

        void HallPager(string placeholder)
        {
            var box=new Rect(241,108,285,48);
            const string field="hall-filter";
            var query=HallTextField(box,hallQuery,field,32);
            if(query!=hallQuery)FilterHallChoices(query);
            if(hallQuery.Length==0 && GUI.GetNameOfFocusedControl()!=field)
                SkyText(InsetHorizontal(box,14),placeholder,18,HallGray,LeftText,false);
            if(hallQuery.Length>0 && HallChip(new Rect(532,108,63,48),"清除"))
            {
                FilterHallChoices("");
                GUI.FocusControl(null);
            }
            int count=hallResults.Count;
            if(count==0)
            {
                SkyText(new Rect(45,215,818,115),"没有找到匹配项，请更换关键词。",21,HallGray);
                return;
            }
            int pages=(count+3)/4;
            int delta=CardPageDelta(new Rect(45,175,818,210),pages,field);
            hallListPage=Mathf.Clamp(hallListPage+delta,0,pages-1);
            if(HallChip(new Rect(604,108,80,48),"上一页"))hallListPage=(hallListPage+pages-1)%pages;
            SkyText(new Rect(684,108,99,48),(hallListPage+1)+" / "+pages,19,HallGray);
            if(HallChip(new Rect(783,108,80,48),"下一页"))hallListPage=(hallListPage+1)%pages;
        }

        static Rect HallCard(int i)=>new Rect(45+i*208,183,194,193);
        void DrawHallRoster()
        {
            SkyText(new Rect(45,106,545,52),"预选干员   "+stagedRoster.Count+" / 4",22,HallInk,LeftText);
            HallPager("搜索干员或拼音");
            for(int i=0;i<4 && i+hallListPage*4<hallResults.Count;i++)
            {
                var hero=hallResults[hallListPage*4+i];
                var r=HallCard(i);
                bool chosen=stagedRoster.Contains(hero.id);
                if(HallHit(r))
                {
                    if(chosen)stagedRoster.Remove(hero.id);
                    else if(stagedRoster.Count<4)stagedRoster.Add(hero.id);
                    else notice="最多预选 4 名干员，请先取消一名。";
                    return;
                }
                if(Event.current.type!=EventType.Repaint)continue;
                DeployFill(r,HallInk);
                var portrait=PortraitOf(hero);
                if(portrait!=null)GUI.DrawTexture(new Rect(r.x,r.y,r.width,151),portrait,ScaleMode.ScaleAndCrop);
                var name=new Rect(r.x,r.yMax-42,r.width,42);
                if(chosen)
                {
                    DeployFill(name,new Color32(0,100,130,255));
                    var check=new Rect(r.xMax-44,r.y+9,34,34);
                    DeployFill(check,HallBlue);
                    DrawMark(InsetBox(check,6),Mark.Check,Color.white);
                }
                Glass(r,chosen || SkyOver(r)?HallCyan:HallLine,0,chosen?4:1);
                SkyText(name,hero.LobbyName,18,Color.white);
            }
            SkyText(new Rect(45,381,818,55),"预选干员将排在本次单人选人列表前面，不影响已保存的出战干员。",17,HallGray,LeftText,false);
            if(HallButton(new Rect(45,451,402,63),"取消",HallBlue,Color.white)){CloseHallDialog();return;}
            if(HallButton(new Rect(461,451,402,63),"确认预选",HallOrange,Color.white))
            {
                hallRoster.Clear();
                hallRoster.AddRange(stagedRoster);
                hallRosterEdited=true;
                CloseHallDialog();
            }
        }

        void DrawHallShop()
        {
            SkyText(new Rect(45,105,194,54),"对战装备",22,HallInk,LeftText);
            const int footer=ShopHeight-84;
            int oldPage=hallListPage;
            HallPager("搜索装备名称或分类");
            if(oldPage!=hallListPage){shopSelection=4*hallListPage;hallItemScroll=Vector2.zero;}
            if(hallResults.Count==0)
            {
                if(HallButton(new Rect(45,footer,818,58),"返回",HallBlue,Color.white))CloseHallDialog();
                return;
            }
            for(int i=0;i<4 && hallListPage*4+i<hallResults.Count;i++)
            {
                int index=hallListPage*4+i;
                var item=hallResults[index];
                var r=HallCard(i);
                if(HallHit(r)){shopSelection=index;hallItemScroll=Vector2.zero;}
                if(Event.current.type!=EventType.Repaint)continue;
                DeployFill(r,new Color32(26,48,67,255));
                GUI.DrawTexture(r,MarketLight(),ScaleMode.StretchToFill,true,0,
                    index==shopSelection?new Color32(61,188,214,255):new Color32(95,147,174,255),0,0);
                var icon=media?.Icon(item.id);
                if(icon!=null)GUI.DrawTexture(new Rect(r.center.x-49,r.y+23,98,98),icon,ScaleMode.ScaleToFit);
                SkyText(new Rect(r.x,r.yMax-59,r.width,48),item.name,Mathf.Min(19,180/Mathf.Max(1,item.name.Length)),Color.white);
                if(index==shopSelection || SkyOver(r))Glass(r,HallCyan,0,index==shopSelection?4:2);
            }
            var current=hallResults[shopSelection];
            var detail=new Rect(45,395,818,footer-20-395);
            DeployFill(detail,Color.white);
            DeployFill(new Rect(detail.x,detail.y,5,detail.height),HallBlue);
            SkyText(new Rect(65,400,500,39),current.name,21,HallInk,LeftText);
            SkyText(new Rect(550,400,294,39),current.cost+" 源石锭   /   对局内购买",18,HallGray,RightText);
            hallDescription??=DeployStyle(18,HallGray);
            hallDetail.text=current.desc??"";
            float h=hallDescription.CalcHeight(hallDetail,746);
            var view=DeckScrollTrack(new Rect(65,441,778,detail.height-57),h,ref hallItemScroll,6);
            var e=Event.current;
            if(e.type==EventType.ScrollWheel && view.Contains(e.mousePosition))
            {
                hallItemScroll.y=Mathf.Clamp(hallItemScroll.y+e.delta.y*18,0,Mathf.Max(0,h-view.height));
                e.Use();
            }
            if(e.type==EventType.Repaint)
            {
                GUI.BeginGroup(view);
                GUI.Label(new Rect(0,-hallItemScroll.y,746,h),hallDetail,hallDescription);
                GUI.EndGroup();
            }
            if(HallButton(new Rect(45,footer,401,58),"返回",HallBlue,Color.white))CloseHallDialog();
            if(HallButton(new Rect(462,footer,401,58),"前往备战",HallOrange,Color.white))Navigate(HallPage.Loadout);
        }
    }
}
