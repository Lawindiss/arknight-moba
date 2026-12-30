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
            if(hit)UiSound(text=="创建房间" || text=="加入房间" || text=="创建网页房间"?UiCue.Confirm:UiCue.Toggle);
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
            if(hit)UiSound(text=="创建房间" || text=="加入房间" || text=="创建网页房间"?UiCue.Confirm:UiCue.Toggle);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hover=GUI.enabled && r.Contains(Event.current.mousePosition);
            if(active || hover)DeployFill(r,active?Signal:Cobalt);
            GUI.Label(r,text,active?depButton:depAction);
            return hit;
        }

        bool TrialButton(Rect area,string id,string title)
        {
            float size=Mathf.Min(30,Mathf.Min(area.height-4,area.width*.27f));
            string caption=area.width>=84?title+"试炼":title;
            var portrait=media?.Icon(id);
            if(portrait==null || area.width<73)return DeckTab(area,title);
            if(area.width<100)size=Mathf.Min(size,area.width-65);
            bool hit=GUI.Button(area,GUIContent.none,GUIStyle.none);
            if(hit)UiSound(UiCue.Confirm);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hover=GUI.enabled && area.Contains(Event.current.mousePosition);
            DeployFill(area,hover?Muted:PrtsGrey);
            GUI.DrawTexture(new Rect(area.x+2,area.center.y-size*.5f,size,size),portrait,ScaleMode.ScaleAndCrop);
            GUI.Label(new Rect(area.x+size+3,area.y,area.width-size-4,area.height),caption,prTab);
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
            InitPrts();
            float edge=Mathf.Clamp(width*.03f,9,52);
            float w=width-edge*2,top=narrow?80:52;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(DrawPlanEntry86(width,height,edge))return;
#endif
            PrtsGround(width,height);
            DeployFill(new Rect(0,0,width,top-11),PrtsBlack);
            TerminalLine(new Vector2(width*.44f,41),new Vector2(width*.47f,0),68,new Color(1,1,1,.05f));
            GUI.Label(new Rect(edge+1,0,59,40),"PRTS",prLogo);
            DeployFill(new Rect(edge,top-9,50,2),PrtsCyan);
            GUI.Label(new Rect(edge+62,0,113,40),"干员编成",depTitle);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Reserve the alias/back area even at 4:3 or narrow window widths.
            float start258=edge+146;
            float room258=w-(narrow?129:Mathf.Min(285,w*.39f)+137)-152;
            if(width>=760 && height>=420 && Ready86() && !TouchInterface)
            {
                float plans258=Mathf.Clamp((room258-6)*.53f,68,106);
                if(PrtsButton(new Rect(start258,7,plans258,28),plans258<93?"配装":"装备 / 配装"))
                {
                    GUI.FocusControl(null);
                    if(!Open86())notice="暂未读取到完整的本机配装目录";
                    return;
                }
                start258+=plans258+6;room258-=plans258+6;
            }
            if(room258>=45 && PrtsButton(new Rect(start258,7,Mathf.Min(room258,100),28),
                room258<71?"公告":"版本公告"))
            {
                OpenBalanceBulletin258();
                return;
            }
#else
            if(width>=780)GUI.Label(new Rect(edge+164,3,137,40),"//   OPERATOR SELECTION",prSub);
#endif
            float buttons=narrow?w:Mathf.Min(285,w*.39f);
            float x=narrow?edge:width-edge-buttons,step=buttons/3,by=narrow?39:7;
            var back=new Rect(narrow?width-edge-129:x-137,6,129,29);
            if(GUI.Button(back,GUIContent.none,GUIStyle.none)){
#if UNITY_STANDALONE_WIN
                standardRequested92=false;
#endif
                UiSound(UiCue.Back);ReturnToTerminal();return;
            }
            if(back.Contains(Event.current.mousePosition))DeployFill(back,PrtsGrey);
            GUI.Label(new Rect(back.x+5,back.y,72,29),terminalAlias??"博士",prName);
            GUI.Label(new Rect(back.x+78,back.y,50,29),"返回登录",prThin);
            if(PrtsButton(new Rect(x,by,step-2,28),webSetup?"返回本机":"网页联机",webSetup))
            {
                options.scrim=null;
                webSetup=!webSetup;
                deploymentSetup=webSetup;
                setupScroll=Vector2.zero;
                notice="";
                GUI.FocusControl(null);
            }
            if(PrtsButton(new Rect(x+step,by,step-2,28),deploymentSetup?"返回编成":"部署选项",deploymentSetup && !webSetup))
            {
                deploymentSetup=!deploymentSetup;
                if(!deploymentSetup)options.scrim=null;
                GUI.FocusControl(null);
                if(deploymentSetup && localMatch==null && System.IO.Directory.Exists(MapFolder))EnsureLocalEngine();
            }
            if(PrtsButton(new Rect(x+2*step,by,step,28),PcSettingsSupported && !TouchInterface?"终端设置":"操作设置")){GUI.FocusControl(null);OpenPcSettings();}
            if(catalog==null){GUI.Label(new Rect(edge,top,w,64),notice,depText);return;}
            var roster=frontCatalog??catalog;
            ContentEntry chosen=null;
            foreach(var hero in roster.heroes)
                if(hero.id==options.hero){chosen=hero;break;}

            float footer=height-(narrow?76:49);
            float mapsY=footer-(narrow?44:53),supportH=42;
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
                    float profile=Mathf.Clamp(w*.33f,210,415);
                    DrawRosterBrowser(new Rect(edge,top,w-profile-12,body.height),roster);
                    DrawDeployProfile(new Rect(body.xMax-profile,top,profile,supportY+supportH-top),chosen);
                }
            }
            DrawDeploySupport(new Rect(edge,supportY,narrow||deploymentSetup?w:w-Mathf.Clamp(w*.33f,210,415)-12,supportH));
            DrawMapChoices(new Rect(edge,mapsY,w,footer-mapsY-8),catalog);
            DeployFill(new Rect(0,footer,width,height-footer),PrtsBlack);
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
#if UNITY_STANDALONE_WIN
            bool show92=CanSelectStandard92;
            if(!show92 || options.map!=Sanctuary92.Id)standardRequested92=false;
#endif
            int n=Mathf.Min(3,catalog.maps.Length);
            if(n==0)return;
            float label=area.width>=610?71:0;
            if(label>0)GUI.Label(new Rect(area.x,area.y,label-3,area.height),"作战区域",prName);
            float step=(area.width-label+6)/n;
            bool overflow=true;
            for(int i=0;i<n;i++)if(catalog.maps[i].id==options.map)overflow=false;
            for(int i=0;i<n;i++)
            {
                var map=catalog.maps[i];
                if(overflow && i==n-1)
                    foreach(var entry in catalog.maps)if(entry.id==options.map){map=entry;break;}
                var r=new Rect(area.x+label+i*step,area.y,step-6,area.height);
#if UNITY_STANDALONE_WIN
                if(show92 && map.id==Sanctuary92.Id){DrawSanctuary92(r);continue;}
#endif
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){
                    options.map=map.id;notice="";
#if UNITY_STANDALONE_WIN
                standardRequested92=false;
#endif
                    UiSound(UiCue.Select);
                    if(map.teamSize!=5)options.scrim=null;
                }
                if(Event.current.type!=EventType.Repaint)continue;
                bool active=map.id==options.map;
                bool hover=r.Contains(Event.current.mousePosition);
                DeployFill(r,PrtsBlack);
                string skin=map.id==DuelArt220.Id?DuelArt220.Choice:null;
                string key=skin==null?map.id:DuelArt220.Preview(skin);
                if(!mapThumbnails.TryGetValue(key,out var texture))
                    mapThumbnails[key]=texture=skin!=null?Resources.Load<Texture2D>(key):
                        Resources.Load<Texture2D>("Relief/"+map.id+"/Surface")??Resources.Load<Texture2D>("Arenas/"+map.id);
                if(texture!=null)
                {
                    GUI.DrawTexture(r,texture,ScaleMode.ScaleAndCrop);
                    PrtsShade(r,PrtsBlack,true);
                    DeployFill(r,new Color(0,0,0,.23f));
                }
                if(active||hover)PrtsFrame(r,active?PrtsCyan:Card,1.6f);
                string name=map.id=="sanctuary-forest-185"?"圣堂遗迹 · 堕落大教堂":skin!=null?DuelArt220.Title(skin):map.name;
                GUI.Label(new Rect(r.x+9,r.y+3,r.width-12,r.height*.4f),"AREA  /  0"+(i+1)+"    "+map.teamSize+"V"+map.teamSize,prSub);
                GUI.Label(new Rect(r.x+9,r.y+r.height*.4f,r.width-14,r.height*.55f),name,prName);
                if(active && r.width>161)
                {
                    var stamp=new Rect(r.xMax-34,r.center.y-7,26,14);
                    DeployFill(stamp,PrtsCyan);GUI.Label(stamp,"已选",prTag);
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
            public Texture2D skillIcon;
        }
        readonly Texture2D[] guardProfileIcons=new Texture2D[4];
        readonly List<ProfileLine> profileLines = new List<ProfileLine>(16);
        ContentEntry profileEntry;
        string profileKeys;
        Font profileFont;
        float profileWidth, profileHeight;

        void DrawDeployProfile(Rect area,ContentEntry hero)
        {
            DeployFill(area,PrtsBlack);
            if(hero==null)return;
            float portrait=Mathf.Clamp(area.height*.43f,40,216);
            var header=new Rect(area.x,area.y,area.width,portrait);
            FullArt(header,hero.id,true);
            PrtsShade(new Rect(area.x,area.y+portrait*.33f,area.width,portrait*.67f),PrtsBlack);
            var badge=new Rect(area.x+8,area.y+7,74,15);
            DeployFill(badge,PrtsBlack);
            DeployFill(new Rect(badge.x,badge.y,2,15),PrtsCyan);
            GUI.Label(badge,"PRTS  /  OP   "+RosterOrdinal(hero.id).ToString("00"),prTiny);
            var star=new Rect(area.xMax-28,area.y+7,20,20);
            if(GUI.Button(star,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Toggle);ToggleStar(hero.id);}
            if(Event.current.type==EventType.Repaint)Star(star,Starred(hero.id));
            float x=area.x+9;
            var icon=Event.current.type==EventType.Repaint?media?.Icon(hero.id):null;
            var pic=new Rect(x,header.yMax-46,34,34);
            if(icon!=null)GUI.DrawTexture(pic,icon,ScaleMode.ScaleAndCrop);
            PrtsFrame(pic,Line,.6f);
            depTitle.fontSize=17;
            GUI.Label(new Rect(x+41,pic.y,area.width-54,20),hero.name,depTitle);
            depTitle.fontSize=21;
            GUI.Label(new Rect(x+41,pic.y+20,area.width-54,15),hero.role,prAccent);
            float top=header.yMax;
            int items=Math.Min(6,hero.build?.Length??0);
            if(area.height>212 && items>0)
            {
                GUI.Label(new Rect(x,top,area.width-12,17),"系统推荐   /   装备顺序",prThin);
                float equipStep=(area.width-40)/Mathf.Max(1,items-1);
                if(Event.current.type==EventType.Repaint)
                for(int k=0;k<items;k++)
                {
                    var slot=new Rect(x+k*equipStep,top+18,21,21);
                    var tex=media?.Icon(hero.build[k]);
                    if(tex!=null)GUI.DrawTexture(slot,tex,ScaleMode.ScaleToFit);
                    PrtsFrame(slot,Muted,.6f);
                    if(k>0)GUI.Label(new Rect(slot.x-(equipStep-21),slot.y,equipStep-21,21),">",prTiny);
                }
                top+=44;
            }
            float tabWidth=area.width/3;
            for(int i=0;i<3;i++)
            {
                var r=new Rect(area.x+tabWidth*i,top,tabWidth,21);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Toggle);profileSection=i;dossierScroll=Vector2.zero;}
                bool active=profileSection==i;
                DeployFill(r,active?Card:r.Contains(Event.current.mousePosition)?Muted:PrtsGrey);
                if(active)DeployFill(new Rect(r.x,r.y,3,r.height),PrtsCyan);
                GUI.Label(r,ProfileTabs[i],active?prLight:prTab);
            }
            var view=new Rect(x-3,top+25,area.width-16,Mathf.Max(1,area.yMax-top-28));
            float textW=view.width-9;
            float total=MeasureProfile(hero,textW,LayoutKeys(hero.id,MouseScheme),GUI.skin.font);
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
                        DeployFill(new Rect(r.x,r.y,2,r.height),PrtsCyan);
                    }
                    float indent=5;
                    if(line.skillIcon!=null)
                    {
                        GUI.DrawTexture(new Rect(indent,r.y+2,17,17),line.skillIcon,ScaleMode.ScaleToFit);
                        indent+=21;
                    }
                    GUI.Label(new Rect(indent,r.y,textW-indent-4,r.height),line.text,line.heading?depWhiteSmall:prText);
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
        bool profileSolo258;
        float MeasureProfile(ContentEntry hero, float width, string keys, Font font)
        {
            bool solo=SoloProfile258;
            if (profileSolo258==solo && measuredSection==profileSection && profileEntry == hero && profileWidth == width && profileKeys == keys && profileFont == font)
                return profileHeight;
            profileSolo258=solo;
            measuredSection=profileSection;
            profileLines.Clear();
            float y = 0;
            void Label(string text, bool heading = false, Texture2D icon=null)
            {
                if (string.IsNullOrWhiteSpace(text)) return;
                GUIStyle style = heading ? depWhiteSmall : prText;
                var content = new GUIContent(text);
                float h = Mathf.Max(15, style.CalcHeight(content, width - 9)) + 3;
                if(icon!=null)h=Mathf.Max(h,21);
                profileLines.Add(new ProfileLine { text = content, bounds = new Rect(0, y, width, h), heading = heading, skillIcon=icon });
                y += h + 3;
            }
            if (profileSection==2 && hero.recommended?.Length > 0)
            { Label("推荐装备", true); Label(string.Join(" · ", hero.recommended)); }
            if (profileSection==1 && hero.talents?.Length > 0)
            {
                Label("天赋", true);
                foreach (string talent in hero.talents) Label(NearlText258(hero,talent));
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(SoloProfile258 && Guide259.ExtraTalent(hero.id) is string extraRule)Label(extraRule);
#endif
            }
            for(int pos=0;profileSection==0 && pos<FourthSkill.Count(hero.id);pos++)
            {
                int i=FourthSkill.DisplaySlot(hero.id,pos);
                bool extra=i==FourthSkill.Slot;
                if(!extra && i>=(hero.skills?.Length??0))continue;
                var key=FourthSkill.FormatKey(keys.Length==7?keys[i]:FourthSkill.KeyChar(hero.id,keys=="QWE",i));
                Texture2D icon=null;
                if(hero.id=="talulah")
                {
                    if(guardProfileIcons[i]==null)guardProfileIcons[i]=Resources.Load<Texture2D>("SkillIcons/talulah_"+i);
                    icon=guardProfileIcons[i];
                }
                Label(key+"   "+DisplaySkillName(hero,i)+(extra && hero.id=="talulah"?"  · 自动成长":""),true,icon);
                if(extra)
                {
                    var tip=hero.fourthDescription;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    if(SoloProfile258)tip=Guide259.Skill(hero.id,i,tip);
#endif
                    Label(tip);
                }
                else if(i<(hero.skillDescriptions?.Length??0))Label(SkillDescription123(hero,i));
            }
            profileEntry = hero;
            profileWidth = width;
            profileKeys = keys;
            profileFont = font;
            return profileHeight = y;
        }

        void DrawDeploySupport(Rect area)
        {
            DeployFill(area,PrtsGrey);
            DeployFill(new Rect(area.x,area.y,2,area.height),PrtsCyan);
            float tile=Mathf.Min(area.height-8,(area.width-22)/9.7f);
            float slots=Mathf.Max(4,area.width-(tile+4)*2-(tile*.88f+4)*7-14);
            if(slots>72)
            {
                GUI.Label(new Rect(area.x+8,area.center.y-15,slots-10,17),"携带技能",prName);
                GUI.Label(new Rect(area.x+8,area.center.y,slots-10,16),"选择栏位后更换",prThin);
            }
            float start=area.x+slots;
            for(int i=0;i<2;i++)
            {
                var r=new Rect(start+i*(tile+4),area.center.y-tile*.5f,tile,tile);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){UiSound(UiCue.Toggle);supportSlot=i;}
                if(Event.current.type==EventType.Repaint)SpellTile(r,options.summons[i],KeyWord(LayoutKeys(options.hero,MouseScheme)[4+i]),supportSlot==i);
            }
            start+=(tile+4)*2+10;
            DeployFill(new Rect(start-8,area.y+6,.7f,area.height-12),Muted);
            float size=tile*.88f;
            for(int i=0;i<summonerIds.Length;i++)
            {
                var r=new Rect(start+i*(size+4),area.center.y-size*.5f,size,size);
                string id=summonerIds[i];
                if(GUI.Button(r,GUIContent.none,GUIStyle.none) && options.summons[1-supportSlot]!=id){UiSound(UiCue.Select);options.summons[supportSlot]=id;}
                if(Event.current.type==EventType.Repaint)SpellTile(r,id,null,r.Contains(Event.current.mousePosition));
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
            if(click)UiSound(UiCue.Toggle);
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
                if(Application.isMobilePlatform)GUI.Label(Rule(2),"创建房间时使用以上规则。",depFine);
                else if(RuleSwitch(Rule(2),"海克斯模式   ·   创建时启用",webHexMode))webHexMode=!webHexMode;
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
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                code=DeckInput(roomCode,code,RoomInputLimit257E,"room-code");
#else
                code=DeckInput(roomCode,code,6,"room-code");
#endif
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
                    if(DeployButton(DeployCell(new Rect(0,mapY+35,view.width,0),i,cols,33),catalog.maps[i].id==DuelArt220.Id?DuelArt220.Title(DuelArt220.Choice):catalog.maps[i].name,selected:catalog.maps[i].id==options.map))
                    {
                        options.map=catalog.maps[i].id;
#if UNITY_STANDALONE_WIN
                        standardRequested92=false;
#endif
                        if(catalog.maps[i].teamSize!=5)options.scrim=null;
                    }
            }
            GUI.EndScrollView();
        }

        void DrawDeployActions(Rect area,bool narrow)
        {
            float h=narrow?29:area.height;
            bool showHex=!narrow && !webSetup && !Application.isMobilePlatform;
            float step=narrow?area.width/3:Mathf.Min(126,area.width*(showHex?.113f:.146f));
            Rect Tool(int index)=>new Rect(area.x+index*step,area.y,step-2,h);
            if(PrtsButton(Tool(0),"对局回放") && EnsureLocalEngine())OpenLibrary();
            if(PrtsButton(Tool(1),"地图工作室") && EnsureLocalEngine())OpenWorkshop();
            if(PrtsButton(Tool(2),"C# 训练"))LaunchRulesPreview();
            if(showHex && PrtsButton(Tool(3),"海克斯",true))LaunchHex254();
            float primary=narrow?area.width*(webSetup?.56f:.44f):Mathf.Clamp(area.width*.245f,145,270);
            float y=narrow?area.y+32:area.y;
            var start=new Rect(area.xMax-primary,y,primary,h);
            float altWidth=narrow?area.width-primary-5:Mathf.Min(webSetup?155:260,start.x-area.x-(showHex?4:3)*step-6);
            var alt=new Rect(start.x-altWidth-5,y,altWidth,h);
            if(webSetup)
            {
                if(DeckTab(alt,"创建网页房间") && !busy)StartCoroutine(Enter(true));
                if(PrtsButton(start,busy?"正在连接":"加入网页房间",true) && !busy)StartCoroutine(Enter(false));
            }
            else
            {
                float half=(alt.width-3)*.5f;
                var left=new Rect(alt.x,y,half,h);
                var right=new Rect(alt.x+half+3,y,half,h);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(TrialButton(left,"theresis","特雷西斯"))OpenContracts35(false);
                if(TrialButton(right,"duke234","血魔大君"))OpenContracts35(true);
#else
                if(TrialButton(left,"theresis","特雷西斯")){options.scrim=null;LaunchDeployment(true);}
                if(TrialButton(right,"duke234","血魔大君")){options.scrim=null;LaunchDeployment(true,dukeTrial:true);}
#endif
                string action=options.scrim?.Length==10?"单机 5v5 演习":options.training?"开始训练":options.draft?"开始禁选":"开始演习";
                if(PrtsButton(start,action,true)){options.hexMode=false;LaunchDeployment(false);}
            }
        }
    }
}
