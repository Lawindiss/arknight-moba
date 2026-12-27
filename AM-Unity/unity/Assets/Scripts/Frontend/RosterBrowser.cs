using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        const string RosterSearch = "deployment-operator-search";
        static readonly string[] RosterRoles = { "全部", "先锋", "近卫", "重装", "狙击", "术师", "医疗", "辅助", "特种" };
        static readonly Color RosterInk = new Color32(25,33,43,255);
        static readonly Color RosterGold = new Color32(255,218,54,255);
        static readonly Color RosterBlue = new Color32(35,81,231,255);
        static readonly Color RosterSteel = new Color32(200,209,218,255);
        static readonly Color RosterMuted = new Color32(92,105,119,255);

        readonly List<ContentEntry> rosterMatches = new List<ContentEntry>(40);
        ContentEntry[] rosterSource;
        int rosterRole, appliedRole;
        string rosterQuery = "", appliedQuery;
        GUIStyle rosterName, rosterSelected, rosterTag, rosterEdit, rosterHint, rosterThumb;
        int rosterSearchControl;

        void ResetRosterBrowser()
        {
            rosterRole = 0;starsOnly=false;rosterSource=null;
            rosterQuery = "";
            selectScroll = Vector2.zero;
            // May also be called from a coroutine outside OnGUI.
            if(rosterSearchControl!=0 && GUIUtility.keyboardControl==rosterSearchControl)
                GUIUtility.keyboardControl=0;
            rosterSearchControl=0;
        }

        // The 2.5.4 profession table assigns exactly one group per card.
        static bool RosterHasRole(string role, int group) =>
            group==0 || (group>0 && group<RosterRoles.Length && role==RosterRoles[group]);

        void FilterRoster(ContentEntry[] entries)
        {
            if(rosterSource == entries && appliedQuery == rosterQuery && appliedRole == rosterRole) return;
            rosterSource = entries;
            appliedRole = rosterRole;
            appliedQuery = rosterQuery;
            string term = rosterQuery.Trim();
            rosterMatches.Clear();
            foreach(var hero in entries)
            {
                if(starsOnly && !Starred(hero.id))continue;
                if(!RosterHasRole(hero.role, rosterRole)) continue;
                if(term.Length != 0 && (hero.name ?? "").IndexOf(term,StringComparison.OrdinalIgnoreCase) < 0 &&
                   (hero.id ?? "").IndexOf(term,StringComparison.OrdinalIgnoreCase) < 0 &&
                   (hero.role ?? "").IndexOf(term,StringComparison.OrdinalIgnoreCase) < 0) continue;
                rosterMatches.Add(hero);
            }
            selectScroll = Vector2.zero;
        }

        void PrepareRosterStyles()
        {
            if(rosterName != null) return;
            GUIStyle Centered(int size, Color color, bool bold = false)
            {
                var style = DeployStyle(size,color,bold);
                style.wordWrap = false;
                style.alignment = TextAnchor.MiddleCenter;
                return style;
            }
            rosterName = Centered(12,Color.white,true);
            rosterSelected = Centered(12,RosterInk,true);
            rosterTag = Centered(10,Color.white,true);
            rosterEdit = DeployStyle(12,RosterInk);
            rosterEdit.wordWrap = false;
            rosterEdit.focused.textColor = rosterEdit.hover.textColor = rosterEdit.active.textColor = RosterInk;
            rosterHint = DeployStyle(11,RosterMuted);
            rosterHint.wordWrap = false;
            rosterThumb = new GUIStyle(GUIStyle.none);
        }

        void DrawRosterFilters(Rect area)
        {
            float searchWidth = Mathf.Clamp(area.width*.18f, 64, 156);
            float allowance=area.width<435?0:56;
            var search = new Rect(area.xMax-searchWidth-(allowance>0?30:0),area.y,searchWidth,area.height);
            var e = Event.current;
            bool focused=GUI.GetNameOfFocusedControl()==RosterSearch;
            if(focused && e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape)
            {
                rosterQuery="";
                GUI.FocusControl(null);
                e.Use();
            }
            if(focused && e.type==EventType.MouseDown && !search.Contains(e.mousePosition))
                GUI.FocusControl(null);

            float tabWidth=(area.width-searchWidth-6-allowance)/RosterRoles.Length;
            int tabSize=tabWidth<31?9:10;
            rosterName.fontSize=rosterSelected.fontSize=tabSize;
            DeployFill(new Rect(area.x,area.y,area.width-searchWidth-6-allowance,area.height),RosterInk);
            for(int i=0;i<RosterRoles.Length;i++)
            {
                var tab = new Rect(area.x+i*tabWidth, area.y,tabWidth,area.height);
                if(GUI.Button(tab,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Toggle);rosterRole=i;}
                if(e.type!=EventType.Repaint)continue;
                if(rosterRole==i){DeployFill(tab,Card);DeployFill(new Rect(tab.x,tab.yMax-2,tab.width,2),PrtsCyan);}
                else if(tab.Contains(e.mousePosition))DeployFill(tab,RosterBlue);
                GUI.Label(tab,RosterRoles[i],rosterRole==i?rosterSelected:rosterName);
            }
            if(allowance>0)
            {
                var star=new Rect(search.x-26,area.y,22,area.height);
                if(GUI.Button(star,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Toggle);starsOnly=!starsOnly;rosterSource=null;}
                if(e.type==EventType.Repaint)Star(star,starsOnly);
            }
            DeployFill(search,Color.white);
            DeployFill(new Rect(search.x,search.yMax-2,search.width,2),focused?RosterBlue:RosterSteel);
            var input = new Rect(search.x+6,search.y,search.width-27,search.height-2);
            GUI.SetNextControlName(RosterSearch);
            rosterQuery=GUI.TextField(input,rosterQuery,30,rosterEdit);
            rosterSearchControl=GUI.GetNameOfFocusedControl()==RosterSearch?GUIUtility.keyboardControl:0;
            if(rosterQuery.Length==0)
            {
                if(!focused && e.type==EventType.Repaint)
                    GUI.Label(input,"搜索干员",rosterHint);
            }
            else
            {
                var clear = new Rect(search.xMax-21,search.y,21,search.height);
                if(GUI.Button(clear,GUIContent.none,GUIStyle.none))
                {
                    rosterQuery="";
                    GUI.FocusControl(null);
                }
                if(e.type==EventType.Repaint)GUI.Label(clear,"×",rosterSelected);
            }
        }

        void DrawRosterBrowser(Rect area, MatchCatalog catalog)
        {
            PrepareRosterStyles();
            float bar=area.height<175?21:23;
            DrawRosterFilters(new Rect(area.x,area.y,area.width,bar));
            FilterRoster(catalog.heroes);
            if(area.width>=435 && Event.current.type==EventType.Repaint)
                GUI.Label(new Rect(area.xMax-30,area.y,30,bar),rosterMatches.Count+"/"+catalog.heroes.Length,prTag);
            var view=new Rect(area.x,area.y+bar+6,area.width-10,Mathf.Max(1,area.height-bar-6));
            if(rosterMatches.Count==0)
            {
                DeployFill(view,Color.white);
                var reset=new Rect(view.center.x-54,view.center.y+2,108,24);
                GUI.Label(new Rect(view.x,reset.y-28,view.width,25),"没有匹配的干员",rosterSelected);
                if(GUI.Button(reset,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Danger);ResetRosterBrowser();}
                DeployFill(reset,RosterInk);
                GUI.Label(reset,"清空筛选",rosterName);
                return;
            }

            const float gap=5;
            int columns=Mathf.Clamp(Mathf.FloorToInt((view.width+gap)/80),2,8);
            float step=(view.width+gap)/columns;
            float rows=Mathf.Max(1,Mathf.Round((view.height+gap)/step));
            float stride=Mathf.Clamp((view.height+gap)/rows,Mathf.Max(62,step*.78f),step*1.24f);
            float total=((rosterMatches.Count+columns-1)/columns)*stride-gap;
            float max=Mathf.Max(0,total-view.height);
            DeployScroll(view,max,ref selectScroll,1);
            selectScroll.y=Mathf.Clamp(selectScroll.y,0,max);
            if(max>0.1f)
            {
                var track=new Rect(view.xMax+1,view.y,9,view.height);
                float thumb=Mathf.Min(track.height,Mathf.Max(18,track.height*track.height/total));
                rosterThumb.fixedHeight=thumb;
                selectScroll.y=GUI.VerticalSlider(track,selectScroll.y,0,max,GUIStyle.none,rosterThumb);
                DeployFill(new Rect(track.x+4,track.y,2,view.height),RosterSteel);
                DeployFill(new Rect(track.x+2,track.y+(track.height-thumb)*selectScroll.y/max,5,thumb),RosterInk);
            }
            selectScroll=GUI.BeginScrollView(view,selectScroll,new Rect(0,0,view.width,total),false,false,GUIStyle.none,GUIStyle.none);
            for(int i=0;i<rosterMatches.Count;i++)
            {
                var hero=rosterMatches[i];
                var r=new Rect(i%columns*step,i/columns*stride,step-gap,stride-gap);
                // Register all controls in stable order even while dragging the list.
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))
                {
                    if(hero.unavailable)
                        notice=hero.id=="theresis"?"通关特雷西斯试炼后可部署":hero.id=="duke234"?"通关血魔大君试炼后可部署":"该干员未开放普通选人";
                    else
                    {
                        UiSound(UiCue.Select);
                        options.hero=hero.id;
                        dossierScroll=Vector2.zero;
                        notice="";
                    }
                }
                if(Event.current.type!=EventType.Repaint || !DeploymentRowVisible(r,selectScroll.y,view.height))continue;
                DrawRosterPortrait(r,hero);
            }
            GUI.EndScrollView();
        }

        void DrawRosterPortrait(Rect card, ContentEntry hero)
        {
            bool chosen=hero.id==options.hero;
            bool hover=!hero.unavailable && card.Contains(Event.current.mousePosition);
            DeployFill(card,chosen?PrtsCyan:PrtsPale);
            var portrait=media?.Icon(hero.id);
            if(Application.isMobilePlatform)
            {
                if(portrait!=null)GUI.DrawTexture(card,portrait,ScaleMode.ScaleAndCrop);
                PrtsShade(new Rect(card.x,card.y+card.height*.43f,card.width,card.height*.57f),PrtsBlack);
                DeployFill(new Rect(card.x,card.yMax-11,card.width,11),PrtsBlack);
            }
            else
            {
                // Native square portraits need the entire face. Keep both
                // captions in their own strip, outside the picture.
                var photo=new Rect(card.x,card.y,card.width,card.height-16);
                if(portrait!=null)GUI.DrawTexture(photo,portrait,ScaleMode.ScaleToFit);
                DeployFill(new Rect(card.x,photo.yMax,card.width,16),PrtsBlack);
            }
            var number=new Rect(card.x,card.y,14,10);
            DeployFill(number,PrtsBlack);
            GUI.Label(number,RosterOrdinal(hero.id).ToString("00"),prTiny);
            if(hero.unavailable)
            {
                var mark=new Rect(card.xMax-49,card.y,49,11);
                DeployFill(mark,PrtsBlack);
                var prev=GUI.color;GUI.color=Signal;
                GUI.Label(mark,hero.id=="theresis"||hero.id=="duke234"?"通关试炼解锁":"暂未开放",prTiny);
                GUI.color=prev;
            }
            if(chosen)
            {
                DeployFill(new Rect(card.xMax-15,card.y,15,15),PrtsCyan);
                var center=new Vector2(card.xMax-8,card.y+8);
                // IMGUI scroll groups clip transformed lines in parent coordinates.
                for(int j=0;j<4;j++)DeployFill(new Rect(center.x-4+j,center.y-1+j,1.7f,1.7f),Ink);
                for(int j=0;j<6;j++)DeployFill(new Rect(center.x-1+j,center.y+2-j,1.7f,1.7f),Ink);
            }
            var style=chosen?prAccent:prName;
            if(!Application.isMobilePlatform)
            {
                float tag=card.width-hero.name.Length*8>=27?23:0;
                style.fontSize=Mathf.Clamp(Mathf.FloorToInt((card.width-7-tag)/hero.name.Length),8,10);
                GUI.Label(new Rect(card.x+4,card.yMax-16,card.width-6-tag,16),hero.name,style);
                style.fontSize=chosen?10:11;
                if(tag>0)GUI.Label(new Rect(card.xMax-tag,card.yMax-16,tag,16),hero.role,prThin);
            }
            else
            {
                style.fontSize=Mathf.Clamp(Mathf.FloorToInt((card.width-6)/hero.name.Length),8,10);
                GUI.Label(new Rect(card.x+4,card.yMax-27,card.width-6,16),hero.name,style);
                style.fontSize=chosen?10:11;
                GUI.Label(new Rect(card.x+4,card.yMax-13,card.width-7,13),hero.role,prThin);
            }
            if(chosen||hover)PrtsFrame(card,PrtsCyan,chosen?1.8f:1);
        }
    }
}
