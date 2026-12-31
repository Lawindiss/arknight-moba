using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        readonly string[] stagedSpells=new string[2];
        int loadoutItem,loadoutSlot;
        Vector2 loadoutScroll;
        readonly GUIContent loadoutDescription=new GUIContent();

        void LoadSelection()
        {
            string saved=PlayerPrefs.GetString(HallPref("hero"),"ulpian");
            var candidate=RosterHero(saved);
            options.hero=candidate!=null && !candidate.unavailable?saved:"ulpian";
            string first=PlayerPrefs.GetString(HallPref("first"),"flash");
            string second=PlayerPrefs.GetString(HallPref("second"),"ignite");
            options.summons=first!=second && Array.IndexOf(summonerIds,first)>=0 && Array.IndexOf(summonerIds,second)>=0
                ?new[]{first,second}:new[]{"flash","ignite"};
            if(Array.Find(frontCatalog.heroes,h=>h.id==AvatarId && !h.unavailable)==null)avatarChoice="";
        }

        void SaveSelection()
        {
            PlayerPrefs.SetString(HallPref("hero"),options.hero);
            PlayerPrefs.SetString(HallPref("first"),options.summons[0]);
            PlayerPrefs.SetString(HallPref("second"),options.summons[1]);
            PlayerPrefs.Save();
        }

        void PrepareLoadout()
        {
            Array.Copy(options.summons,stagedSpells,2);
            loadoutItem=loadoutSlot=0;
            loadoutScroll=Vector2.zero;
        }

        void SpellIcon(Rect r,int index)
        {
            if(Event.current.type!=EventType.Repaint || index<0)return;
            var icon=supportIcons[index]??(supportIcons[index]=Resources.Load<Texture2D>("FrontEnd/"+summonerIds[index]));
            if(icon!=null)GUI.DrawTexture(r,icon,ScaleMode.ScaleToFit);
        }

        void DrawLoadoutDescription(Rect area,string description)
        {
            if(loadoutDescription.text!=description)
            {
                loadoutDescription.text=description;
                loadoutScroll=Vector2.zero;
            }
            float height=depText.CalcHeight(loadoutDescription,area.width-9);
            if(height<=area.height)
            {
                area.height=height;
                GUI.Label(area,loadoutDescription,depText);
                return;
            }
            var view=DeckScrollTrack(area,height,ref loadoutScroll,4);
            var e=Event.current;
            if(e.type==EventType.ScrollWheel && area.Contains(e.mousePosition) && GUI.enabled)
            {
                loadoutScroll.y=Mathf.Clamp(loadoutScroll.y+e.delta.y*16,0,height-view.height);
                e.Use();
            }
            if(e.type!=EventType.Repaint)return;
            GUI.BeginGroup(view);
            GUI.Label(new Rect(0,-loadoutScroll.y,view.width,height),loadoutDescription,depText);
            GUI.EndGroup();
        }

        void DrawLoadout(Rect area,Rect footer)
        {
            var hero=RosterHero(options.hero);
            float width=area.width*.38f;
            var left=new Rect(area.x,area.y,width,area.height);
            var right=new Rect(left.xMax+10,area.y,area.width-width-10,area.height);
            SkySurface(left);
            float top=Mathf.Clamp(left.height*.41f,118,191);
            OperatorBanner(new Rect(left.x+1,left.y+1,width-2,top),hero,"出战干员");
            var edit=new Rect(left.xMax-93,left.y+9,85,30);
            if(DeployButton(edit,"更换干员")){Navigate(HallPage.Operators);return;}
            float x=left.x+12,y=left.y+top+9,w=width-24;
            SkyText(new Rect(x,y,w,25),"推荐装备",14,Gilt,LeftText);
            SkyText(new Rect(x,y,w,25),"点击查看",11,Muted,RightText,false);
            if(hero?.build?.Length>0)
            {
                loadoutItem=Mathf.Clamp(loadoutItem,0,hero.build.Length-1);
                float step=Mathf.Min(49,w/hero.build.Length);
                float start=left.center.x-hero.build.Length*step*.5f;
                for(int i=0;i<hero.build.Length;i++)
                {
                    var cell=new Rect(start+i*step,y+31,step-2,step-2);
                    if(GUI.Button(cell,GUIContent.none,GUIStyle.none))loadoutItem=i;
                    if(Event.current.type!=EventType.Repaint)continue;
                    var icon=media.Icon(hero.build[i]);
                    if(icon!=null)GUI.DrawTexture(InsetBox(cell,2),icon,ScaleMode.ScaleToFit);
                    Glass(cell,i==loadoutItem?Gilt:SkyOver(cell)?Frost:Bevel,2,1);
                }
                y+=step+38;
                var item=Array.Find(frontCatalog.items,i=>i.id==hero.build[loadoutItem]);
                if(item!=null)
                {
                    SkyText(new Rect(x,y,w,23),item.name,13,Ivory,LeftText);
                    SkyText(new Rect(x,y,w,23),item.cost+" 源石锭",12,Gilt,RightText);
                    var desc=new Rect(x,y+26,w,left.yMax-y-33);
                    DrawLoadoutDescription(desc,item.desc??"");
                }
            }
            SkySurface(right);
            x=right.x+18;w=right.width-36;
            float row=Mathf.Min(64,right.height*.175f);
            y=right.y+10;
            SkyText(new Rect(x,y,w,22),"携带技能",15,Gilt,LeftText);
            SkyText(new Rect(x,y,w,22),"选择槽位后更换技能",11,Muted,RightText,false);
            y+=29;
            string keys=TouchInterface?"12":SummonKeys;
            for(int i=0;i<2;i++)
            {
                var cell=new Rect(x+i*(w+8)*.5f,y,(w-8)*.5f,row);
                if(GUI.Button(cell,GUIContent.none,GUIStyle.none))loadoutSlot=i;
                bool active=i==loadoutSlot;
                DeployFill(cell,active?WarmSelection:SkyOver(cell)?Paper:HeaderBlue);
                DeployFill(new Rect(cell.x,cell.y,3,row),active?Gilt:Frost);
                float size=Mathf.Min(43,row-10);
                var icon=new Rect(cell.x+10,cell.center.y-size*.5f,size,size);
                SpellIcon(icon,Array.IndexOf(summonerIds,stagedSpells[i]));
                string slot=TouchInterface?"槽位 "+(i+1):keys[i].ToString();
                SkyText(new Rect(icon.xMax+10,cell.y,cell.width-size-23,row),slot+"    "+SpellLabel(stagedSpells[i]),15,
                    active?Gilt:Body,LeftText);
            }
            y+=row+13;
            float stepY=Mathf.Min((right.yMax-y-47)*.5f,101),stepX=(w+5)*.25f;
            for(int i=0;i<summonerIds.Length;i++)
            {
                var id=summonerIds[i];
                var cell=new Rect(x+i%4*stepX,y+i/4*stepY,stepX-5,stepY-5);
                if(GUI.Button(cell,GUIContent.none,GUIStyle.none))SetSupport(stagedSpells,id,loadoutSlot);
                bool active=stagedSpells[loadoutSlot]==id;
                bool taken=stagedSpells[1-loadoutSlot]==id;
                DeployFill(cell,active?WarmSelection:SkyOver(cell)?HeaderBlue:Opacity(Ink,.54f));
                Glass(cell,active?Gilt:taken?Frost:DockLine,2,1);
                float size=Mathf.Min(46,cell.height-28);
                SpellIcon(SkySquare(cell.center-Vector2.up*8,size),i);
                SkyText(new Rect(cell.x,cell.yMax-24,cell.width,24),SupportNames[i],12,active?Gilt:Body);
                if(taken || active)
                {
                    var key=new Rect(cell.xMax-19,cell.y+1,18,18);
                    DeployFill(key,active?Gilt:Frost);
                    SkyText(key,keys[active?loadoutSlot:1-loadoutSlot].ToString(),11,Ink);
                }
            }
            SkyText(new Rect(x,y+stepY*2,w,42),Battlefield.SummonerHelp(stagedSpells[loadoutSlot]),12,Body,LeftText,false);
            if(RuleSwitch(new Rect(footer.x+2,footer.y,183,footer.height),"自动出装",PlayerPrefs.GetInt(autoEquipPrefsKey,1)!=0))ToggleAutoBuy();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(!TouchInterface && Ready86())
            {
                float available258=footer.width-405;
                float plans258=Mathf.Min(171,available258*.58f);
                if(DeployButton(new Rect(footer.x+201,footer.y,plans258,footer.height),plans258<110?"配装":"装备 / 配装"))
                {
                    InitPrts();
                    if(!Open86())notice="无法读取本机配装，请检查存档目录";
                }
                float news258=Mathf.Min(130,available258-plans258-6);
                if(news258>=48 && DeployButton(new Rect(footer.x+207+plans258,footer.y,news258,footer.height),news258<90?"公告":"版本公告"))
                    OpenBalanceBulletin258();
            }
            else
#endif
                SkyText(new Rect(footer.x+207,footer.y,footer.width-426,footer.height),"保存后将用于下次出战",12,Muted,LeftText,false);
            if(SkyCommand(new Rect(footer.xMax-188,footer.y,188,footer.height),"保存备战"))
            {
                Array.Copy(stagedSpells,options.summons,2);
                SaveSelection();
                PreviousPage();
            }
        }
    }
}
