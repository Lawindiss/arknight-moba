using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        const string RosterSearch = "deployment-operator-search";
        static readonly string[] RosterRoles = { "全部", "战士", "重装", "狙击", "术师", "辅助", "特种", "先锋", "打野" };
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
            rosterRole = 0;
            rosterQuery = "";
            selectScroll = Vector2.zero;
            // May also be called from a coroutine outside OnGUI.
            if(rosterSearchControl!=0 && GUIUtility.keyboardControl==rosterSearchControl)
                GUIUtility.keyboardControl=0;
            rosterSearchControl=0;
        }

        // Roles are authored descriptions. Hybrid operators should appear in
        // each applicable group, including both spellings of the caster role.
        static bool RosterHasRole(string role, int group)
        {
            if(group == 0) return true;
            if(string.IsNullOrEmpty(role)) return false;
            switch(RosterRoles[group])
            {
                case "战士": return role.Contains("战士") || role.Contains("近卫");
                case "术师": return role.Contains("术师") || role.Contains("术士") ||
                                   role.Contains("法师") || role.StartsWith("源石技艺 ·",StringComparison.Ordinal);
                case "特种": return role.Contains("特种") || role.Contains("刺客");
                default: return role.Contains(RosterRoles[group]);
            }
        }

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
            float searchWidth = Mathf.Clamp(area.width*.25f, 78, 156);
            var search = new Rect(area.xMax-searchWidth,area.y,searchWidth,area.height);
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

            float tabWidth=(area.width-searchWidth-6)/RosterRoles.Length;
            int tabSize=tabWidth<31?10:12;
            rosterName.fontSize=rosterSelected.fontSize=tabSize;
            DeployFill(new Rect(area.x,area.y,area.width-searchWidth-6,area.height),RosterInk);
            for(int i=0;i<RosterRoles.Length;i++)
            {
                var tab = new Rect(area.x+i*tabWidth, area.y,tabWidth,area.height);
                if(GUI.Button(tab,GUIContent.none,GUIStyle.none)) rosterRole=i;
                if(e.type!=EventType.Repaint)continue;
                if(rosterRole==i)DeployFill(tab,RosterGold);
                else if(tab.Contains(e.mousePosition))DeployFill(tab,RosterBlue);
                GUI.Label(tab,RosterRoles[i],rosterRole==i?rosterSelected:rosterName);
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
            float bar=area.height<175?23:27;
            DrawRosterFilters(new Rect(area.x,area.y,area.width,bar));
            FilterRoster(catalog.heroes);
            var view=new Rect(area.x,area.y+bar+6,area.width-10,Mathf.Max(1,area.height-bar-6));
            if(rosterMatches.Count==0)
            {
                DeployFill(view,Color.white);
                var reset=new Rect(view.center.x-54,view.center.y+2,108,24);
                GUI.Label(new Rect(view.x,reset.y-28,view.width,25),"没有匹配的干员",rosterSelected);
                if(GUI.Button(reset,GUIContent.none,GUIStyle.none))ResetRosterBrowser();
                DeployFill(reset,RosterInk);
                GUI.Label(reset,"清空筛选",rosterName);
                return;
            }

            const float gap=5;
            int columns=Mathf.Clamp(Mathf.FloorToInt((view.width+gap)/73),2,10);
            float step=(view.width+gap)/columns;
            float rows=Mathf.Max(1,Mathf.Round((view.height+gap)/(step*1.08f)));
            float stride=Mathf.Clamp((view.height+gap)/rows,Mathf.Max(62,step*.88f),step*1.24f);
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
                        notice=hero.id=="theresis"?"通关特雷西斯试炼后可部署":"该干员未开放普通选人";
                    else
                    {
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
            Color frame=chosen?RosterGold:hover?RosterBlue:RosterInk;
            var caption=new Rect(card.x,card.yMax-20,card.width,20);
            var image=new Rect(card.x,card.y,card.width,card.height-20);
            if(chosen || hover)
            {
                DeployFill(card,frame);
                image=new Rect(image.x+2,image.y+2,image.width-4,image.height-2);
            }
            DeployFill(image,chosen?new Color32(255,240,173,255):RosterSteel);
            var portrait=media?.Icon(hero.id);
            if(portrait!=null)GUI.DrawTexture(image,portrait,ScaleMode.ScaleAndCrop);
            if(hero.unavailable)
            {
                DeployFill(image,new Color(0.08f,0.11f,0.16f,.58f));
                var mark=new Rect(image.x,image.y,47,16);
                DeployFill(mark,RosterInk);
                GUI.Label(mark,hero.id=="theresis"?"试炼解锁":"未开放",rosterTag);
            }
            DeployFill(caption,frame);
            var style=chosen?rosterSelected:rosterName;
            style.fontSize=hero.name.Length>=6?Mathf.Clamp(Mathf.FloorToInt((card.width-2)/hero.name.Length),10,12):12;
            GUI.Label(caption,hero.name,style);
        }
    }
}
