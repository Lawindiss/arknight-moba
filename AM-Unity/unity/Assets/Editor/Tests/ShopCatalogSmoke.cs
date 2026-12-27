using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using AshLan;
using UnityEngine;

public static class ShopCatalogSmoke
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;

    static void Require(bool value,string message)
    {
        if(!value)throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        var game=new GameObject("Shop exercise");
        game.SetActive(false);
        using(var match=new EmbeddedMatch())
        try
        {
            match.Begin(new MatchOptions {map="sanctuary-forest-185",hero="chen"});
            var entries=match.Catalog.items;
            Require(entries.Length>150 && entries.All(e=>!string.IsNullOrEmpty(e.name)),"Empty catalog or item names");
            var client=game.AddComponent<LanClient>();
            var clientType=typeof(LanClient);
            clientType.GetField("localMatch",Hidden).SetValue(client,match);
            var catalog=clientType.GetField("shopCatalog",Hidden).GetValue(client);
            var type=catalog.GetType();
            type.GetMethod("Ensure",Hidden).Invoke(catalog,new object[]{entries});
            var matches=(IList)type.GetField("matches",Hidden).GetValue(catalog);
            bool Search(string s)=>(bool)type.GetMethod("Search",Hidden).Invoke(catalog,new object[]{s});
            object Find(string id)=>type.GetMethod("Find",Hidden).Invoke(catalog,new object[]{id});
            string Mode(string id)
            {
                var item=Find(id);
                return item.GetType().GetField("use",Hidden).GetValue(item).ToString();
            }
            Require(Search("") && matches.Count==entries.Length,"Catalog order not available on open");
            Require(Search("  ARENA_1001  ") && matches.Count==1 && matches[0]==Find("arena_1001"),"Case-insensitive ID search");
            Require(!Search("  ARENA_1001  "),"Unchanged search was rebuilt");
            var exact=entries.First(e=>e.id=="arena_1001").name;
            Search(exact);
            Require(matches.Contains(Find("arena_1001")),"Chinese-name search");
            Search("!missing!");Require(matches.Count==0,"Empty results");
            Require(Mode("arena_1001")=="Passive" && Mode("arena_2003")=="Instant" &&
                Mode("arena_3109")=="Unit" && Mode("arena_3152")=="Ground","Active classes");
            foreach(var entry in entries)
                Require((Mode(entry.id)=="Passive")==string.IsNullOrEmpty(entry.active),"Active mapping "+entry.id);

            type.GetMethod("EnsureTraining",Hidden).Invoke(catalog,new object[]{entries});
            Require(Search("") && matches.Count==47 && Find("arena_1056")==null && Find("arena_3114")!=null,
                "C# training room must only offer supported items");
            Require(AshRules.DuelPractice.CopyItems().All(id=>Mode(id)=="Passive"),"Unavailable active in training shop");
            type.GetMethod("Ensure",Hidden).Invoke(catalog,new object[]{entries});
            Require(Search("") && matches.Count==entries.Length && Find("arena_1056")!=null,
                "Training restrictions survived a room change");

            var window=type.GetMethod("Window",BindingFlags.Static|BindingFlags.NonPublic);
            void View(int count,float height,float scroll,int start,int end,float clamped)
            {
                var args=new object[]{count,height,scroll,0,0};
                var position=(float)window.Invoke(null,args);
                Require((int)args[3]==start && (int)args[4]==end && Math.Abs(position-clamped)<.001f,
                    "Invalid virtual range "+count+" / "+scroll);
            }
            View(195,294,0,0,3,0);
            View(195,294,1,0,4,1);
            View(195,294,float.MaxValue,192,195,18816);
            View(1,105,6720,0,1,0);
            View(0,105,6720,0,0,0);

            Require(match.Order("{\"type\":\"buy\",\"id\":\"arena_1001\"}") &&
                match.Order("{\"type\":\"buy\",\"id\":\"arena_2003\"}"),"Ordinary game purchase");
            var me=match.Step(0).units.First(u=>u.id=="local");
            var activate=clientType.GetMethod("UseShopItem",Hidden);
            var aiming=clientType.GetField("aiming",Hidden);
            var slot=clientType.GetField("slot",Hidden);
            activate.Invoke(client,new[]{Find("arena_1001"),(object)Array.IndexOf(me.items,"arena_1001"),me});
            Require(aiming.GetValue(client)==null,"Passive item entered targeting");
            activate.Invoke(client,new[]{Find("arena_2003"),(object)Array.IndexOf(me.items,"arena_2003"),me});
            Require(aiming.GetValue(client)==null && !match.Step(0).units.First(u=>u.id=="local").items.Contains("arena_2003"),
                "Potion required a battlefield click or failed to execute");
            // Verify both states explicitly. Slot 2 has never held this item in
            // the purchase exercise, so using its old row must not enter aim.
            var pc=(bool)clientType.GetProperty("PcItems30",Hidden).GetValue(client);
            if(pc)
            {
                activate.Invoke(client,new[]{Find("arena_3152"),(object)2,me});
                Require(aiming.GetValue(client)==null,"Missing item entered targeting");
            }
            var equipped=new Unit{id="local",alive=true,items=new[]{"arena_3109","arena_3152","arena_3152"}};
            clientType.GetField("localView",Hidden).SetValue(client,new Snapshot {units=new[]{equipped}});
            activate.Invoke(client,new[]{Find("arena_3152"),(object)2,equipped});
            Require((string)aiming.GetValue(client)=="item160" && (int)slot.GetValue(client)==2,"Aimed item lost its inventory slot");
            if(pc)
            {
                equipped.items[2]="arena_1001";
                clientType.GetMethod("CommitItem30",Hidden).Invoke(client,new object[]{new AshLan.Point{x=1,z=1}});
                Require(aiming.GetValue(client)==null && ((string)clientType.GetField("cooldownTip",Hidden).GetValue(client)).Contains("装备栏已变化"),
                    "Replaced item kept its targeting command");
                activate.Invoke(client,new[]{Find("arena_3109"),(object)0,equipped});
                Require((string)aiming.GetValue(client)=="item160" && (int)slot.GetValue(client)==0 &&
                    (bool)clientType.GetMethod("DesktopSamplesGround",Hidden).Invoke(client,null),"Unit item lost the raw cursor");
            }
            var ground=clientType.GetMethod("GroundOnly",Hidden);
            Require(!(bool)ground.Invoke(client,new object[]{"item160",0}) && (bool)ground.Invoke(client,new object[]{"item160",1}),"Item aim policy");
            Debug.Log("SHOP_CATALOG_PASS items="+entries.Length+" active="+entries.Count(e=>!string.IsNullOrEmpty(e.active))+" window+search+use");
            clientType.GetField("localMatch",Hidden).SetValue(client,null);
        }
        finally { UnityEngine.Object.DestroyImmediate(game); }
    }
}
