#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using AshRules;
using UnityEngine;

namespace AshLan
{
    public static class EquipmentRecipesSmoke
    {
        static void Require(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("Shop recipe: "+reason);
        }

        public static void Verify()
        {
            var rules=RuleCatalog.Parse(Resources.Load<TextAsset>("Match/Config").text);
            var data=new EquipmentRecipes(rules);
            var catalog=new ShopCatalog();
            var entries=rules.ShopItemIds.Select(id=>{
                var item=data.Find(id);
                return new ContentEntry{id=id,name=item.name,cost=item.cost,category=item.category,
                    desc=item.description,active=(string)rules.GetItem(id)["effects160"]?["active"]};
            }).ToArray();
            catalog.Ensure(entries);
            catalog.BindRecipes(data);
            var all=new HashSet<string>();
            for(int i=2;i<ShopCatalog.Categories.Length;i++)
            {
                catalog.Filter(i,null);
                catalog.Search("");
                Require(catalog.matches.Count>0,"empty "+ShopCatalog.Categories[i]);
                foreach(var item in catalog.matches)Require(all.Add(item.entry.id),"duplicate category");
            }
            Require(all.SetEquals(rules.ShopItemIds),"missing items");
            catalog.Filter(0,null);
            for(int i=1;i<EquipmentRecipes.Stats.Length;i++)
            {
                catalog.SetStat(i);
                catalog.Search("");
                Require(catalog.matches.Count>0,"empty "+EquipmentRecipes.Stats[i]);
            }
            catalog.Filter(2,null);
            catalog.SetStat(2);
            catalog.Refine(3,false,1);
            catalog.Search("");
            var expected=entries.Where(e=>e.category=="攻击" && data.Find(e.id).tier=="成装" &&
                (double?)rules.GetItem(e.id)["asPct"]>0).Select(e=>e.id);
            Require(new HashSet<string>(expected).SetEquals(catalog.matches.Select(e=>e.entry.id)),"attack speed filter");
            for(int i=1;i<catalog.matches.Count;i++)
                Require(catalog.matches[i-1].entry.cost<=catalog.matches[i].entry.cost,"price sort");
            catalog.SetStat(0);
            catalog.Filter(0,null);
            catalog.Refine(0,true,0);
            catalog.Search("");
            Require(catalog.matches.Count==entries.Count(e=>!string.IsNullOrEmpty(e.active)),"active filter");
            var prices=new EquipmentCatalog(rules);
            int maxLeaves=0;
            foreach(var id in all)
            {
                var entry=data.Find(id);
                var tree=new EquipmentRecipes.Branch(entry,null);
                maxLeaves=Math.Max(maxLeaves,tree.leaves);
                Require(tree.children.Count==entry.parts.Count,"missing parts "+id);
                foreach(var part in entry.parts)
                    Require(part.upgrades.Count(target=>target==entry)==1,"reverse link "+id);
                var held=entry.parts.Select(p=>p.id).Take(6).ToArray();
                var quote=prices.Quote(held,id);
                var credits=new List<string>();
                void Collect(EquipmentRecipes.Branch b)
                {
                    if(b.credited)credits.Add(b.item.id);
                    foreach(var child in b.children)Collect(child);
                }
                Collect(new EquipmentRecipes.Branch(entry,quote));
                Require(credits.SequenceEqual(quote.Used),"credit mismatch "+id);
            }
            var target=data.Find("arena_6333");
            var partial=prices.Quote(new[]{"arena_1029"},target.id);
            var root=new EquipmentRecipes.Branch(target,partial);
            Require(root.levels==3 && root.leaves==7 && partial.Cost==3000,"nested quote");
            Require(root.children[0].children.Count(n=>n.credited)==1,"single copy credited twice");
            var complete=prices.Quote(new[]{"arena_2019","arena_1029"},target.id);
            root=new EquipmentRecipes.Branch(target,complete);
            Require(root.children[0].credited && root.children[0].children.All(c=>c.covered && !c.credited),
                "covered components double counted");
            catalog.IndexHeld30(rules);
            Require(!catalog.CanOffer(data.Find("arena_3867")) && data.Find("arena_3869").parts[0].hidden,
                "support quest visibility");
            catalog.EnsureTraining(entries);
            Require(!catalog.CanOffer(data.Find("arena_1056")) && catalog.CanOffer(data.Find("arena_3114")),
                "training restrictions");
            Debug.Log($"SHOP_TREE_PASS {all.Count} items, {EquipmentRecipes.Stats.Length-1} stats, {maxLeaves} leaves");
        }
    }
}
#endif
