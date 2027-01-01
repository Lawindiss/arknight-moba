using System;
using UnityEngine;
using AshLan;

public static class EmbeddedMatchSmoke
{
    public static void Verify()
    {
        MatchResources.Sync();
        using (var match = new EmbeddedMatch())
        {
            var catalog = match.Catalog;
            VerifyGuestProjection(match);
            foreach (var hero in catalog.heroes)
            {
                match.Begin(new MatchOptions {hero=hero.id});
                var view=match.Step(1);
                Require(Array.Exists(view.units,u=>u.id=="local" && u.hero==hero.id && u.hp>0),"Spawn "+hero.id);
            }
            foreach (var map in catalog.maps)
            {
                match.Begin(new MatchOptions {map=map.id,training=true});
                var initial=match.Step(0);
                var me=Array.Find(initial.units,u=>u.id=="local");
                Require(match.Order("{\"type\":\"learn\",\"i\":0}"),"Learn Q");
                Require(match.Order("{\"type\":\"training176\",\"action\":\"gold\",\"op\":\"add\",\"value\":3000}"),"Training gold");
                Require(match.Order("{\"type\":\"buy\",\"id\":\"arena_1001\"}"),"Buy boots");
                Require(match.Order("{\"type\":\"moveTo\",\"x\":0,\"z\":0}"),"Path to mid");
                var view=match.Step(180);
                var moved=Array.Find(view.units,u=>u.id=="local");
                Require(Math.Abs(view.time-9)<.01f && Math.Abs(moved.x-me.x)>1 && moved.skillLv[0]==1,"Nine seconds of movement "+map.id);
                Require(Array.Exists(view.units,u=>u.kind=="minion"),"First visible wave "+map.id);
                Require(match.Order("{\"type\":\"dev\",\"costSet\":100}"),"Training team fees");
                string buy=new BattleOrder{type="cost",tier=50}.CommandJson();
                Require(match.Order(buy) && !match.Order(buy),"One purchase per wave "+map.id);
                var pending=match.Step(0).cost;
                Require(pending.A==50 && pending.pending?.A?.tier==50 && pending.nextWaveIn>0,"Team fee and queue "+map.id);
                var sent=match.Step(Mathf.CeilToInt(pending.nextWaveIn*20)+1);
                Require((sent.cost.pending?.A?.tier??0)==0 && sent.cost.readyA>sent.time &&
                    Array.Exists(sent.units,u=>u.team=="A" && u.role=="costUrchin"),"Reinforcements deployed "+map.id);
            }
            var trial=new MatchOptions{trial=true};
            match.Begin(trial);
            Require(match.Step(1).theresisTrial!=null,"Original trial state");
            Require(!match.Order("{\"type\":\"training176\",\"action\":\"restore\"}"),"Trial training restriction");
            VerifyReplay(match);
            string draft=match.BeginDraft(new MatchOptions{draft=true});
            Require(draft.Contains("\"phase\":\"ban\""),"Draft begins with a ban");
            Require(match.DraftUpdate("{\"player\":\"local\",\"pick\":\"chen\"}").Contains("\"chen\""),"Original draft choice");
            Debug.Log("EMBEDDED_MATCH_PASS heroes="+catalog.heroes.Length+" maps="+catalog.maps.Length+" shop="+catalog.items.Length);
        }
    }

    static void VerifyGuestProjection(EmbeddedMatch match)
    {
        var rules=AshRules.RuleCatalog.Parse(Resources.Load<TextAsset>("Match/Config").text);
        foreach(var id in rules.MapIds)
            Require(JsonUtility.ToJson(match.Map(id))==JsonUtility.ToJson(NetworkProjection.Map(rules,id)),
                "Guest map geometry "+id);
        int aims=0;
        foreach(var hero in match.Catalog.heroes)
        {
            var skills=rules.GetHero(hero.id)["skills"];
            for(int slot=0;slot<hero.aim.Length;slot++)
            {
                var managed=NetworkProjection.Aim(skills[slot]);
                var source=hero.aim[slot];
                Require(managed.shape==source.shape && (managed.color??"")== (source.color??"") &&
                    Mathf.Abs(managed.range-source.range)<.0001f && Mathf.Abs(managed.radius-source.radius)<.0001f &&
                    Mathf.Abs(managed.angle-source.angle)<.0001f,"Aim "+hero.id+" "+slot);
                if(hero.id=="eyja" && slot==1)
                    Require(source.shape=="circle" && Mathf.Abs(source.range-19.8f)<.0001f &&
                        Mathf.Abs(source.radius-5.4f)<.0001f,"Eyja E actual reach and radius");
                aims++;
            }
        }
        foreach(var item in match.Catalog.items)
            Require(((string)rules.GetItem(item.id)["effects160"]?["active"]??"")== (item.active??""),"Active "+item.id);
        string frame="{\"events\":[{\"id\":1},{\"id\":2,\"slot\":null},{\"id\":3,\"slot\":0},{\"id\":4,\"slot\":2}]}";
        string web="{\"snapshot\":"+frame+"}";
        Require(JsonUtility.ToJson(match.WebPacket(web))==JsonUtility.ToJson(NetworkProjection.Web(web)),
            "Legacy guest web event slots");
        Require(JsonUtility.ToJson(match.GuestSnapshot(frame))==JsonUtility.ToJson(NetworkProjection.Native(frame)),
            "Legacy native event slots");
        var direct=NetworkProjection.Native("{\"events\":[{\"slot\":0,\"audioSlot\":-1},{\"audioSlot\":2}]}");
        Require(direct.events[0].audioSlot==-1 && direct.events[1].audioSlot==2,"Preserve current guest audio slots");
        var eyja=new Unit{id="caster",kind="hero",hero="eyja",team="E",alive=true};
        var star=new Unit{id="star",kind="summon",role="costStar",team="E",alive=true,owner="caster",
            eyjaSummon149f=true,eyjaSlot159F=1,expires149f=27};
        foreach(bool visible in new[]{false,true})
        {
            var json=JsonUtility.ToJson(new Snapshot{units=visible?new[]{star,eyja}:new[]{star},roster=new[]{eyja}});
            var packet="{\"snapshot\":"+json+"}";
            int route=0;
            foreach(var view in new[]{match.GuestSnapshot(json),match.WebPacket(packet).snapshot,
                NetworkProjection.Native(json),NetworkProjection.Web(packet).snapshot})
            {
                route++;
                Require((visible?view.units[0].owner=="caster":string.IsNullOrEmpty(view.units[0].owner)) &&
                    view.units[0].eyjaSlot159F==1 && view.units[0].expires149f==27,
                    $"Star caster owner visibility route={route} visible={visible} owner={view.units[0].owner}");
            }
        }
        Debug.Log($"MANAGED_GUEST_PASS maps={rules.MapIds.Count} aims={aims} items={match.Catalog.items.Length}");
    }
    static void VerifyReplay(EmbeddedMatch match)
    {
        match.Begin(new MatchOptions{record=true,training=true});
        var me=Array.Find(match.Step(90).units,u=>u.id=="local");
        var target=new Point{x=me.x+3,z=me.z+1};
        Require(match.Order(JsonUtility.ToJson(new BattleOrder{type="learn",i=0})),"Replay learn");
        Require(match.Order(JsonUtility.ToJson(new BattleOrder{type="training176",action="dummyAdd",x=target.x,z=target.z})),"Replay dummy");
        var dummy=Array.Find(match.Step(1).units,u=>u.hero=="trainingDummy176");
        Require(match.Order(JsonUtility.ToJson(new BattleOrder{type="skill",i=0,p=target,target=dummy.id})),"Replay Q");
        match.Step(18);
        Require(match.Order(JsonUtility.ToJson(new BattleOrder{type="attack",target=dummy.id,p=target})),"Replay basic");
        var end=match.Step(30);
        match.OpenReplay(match.FinishReplay());
        match.ReadChunk(match.DrainReplay());
        var blue=match.ReplayFrame(0,"A");
        var red=match.ReplayFrame(0,"E");
        Require(Array.Exists(blue.units,u=>u.id=="local") && !Array.Exists(red.units,u=>u.id=="local") && red.vision.Length>0,"Replay team visibility");
        match.ReadChunk(match.DrainReplay());
        var view=match.ReplayFrame(end.time,"A",4);
        Require(Math.Abs(view.time-end.time)<.01f &&
            Array.Exists(view.events,e=>e.from=="local" && e.to==dummy.id && e.type=="hit" && e.audioSlot==0) &&
            Array.Exists(view.events,e=>e.from=="local" && e.to==dummy.id && e.type=="hit" && e.audioSlot==-1),"Replay skill and basic hit across chunks");
        Require(match.ReplayFrame(end.time,"A",view.time)==null,"Replay duplicate frame");
        var legacy=match.WebPacket("{\"snapshot\":{\"events\":[{\"type\":\"hit\",\"slot\":null},{\"type\":\"hit\",\"slot\":0}]}}");
        Require(legacy.snapshot.events[0].audioSlot==-1 && legacy.snapshot.events[1].audioSlot==0,"Web event slots");
        Debug.Log("REPLAY_PRESENTATION_PASS chunks=2 perspective=A/E Q+basic");
    }
    static void Require(bool ok,string label) { if (!ok) throw new InvalidOperationException(label); }
}
