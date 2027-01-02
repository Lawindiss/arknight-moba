using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        static readonly Color PickBlue=new Color32(76,186,255,255);
        static readonly Color PickRed=new Color32(255,121,109,255);
        static readonly Color PickBase=new Color32(11,25,40,255);
        static readonly Color PickBar=new Color32(16,34,50,248);
        bool pickDetails;
        bool PickOpen=>hallPage==HallPage.Pick && !editingSeat && draftView==null && !JoinedRoom;
        static float PickSide(float w)=>Mathf.Clamp(w*.208f,137,324);

        void PickBackground(float width,float height)
        {
            if(Event.current.type!=EventType.Repaint)return;
            var screen=new Rect(0,0,width,height);
            DeployFill(screen,PickBase);
            for(int i=0;i<2;i++)
            {
                var half=new Rect(i*width*.5f,0,width*.5f,height);
                var tint=i==0?PickBlue:PickRed;
                Fade(half,Opacity(tint,.12f),false,i==0);
                for(float x=half.x+8;x<half.xMax;x+=28)
                    DeployFill(new Rect(x,0,1,height),Opacity(tint,.025f));
            }
            for(float y=0;y<height;y+=28)DeployFill(new Rect(0,y,width,1),Opacity(Body,.018f));
        }

        void DrawPickPage(float width,float height)
        {
            float edge=MenuEdge(width),w=width-2*edge,side=PickSide(w);
            var hero=RosterHero(ProfileId);
            int seats=Mathf.Max(1,Array.Find(frontCatalog.maps,map=>map.id==options.map)?.teamSize??1);
            string title=options.training?"自由训练":options.hexMode?"海克斯":seats==1?"单挑对决":"自由选人";
            PickBackground(width,height);
            DeployFill(new Rect(0,0,width,48),PickBar);
            if(UtilityButton(new Rect(edge-5,3,44,41),Mark.Back))
            {
#if UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR
                if (pickDetails) pickDetails = false; else Application.Quit();
#else
                if(pickDetails)pickDetails=false;else PreviousPage();
#endif
                return;
            }
#if UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR
            SkyText(new Rect(edge+49,1,200,26),pickDetails ? "返回选人" : "退出训练版",17,Ivory,LeftText);
#else
            SkyText(new Rect(edge+49,1,200,26),"本局选人",17,Ivory,LeftText);
#endif
            SkyText(new Rect(edge+49,25,212,19),MapLabel(options.map)+"   /   "+seats+"v"+seats,11,Muted,LeftText,false);
            SkyText(new Rect(width*.5f-100,0,200,48),title,22,Color.white);
            for(int i=0;i<5;i++)
            {
                HallPlate(new Rect(width*.5f-95+7*i,20,4,8),.45f,Opacity(PickBlue,.4f+.14f*i));
                HallPlate(new Rect(width*.5f+91-7*i,20,4,8),.45f,Opacity(PickRed,.4f+.14f*i));
            }
            var favorite=new Rect(width-edge-226,7,54,34);
            if(hero!=null && DeckTab(favorite,Favorites.Contains(hero.id)?"已收藏":"收藏",Favorites.Contains(hero.id)))
                ToggleFavorite(hero.id);
            if(DeckTab(new Rect(width-edge-166,7,80,34),pickDetails?"返回列表":"技能详情"))
            {pickDetails=!pickDetails;dossierScroll=Vector2.zero;}
            if(DeckTab(new Rect(width-edge-80,7,80,34),"操作指南")){ShowControls();return;}
            float h=height-174;
            var left=new Rect(edge,57,side,h);
            var right=new Rect(width-edge-side,57,side,h);
            var grid=new Rect(left.xMax+10,57,w-2*(side+10),h);
            DrawPickTeam(left,"A",seats);
            DrawPickTeam(right,"E",seats);
            DeployFill(grid,Opacity(PickBase,.73f));
            if(pickDetails && hero!=null)DrawDeployProfile(grid,hero);
            else DrawRosterBrowser(grid,frontCatalog);
            DrawDeploySupport(new Rect(edge,height-109,w,43),options.summons);
            DeployFill(new Rect(0,height-59,width,59),PickBar);
            DeployFill(new Rect(edge,height-59,w,1),Opacity(Body,.32f));
#if UNITY_STANDALONE_WIN && ASH_BALANCE_TRAINING && !UNITY_EDITOR
            DrawTrainingActions(new Rect(edge,height-52,w,39));
#else
            DrawLocalActions(new Rect(edge,height-52,w,39));
#endif
        }

        void DrawPickTeam(Rect area,string team,int size)
        {
            bool blue=team=="A",ours=team==options.team;
            var accent=blue?PickBlue:PickRed;
            DeployFill(area,Opacity(accent,.045f));
            var crest=blue?Mark.Triangle:Mark.Diamond;
            DrawMark(SkySquare(new Vector2(blue?area.x+16:area.xMax-16,area.y+17),17),crest,accent);
            SkyText(new Rect(area.x+32,area.y,area.width-64,34),TeamName(team),15,accent,blue?LeftText:RightText);
            SkyText(new Rect(area.x+7,area.y,area.width-14,34),blue?"BLUE TEAM":"RED TEAM",10,accent,blue?RightText:LeftText);
            DeployFill(new Rect(area.x,area.y+34,area.width,2),accent);
            float row=Mathf.Min((area.height-41)/size,size==1?159:132);
            float y=area.y+41;
            if(size==1)y+=(area.height-41-row)*.5f;
            for(int i=0;i<size;i++)
            {
                // Only the local player is known. Actual AI picks and lanes are decided by the match.
                bool me=ours && i==0;
                var hero=me?RosterHero(options.hero):null;
                var r=new Rect(area.x,y+i*row,area.width,row-5);
                DeployFill(r,Opacity(accent,me?.23f:.078f));
                DeployFill(new Rect(blue?r.x:r.xMax-3,r.y,3,r.height),Opacity(accent,me?1:.58f));
                float d=Mathf.Min(r.height-10,Mathf.Min(r.width*.30f,83));
                var face=new Rect(blue?r.x+9:r.xMax-9-d,r.center.y-d*.5f,d,d);
                DeployFill(face,PickBase);
                if(hero!=null)
                {
                    var img=PortraitOf(hero);
                    if(img!=null && Event.current.type==EventType.Repaint)
                        GUI.DrawTexture(face,img,ScaleMode.ScaleAndCrop);
                    Glass(face,accent,0,1);
                }
                else
                {
                    DrawMark(SkySquare(face.center,d*.5f),crest,Opacity(accent,.74f));
                    Glass(face,Opacity(accent,.36f),0,1);
                }
                float x=blue?face.xMax+8:r.x+7;
                float space=r.width-d-24;
                var align=blue?LeftText:RightText;
                SkyText(new Rect(x,r.center.y-20,space,21),me?TerminalAlias:"电脑  "+(i+1),space>115?15:12,
                    Color.white,align);
                SkyText(new Rect(x,r.center.y,space,19),me?"我  ·  "+hero?.LobbyName:"AI  /  待分配",
                    space>115?13:11,accent,align,false);
            }
        }
    }
}
