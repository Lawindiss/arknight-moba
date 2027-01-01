using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using AshRules;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    // Project the same local, non-standard and Unity overrides as LocalMatch.
    // RuleCatalog returns a copy. Never edit a lobby card or a replay snapshot.
    internal sealed class SkillModeText
    {
        static readonly Regex Fields = new Regex(@"\{([\w.]+)(?::(pct|each))?\}");
        readonly JObject data;
        readonly List<(string find, string replace)> changes = new List<(string,string)>();
        internal bool HasOverride { get; }

        internal SkillModeText(RuleCatalog catalog, JObject hero, bool standard, bool applied = false)
        {
            data = (JObject)hero.DeepClone();
            if ((string)hero["key"] == "exusiai") data["beacon"] = catalog.GetSection("features1512")?["beacon"];
            if ((string)hero["key"] == "hsguma" && Read(hero, "talents.1.allyIds") is JArray allies)
                AllyNames = string.Join("、", allies.Values<string>().Where(id => catalog.HeroIds.Contains(id))
                    .Select(id => (string)catalog.GetHero(id)["name"]));
            var modes = hero["modeOverrides"];
            // Local match cards already include the active patches and text edits.
            if (applied)
            {
                HasOverride = modes?["unity"] is JObject;
                return;
            }
            if (modes?["local"] is JObject local) Merge(data, local);
            if (!standard && modes?["nonStandard"] is JObject other) Merge(data, other);
            if (!(modes?["unity"] is JObject unity)) return;
            HasOverride = true;
            Merge(data, unity);
            if (hero["mechanics167"] != null)
            {
                foreach (string field in new[]{"q.base","q.cd","e.base","e.cd"})
                {
                    string token = "{mechanics167." + field + "}";
                    changes.Add((Expand(hero, token), Format(token)));
                }
            }
            if (!(unity["textRules"] is JArray rules)) return;
            foreach (var rule in rules)
            {
                string when = (string)rule["when"], find = (string)rule["find"];
                if (when != null && !Enabled(when)) continue;
                changes.Add((Expand(hero, find), Format((string)rule["replace"] ?? find)));
            }
        }

        static void Merge(JObject target, JObject patch)
        {
            foreach (var field in patch.Properties())
            {
                string key = field.Name;
                if (key == "textRules") continue;
                if ((key == "skills" || key == "talents") && field.Value is JArray slots && target[key] is JArray rows)
                {
                    for (int i = 0; i < rows.Count && i < slots.Count; i++)
                        if (slots[i] is JObject slot && rows[i] is JObject row) Merge(row, slot);
                }
                else if (field.Value is JObject values && target[key] is JObject current) Merge(current, values);
                else target[key] = field.Value.DeepClone();
            }
        }

        static JToken Read(JToken value, string path)
        {
            foreach (string key in path.Split('.'))
            {
                if (value is JObject obj) value = obj[key];
                else if (value is JArray rows && int.TryParse(key, out int i) && i >= 0 && i < rows.Count) value = rows[i];
                else return null;
            }
            return value;
        }

        internal static string Number(double n) => n.ToString("0.######", CultureInfo.InvariantCulture);
        static string Expand(JObject source, string text) => Fields.Replace(text, match =>
        {
            var value = Read(source, match.Groups[1].Value);
            if (value == null) return match.Value;
            string format = match.Groups[2].Value;
            string One(JToken n) => Number((double)n * (format.Length == 0 ? 1 : 100)) + (format == "each" ? "%" : "");
            return (value is JArray values ? string.Join("/", values.Select(One)) : One(value)) + (format == "pct" ? "%" : "");
        });

        internal string AllyNames { get; }
        internal string Percentages(string start, string growth, string levels)
        {
            int count = ((JArray)Read(data, levels)).Count;
            double first = Value(start), step = Value(growth);
            return string.Join("/", Enumerable.Range(0, count).Select(i => Number((first + i * step) * 100) + "%"));
        }

        internal bool Enabled(string path) => (bool?)Read(data, path) == true;
        internal bool Has(string path) => Read(data, path) != null;
        internal double Value(string path) => (double)Read(data, path);
        internal string Format(string text) => Expand(data, text);
        internal string Apply(string text)
        {
            foreach (var change in changes)
                if (!string.IsNullOrEmpty(change.find)) text = text.Replace(change.find, change.replace);
            return text;
        }

        internal string RideCooldown()
        {
            if (Has("skills.2.cooldowns")) return Format("{skills.2.cooldowns}");
            int ranks = (Read(data, "skills.2.springRide.baseDamage") as JArray)?.Count ?? 1;
            double cd = Value("skills.2.cd"), step = (double?)Read(data, "skills.2.cooldownReductionPerRank") ?? 0;
            return string.Join("/", Enumerable.Range(0, ranks).Select(i => Number(cd * (1 - step * i))));
        }
    }

    public sealed partial class LanClient
    {
        // IDs match tools/art/status-atlas.cjs. A resolved source takes priority over
        // its status mark. Historic events without an item ID retain an effect-specific mark.
        const float StatusCell=1f/8, StatusInset=2f/1024;
        static readonly Dictionary<string,(int icon,string name,string detail)> BuffInfo =
            new Dictionary<string,(int,string,string)>
        {
            {"red",(0,"红 Buff","普攻附加 18 点伤害，并使目标减速 1.5 秒。")},
            {"blue",(1,"蓝 Buff","法力回复翻倍，技能冷却恢复速度提高 20%。")},
            {"fountainSpeed159g",(2,"泉水疾行","移动速度提高 {v}%。离开泉水后短暂保留。")},
            {"haste",(3,"疾行","移动速度提高 40%。")},
            {"shield",(4,"护盾","当前护盾还可吸收 {v} 点伤害。")},
            {"guard",(5,"坚守","受到的伤害降低 30%。")},
            {"sprint23",(6,"冲刺","移动速度提高 15%。")},
            {"coop23",(7,"协同作战","攻击速度提高 {v}%。")},
            {"double23",(8,"连击","下一次普攻打出两段攻击，造成额外伤害。")},
            {"reconstruct23",(9,"重构","在光环范围内，攻击力提高 5%。")},
            {"tenacity23",(10,"抵抗","受到的控制效果持续时间缩短 20%。")},
            {"diffusion23",(11,"扩散","技能急速提高 15 点。")},
            {"mlynarEmp38",(12,"强化普攻","下次普攻命中非建筑目标时，附加攻击力 15% 的伤害，回复攻击力 120% 的生命值。")},
            {"m3Regen41",(13,"再生","每秒为自身和附近友方英雄回复生命值。")},
            {"bagpipeArmor149y",(14,"防御强化","护甲提高 {v} 点，装填速度翻倍。")},
            {"harukaSpeed149y",(15,"轻盈步伐","移动速度提高 {v}%。")},
            {"ishar",(16,"深海猎人的祝福","普攻附加 20 点真实伤害，击杀单位时回复 3% 最大生命值。")},
            {"sui",(17,"天有四时","最大生命值提高 15%，攻击速度提高 25%。")},
            {"sami",(18,"安玛的爱","每秒回复 1.5% 最大生命值，免疫减速和眩晕。")},
            {"item_sweep",(19,"扫描","侦测周围 15 范围内的隐藏单位。")},
            {"boss23",(20,"首领祝福","攻击力提高 8%，护甲和魔抗各提高 12 点。")},
            {"bossIshar",(21,"深海猎人的祝福","攻击力、法术强度、最大生命值、护甲和魔抗提高 10%。")},
            {"bossSui",(22,"天有四时","技能冷却时间缩短 15%。")},
            {"bossSami",(23,"安玛的爱","造成的伤害提高 15%，受到的伤害降低 20%。")},
            {"fire",(24,"火龙祝福","每层提高 5% 攻击力和法术强度。")},
            {"electric",(25,"电龙祝福","每层提高 5% 攻击速度，缩短 5% 技能冷却时间。")},
            {"earth",(26,"土龙祝福","每层提高 5% 护甲和魔抗。")},
            {"ice",(27,"冰龙祝福","每层提高 10% 移动速度。")},
            {"water",(28,"水龙祝福","每层每 5 秒回复 2% 最大生命值。")},
            {"stasis",(29,"凝滞","免疫伤害，期间无法移动或行动。")},
            {"item_shield",(30,"装备护盾","剩余护盾可吸收 {v} 点伤害。")},
            {"item_magicShield",(31,"法术护盾","剩余护盾可吸收 {v} 点法术伤害。")},
            {"item_potion",(32,"生命药水","每秒回复 {v} 点生命值。")},
            {"item_ironElixir",(33,"钢铁合剂","韧性提高 25%。")},
            {"item_artsElixir",(34,"法术合剂","法术强度提高 50 点，每秒额外回复 3 点法力。")},
            {"item_wrathElixir",(35,"愤怒合剂","攻击力提高 30 点，生命偷取提高 12%。")},
            {"item_move",(36,"加速","移动速度提高 {v}%。")},
            {"item_flatMove",(37,"轻盈","移动速度提高 {v} 点。")},
            {"item_force",(38,"自然之力","叠满 8 层时获得 70 点魔抗和 8% 移动速度。")},
            {"item_guinsoo",(39,"狂怒","每层提高 8% 攻击速度，最多叠加 4 层。")},
            {"item_ardent",(40,"炽热","攻击速度提高 25%，普攻附加 20 点魔法伤害。")},
            {"item_pipesAura",(41,"攻速光环","攻击速度提高 {v}%。")},
            {"item_hexplate",(42,"超载","攻击速度提高 30%，移动速度提高 15%。")},
            {"item_yuntal",(43,"疾射","攻击速度提高 30%。")},
            {"item_fiend",(44,"狂袭","攻击速度提高 50%，普攻消耗层数。")},
            {"item_hunger",(45,"渴血","全能吸血提高 15%。")},
            {"item_maw",(46,"救主","全能吸血提高 10%。")},
            {"item_terminus",(47,"明暗交替","交替获得双抗和双穿，最多叠加 6 层。")},
            {"item_protoplasm",(48,"复苏","每秒回复 {v} 点生命值，并获得 10% 移速和 25% 韧性。")},
            {"item_optics",(49,"远见","攻击距离增加 3.4。")},
            {"item_actualize",(50,"法力涌动","技能消耗翻倍，增强技能伤害和护盾，加快前两个技能的冷却恢复。")},
            {"item_celestial",(51,"星界庇护","受到的伤害降低 25%。")},
            {"item_dream",(52,"梦境","抵挡下一次伤害的一部分，并强化下一次普攻。")},
            {"item_shojin",(53,"聚焦","每层提高 3% 技能伤害，最多叠加 4 层。")},
            {"item_zeke",(54,"冰霜风暴","持续对周围敌人造成魔法伤害并使其减速 30%。")},
            {"item_titanic",(55,"巨型冲击","下一次普攻附加自身最大生命值 6% 的伤害。")},
            {"item_hurtRegen",(56,"受击回复","每秒额外回复 {v} 点生命值。")},
            {"item_hubris",(57,"盛名","攻击力提高 {v} 点。")},
            {"item_water",(58,"流水","法术强度提高 40 点，技能急速提高 15 点。")}
        };

        const int BuffColumns=18, BuffStep=37, BuffRow=46;
        Texture2D buffAtlas;
        GUIStyle buffTime,buffBody,buffRemaining;
        static readonly string[] BuffTimes=MakeBuffTimes();

        static string[] MakeBuffTimes()
        {
            var labels=new string[301];
            labels[0]="常驻";
            for(int i=1;i<labels.Length;i++)labels[i]=i<60?i+"s":$"{i/60}:{i%60:00}";
            return labels;
        }

        Rect BuffBounds(Rect dock,Unit me,bool hideAmmo=false)
        {
            int n=me?.alive==true?me.statusBuffs?.Length??0:0;
            if(n==0)return default;
            int columns=BuffColumns;
            float left=dock.x+6,bottom=dock.y-(hideAmmo?0:AmmoBounds(dock,me).height);
            float h=BuffRow*((n+columns-1)/columns);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Leave the practice meter readable even when a large set of effects wraps.
            var meter=battlefield!=null?battlefield.FrameReadout:default;
            if(meter.width>0 && meter.xMax>left && meter.yMax>bottom-h && meter.y<bottom)
            {
                left=Mathf.Max(left,meter.xMax+6);
                columns=Mathf.Clamp(Mathf.FloorToInt((dock.xMax-left)/BuffStep),1,BuffColumns);
                h=BuffRow*((n+columns-1)/columns);
            }
#endif
            return new Rect(left,bottom-h,Mathf.Min(n,columns)*BuffStep-3,h-3);
        }

        static Rect BuffTile(Rect bounds,int i)
        {
            int columns=Mathf.Max(1,Mathf.RoundToInt((bounds.width+3)/BuffStep));
            return new Rect(bounds.x+i%columns*BuffStep,bounds.yMax-(BuffRow-3)-i/columns*BuffRow,BuffStep-3,BuffRow-3);
        }

        // Use the shop's cache even for a consumed potion or an aura granted by a teammate.
        // An external skill must never change the local caster’s icon owner.
        readonly Dictionary<string,string[]> buffSkillPaths=new Dictionary<string,string[]>();
        Texture2D StatusArtwork(StatusBuff b,ContentEntry hero)
        {
            if(!string.IsNullOrEmpty(b.item))return media.VisibleIcon(b.item);
            if(!string.IsNullOrEmpty(b.spell))
            {
                int id=System.Array.IndexOf(summonerIds,b.spell);
                if(id>=0)return supportIcons[id]??(supportIcons[id]=media.VisibleTexture("FrontEnd/"+b.spell));
            }
            if(b.key=="skill")return OperatorSkillIcon(hero,b.slot);
            if(string.IsNullOrEmpty(b.sourceHero) || b.slot<0 || b.slot>3)return null;
            if(b.sourceHero==hero?.id)return OperatorSkillIcon(hero,b.slot);
            if(!buffSkillPaths.TryGetValue(b.sourceHero,out var paths))
                buffSkillPaths[b.sourceHero]=paths=new string[4];
            var name=paths[b.slot]??(paths[b.slot]="SkillIcons/"+b.sourceHero+"_"+b.slot);
            return media.VisibleTexture(name);
        }

        static Color StatusColor(StatusBuff b)
        {
            if(!string.IsNullOrEmpty(b.item))return BattleGold;
            if(b.key=="skill" || !string.IsNullOrEmpty(b.sourceHero))return new Color32(79,207,255,255);
            return BuffAccent(b.key);
        }

        bool DrawBuffStrip(Rect bounds,Unit me,ContentEntry hero,bool recalling)
        {
            if(bounds.width==0)return false;
            if(buffTime==null)
            {
                buffAtlas=Resources.Load<Texture2D>("FrontEnd/BuffAtlas");
                buffTime=TerminalText(11,Color.white,true,TextAnchor.MiddleCenter);
                buffRemaining=TerminalText(10,Color.white,false,TextAnchor.MiddleRight);
                buffBody=TerminalText(11,Color.white);
                buffBody.wordWrap=true;
            }
            Vector2 pointer=Event.current.mousePosition;
#if UNITY_STANDALONE_WIN
            if(smokeBuffPointer.HasValue)pointer=smokeBuffPointer.Value;
#endif
            int hovered=-1;
            for(int i=0;i<me.statusBuffs.Length;i++)
            {
                var b=me.statusBuffs[i];
                var tile=BuffTile(bounds,i);
                bool hover=tile.Contains(pointer);
                if(hover)hovered=i;
                if(Event.current.type!=EventType.Repaint)continue;
                var accent=StatusColor(b);
                bool expiring=b.t>0 && b.t<=Mathf.Min(3,b.duration>0?b.duration*.3f:3);
                var color=expiring?(Color)new Color32(255,136,75,255):accent;
                Glass(tile,new Color32(7,15,23,242),1);
                var icon=new Rect(tile.x+3,tile.y+1,28,28);
                var art=StatusArtwork(b,hero);
                if(art!=null)GUI.DrawTexture(icon,art,ScaleMode.ScaleToFit);
                else if(buffAtlas!=null)
                {
                    int index=BuffInfo.TryGetValue(b.key,out var info)?info.icon:
                        b.key=="skill"?60:!string.IsNullOrEmpty(b.item)?61:59;
                    const float span=StatusCell-2*StatusInset;
                    GUI.DrawTextureWithTexCoords(icon,buffAtlas,new Rect(
                        (index%8)*StatusCell+StatusInset,(7-index/8)*StatusCell+StatusInset,span,span));
                }
                // Thin brackets leave the silhouette visible. The line follows simulation
                // time, including replay pause, and never fabricates a duration for a stack.
                Glass(new Rect(tile.x,tile.y,2,12),accent,0);
                Glass(new Rect(tile.x,tile.y,9,1),accent,0);
                float fill=b.t>0 && b.duration>0?Mathf.Clamp01(b.t/b.duration):1f;
                Glass(new Rect(tile.x+1,tile.y+29,tile.width-2,2),DockLine,0);
                Glass(new Rect(tile.x+1,tile.y+29,(tile.width-2)*fill,2),color,0);
                if(b.stacks>0 && b.t>0)
                {
                    var count=new Rect(tile.xMax-(b.stacks<10?14:20),tile.y+14,b.stacks<10?13:19,15);
                    Glass(count,new Color32(0,6,10,232),1);
                    BattleLabel(count,b.stacks.ToString(),buffTime,BattleGold);
                }
                int seconds=Mathf.Max(0,Mathf.CeilToInt(b.t));
                string clock=seconds==0 && b.stacks>0?b.stacks+" 层":
                    seconds<BuffTimes.Length?BuffTimes[seconds]:$"{seconds/60}:{seconds%60:00}";
                BattleLabel(new Rect(tile.x,tile.y+30,tile.width,13),clock,buffTime,expiring?color:Color.white);
                if(hover)Glass(tile,Color.white,1,1);
            }
            if(hovered>=0)DrawBuffTooltip(bounds,BuffTile(bounds,hovered),me.statusBuffs[hovered],hero,recalling);
            return hovered>=0;
        }

        // In game (including replays), trust the frame. Before deployment use
        // the selected mode so a room and a local match show the same kit.
        bool OperatorRulesP0 => localView!=null?localView.balanceP0:
            playingReplay==null && !options.training && !options.trial && !options.dukeTrial && !options.hexMode &&
            (options.map=="summoners-rift-14-1" || options.map=="sanctuary-forest-185" && options.grandSanctuary);

        bool SoloProfile258 {
            get {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                return playingReplay==null && room==null && nativeRoom==null && !connected && string.IsNullOrEmpty(token);
#else
                return false;
#endif
            }
        }
        RuleCatalog modeCatalog;
        readonly Dictionary<(string id, bool standard),SkillModeText> modeCards =
            new Dictionary<(string,bool),SkillModeText>();

        SkillModeText SkillMode(ContentEntry hero, bool standard)
        {
            if (frontRules == null || hero?.id == null) return null;
            if (hero.SkillSource != null)
                return hero.BattleText ??= new SkillModeText(frontRules, hero.SkillSource, standard, true);
            if (!ReferenceEquals(modeCatalog, frontRules))
            {
                modeCatalog = frontRules;
                modeCards.Clear();
            }
            var key = (hero.id, standard);
            if (!modeCards.TryGetValue(key, out var projection))
            {
                if (!frontRules.HeroIds.Contains(hero.id)) return null;
                projection = new SkillModeText(frontRules, frontRules.GetHero(hero.id), standard);
                modeCards.Add(key, projection);
            }
            return projection;
        }

        string NearlText258(ContentEntry hero,string text)
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(!SoloProfile258 || string.IsNullOrEmpty(text))return text;
            var mode=SkillMode(hero,OperatorRulesP0);
            text=Guide259.Talent(hero.id,text,mode);
            if(hero.id=="nearl2" && mode?.HasOverride==true)
            {
                string threshold=mode.Format("{mechanics167.q.threshold}");
                return mode.Apply(text)
                    .Replace("Q学习后通过击杀累积"+threshold+"点，","学会Q后，击败敌人积蓄灿焰。\n满"+threshold+"点时，")
                    .Replace("；"+threshold+"点永久","。\n满"+threshold+"点时，永久")
                    .Replace("；整局一次，进度与奖励阵亡保留。","。\n每局一次，阵亡保留进度与加成。")
                    .Replace("造成"+mode.Format("{mechanics167.q.base}"),"造成\n"+mode.Format("{mechanics167.q.base}"))
                    .Replace("和原版S1发光武器","并点亮灿焰长刃").Replace("及原版S1发光武器表现","并点亮灿焰长刃");
            }
#endif
            return text;
        }

        static string SunChargeText(SkillModeText mode,bool standard)
        {
            string shield=standard?"{mechanics167.r.shield:pct}":"{mechanics167.r.nonStandardShield:pct}";
            return mode.Format(
                "一段 · 全图选择可选中的敌方干员，无视视野，预警{mechanics167.r.delay}秒后传送至其附近。等待时可移动、普攻及施法。受到有效攻击（含小兵、野怪、护盾吸收）、目标阵亡或不可选中、无合法落点均会取消。消耗{skills.2.mana}法力，落地或取消后冷却{mechanics167.r.cd}秒。"
                +"\n天降震击 · 落地对半径{mechanics167.r.landingRadius}内敌人造成{mechanics167.r.landingBase}（+{mechanics167.r.landingAd:pct}攻击力）物理伤害，眩晕{mechanics167.r.landingStun}秒。获得"+shield+"最大生命护盾，{mechanics167.r.empower}秒内普攻附加目标最大生命{mechanics167.r.trueDamage:pct}的真实伤害（建筑除外）。收枪{mechanics167.r.landingLock}秒，移动可转向，无法普攻或施放一技能与大招。"
                +"\n二段 · 收枪后{mechanics167.r.recastWindow}秒内可免费施放一次骑枪突进。沿指定方向在{mechanics167.r.dashDuration}秒内突进最多{mechanics167.r.dashRange}单位，遇墙或首名敌方干员停止，对拦截者造成{mechanics167.r.dashBase}（+{mechanics167.r.dashAd:pct}攻击力）物理伤害。一段冷却照常计算。");
        }

        static string SpringRideText(SkillModeText mode,bool standard)
        {
            return mode.Format(
                "一段 · 淘气包直冲{skills.2.range}单位，撞墙停止。首次施放会结束「点燃」，沿途造成{skills.2.springRide.baseDamage}（+{skills.2.springRide.artsRatio:pct} 技能强度 S）术伤，眩晕{skills.2.springRide.stun}秒。停驻{skills.2.springRide.guard.duration}秒，可受击并主动攻击。"
                +"\n二段 · 淘气包存活时可免费骑乘 {skills.2.springRide.duration} 秒，再次结束「点燃」，移速和减伤+{skills.2.springRide.speedAndReductionRatio:pct}（真实伤害除外），仅可移动。火山在半径{skills.2.springRide.volcano.radius}内自动攻击{skills.2.springRide.volcano.maxHits}轮，每轮至多{skills.2.springRide.volcano.maxTargets}个目标，各受{skills.2.springRide.volcano.baseDamage}（+{skills.2.springRide.volcano.artsRatio:pct} 技能强度 S）术伤。"
                +"\n每轮重选 · 干员＞兵线＞大小龙＞野怪＞召唤物，同类就近，不锁建筑。技能强度 S 为等级基础攻击力（含被动及自身团队增益）＋55% 源石技艺强度，不计装备攻击力。"
                +(standard?"冷却"+mode.RideCooldown()+"秒，法力{skills.2.mana}。":""));
        }

        string SkillDescription123(ContentEntry hero,int slot)
        {
            bool standard=OperatorRulesP0,solo=SoloProfile258;
            var mode=standard||solo?SkillMode(hero,standard):null;
            if(hero.id=="nearl2" && slot==2)
            {
                if(mode?.Has("mechanics167.r.nonStandardShield")==true)return SunChargeText(mode,standard);
                return SunCharge.Description(solo||standard,standard?hero.nearlShieldP0:0);
            }
            string text=hero.skillDescriptions[slot];
            if(string.IsNullOrEmpty(text))return text;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if(solo)text=Guide259.Skill(hero.id,slot,text,mode);
            if(!standard && (TouchInterface || playingReplay!=null || room!=null || nativeRoom!=null || connected || !string.IsNullOrEmpty(token)))return text;
#else
            if(!standard)return text;
#endif
            if(mode?.HasOverride==true)
            {
                if(slot==2 && mode.Has("skills.2.springRide"))return SpringRideText(mode,standard);
                if(hero.id=="nearl2" && slot==0 && solo)return NearlText258(hero,text);
                return mode.Apply(text);
            }
            // Legacy catalogues predate modeOverrides and carry only the original text.
            if(hero.id=="dionysus" && slot==0)
                return text.Replace("距离14","距离16").Replace("长14","长16").Replace("长度14","长度16");
            if(hero.id=="eyja" && slot==2)
                return "一段 · 淘气包直冲18单位，撞墙停止。首次施放会结束「点燃」，沿途造成120/190/260（+85% 技能强度 S）术伤，眩晕0.75/0.9/1.05秒。停驻5秒，可受击并主动攻击。"
                      +"\n二段 · 淘气包存活时可免费骑乘 5 秒，再次结束「点燃」，移速和减伤+25/30/35%（真实伤害除外），仅可移动。火山在半径16内自动攻击10轮，每轮至多4个目标，各受42/58/74（+32% 技能强度 S）术伤。"
                      +"\n每轮重选 · 干员＞兵线＞大小龙＞野怪＞召唤物，同类就近，不锁建筑。技能强度 S 为等级基础攻击力（含被动及自身团队增益）＋55% 源石技艺强度，不计装备攻击力。"
                      +(standard?"冷却50/47.5/45秒，法力110。":"");
            if(hero.id=="qiubai" && slot==1)
                return text.Replace("直接命中消耗旧印记并刷新承影。","仅承影位移命中消耗自己的落英印记并刷新承影。普攻和其他技能保留印记。");
            if(hero.id=="nearl2")
            {
                if(slot==0)return NearlText258(hero,text).Replace("70/100/130/160/190","80/110/140/170/200").Replace("9/8.5/8/7.5/7秒","8.5/8/7.5/7/6.5秒");
                if(slot==1)return text.Replace("100/140/180/220/260","110/150/190/230/270").Replace("22/21/20/19/18秒","20/19/18/17/16秒");
            }
            if(!standard)return text;
            if(hero.id=="silence2" && slot==0)
                return text.Replace("需要普攻指令，空A不恢复、移动时不普攻。","站定自动治疗受伤友方干员（含自身），普攻可指定目标，移动时暂停。");
            if(hero.id=="viviana")
                return text.Replace("10/15/20/25/30+7%","12/18/24/30/36+8%")
                    .Replace("60/85/110/135/160+35%","70/100/130/160/190+40%")
                    .Replace("20/24/28/32/36+50%","24/29/34/39/44+58%")
                    .Replace("200/300/400+80%","230/345/460+90%");
            if(hero.id=="crownslayer")
                return text.Replace("24/28/32/36/40＋35%","28/33/38/43/48＋40%")
                    .Replace("70/100/130/160/190＋80%","80/115/150/185/220＋90%")
                    .Replace("15/20/25/30/35＋15%","18/23/28/33/38＋16%")
                    .Replace("80/85/90/95/100%攻击力＋65%","85/90/95/100/105%攻击力＋73%")
                    .Replace("200/350/500＋125%","230/400/570＋140%")
                    .Replace("20/40/60/80/100＋75/85/95/105/115%攻击力＋35%","23/46/69/92/115＋80/90/100/110/120%攻击力＋40%");
            return text;
        }

        static Color BuffAccent(string key)=>key=="red"?BattleRed:key=="blue"?new Color32(108,202,255,255):DockMint;

        void DrawBuffTooltip(Rect bounds,Rect tile,StatusBuff buff,ContentEntry hero,bool recalling)
        {
            string title,body;
            if(buff.key=="skill")
            {
                int i=buff.slot;
                if(hero==null || i<0 || i>=SkillLibrary.MaxSkills)return;
                title=ProfileSkillName(i<(hero.skills?.Length??0)?hero.skills[i]:null,i);
                body=i<(hero.skillDescriptions?.Length??0)?SkillDescription123(hero,i):null;
                if(string.IsNullOrWhiteSpace(body))body="来源  "+hero.name+" · "+title;
                else body=ContentEntry.Currency(body);
            }
            else if(BuffInfo.TryGetValue(buff.key,out var info))
            {
                title=info.name;
                body=info.detail.Replace("{v}",buff.value.ToString("0.#"));
                if(OperatorRulesP0 && buff.key=="bossSami")body="施加的常规控制时间增加 15%，受到的常规控制时间缩短 20%。";
                if(OperatorRulesP0 && buff.key=="tenacity23")body="受到的常规控制时间缩短 20%，不影响击飞、强制位移或施法自锁。";
            }
            else return;
            if(!string.IsNullOrEmpty(buff.item))
            {
                string label=shopCatalog.Find(buff.item)?.entry.name;
                if(!string.IsNullOrEmpty(label))body="来源  "+label+"\n"+body;
            }
            else if(!string.IsNullOrEmpty(buff.spell))
            {
                int id=System.Array.IndexOf(summonerIds,buff.spell);
                if(id>=0)body="来源  "+SupportNames[id]+"\n"+body;
            }
            else if(!string.IsNullOrEmpty(buff.sourceHero) && buff.key!="skill")
            {
                var origin=BattleHero(buff.sourceHero);
                if(origin!=null && buff.slot>=0 && buff.slot<(origin.skills?.Length??0))
                    body="来源  "+origin.name+" · "+ProfileSkillName(origin.skills[buff.slot],buff.slot)+"\n"+body;
            }
            if(buff.stacks>0)title+="  ×"+buff.stacks;
            bool transferable=buff.key=="red"||buff.key=="blue";
            string remaining=buff.t>0?$"剩余 {Mathf.Ceil(buff.t*10)/10:0.0} 秒":"常驻";
            float width=body.Length>168?360:body.Length>80?322:265;
            dockTip.text=body;
            float h=Mathf.Ceil(buffBody.CalcHeight(dockTip,width-22));
            float right=Mathf.Min(Screen.width/InterfaceScale-6,bounds.x+DockWidth-12);
            var panel=new Rect(Mathf.Min(tile.x,right-width),0,width,h+36+(transferable?19:0));
            panel.y=bounds.y-panel.height-4-(recalling?36:0);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            // Reuse the space reserved for the FPS, reinforcement and practice widgets.
            var reserved=battlefield!=null?battlefield.FrameReadout:default;
            if(reserved.width>0 && panel.Overlaps(reserved))
                panel.x=Mathf.Min(reserved.xMax+6,right-width);
#endif
            var accent=StatusColor(buff);
            Glass(panel,BattlePaper,5);
            Glass(panel,accent,5,1);
            float x=panel.x+11,y=panel.y+4;
            BattleLabel(new Rect(x,y,width-102,18),title,dockName,accent);
            BattleLabel(new Rect(panel.xMax-99,y,88,18),remaining,buffRemaining,BattleWhite);
            Glass(new Rect(x,y+20,width-22,1),DockLine,0);
            BattleLabel(new Rect(x,y+25,width-22,h),body,buffBody,Color.white);
            if(transferable)BattleLabel(new Rect(x,y+27+h,width-22,15),"击杀携带者可继承此增益，刷新至 90 秒。",buffBody,BattleGold);
        }
    }
}
