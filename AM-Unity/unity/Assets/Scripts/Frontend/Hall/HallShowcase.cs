using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly string[] ShowcaseIds={"chen","texas2","wisdel","exusiai"};
        static readonly string[] ShowcaseNames={"CH'EN","TEXAS","WIŠ'ADEL","EXUSIAI"};
        string previewHero;
        ContentEntry ShowcaseHero=>RosterHero(previewHero)??RosterHero(options.hero);
        string showcaseId,showcaseName,showcaseRole;
        int showcaseIndex;
        float showcaseWidth;

        void HallBackdrop(Rect screen)
        {
            if(Event.current.type!=EventType.Repaint)return;
            if(hallPage!=HallPage.Home || JoinedRoom || editingSeat)
            {
                BoardBackdrop(screen);
                return;
            }
            DrawPoster(screen,HallPortrait(ShowcaseHero));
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
            if(HallHit(ui.Sound))ToggleSound();
            DeployFill(ui.Sound,SkyOver(ui.Sound)?HallBlue:new Color32(7,21,36,225));
            Glass(ui.Sound,Opacity(Color.white,.35f),0,1);
            DrawMark(SkySquare(ui.Sound.center,28),soundMuted?Mark.Mute:Mark.Sound,Color.white);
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
            if(HallTile(ui.Shop,"Shop")){Navigate(HallPage.Equipment);return;}
            var network=ui.Network;
            if(HallHit(network)){OpenHallDialog(HallDialog.Network);return;}
            HallPlate(InsetHorizontal(network,4),.08f,SkyOver(network)?HallBlue:new Color32(0,172,217,250));
            DrawMark(SkySquare(new Vector2(network.x+43,network.center.y),37),Mark.Squad,Color.white);
            SkyText(new Rect(network.x+78,network.y,180,network.height),"联机组队",27,Color.white,LeftText);
            TerminalArrow(new Vector2(network.xMax-30,network.center.y),Color.white,7);
            if(HallHit(ui.Summary)){Navigate(HallPage.Rules);return;}
            if(HallHit(ui.HomeQuick)){QuickBattle();return;}
            HallPlate(ui.Summary,.0875f,SkyOver(ui.Summary)?HallBlue:Opacity(HallInk,.87f));
            HallPlate(ui.HomeQuick,.0875f,SkyOver(ui.HomeQuick)?HallBlue:Opacity(HallInk,.9f));
            DrawMark(SkySquare(new Vector2(ui.Summary.x+23,ui.Summary.center.y),19),Mark.Edit,Color.white);
            var label=GameSummary()+"  ·  "+RosterHero(options.hero)?.LobbyName;
            SkyText(new Rect(ui.Summary.x+43,ui.Summary.y,362,ui.Summary.height),label,
                Mathf.Clamp(360/Mathf.Max(1,label.Length),13,17),Color.white,LeftText);
            SkyText(ui.HomeQuick,"快速开战",18,SkyOver(ui.HomeQuick)?Color.white:HallCyan);
            if(HallHit(ui.Operator))
            {
                var id=ShowcaseHero?.id;
                Navigate(HallPage.Operators);
                inspectedHero=id;
                albumDetails=true;
                return;
            }
            if(HallHit(ui.Portrait(4))){Navigate(HallPage.Operators);return;}
            DrawShowcase(ui);
            if(HallHit(ui.ViewArt)){hallHidden=true;return;}
            if(HallHit(ui.Guide)){ShowControls();return;}
            float y=ui.height-60;
            HallSprite(new Rect(68,y-11,62,23),"Art");
            HallSprite(new Rect(181,y-11,96,23),"Guide");
            DeployFill(new Rect(155,y-10,1,20),Opacity(Color.white,.45f));
            for(int i=0;i<HallToolNames.Length;i++)
            {
                var link=ui.HomeTool(i);
                if(HallHit(link)){OpenHallTool(i);return;}
                SkyText(link,HallToolNames[i],17,SkyOver(link)?HallCyan:Color.white,shadow:true);
            }
            DeployFill(new Rect(735,y,ui.width-1026,1),Opacity(Color.white,.26f));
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
            var hero=ShowcaseHero;
            if(hero==null)return;
            var title=hero.LobbyName;
            if(showcaseId!=hero.id)
            {
                showcaseId=hero.id;
                showcaseIndex=Array.IndexOf(ShowcaseIds,hero.id);
                showcaseName=showcaseIndex>=0?ShowcaseNames[showcaseIndex]:hero.id.ToUpperInvariant();
                showcaseRole=hero.role??"";
                int font=title.Length>2?55:82;
                showcaseWidth=TerminalText(font,Color.white,true).CalcSize(new GUIContent(title)).x;
            }
            var area=ui.Operator;
            float y=area.y;
            HallSprite(new Rect(68,y+7,27,27),"Sword");
            SkyText(new Rect(103,y,635,40),showcaseRole+(hero.id==options.hero?"     当前出战":"     立绘预览"),19,Color.white,LeftText,shadow:true);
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
                    previewHero=choice.id;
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
