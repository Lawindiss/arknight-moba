using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Indices follow the displayed order, including the five navigation ticks.
        static readonly string[] TerminalHints={
            "创建或加入房间，与好友联机对战。",
            "自由选择干员，AI 补齐双方空位。",
            "排位暂未开放，可进入本地 5v5 禁选练习。",
            "机关直道单挑，或在更多玩法中选择特殊规则。",
            "选择战场与人数，配置本地对战或联机房间。"
        };
        static readonly string[] TerminalLaunch={"联机大厅","选择干员","禁选练习","单挑对决","设置房间"};
        static readonly Color[] ModeAccents={
            new Color32(11,180,152,255),new Color32(33,220,255,255),new Color32(240,168,68,255),
            new Color32(255,106,71,255),new Color32(150,118,227,255)
        };
        readonly List<string> hallRoster=new List<string>(ShowcaseIds);
        readonly Texture2D[] modePreviews=new Texture2D[5];
        int terminalMode=1;
        float previewStart;

        // The five flipbooks are private to this screen and can occupy 20 MB
        // on desktop. Do not keep them resident during a match.
        void ReleaseModePreviews()
        {
            for(int i=0;i<modePreviews.Length;i++)
            {
                if(modePreviews[i]!=null)Resources.UnloadAsset(modePreviews[i]);
                modePreviews[i]=null;
            }
        }

        void PreviewMode(int mode)
        {
            if(terminalMode==mode)return;
            terminalMode=mode;
            previewStart=Time.unscaledTime;
        }

        void DrawBattleTerminal(HallLayout ui)
        {
            if(HallHit(ui.Back)){PreviousPage();return;}
            HallShadow(ui.Back);
            HallSprite(ui.Back,"Back");
            HallSprite(new Rect(292,48,325,48),"Heading");
            HallSprite(new Rect(ui.width-233,ui.height-109,182,53),"BoardLogo");

            for(int i=0;i<5;i++)
            {
                var tile=ui.Mode(i);
                bool selected=HallHit(tile);
                if(selected || SkyOver(tile))PreviewMode(i);
                if(selected && (i==0 || i==4))
                {
                    OpenHallDialog(i==0?HallDialog.Network:HallDialog.Custom);
                    return;
                }
                HallShadow(tile,i==terminalMode?1.25f:1);
                HallSprite(tile,(i==terminalMode?"ModeOn":"Mode")+i);
                if(i==2)
                    SkyText(new Rect(tile.x+136,tile.y+43,105,23),"排位未开放",14,
                        terminalMode==2?new Color32(255,210,123,255):HallGray,LeftText,false);
            }

            var guide=ui.Center(865,180,110,60);
            if(HallHit(guide)){ShowControls();return;}
            HallSprite(ui.Center(875,180,91,60),"Controls");
            for(int i=0;i<3;i++)
            {
                var tile=ui.Shortcut(i);
                if(HallHit(InsetHorizontal(tile,6)))
                {
                    if(i==0)Navigate(HallPage.Practice);
                    else if(i==1){if(EnsureLocalEngine())OpenLibrary();}
                    else trialPrompt=true;
                    return;
                }
                HallShadow(InsetHorizontal(tile,10),.65f);
                HallSprite(tile,(SkyOver(tile)?"ShortcutOn":"Shortcut")+i);
            }
            if(HallHit(ui.Roster)){OpenHallDialog(HallDialog.Roster);return;}
            if(HallHit(ui.Party)){OpenHallDialog(HallDialog.Party);return;}
            DrawPreparation(ui);
            for(int i=0;i<5;i++)
                if(HallHit(ui.Slide(i)))PreviewMode(i);
            DrawModePreview(ui);
            if(HallHit(ui.Launch))
            {
                switch(terminalMode)
                {
                    case 0:OpenHallDialog(HallDialog.Network);break;
                    case 1:SelectArena(0);break;
                    case 2:SelectArena(1);break;
                    case 3:SelectArena(2);break;
                    case 4:OpenHallDialog(HallDialog.Custom);break;
                }
                return;
            }

            if(TerminalLink(ui.More,Mark.Battle,"更多玩法")){Navigate(HallPage.Modes);return;}
            if(TerminalLink(ui.Workshop,Mark.Workshop,"地图工坊")){if(EnsureLocalEngine())OpenWorkshop();return;}
            if(TerminalLink(ui.Quick,Mark.Advance,options.draft?"进入禁选":options.training?"快速训练":"快速开战"))
            {
                ReleaseModePreviews();
                LaunchDeployment(false);
                return;
            }
            if(Event.current.type==EventType.Repaint)
                SkyText(ui.Center(661,732,482,56),GameSummary(),17,HallGray,LeftText,false);
            HallProfileLink(ui,true);
        }

        static Rect InsetHorizontal(Rect r,float pad)=>new Rect(r.x+pad,r.y,r.width-2*pad,r.height);

        bool TerminalLink(Rect r,Mark mark,string label)
        {
            bool hit=HallHit(r);
            var color=SkyOver(r)?HallBlue:HallInk;
            DrawMark(new Rect(r.x+7,r.y+16,24,24),mark,color);
            SkyText(new Rect(r.x+43,r.y,r.width-44,r.height),label,19,color,LeftText);
            return hit;
        }

        void DrawPreparation(HallLayout ui)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var roster=ui.Roster;
            HallShadow(roster);
            HallSprite(roster,"Roster");
            SkyText(ui.Center(537,258,273,33),"已预选 "+hallRoster.Count+" 名干员",17,Body,LeftText,false);
            for(int i=0;i<4;i++)
            {
                var r=ui.Center(537+i*70,300,65,117);
                // The card edges lean as a group. Clip each face to its own slot.
                var before=GUI.matrix;
                var shear=Matrix4x4.identity;
                shear.m01=-.105f;
                shear.m03=r.center.y*.105f;
                GUI.matrix=before*shear;
                DeployFill(r,new Color32(48,71,91,255));
                if(i<hallRoster.Count)
                {
                    var hero=RosterHero(hallRoster[i]);
                    var image=hero==null?null:PortraitOf(hero);
                    if(image!=null)GUI.DrawTexture(r,image,ScaleMode.ScaleAndCrop);
                    Fade(new Rect(r.x,r.yMax-34,r.width,34),Opacity(HallInk,.65f),true);
                    DeployFill(new Rect(r.x,r.yMax-3,r.width,3),hero?.id==options.hero?HallCyan:Body);
                }
                else SkyText(r,"+",32,Body);
                GUI.matrix=before;
            }
            var party=ui.Party;
            HallShadow(party);
            HallSprite(party,"Party");
            SkyText(ui.Center(686,481,107,34),"1 / 5",22,HallBlue,RightText);
            SkyText(ui.Center(517,518,275,32),"房间组队",17,HallGray,LeftText,false);
            var me=RosterHero(AvatarId);
            if(me!=null)GUI.DrawTexture(ui.Center(517,560,49,55),PortraitOf(me),ScaleMode.ScaleAndCrop);
            HallSprite(ui.Center(517,632,276,48),"Invite");
            if(SkyOver(roster))Glass(roster,HallCyan,0,2);
            if(SkyOver(party))Glass(party,HallBlue,0,2);
        }

        void DrawModePreview(HallLayout ui)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var panel=ui.Preview;
            HallShadow(panel,1.5f);
            int mode=terminalMode;
            if(modePreviews[mode]==null)
                modePreviews[mode]=Resources.Load<Texture2D>(HallArt+"Preview"+mode);
            var clip=modePreviews[mode];
            if(clip!=null)
            {
                // 48 frames in 8 columns. Inset half a texel to avoid sampling a neighbour.
                float duration=mode==0 || mode==4?2.88f:3;
                int f=hallMotion?Mathf.FloorToInt((Time.unscaledTime-previewStart)*48/duration)%48:0;
                float u=.5f/clip.width,v=.5f/clip.height;
                GUI.DrawTextureWithTexCoords(panel,clip,new Rect(f%8/8f+u,(5-f/8)/6f+v,1/8f-2*u,1/6f-2*v));
            }
            else DeployFill(panel,HallInk);
            HallSprite(ui.Center(894,461,325,91),"Title"+mode);
            SkyText(ui.Center(894,549,514,34),TerminalHints[mode],18,Color.white,LeftText,false,true);
            var r=ui.Launch;
            DeployFill(r,SkyOver(r)?new Color32(255,132,58,255):HallOrange);
            SkyText(new Rect(r.x+10,r.y,131,r.height),TerminalLaunch[mode],23,Color.white);
            DrawMark(new Rect(r.x+140,r.y+18,25,25),Mark.Advance,Color.white);
            for(int i=0;i<5;i++)
            {
                var tick=ui.Slide(i);
                DeployFill(new Rect(tick.x+3,tick.center.y-2,24,4),
                    mode==i || SkyOver(tick)?ModeAccents[i]:Opacity(Color.white,.44f));
            }
        }
    }
}
