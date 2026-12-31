using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Store by scheme and layout, in wire order (skills 0..3, summons 4/5, recall 6).
        // DisplaySlot alone owns the visual permutation for Talulah.
        readonly string[] pcLayouts=new string[6];
        int editingKey=-1;
        string bindingMessage;
        static int LayoutId(string hero,bool mouse)=>
            (mouse?3:0)+(hero=="talulah"?2:FourthSkill.Has(hero)?1:0);
        static string LayoutPref(int layout)=>"ash.win.bindings.v1."+layout;
        static char DefaultKey(string hero,bool mouse,int i)
        {
            if(i<4)return i<FourthSkill.Count(hero)?FourthSkill.KeyChar(hero,mouse,i):'-';
            if(i<6)return (mouse?"DF":"FG")[i-4];
            return mouse?'B':'T';
        }
        static string DefaultLayout(string hero,bool mouse)
        {
            var a=new char[7];
            for(int i=0;i<a.Length;i++)a[i]=DefaultKey(hero,mouse,i);
            return new string(a);
        }
        static KeyCode PcCode(char c)=>c==' '?KeyCode.Space:c>='A' && c<='Z'?(KeyCode)((int)KeyCode.A+(c-'A')):KeyCode.None;
        static bool KeyAllowed(string hero,bool mouse,int slot,char c)
        {
            if(slot==3 && !FourthSkill.Has(hero))return c=='-';
            if(c==' ')return FourthSkill.SpecialLayout(hero) && !mouse && slot==1;
            if(c<'A' || c>'Z')return false;
            if(!FourthSkill.Has(hero) && (c=='T' && slot!=6 || mouse && c=='B' && slot!=6))return false;
            // Preserve movement, attack, shop, map, hex and the PRTS recall alias.
            return (mouse?"APVMH":"WASDBVMHY").IndexOf(c)<0;
        }
        static bool ValidLayout(string hero,bool mouse,string saved)
        {
            if(saved==null || saved.Length!=7)return false;
            for(int i=0;i<7;i++)
                if(!KeyAllowed(hero,mouse,i,saved[i]) || saved.IndexOf(saved[i])!=i)return false;
            return true;
        }
        // Keep explicitly saved keys in their original wire slots, including older C layouts.
        static string ResolveSaved28(string hero,bool mouse,string saved)=>
            ValidLayout(hero,mouse,saved)?saved:DefaultLayout(hero,mouse);
        internal static bool AcceptLayout64(int id,string value)=>
            ValidLayout(id%3==2?"talulah":id%3==1?"crownslayer":null,id>=3,value);
        bool FollowF128(string hero,bool mouse)=>FourthSkill.FollowKey(hero,mouse)==KeyCode.F1 &&
            (hero=="talulah" || LayoutKeys(hero,mouse)[1]==' ');
        string LayoutKeys(string hero,bool mouse)
        {
            int id=LayoutId(hero,mouse);
            if(pcLayouts[id]!=null)return pcLayouts[id];
            var saved=PcSettingsSupported?PcPreferences64.GetString(LayoutPref(id),""):null;
            return pcLayouts[id]=ResolveSaved28(hero,mouse,saved);
        }
        static string KeyWord(char c)=>FourthSkill.FormatKey(c);
        string SkillLine(string hero,bool mouse)
        {
            var k=LayoutKeys(hero,mouse);
            string line=KeyWord(k[0])+" / "+KeyWord(k[1])+" / "+KeyWord(k[FourthSkill.DisplaySlot(hero,2)]);
            if(FourthSkill.Has(hero))line+=" / "+KeyWord(k[FourthSkill.DisplaySlot(hero,3)]);
            return line;
        }
        string SkillHint22(string hero)
        {
            var k=LayoutKeys(hero,MouseScheme);
            var line=SkillLine(hero,MouseScheme);
            if(FourthSkill.SpecialLayout(hero))return line+"    "+KeyWord(k[3])+" 自动成长    Ctrl + "+KeyWord(k[0])+" / "+KeyWord(k[1])+" / "+KeyWord(k[2])+" 升级"+(FollowF128(hero,MouseScheme)?"    按住 F1 跟随":"");
            return (MouseScheme?"右键移动    左键普攻    A 索敌    ":"WASD 或右键移动    左键普攻    ")+line+"    左键确认    Ctrl + 技能键升级";
        }
        string RecallKey22(string hero)=>KeyWord(LayoutKeys(hero,MouseScheme)[6])+(MouseScheme?"":" / Y");
        void PersistLayout(string hero,bool mouse,string keys)
        {
            int id=LayoutId(hero,mouse);
            pcLayouts[id]=keys;
            PcPreferences64.SetString(LayoutPref(id),keys);
            PcPreferences64.Save();
        }
        void EndKeyEdit(){editingKey=-1;bindingMessage=null;}
        void ControlKeyEvent(Event e)
        {
            if(pcBlurred || !PcSettingsSupported || TouchInterface || NeedsControlSetup || e.type!=EventType.KeyDown)return;
            string hero=options?.hero;
            bool mouse=MouseScheme;
            int display=(int)e.keyCode-(int)KeyCode.Alpha1;
            if(editingKey<0)
            {
                if(e.keyCode==KeyCode.Backspace)
                {
                    PersistLayout(hero,mouse,DefaultLayout(hero,mouse));
                    bindingMessage="已重置当前方案的本组按键";
                    UiSound(UiCue.Danger);
                }
                else if(display>=0 && display<7)
                {
                    if(display==3 && !FourthSkill.Has(hero)){bindingMessage="当前干员没有第四技能";e.Use();return;}
                    editingKey=display<4?FourthSkill.DisplaySlot(hero,display):display;
                    bindingMessage="第 "+(display+1)+" 键  ·  按新字母键，Esc 取消";
                }
                else return;
                e.Use();return;
            }
            if(e.keyCode==KeyCode.Escape){EndKeyEdit();e.Use();return;}
            if(e.keyCode==KeyCode.None)return;
            char c=e.keyCode==KeyCode.Space?' ':(int)e.keyCode>=(int)KeyCode.A && (int)e.keyCode<=(int)KeyCode.Z?
                (char)('A'+(int)e.keyCode-(int)KeyCode.A):'\0';
            var k=LayoutKeys(hero,mouse);
            if(!KeyAllowed(hero,mouse,editingKey,c))bindingMessage="不可用或已保留，换一个字母键";
            else if(k.IndexOf(c)>=0 && k[editingKey]!=c)bindingMessage="该键已占用，换一个键或 Esc 取消";
            else
            {
                var next=k.ToCharArray();
                next[editingKey]=c;
                PersistLayout(hero,mouse,new string(next));
                editingKey=-1;bindingMessage="已保存   "+KeyWord(c);
                UiSound(UiCue.Confirm);
            }
            e.Use();
        }

        bool BlocksHotkeys22=>ControlsOpen || settingsPage19A || dockMenu || emoteOpen ||
            store || storeTextFocused || score || tactics || hexPanel || deployment!=null ||
            frontTransition || draftView!=null || playingReplay!=null;

        // Never steal a previously saved binding, including a fourth-skill layout.
        bool PcBattle53=>PcSettingsSupported && !TouchInterface;
        static bool Plain53()=>!Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt) &&
            !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift) &&
            !Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl) &&
            !Input.GetKey(KeyCode.LeftWindows) && !Input.GetKey(KeyCode.RightWindows);
        bool FreeKey53(Unit me,char key)=>PcBattle53 && me!=null && LayoutKeys(me.hero,MouseScheme).IndexOf(key)<0;

        void UtilityTip53(string label)
        {
            cooldownTip=label;
            cooldownTipUntil=Time.unscaledTime+1.4f;
        }
        bool RestoreKey53(Unit me)=>localView?.hexMode!=true && FreeKey53(me,'H');
        void Restore53(Unit me)
        {
            if(PcBattle53)
            {
                if(me==null || !me.alive)return;
                DismissDesktopAim(Time.frameCount);
                if(me.healCd>0)
                {
                    UtilityTip53((me.hero=="silence2"?"医疗探机":"恢复")+"冷却中  "+Mathf.CeilToInt(me.healCd)+" 秒");
                    return;
                }
            }
            Order(new BattleOrder{type="heal"});
        }
        const string Beacon53="beacon1512";
        static string BeaconLock53(Unit me)
        {
            if(me?.hero!="exusiai" || !me.alive)return "无法部署信标";
            var b=me.beacon1512;
            if(b==null)return null; // Older compact hosts do not carry this field. Ask the host.
            if(b.pending?.remaining>0)return "信标传送中";
            if(b.cooldown>0)return "信标冷却中";
            if(b.charges<=0)return "升级「使命必达！」获得信标";
            if(me.stun>0)return "受控中";
            return null;
        }
        string BeaconCaption53(Unit me)
        {
            const string plain="向友方干员部署信标";
            if(!PcBattle53)return plain;
            var b=me?.beacon1512;
            string key=FreeKey53(me,'Z')?"Z  ":"";
            if(b==null)return key+plain;
            string state=b.pending?.remaining>0?"传送中 "+Mathf.CeilToInt(b.pending.remaining)+" 秒":
                b.cooldown>0?"冷却 "+Mathf.CeilToInt(b.cooldown)+" 秒":
                b.charges>0?"部署信标":"升级「使命必达！」获得信标";
            return key+state+"    "+b.charges+"/3";
        }
        void BeginBeacon53(Unit me)
        {
            if(PcBattle53)
            {
                DismissDesktopAim(Time.frameCount);
                string reason=BeaconLock53(me);
                if(reason!=null){tactics=false;UtilityTip53(reason);return;}
            }
            tactics=false;Aim(Beacon53,0);
        }
        static bool BeaconAlly53(Unit me,Unit target)=>me!=null && target!=null && me.id!=target.id &&
            !string.IsNullOrEmpty(target.id) && target.team==me.team && target.kind=="hero" &&
            target.alive && !target.blockBeacon53 && !(target.beaconIncoming1512?.remaining>0);
        void CommitBeacon53(Unit target)
        {
            var me=InputCaster();
            var reason=BeaconLock53(me);
            if(reason!=null){aiming=null;UtilityTip53(reason);return;}
            if(!BeaconAlly53(me,target))
            {
                UtilityTip53("请选择其他存活且可传送的友方干员");
                return; // A mistap cannot discard the pending selection or send a ground order.
            }
            aiming=null;cooldownTipUntil=0;
            Order(new BattleOrder{type=Beacon53,target=target.id});
        }

        bool UtilityKey53(Unit me,bool learn,System.Func<KeyCode,bool> pressed)
        {
            if(!PcBattle53 || learn || !me.alive)return false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(options?.training==true && !options.hexMode && aiming==null && !pcBlurred && !cancelMovement &&
               PracticeReady27 && !localView.hexMode)
            {
                bool down=pressed(KeyCode.LeftBracket),up=pressed(KeyCode.RightBracket);
                if(down!=up && me.level>=1 && me.level<=18 && (up?me.level<18:me.level>1) && Plain53())
                {
                    UiSound(UiCue.Battle);
                    Order(new BattleOrder{type="training176",action="level",value=me.level+(up?1:-1)});
                    return true;
                }
            }
            if(pressed(KeyCode.J) && FreeKey53(me,'J') && Plain53() && battlefield!=null && !pcBlurred &&
                !cancelMovement && aiming==null && string.IsNullOrEmpty(localView?.winner) && !BlocksHotkeys22)
            {
                battlefield.ShowAllBuildingRanges78=!battlefield.ShowAllBuildingRanges78;
                UtilityTip53(battlefield.ShowAllBuildingRanges78?"建筑射程 · 全部":"建筑射程 · 附近");
                UiSound(UiCue.Battle);
                return true;
            }
#endif
            if(pressed(KeyCode.H) && RestoreKey53(me) && Plain53())
            {
                UiSound(UiCue.Battle);Restore53(me);return true;
            }
            if(me.hero=="exusiai" && pressed(KeyCode.Z) && FreeKey53(me,'Z') && Plain53())
            {
                UiSound(UiCue.Battle);BeginBeacon53(me);return true;
            }
            return false;
        }
        bool ToggleTactics53(bool overlay,bool escape,bool panelButton,System.Func<KeyCode,bool> pressed)
        {
            if(overlay || escape || panelButton || pcBlurred || cancelMovement || store || score || storeTextFocused ||
               hexPanel || !PcBattle53 || !Plain53())return false;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(localView?.cost!=null && pressed(KeyCode.L) && WaveShortcut)
            {ToggleWaves();return true;}
#endif
            if(!pressed(KeyCode.K) || !FreeKey53(InputCaster(),'K'))return false;
            SwitchPanel(BattlePanel.Tactics);
            return true;
        }
        bool CancelRecall53(bool escape,bool overlay,bool panelOpen)
        {
            if(!escape || overlay || panelOpen || aiming!=null || BlocksHotkeys22 || !PcBattle53 ||
               pcBlurred || cancelMovement || nativeRoom?.Reconnecting==true || !Plain53())return false;
            var me=InputCaster();
            if(me?.alive!=true || !(me.recall?.t>0))return false;
            Order(new BattleOrder{type="recallCancel"});
            return true;
        }
        // Normal matches use 1..6. Hex keeps its existing digits; Ctrl routes to the bag.
        bool DispatchPcKeys(bool learn,System.Func<KeyCode,bool> pressed)
        {
            if(BlocksHotkeys22)return false;
            var me=InputCaster();
            if(me==null)return false;
            var keys=LayoutKeys(me.hero,MouseScheme);
            if(UtilityKey53(me,learn,pressed))return true;
            ReadSkillBindings(learn,pressed);
            for(int i=0;i<2;i++)
                if(pressed(PcCode(keys[4+i])))BattleHotkey("summon",i);
            if(pressed(PcCode(keys[6])) || (!MouseScheme && pressed(KeyCode.Y)))
            {
                DismissDesktopAim(Time.frameCount);
                Order(new BattleOrder{type="recall"});
                return true;
            }
            if(PcSettingsSupported && !TouchInterface && (learn || localView?.hexMode!=true) && me.items!=null)
                for(int i=0;i<me.items.Length && i<6;i++)
                {
                    if(!pressed((KeyCode)((int)KeyCode.Alpha1+i)) && !pressed((KeyCode)((int)KeyCode.Keypad1+i)))continue;
                    EnsureShopCatalog();
                    var item=shopCatalog.Find(me.items[i]);
                    if(item==null || item.use==ShopCatalog.Use.Passive)continue;
                    DismissDesktopAim(Time.frameCount);
                    UiSound(UiCue.Battle);
                    UseShopItem(item,i,me);
                    return true;
                }
            return false;
        }
    }
}
