#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;
namespace AshLan
{
    public sealed partial class LanClient
    {
        // No network, timers or UI polling in a match. Enter only after nickname and control setup.
        bool balanceChecked258, balanceShown258, balanceFailed258;
        int balanceEscapeFrame258=-1;
        BalanceReader258 bulletin258;
        string BalanceReadKey258 => "ash.pc.balance.read.v1."+Application.version+"."+BalanceArchive258.Version;
        bool OpenBalanceBulletin258()
        {
            if(balanceFailed258)return false;
            try
            {
                if(bulletin258==null)bulletin258=new BalanceReader258(BalanceArchive258.Payload,summonerIds);
                bulletin258.Reset();
                balanceShown258=true;
                GUI.FocusControl(null);
                GUIUtility.hotControl=0;
                return true;
            }
            catch(Exception ex)
            {
                balanceFailed258=true;
                Debug.LogWarning("Balance archive "+BalanceArchive258.Digest+" skipped. "+ex.Message);
                notice="本机版本公告暂不可用。";
                return false;
            }
        }
        void CloseBalanceBulletin258()
        {
            balanceShown258=false;
            balanceEscapeFrame258=Time.frameCount;
            GUIUtility.hotControl=0;
            GUI.FocusControl(null);
            UiSound(UiCue.Back);
            // Crashes or closing the game before acknowledgement must not suppress the notice.
            try {
                if(PlayerPrefs.GetInt(BalanceReadKey258,0)==0)
                {
                    PlayerPrefs.SetInt(BalanceReadKey258,1);
                    PlayerPrefs.Save();
                }
            }
            catch(PlayerPrefsException e){Debug.LogWarning("无法保存版本公告阅读状态。"+e.Message);}
        }
        bool ShowBalanceBulletin258(float width, float height)
        {
            if(!balanceChecked258&&!busy)
            {
                balanceChecked258=true;
                if(PlayerPrefs.GetInt(BalanceReadKey258,0)==0)OpenBalanceBulletin258();
            }
            if(!balanceShown258)return balanceEscapeFrame258==Time.frameCount;
            DeploymentStyles();InitPrts();
            PrtsGround(width,height);
            DeployFill(new Rect(0,0,width,height),new Color32(4,12,19,164));
            var old=GUI.matrix;
            var oldEnabled=GUI.enabled;
            var oldColor=GUI.color;
            GUI.matrix=Matrix4x4.identity; GUI.enabled=true; GUI.color=Color.white;
            try
            {
                var result=bulletin258.Draw();
                if(result==2)CloseBalanceBulletin258();
                else if(result==1)UiSound(UiCue.Toggle);
                return true;
            }
            finally
            {
                GUI.matrix=old;
                GUI.enabled=oldEnabled;
                GUI.color=oldColor;
            }
        }

        // Pixel-space type, measured columns, and clipped, scrollable detail.
        // Only the selected article is laid out. Layout is reused until the page or resolution changes.
        sealed class BalanceReader258
        {
            const float W=1120, H=676, Side=235, L=266, R=1086, TextW=R-L;
            static readonly Color32
                Ink=new Color32(26,37,47,255), Muted=new Color32(75,95,109,255),
                White=new Color32(255,255,255,255), Light=new Color32(215,228,233,255),
                Base=new Color32(17,27,37,255), Mid=new Color32(32,48,61,255),
                Line=new Color32(211,221,227,255), Paper=new Color32(239,244,247,255),
                Cyan=new Color32(44,214,247,255), Blue=new Color32(0,110,149,255),
                Dim=new Color32(157,181,192,255), Gray=new Color32(225,233,237,255);
            readonly JArray editions;
            readonly Dictionary<string,Texture2D> icons=new Dictionary<string,Texture2D>();
            readonly Dictionary<int,GUIStyle> fonts=new Dictionary<int,GUIStyle>();
            readonly List<Block> blocks=new List<Block>();
            readonly List<Rect> topics=new List<Rect>();
            struct Block
            {
                public float x,y,w,h; public Color32 color;
                public GUIStyle style; public GUIContent text; public Texture image;
            }
            int edition,topic,pageStart,layoutEdition=-1,layoutTopic=-1;
            float scale,ox,oy,scroll,docHeight,viewY,dragY,dragFrom;
            const float ViewEnd=605;
            const int Visible=5;
            JToken Version=>editions[edition];
            JArray Cards=>(JArray)Version["cards"];
            readonly string[] spellKeys;
            public BalanceReader258(string json,string[] spells)
            {
                spellKeys=spells;
                editions=JArray.Parse(json);
                if(editions.Count==0 || editions[0].Value<string>("version")!=BalanceArchive258.Version ||
                   editions.Any(x=>!(x["cards"] is JArray a)||a.Count==0))throw new FormatException("Empty archive");
            }
            public void Reset(){Select(0,0); pageStart=0;}
            void Select(int e,int t)
            {
                edition=e;topic=t;scroll=0;
                pageStart=Mathf.Clamp(pageStart,Mathf.Max(0,edition-Visible+1),edition);
                layoutTopic=-1;
            }
            static Color32 Tint(string k)
            {
                switch(k){
                    case "buff":return new Color32(3,124,91,255);
                    case "nerf":return new Color32(182,54,46,255);
                    case "fix":return new Color32(88,73,170,255);
                    case "effect":return new Color32(4,114,109,255);
                    case "trial":return new Color32(134,78,5,255);
                    default:return Blue;
                }
            }
            Rect Box(float x,float y,float w,float h)
            {
                return Rect.MinMaxRect(Mathf.Round(ox+x*scale),Mathf.Round(oy+y*scale),
                    Mathf.Round(ox+(x+w)*scale),Mathf.Round(oy+(y+h)*scale));
            }
            void Fill(float x,float y,float w,float h,Color32 c)=>DeployFill(Box(x,y,w,h),c);
            GUIStyle Font(int size,Color32 color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)
            {
                int key=(size<<12)|((int)align<<4)|(bold?2:0)|(wrap?1:0);
                if(!fonts.TryGetValue(key,out var font))
                {
                    font=DeployStyle(Mathf.Max(8,Mathf.RoundToInt(size*scale)),White,bold);
                    font.alignment=align;font.wordWrap=false;font.richText=false;
                    font.margin=new RectOffset(0,0,0,0);font.padding=new RectOffset(0,0,0,0);
                    fonts.Add(key,font);
                }
                // A layout block captures its own colour. Set it only before painting.
                return font;
            }
            static void Paint(Rect rect,GUIContent text,GUIStyle style,Color32 c)
            {
                if(Event.current.type!=EventType.Repaint)return;
                var old=GUI.contentColor;GUI.contentColor=c;
                style.Draw(rect,text,false,false,false,false);
                GUI.contentColor=old;
            }
            void Type(float x,float y,float w,float h,string text,int pt,Color32 c,bool bold=false,
                TextAnchor align=TextAnchor.MiddleLeft,bool wrap=false)
            {
                if(Event.current.type==EventType.Repaint)
                    Paint(Box(x,y,w,h),new GUIContent(wrap?Wrap(text,w,pt,bold):text),Font(pt,c,bold,align,wrap),c);
            }
            readonly Dictionary<(string,int,int,bool),string> wraps=new Dictionary<(string,int,int,bool),string>();
            // IMGUI's default Latin word splitting can push an entire Chinese sentence to
            // a new line. Break at measured glyphs, keeping decimals and punctuation together.
            string Wrap(string text,float w,int pt,bool bold)
            {
                if(string.IsNullOrEmpty(text))return "";
                int pixels=Mathf.Max(1,Mathf.FloorToInt(w*scale)-3);
                var key=(text,pixels,pt,bold);
                if(wraps.TryGetValue(key,out string ready))return ready;
                var style=Font(pt,Ink,bold);
                bool Fits(string s)=>style.CalcSize(new GUIContent(s)).x<=pixels;
                var answer=new List<string>();
                foreach(var paragraph in text.Split('\n'))
                {
                    var rest=paragraph;
                    while(rest.Length>1&&!Fits(rest))
                    {
                        int lo=1,hi=rest.Length;
                        while(lo+1<hi)
                        {
                            int mid=(lo+hi)/2;
                            if(Fits(rest.Substring(0,mid)))lo=mid;else hi=mid;
                        }
                        int cut=lo;
                        if(char.IsHighSurrogate(rest[cut-1])&&cut>1)cut--;
                        bool Digit(char c)=>c>='0'&&c<='9'||c=='.';
                        while(cut>1&&Digit(rest[cut-1])&&Digit(rest[cut]))cut--;
                        if(cut>1&&"，。、；）］】％%！？".Contains(rest[cut].ToString()))cut--;
                        if(cut>1&&"（【".Contains(rest[cut-1].ToString()))cut--;
                        if(cut<lo/2)cut=lo;
                        answer.Add(rest.Substring(0,cut).TrimEnd());
                        rest=rest.Substring(cut).TrimStart();
                    }
                    answer.Add(rest);
                }
                return wraps[key]=string.Join("\n",answer);
            }
            float Measure(string text,float w,int pt,bool bold=false)
                =>Mathf.Ceil(Font(pt,Ink,bold,TextAnchor.MiddleLeft,true).CalcHeight(new GUIContent(Wrap(text,w,pt,bold)),w*scale-2)/scale)+3;
            bool Button(float x,float y,float w,float h,string text,int pt,Color32 bg,Color32 fg,
                Color32 over,bool enabled=true)
            {
                var area=Box(x,y,w,h);
                bool hover=enabled&&area.Contains(Event.current.mousePosition);
                var prev=GUI.enabled;GUI.enabled=enabled;
                bool hit=GUI.Button(area,GUIContent.none,GUIStyle.none);
                GUI.enabled=prev;
                DeployFill(area,enabled?(hover?over:bg):Gray);
                Type(x+3,y,w-6,h,text,pt,enabled?fg:Muted,true,TextAnchor.MiddleCenter);
                return hit;
            }
            void Shade(float x,float y,float w,float h,Color32 c)
                =>blocks.Add(new Block{x=x,y=y,w=w,h=h,color=c});
            void Text(float x,float y,float w,float h,string text,int pt,Color32 c,bool bold=false)
                =>blocks.Add(new Block{x=x,y=y,w=w,h=h,color=c,text=new GUIContent(Wrap(text,w,pt,bold)),
                   style=Font(pt,c,bold,TextAnchor.MiddleLeft,true)});
            void Image(float x,float y,float size,string key)
            {
                if(!icons.TryGetValue(key,out var image))
                {
                    image=Resources.Load<Texture2D>(key);icons[key]=image;
                }
                if(image!=null)blocks.Add(new Block{x=x,y=y,w=size,h=size,image=image});
            }
            static string TabName(JToken card)
            {
                var name=card.Value<string>("title");
                if(card.Value<string>("kind")=="trial")return name.Split(' ')[0];
                return name;
            }
            void Layout()
            {
                layoutEdition=edition;layoutTopic=topic;blocks.Clear();topics.Clear();
                float tx=L,ty=168;bool compact=Cards.Count>20;
                foreach(var a in Cards){
                    float w=Mathf.Max(compact?56:66,Mathf.Ceil(Font(15,Ink,true).CalcSize(new GUIContent(TabName(a))).x/scale)+(compact?18:28));
                    if(tx+w>R+.1f){tx=L;ty+=37;}
                    topics.Add(new Rect(tx,ty,w,31));tx+=w+6;
                }
                viewY=ty+46;
                var card=Cards[topic];
                var tint=Tint((string)card["kind"]);
                const float Full=TextW-15;
                float y=0;
                Shade(0,y,Full,55,White);Shade(0,y,4,55,tint);
                Shade(17,14,50,27,tint);Text(26,13,40,29,(string)card["badge"],15,White,true);
                var title=(string)card["title"];
                float tw=Font(21,Ink,true).CalcSize(new GUIContent(title)).x/scale;
                Text(79,0,tw+6,55,title,21,Ink,true);
                Text(97+tw,0,Full-tw-255,55,(string)card["label"],15,Muted);
                Text(Full-126,0,121,55,(string)card["scope"],14,Muted,true);
                y+=55;
                var why=(string)card["why"];
                float hh=Measure(why,Full-36,16)+12;
                Shade(0,y,Full,hh+5,White);Text(18,y-2,Full-36,hh,why,16,Muted);
                y+=hh+5;
                var rows=(JArray)card["rows"];
                bool contract=(string)card["kind"]=="trial";
                if(rows.Count>0&&!contract)
                {
                    Shade(0,y,Full,34,Mid);
                    Text(18,y,180,34,"调整项目",14,White,true);
                    Text(266,y,185,34,"调整前",14,Light,true);
                    Text(535,y,190,34,"调整后",14,Cyan,true);
                    y+=34;
                }
                int j=0;
                foreach(var row in rows)
                {
                    string key=(string)row["key"],label=(string)row["label"],detail=(string)row["detail"];
                    if(contract)
                    {
                        string name=key+"   /   "+label;
                        Shade(0,y,Full,38,Mid); Text(18,y,Full-36,38,name,16,White,true);y+=38;
                        int rank=0;
                        foreach(var line in (JArray)row["levels"])
                        {
                            string d=(string)line;
                            float h=Measure(d,Full-90,16)+15;
                            Shade(0,y,Full,h,++rank%2==1?White:Paper);
                            Text(17,y,55,h,"档 "+rank,15,tint,true);Text(71,y,Full-90,h,d,16,Ink);y+=h;
                        }
                        float info=Measure(detail,Full-36,15)+17;
                        Shade(0,y,Full,info,Gray);Text(18,y,Full-36,info,detail,15,Muted);y+=info+12;
                        continue;
                    }
                    string a=(string)row["before"],b=(string)row["after"],delta=(string)row["delta"];
                    string icon=(string)row["icon"];
                    if(icon==null && (string)card["scope"]=="携带技能")
                    {
                        int spell=System.Array.IndexOf(SupportNames,key);
                        if(spell>=0 && spell<spellKeys.Length)icon="FrontEnd/"+spellKeys[spell];
                    }
                    float keyWidth=icon!=null?77:Mathf.Clamp(26+key.Length*14,55,96);
                    float space=242-keyWidth;
                    float extra=string.IsNullOrEmpty(delta)?0:22;
                    float height=Mathf.Max(53,Mathf.Max(Measure(label,space,16,true),
                        Mathf.Max(Measure(a,222,16),Measure(b,Full-548,16,true)+extra))+15);
                    float more=string.IsNullOrEmpty(detail)?0:Measure(detail,Full-36,14)+9;
                    Shade(0,y,Full,height+more,j++%2==0?White:new Color32(247,250,252,255));
                    if(icon!=null)Image(13,y+(height-30)*.5f,30,icon);
                    Text(icon!=null?46:13,y,keyWidth-(icon!=null?42:12),height,key,14,Blue,true);
                    Text(keyWidth,y,space,height,label,16,Ink,true);
                    Text(266,y,222,height,a,16,Muted);
                    Text(495,y,30,height,"→",20,Blue,true);
                    Text(535,y,Full-548,height-extra,b,16,tint,true);
                    if(extra>0)Text(535,y+height-30,Full-548,24,delta,14,tint,true);
                    y+=height;
                    if(more>0){Text(17,y-4,Full-36,more,detail,14,Muted);y+=more;}
                    Shade(0,y-1,Full,1,Line);
                }
                y+=12;
                foreach(var n in (JArray)card["notes"])
                {
                    string note=(string)n;
                    float h=Measure(note,Full-32,15)+9;
                    Shade(4,y+13,5,5,Blue);
                    Text(18,y,Full-32,h,note,15,Muted);y+=h;
                }
                docHeight=y+7;
            }
            void Document()
            {
                float view=ViewEnd-viewY;
                var evt=Event.current;
                if(evt.type==EventType.ScrollWheel && GUIUtility.hotControl==0)
                {
                    scroll+=evt.delta.y*29;evt.Use();
                }
                if(evt.type==EventType.KeyDown)
                {
                    switch(evt.keyCode)
                    {
                        case KeyCode.Home:scroll=0;evt.Use();break;
                        case KeyCode.End:scroll=docHeight;evt.Use();break;
                        case KeyCode.DownArrow:scroll+=45;evt.Use();break;
                        case KeyCode.UpArrow:scroll-=45;evt.Use();break;
                        case KeyCode.PageDown:scroll+=view-36;evt.Use();break;
                        case KeyCode.PageUp:scroll-=view-36;evt.Use();break;
                    }
                }
                float max=Mathf.Max(0,docHeight-view);
                scroll=Mathf.Clamp(scroll,0,max);
                if(max>0)
                {
                    var track=Box(R-11,viewY,23,view);
                    float thumb=Mathf.Max(33,view*view/docHeight);
                    float sy=viewY+(view-thumb)*scroll/max;
                    int control=GUIUtility.GetControlID(258756,FocusType.Passive,track);
                    switch(evt.GetTypeForControl(control))
                    {
                        case EventType.MouseDown:
                            if(evt.button==0&&track.Contains(evt.mousePosition))
                            {
                                float click=(evt.mousePosition.y-oy)/scale;
                                if(click<sy||click>sy+thumb)
                                    scroll=Mathf.Clamp((click-viewY-thumb*.5f)*max/(view-thumb),0,max);
                                GUIUtility.hotControl=control;
                                dragY=evt.mousePosition.y;dragFrom=scroll;evt.Use();
                            }
                            break;
                        case EventType.MouseDrag:
                            if(GUIUtility.hotControl==control)
                            {
                                scroll=Mathf.Clamp(dragFrom+(evt.mousePosition.y-dragY)*max/scale/(view-thumb),0,max);
                                evt.Use();
                            }
                            break;
                        case EventType.MouseUp:
                            if(GUIUtility.hotControl==control){GUIUtility.hotControl=0;evt.Use();}
                            break;
                    }
                    Fill(R-5,viewY,6,view,Line);
                    Fill(R-5,viewY+(view-thumb)*scroll/max,6,thumb,Blue);
                }
                if(evt.type!=EventType.Repaint)return;
                GUI.BeginGroup(Box(L,viewY,TextW-14,view));
                float saveX=ox,saveY=oy;
                try{
                    ox=oy=0;
                    foreach(var b in blocks)
                    {
                        if(b.y+b.h<scroll||b.y>scroll+view)continue;
                        var r=Box(b.x,b.y-scroll,b.w,b.h);
                        if(b.image!=null)GUI.DrawTexture(r,b.image,ScaleMode.ScaleToFit);
                        else if(b.style==null)DeployFill(r,b.color);
                        else Paint(r,b.text,b.style,b.color);
                    }
                }finally{ox=saveX;oy=saveY;GUI.EndGroup();}
            }
            // Result 0: keep open, 1: changed section, 2: user acknowledged.
            public int Draw()
            {
                float fit=Mathf.Min(Screen.width/(W+64),Screen.height/(H+52));
                var e=Event.current;
                if(e.type==EventType.KeyDown&&e.keyCode==KeyCode.Escape){e.Use();return 2;}
                if(scale!=fit){scale=fit;fonts.Clear();wraps.Clear();layoutEdition=-1;}
                ox=(Screen.width-W*fit)*.5f;oy=(Screen.height-H*fit)*.5f;
                if(layoutEdition!=edition||layoutTopic!=topic)Layout();
                Fill(6,7,W,H,new Color32(8,17,24,64));
                Fill(0,0,W,H,Paper);Fill(0,0,Side,H,Mid);Fill(0,0,W,76,Base);
                Fill(0,0,6,76,Cyan);Fill(0,75,W,2,Cyan);
                Type(26,9,200,19,"PRTS    /    PATCH NOTES",13,Cyan,true);
                Type(24,26,244,40,"版本更新",27,White,true);
                Type(L,14,500,47,(string)Version["headline"],23,White,true);
                string current=(string)Version["version"];
                bool preview=Version.Value<string>("status")=="preview";
                string diff="V"+(string)Version["base"]+"   →   "+(preview?"本次预览":"V"+current);
                Type(746,14,218,47,diff,16,Light,true,TextAnchor.MiddleRight);
                if(Button(988,19,109,37,"Esc   关闭",15,Mid,White,new Color32(56,78,94,255)))return 2;
                Type(23,91,185,27,"版本记录",16,White,true);
                string serial=(edition+1).ToString("00")+" / "+editions.Count.ToString("00");
                Type(120,90,93,27,serial,13,Dim,true,TextAnchor.MiddleRight);
                if(editions.Count>Visible)
                {
                    if(e.type==EventType.ScrollWheel&&Box(0,90,Side,456).Contains(e.mousePosition))
                    {
                        pageStart=Mathf.Clamp(pageStart+(e.delta.y>0?1:-1),0,editions.Count-Visible);e.Use();
                    }
                    if(Button(18,527,94,30,"较新版本",14,Base,White,Blue,pageStart>0))pageStart--;
                    if(Button(121,527,94,30,"较早版本",14,Base,White,Blue,pageStart+Visible<editions.Count))pageStart++;
                }
                for(int i=pageStart;i<Math.Min(pageStart+Visible,editions.Count);i++)
                {
                    JToken item=editions[i];float top=131+(i-pageStart)*78;
                    var r=Box(13,top,Side-26,70);
                    bool active=i==edition,hover=r.Contains(e.mousePosition);
                    if(GUI.Button(r,GUIContent.none,GUIStyle.none)&&!active){Select(i,0);return 1;}
                    DeployFill(r,active?Cyan:hover?new Color32(50,74,90,255):Base);
                    bool candidate=(string)item["status"]=="preview";
                    Type(29,top+7,155,28,candidate?"本次预览":"V"+(string)item["version"],21,active?Base:White,true);
                    Type(30,top+35,170,25,(string)item["date"]+"    "+(candidate?"预览":"正式版"),14,active?Base:Dim);
                    if(active)Type(186,top+9,28,48,"›",29,Base,true);
                }
                Type(22,561,198,25,"每个版本仅自动显示一次",14,Light);
                Type(22,581,204,25,"大厅信封可随时回看",14,Dim);
                if(Button(15,616,Side-30,45,"我知道了",18,Cyan,Base,White))return 2;
                Type(L,87,TextW,68,(string)Version["intro"],17,Ink,true,TextAnchor.MiddleLeft,true);
                Fill(L,152,TextW,1,Line);
                for(int i=0;i<topics.Count;i++)
                {
                    Rect r=topics[i];bool active=i==topic;
                    if(Button(r.x,r.y,r.width,r.height,TabName(Cards[i]),15,
                        active?Base:White,active?White:Ink,active?Mid:new Color32(207,237,247,255))&&!active)
                    {Select(edition,i);return 1;}
                    if(active)Fill(r.x,r.yMax-3,r.width,3,Cyan);
                }
                Document();
                Fill(L,616,TextW,1,Line);
                Type(L,623,456,40,docHeight>ViewEnd-viewY?"滚轮或 PgUp / PgDn 阅读    ·    ← / → 切换条目":"点击上方条目，或按 ← / → 切换",14,Muted);
                Type(R-296,623,90,40,(topic+1).ToString("00")+" / "+Cards.Count.ToString("00"),15,Blue,true,TextAnchor.MiddleRight);
                int delta=0;
                if(Button(R-184,625,86,35,"上一项",15,White,Ink,Gray,topic>0))delta=-1;
                if(Button(R-91,625,91,35,"下一项",15,Mid,White,Blue,topic+1<Cards.Count))delta=1;
                if(e.type==EventType.KeyDown)
                {
                    if(e.keyCode==KeyCode.LeftArrow)delta=-1;
                    if(e.keyCode==KeyCode.RightArrow)delta=1;
                    if(delta!=0)e.Use();
                }
                if(delta!=0&&topic+delta>=0&&topic+delta<Cards.Count){Select(edition,topic+delta);return 1;}
                return 0;
            }
        }
    }
}
#endif
