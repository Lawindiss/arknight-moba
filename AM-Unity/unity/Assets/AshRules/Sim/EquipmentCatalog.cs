using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace AshRules
{
    /// <summary>
    /// Fractional income is retained between ticks. Only whole coins can be
    /// spent. The five-second passive notification is separate from the credit.
    /// </summary>
    public sealed class GoldAccount
    {
        public int Balance { get; private set; }
        public double Carry { get; private set; }
        public int PendingIncome { get; private set; }
        double lastIncome;

        public GoldAccount(int initial)
        {
            if (initial < 0) throw new ArgumentOutOfRangeException(nameof(initial));
            Balance = initial;
        }

        public int Credit(double amount, bool passive = false)
        {
            if (double.IsInfinity(amount) || double.IsNaN(amount)) throw new ArgumentOutOfRangeException(nameof(amount));
            double total = Carry + Math.Max(0, amount);
            int whole = checked((int)Math.Floor(total + 1e-8));
            int balance = checked(Balance + whole);
            if (passive) PendingIncome = checked(PendingIncome + whole);
            Balance = balance;
            Carry = total - whole;
            return whole;
        }

        public bool Spend(int price)
        {
            if (price < 0 || price > Balance) return false;
            Balance -= price;
            return true;
        }

        public int CollectNotice(double time)
        {
            if (PendingIncome == 0 || time - lastIncome < 5) return 0;
            int amount = PendingIncome;
            PendingIncome = 0;
            lastIncome = time;
            return amount;
        }
    }

    /// <summary>A pure quote. Components are consumed only on a successful purchase.</summary>
    public sealed class EquipmentQuote
    {
        public int Cost { get; }
        public IReadOnlyList<string> Used { get; }
        public IReadOnlyList<string> Rest { get; }
        public bool Conflict { get; }
        public bool Full => Rest.Count >= 6;

        internal EquipmentQuote(int cost, List<string> used, List<string> rest, bool conflict)
        {
            Cost = cost;
            Used = used.AsReadOnly();
            Rest = rest.AsReadOnly();
            Conflict = conflict;
        }
    }

    /// <summary>Shared immutable copy of the item's quote and stat data.</summary>
    public sealed class EquipmentCatalog
    {
        readonly Dictionary<string, JObject> items = new Dictionary<string, JObject>(StringComparer.Ordinal);

        public EquipmentCatalog(RuleCatalog catalog)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            foreach (JObject item in catalog.GetSection("items")) items.Add((string)item["id"], item);
        }

        internal JObject Find(string id) => id != null && items.TryGetValue(id, out var item) ? item : null;

        public EquipmentQuote Quote(IReadOnlyList<string> owned, string id)
        {
            if (owned == null) throw new ArgumentNullException(nameof(owned));
            var item = Find(id);
            if (item == null) return null;
            var rest = new List<string>(owned);
            var used = new List<string>();
            int due = (int)item["cost"];
            // Match.quote159g consumes each recipe branch in order. A completed
            // component is worth its full price and keeps its own children.
            var ancestors = new HashSet<string>(StringComparer.Ordinal) { id };
            void Take(string part)
            {
                if (rest.Remove(part))
                {
                    used.Add(part);
                    due -= (int)items[part]["cost"];
                    return;
                }
                if (!ancestors.Add(part)) return;
                var children = Find(part)?["recipe"];
                if (children != null) foreach (string child in children) Take(child);
                ancestors.Remove(part);
            }
            if (item["recipe"] != null) foreach (string part in item["recipe"]) Take(part);
            string group = (string)item["group"];
            bool conflict = (bool?)item["unique"] == true && rest.Contains(id) ||
                !string.IsNullOrEmpty(group) && rest.Exists(other => (string)Find(other)?["group"] == group);
            return new EquipmentQuote(Math.Max(0, due), used, rest, conflict);
        }
    }

    /// <summary>
    /// Six normal inventory slots and a wallet. The caller supplies the map's
    /// fountain check and the hero's life state. No actor is moved by a trade.
    /// </summary>
    public sealed class EquipmentInventory
    {
        readonly EquipmentCatalog catalog;
        readonly List<string> owned = new List<string>(6);
        public IReadOnlyList<string> Items { get; }
        public GoldAccount Wallet { get; }

        public EquipmentInventory(EquipmentCatalog catalog, GoldAccount wallet)
        {
            this.catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            Items = owned.AsReadOnly();
        }

        public bool Buy(string id, bool alive, bool inFountain, bool hasSmite)
        {
            if (alive && !inFountain) return false;
            var item = catalog.Find(id);
            if (item == null || (bool?)item["hidden160"] == true || (bool?)item["needsSmite"] == true && !hasSmite ||
                (bool?)item["quest160"] == true && !owned.Contains("arena_3867")) return false;
            var quote = catalog.Quote(owned, id);
            if (quote.Conflict || quote.Full || !Wallet.Spend(quote.Cost)) return false;
            owned.Clear();
            owned.AddRange(quote.Rest);
            owned.Add(id);
            return true;
        }

        public bool Sell(string id, bool alive, bool inFountain, out int refund)
        {
            refund = 0;
            if (alive && !inFountain) return false;
            int index = owned.IndexOf(id);
            if (index < 0) return false;
            refund = Wallet.Credit((int)catalog.Find(id)["cost"] * 7 / 10);
            owned.RemoveAt(index);
            return true;
        }
    }
}
