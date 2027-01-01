using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // A generated, local-only display ID. Never reuse room credentials or
        // device identifiers, and never submit this value to a room server.
        string localDisplayId,localIdCaption,avatarChoice;
        string profileAlias,profileAvatar;
        int avatarPage;
        float copiedProfileUntil;
        readonly List<ContentEntry> avatarCards=new List<ContentEntry>();
        const int AvatarsPerPage=15;
        string AvatarId=>string.IsNullOrEmpty(avatarChoice)?options.hero:avatarChoice;
        string HallPref(string field)=>controlPrefsKey+".hall."+field;

        void LoadIdentity()
        {
            localDisplayId=PlayerPrefs.GetString(HallPref("id"),"");
            if(localDisplayId.Length==0)
            {
                localDisplayId=Guid.NewGuid().ToString("N").Substring(0,10).ToUpperInvariant();
                PlayerPrefs.SetString(HallPref("id"),localDisplayId);
                PlayerPrefs.Save();
            }
            localIdCaption="本机 ID   "+localDisplayId;
            avatarChoice=PlayerPrefs.GetString(HallPref("portrait"),"");
        }

        void BeginProfile()
        {
            profileAlias=TerminalAlias;
            profileAvatar=AvatarId;
            copiedProfileUntil=0;
            avatarCards.Clear();
            avatarPage=0;
            foreach(var hero in frontCatalog.heroes)
            {
                if(hero.unavailable)continue;
                if(hero.id==profileAvatar)avatarPage=avatarCards.Count/AvatarsPerPage;
                avatarCards.Add(hero);
            }
        }

        void PersistAlias()
        {
            if(terminalRemember)PlayerPrefs.SetString(terminalKey,terminalAlias);
            else PlayerPrefs.DeleteKey(terminalKey);
            PlayerPrefs.Save();
        }

        void SaveProfile()
        {
            string clean=CleanAlias(profileAlias);
            if(string.IsNullOrEmpty(clean)){notice="请先填写代号";return;}
            var avatar=RosterHero(profileAvatar);
            if(avatar==null || avatar.unavailable){notice="该头像暂不可用，请重新选择";return;}
            try
            {
                PlayerPrefs.SetString(HallPref("portrait"),profileAvatar);
                if(terminalRemember)PlayerPrefs.SetString(terminalKey,clean);
                else PlayerPrefs.DeleteKey(terminalKey);
                PlayerPrefs.Save();
            }
            catch(PlayerPrefsException)
            {
                notice="未能保存本机资料，请检查存储空间后重试";
                return;
            }
            terminalDraft=terminalAlias=clean;
            avatarChoice=profileAvatar;
            PreviousPage();
        }

        void DrawProfilePage(Rect r)
        {
            float w=Mathf.Clamp(r.width*.39f,272,392);
            var left=new Rect(r.x,r.y,w,r.height);
            var right=new Rect(left.xMax+12,r.y,r.width-w-12,r.height);
            HallPanel(left,true);
            float imageH=Mathf.Clamp(left.height*.41f,144,222);
            var art=new Rect(left.x+1,left.y+1,left.width-2,imageH);
            var profileCard=RosterHero(profileAvatar);
            var picture=profileCard!=null?PortraitOf(profileCard):null;
            if(picture!=null)GUI.DrawTexture(art,picture,ScaleMode.ScaleAndCrop);
            DeployFill(art,Opacity(Ink,.54f));
            Fade(art,Ink,true);
            float cx=left.center.x;
            var rim=SkySquare(new Vector2(cx,left.y+imageH*.50f),Mathf.Min(91,imageH*.6f));
            var icon=media?.Icon(profileAvatar);
            Glass(rim,Ink,2);
            if(icon!=null)GUI.DrawTexture(InsetBox(rim,3),icon,ScaleMode.ScaleAndCrop);
            Glass(rim,Ivory,0,1.5f);
            var id=new Rect(cx-101,art.yMax-34,202,34);
            if(GUI.Button(id,GUIContent.none,GUIStyle.none))
            {
                GUIUtility.systemCopyBuffer=localDisplayId;
                copiedProfileUntil=Time.unscaledTime+2;
            }
            SkyText(new Rect(id.x,id.y,id.width-19,id.height),Time.unscaledTime<copiedProfileUntil?"本机 ID 已复制":localIdCaption,13,Ivory,shadow:true);
            DrawUtilityIcon(new Vector2(id.xMax-16,id.center.y),Mark.Copy,SkyOver(id)?Gilt:Body);

            float x=left.x+18,y=art.yMax+11;
            SkyText(new Rect(x,y,w-36,24),"玩家代号",14,HallCyan,LeftText);
            SkyText(new Rect(x,y,w-36,24),profileAlias.Length+" / 16",11,Muted,RightText);
            profileAlias=DeckInput(new Rect(x,y+30,w-36,39),profileAlias,16,"hall-name");
            SkyText(new Rect(x,y+73,w-36,26),"联机队友可见，头像仅在本机显示",12,Muted,LeftText,false);
            if(HallButton(new Rect(x,left.yMax-61,w-36,43),"保存资料",HallOrange,Color.white,16)){SaveProfile();return;}

            HallPanel(right);
            OptionHeading(new Rect(right.x,right.y,right.width,40),"选择头像","已解锁   "+avatarCards.Count);
            float step=Mathf.Min((right.width-36)/5,(right.height-105)/3);
            float start=right.center.x-step*2.5f;
            float top=right.center.y-step*1.5f-5;
            for(int i=0;i<AvatarsPerPage;i++)
            {
                int index=i+avatarPage*AvatarsPerPage;
                if(index>=avatarCards.Count)break;
                var hero=avatarCards[index];
                var cell=new Rect(start+(i%5)*step,top+(i/5)*step,step,step);
                if(GUI.Button(cell,GUIContent.none,GUIStyle.none))profileAvatar=hero.id;
                if(Event.current.type!=EventType.Repaint)continue;
                var portrait=media?.Icon(hero.id);
                if(portrait!=null)GUI.DrawTexture(InsetBox(cell,4),portrait,ScaleMode.ScaleAndCrop);
                bool selected=profileAvatar==hero.id;
                Glass(InsetBox(cell,3),selected?HallBlue:SkyOver(cell)?Frost:Bevel,2,selected?2:1);
                if(selected)
                {
                    var check=new Rect(cell.xMax-21,cell.yMax-21,18,18);
                    DeployFill(check,HallCyan);
                    DrawMark(InsetBox(check,2),Mark.Check,Ink);
                }
            }
            int pages=Mathf.Max(1,(avatarCards.Count+AvatarsPerPage-1)/AvatarsPerPage);
            float mid=right.center.x,footer=right.yMax-46;
            if(DeployButton(new Rect(mid-146,footer,92,34),"上一页"))avatarPage=(avatarPage+pages-1)%pages;
            if(DeployButton(new Rect(mid+54,footer,92,34),"下一页"))avatarPage=(avatarPage+1)%pages;
            SkyText(new Rect(mid-50,footer,100,34),(avatarPage+1)+" / "+pages,14,HallInk);
        }
    }
}
