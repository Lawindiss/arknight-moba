using UnityEngine;
using System;
using System.Collections.Generic;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color PrtsCyan = new Color32(28,194,242,255);
        static readonly Color PrtsBlack = new Color32(18,21,24,255);
        static readonly Color PrtsGrey = new Color32(45,50,55,255);
        static readonly Color PrtsPale = new Color32(205,212,216,255);
        static Texture2D prtsFade,prtsSide;
        GUIStyle prLogo, prTiny, prThin, prTab, prLight, prName, prTeam, prSub, prText, prTag, prAccent;
        bool starsOnly;
        [Serializable] class ArtEntry
        {
            public string id;
            public float x,y,z;
            public string[] skills;
            [NonSerialized] public ResourceRequest request;
            [NonSerialized] public Texture2D tex;
            [NonSerialized] public int frame;
        }
        [Serializable] class ArtManifest { public ArtEntry[] heroes; }
        ArtEntry[] prtsCards;
        Unit[] loadingSeats;
        string prtsMapName;
        void InitPrts()
        {
            if(prLogo!=null)return;
            prLogo=TerminalText(17,Color.white,true);
            prLogo.fontStyle=FontStyle.BoldAndItalic;
            prTiny=TerminalText(8,Color.white,true,TextAnchor.MiddleCenter);
            prThin=TerminalText(9,PrtsPale);
            prTab=TerminalText(10,Color.white,true,TextAnchor.MiddleCenter);
            prLight=TerminalText(10,Ink,true,TextAnchor.MiddleCenter);
            prName=TerminalText(11,Color.white,true);
            prTeam=TerminalText(15,Color.white,true,TextAnchor.MiddleCenter);
            prSub=TerminalText(8,PrtsCyan,true);
            prText=DeployStyle(10,PrtsPale);
            prTag=TerminalText(8,Ink,true,TextAnchor.MiddleCenter);
            prAccent=TerminalText(10,PrtsCyan,true);
        }
        // Create only two shared ramps. Tint at draw time, including transparent fades over artwork.
        static Texture2D PrtsGradient(bool side)
        {
            var tex=side?prtsSide:prtsFade;
            if(tex!=null)return tex;
            tex=new Texture2D(side?64:1,side?1:64,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            for(int i=0;i<64;i++)
                tex.SetPixel(side?i:0,side?0:i,new Color(1,1,1,1-Mathf.SmoothStep(0,1,i/63f)));
            tex.Apply(false,true);
            if(side)prtsSide=tex;else prtsFade=tex;
            return tex;
        }
        static void PrtsShade(Rect rect, Color c, bool side=false)
        {
            if(Event.current.type!=EventType.Repaint)return;
            Color prior=GUI.color;
            GUI.color=c;GUI.DrawTexture(rect,PrtsGradient(side));GUI.color=prior;
        }
        static void PrtsFrame(Rect a,Color c,float t=1)
        {
            DeployFill(new Rect(a.x,a.y,a.width,t),c);
            DeployFill(new Rect(a.x,a.yMax-t,a.width,t),c);
            DeployFill(new Rect(a.x,a.y,t,a.height),c);
            DeployFill(new Rect(a.xMax-t,a.y,t,a.height),c);
        }
        static void PrtsGround(float w,float h)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeployFill(new Rect(0,0,w,h),new Color32(228,232,233,255));
            var rule=new Color(0,0,0,.045f);
            for(float x=0;x<w;x+=22)DeployFill(new Rect(x,0,.6f,h),rule);
            for(float y=0;y<h;y+=22)DeployFill(new Rect(0,y,w,.6f),rule);
            TerminalLine(new Vector2(w*.73f,-60),new Vector2(w*.38f,h+60),w*.31f,new Color(0,0,0,.065f));
            TerminalLine(new Vector2(w*.50f,-60),new Vector2(w*.15f,h+60),w*.13f,new Color(1,1,1,.21f));
            PrtsShade(new Rect(0,h*.21f,w,h*.8f),new Color32(17,21,25,244));
        }
        bool PrtsButton(Rect rect,string text,bool prime=false)
        {
            bool hit=GUI.Button(rect,GUIContent.none,GUIStyle.none);
            if(hit)UiSound(text=="×" || text.StartsWith("返回",StringComparison.Ordinal) ||
                text.StartsWith("退出",StringComparison.Ordinal)?UiCue.Back:prime?UiCue.Confirm:UiCue.Tap);
            if(Event.current.type!=EventType.Repaint)return hit;
            bool hover=GUI.enabled && rect.Contains(Event.current.mousePosition);
            DeployFill(rect,prime?(hover?Color.white:PrtsCyan):hover?new Color32(65,79,89,255):PrtsGrey);
            if(prime)
            {
                TerminalLine(new Vector2(rect.xMax-28,rect.yMax-1),new Vector2(rect.xMax-12,rect.y+1),3,new Color(1,1,1,.43f));
                GUI.Label(rect,text,depButton);
            }
            else GUI.Label(rect,text,prTab);
            return hit;
        }
        bool Starred(string id)=>PlayerPrefs.GetInt("ash.prts.star."+id)==1;
        void ToggleStar(string id)
        {
            PlayerPrefs.SetInt("ash.prts.star."+id,Starred(id)?0:1);
            PlayerPrefs.Save();rosterSource=null;
        }
        void Star(Rect r,bool active)
        {
            DeployFill(r,active?Signal:Color.white);
            var p=r.center;float radius=r.height*.33f;
            for(int i=0;i<5;i++)
            {
                Vector2 At(int k)=>p+new Vector2(Mathf.Sin(k*2.513274f),-Mathf.Cos(k*2.513274f))*radius;
                TerminalLine(At(i),At(i+1),1,Ink);
            }
        }
        ArtEntry ArtFor(string id)
        {
            if(prtsCards==null)prtsCards=JsonUtility.FromJson<ArtManifest>(Resources.Load<TextAsset>("PrtsArt").text).heroes;
            foreach(var item in prtsCards)if(item.id==id)return item;
            return null;
        }
        ArtEntry patriotCard2511;
        ArtEntry RequestPrts(string id)
        {
            if(id=="patriot")return patriotCard2511??(patriotCard2511=new ArtEntry{id=id,x=50,y=27,z=100,tex=NorthAssets.Pic("portrait")});
            var row=ArtFor(id);if(row==null)return null;
            if(row.frame!=Time.frameCount)
            {
                row.frame=Time.frameCount;
                if(!frontTransition)foreach(var other in prtsCards)
                {
                    if(other==row || other.frame+8>row.frame || other.request?.isDone==false)continue;
                    var old=other.tex!=null?other.tex:other.request?.asset as Texture2D;
                    if(old!=null)Resources.UnloadAsset(old);
                    other.tex=null;other.request=null;
                }
            }
            if(row.tex==null && row.request==null)row.request=Resources.LoadAsync<Texture2D>("PrtsArt/"+id);
            if(row.request!=null && row.request.isDone)
            { row.tex=row.request.asset as Texture2D;row.request=null; }
            return row;
        }
        void TrimPrts(string keep)
        {
            if(prtsCards==null)return;
            foreach(var art in prtsCards)
            {
                if(art.id==keep || (art.request!=null && !art.request.isDone))continue;
                var texture=art.tex!=null?art.tex:art.request?.asset as Texture2D;
                if(texture!=null)Resources.UnloadAsset(texture);
                art.tex=null;art.request=null;
            }
        }
        // Face centers in the supplied E2 art, measured from top-left.
        // Loading-card CSS focus percentages describe a crop, not this
        // 4:1 banner. Keep this table isolated from the deployment layout.
        static readonly Dictionary<string,Vector2> BannerFaces=new Dictionary<string,Vector2>
        {
            ["ulpian"]=new Vector2(65,47), ["wisdel"]=new Vector2(45,46), ["eyja"]=new Vector2(48,25),
            ["saria"]=new Vector2(51,46), ["ascln"]=new Vector2(54,34), ["hsguma"]=new Vector2(49,39),
            ["typhon"]=new Vector2(53,29), ["logos"]=new Vector2(63,34), ["surtr"]=new Vector2(51,22),
            ["zuole"]=new Vector2(49,29), ["mlynar"]=new Vector2(53,43), ["mon3tr"]=new Vector2(49,42),
            ["exusiai"]=new Vector2(53,39), ["dionysus"]=new Vector2(60,36), ["wang"]=new Vector2(50,38),
            ["ines"]=new Vector2(46,38), ["schwarz"]=new Vector2(46,32), ["ceobe"]=new Vector2(45,31),
            ["bagpipe"]=new Vector2(50,29), ["haruka"]=new Vector2(52,30), ["chen"]=new Vector2(48,40),
            ["swire2"]=new Vector2(60,50), ["silence2"]=new Vector2(47,49), ["amiya"]=new Vector2(51,46),
            ["mudrock"]=new Vector2(50,42), ["cqbw"]=new Vector2(43,33), ["gdglow"]=new Vector2(50,48),
            ["dusk"]=new Vector2(49,35), ["nearl2"]=new Vector2(47,42), ["gladiia"]=new Vector2(53,36),
            ["jian"]=new Vector2(50,40), ["texas2"]=new Vector2(49,37), ["theresis"]=new Vector2(59,11),
            ["viviana"]=new Vector2(53,33), ["kaltsit"]=new Vector2(55,61), ["ray"]=new Vector2(62,33),
            ["magallan"]=new Vector2(50,38), ["lee"]=new Vector2(63,28), ["skadi"]=new Vector2(48,39),
            ["duke234"]=new Vector2(50,8), ["qiubai"]=new Vector2(58,34), ["hellagur"]=new Vector2(28,52),
            ["chongyue"]=new Vector2(49,37), ["crownslayer"]=new Vector2(50,46), ["talulah"]=new Vector2(47,52),
        };

        static void DrawPrtsBanner(Rect box,string id,Texture2D tex,bool profile)
        {
            if(!BannerFaces.TryGetValue(id,out var point))point=new Vector2(50,40);
            float aspect=box.width/box.height*tex.height/tex.width;
            float h=Mathf.Clamp(.88f/aspect,.22f,.49f);
            float fullWidth=box.height*tex.width/(h*tex.height);
            float start=box.width*(profile?.55f:.60f)-fullWidth*point.x*.01f;
            float x0=Mathf.Max(0,start),x1=Mathf.Min(box.width,start+fullWidth);
            float bottom=Mathf.Clamp(1-point.y*.01f-h*(profile?.65f:.59f),0,1-h);
            GUI.DrawTextureWithTexCoords(new Rect(box.x+x0,box.y,x1-x0,box.height),tex,
                new Rect((x0-start)/fullWidth,bottom,(x1-x0)/fullWidth,h));
        }

        void FullArt(Rect rect,string id,bool profile)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeployFill(rect,PrtsPale);
            var art=RequestPrts(id);
            var tex=art?.tex;
            if(tex==null)
            {
                if(profile || !Application.isMobilePlatform)return;
                var fallback=media?.Icon(id);
                if(fallback!=null)GUI.DrawTexture(rect,fallback,ScaleMode.ScaleAndCrop);
                return;
            }
            if(profile && !Application.isMobilePlatform)
            {
                DrawPrtsBanner(rect,id,tex,true);
                return;
            }
            // Same object-fit, origin and per-operator focus as the 2.5.4 PRTS deployment image.
            float zoom=profile?1f:Mathf.Max(1,art.z*.94f);
            float scale=Mathf.Max(rect.width/tex.width,rect.height/tex.height)*zoom;
            float w=rect.width/(tex.width*scale),h=rect.height/(tex.height*scale);
            float fx=Mathf.Clamp01(art.x*.01f),fy=Mathf.Clamp01(art.y*.01f);
            if(profile)fy=Mathf.Clamp01((fy-.34f*h)/(1.001f-h));
            GUI.DrawTextureWithTexCoords(rect,tex,new Rect((1-w)*fx,(1-h)*(1-fy),w,h));
        }
        string PrtsSkillName(ContentEntry hero,int i)
        {
            string raw=hero?.skills!=null && i<hero.skills.Length ? hero.skills[i] : null;
            if(hero!=null && (string.IsNullOrEmpty(raw)||raw.StartsWith("Skill",StringComparison.OrdinalIgnoreCase)))
            {
                var labels=ArtFor(hero.id)?.skills;
                if(labels!=null && i<labels.Length)raw=labels[i];
            }
            return ProfileSkillName(raw,i);
        }
        int RosterOrdinal(string id)
        {
            var entries=(frontCatalog??localMatch?.Catalog)?.heroes;
            if(entries!=null)for(int i=0;i<entries.Length;i++)if(entries[i].id==id)return i+1;
            return 0;
        }
#if UNITY_STANDALONE_WIN
        ResourceRequest[] spellLoads;
        // Never flush the operator/arena queue by synchronously loading a
        // teammate's spell from the first deployment repaint.
        void QueuePrtsSpells(List<ResourceRequest> pending)
        {
            spellLoads??=new ResourceRequest[summonerIds.Length];
            for(int n=0;n<summonerIds.Length;n++)
            {
                if(supportIcons[n])continue;
                spellLoads[n]??=Resources.LoadAsync<Texture2D>("FrontEnd/"+summonerIds[n]);
                pending?.Add(spellLoads[n]);
            }
        }
#endif
        Texture2D PrtsSpell(string id)
        {
            int i=Array.IndexOf(summonerIds,id);
            if(i<0)return null;
#if UNITY_STANDALONE_WIN
            if(spellLoads?[i]!=null)
            {
                if(!spellLoads[i].isDone)return supportIcons[i];
                supportIcons[i]=spellLoads[i].asset as Texture2D;
                spellLoads[i]=null;
            }
#endif
            return supportIcons[i]??(supportIcons[i]=Resources.Load<Texture2D>("FrontEnd/"+id));
        }
        void SpellTile(Rect r,string id,string key,bool active)
        {
            var icon=PrtsSpell(id);
            DeployFill(r,Ink);
            if(icon!=null)GUI.DrawTexture(r,icon,ScaleMode.ScaleToFit);
            float h=Mathf.Min(11,r.height*.34f);
            var bottom=new Rect(r.x,r.yMax-h,r.width,h);
            DeployFill(bottom,new Color(0,0,0,.81f));
            int index=Array.IndexOf(summonerIds,id);
            if(index>=0)GUI.Label(bottom,SupportNames[index],prTiny);
            if(key!=null)
            {
                var label=new Rect(r.xMax-11,r.y,11,11);
                DeployFill(label,Signal);GUI.Label(label,key,prTag);
            }
            PrtsFrame(r,active?PrtsCyan:new Color(1,1,1,.37f),active?1.5f:.55f);
        }
        void DrawPrtsVersus(float w,float h)
        {
            if(Event.current.type!=EventType.Repaint)return;
            DeploymentStyles();InitPrts();PrtsGround(w,h);
            int a=0,b=0;
            foreach(var seat in loadingSeats)if(seat!=null){if(seat.team=="A")a++;else b++;}
            int n=Math.Max(1,Math.Max(a,b));
            float ch=(h-134)*.5f,cw=Mathf.Min(ch*.67f,(w*.91f-8*(n-1))/n);
            float panel=Mathf.Min(w*.93f,Mathf.Max(465,n*(cw+8))),edge=(w-panel)*.5f;
            var bar=new Rect(edge,12,panel,34);
            DeployFill(bar,PrtsBlack);
            DeployFill(new Rect(edge,12,2,34),PrtsCyan);
            GUI.Label(new Rect(edge+9,12,panel*.34f,34),"PRTS  /  COMBAT DEPLOYMENT",prSub);
            GUI.Label(new Rect(edge,13,panel,19),"部署确认",prTeam);
            GUI.Label(new Rect(edge,31,panel,14),prtsMapName,prTiny);
            GUI.Label(new Rect(bar.xMax-105,12,105,34),a+" V "+b+"   /   "+(options.trial?"试炼":"本地演习"),prTab);
            var versus=new Rect(edge,54+ch,panel,36);
            DeployFill(versus,PrtsBlack);
            GUI.Label(versus,"VS",prTeam);
            GUI.Label(new Rect(edge,versus.y,panel*.42f,36),"BLUE   /   蓝方",prTab);
            GUI.Label(new Rect(edge+panel*.58f,versus.y,panel*.42f,36),"RED   /   红方",prTab);
            int na=0,nb=0;
            foreach(var seat in loadingSeats)
            {
                if(seat==null||string.IsNullOrEmpty(seat.hero))continue;
                bool blue=seat.team=="A",mine=seat.id==LocalId;
                var side=blue?PrtsCyan:(Color)new Color32(243,77,72,255);
                int count=blue?a:b,index=blue?na++:nb++;
                var rect=new Rect(w*.5f-(cw+8)*count*.5f+4+index*(cw+8),blue?54:versus.yMax,cw,ch);
                FullArt(rect,seat.hero,false);
                PrtsShade(new Rect(rect.x,rect.y+ch*.39f,cw,ch*.61f),PrtsBlack);
                DeployFill(new Rect(rect.x,rect.y,cw,2),side);
                DeployFill(new Rect(rect.x,rect.yMax-1,cw,1),side);
                if(mine)
                {
                    var mark=new Rect(rect.xMax-28,rect.y+6,23,11);
                    DeployFill(mark,Signal);GUI.Label(mark,"YOU",prTag);
                }
                var roster=(frontCatalog??localMatch?.Catalog)?.heroes;
                string name=seat.hero;
                if(roster!=null)foreach(var op in roster)if(op.id==seat.hero){name=op.LobbyName;break;}
                GUI.Label(new Rect(rect.x+6,rect.yMax-42,cw-8,17),name,prName);
                string[] spells=mine?options.summons:seat.summons;
                if(options.seats!=null)foreach(var option in options.seats)if(option?.id==seat.id)spells=option.summons;
                if(spells!=null && spells.Length>=2)
                {
                    for(int i=0;i<2;i++)
                    {
                        var tex=PrtsSpell(spells[i]);if(tex!=null)GUI.DrawTexture(new Rect(rect.x+6+i*19,rect.yMax-22,16,16),tex);
                    }
                }
                else GUI.Label(new Rect(rect.x+6,rect.yMax-23,cw-10,16),blue?"BLUE  /  "+(index+1):"RED  /  "+(index+1),prThin);
            }
            var foot=new Rect(edge,h-36,panel,24);
            DeployFill(foot,PrtsBlack);
            GUI.Label(new Rect(edge+9,foot.y,panel-60,23),loadStage,prThin);
            GUI.Label(new Rect(foot.xMax-43,foot.y,40,23),Mathf.RoundToInt(100*loadFraction)+"%",prTab);
            DeployFill(new Rect(edge,foot.yMax-2,panel*loadFraction,2),PrtsCyan);
        }
    }
}
