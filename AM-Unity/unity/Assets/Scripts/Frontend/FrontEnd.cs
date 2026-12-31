using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AshRules;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        RuleCatalog frontRules;
        [NonSerialized] byte[] matchSettings;
        MatchCatalog frontCatalog;
        EquipmentRecipes recipes;
        MatchCatalog BattleCatalog => localMatch?.Catalog ?? frontCatalog;
        Texture2D deploymentCity;
        float loadFraction;
        string loadStage, loadFailure;
        bool frontReady, frontTransition, initialSelection = true;

        IEnumerator LoadFrontEnd()
        {
            RestoreTerminal();
            LoadIdentity();
            options.record=PlayerPrefs.GetInt(HallPref("record"),0)!=0;
            loadFailure = null;
            loadStage = "正在连接战术终端";
            loadFraction = 0;
            var art = Resources.LoadAsync<Texture2D>("FrontEnd/DeploymentCity");
            yield return art;
            deploymentCity = (Texture2D)art.asset;
            loadFraction = .2f;
            loadStage = "正在读取作战配置";
            var config = Resources.LoadAsync<TextAsset>("Match/Config");
            yield return config;
            if (config.asset == null) { loadFailure = "未找到对局配置 Match/Config"; yield break; }

            loadFraction = .48f;
            loadStage = "正在编制干员与地图目录";
            string json = ((TextAsset)config.asset).text;
            var bindings = Resources.Load<TextAsset>("FrontEnd/Roster");
            string rosterJson = bindings != null ? bindings.text : "{}";
            bool unlocked = CanPickTheresis;
            bool dukeUnlocked = CanPickDuke;
#if UNITY_EDITOR_WIN
            // Queue the default arena while the roster is loading. A menu visit
            // must not instantiate the arena, start the VM or wait for this task.
            if (!Application.isBatchMode)
            {
                Resources.LoadAsync<GameObject>("Battlefields/sanctuary-forest-185");
                Resources.LoadAsync<GameObject>("Relief/Tideworks");
            }
#endif
            var read = Task.Run(() => {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
                var rules = RuleCatalog.ParseForMatch(json, out var settings);
#else
                var rules = RuleCatalog.Parse(json);
                byte[] settings = null;
#endif
                return (rules, ProjectCatalog(rules, unlocked, JObject.Parse(rosterJson), dukeUnlocked), settings, new EquipmentRecipes(rules));
            });
#if UNITY_STANDALONE_WIN
            // Overlap the small, common PC icons with catalog parsing and
            // the existing terminal transition. Never wait here for a match.
            QueuePrtsSpells(null);
            EmoteArt.Warm(null);
#endif
            while (!read.IsCompleted) yield return null;
            if (read.IsFaulted) { loadFailure = read.Exception.GetBaseException().Message; yield break; }
            (frontRules, frontCatalog, matchSettings, recipes) = read.Result;

            loadStage = "部署资源准备完毕";
            loadFraction = 1;
            yield return new WaitForSecondsRealtime(.30f);
            frontReady = true;
        }

        static MatchCatalog ProjectCatalog(RuleCatalog rules, bool unlocked, JObject display, bool dukeUnlocked=false)
        {
            var selectable = new HashSet<string>(rules.DefaultHeroIds);
            if (unlocked && rules.TrialUnlockedHeroIds.Contains("theresis")) selectable.Add("theresis");
            if (dukeUnlocked && rules.TrialUnlockedHeroIds.Contains("duke234")) selectable.Add("duke234");
            var cards = (display["heroes"] as JArray ?? new JArray()).ToDictionary(h => (string)h["id"]);
            var heroIds = (display["heroes"] as JArray ?? new JArray()).Select(h => (string)h["id"])
                .Intersect(rules.HeroIds).Union(rules.HeroIds);
            var mapIds = (display["maps"] as JArray ?? new JArray()).Values<string>()
                .Intersect(rules.MapIds).Union(rules.MapIds);
            var items = rules.ShopItemIds.Select(id => {
                var item = rules.GetItem(id);
                return new ContentEntry { id = id, name = (string)item["name"], cost = (int?)item["cost"] ?? 0,
                    category = (string)item["category"], group = (string)item["group"], desc = ContentEntry.Currency((string)item["desc"]),
                    unique = (bool?)item["unique"] ?? false, active = (string)item["effects160"]?["active"] };
            }).ToArray();
            var names = items.ToDictionary(i => i.id, i => i.name);
            var catalog = new MatchCatalog {
                items = items,
                maps = mapIds.Select(id => {
                    var map = rules.GetMap(id)["map"];
                    return new ContentEntry { id = id, name = (string)map["name"], teamSize = (int)map["teamSize"] };
                }).ToArray(),
                heroes = heroIds.Select(id => {
                    var h = rules.GetHero(id);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                    // UNITY-FEEDBACK-257E/E-A. GetHero returns a copy, never mutate the shared catalog.
                    if (!(h["recommendedBuild149m"] is JArray preset257E) || preset257E.Count==0)
                    {
                        string peer257E=null;
                        switch(id)
                        {
                            case "jian": peer257E="chen"; break;
                            case "talulah": peer257E="surtr"; break;
                            case "kaltsit": peer257E="mon3tr"; break;
                            case "qiubai": peer257E="chen"; break;
                            case "hellagur": peer257E="chen"; break;
                            case "chongyue": peer257E="chen"; break;
                            case "crownslayer": peer257E="mlynar"; break;
                        }
                        if (peer257E!=null && rules.HeroIds.Contains(peer257E) &&
                            rules.GetHero(peer257E)["recommendedBuild149m"] is JArray plan257E &&
                            plan257E.Count==6 && plan257E.Values<string>().All(it=>it!=null && names.ContainsKey(it)))
                            h["recommendedBuild149m"]=plan257E.DeepClone();
                    }
#endif
                    string role = cards.TryGetValue(id, out var card) ? (string)card["role"] : null;
                    var entry258 = new ContentEntry { id = id, name = (string)h["name"], role = role ?? (string)h["role"],
                        unavailable = !selectable.Contains(id), art=id, search=(string)card?["search"]??id, isNew=(bool?)card?["isNew"]??false,
                        skills = h["skills"].Select(s => (string)s["name"]).ToArray(),
                        aim = h["skills"].Select(NetworkProjection.Aim).ToArray(),
                        skillDescriptions = h["skills"].Select(s => ContentEntry.Currency((string)s["desc"]) ?? "").ToArray(),
                        fourthDescription = (string)h["extraSkill202"]?["desc"],
                        talents = (h["talents"] as JArray ?? new JArray()).Select(t => (string)t["name"] + "　" + ContentEntry.Currency((string)t["desc"])).ToArray(),
                        build = ((h["recommendedBuild149m"] ?? (id=="theresis"?rules.GetHero("chen")["recommendedBuild149m"]:null)) as JArray
                            ?? new JArray()).Values<string>().ToArray(),
                        recommended = (h["recommendedBuild149m"] as JArray ?? new JArray()).Values<string>()
                            .Select(item => names.TryGetValue(item, out var name) ? name : item).ToArray() };
                    if(FourthSkill.Has(id) && entry258.skills.Length==3)
                    {
                        entry258.skills=entry258.skills.Append((string)h["extraSkill202"]?["name"]??"第四技能").ToArray();
                        entry258.skillDescriptions=entry258.skillDescriptions.Append(entry258.fourthDescription??"").ToArray();
                    }
                    if(id=="patriot"){entry258.isNew=true;entry258.search="爱国者 aiguozhe agz patriot 领袖 重装";entry258.role="重装";entry258.unavailable=false;}
                return entry258;
                }).ToArray()
            };
            catalog.cards=catalog.heroes;
            return catalog;
        }

        ContentEntry RosterHero(string key)
        {
            if(frontCatalog?.cards!=null)foreach(var item in frontCatalog.cards)if(item.id==key)return item;
            return BattleCatalog==null?null:BattleHero(key);
        }

        bool EnsureLocalEngine()
        {
            if (localMatch == null) OpenLocal();
            return localMatch != null;
        }

        void LaunchRulesPreview()
        {
            StartCoroutine(EnterRulesFromMenu());
        }

        IEnumerator EnterRulesFromMenu()
        {
            if (frontTransition) yield break;
            frontTransition = true;
            loadStage = "正在部署陈与训练场";
            loadFraction = 0;
            yield return null;
            yield return null;
            CloseLocal();
            OpenRulesTraining();
            frontTransition = false;
        }

        void DrawFrontEnd(float width, float height)
        {
            if(frontTransition && frontCatalog!=null && options!=null && options.summons?.Length>=2)
            { DrawMatchLoading(width,height);return; }
            if (!frontReady || frontTransition) { DrawTerminal(width, height); return; }
            if (!terminalEntered) { DrawTerminal(width, height); return; }
            if (NeedsControlSetup || ControlsOpen) { DrawControlSetup(width, height); return; }
            if (initialSelection)
            {
                initialSelection = false;
                options.hero = "ulpian";
                options.map = "sanctuary-forest-185";
                options.summons = new[] { "flash", "ignite" };
                LoadSelection();
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(ShowBalanceBulletin258(width,height))return;
#endif
            GUI.enabled = !busy;
            DrawSelection(width, height);
            GUI.enabled = true;
        }

#if UNITY_EDITOR
        public void DrawEditorLaunchPreview(float width, float height)
        {
            if (deploymentCity == null) deploymentCity = Resources.Load<Texture2D>("FrontEnd/DeploymentCity");
            DrawTerminal(width, height, true);
        }
#endif

    }
}
