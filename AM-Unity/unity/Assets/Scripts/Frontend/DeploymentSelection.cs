using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly string[] SupportNames = { "闪现", "点燃", "治疗", "疾跑", "屏障", "虚弱", "惩戒" };
        readonly Texture2D[] supportIcons = new Texture2D[7];
        static readonly Color Paper = new Color32(233,237,241,255);
        static readonly Color Card = new Color32(251,252,253,255);
        static readonly Color Ink = new Color32(25,33,43,255);
        static readonly Color Line = new Color32(197,206,215,255);
        GUIStyle depTitle,depHeading,depText,depFine,depWhite,depWhiteSmall,depButton;
        GUIStyle depAction,depActive,depTag,depTab,depInput,depHint;
        Vector2 dossierScroll, setupScroll;
        bool deploymentSetup, smallDossier, deployDragging;
        Vector2 deployPress;
        int supportSlot, dragPane, profileSection, measuredSection;
        readonly Dictionary<string, Texture2D> mapThumbnails = new Dictionary<string, Texture2D>();
        readonly string[] supportLabels = new string[2];
        readonly string[] supportChoices = new string[2];
        string supportKeys;
        static readonly string[] ProfileTabs={"技能","天赋","推荐装备"};

        static void DeployFill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        static GUIStyle DeployStyle(int size, Color color, bool bold = false)
        {
            var style = new GUIStyle(GUI.skin.label) {
                fontSize = size, alignment = TextAnchor.MiddleLeft, wordWrap = true,
                fontStyle = bold ? FontStyle.Bold : FontStyle.Normal,
                clipping = TextClipping.Clip, padding = new RectOffset(0, 0, 0, 0)
            };
            style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
            return style;
        }

        void DeploymentStyles()
        {
            PrepareTerminalStyles();
            if (depText != null) return;
            depTitle = TerminalText(21,Color.white,true);
            depHeading = TerminalText(14,Ink,true);
            depText = DeployStyle(12,Ink);
            depFine = TerminalText(11,Muted);
            depWhite = TerminalText(13,Color.white,true);
            depWhiteSmall = TerminalText(11,Ink,true);
            depButton = TerminalText(12,Ink,true,TextAnchor.MiddleCenter);
            depAction = TerminalText(12,Color.white,true,TextAnchor.MiddleCenter);
            depActive = TerminalText(12,Cobalt,true,TextAnchor.MiddleCenter);
            depTag = TerminalText(10,new Color32(192,206,221,255),true);
            depTab = TerminalText(11,Muted,true,TextAnchor.MiddleCenter);
            depInput = TerminalText(13,Ink);
            depInput.padding = new RectOffset(8,8,2,2);
            depHint = TerminalText(11,new Color32(163,56,26,255),true);
        }

        bool DeployButton(Rect r,string text,bool primary=false,bool selected=false)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hover=GUI.enabled && r.Contains(Event.current.mousePosition);
            bool active=primary || selected;
            DeployFill(r,active || hover?Cobalt:Line);
            if(!active)DeployFill(new Rect(r.x+1,r.y+1,r.width-2,r.height-2),Card);
            GUI.Label(r,text,active?depAction:hover?depActive:depButton);
            return hit;
        }

        bool DeckTab(Rect r,string text,bool active=false)
        {
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hover=GUI.enabled && r.Contains(Event.current.mousePosition);
            if(active || hover)DeployFill(r,active?Signal:Cobalt);
            GUI.Label(r,text,active?depButton:depAction);
            return hit;
        }

        string DeckInput(Rect area,string value,int length,string id)
        {
            bool focus=GUI.GetNameOfFocusedControl()==id;
            DeployFill(area,Paper);
            DeployFill(new Rect(area.x,area.yMax-1,area.width,1),focus?Cobalt:Line);
            GUI.SetNextControlName(id);
            return GUI.TextField(area,value,length,depInput);
        }

        void DeployScroll(Rect area, float maxOffset, ref Vector2 scroll, int pane)
        {
            if (!Input.touchSupported) return;
            var e = Event.current;
            if (e.type == EventType.MouseDown && area.Contains(e.mousePosition))
            {
                dragPane = pane;
                deployPress = e.mousePosition;
                deployDragging = false;
            }
            if (dragPane != pane) return;
            if (e.type == EventType.MouseDrag && (deployDragging || Mathf.Abs(e.mousePosition.y - deployPress.y) >= 6))
            {
                deployDragging = true;
                scroll.y = Mathf.Clamp(scroll.y - e.delta.y, 0, Mathf.Max(0, maxOffset));
                GUIUtility.hotControl = 0;
                e.Use();
            }
            else if (e.type == EventType.MouseUp && deployDragging)
            {
                dragPane = 0;
                deployDragging = false;
                e.Use();
            }
        }

        static Rect DeployCell(Rect area, int index, int columns, float rowHeight)
        {
            float step = (area.width + 5) / columns;
            return new Rect(area.x + index % columns * step, area.y + index / columns * rowHeight, step - 5, rowHeight - 4);
        }

        void DrawDeployment(float width,float height)
        {
            DeploymentStyles();
            var catalog=localMatch?.Catalog??frontCatalog;
            bool narrow=width<620;
            float edge=Mathf.Clamp(width*.025f,9,42);
            float w=width-edge*2,top=narrow?80:57;
            DeployFill(new Rect(0,0,width,height),Paper);
            DeployFill(new Rect(0,0,width,top-10),Ink);
            DeployFill(new Rect(edge,10,4,25),Signal);
            GUI.Label(new Rect(edge+11,0,129,44),"干员编成",depTitle);
            if(width>=760)GUI.Label(new Rect(edge+114,2,126,44),"SQUAD   /   01",depTag);
            float buttons=narrow?w:Mathf.Min(311,w*.45f);
            float x=narrow?edge:width-edge-buttons,step=buttons/3,by=narrow?39:9;
            var back=new Rect(narrow?width-edge-130:x-146,7,130,30);
            if(GUI.Button(back,GUIContent.none,GUIStyle.none)){ReturnToTerminal();return;}
            if(back.Contains(Event.current.mousePosition))DeployFill(back,Cobalt);
            GUI.Label(new Rect(back.x+5,back.y,70,30),terminalAlias??"博士",depWhite);
            GUI.Label(new Rect(back.x+76,back.y,56,30),"返回登录",depTag);
            if(DeckTab(new Rect(x,by,step-2,28),webSetup?"返回本机":"网页联机",webSetup))
            {
                options.scrim=null;
                webSetup=!webSetup;
                deploymentSetup=webSetup;
                setupScroll=Vector2.zero;
                notice="";
                GUI.FocusControl(null);
            }
            if(DeckTab(new Rect(x+step,by,step-2,28),deploymentSetup?"返回编成":"部署选项",deploymentSetup && !webSetup))
            {
                deploymentSetup=!deploymentSetup;
                if(!deploymentSetup)options.scrim=null;
                GUI.FocusControl(null);
                if(deploymentSetup && localMatch==null && System.IO.Directory.Exists(MapFolder))EnsureLocalEngine();
            }
            if(DeckTab(new Rect(x+2*step,by,step,28),"操作设置")){GUI.FocusControl(null);ShowControls();}
            if(catalog==null){GUI.Label(new Rect(edge,top,w,64),notice,depText);return;}
            var roster=frontCatalog??catalog;
            ContentEntry chosen=null;
            foreach(var hero in roster.heroes)
                if(hero.id==options.hero){chosen=hero;break;}

            float footer=height-(narrow?76:53);
            float mapsY=footer-(narrow?48:55),supportH=width<480?71:49;
            float supportY=mapsY-supportH-7;
            var body=new Rect(edge,top,w,Mathf.Max(38,supportY-top-9));
            if(deploymentSetup)DrawDeployOptions(body,catalog);
            else
            {
                if(narrow)
                {
                    if(DeployButton(new Rect(edge,top,w,27),smallDossier?"返回干员列表":"查看档案   /   "+chosen?.name))
                        smallDossier=!smallDossier;
                    body.yMin+=32;
                    if(smallDossier)DrawDeployProfile(body,chosen);
                    else DrawRosterBrowser(body,roster);
                }
                else
                {
                    float profile=Mathf.Clamp(w*.305f,219,392);
                    DrawRosterBrowser(new Rect(edge,top,w-profile-12,body.height),roster);
                    DrawDeployProfile(new Rect(body.xMax-profile,top,profile,body.height),chosen);
                }
            }
            DrawDeploySupport(new Rect(edge,supportY,w,supportH));
            DrawMapChoices(new Rect(edge,mapsY,w,footer-mapsY-8),catalog);
            DeployFill(new Rect(0,footer,width,height-footer),Ink);
            DrawDeployActions(new Rect(edge,footer+7,w,height-footer-14),narrow);
            if(!string.IsNullOrEmpty(notice))
            {
                var hint=new Rect(edge,body.yMax-29,w,28);
                DeployFill(hint,new Color32(255,239,204,253));
                DeployFill(new Rect(hint.x,hint.y,3,hint.height),Signal);
                GUI.Label(new Rect(hint.x+10,hint.y,w-18,28),notice,depHint);
            }
        }

        void DrawMapChoices(Rect area,MatchCatalog catalog)
        {
            int n=Mathf.Min(3,catalog.maps.Length);
            if(n==0)return;
            float label=area.width>=610?99:0;
            if(label>0)GUI.Label(new Rect(area.x+10,area.y,label-12,area.height),"作战区域",depHeading);
            float step=(area.width-label+6)/n;
            bool overflow=true;
            for(int i=0;i<n;i++)if(catalog.maps[i].id==options.map)overflow=false;
            for(int i=0;i<n;i++)
            {
                var map=catalog.maps[i];
                if(overflow && i==n-1)
                    foreach(var entry in catalog.maps)if(entry.id==options.map){map=entry;break;}
                var r=new Rect(area.x+label+i*step,area.y,step-6,area.height);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                    options.map=map.id;notice="";
                    if(map.teamSize!=5)options.scrim=null;
                }
                if(Event.current.type!=EventType.Repaint)continue;
                bool active=map.id==options.map;
                bool hover=r.Contains(Event.current.mousePosition);
                DeployFill(r,active?Cobalt:hover?Ink:Card);
                if(!mapThumbnails.TryGetValue(map.id,out var texture))
                    mapThumbnails[map.id]=texture=Resources.Load<Texture2D>("Relief/"+map.id+"/Surface")??Resources.Load<Texture2D>("Arenas/"+map.id);
                float offset=9;
                if(texture!=null && r.width>135)
                {
                    GUI.DrawTexture(new Rect(r.x+3,r.y+3,r.height-6,r.height-6),texture,ScaleMode.ScaleAndCrop);
                    offset=r.height+6;
                }
                string name=map.id=="sanctuary-forest-185"?"圣堂遗迹 · 堕落大教堂":map.id=="prts-duel149h"?"机关直道":map.name;
                GUI.Label(new Rect(r.x+offset,r.y+2,r.width-offset-4,r.height*.54f),name,hover||active?depWhite:depHeading);
                GUI.Label(new Rect(r.x+offset,r.y+r.height*.50f,r.width-offset-2,r.height*.46f),
                    map.teamSize==1?"1 v 1":map.teamSize==5?"5 v 5":"自定义",hover||active?terminalWhiteSmall:depFine);
                if(active && r.width>141)
                {
                    var p=new Vector2(r.xMax-17,r.center.y);
                    TerminalLine(p+new Vector2(-6,0),p+new Vector2(-2,4),2,Signal);
                    TerminalLine(p+new Vector2(-2,4),p+new Vector2(6,-5),2,Signal);
                }
            }
        }

        // Keep a one-pixel edge as scroll views snap to the device pixel grid.
        static bool DeploymentRowVisible(Rect row, float top, float height) =>
            row.yMax > top - 1 && row.yMin < top + height + 1;


        struct ProfileLine
        {
            public GUIContent text;
            public Rect bounds;
            public bool heading;
        }
        readonly List<ProfileLine> profileLines = new List<ProfileLine>(16);
        ContentEntry profileEntry;
        string profileKeys;
        Font profileFont;
        float profileWidth, profileHeight;

        void DrawDeployProfile(Rect area,ContentEntry hero)
        {
            DeployFill(area,Card);
            if(hero==null)return;
            float portrait=Mathf.Clamp(area.height*.31f,57,106);
            var header=new Rect(area.x,area.y,area.width,portrait);
            DeployFill(header,Ink);
            var icon=Event.current.type==EventType.Repaint?media?.Icon(hero.id):null;
            if(icon!=null)GUI.DrawTexture(new Rect(area.xMax-portrait,area.y,portrait,portrait),icon,ScaleMode.ScaleAndCrop);
            DeployFill(new Rect(area.x,area.y,3,portrait),Signal);
            float x=area.x+11,usable=area.width-portrait-13;
            GUI.Label(new Rect(x,area.y+3,usable,portrait*.26f),"干员档案   /   FILE",depTag);
            depTitle.fontSize=Mathf.Clamp(Mathf.FloorToInt(usable/Mathf.Max(1,hero.name.Length)),13,21);
            GUI.Label(new Rect(x,area.y+portrait*.23f,usable,portrait*.43f),hero.name,depTitle);
            depTitle.fontSize=21;
            GUI.Label(new Rect(x,area.y+portrait*.66f,usable,portrait*.29f),hero.role,depTag);
            float tabWidth=area.width/3;
            for(int i=0;i<3;i++)
            {
                var r=new Rect(area.x+tabWidth*i,header.yMax,tabWidth,27);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){profileSection=i;dossierScroll=Vector2.zero;}
                bool active=profileSection==i;
                if(active || r.Contains(Event.current.mousePosition))
                    DeployFill(new Rect(r.x,r.yMax-2,tabWidth,2),active?Cobalt:Line);
                GUI.Label(r,ProfileTabs[i],active?depActive:depTab);
            }
            var view=new Rect(x-3,header.yMax+35,area.width-16,Mathf.Max(1,area.height-portrait-40));
            float textW=view.width-9;
            float total=MeasureProfile(hero,textW,SkillKeys,GUI.skin.font);
            view=DeckScrollTrack(view,total,ref dossierScroll,2);
            dossierScroll=GUI.BeginScrollView(view,dossierScroll,new Rect(0,0,textW,total),false,false,GUIStyle.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint)
            {
                if(profileLines.Count==0)GUI.Label(new Rect(5,0,textW-5,24),"暂无资料",depFine);
                foreach(var line in profileLines)
                {
                    var r=line.bounds;
                    if(!DeploymentRowVisible(r,dossierScroll.y,view.height))continue;
                    if(line.heading)
                    {
                        DeployFill(r,Paper);
                        DeployFill(new Rect(r.x,r.y,2,r.height),Cobalt);
                    }
                    GUI.Label(new Rect(5,r.y,textW-9,r.height),line.text,line.heading?depWhiteSmall:depText);
                }
            }
            GUI.EndScrollView();
        }

        static string ProfileSkillName(string name,int index)
        {
            if(string.IsNullOrEmpty(name) || name.StartsWith("Skill_",StringComparison.OrdinalIgnoreCase) || name=="Skill")
                return index==2?"终极技能":index==0?"第一技能":"第二技能";
            return name;
        }

        // The catalog replaces hero entries on reload. Cache only the current
        // entry's layout, including the selected key scheme and wrapping width.
        float MeasureProfile(ContentEntry hero, float width, string keys, Font font)
        {
            if (measuredSection==profileSection && profileEntry == hero && profileWidth == width && profileKeys == keys && profileFont == font)
                return profileHeight;
            measuredSection=profileSection;
            profileLines.Clear();
            float y = 0;
            void Label(string text, bool heading = false)
            {
                if (string.IsNullOrWhiteSpace(text)) return;
                GUIStyle style = heading ? depWhiteSmall : depText;
                var content = new GUIContent(text);
                float h = Mathf.Max(20, style.CalcHeight(content, width - 9)) + 6;
                profileLines.Add(new ProfileLine { text = content, bounds = new Rect(0, y, width, h), heading = heading });
                y += h + 3;
            }
            if (profileSection==2 && hero.recommended?.Length > 0)
            { Label("推荐装备", true); Label(string.Join(" · ", hero.recommended)); }
            if (profileSection==1 && hero.talents?.Length > 0)
            { Label("天赋", true); foreach (string talent in hero.talents) Label(talent); }
            for (int i = 0; profileSection==0 && i < (hero.skills?.Length ?? 0); i++)
            {
                Label((i < keys.Length ? keys[i] + "   " : "") + ProfileSkillName(hero.skills[i],i), true);
                if (i < (hero.skillDescriptions?.Length ?? 0)) Label(hero.skillDescriptions[i]);
            }
            profileEntry = hero;
            profileWidth = width;
            profileKeys = keys;
            profileFont = font;
            return profileHeight = y;
        }

        void DrawDeploySupport(Rect area)
        {
            DeployFill(area,Card);
            bool wrap=area.width<460;
            float label=area.width>=610?99:wrap?95:0;
            if(label>0)GUI.Label(new Rect(area.x+10,area.y,label-11,wrap?31:area.height),"召唤师技能",depHeading);
            float slotW=Mathf.Min(95,wrap?(area.width-label-12)*.5f:area.width*.13f);
            var keys=SummonKeys;
            for(int i=0;i<2;i++)
            {
                if(keys!=supportKeys || supportChoices[i]!=options.summons[i])
                {
                    supportChoices[i]=options.summons[i];
                    int index=Array.IndexOf(summonerIds,supportChoices[i]);
                    supportLabels[i]=keys[i]+"   "+(index<0?"":SupportNames[index]);
                }
                var r=new Rect(area.x+label+i*slotW,area.y+(wrap?3:8),slotW-3,wrap?26:33);
                if(DeployButton(r,supportLabels[i],selected:supportSlot==i))supportSlot=i;
            }
            supportKeys=keys;
            float start=wrap?area.x+4:area.x+label+2*slotW+7;
            float step=(area.xMax-start-3)/summonerIds.Length;
            for(int i=0;i<summonerIds.Length;i++)
            {
                string id=summonerIds[i];
                var r=new Rect(start+i*step,area.y+(wrap?32:4),step-2,wrap?36:area.height-8);
                bool taken=options.summons[1-supportSlot]==id;
                if(GUI.Button(r,GUIContent.none,GUIStyle.none) && !taken)options.summons[supportSlot]=id;
                if(Event.current.type!=EventType.Repaint)continue;
                bool active=options.summons[supportSlot]==id;
                if(active || !taken && r.Contains(Event.current.mousePosition))DeployFill(r,active?Ink:Paper);
                if(active)DeployFill(new Rect(r.x,r.yMax-2,r.width,2),Signal);
                var icon=supportIcons[i]??(supportIcons[i]=Resources.Load<Texture2D>("FrontEnd/"+id));
                bool inline=r.width>=71;
                float size=inline?28:r.height-16;
                if(icon!=null)GUI.DrawTexture(new Rect(inline?r.center.x-31:r.center.x-size/2,inline?r.center.y-size/2:r.y,size,size),icon,ScaleMode.ScaleToFit);
                var name=inline?new Rect(r.center.x+1,r.y,31,r.height):new Rect(r.x,r.yMax-17,r.width,16);
                GUI.Label(name,SupportNames[i],active?depAction:depTab);
                if(taken)DeployFill(r,new Color(1,1,1,.48f));
            }
        }

        GUIStyle deckScrollThumb;

        Rect DeckScrollTrack(Rect area,float total,ref Vector2 position,int pane)
        {
            float max=Mathf.Max(0,total-area.height);
            DeployScroll(area,max,ref position,pane);
            position.y=Mathf.Clamp(position.y,0,max);
            var view=area;
            view.width-=9;
            if(max<=.1f)return view;
            var track=new Rect(view.xMax,view.y,9,view.height);
            float thumb=Mathf.Min(track.height,Mathf.Max(18,track.height*track.height/total));
            if(deckScrollThumb==null)deckScrollThumb=new GUIStyle(GUIStyle.none);
            deckScrollThumb.fixedHeight=thumb;
            position.y=GUI.VerticalSlider(track,position.y,0,max,GUIStyle.none,deckScrollThumb);
            DeployFill(new Rect(track.x+4,track.y,2,track.height),Paper);
            DeployFill(new Rect(track.x+3,track.y+(track.height-thumb)*position.y/max,3,thumb),Muted);
            return view;
        }

        void OptionHeading(Rect r,string title,string caption)
        {
            DeployFill(r,Ink);
            DeployFill(new Rect(r.x,r.y,3,r.height),Signal);
            GUI.Label(new Rect(r.x+12,r.y,r.width-104,r.height),title,depWhite);
            GUI.Label(new Rect(r.xMax-92,r.y,90,r.height),caption,depTag);
        }

        bool RuleSwitch(Rect r,string title,bool state)
        {
            bool click=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return click;
            if(r.Contains(Event.current.mousePosition))DeployFill(r,Paper);
            DeployFill(new Rect(r.x,r.yMax-1,r.width,1),Paper);
            GUI.Label(new Rect(r.x+3,r.y,r.width-43,r.height),title,terminalInfo);
            var toggle=new Rect(r.xMax-36,r.center.y-7,31,14);
            DeployFill(toggle,state?Cobalt:Line);
            DeployFill(new Rect(toggle.x+(state?18:2),toggle.y+2,11,10),Color.white);
            return click;
        }

        static readonly string[] ScrimLanes={"上路","打野","中路","射手","辅助"};
        static readonly string[] ScrimLabels={"陈","歌蕾蒂娅","艾雅法拉","新约能天使","赛雷娅",
            "乌尔比安","缄默德克萨斯","逻各斯","黑","遥"};

        void DrawScrimSeats(float w,float h)
        {
            float step=(w-56)*.5f, row=(h-61)/5;
            GUI.Label(new Rect(9,34,37,23),"位置",depFine);
            GUI.Label(new Rect(46,34,step,23),"A   蓝方",depActive);
            GUI.Label(new Rect(46+step,34,step,23),"E   红方",depButton);
            for(int i=0;i<10;i++)
            {
                float y=57+row*(i%5);
                if(i<5)GUI.Label(new Rect(9,y,37,row-3),ScrimLanes[i],depFine);
                if(DeployButton(new Rect(46+step*(i/5),y,step-4,row-3),ScrimLabels[i],
                    selected:options.hero==Scrim.Heroes[i]))
                {
                    Scrim.Pick(options,i);
                    notice="";
                }
            }
        }

        void DrawMatchRules(float w,float half,float gap)
        {
            GUI.Label(new Rect(14,39,w-28,22),"所在阵营",depFine);

            if(DeployButton(new Rect(14,65,half,31),"A   蓝方",selected:options.team=="A"))options.team="A";
            if(DeployButton(new Rect(20+half,65,half,31),"E   红方",selected:options.team=="E"))options.team="E";
            Rect Rule(int row)=>new Rect(14,103+gap*row,w-28,gap);
            if(RuleSwitch(Rule(0),"禁选模式   BP",options.draft))options.draft=!options.draft;
            if(webSetup)
            {
                if(RuleSwitch(Rule(1),"使用 AI 补齐空位",webAI))webAI=!webAI;
                GUI.Label(Rule(2),"创建房间时使用以上规则。",depFine);
            }
            else
            {
                if(RuleSwitch(Rule(1),"训练模式",options.training))options.training=!options.training;
                if(RuleSwitch(Rule(2),"录制对局",options.record))options.record=!options.record;
            }
        }

        void DrawDeployOptions(Rect area, MatchCatalog catalog)
        {
            bool stack=area.width<595;
            float block=Mathf.Clamp(area.height,220,308);
            int cols=stack?2:3;
            float mapY=stack?2*block+10:block;
            float total=mapY+(catalog.maps.Length>3 ? 41+Mathf.CeilToInt((float)catalog.maps.Length/cols)*33 : 0);
            var view=DeckScrollTrack(area,total,ref setupScroll,3);
            float w=stack?view.width:(view.width-12)*.5f;
            setupScroll=GUI.BeginScrollView(view,setupScroll,new Rect(0,0,view.width,total),false,false,GUIStyle.none,GUIStyle.none);
            float gap=(block-115)/3;
            var a=new Rect(0,0,w,block);
            DeployFill(a,Card);
            bool scrim=options.scrim?.Length==10;
            OptionHeading(new Rect(0,0,w,33),scrim?"5v5  ·  AI 补位":"阵营与规则",webSetup?"MATCH  /  01":"");
            if(!webSetup && DeckTab(new Rect(w-109,2,107,29),scrim?"退出固定阵容":"5v5 固定阵容",scrim))
            {
                if(scrim)options.scrim=null;
                else Scrim.Pick(options,Math.Max(0,Array.IndexOf(Scrim.Heroes,options.hero)));
                notice="";
            }
            float half=(w-34)*.5f;
            if(scrim)DrawScrimSeats(w,block);
            else DrawMatchRules(w,half,gap);
            float x=stack?0:w+12,y=stack?block+10:0;
            DeployFill(new Rect(x,y,w,block),Card);
            OptionHeading(new Rect(x,y,w,33),webSetup?"网页联机":"局域网联机",webSetup?"WEB  /  02":"LAN  /  02");
            var input=new Rect(x+14,y+65,w-28,31);
            GUI.Label(new Rect(input.x,y+39,w-28,22),webSetup?"服务器地址":"房主地址",depFine);
            if(webSetup)
            {
                server=DeckInput(input,server,200,"room-server");
                GUI.Label(new Rect(input.x,input.yMax+9,w-28,21),"房间号",depFine);
                var roomCode=new Rect(input.x,input.yMax+34,w-28,31);
                code=DeckInput(roomCode,code,6,"room-code");
                if(code.Length==0 && GUI.GetNameOfFocusedControl()!="room-code")
                    GUI.Label(new Rect(roomCode.x+8,roomCode.y,w-43,31),"创建房间时可留空",depFine);
                GUI.Label(new Rect(input.x,y+block-42,w-28,28),"使用下方按钮创建或加入房间。",depFine);
            }
            else
            {
                GUI.Label(new Rect(input.x,input.yMax+9,w-28,42),"加入房间时填写房主的局域网 IP 地址。创建房间后，将本机地址告诉队友。",depText);
                hostAddress=DeckInput(input,hostAddress,128,"room-host");
                if(DeployButton(new Rect(input.x,y+block-52,half,37),"创建房间") && EnsureLocalEngine())OpenRoom(true);
                if(DeployButton(new Rect(input.x+half+6,y+block-52,half,37),"加入房间",true))OpenRoom(false);
            }

            if(catalog.maps.Length>3)
            {
                GUI.Label(new Rect(0,mapY+6,view.width,25),"全部地图",depHeading);
                for(int i=0;i<catalog.maps.Length;i++)
                    if(DeployButton(DeployCell(new Rect(0,mapY+35,view.width,0),i,cols,33),catalog.maps[i].name,selected:catalog.maps[i].id==options.map))
                    {
                        options.map=catalog.maps[i].id;
                        if(catalog.maps[i].teamSize!=5)options.scrim=null;
                    }
            }
            GUI.EndScrollView();
        }

        void DrawDeployActions(Rect area,bool narrow)
        {
            float h=narrow?29:area.height;
            float step=narrow?area.width/3:Mathf.Min(126,area.width*.165f);
            Rect Tool(int index)=>new Rect(area.x+index*step,area.y,step-2,h);
            if(DeckTab(Tool(0),"对局回放") && EnsureLocalEngine())OpenLibrary();
            if(DeckTab(Tool(1),"地图工作室") && EnsureLocalEngine())OpenWorkshop();
            if(DeckTab(Tool(2),"C# 训练"))LaunchRulesPreview();
            float primary=narrow?area.width*.56f:Mathf.Clamp(area.width*.245f,145,270);
            float y=narrow?area.y+32:area.y;
            var start=new Rect(area.xMax-primary,y,primary,h);
            float altWidth=narrow?area.width-primary-5:Mathf.Min(155,start.x-area.x-3*step-6);
            var alt=new Rect(start.x-altWidth-5,y,altWidth,h);
            if(webSetup)
            {
                if(DeckTab(alt,"创建网页房间") && !busy)StartCoroutine(Enter(true));
                if(TerminalPrimary(start,busy?"正在连接":"加入网页房间",true) && !busy)StartCoroutine(Enter(false));
            }
            else
            {
                if(DeckTab(alt,"特雷西斯试炼")){options.scrim=null;LaunchDeployment(true);}
                string action=options.scrim?.Length==10?"单机 5v5 演习":options.training?"开始训练":options.draft?"开始禁选":"开始演习";
                if(TerminalPrimary(start,action,true))LaunchDeployment(false);
            }
        }
    }
}
