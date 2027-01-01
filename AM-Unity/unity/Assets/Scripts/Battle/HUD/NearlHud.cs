#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color32 Light258=new Color32(255,223,154,255);
        static readonly Color32 Pale258=new Color32(195,209,218,255);
        static readonly Color32 Edge258=new Color32(78,96,106,255);
        static readonly Color32 Card258=new Color32(27,38,46,255);
        static readonly Color32 Ink258=new Color32(11,19,26,244);
        static readonly Color32 Alert258=new Color32(246,158,141,255);
        static readonly Color32 Mint258=new Color32(138,223,210,255);
        GUIStyle nearlTitle258,nearlDetail258,nearlLabel258,nearlSmall258,nearlKey258,nearlClockText258,nearlTimer258;
        readonly NumberCaption[] nearlNumbers258=new NumberCaption[5];
        readonly string[] nearlTimes258=new string[101];

        void PrepareNearl258()
        {
            if(nearlTitle258!=null)return;
            nearlTitle258=TerminalText(10,Color.white,true);
            nearlDetail258=TerminalText(8,Color.white);
            nearlLabel258=TerminalText(9,Color.white,true,TextAnchor.MiddleCenter);
            nearlSmall258=TerminalText(8,Color.white,false,TextAnchor.MiddleCenter);
            nearlKey258=TerminalText(9,Color.white,true,TextAnchor.MiddleCenter);
            nearlClockText258=TerminalText(15,Color.white,true,TextAnchor.MiddleRight);
            nearlTimer258=TerminalText(14,Color.white,true,TextAnchor.MiddleCenter);
        }

        static void NearlBackdrop258(Rect panel)
        {
            DeployFill(new Rect(panel.x-1,panel.y+1,panel.width+2,panel.height+1),new Color32(3,10,17,50));
            DeployFill(panel,Ink258);
            PrtsFrame(panel,Edge258,NearlPx258);
        }

        void NearlFace258(Rect box,string hero,bool down)
        {
            DeployFill(box,new Color32(46,59,68,255));
            var icon=media.VisibleIcon(hero);
            if(icon==null)return;
            // Use the in-match portrait cache. Crop the square, never stretch it.
            float portion=Mathf.Clamp01(box.height/box.width);
            var uv=new Rect(0,(1-portion)*.36f,1,portion);
            GUI.DrawTextureWithTexCoords(box,icon,uv,true);
            if(down)DeployFill(box,new Color32(17,29,38,193));
        }

        // Two small, reusable masks instead of dozens of subpixel IMGUI
        // lines. Mipmaps keep the reticle and the slashed eye legible at 720p.
        static Texture2D nearlSight258,nearlFog258;
        static Texture2D NearlMark258(bool sight)
        {
            ref var icon=ref (sight?ref nearlSight258:ref nearlFog258);
            if(icon!=null)return icon;
            const int n=48;
            icon=new Texture2D(n,n,TextureFormat.RGBA32,true)
                {name=sight?"Nearl / focus":"Nearl / unseen",filterMode=FilterMode.Trilinear,
                 wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.HideAndDontSave};
            var pixels=new Color32[n*n];
            Color32 ink=sight?new Color32(16,27,33,255):Pale258;
            for(int i=0;i<pixels.Length;i++)
            {
                float x=(i%n+.5f)/n*2-1,y=(i/n+.5f)/n*2-1;
                float r=Mathf.Sqrt(x*x+y*y),m=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));
                bool inside;
                if(sight)
                    inside=Mathf.Abs(r-.56f)<.09f ||
                       (m>=.31f && m<.86f && Mathf.Min(Mathf.Abs(x),Mathf.Abs(y))<.08f);
                else
                {
                    float slash=Mathf.Abs(x+y);
                    bool lid=Mathf.Abs(Mathf.Abs(y)-.54f*(1-1.13f*x*x))<.106f && Mathf.Abs(x)<.93f;
                    inside=(slash<.14f && m<.81f) || (slash>.30f && (lid || r<.29f));
                }
                ink.a=inside?(byte)255:(byte)0;
                pixels[i]=ink;
            }
            icon.SetPixels32(pixels);
            icon.Apply(true,true);
            return icon;
        }
        static void NearlEye258(Vector2 center)
        {
            GUI.DrawTexture(new Rect(center.x-5,center.y-5,10,10),NearlMark258(false));
        }
        static void NearlReticle258(Rect card)
        {
            const float width=20*NearlPx258;
            var box=new Rect(card.xMax-width,card.y,width,width);
            DeployFill(box,Light258);
            GUI.DrawTexture(box,NearlMark258(true));
        }

        // Roster HP can be stale or private. Only the current team-visible
        // hero supplies a health fraction. Never consult remembered positions.
        static int NearlHealth258(Unit[] visible,Unit row)
        {
            if(row!=null && row.alive && visible!=null)
                foreach(var u in visible)
                    if(u?.id==row.id && u.kind=="hero" && u.hero==row.hero && u.team==row.team &&
                       u.alive && u.maxHp>0 && u.hp>0)
                        return Mathf.Clamp(Mathf.CeilToInt(100f*u.hp/u.maxHp),1,100);
            return -1;
        }

        void NearlDrawSeat258(Rect box,int i,Unit row,bool hot)
        {
            bool solo=nearlCount258==1,dead=!row.alive;
            DeployFill(box,dead?new Color32(20,30,37,255):hot?new Color32(52,49,40,255):Card258);
            var pic=NearlRect258(box,0,0,solo?78:91.2f,solo?60:59);
            NearlFace258(pic,row.hero,dead);
            string name=ScoreOperatorName(row.hero);
            var text=solo?NearlRect258(box,88,8,126,21):NearlRect258(box,1,61,89.2f,21);
            var style=solo?nearlTitle258:nearlLabel258;
            if(!solo)style.fontSize=name.Length>=7?8:9;
            BattleLabel(text,name,style,dead?new Color32(136,153,165,255):hot?Light258:Color.white);
            int hp=NearlHealth258(localView.units,row);
            if(dead)
            {
                int left=ScoreRespawnSeconds257E(row,options.team);
                if(left>0)
                {
                    string sec=nearlNumbers258[i].Get(left);
                    var number=new Rect(pic.center.x-4-sec.Length*4.5f,pic.y,sec.Length*9f,pic.height);
                    BattleLabel(new Rect(number.x,number.y+1,number.width,number.height),sec,nearlTimer258,Color.black);
                    BattleLabel(number,sec,nearlTimer258,Color.white);
                    BattleLabel(new Rect(number.xMax,pic.y+2,10,pic.height),"秒",nearlSmall258,Pale258);
                }
                BattleLabel(solo?NearlRect258(box,89,30,112,18):NearlRect258(box,0,81,91,18),
                    "已阵亡",solo?nearlDetail258:nearlSmall258,Pale258);
            }
            else if(hp<0)
            {
                var fog=solo?NearlRect258(box,88,31,60,17):NearlRect258(box,21,81,60,17);
                NearlEye258(new Vector2(fog.x+5,fog.center.y));
                fog.x+=11;
                BattleLabel(fog,"无视野",nearlDetail258,Pale258);
            }
            else
            {
                var track=solo?NearlRect258(box,88,36,86,4):NearlRect258(box,10,88,42,4);
                var val=new Rect(track.xMax+1,track.center.y-6,23,12);
                DeployFill(track,new Color32(82,97,107,255));
                track.width*=hp*.01f;
                DeployFill(track,new Color32(228,124,107,255));
                BattleLabel(val,nearlNumbers258[i].Get(hp,"","%"),nearlSmall258,new Color32(251,199,188,255));
            }
            PrtsFrame(box,hot?Light258:new Color32(81,100,112,115),hot?1.4f:NearlPx258);
            if(hot)NearlReticle258(box);
        }

        void NearlDrawPicker258(Rect panel,Unit me)
        {
            NearlBackdrop258(panel);
            var mouse=Event.current.mousePosition;
            // Update reports the OS cursor; Repaint can supply a sentinel when
            // a hidden or unfocused window has no IMGUI pointer. Compare like with like.
            if(nearlKeyboard258)
            {
                DesktopBattleArea(out var now);
                if((now-nearlPointer258).sqrMagnitude>2.25f)nearlKeyboard258=false;
            }
            if(!nearlKeyboard258)nearlFocus258=nearlCount258==1?0:NearlHit258(panel,mouse);
            string key=MouseScheme?"E":"R";
            int pad=key.Length>1?12:0;
            var tag=NearlRect258(panel,10,10,19+pad,18);
            DeployFill(tag,Light258);
            BattleLabel(tag,key,nearlKey258,Card258);
            BattleLabel(NearlRect258(panel,38+pad,6,71,25),"逐夜烁光",nearlTitle258,Color.white);
            DeployFill(NearlRect258(panel,110+pad,12,1,14),Edge258);
            BattleLabel(NearlRect258(panel,120+pad,7,nearlCount258==1?62:296,23),
                NearlSelectionHint(me),nearlDetail258,Pale258);
            var cancel=NearlBack258(panel);
            var esc=new Rect(cancel.xMax-39,cancel.center.y-5.5f,17,11);
            var color=cancel.Contains(mouse)?Color.white:(Color)Pale258;
            PrtsFrame(esc,Edge258,NearlPx258);
            BattleLabel(esc,"Esc",nearlSmall258,color);
            BattleLabel(new Rect(esc.xMax+1,cancel.y,20,cancel.height),"取消",nearlSmall258,color);
            for(int i=0;i<nearlCount258;i++)
            {
                var row=NearlSeat258(nearlSeats258[i]);
                if(row!=null)NearlDrawSeat258(NearlCard258(panel,i),i,row,
                    nearlFocus258==i && RosterTarget52(me,row));
            }
        }

        float NearlDrawNote258(Rect dock,Unit me,NearlNotice258 note,float top)
        {
            float remaining=note.end-localView.time;
            bool waiting=note.phase==NearlPhase258.Waiting || note.phase==NearlPhase258.Incoming;
            Color tone=note.phase==NearlPhase258.Waiting?Light258:note.phase==NearlPhase258.Arrived?Mint258:Alert258;
            var panel=NearlBox258(dock,me,top,325,59);
            NearlBackdrop258(panel);
            NearlFace258(NearlRect258(panel,8,7,42,42),note.portrait,false);
            BattleLabel(NearlRect258(panel,60,5,189,23),note.title,nearlTitle258,
                note.phase==NearlPhase258.Waiting?Color.white:tone);
            BattleLabel(NearlRect258(panel,60,29,204,20),note.detail,nearlDetail258,Pale258);
            float value=waiting?remaining:note.phase==NearlPhase258.Arrived?note.duration:Remaining(me.skillCd,2);
            if(value>0)
            {
                string text;
                if(waiting)
                {
                    int tenth=Mathf.Max(1,Mathf.CeilToInt(value*10-.0001f));
                    if(tenth<nearlTimes258.Length)
                        text=nearlTimes258[tenth]??=(tenth*.1f).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
                    else text=(tenth*.1f).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
                }
                else text=nearlNumbers258[0].Get(Mathf.CeilToInt(value));
                BattleLabel(NearlRect258(panel,248,11,54,33),text,nearlClockText258,tone);
                BattleLabel(NearlRect258(panel,304,18,12,24),"s",nearlKey258,tone);
            }
            var line=NearlRect258(panel,1,55,323,3);
            DeployFill(line,new Color32(43,58,66,255));
            if(waiting)line.width*=Mathf.Clamp01(remaining/note.duration);
            DeployFill(line,tone);
            return panel.y;
        }

        void DrawNearl258(Rect dock,Unit me)
        {
            if(Event.current.type!=EventType.Repaint || !PcBattle53 || playingReplay!=null ||
                me==null || nativeRoom?.Reconnecting==true || !Application.isFocused || ControlsOpen || dockMenu)return;
            ObserveNearl258();
            bool choose=ChoosingNearl258,own=nearlSelf258.Active(localView.time),threat=nearlThreat258.Active(localView.time);
            if(!choose && !own && !threat)return;
            PrepareNearl258();
            float top=ShowBattleNotice?dock.y-32:nearlHintTop258>0?Mathf.Min(dock.y,nearlHintTop258):dock.y;
            if(choose)
            {
                var panel=NearlPanel258(dock,me);
                NearlDrawPicker258(panel,me);
                top=panel.y;
            }
            else if(own)top=NearlDrawNote258(dock,me,nearlSelf258,top);
            if(threat)NearlDrawNote258(dock,me,nearlThreat258,top);
        }
    }
}
#endif
