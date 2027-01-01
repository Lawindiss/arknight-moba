using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        readonly Dictionary<string,Texture2D> operatorPortraits=new Dictionary<string,Texture2D>();
        Texture2D weedyIdle;
        int profileSkill,profileForm,measuredSkill;
        GUIStyle portraitRole,portraitLabel,portraitName;

        // The lobby and the editor's catalogue check must use the same art source.
        public static Texture2D LoadOperatorPortrait(string art)=>
            art=="patriot"?NorthAssets.Pic("portrait"):Resources.Load<Texture2D>("FrontEnd/Portraits/"+art);

        Texture2D PortraitOf(ContentEntry hero)
        {
            string art=hero.art??hero.id;
            if(!operatorPortraits.TryGetValue(art,out var texture))
                operatorPortraits[art]=texture=LoadOperatorPortrait(art);
            return texture;
        }

        // Face crops and a left-hand fade keep the name legible on light art.
        void OperatorBanner(Rect r,ContentEntry hero,string tag)
        {
            if(Event.current.type!=EventType.Repaint || hero==null)return;
            string art=hero.art??hero.id;
            var texture=PortraitOf(hero);
            DeployFill(r,HeaderBlue);
            if(texture!=null)
            {
                float w=Mathf.Min(r.width,Mathf.Max(r.width*.85f,r.height));
                float height=Mathf.Min(1,r.height/w);
                // Keep the focal point on the eyes as the banner gets wider.
                float center=art=="ulpian"?.52f:.62f;
                float y=Mathf.Clamp(center-height*.53f,0,1-height);
                GUI.DrawTextureWithTexCoords(new Rect(r.xMax-w,r.y,w,r.height),texture,new Rect(0,y,1,height));
            }
            float opaque=r.width*.16f;
            DeployFill(new Rect(r.x,r.y,opaque,r.height),Ink);
            Fade(new Rect(r.x+opaque,r.y,r.width*.56f,r.height),Ink);
            Fade(new Rect(r.x,r.center.y,r.width,r.height*.5f),new Color32(6,14,24,135),true);
            float space=r.width*.53f;
            portraitLabel??=TerminalText(10,Signal,true);
            portraitRole??=DeployStyle(11,Body);
            portraitName??=TerminalText(23,Color.white,true);
            float margin=Mathf.Clamp(r.width*.05f,8,17);
            float x=r.x+margin;
            portraitName.fontSize=Mathf.Clamp(Mathf.FloorToInt((space-4)/Mathf.Max(1,hero.name.Length)),12,Mathf.Min(26,Mathf.RoundToInt(r.height*.26f)));
            float tagHeight=string.IsNullOrEmpty(tag)?0:17;
            float nameHeight=portraitName.fontSize*1.24f+3;
            string role=hero.role??"";
            bool longRole=role.Length*11+2>space;
            float roleHeight=longRole && r.height>=tagHeight+nameHeight+38?33:17;
            if(longRole && roleHeight<33)role=Profession(role);
            float top=r.center.y-(tagHeight+nameHeight+roleHeight)*.5f;
            if(tagHeight>0)
            {
                DeployFill(new Rect(x,top+8,12,2),Signal);
                GUI.Label(new Rect(x+17,top,space-17,tagHeight),tag,portraitLabel);
            }
            GUI.Label(new Rect(x-1,top+tagHeight,space+5,nameHeight),hero.name,portraitName);
            GUI.Label(new Rect(x,top+tagHeight+nameHeight,space,roleHeight),role,portraitRole);
        }

        void DrawDeployProfile(Rect area,ContentEntry hero)
        {
            DeployFill(area,Card);
            if(hero==null)return;
            bool forms=hero.forms?.Length==3;
            bool preview=hero.id=="weedy";
            string status=ProfileStatus(hero);
            string entryId=hero.id;
            if(forms)hero=hero.forms[profileForm];
            float h=Mathf.Clamp(area.height*(forms?.30f:.39f),83,213);
            var header=new Rect(area.x,area.y,area.width,h);
            OperatorBanner(header,hero,status);
            bool favorite=Favorites.Contains(entryId);
            var bookmark=new Rect(header.xMax-66,header.y+5,61,27);
            Glass(bookmark,new Color32(8,19,32,226),3);
            if(DeckTab(bookmark,favorite?"★ 已收藏":"☆ 收藏",favorite))ToggleFavorite(entryId);
            float y=header.yMax,x=area.x+10;
            if(preview)
            {
                float side=Mathf.Min(area.width*.52f,area.height-h-5);
                if(weedyIdle==null)weedyIdle=Resources.Load<Texture2D>("FrontEnd/WeedyIdle");
                if(weedyIdle!=null && Event.current.type==EventType.Repaint)
                {
                    int frame=Mathf.FloorToInt(Time.unscaledTime*8)%24;
                    GUI.DrawTextureWithTexCoords(new Rect(area.x,y+(area.height-h-side)*.5f,side,side),
                        weedyIdle,new Rect(frame%12/12f,1-(1+frame/12)*.5f,1/12f,.5f));
                }
                GUI.Label(new Rect(area.x+side,y+4,area.width-side-10,area.height-h-8),hero.desc,depText);
                return;
            }
            if(forms)
            {
                float third=area.width/3;
                DeployFill(new Rect(area.x,y,area.width,28),Ink);
                for(int i=0;i<3;i++)
                    if(DeckTab(new Rect(area.x+i*third,y,third,28),FormNames[i],profileForm==i))
                    {profileForm=i;profileSkill=profileSection=0;dossierScroll=Vector2.zero;}
                y+=28;
            }
            for(int i=0;i<3;i++)
            {
                var r=new Rect(area.x+area.width*i/3,y,area.width/3,28);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)){profileSection=i;dossierScroll=Vector2.zero;}
                bool active=profileSection==i;
                DeployFill(new Rect(r.x,r.yMax-2,r.width,2),active?DockMint:r.Contains(Event.current.mousePosition)?Muted:Line);
                GUI.Label(r,ProfileTabs[i],active?depActive:depTab);
            }
            y+=33;
            if(profileSection==0)
            {
                int count=HasCommand(hero.id)?4:3;
                float step=(area.width-16)/count;
                for(int column=0;column<count;column++)
                {
                    int i=DisplaySlot(hero.id,column);
                    var r=new Rect(x+column*step,y,step-4,32);
                    if(GUI.Button(r,GUIContent.none,GUIStyle.none)){profileSkill=i;dossierScroll=Vector2.zero;}
                    if(Event.current.type!=EventType.Repaint)continue;
                    bool active=profileSkill==i;
                    Glass(r,active?CoolSelection:r.Contains(Event.current.mousePosition)?Line:Paper,3);
                    // Only the three or four small icons of the open dossier
                    // need to be complete on first paint. Lists still stream.
                    var icon=OperatorSkillIcon(hero,i,immediate:true);
                    var key=OperatorKeys(hero.id)[i];
                    float side=key=='空'?22:26;
                    var image=new Rect(r.center.x-23,r.center.y-side/2,side,side);
                    if(icon!=null)GUI.DrawTexture(image,icon,ScaleMode.ScaleToFit);
                    var label=icon==null?r:new Rect(image.xMax,r.y,key=='空'?27:20,r.height);
                    GUI.Label(label,key=='空'?"空格":key.ToString(),active?depAction:depButton);
                    if(active)Glass(r,DockMint,3,1);
                }
                y+=36;
            }
            if(profileSection==2 && hero.build?.Length>0)
            {
                float step=Mathf.Min(41,(area.width-14)/hero.build.Length);
                if(Event.current.type==EventType.Repaint)
                    for(int i=0;i<hero.build.Length;i++)
                    {
                        var icon=media.VisibleIcon(hero.build[i]);
                        if(icon!=null)GUI.DrawTexture(new Rect(x+step*i,y,step-3,step-3),icon,ScaleMode.ScaleToFit);
                    }
                y+=step;
            }
            var view=new Rect(x,y,area.width-17,Mathf.Max(1,area.yMax-y-5));
            float textW=view.width-9;
            float total=MeasureProfile(hero,textW,OperatorKeys(hero.id),GUI.skin.font);
            view=DeckScrollTrack(view,total,ref dossierScroll,2);
#if UNITY_STANDALONE_WIN
            // EndScrollView restores the physical cursor on an isolated desktop,
            // discarding the synthetic pointer used by -lobbySmoke.
            Vector2 testPointer=Event.current.mousePosition;
#endif
            dossierScroll=GUI.BeginScrollView(view,dossierScroll,new Rect(0,0,textW,total),false,false,GUIStyle.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint)
            {
                if(profileLines.Count==0)GUI.Label(new Rect(3,0,textW-5,24),"暂无资料",depFine);
                foreach(var line in profileLines)
                {
                    var r=line.bounds;
                    if(!DeploymentRowVisible(r,dossierScroll.y,view.height))continue;
                    if(line.heading)DeployFill(new Rect(r.x,r.y+5,2,r.height-10),DockMint);
                    GUI.Label(new Rect(5,r.y,textW-9,r.height),line.text,line.heading?depWhiteSmall:depText);
                }
            }
            GUI.EndScrollView();
            if(total-view.height-dossierScroll.y>2)
                Fade(new Rect(view.x,view.yMax-14,view.width,14),Card,true);
#if UNITY_STANDALONE_WIN
            if(lobbyFolder!=null && Event.current.isMouse)Event.current.mousePosition=testPointer;
#endif
        }
    }
}
