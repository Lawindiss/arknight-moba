using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        bool albumDetails;
        bool BrowsingCollection=>hallPage==HallPage.Operators && !editingSeat && draftView==null;

        void DrawCollection(Rect area,Rect footer)
        {
            float w=Mathf.Clamp(area.width*.374f,268,450);
            var page=new Rect(area.xMax-w,area.y,w,area.height);
            var grid=new Rect(area.x,area.y,area.width-w-13,area.height);
            HallPanel(grid);
            HallPanel(page,true);
            DrawRosterBrowser(InsetBox(grid,9),frontCatalog,true);
            var hero=RosterHero(ProfileId);
            if(albumDetails)DrawDeployProfile(page,hero);
            else if(hero!=null)DrawFullPortrait(page,hero);
            DrawLocalActions(footer);
        }

        void DrawFullPortrait(Rect page,ContentEntry hero)
        {
            var status=ProfileStatus(hero);
            var inner=InsetBox(page,2);
            DeployFill(inner,HeaderBlue);
            var portrait=PortraitOf(hero);
            if(portrait!=null)GUI.DrawTexture(inner,portrait,ScaleMode.ScaleAndCrop);
            Fade(new Rect(inner.x,inner.y,inner.width,57),Opacity(DeepBlue,.77f),true,true);
            Fade(new Rect(inner.x,inner.yMax-165,inner.width,165),Opacity(DeepBlue,.99f),true);
            var accent=hero.id==options.hero?HallCyan:Frost;
            DeployFill(new Rect(page.x,page.y,3,36),accent);
            SkyText(new Rect(page.x+15,page.y+10,130,29),status,13,accent,LeftText,shadow:true);
            var star=new Rect(page.xMax-100,page.y+9,90,32);
            bool favorite=Favorites.Contains(hero.id);
            if(GUI.Button(star,GUIContent.none,GUIStyle.none))ToggleFavorite(hero.id);
            Glass(star,Opacity(DeepBlue,.74f),2);
            Glass(star,favorite || SkyOver(star)?HallCyan:Bevel,2,1);
            SkyText(star,favorite?"★  已收藏":"☆  收藏",13,favorite?HallCyan:Ivory);
            float x=page.x+18;
            int size=Mathf.Min(27,Mathf.FloorToInt((page.width-36)/Mathf.Max(1,hero.name.Length)));
            SkyText(new Rect(x,page.yMax-103,page.width-36,39),hero.name,size,Ivory,LeftText,shadow:true);
            DeployFill(new Rect(x,page.yMax-61,page.width-36,1),Bevel);
            SkyText(new Rect(x,page.yMax-57,page.width-36,23),hero.role,12,Body,LeftText,false,true);
            var hint=new Rect(x,page.yMax-34,page.width-36,24);
            SkyText(hint,"技能  ·  天赋  ·  推荐装备",11,HallCyan,LeftText,false,true);
            TerminalArrow(new Vector2(page.xMax-23,hint.center.y),HallCyan,4);
            if(GUI.Button(new Rect(inner.x,star.yMax,inner.width,inner.yMax-star.yMax),GUIContent.none,GUIStyle.none))albumDetails=true;
        }
    }
}
