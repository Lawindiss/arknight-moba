using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        readonly string[] stagedSpells=new string[2];
        int loadoutSlot;

        void LoadSelection()
        {
            string saved=PlayerPrefs.GetString(HallPref("hero"),"chen");
            var candidate=RosterHero(saved);
            options.hero=candidate!=null && !candidate.unavailable?saved:"ulpian";
            string first=PlayerPrefs.GetString(HallPref("first"),"flash");
            string second=PlayerPrefs.GetString(HallPref("second"),"ignite");
            options.summons=first!=second && Array.IndexOf(summonerIds,first)>=0 && Array.IndexOf(summonerIds,second)>=0
                ?new[]{first,second}:new[]{"flash","ignite"};
            if(Array.Find(frontCatalog.heroes,h=>h.id==AvatarId && !h.unavailable)==null)avatarChoice="";
        }

        void SaveSelection(bool spells=false)
        {
            if(spells)
            {
                PlayerPrefs.SetString(HallPref("first"),options.summons[0]);
                PlayerPrefs.SetString(HallPref("second"),options.summons[1]);
            }
            else PlayerPrefs.SetString(HallPref("hero"),options.hero);
            PlayerPrefs.Save();
        }

        void PrepareLoadout()
        {
            Array.Copy(options.summons,stagedSpells,2);
            loadoutSlot=0;
        }

        void SpellIcon(Rect r,int index)
        {
            if(Event.current.type!=EventType.Repaint || index<0)return;
            var icon=supportIcons[index]??(supportIcons[index]=Resources.Load<Texture2D>("FrontEnd/"+summonerIds[index]));
            if(icon!=null)GUI.DrawTexture(r,icon,ScaleMode.ScaleToFit);
        }

        static Rect SpellPanel(Rect area)
        {
            float left=area.width*.264f,right=area.width*.282f;
            return new Rect(area.x+left+11,area.y,area.width-left-right-22,area.height);
        }

        void DrawLoadout(Rect area,Rect footer)
        {
            var hero=RosterHero(options.hero);
            var middle=SpellPanel(area);
            var portrait=new Rect(area.x,area.y,middle.x-area.x-11,area.height);
            var gear=new Rect(middle.xMax+11,area.y,area.xMax-middle.xMax-11,area.height);
            HallPanel(portrait,true);
            HallPanel(middle);
            HallPanel(gear);
            if(hero!=null)
            {
                var image=HallPortrait(hero);
                if(image!=null)GUI.DrawTexture(portrait,image,ScaleMode.ScaleAndCrop);
                Fade(new Rect(portrait.x,portrait.yMax-139,portrait.width,139),Opacity(HallInk,.99f),true);
                SkyText(new Rect(portrait.x+15,portrait.yMax-85,portrait.width-30,40),hero.LobbyName,
                    Mathf.Min(25,(int)(portrait.width-30)/Mathf.Max(1,hero.LobbyName.Length)),Color.white,LeftText,shadow:true);
                SkyText(new Rect(portrait.x+15,portrait.yMax-48,portrait.width-30,32),hero.role,13,HallCyan,LeftText,false,true);
            }
            if(HallButton(new Rect(portrait.xMax-101,portrait.y+10,91,34),"更换干员",HallInk,Color.white,14))
            {Navigate(HallPage.Operators);return;}

            float x=middle.x+14,w=middle.width-28,y=middle.y+9;
            SkyText(new Rect(x,y,w,32),"携带技能",17,HallInk,LeftText);
            SkyText(new Rect(x,y,w,32),"选中槽位后更换",12,HallGray,RightText,false);
            y+=42;
            float row=Mathf.Clamp(middle.height*.15f,42,69);
            string keys=TouchInterface?"12":SummonKeys;
            for(int i=0;i<2;i++)
            {
                var cell=new Rect(x+i*(w+6)*.5f,y,(w-6)*.5f,row);
                if(HallHit(cell))loadoutSlot=i;
                bool active=i==loadoutSlot;
                DeployFill(cell,active?CoolSelection:HallLine);
                float size=Mathf.Min(43,row-12);
                var icon=new Rect(cell.x+8,cell.center.y-size*.5f,size,size);
                SpellIcon(icon,Array.IndexOf(summonerIds,stagedSpells[i]));
                SkyText(new Rect(icon.xMax+7,cell.y,cell.width-size-16,row),keys[i]+"   "+SpellLabel(stagedSpells[i]),14,
                    active?Color.white:HallInk,LeftText);
            }
            y+=row+13;
            float sy=Mathf.Min((middle.yMax-y-65)*.5f,120),sx=(w+6)*.25f;
            for(int i=0;i<summonerIds.Length;i++)
            {
                var id=summonerIds[i];
                var cell=new Rect(x+i%4*sx,y+i/4*sy,sx-6,sy-6);
                if(HallHit(cell))SetSupport(stagedSpells,id,loadoutSlot);
                bool active=stagedSpells[loadoutSlot]==id,other=stagedSpells[1-loadoutSlot]==id;
                DeployFill(cell,active?CoolSelection:SkyOver(cell)?HallLine:new Color32(227,234,239,255));
                if(active || other)Glass(cell,HallBlue,0,2);
                SpellIcon(SkySquare(cell.center-Vector2.up*9,Mathf.Min(57,cell.height-31)),i);
                SkyText(new Rect(cell.x,cell.yMax-25,cell.width,23),SupportNames[i],13,active?Color.white:HallInk);
                if(active || other)
                {
                    var key=new Rect(cell.xMax-19,cell.y,19,18);
                    DeployFill(key,HallBlue);
                    SkyText(key,keys[active?loadoutSlot:1-loadoutSlot].ToString(),11,Color.white);
                }
            }
            string help=Battlefield.SummonerHelp(stagedSpells[loadoutSlot]);
            SkyText(new Rect(x,y+sy*2,w,38),help,Mathf.Clamp((int)(w/Mathf.Max(1,help.Length)),10,14),HallGray,LeftText,false);

            x=gear.x+12;
            w=gear.width-24;
            SkyText(new Rect(x,gear.y+9,w,32),"推荐装备",17,HallInk,LeftText);
            var build=hero?.recommended?.Length>0?hero.build:null;
            int count=build?.Length??0;
            float step=Mathf.Min(65,(gear.height-109)/Mathf.Max(1,count));
            if(count==0)SkyText(new Rect(x,gear.y+55,w,36),"暂无推荐装备",14,HallGray);
            for(int i=0;i<count;i++)
            {
                var item=Array.Find(frontCatalog.items,e=>e.id==build[i]);
                if(item==null)continue;
                var r=new Rect(x,gear.y+49+i*step,w,step-4);
                if(HallHit(r))
                {
                    Navigate(HallPage.Equipment);
                    FilterEquipment();
                    equipmentDetail=item;
                    return;
                }
                DeployFill(r,SkyOver(r)?HallLine:new Color32(227,234,239,255));
                float icon=Mathf.Min(46,r.height-4);
                EquipmentIcon(new Rect(x+3,r.center.y-icon*.5f,icon,icon),item);
                SkyText(new Rect(x+icon+11,r.y,w-icon-26,r.height),item.name,
                    Mathf.Clamp((int)((w-icon-23)/Mathf.Max(1,item.name.Length)),10,14),HallInk,LeftText);
                TerminalArrow(new Vector2(r.xMax-10,r.center.y),HallGray,4);
            }
            var auto=new Rect(x,gear.yMax-53,w,40);
            if(HallHit(auto))ToggleAutoBuy();
            SkyText(auto,"自动出装",14,HallInk,LeftText);
            DrawSwitch(new Rect(auto.xMax-62,auto.center.y-13,62,26),PlayerPrefs.GetInt(autoEquipPrefsKey,1)!=0);
            bool changed=options.summons[0]!=stagedSpells[0] || options.summons[1]!=stagedSpells[1];
            string summary=SpellLabel(stagedSpells[0])+"   /   "+SpellLabel(stagedSpells[1]);
            SkyText(new Rect(footer.x,footer.y,246,39),summary+(changed?"    ·    未保存":""),15,HallInk,LeftText);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(!TouchInterface && Ready86())
            {
                if(HallButton(new Rect(footer.xMax-496,footer.y,95,39),"版本公告",HallLine,HallInk,14))
                    OpenBalanceBulletin258();
                if(HallButton(new Rect(footer.xMax-394,footer.y,186,39),"编辑配装方案",HallInk,Color.white,15))
                {
                    InitPrts();
                    if(!Open86())notice="无法读取本机配装，请检查存档目录";
                }
            }
#endif
            if(HallButton(new Rect(footer.xMax-195,footer.y,195,39),"保存备战    ›",HallOrange,Color.white,16))
            {
                Array.Copy(stagedSpells,options.summons,2);
                SaveSelection(true);
                PreviousPage();
            }
        }
    }
}
