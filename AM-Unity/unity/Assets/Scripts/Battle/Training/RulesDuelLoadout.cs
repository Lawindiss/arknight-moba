using System;
using System.Collections.Generic;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        readonly string[] duelBlueSpells = { "flash", "heal" };
        readonly string[] duelRedSpells = { "flash", "heal" };
        static readonly AimShape FlashGuide = new AimShape { shape = "line", range = 9 };
        bool duelStore, sellDuelItem;
        string duelItem;
        int duelAimedSlot = -1;
        bool DuelAiming => previewAim || duelAimedSlot >= 0;
        EquipmentCatalog duelShopCatalog;
        readonly Dictionary<string, (string name, string info, int cost, int sell)> duelStock =
            new Dictionary<string, (string, string, int, int)>();
        const int DuelPageSize = 16;
        int duelPage;
        string[] duelGoods, quotedItems;
        readonly Dictionary<string,EquipmentQuote> duelQuotes = new Dictionary<string,EquipmentQuote>();

        void ClearDuelControls()
        {
            ResetCursorAttack();
            ResetTouchAttack();
            lastTouchShot = float.NegativeInfinity;
            if (TouchInterface) mobileTouches.Reset(Input.touchCount > 0);
            previewMode = PreviewAim.None;
            duelAimedSlot = -1;
            duelStore = sellDuelItem = false;
            duelItem = null;
        }

        static string SpellName(string id)
        {
            switch (id)
            {
                case "flash": return "闪现";
                case "heal": return "治疗";
                case "ghost": return "疾跑";
                case "barrier": return "屏障";
                case "ignite": return "点燃";
                case "exhaust": return "虚弱";
                default: return "不可用";
            }
        }

        static void CycleDuelSpell(string[] pair, int slot)
        {
            pair[slot] = DuelPractice.NextSpell(pair[slot], pair[1 - slot]);
        }

        void DrawDuelSpells(float x, float y, float width)
        {
            float w = (width - 12) / 4;
            for (int i = 0; i < 4; i++)
            {
                var pair = i < 2 ? duelBlueSpells : duelRedSpells;
                int slot = i % 2;
                var r = new Rect(x + (w + 4) * i, y, w, 30);
                if (BattleButton(r, $"{(i < 2 ? "蓝" : "红")} {slot + 1} · {SpellName(pair[slot])}  ›"))
                    CycleDuelSpell(pair, slot);
                DeployFill(new Rect(r.x, r.yMax - 2, w, 2), i < 2 ? BattleBlue : BattleRed);
            }
        }

        void DuelSummon(int slot)
        {
            var gear = rulesDuel.Loadout;
            if (gear == null || !rulesDuel.Self.Alive || slot < 0 || slot >= 2) return;
            if (gear.SummonCooldowns[slot] > 0) { notice = "技能冷却中"; return; }
            string spell = gear.Summons[slot];
            if (spell == "flash")
            {
                previewMode = PreviewAim.None;
                duelAimedSlot = duelAimedSlot == slot ? -1 : slot;
                notice = "";
                return;
            }
            if ((spell == "ignite" || !rulesDuel.HasLanes && spell == "exhaust") && rulesDuel.Enemy?.Alive != true)
            { notice = "视野内没有可攻击的敌人"; return; }
            DuelOrder(new BattleOrder { type = "summon", i = slot });
        }

        Rect DuelHotbar(Rect area)
        {
            if (DuelSkills != null)
            {
                float left = Mathf.Max(TouchInterface?6:DuelMini(area).xMax + 6, area.xMax - 604);
                return new Rect(left, area.yMax - 70, area.xMax - left - 6, 64);
            }
            float x = Mathf.Max(TouchInterface?6:DuelMini(area).xMax + 6, area.xMax - 544);
            return new Rect(x, area.yMax - 48, area.xMax - x - 6, 42);
        }

        void DrawDuelHotbar(Rect area)
        {
            var gear = rulesDuel.Loadout;
            if (gear == null) return;
            var r = DuelHotbar(area);
            if (DuelSkills != null) { DrawDuelSkills(r); return; }
            DeployFill(r, BattlePaper);
            float w = Mathf.Min(116, (r.width - 14) / 3);
            if (BattleButton(new Rect(r.x + 4, r.y + 4, w, 34), (TouchInterface ? "商店 · " : "商店 B · ") + gear.Gold)) ToggleDuelStore();
            for (int i = 0; i < 2; i++)
            {
                double cd = gear.SummonCooldowns[i];
                string suffix = cd > 0 ? $" {Math.Ceiling(cd):0}s" : "";
                string label = $"{i + 1} · {SpellName(gear.Summons[i])}{suffix}";
                var cell = new Rect(r.x + 4 + (w + 4) * (i + 1), r.y + 4, w, 34);
                if (BattleButton(cell, label, duelAimedSlot == i)) DuelSummon(i);
            }
            float left = r.x + 3 * (w + 4) + 4;
            if (r.xMax - left <= 64) return;
            string status = gear.Shield > 0 ? $"屏障 {gear.Shield:0} · {gear.ShieldTime:0.0}s" :
                gear.SlowTime > 0 ? $"减速 {gear.SlowTime:0.0}s" :
                gear.GhostTime > 0 ? $"疾跑 {gear.GhostTime:0.0}s" :
                $"装备 {gear.Items.Length}/6  {(rulesDuel.State.Private.CanShop ? "可交易" : "离开泉水")}";
            BattleLabel(new Rect(left, r.y, r.xMax - left, 42), status, battleKey, BattleGold);
        }

        void ToggleDuelStore()
        {
            if (rulesDuel.Loadout == null) return;
            if (duelStore) { ClearDuelControls(); notice = ""; return; }
            if (duelGoods == null)
            {
                duelGoods = DuelPractice.CopyItems();
                foreach (var id in duelGoods)
                {
                    var item = frontRules.GetItem(id);
                    string text = ((string)item["desc"] ?? "").Replace("作为属性或合成组件使用。", "");
                    int cost = (int)item["cost"];
                    duelStock.Add(id, ((string)item["name"], text, cost, cost * 7 / 10));
                }
                Array.Sort(duelGoods,(a,b) => duelStock[a].cost != duelStock[b].cost ?
                    duelStock[a].cost.CompareTo(duelStock[b].cost) : string.CompareOrdinal(a,b));
            }
            if (movement.Read(Vector2.zero, Time.unscaledTime, rulesDuel.HasAuthority, true))
                rulesDuel.Submit(new BattleOrder { type = "move" });
            ClearDuelControls();
            duelStore = true;
            SelectDuelPage(0);
        }

        int DuelPageCount => (duelGoods.Length + DuelPageSize - 1) / DuelPageSize;

        void SelectDuelPage(int page)
        {
            duelPage = Mathf.Clamp(page,0,DuelPageCount-1);
            duelItem = duelGoods[duelPage * DuelPageSize];
            sellDuelItem = false;
            notice = "";
        }

        EquipmentQuote DuelQuote(string id) => TrainingQuote(id, rulesDuel.Loadout.Items);

        EquipmentQuote TrainingQuote(string id, string[] owned)
        {
            // Snapshots replace their arrays every tick. Refresh only on a
            // real inventory change, including duplicates and order.
            if (duelShopCatalog == null) duelShopCatalog = new EquipmentCatalog(frontRules);
            owned = owned ?? Array.Empty<string>();
            bool changed = quotedItems == null || owned.Length != quotedItems.Length;
            for (int i=0; !changed && i<owned.Length; i++) changed = owned[i] != quotedItems[i];
            if (changed)
            {
                quotedItems = (string[])owned.Clone();
                duelQuotes.Clear();
            }
            if (!duelQuotes.TryGetValue(id,out var quote))
                duelQuotes[id] = quote = duelShopCatalog.Quote(owned,id);
            return quote;
        }

        string TradeProblem()
        {
            var gear = rulesDuel.Loadout;
            if (gear == null || !DuelPractice.Item(duelItem)) return "请选择可用装备";
            if (!rulesDuel.State.Private.CanShop) return "需回到泉水或等待阵亡后交易";
            if (sellDuelItem) return Array.IndexOf(gear.Items, duelItem) < 0 ? "已出售" : null;
            var quote = DuelQuote(duelItem);
            if (quote.Conflict) return "已拥有同组装备";
            if (quote.Full) return "背包已满";
            if (quote.Cost > gear.Gold) return $"还需 {quote.Cost - gear.Gold} 金";
            return null;
        }

        bool DuelTrade()
        {
            if (!duelStore) return false;
            var problem = TradeProblem();
            if (problem != null) { notice = problem; return false; }
            bool ok = DuelOrder(new BattleOrder { type = sellDuelItem ? "sell" : "buy", id = duelItem });
            if (ok) notice = rulesDuel.HasAuthority ? (sellDuelItem ? "已出售" : "已购入") : "等待房主确认";
            return ok;
        }

        bool DuelShopCell(Rect cell, string id, bool selling)
        {
            bool pressed = GUI.Button(cell, GUIContent.none, GUIStyle.none);
            if (Event.current.type != EventType.Repaint) return pressed;
            bool selected = sellDuelItem == selling && id == duelItem;
            DeployFill(cell,selected ? BattleBlue : cell.Contains(Event.current.mousePosition) ? BattleHover : BattleBand);
            float size = Mathf.Min(selling ? 26 : 34,cell.height-6);
            float start = cell.x + size + 10, right = cell.xMax - 4;
            var icon = media.VisibleIcon(id);
            if (icon != null)
                GUI.DrawTexture(new Rect(cell.x+5,cell.center.y-size/2,size,size),icon,ScaleMode.ScaleToFit);
            var color = selected ? BattlePaper : BattleWhite;
            var name = duelStock[id].name;
            if (selling)
            {
                BattleLabel(new Rect(start,cell.y,right-start,cell.height),name,duelGearName,color);
                return pressed;
            }
            var quote = DuelQuote(id);
            string suffix = quote.Conflict ? "同组已装备" : quote.Full ? "背包已满" :
                quote.Used.Count > 0 ? "已抵扣" : "";
            float half = cell.height / 2;
            BattleLabel(new Rect(start,cell.y+1,right-start,half),name,battleSmall,color);
            var priceColor = selected ? BattlePaper : quote.Cost > rulesDuel.Loadout.Gold ? BattleDim : BattleGold;
            BattleLabel(new Rect(start,cell.y+half-1,right-start,half),$"{quote.Cost} 金   {suffix}",battleSmall,priceColor);
            return pressed;
        }

        GUIStyle duelGearName;
        void DrawDuelStore(float width, float height)
        {
            var gear = rulesDuel.Loadout;
            if (gear == null) { ClearDuelControls(); return; }
            if (duelGearName == null) duelGearName = DeployStyle(11, Color.white);
            DeployFill(new Rect(0,0,width,height),BattlePaper);
            float w = Mathf.Min(850,width-20), x = (width-w)/2;
            float h = Mathf.Clamp((height-218)/4,32,54);
            float y = Mathf.Max(1,(height-210-4*h)/2);
            string side = rulesDuel.Team == "A" ? "蓝方 · 陈" : "红方 · 艾雅法拉";
            BattleLabel(new Rect(x,y,w-343,34),$"{side}    /    训练商店    ·    {gear.Gold} 金",battleText,BattleGold);
            float nav = x + w - 336;
            if (DuelPageCount > 1)
            {
                if (BattleButton(new Rect(nav,y,69,34),"上一页")) SelectDuelPage((duelPage+DuelPageCount-1)%DuelPageCount);
                BattleLabel(new Rect(nav+69,y,70,34),$"{duelPage+1} / {DuelPageCount}",battleCenter,BattleWhite);
                if (BattleButton(new Rect(nav+139,y,69,34),"下一页")) SelectDuelPage((duelPage+1)%DuelPageCount);
            }
            if (BattleButton(new Rect(nav+220,y,116,34),TouchInterface ? "关闭商店" : "关闭 B / Esc"))
            { ToggleDuelStore(); return; }
            y += 35;
            BattleLabel(new Rect(x,y,w,23),$"共 {duelGoods.Length} 件，按原价排列。标价已扣除背包组件。购物时对局继续。",battleSmall,BattleDim);
            y += 26;
            float column = (w-12)/4;
            int first = duelPage * DuelPageSize;
            for (int i=0; i<DuelPageSize && first+i<duelGoods.Length; i++)
            {
                string id = duelGoods[first+i];
                var cell = new Rect(x+(i%4)*(column+4),y+(i/4)*h,column,h-4);
                if (DuelShopCell(cell,id,false)) { duelItem = id; sellDuelItem = false; notice = ""; }
            }
            y += 4*h;
            BattleLabel(new Rect(x,y,w,23),$"背包 {gear.Items.Length}/6    ·    选择已装备的物品可按七成价格出售",battleSmall,BattleDim);
            y += 25;
            float slotWidth = (w-20)/6;
            for (int i=0; i<6; i++)
            {
                var cell = new Rect(x+i*(slotWidth+4),y,slotWidth,40);
                if (i >= gear.Items.Length) { DeployFill(cell,BattleBand); continue; }
                string id = gear.Items[i];
                if (DuelShopCell(cell,id,true)) { duelItem = id; sellDuelItem = true; notice = ""; }
            }
            y += 44;
            var item = duelStock[duelItem];
            var selected = DuelQuote(duelItem);
            int price = sellDuelItem ? item.sell : selected.Cost;
            string problem = TradeProblem();
            string feedback = !string.IsNullOrEmpty(notice) ? notice : problem ?? "可以交易";
            if (problem != null && feedback != problem) feedback += "    ·    " + problem;
            string components = "";
            if (!sellDuelItem && selected.Used.Count > 0)
            {
                var names = new string[selected.Used.Count];
                for (int i=0;i<names.Length;i++) names[i] = duelStock[selected.Used[i]].name;
                components = $"合成消耗 {string.Join("、",names)}    ·    抵扣 {item.cost-price} 金";
            }
            BattleLabel(new Rect(x,y,w-156,27),item.name+"    "+item.info,battleSmall,BattleWhite);
            BattleLabel(new Rect(x,y+26,w-156,22),components,battleSmall,DockMint);
            BattleLabel(new Rect(x,y+48,w-156,24),feedback,battleSmall,problem == null ? BattleBlue : BattleGold);
            if (BattleButton(new Rect(x+w-148,y+12,148,46),$"{(sellDuelItem ? "出售" : "购买")}  {price} 金",problem == null))
                DuelTrade();
        }
    }
}
