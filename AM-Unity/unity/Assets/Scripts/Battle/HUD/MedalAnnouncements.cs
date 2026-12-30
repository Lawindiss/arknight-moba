#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Bounty-Quiet. 1280 x 720. Only the amount uses amber. The previous
        // event collector, local priority and match-time expiration are shared.
        static readonly string[] QuietTitles = { "首杀", "双杀", "三杀", "四杀", "五杀", "终结连胜", "处决", "击杀", "你已阵亡", "我方击杀", "敌方击杀" };
        static readonly Color QuietAlly = new Color32(106,203,222,255), QuietFoe = new Color32(230,136,120,255),
            QuietMe = new Color32(162,229,242,255), QuietText = new Color32(219,227,231,255),
            QuietBonus = new Color32(248,213,145,255), QuietLine = new Color32(189,199,206,255);
        Texture2D medalSheet;
        GUIStyle quietTitle, quietLabel, quietName, quietMoney, quietSmall;
        float medalStamp = float.NaN, medalReceiveTime;
        void LoadMedals()
        {
            // Use the same small texture for both edge fades.
            var tex = new Texture2D(128, 36, TextureFormat.RGBA32, false, true)
            {
                name="Quiet announcement masks", wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
            };
            for(int x=0;x<128;x++)
            {
                float u=x/127f, v=Mathf.Min(u,1-u);
                tex.SetPixel(x,0,new Color(1,1,1,u));
                tex.SetPixel(x,1,new Color(1,1,1,Mathf.Lerp(Mathf.Clamp01(v/.08f)*.72f,.95f,Mathf.InverseLerp(.08f,.22f,v))));
                tex.SetPixel(x,2,new Color(1,1,1,Mathf.Lerp(Mathf.Clamp01(u/.17f)*.81f,.87f,Mathf.InverseLerp(.17f,1,u))));
            }
            // A single filtered sword behaves consistently at 720p and 1080p.
            // Rotated sub-pixel GUI rectangles round to zero on some displays.
            for(int i=0;i<32;i++) for(int j=0;j<32;j++)
            {
                float u=(i+j-31)*.35355339f;
                float v=Mathf.Abs(i-j)*.35355339f;
                float bar=Mathf.Min(1.02f-Mathf.Abs(u+3.6f),4.1f-v);
                float grip=Mathf.Min(2.18f-Mathf.Abs(u+5.28f),.87f-v);
                float edge=Mathf.Min(Mathf.Min(u+3,7.9f-u),Mathf.Min(1.45f,(7.9f-u)*.44f)-v);
                float ink=Mathf.Max(Mathf.Max(bar,grip),edge);
                tex.SetPixel(i,4+j,new Color(1,1,1,Mathf.Clamp01(.5f+ink*1.6f)));
            }
            tex.Apply(false,true);
            medalSheet=tex;
        }

        enum MedalTitle { First, Double, Triple, Quadra, Penta, Shutdown, Execution, Kill, Down, Ally, Enemy }
        const float MedalMain = 2.8f, MedalLife = 4.2f;

        // Cache only for this announcement and viewer, not by pooled unit ID.
        internal sealed class MedalCaption
        {
            public string viewer, left, right, detail, amount, title, reward, a, b;

            public bool mine, down;
        }

        MedalCaption CaptionFor(BattleMedia.Announcement item)
        {
            var self = LocalId;
            if (item.medal != null && item.medal.viewer == self) return item.medal;
            var e = item.hit;
            var s = e.kill163;
            bool mine = e.from == self, down = e.to == self;
            int multi = Mathf.Clamp(s?.multi ?? 0, 0, 5);
            // A bonus of 150+ also sets shutdown. Preserve the personal
            // death headline even on a shutdown without changing the kill.
            var title = e.execution170 ? MedalTitle.Execution :
                down ? MedalTitle.Down :
                multi >= 2 ? (MedalTitle)(multi - 1) :
                s?.first == true ? MedalTitle.First :
                s?.shutdown == true ? MedalTitle.Shutdown :
                mine ? MedalTitle.Kill :
                item.ally ? MedalTitle.Ally : MedalTitle.Enemy;
            int reward = Bounty35.Reward(e);
            string Actor(string hero, string id, string kind)
            {
                if (string.IsNullOrEmpty(hero) || !string.IsNullOrEmpty(kind) && kind != "hero")
                    return KillActorName(hero, id, kind);
                // The battle selection pool hides locked bosses. Resolve these
                // from public scoreboard names; keep legacy replay IDs readable.
                return hero == "amiya" ? "阿米娅" : ScoreOperatorName(hero);
            }
            var c = new MedalCaption {
                viewer = self, mine = mine, down = down, title = QuietTitles[(int)title],
                reward = item.ally ? "赏金" : "敌方获赏金",
                left = Actor(e.killerHero, e.from, e.killerKind),
                right = Actor(e.victimHero, e.to, "hero"),
                amount = reward > 0 ? "+" + reward : null,
                detail = s?.ace == true ? (item.ally ? "敌方团灭" : "我方团灭") :
                    down && multi >= 2 ? QuietTitles[multi - 1] :
                    down && s?.first == true ? "首杀" :
                    s?.streak >= 3 && multi < 2 && !s.shutdown ? s.streak + " 连胜" : null
            };
            c.a = mine ? c.left + "（你）" : c.left;
            c.b = down ? c.right + "（你）" : c.right;
            return item.medal = c;
        }

        struct MedalLayout
        {
            public BattleMedia.Announcement main;
            public float scale, mainScale, feedRight, feedTop;
            public Rect banner, feed;
        }


        static float QuietTop(MedalCaption c) => c.title.Length*19f +
            (c.detail==null?0:17+12*c.detail.Length) +
            (c.amount==null?0:24+12*c.reward.Length+10*c.amount.Length);
        static float QuietNameWidth(string s) => 13*s.Length+2;
        static float QuietNames(MedalCaption c) => QuietNameWidth(c.a)+QuietNameWidth(c.b)+32;
        static float QuietWidth(MedalCaption c) => 112+Mathf.Max(160, Mathf.Max(QuietTop(c),QuietNames(c))+28);
        static float RowWidth(MedalCaption c) => 114 + 12*(c.left.Length+c.right.Length)+(c.amount==null?0:7+9*c.amount.Length);
        MedalLayout PlaceMedals(Rect area)
        {
            var list = media.eliminations;
            // Downscale on narrow viewports. Keep the enlarged minimap and
            // the right-side Hex controls clear of each other and the feed.
            float unit = Mathf.Min(2f/3f, Mathf.Min(area.width / 1240f, area.height / 480f));
            var p = new MedalLayout { scale = unit, feedRight = area.xMax - 16 * unit,
                feedTop = area.y + (localView.hexMode ? 71 : 19 * unit) };
            int rows = 0;
            float widest = 0;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var item = list[i];
                float age = localView.time - item.hit.time;
                if (age < 0 || age >= MedalMain) continue;
                if (p.main == null || item.personal) p.main = item;
                if (item.personal) break;
            }
            if (p.main != null)
            {
                float span = QuietWidth(CaptionFor(p.main))+26;
                // The map may have been expanded during a kill. Reserve its
                // zoom/emote controls too, and stay clear of Hex shortcuts.
                float left = MobileBattleLayout.ZoomButton(BattleMini(area)).xMax + 5;
                float right = area.xMax - 5;
                float top = area.y + 17*unit;
                if (localView.hexMode)
                {
                    float edge = HexTop(area).xMin - 5;
                    // When both sides are expanded, keep the labels readable
                    // below the Hex strip and its 22-unit tooltip.
                    if (edge - left < span * unit) top = HexTop(area).yMax + 27;
                    else right = edge;
                }
                p.mainScale = Mathf.Min(unit, Mathf.Max(0, right - left) / span);
                float width = span * p.mainScale;
                float x = Mathf.Clamp(area.center.x - width * .5f, left, right - width);
                p.banner = new Rect(x, top, width, 54 * p.mainScale);
            }
            foreach (var item in list)
            {
                float age = localView.time - item.hit.time;
                if (item == p.main || age < 0 || age >= MedalLife) continue;
                widest = Mathf.Max(widest, RowWidth(CaptionFor(item)));
                rows++;
            }
            if (rows > 0)
            {
                float x = p.feedRight - widest * unit;
                if (p.main != null && p.banner.xMax + 3 > x)
                    p.feedTop = Mathf.Max(p.feedTop, p.banner.yMax + 3);
                p.feed = new Rect(x, p.feedTop, (widest + 16) * unit, (rows * 30 - 4) * unit);
            }
            return p;
        }


        static float MedalEase(float t) { float v=1-Mathf.Clamp01(t); return 1-v*v*v; }
        static void QuietRect(float x,float y,float w,float h,Color color)
        {
            GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,0);
        }
        void QuietStrip(Rect r,float row,Color col)
        {
            var save=GUI.color;
            GUI.color=save*col;
            GUI.DrawTextureWithTexCoords(r,medalSheet,new Rect(0,(row+.5f)/36f,1,0));
            GUI.color=save;
        }
        static void QuietPrint(GUIStyle style,string value,float x,float y,float width,float height,Color ink)
        {
            if(string.IsNullOrEmpty(value))return;
            Color old=GUI.color;
            GUI.color=old*ink;
            GUI.Label(new Rect(x-1,y,width+2,height),value,style);
            GUI.color=old;
        }
        void QuietFace(string hero,float x,float y,bool ally,bool small)
        {
            float w=small?22:56,h=small?22:54;
            Color edge=ally?QuietAlly:QuietFoe;
            var icon=string.IsNullOrEmpty(hero)?null:media.VisibleIcon(hero);
            QuietRect(x,y,w,h,new Color(edge.r*.18f,edge.g*.18f,edge.b*.18f,.68f));
            if(icon!=null)
            {
                float u=Mathf.Min(1,(w/h)*icon.height/icon.width)/1.035f;
                float v=Mathf.Min(1,(h/w)*icon.width/icon.height)/1.035f;
                GUI.DrawTextureWithTexCoords(new Rect(x,y,w,h),icon,new Rect((1-u)*.5f,(1-v)*.36f,u,v));
            }
            else QuietPrint(quietName,"◆",x,y,w,h,edge);
            if(!small)QuietRect(x,y+h-2,w,2,edge);
        }
        void QuietBlade(float x,float y)
        {
            var saved=GUI.color;
            GUI.color=saved*QuietLine;
            GUI.DrawTextureWithTexCoords(new Rect(x-8,y-8,16,16),medalSheet,new Rect(0,4f/36,.25f,32f/36));
            GUI.color=saved;
        }
        void PaintMedal(MedalLayout p,float age)
        {
            var hit=p.main.hit;
            var c=CaptionFor(p.main);
            float fade=Mathf.Clamp01((age-2.58f)/.22f);
            bool replace=false;
            if(age<.14f)
                foreach(var a in media.eliminations)
                    if(a!=p.main && a.hit.time<=hit.time && hit.time-a.hit.time<MedalMain){replace=true;break;}
            float f=p.mainScale,w=QuietWidth(c),center=w*.5f;
            float y=p.banner.y-((replace?0:4*(1-MedalEase(age/.125f)))+2*fade)*f;
            GUI.matrix*=Matrix4x4.TRS(new Vector3(p.banner.center.x-center*f,y,0),Quaternion.identity,new Vector3(f,f,1));
            GUI.color=new Color(1,1,1,(replace?1:Mathf.Clamp01(age/.13f))*(1-fade));
            QuietStrip(new Rect(-13,0,w+26,54),1,new Color32(11,20,27,255));
            QuietFace(hit.killerHero,0,0,p.main.ally,false);
            QuietFace(hit.victimHero,w-56,0,!p.main.ally,false);
            float x=center-QuietTop(c)*.5f, width=19*c.title.Length;
            QuietPrint(quietTitle,c.title,x,5,width,23,Color.white);x+=width;
            if(c.detail!=null)
            {
                QuietPrint(quietLabel,"/",x,5,17,23,new Color32(119,134,144,255)); x+=17;
                width=c.detail.Length*12;
                QuietPrint(quietLabel,c.detail,x,5,width,23,QuietText); x+=width;
            }
            if(c.amount!=null)
            {
                QuietRect(x+10,10,1,13,new Color(1,1,1,.26f)); x+=17;
                width=c.reward.Length*12;
                QuietPrint(quietLabel,c.reward,x,5,width,23,QuietText); x+=width+5;
                QuietPrint(quietMoney,c.amount,x,5,c.amount.Length*10+2,23,QuietBonus);
            }
            x=center-QuietNames(c)*.5f;
            width=QuietNameWidth(c.a);
            QuietPrint(quietName,c.a,x,30,width,19,c.mine?QuietMe:QuietText); x+=width;
            QuietBlade(x+16,39.5f);
            QuietPrint(quietName,c.b,x+32,30,QuietNameWidth(c.b),19,c.down?QuietMe:QuietText);
        }
        void PaintMedalRow(BattleMedia.Announcement item,MedalLayout p,int index,float age)
        {
            var c=CaptionFor(item);
            float w=RowWidth(c), t=MedalEase(age/.14f);
            var pos=new Vector3(p.feedRight-(w-5*(1-t))*p.scale,p.feedTop+index*30*p.scale,0);
            GUI.matrix*=Matrix4x4.TRS(pos,Quaternion.identity,new Vector3(p.scale,p.scale,1));
            GUI.color=new Color(1,1,1,t*Mathf.Clamp01((MedalLife-age)/.25f));
            QuietStrip(new Rect(0,0,w,26),2,new Color32(12,20,28,255));
            QuietRect(w-2,0,2,26,item.ally?QuietAlly:QuietFoe);
            QuietFace(item.hit.killerHero,20,2,item.ally,true);
            float x=49;
            QuietPrint(quietLabel,c.left,x,0,c.left.Length*12,26,c.mine?QuietMe:QuietText);
            x+=c.left.Length*12+14;
            QuietBlade(x,13);
            x+=14;
            QuietFace(item.hit.victimHero,x,2,!item.ally,true); x+=29;
            QuietPrint(quietLabel,c.right,x,0,c.right.Length*12,26,c.down?QuietMe:QuietText);
            if(c.amount!=null)QuietPrint(quietSmall,c.amount,x+c.right.Length*12+7,0,c.amount.Length*9,26,QuietBonus);
        }
        static GUIStyle QuietStyle(int size,bool bold)
        {
            var style = new GUIStyle(TerminalText(size,Color.white,bold,TextAnchor.MiddleCenter));
            style.padding=new RectOffset(0,0,0,0);
            style.clipping=TextClipping.Overflow;
            return style;
        }
        void DrawMedals(Rect area)
        {
            if(quietName==null)
            {
                quietTitle=QuietStyle(18,true); quietLabel=QuietStyle(12,false);
                quietName=QuietStyle(13,true); quietMoney=QuietStyle(18,true);
                quietSmall=QuietStyle(14,true);
            }
            var placement = PlaceMedals(area);
            var saved = GUI.matrix;
            var color = GUI.color;
            // Smooth between adjacent 50 ms ticks. Age, priority and expiration
            // still follow the match clock, including pause and replay seeks.
            if (medalStamp != localView.time) { medalStamp=localView.time;medalReceiveTime=Time.unscaledTime; }
            float delta = Mathf.Clamp(Time.unscaledTime-medalReceiveTime,0,.049f);
            try
            {
                if (placement.main != null)
                    PaintMedal(placement,localView.time-placement.main.hit.time+delta);
                int row = 0;
                for (int i=media.eliminations.Count-1;i>=0;i--)
                {
                    var item=media.eliminations[i];
                    float age=localView.time-item.hit.time;
                    if (item==placement.main || age<0 || age>=MedalLife) continue;
                    GUI.matrix=saved;
                    PaintMedalRow(item,placement,row++,age+delta);
                }
            }
            finally { GUI.matrix=saved;GUI.color=color; }
        }
    }
}
#endif
