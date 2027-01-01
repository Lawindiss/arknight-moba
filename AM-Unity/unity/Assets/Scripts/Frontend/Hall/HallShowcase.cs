using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly string[] ShowcaseIds={"chen","texas2","wisdel","exusiai"};
        static readonly string[] ShowcaseNames={"CH'EN","TEXAS","WIŠ'ADEL","EXUSIAI"};
        static readonly string[] ShowcaseRoles={"近卫    /    上路","特种    /    打野","狙击    /    下路","狙击    /    下路"};
        string showcaseId,showcaseName,showcaseRole;
        int showcaseIndex;
        float showcaseWidth;

        void HallBackdrop(Rect screen)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(hallPage==HallPage.Terminal)
            {
                if(boardCity==null)boardCity=Resources.Load<Texture2D>(HallArt+"Board");
                GUI.DrawTexture(screen,boardCity,ScaleMode.ScaleAndCrop);
                return;
            }
            if(hallCity==null)hallCity=Resources.Load<Texture2D>(HallArt+"City");
            if(hallShade==null)hallShade=Resources.Load<Texture2D>(HallArt+"Shade");
            GUI.DrawTexture(screen,hallCity,ScaleMode.ScaleAndCrop);
            var hero=RosterHero(options.hero);
            var texture=HallPortrait(hero);
            var safe=MobileSafe(screen);
            if(texture!=null)
            {
                bool chen=texture==titlePortrait;
                bool compact=!chen && texture!=firstPortrait && texture!=activeCover;
                float w=screen.width,h=screen.height;
                float size=Mathf.Min(safe.width,safe.height*1.92f);
                float width=size*(chen?1.32f:compact?.67f:.98f);
                float height=width*texture.height/texture.width;
                float center=safe.x+safe.width*.338f;
                float x=center-width*(chen?.48f:.5f);
                float y=h*(chen?.365f:.42f)-height*(chen?.4f:.42f);
                if(compact)
                {
                    width=Mathf.Min(w*.73f,h*1.32f);
                    height=h;
                    x=0;y=0;
                }
                if(texture==firstPortrait)x-=width*.145f;
                var poster=new Rect(x,y,width,height);
                if(!chen && HallEffects())
                {
                    var uv=new Rect(0,0,1,1);
                    if(compact)
                    {
                        float aspect=width*texture.height/(height*texture.width);
                        uv.width=Mathf.Min(1,aspect);
                        uv.height=Mathf.Min(1,1/aspect);
                        uv.center=new Vector2(.5f,.5f);
                    }
                    hallSurface.SetVector("_Region",new Vector4(uv.x+.58f*uv.width,uv.xMax,0,0));
                    HallSurface(poster,texture,uv,0);
                }
                else GUI.DrawTexture(poster,texture,ScaleMode.ScaleAndCrop);
            }
            GUI.DrawTexture(screen,hallShade);
            if(!hallMotion || hallHidden)return;
            for(int i=0;i<28;i++)
            {
                float t=Time.unscaledTime*.17f+i*5.42f;
                float x=screen.width*(Mathf.Repeat(i*.618f,1)+.016f*Mathf.Sin(t));
                float y=screen.height*(Mathf.Repeat(i*.307f,1)+.055f*Mathf.Cos(t));
                float d=(.0013f+i%4*.00055f)*screen.width;
                DrawMark(new Rect(x,y,d,d),Mark.Diamond,Opacity(Color.white,.29f+.23f*Mathf.Sin(t)));
            }
        }

        string hoveredTile;
        float tileEntered;

        bool HallTile(Rect r,string key)
        {
            var hit=HallHit(InsetHorizontal(r,3));
            if(Event.current.type!=EventType.Repaint)return hit;
            float sweep=-1;
            if(SkyOver(r))
            {
                if(hoveredTile!=key){hoveredTile=key;tileEntered=Time.unscaledTime;}
                float elapsed=Time.unscaledTime-tileEntered;
                sweep=hallMotion?Mathf.Clamp01(elapsed*2):1;
                if(hallMotion)r.x-=Mathf.SmoothStep(0,9,elapsed/.18f);
                if(GUIUtility.hotControl!=0)r=InsetBox(r,3);
            }
            else if(hoveredTile==key)hoveredTile=null;
            HallShadow(InsetBox(r,6));
            HallSprite(r,key,sweep);
            return hit;
        }

        void DrawHall(HallLayout ui)
        {
            if(hallHidden)
            {
                if(HallHit(new Rect(0,0,ui.width,ui.height)))hallHidden=false;
                return;
            }

            if(HallHit(ui.Settings)){Navigate(HallPage.Settings);return;}
            if(HallHit(ui.Mail))
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN || UNITY_ANDROID
                OpenBalanceBulletin258();
#else
                OpenHallDialog(HallDialog.News);
#endif
                return;
            }
            HallSprite(ui.Settings,"Settings");
            HallSprite(ui.Mail,UnreadHallNews?"MailNew":"Mail");
            if(SkyOver(ui.Settings))Glass(ui.Settings,HallCyan,0,2);
            if(SkyOver(ui.Mail))Glass(ui.Mail,HallCyan,0,2);
            if(HallTile(ui.Battle,"Battle")){Navigate(HallPage.Terminal);return;}
            if(HallTile(ui.Loadout,"Loadout")){Navigate(HallPage.Loadout);return;}
            if(HallTile(ui.Operators,"Operators")){Navigate(HallPage.Operators);return;}
            if(HallTile(ui.Shop,"Shop")){OpenHallDialog(HallDialog.Shop);return;}
            if(HallTile(ui.Comms,"Comms")){OpenHallDialog(HallDialog.Comms);return;}
            if(HallHit(ui.Operator) || HallHit(ui.Portrait(4))){Navigate(HallPage.Operators);return;}
            DrawShowcase(ui);
            if(HallHit(ui.ViewArt)){hallHidden=true;return;}
            if(HallHit(ui.Guide)){ShowControls();return;}
            float y=ui.height-60;
            HallSprite(new Rect(68,y-11,62,23),"Art");
            HallSprite(new Rect(181,y-11,96,23),"Guide");
            DeployFill(new Rect(155,y-10,1,20),Opacity(Color.white,.45f));
            DeployFill(new Rect(301,y,ui.width-592,1),Opacity(Color.white,.26f));
            HallSprite(new Rect(ui.width-266,y-30,210,61),"Logo");
            if(SkyOver(ui.ViewArt) || SkyOver(ui.Guide))
            {
                var line=SkyOver(ui.ViewArt)?ui.ViewArt:ui.Guide;
                DeployFill(new Rect(line.x+9,y+18,line.width-18,2),HallCyan);
            }
            HallProfileLink(ui,false);
        }

        void DrawShowcase(HallLayout ui)
        {
            var hero=RosterHero(options.hero);
            if(hero==null)return;
            var title=hero.LobbyName;
            if(showcaseId!=hero.id)
            {
                showcaseId=hero.id;
                showcaseIndex=Array.IndexOf(ShowcaseIds,hero.id);
                showcaseName=showcaseIndex>=0?ShowcaseNames[showcaseIndex]:hero.id.ToUpperInvariant();
                showcaseRole=showcaseIndex>=0?ShowcaseRoles[showcaseIndex]:hero.role;
                int font=title.Length>2?55:82;
                showcaseWidth=TerminalText(font,Color.white,true).CalcSize(new GUIContent(title)).x;
            }
            var area=ui.Operator;
            float y=area.y;
            HallSprite(new Rect(68,y+7,27,27),"Sword");
            SkyText(new Rect(103,y,635,40),showcaseRole,19,Color.white,LeftText,shadow:true);
            SkyText(new Rect(67,y+25,630,106),title,title.Length>2?55:82,Color.white,LeftText,shadow:true);
            SkyText(new Rect(85+showcaseWidth,y+86,460,42),showcaseName,26,Color.white,LeftText,shadow:true);
            for(int i=0;i<4;i++)
            {
                var choice=i==3 && showcaseIndex<0?hero:RosterHero(ShowcaseIds[i]);
                if(choice==null || choice.unavailable)continue;
                var r=ui.Portrait(i);
                bool selected=choice.id==hero.id;
                if(HallHit(r) && !selected)
                {
                    options.hero=choice.id;
                    options.scrim=null;
                    inspectedHero=null;
                    SaveSelection();
                    media?.PlaySelection(choice.id);
                    return;
                }
                if(Event.current.type!=EventType.Repaint)continue;
                var face=PortraitOf(choice);
                DeployFill(r,HallInk);
                if(face!=null)GUI.DrawTexture(r,face,ScaleMode.ScaleAndCrop);
                if(!selected && !SkyOver(r))DeployFill(r,new Color32(12,25,38,72));
                Glass(r,selected || SkyOver(r)?HallCyan:Opacity(Color.white,.55f),0,selected?3:1);
                if(selected)
                {
                    DeployFill(new Rect(r.x,r.yMax+4,r.width,3),HallCyan);
                    DrawMark(new Rect(r.xMax-14,r.y,14,14),Mark.Diamond,HallCyan);
                }
            }
            HallSprite(ui.Portrait(4),"Grid");
            if(SkyOver(ui.Portrait(4)))Glass(ui.Portrait(4),HallCyan,0,2);
        }

        bool UnreadHallNews
        {
            get
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                return PlayerPrefs.GetInt(BalanceReadKey258,0)==0;
#else
                return PlayerPrefs.GetString(HallPref("news"))!=Application.version;
#endif
            }
        }
    }
}
