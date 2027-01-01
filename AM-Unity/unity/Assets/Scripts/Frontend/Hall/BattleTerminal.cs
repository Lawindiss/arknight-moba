using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Indices follow the displayed order, including the five navigation ticks.
        static readonly string[] HallToolNames={"训练中心","战斗录像","合约试炼","地图工坊"};
        static readonly Mark[] HallToolMarks={Mark.Target,Mark.Replay,Mark.Trial,Mark.Workshop};
        static readonly string[] TerminalNames={"联机组队","自由选人","禁选对战","单挑对决","自定义"};
        static readonly string[] TerminalTags={"MULTIPLAYER","FREE PICK","DRAFT","DUEL","CUSTOM"};
        static readonly Mark[] TerminalMarks={Mark.Squad,Mark.Operators,Mark.Hexagon,Mark.Battle,Mark.Adjust};
        static readonly string[] TerminalHints={
            "创建或加入房间，与好友联机对战。",
            "选一名干员，与电脑队友一同作战。",
            "双方交替禁用与选取，确认阵容后开战。",
            "机关直道，单路一对一。",
            "选择战场、人数与选人规则。"
        };
        static readonly string[] TerminalLaunch={"联机组队","选择干员","设置规则","选择干员","设置房间"};
        static readonly Color[] ModeAccents={
            new Color32(11,180,152,255),new Color32(33,220,255,255),new Color32(240,168,68,255),
            new Color32(255,106,71,255),new Color32(150,118,227,255)
        };
        readonly List<ContentEntry> frequentHeroes=new List<ContentEntry>();
        readonly Texture2D[] modePreviews=new Texture2D[5];
        int terminalMode=1,selectedMode=1;
        void QuickBattle()
        {
            ReleaseModePreviews();
            if(options.hexMode)LaunchHex254();
            else LaunchDeployment(false);
        }

        void OpenHallTool(int index)
        {
            switch(index)
            {
                case 0:Navigate(HallPage.Practice);break;
                case 1:if(EnsureLocalEngine())OpenLibrary();break;
                case 2:trialPrompt=true;break;
                case 3:if(EnsureLocalEngine())OpenWorkshop();break;
            }
        }

        void ReadFavorites()
        {
            frequentHeroes.Clear();
            foreach(var hero in frontCatalog.heroes)
                if(Favorites.Contains(hero.id))frequentHeroes.Add(hero);
        }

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

            int hover=-1;
            for(int i=0;i<5;i++)
            {
                var tile=ui.Mode(i);
                if(SkyOver(tile))hover=i;
                if(HallHit(tile) || HallHit(ui.Slide(i)))
                {
                    selectedMode=i;
                    PreviewMode(i);
                }
                if(Event.current.type!=EventType.Repaint)continue;
                bool active=selectedMode==i;
                var accent=ModeAccents[i];
                HallShadow(tile,active?1.25f:1);
                DeployFill(tile,active?HallInk:Color.white);
                DeployFill(new Rect(tile.x,tile.y,5,tile.height),accent);
                DrawMark(SkySquare(new Vector2(tile.x+43,tile.center.y),44),TerminalMarks[i],active?accent:HallInk);
                SkyText(new Rect(tile.x+84,tile.y+9,179,43),TerminalNames[i],24,active?Color.white:HallInk,LeftText);
                SkyText(new Rect(tile.x+85,tile.y+46,176,22),TerminalTags[i],13,active?HallCyan:HallGray,LeftText);
                TerminalArrow(new Vector2(tile.xMax-25,tile.center.y),active?HallCyan:HallGray,6);
                if(hover==i)Glass(tile,HallBlue,0,2);
            }
            // Only the poster follows the mouse. Leaving a tile restores the confirmed mode.
            if(Event.current.type==EventType.Repaint && GUI.enabled)PreviewMode(hover>=0?hover:selectedMode);
            var guide=ui.Center(856,180,114,60);
            if(HallHit(guide)){ShowControls();return;}
            DrawUtilityIcon(new Vector2(guide.x+12,guide.center.y),Mark.Help,HallInk);
            SkyText(new Rect(guide.x+26,guide.y,86,guide.height),"操作指南",16,SkyOver(guide)?HallBlue:HallInk);
            for(int i=0;i<HallToolNames.Length;i++)
            {
                var tile=ui.Shortcut(i);
                if(HallHit(tile)){OpenHallTool(i);return;}
                HallPlate(InsetHorizontal(tile,5),.3f,SkyOver(tile)?HallBlue:Color.white);
                var ink=SkyOver(tile)?Color.white:HallInk;
                DrawMark(SkySquare(new Vector2(tile.x+22,tile.center.y),17),HallToolMarks[i],ink);
                SkyText(new Rect(tile.x+33,tile.y,73,tile.height),HallToolNames[i],16,ink);
            }
            if(HallHit(ui.Roster))
            {
                Navigate(HallPage.Operators);
                onlyFavorites=frequentHeroes.Count>0;
                return;
            }
            if(HallHit(ui.Rules)){Navigate(HallPage.Rules);return;}
            DrawPreparation(ui);
            DrawModePreview(ui);
            if(HallHit(ui.Launch))
            {
                switch(selectedMode)
                {
                    case 0:OpenHallDialog(HallDialog.Network);break;
                    case 4:OpenHallDialog(HallDialog.Custom);break;
                    default:SelectArena(selectedMode-1);break;
                }
                return;
            }
            if(TerminalLink(ui.More,Mark.Battle,"更多玩法")){Navigate(HallPage.Modes);return;}
            if(PcSettingsSupported && !TouchInterface && TerminalLink(ui.Hex,Mark.Hexagon,"海克斯 5v5"))
            {SelectArena(4);return;}
            if(TerminalLink(ui.Quick,Mark.Advance,options.draft?"进入禁选":options.training?"快速训练":"快速开战"))
            {QuickBattle();return;}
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
            DeployFill(roster,HallInk);
            DeployFill(new Rect(roster.x,roster.y,roster.width,4),HallCyan);
            SkyText(ui.Center(537,216,260,46),"常用干员",25,Color.white,LeftText);
            DrawMark(ui.Center(789,228,22,22),Mark.Edit,HallCyan);
            SkyText(ui.Center(537,258,280,33),frequentHeroes.Count==0?"在干员档案中添加收藏":
                "已收藏 "+frequentHeroes.Count+" 名   ·   查看档案",17,Body,LeftText,false);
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
                if(i<frequentHeroes.Count)
                {
                    var hero=frequentHeroes[i];
                    var image=hero==null?null:PortraitOf(hero);
                    if(image!=null)GUI.DrawTexture(r,image,ScaleMode.ScaleAndCrop);
                    Fade(new Rect(r.x,r.yMax-34,r.width,34),Opacity(HallInk,.65f),true);
                    DeployFill(new Rect(r.x,r.yMax-3,r.width,3),hero?.id==options.hero?HallCyan:Body);
                }
                else SkyText(r,"+",32,Body);
                GUI.matrix=before;
            }
            var rules=ui.Rules;
            HallShadow(rules);
            DeployFill(rules,Color.white);
            DeployFill(new Rect(rules.x,rules.y,rules.width,4),HallInk);
            SkyText(ui.Center(517,478,257,46),"地图与规则",25,HallInk,LeftText);
            DrawMark(ui.Center(769,489,22,22),Mark.Gear,HallGray);
            SkyText(ui.Center(517,519,276,37),GameSummary(),18,HallGray,LeftText,false);
            string mode=FixedLineup?"固定阵容":options.training?"自由训练":options.draft?"禁选对战":
                options.hexMode?"海克斯":"自由选人";
            SkyText(ui.Center(517,562,276,50),TeamName(options.team)+"    /    "+mode,22,HallInk,LeftText);
            var edit=ui.Center(517,632,276,48);
            DeployFill(edit,HallBlue);
            SkyText(edit,"修改规则",19,Color.white);
            if(SkyOver(roster))Glass(roster,HallCyan,0,2);
            if(SkyOver(rules))Glass(rules,HallBlue,0,2);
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
            Fade(ui.Center(855,372,580,328),Opacity(DeepBlue,.94f),true);
            SkyText(ui.Center(894,449,430,34),"///   "+TerminalTags[mode],17,HallCyan,LeftText);
            SkyText(ui.Center(892,480,476,67),TerminalNames[mode],47,Color.white,LeftText);
            SkyText(ui.Center(894,549,514,34),TerminalHints[mode],18,Color.white,LeftText,false,true);
            var r=ui.Launch;
            DeployFill(r,SkyOver(r)?new Color32(255,132,58,255):HallOrange);
            SkyText(new Rect(r.x+10,r.y,131,r.height),TerminalLaunch[selectedMode],23,Color.white);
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
