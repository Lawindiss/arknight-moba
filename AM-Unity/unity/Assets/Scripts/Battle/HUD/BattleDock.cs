using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // World coordinates always use the full camera. Occlusion is a separate hit test.
        const float DockWidth=684,DockHeight=56,DockGap=6;
        bool dockMenu;
        readonly GUIContent dockTip=new GUIContent();
        NumberCaption dockGold;
        struct MeterCaption
        {
            int value,limit;
            string text;
            public string Read(float current,float max)
            {
                int now=Mathf.CeilToInt(current),top=Mathf.CeilToInt(max);
                if(text==null || now!=value || top!=limit)
                {
                    value=now;limit=top;
                    text=top>0?now+" / "+top:"";
                }
                return text;
            }
        }
        MeterCaption dockHealth,dockMana;

        Rect BattleDock(Rect area)
        {
            area=MobileSafe(area);
            if(TouchInterface)return MobileBattleLayout.BattleAnchor(area);
            float height=DockHeight;
            float width=DockWidth+(localView?.balanceP0==true?VisionWidth:0);
            return new Rect(Mathf.Floor(area.center.x-width/2),area.yMax-height-DockGap,width,height);
        }

        bool WorldInput(Rect area,Vector2 point)
        {
            var dock=BattleDock(area);
            var mini=BattleMini(area);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(DesktopReinforcements(mini).Contains(point))return false;
#endif
            if(localView?.hexMode==true && (hexPanel || HexTop(area).Contains(point)))return false;
            if(PcSettingsSupported && EmoteHit(mini,point))return false;
            if(dockMenu || !area.Contains(point) || dock.Contains(point) || MobileBattleLayout.ZoomButton(mini).Contains(point) ||
                !TouchInterface && (DesktopScoreStrip(area).Contains(point) || DesktopReinforcements(mini).Contains(point)))return false;
            if(point.y<dock.y && point.x>=dock.x && point.x<=dock.xMax && localView?.units!=null)
            {
                string self=LocalId;
                foreach(var unit in localView.units)
                    if(unit.id==self)return !BuffBounds(dock,unit,AmmoHidden).Contains(point) && (AmmoHidden || !AmmoBounds(dock,unit).Contains(point));
            }
            return true;
        }

        static readonly Color DockEdge=new Color32(201,220,227,124);
        static readonly Color DockTint=new Color32(18,23,29,232);
        static readonly Color DockLine=new Color32(215,228,235,43);
        static readonly Color DockInk=new Color32(14,18,23,241);
        static readonly Color DockTile=new Color32(224,234,242,24);
        static readonly Color DockOver=new Color32(215,232,239,54);
        static readonly Color DockMint=new Color32(120,215,244,255);
        GUIStyle dockValue,dockName,dockTime,dockHint,dockWrappedHint,dockBadge;
        GUIStyle skillBody;
        string iconOwner;
        readonly string[] dockIcons=new string[4];

        void PrepareDock()
        {
            if(dockName!=null)return;
            dockName=TerminalText(12,Color.white,true);
            skillBody=TerminalText(13,Color.white,false,TextAnchor.UpperLeft);
            skillBody.wordWrap=true;
            dockValue=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
            dockBadge=TerminalText(12,Color.white,true,TextAnchor.MiddleCenter);
            dockTime=TerminalText(14,Color.white,true,TextAnchor.MiddleCenter);
            dockHint=TerminalText(11,Color.white,false,TextAnchor.MiddleCenter);
            dockWrappedHint=new GUIStyle(dockHint){wordWrap=true};
        }

        static void Glass(Rect r,Color color,float radius=4,float border=0)
        {
            if(Event.current.type==EventType.Repaint)
                GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,border,radius);
        }

        Texture2D OperatorSkillIcon(ContentEntry hero,int index,bool immediate=false)
        {
            if(index<0 || index>=(HasCommand(hero?.id)?4:3))return null;
            if(hero?.id=="patriot")return NorthAssets.Skill(index,InputCaster()?.PatriotState?.destroy==true);
            if(string.IsNullOrEmpty(hero?.id))return null;
            if(iconOwner!=(hero.art??hero.id))
            {
                iconOwner=hero.art??hero.id;
                for(int i=0;i<dockIcons.Length;i++)dockIcons[i]="SkillIcons/"+iconOwner+"_"+i;
            }
            return immediate?media.LoadIcon(dockIcons[index]):media.VisibleTexture(dockIcons[index]);
        }

        void DrawTouchSkill(Rect rect,ContentEntry hero,int i)
        {
            if(Event.current.type!=EventType.Repaint)return;
            TouchDisc(rect,DockMint);
            var icon=OperatorSkillIcon(hero,i);
            if(icon!=null)GUI.DrawTexture(MobileBattleLayout.Centered(rect.center,rect.width-8),icon,
                ScaleMode.ScaleAndCrop,true,0,Color.white,0,100);
            else BattleLabel(rect,OperatorKeys(hero?.id)[i].ToString(),battleCenter,Color.white);
            var me=InputCaster();
            float cd=CastCooldown(me,"skill",i);
            if(cd>0)
            {
                Glass(rect,new Color32(0,10,20,176),100);
                BattleLabel(rect,cd<1?ShortTime(cd):Mathf.CeilToInt(cd).ToString(),battleCenter,Color.white);
            }
            if(i==2 && me?.spring125?.phase==2)ReturnLabel(rect,"骑乘");
            else SkillBadges(rect,me,i,SkillGuide(hero,i),cd,true);
            DrawChargeBadge(rect,me,i);
        }

        static bool TexasRecast(Unit caster,Snapshot view,string team) =>
            caster?.hero=="texas2" && caster.alive && caster.team==team && view!=null &&
            string.IsNullOrEmpty(view.winner) && caster.texas193?.eRecastAvailable==true &&
            caster.texas193.eRecastUntil>view.time;

        void ReturnLabel(Rect rect,string label="二段")
        {
            var strip=new Rect(rect.center.x-15,rect.center.y-7,30,14);
            Glass(strip,DockInk,3);
            BattleLabel(strip,label,dockBadge,DockMint);
        }

        void DrawDockMeter(Rect bar,float value,float max,Color color,ref MeterCaption text,float shield=0,float needed=0)
        {
            Glass(bar,DockInk,2);
            if(max>0 && value>0)
            {
                Battlefield.HealthSegments(value,max,shield,1.5f/bar.width,out float fraction,out float barrier);
                var fill=new Rect(bar.x,bar.y,bar.width*fraction,bar.height);
                if(barrier>0)Glass(new Rect(fill.xMax,bar.y,bar.width*barrier,bar.height),Color.white,0);
                Glass(fill,color,2);
                if(needed>0)
                {
                    float w=Mathf.Min(fill.width,bar.width*needed/max);
                    Glass(new Rect(fill.xMax-w,fill.y,w,fill.height),new Color32(70,213,247,134),0);
                    Glass(new Rect(fill.xMax-w,fill.y,1,fill.height),AimMana,0);
                }
                Glass(new Rect(fill.x,fill.y,fill.width,1),Color.Lerp(color,Color.white,.26f),1);
            }
            var number=text.Read(value,max);
            var label=new Rect(bar.x,bar.y-2,bar.width,bar.height+4);
            if(shield>0)
            {
                BattleLabel(new Rect(label.x-1,label.y,label.width,label.height),number,dockValue,DockInk);
                BattleLabel(new Rect(label.x+1,label.y,label.width,label.height),number,dockValue,DockInk);
                BattleLabel(new Rect(label.x,label.y-1,label.width,label.height),number,dockValue,DockInk);
            }
            BattleLabel(new Rect(label.x,label.y+1,label.width,label.height),number,dockValue,DockInk);
            BattleLabel(label,number,dockValue,Color.white);
        }

        void DrawDockStatus(float x,float y,Unit me,ContentEntry hero)
        {
            if(Event.current.type!=EventType.Repaint)return;
            UpdateBattleCaptions(me,hero);
            var icon=media.VisibleIcon(hero?.art??hero?.id);
            var frame=new Rect(x+7,y+7,42,42);
            Glass(frame,options.team=="A"?DockMint:BattleRed,3);
            if(icon!=null)GUI.DrawTexture(new Rect(frame.x+1,frame.y+1,40,40),icon,ScaleMode.ScaleAndCrop);
            float tx=x+55;
            BattleLabel(new Rect(tx,y+3,104,17),levelText,headerName?.Length>=6?dockValue:dockName,Color.white);
            if(me==null)return;
            DrawDockMeter(new Rect(tx,y+20,102,me.maxMp>0?15:29),me.hp,me.maxHp,HealthFill,ref dockHealth,me.TotalShield);
            if(me.maxMp>0)DrawDockMeter(new Rect(tx,y+37,102,13),me.mp,me.maxMp,ManaFill,ref dockMana,
                needed:aiming=="skill"?ManaRequired(me,slot,SkillGuide(hero,slot)):0);
        }

        // An absent mask means a legacy snapshot. Keep its original input path.
        int LearnMask123(Unit me)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!TouchInterface && playingReplay==null && localMatch!=null && room==null && nativeRoom==null)
                return me?.skill28?.learn123??0;
#endif
            return 0;
        }
        bool CanRank123(Unit me,int slot)
        {
            int mask=LearnMask123(me);
            return (mask&16)==0 || (uint)slot<4 && (mask&(1<<slot))!=0;
        }
        string RankHint123(Unit me)
        {
            if(me==null || me.points<=0 || (LearnMask123(me)&15)!=8)return null;
            if(me.level>=11 && me.level<16 && me.skillLv?.Length>=3 && me.skillLv[2]==2)
                return "菜单 → 战术 → 升级被动    ·    R 第三级需 16 级";
            return "菜单 → 战术 → 升级被动";
        }
        // Keep the mouse over the icon while reading a long skill or status.
        string hoverDescription;
        Vector2 hoverPointer;
        int hoverFrame = -1;
        float hoverOffset, hoverOverflow;

        void ScrollDescription()
        {
            var input = Event.current;
            if (input.type != EventType.ScrollWheel || hoverOverflow <= 0 ||
                Time.frameCount - hoverFrame > 1 || (input.mousePosition-hoverPointer).sqrMagnitude > 400) return;
            hoverOffset = Mathf.Clamp(hoverOffset + input.delta.y * 16, 0, hoverOverflow);
            input.Use();
        }

        void DrawDescriptionBody(Rect area, float height, string text, GUIStyle style)
        {
            if (height <= area.height)
            {
                BattleLabel(area, text, style, Color.white);
                return;
            }
            if (hoverDescription != text || Time.frameCount - hoverFrame > 1) hoverOffset = 0;
            hoverDescription = text;
            hoverFrame = Time.frameCount;
            hoverPointer = Event.current.mousePosition;
            hoverOverflow = height - area.height;
            hoverOffset = Mathf.Clamp(hoverOffset, 0, hoverOverflow);
            GUI.BeginGroup(area);
            BattleLabel(new Rect(0, -hoverOffset, area.width, height), text, style, Color.white);
            GUI.EndGroup();
            float bar = Mathf.Max(6, area.height * area.height / height);
            Glass(new Rect(area.xMax+4, area.y+(area.height-bar)*hoverOffset/hoverOverflow, 3, bar), DockMint, 1);
        }

        void DrawSkillDescription(ContentEntry hero,int index,string summon,Rect bounds,float bottom)
        {
            string title,body;
            if (index == -1 && hero?.Descriptions?.Auxiliary is { Count: > 0 } auxiliary)
            {
                var row = auxiliary[0];
                title = (string)row["name"];
                body = hero.Descriptions.AuxiliaryBody(row, OperatorRulesP0, UsesUnityText);
            }
            else if(summon!=null)
            {
                title="召唤师技能";
                body=Battlefield.SummonerHelp(summon);
            }
            else
            {
                if(index<0 || index>=(hero?.skillDescriptions?.Length??0))return;
                title=ProfileSkillName(index<(hero.skills?.Length??0)?hero.skills[index]:null,index);
                body=SkillDescription123(hero,index);
            }
            if(string.IsNullOrEmpty(body))return;
            float width=Mathf.Min(410,bounds.width-16);
            dockTip.text=body;
            // Let long multistage descriptions use the available width before
            // they grow into the front edge of the skill bar on small windows.
            if (skillBody.CalcHeight(dockTip, width-24) > bottom-bounds.y-46)
                width = Mathf.Min(640, bounds.width-16);
            float height=Mathf.Ceil(skillBody.CalcHeight(dockTip,width-24));
            float visible = Mathf.Clamp(bottom-bounds.y-46, 1, height);
            if (visible < height) title += "   ·   滚轮查看";
            var panel=new Rect(bounds.center.x-width/2,Mathf.Max(bounds.y+4,bottom-visible-42),width,visible+42);
            Glass(panel,DockInk,6);
            Glass(panel,DockMint,6,1);
            BattleLabel(new Rect(panel.x+12,panel.y+5,width-24,19),title,dockName,DockMint);
            Glass(new Rect(panel.x+12,panel.y+26,width-24,1),DockLine,0);
            DrawDescriptionBody(new Rect(panel.x+12,panel.y+31,width-24,visible),height,body,skillBody);
        }

        string DrawDockSkill(Rect tile,int index,Unit me,ContentEntry hero,bool learn,ref (int slot,string summon) inspected)
        {
            bool support=index==3 || index==4;
            int i=index==5?3:support?index-3:index;
            learn=learn && !support && index!=5 && CanRank123(me,i);
            string action=support?"summon":"skill";
            float size=support?33:HasCommand(me?.hero)?33:39;
            var iconRect=new Rect(Mathf.Round(tile.center.x-size/2),Mathf.Round(tile.center.y-size/2),size,size);
            var plus=new Rect(iconRect.xMax-14,iconRect.y-5,19,19);
            int required=!support && learn?NextRankLevel(me,i):0;
            bool canImprove=required>0 && me.level>=required;
            if(!canImprove)plus.xMin-=8;
            if(!support && learn && GUI.Button(plus,GUIContent.none,GUIStyle.none) && canImprove)
                SkillKeyDown(i,true);
            bool upgrade=!support && learn && plus.Contains(Event.current.mousePosition);
            bool gauntlet=!support && i==2 && me?.hero=="saria" && !TouchInterface;
            if(gauntlet && !upgrade && Event.current.type==EventType.MouseDown && Event.current.button==0 &&
                tile.Contains(Event.current.mousePosition))
            {
                BattleHotkey(action,i);
                Event.current.Use();
            }
            if(!gauntlet && GUI.Button(tile,GUIContent.none,GUIStyle.none) && !upgrade &&
                (support || !TryUlpianReturn(i)))
            {
                if(Application.isMobilePlatform && !support)Aim(action,i);
                else BattleHotkey(action,i);
            }
            if(Event.current.type!=EventType.Repaint)return null;
            string name;
            Texture2D icon;
            if(support)
            {
                string id=options.summons[i];
                int n=Array.IndexOf(summonerIds,id);
                name=n<0?id:SupportNames[n];
                icon=n<0?null:supportIcons[n]??(supportIcons[n]=media.VisibleTexture("FrontEnd/"+id));
            }
            else
            {
                name=i==2 && SunCharge.Ready(me)?"骑枪突进":ProfileSkillName(hero?.skills!=null && i<hero.skills.Length?hero.skills[i]:null,i);
                if(i==2 && me?.spring125!=null && me.hero=="eyja")
                {
                    var state=me.spring125;
                    int t=Mathf.CeilToInt(Mathf.Max(0,state.end-(localView?.time??0)));
                    name=state.phase==1?"冲刺中":state.phase==2?"骑乘 "+t+"s":state.phase==3?"火山 "+t+"s":"火山";
                }
                icon=OperatorSkillIcon(hero,i);
            }
            int rank=support?0:OperatorRank(me,i);
            bool active=aiming==action && slot==i,hover=tile.Contains(Event.current.mousePosition);
            bool lance=!support && i==2 && SunCharge.Ready(me);
            if(!upgrade && iconRect.Contains(Event.current.mousePosition))
                inspected=(i,support?options.summons[i]:null);
            float cd=CastCooldown(me,action,i);
            var description=SkillText(index,support?SummonKeys[i]:OperatorKeys(me?.hero)[i],name,cd);
            if(!support && me?.PatriotState!=null)description=NorthTip(i,me);
            ref var caption=ref skillCaptions[index];
            var border=new Rect(iconRect.x-2,iconRect.y-2,size+4,size+4);
            Glass(border,active?BattleGold:hover?DockMint:support?Brass:DockEdge,3);
            Glass(iconRect,DockInk,3);
            if(icon!=null)GUI.DrawTexture(iconRect,icon,ScaleMode.ScaleToFit);
            if(cd>0)
            {
                Glass(iconRect,new Color32(0,10,20,170),2);
                BattleLabel(iconRect,cd<1?ShortTime(cd):caption.countdown,dockTime,Color.white);
            }
            else if(!support && rank==0)Glass(iconRect,new Color32(7,21,32,56),2);
            if(icon==null && cd<=0)BattleLabel(iconRect,caption.shortcut,dockTime,Color.white);
            if(!support && i==2 && me?.PatriotState?.channel=="throw")ReturnLabel(iconRect,"再施");
            else if(!support && i==2 && me?.spring125?.phase==2)ReturnLabel(iconRect,"骑乘");
            else
            if(!support)SkillBadges(iconRect,me,i,SkillGuide(hero,i),cd,false);
            if(!support)DrawChargeBadge(iconRect,me,i);
            var shortcut=!support && i==2 && NorthAlias(me)?"R/E":caption.shortcut;
            var key=new Rect(iconRect.x-4,iconRect.yMax-11,shortcut.Length>1?27:15,15);
            if(!TouchInterface)
            {
                Glass(key,active?BattleGold:DockInk,3);
                BattleLabel(key,shortcut,dockBadge,active?DockInk:Color.white);
            }
            if(!support && learn)
            {
                Glass(plus,canImprove?upgrade?Color.white:Gilt:DockInk,4);
                if(canImprove)BattleLabel(plus,"+",dockTime,DockInk);
                else
                {
                    Glass(plus,DockEdge,4,1);
                    BattleLabel(plus,RankHint(required),dockHint,BattleDim);
                    if(upgrade)return required==0?"已满级":"升至 "+required+" 级可升级此技能";
                }
            }
            if(!support && rank>0)
            {
                int bars=Mathf.Min(rank,5);
                for(int p=0;p<bars;p++)
                    DeployFill(new Rect(iconRect.xMax-5-p*6,iconRect.yMax,5,2),DockMint);
            }
            if(hover && !support && SunCharge.Blocked(me,i))return ChargeHint(me);
            if(hover && lance)return ChargeHint(me)+"    遇墙或首名敌方干员停止";
            if(hover && support && cd<=0)return SummonKeys[i]+"    "+Battlefield.SummonerHelp(options.summons[i]);
            if(hover && !support && me!=null)
            {
                var guide=SkillGuide(hero,i);
                var next=NextCast(me,i);
                string why=SkillBlocked(me,i,guide);
                if(why!=null && cd<=0)return description+"    ·    "+CastExplanation(me,i,guide,why);
                if(next.label!=null)return description+"    ·    "+next.label+
                    (next.remaining>0?$"  剩余 {next.remaining:0.0} 秒":"");
                if(me.hero=="duke234" && me.duke234?.bloodCosts?.Length>i)
                {
                    var d=me.duke234;
                    return description+$"    ·    血液 {d.bloodCosts[i]}"+
                        (d.hpCosts?.Length>i && d.hpCosts[i]>0?$"    不足部分消耗 {d.hpCosts[i]} 生命":"");
                }
#if UNITY_STANDALONE_WIN
                if(!TouchInterface && me.skill28!=null && i<skillDetails28.Length && rank>0)
                    return skillDetails28[i].Describe(description,me.skill28,i,rank,me.UsesBlood,me.skill28.Again(i));
#endif
                var mana=ManaRequired(me,i,guide);
                if(mana>0)return description+"    ·    需 "+mana.ToString("0")+" 法力";
            }
            return hover?description:null;
        }

        bool DockUtility(Rect r,string label,string path,ref string hint)
        {
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type!=EventType.Repaint)return clicked;
            bool hover=r.Contains(Event.current.mousePosition);
            if(hover)hint=label;
            var icon=media.VisibleTexture(path);
            Glass(r,hover?DockOver:DockTile);
            if(icon!=null)GUI.DrawTexture(new Rect(r.center.x-14,r.center.y-14,28,28),icon,ScaleMode.ScaleToFit);
            else BattleLabel(r,label,dockValue,Color.white);
            return clicked;
        }

        bool DockPair(Rect r,string text,string value,Color accent)
        {
            bool clicked=GUI.Button(r,GUIContent.none,GUIStyle.none);
            if(Event.current.type==EventType.Repaint)
            {
                Glass(r,r.Contains(Event.current.mousePosition)?DockOver:DockTile);
                BattleLabel(new Rect(r.x,r.y+3,r.width,18),value,dockBadge,accent);
                BattleLabel(new Rect(r.x,r.y+22,r.width,17),text,dockValue,Color.white);
            }
            return clicked;
        }

        // Only called on Repaint under the opaque deployment screen. Prepare
        // the real portrait, captions and plates without dispatching input.
        void PrepareOpeningHud(Rect area)
        {
            if(openingOperator!=null)
            {
                var me=openingOperator;
                openingOperator=null;
                if(TouchInterface)DrawTouchHud(area,me,ActiveOperator(me));
                else DrawBattleDock(BattleDock(area),me,ActiveOperator(me));
            }
            else if(openingOverlay && localView!=null && battlefield!=null)
            {
                openingOverlay=false;
                // Repaint cannot generate orders. Warm the actual field pass,
                // including the same viewport, minimap and command overlay.
                DrawLocal(area.width,area.height);
            }
        }

        string RecallNotice(Unit me)
        {
            string bought=PurchaseReceipt(me);
            if(localView?.events==null)return bought;
            for(int i=localView.events.Length-1;i>=0;i--)
            {
                var e=localView.events[i];
                if(e.from!=me.id || localView.time-e.time>2)continue;
                if(e.type=="recallCancel")return "回城    "+(string.IsNullOrEmpty(e.reason)?"已中断":e.reason);
                if(e.type=="recallComplete")return bought==null?"已回到泉水":"已回到泉水    ·    "+bought;
            }
            return bought;
        }

        void DrawDockEquipment(float x,float y,Unit me,ref string hint)
        {
            var held=me?.items;
            if(held?.Length>0)EnsureShopCatalog();
            for(int i=0;i<6;i++)
            {
                var r=new Rect(x+i%3*25,y+i/3*25,23,23);
                var id=i<held?.Length?held[i]:null;
                var item=shopCatalog.Find(id);
                bool active=item!=null && item.use!=ShopCatalog.Use.Passive;
                #if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(!string.IsNullOrEmpty(id) && ActiveBook127 && aiming==null &&
                    Event.current.type==EventType.MouseDown && Event.current.button==1 && r.Contains(dockPointer127))
                {
                    SwitchPanel(BattlePanel.Store);
                    OpenBook127(id);
                    Event.current.Use();
                    return;
                }
#endif
                if(active && GUI.Button(r,GUIContent.none,GUIStyle.none))UseShopItem(item,i,me);
                if(Event.current.type!=EventType.Repaint)continue;
                bool hover=r.Contains(Event.current.mousePosition);
                Glass(r,string.IsNullOrEmpty(id)?DockInk:BattleHover,3);
                Glass(r,hover?DockMint:active?BattleGold:DockLine,3,1);
                if(string.IsNullOrEmpty(id))continue;
                var icon=media.VisibleIcon(id);
                if(icon)GUI.DrawTexture(new Rect(r.x+1,r.y+1,21,21),icon,ScaleMode.ScaleToFit);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if(hover && ActiveBook127)dockHover127=id;
                else
#endif
                if(hover)hint=(item?.entry.name??id)+(active?"    点击使用":"");
            }
        }

        void DrawBattleDock(Rect dock,Unit me,ContentEntry hero)
        {
            PrepareDock();
            ScrollDescription();
            float x=dock.x,y=dock.yMax-DockHeight;
            Glass(new Rect(x,dock.y+2,dock.width,dock.height),Opacity(Ink,.44f),3);
            Glass(dock,DockTint,3);
            Glass(dock,Bevel,3,1);
            // Identify the player's side at the portrait, leaving the centre
            // of the strip free for skill ranks, active keys and cooldowns.
            DeployFill(new Rect(x+7,y,42,2),options.team=="A"?BattleBlue:BattleRed);
            bool learn=me!=null && me.points>0;
            DrawDockStatus(x,y,me,hero);
            DrawNorthState(x,y,me);
            DeployFill(new Rect(x+163,y+9,1,38),DockLine);
            DeployFill(new Rect(x+484,y+9,1,38),DockLine);
            string hint=null;
            int count=HasCommand(me?.hero)?4:3;
            (int slot,string summon) inspected=(-1,null);
            float step=150f/count;
            for(int column=0;column<count+2;column++)
            {
                bool support=column>=count;
                int i=support?column-count+3:DisplaySlot(me?.hero,column);
                var tile=support?new Rect(x+321+(i-3)*43,y+2,43,52):new Rect(x+168+column*step,y+2,step,52);
                var hover=DrawDockSkill(tile,!support && i==3?5:i,me,hero,learn,ref inspected);
                if(hover!=null)hint=hover;
            }
            var recallButton=new Rect(x+410,y+10,33,36);
            if(DockUtility(recallButton,"回城","SkillIcons/recall",ref hint))
                Order(new BattleOrder{type="recall"});
            if(hint=="回城")hint=Application.isMobilePlatform?"回城    引导 5 秒":
                MouseScheme?"回城    B    引导 5 秒":"回城    T / Y    引导 5 秒";
            bool drone=me?.hero=="silence2";
            if(DockUtility(new Rect(x+446,y+10,33,36),drone?"医疗探机":"回复",drone?"SkillIcons/drone":"SkillIcons/restore",ref hint))
                Order(new BattleOrder{type="heal"});
#if UNITY_STANDALONE_WIN
            if(me?.healCd>0 && Event.current.type==EventType.Repaint)
            {
                var timer=new Rect(x+447,y+11,31,33);
                Glass(timer,DockInk,1);
                BattleLabel(timer,Mathf.CeilToInt(me.healCd).ToString(),dockBadge,BattleGold);
            }
#endif

            DrawDockEquipment(x+489,y+3,me,ref hint);
            if(dock.width>DockWidth)
                DrawVisionBar(new Rect(x+DockWidth,y+3,VisionWidth-5,50),me,false,ref hint);
            DeployFill(new Rect(x+566,y+9,1,38),DockLine);
            if(DockPair(new Rect(x+572,y+7,54,42),MouseScheme?"商店 P":"商店 B",
                dockGold.Get((int)(me?.gold??0),""," G"),BattleGold))SwitchPanel(BattlePanel.Store);
            var menu=new Rect(x+630,y+7,47,42);
            if(GUI.Button(menu,GUIContent.none,GUIStyle.none))
            {
                SwitchPanel(BattlePanel.Menu);
                return;
            }
            if(Event.current.type!=EventType.Repaint)return;
            bool menuHover=menu.Contains(Event.current.mousePosition);
            Glass(menu,menuHover?DockOver:DockTile,3);
            DrawUtilityIcon(new Vector2(menu.center.x,menu.y+13),Mark.Gear,menuHover?Gilt:Ivory);
            BattleLabel(new Rect(menu.x,menu.y+24,menu.width,17),"设置",dockValue,menuHover?Gilt:Body);
            DrawBattleHints(dock,me,hero,recallButton,hint,BuffBounds(dock,me,AmmoHidden));
            if((inspected.slot>=0 || (drone && hint=="医疗探机")) && !dockMenu && !store && !score && !tactics && !MonitorOpen)
                DrawSkillDescription(hero,inspected.slot,inspected.summon,new Rect(x,0,dock.width,dock.y),dock.y-65);
        }

        void DrawBattleHints(Rect dock,Unit me,ContentEntry hero,Rect recallButton,string hint,Rect buffs)
        {
            float x=dock.x,y=dock.yMax-DockHeight;
            if(battlefield?.HeroesOnly==true && me?.alive==true)
            {
                var mode=new Rect(dock.xMax-103,dock.y-26,97,22);
                if(mode.Overlaps(buffs))mode.y=buffs.y-25;
                Glass(mode,new Color32(60,14,20,248),4);
                Glass(mode,BattleRed,4,1);
                BattleLabel(mode,"仅敌方英雄",dockBadge,BattleRed);
            }
            Rect ammo=TouchInterface?default:DrawAmmoReadout(dock,me);
            bool buffHovered=DrawBuffStrip(buffs,me,hero,me?.recall?.t>0);
            if(ammo.width>0)
                buffs=buffs.width==0?ammo:Rect.MinMaxRect(Mathf.Min(buffs.x,ammo.x),Mathf.Min(buffs.y,ammo.y),
                    Mathf.Max(buffs.xMax,ammo.xMax),Mathf.Max(buffs.yMax,ammo.yMax));
            if(!TouchInterface && new Rect(x,y,161,DockHeight).Contains(Event.current.mousePosition))
            {
                string keys=FourSkills(me?.hero)?(MouseScheme?"Q/W/E/R":"Q/空格/E/R"):(MouseScheme?"Q/W/E":"Q/E/R");
                hint=(MouseScheme?"右键移动    左右键点敌普攻    A 索敌    ":"WASD 或右键移动    左右键点敌普攻    ")+keys+(CastOnRelease?" 松键施放":" 瞄准    左键确认")+"    Ctrl 查看属性    Ctrl + 技能键升级";
            }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            nearlHintTop258=dock.y;
            if(ChoosingNearl258)return;
#endif
            if(hint==null && aiming==null && playingReplay==null && SunCharge.Active(me))
                hint=ChargeHint(me);
            if(dockMenu && !TouchInterface && hint==null)
                hint=FreeCamera?"F2 切换镜头    边缘或中键拖动平移    长按中键或 C 标记":
                    "F2 切换镜头    左键拖动小地图查看    长按中键或 C 标记";
            if(hint==null && aiming==null && Time.unscaledTime<cooldownTipUntil)hint=cooldownTip;
            if(hint==null && battlefield?.IndicatorHint==Battlefield.LostAim && aiming!=null)
                hint=Battlefield.LostAim+(TouchInterface?"    ·    拖动重新瞄准":"    ·    移动鼠标重新瞄准");
            if(hint==null && aiming=="skill" && slot==2 && me?.hero=="viviana" && !(me.viviana196?.rCharge?.serial>0))
            {
                string preview=battlefield?.IndicatorHint;
                string control=HoldFlame?"蓄力模式    ·    再次按键释放":
                    TouchInterface?"拖动锁定    ·    按住 0.45 秒蓄力":"选择敌方干员    ·    按住 Shift 蓄力";
                hint=string.IsNullOrEmpty(preview)?control:preview+"    ·    "+control;
            }
            if(hint==null && battlefield?.IndicatorHint!=null && (aiming==null || aiming=="skill" || aiming=="summon"))
                hint=battlefield.IndicatorHint+(aiming==null || FistHeld?"":!TouchInterface?
                    (releaseKey!=KeyCode.None?"    ·    松键施放    Esc 取消":desktopSuggestion!=null?"    ·    移动鼠标改向    左键施放":"    ·    左键施放    Esc 取消"):
                    mobileTouches.Dragging || SelfSummoner(AimedSummoner)?"    ·    松开施放":
                    mobileTouches.CapturingSkill?"    ·    拖动瞄准":"    ·    点击目标");
            if(aiming=="item160" && AimingWardP0 && hint==null)
                hint=battlefield?.IndicatorHint??(TouchInterface?"选择布眼位置":"选择布眼位置    左键确认    Esc 取消");
            if(aiming=="item160" && hint==null && PcItems30)hint=AimMessage30();
            if(AimedSummoner=="smite" && me?.gear30?.smiteP0>0 && hint!=null &&
                hint!=Battlefield.LostAim && hint!="松开取消")
                hint+="    真伤 "+me.gear30.smiteP0+"    回复 "+(me.gear30.jungleP0>=20?"12%":"8%")+
                    "    "+Mathf.Min(20,me.gear30.jungleP0)+"/20";
#if UNITY_STANDALONE_WIN
            if(hint==null && !TouchInterface && aiming==null && me?.NearlWait52>0)
                hint="耀阳降临    "+ShortTime(me.NearlWait52)+" 秒";
#endif
            if(aiming==HexCast && hint==null)hint=HexCatalog254.Get(hexTarget)?.name+"    左键施放    右键或 Esc 取消";
            if(aiming!=null && hint==null)
                hint=!TouchInterface?(releaseKey!=KeyCode.None?"松键施放    Esc 取消":"左键施放    右键取消并移动    Esc 取消"):
                    mobileTouches.CapturingSkill?"拖动瞄准":"点击目标";
            if(AimedSummoner=="smite" && me?.gear30?.smiteP0>0 && !string.IsNullOrEmpty(hint) &&
               hint!="松开取消")
                hint+="    真伤 "+me.gear30.smiteP0+"    回复 "+me.gear30.healP0+
                    "    打野 "+Mathf.Clamp(me.gear30.jungleP0,0,20)+"/20";
            if(me?.recall?.t>0 && me.alive && nativeRoom?.Reconnecting!=true)
            {
                Glass(recallButton,DockMint,TouchInterface?100:4,2);
                var bar=new Rect(dock.center.x-112,dock.y-34,224,28);
                if(bar.Overlaps(buffs))bar.y=buffs.y-bar.height-4;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                nearlHintTop258=bar.y;
#endif
                Glass(bar,DockInk);
                float progress=1-Mathf.Clamp01(me.recall.t/5f);
                var fill=new Rect(bar.x+4,bar.yMax-6,(bar.width-8)*progress,3);
                Glass(fill,DockMint,1);
                Glass(new Rect(fill.xMax-1,fill.y-1,2,5),Color.white,1);
                bar.height-=5;
                string cancel=TouchInterface?"再次点击取消":MouseScheme?"B 取消":"T / Y 取消";
                BattleLabel(bar,$"回城中    {Mathf.Ceil(me.recall.t*10)/10:0.0} 秒    ·    {cancel}",dockBadge,Color.white);
                return;
            }
            if(buffHovered)return;
            if(me?.alive==true && (hint==null || recallButton.Contains(Event.current.mousePosition)))
                hint=RecallNotice(me)??hint;
            if(me!=null && !me.alive)hint=respawnCaption.Get(Mathf.CeilToInt(me.respawn),"等待复活    "," 秒");
            if(hint==null && aiming==null && me?.alive==true && !dockMenu && localView?.balanceP0==true)
                hint=battlefield?.BrushCaption34;
            if(hint==null && aiming==null && me?.alive==true && !tactics && !store && !score)
                hint=RankHint123(me);
            if(nativeRoom?.Reconnecting==true)hint="正在重连房主…";
            if(hint==null && !dockMenu)hint=OperatorStatus(me);
            if(string.IsNullOrEmpty(hint) || ShowBattleNotice)return;
            dockTip.text=hint;
            float desired=Mathf.Ceil(dockHint.CalcSize(dockTip).x)+25;
            float width=Mathf.Min(dock.width,desired);
            bool wrap=desired>dock.width;
            float height=wrap?Mathf.Max(23,Mathf.Ceil(dockWrappedHint.CalcHeight(dockTip,Mathf.Max(1,width-16)))+8):23;
            Color tone=default;
            var price=aiming=="skill" && !dockMenu && nativeRoom?.Reconnecting!=true && hint!="松开取消"?
                AimResource(me,hero,slot,out tone):null;
            float span=0;
            if(price!=null)
            {
                dockTip.text=price;
                span=Mathf.Ceil(dockHint.CalcSize(dockTip).x)+18;
            }
            bool stack=width+span>dock.width;
            var bubble=new Rect(dock.center.x-(width+(stack?0:span))*.5f,dock.y-6-height,width,height);
            if(bubble.Overlaps(buffs))bubble.y=buffs.y-bubble.height-4;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            nearlHintTop258=bubble.y;
#endif
            Glass(bubble,DockInk);
            var label=wrap?new Rect(bubble.x+8,bubble.y,width-16,height):bubble;
            BattleLabel(label,hint,wrap?dockWrappedHint:dockHint,aiming!=null?BattleGold:Color.white);
            if(price!=null)
            {
                var chip=new Rect(stack?dock.center.x-span*.5f:bubble.xMax+3,stack?bubble.y-25:bubble.y,span-3,23);
                Glass(chip,DockInk);
                BattleLabel(chip,price,dockHint,tone);
                dockTip.text=hint;
            }
        }
    }
}
