using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AshLan;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class UnitAppearanceSmoke
{
    static void Check(bool ok,string context)
    {
        if(!ok)throw new InvalidDataException(context);
    }

    static SpriteRenderer Visible(Unit u)
    {
        var go=GameObject.Find(u.id);
        var image=go==null?null:go.GetComponent<SpriteRenderer>();
        Check(go && image && image.enabled && image.sprite && image.sprite.texture && image.sprite.rect.width>0,
            "Missing visible artwork for "+u.id+" "+u.kind+"/"+u.hero+"/"+u.role);
        Check(!go.TryGetComponent<CapsuleCollider>(out _),"Placeholder capsule on "+u.id);
        return image;
    }

    static Unit Make(string id,string kind,string role=null,string team="A",string hero=null)
    {
        return new Unit{id=id,kind=kind,hero=hero,role=role,team=team,alive=true,anim="idle",maxHp=100,hp=100,face=1};
    }

    static int Row(SpriteRenderer image)
    {
        var s=image.sprite;
        return Mathf.RoundToInt(s.texture.height/s.rect.height)-1-Mathf.RoundToInt(s.rect.y/s.rect.height);
    }

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use a disposable batch project.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Appearance test camera").AddComponent<Camera>();
        using(var match=new EmbeddedMatch())
        {
            var map=match.Begin(new MatchOptions{map="summoners-rift-14-1",hero="chen"});
            using(var battle=new Battlefield(camera,map,Texture2D.whiteTexture))
            {
                Snapshot wave=null;
                for(int step=0;step<24;step++)
                {
                    match.Step(40);
                    wave=JsonUtility.FromJson<Snapshot>(match.TeamView(""));
                    if(wave.units.Any(u=>u.kind=="minion" && u.team=="E"))break;
                }
                var live=wave.units.Where(u=>u.alive && (u.kind=="hero" || u.kind=="minion")).ToArray();
                Check(live.Any(u=>u.kind=="minion" && u.team=="A") && live.Any(u=>u.kind=="minion" && u.team=="E"),
                    "Authority did not provide troops from both teams");
                var prepare=typeof(Battlefield).GetMethod("PrepareUnitArt",
                    System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                foreach(var key in new[]{"meleeA","meleeE","rangedA","rangedE","siegeA","siegeE","inesSentry"})
                    prepare.Invoke(battle,new object[]{"Units/"+key});
                Check(!live.Any(u=>GameObject.Find(u.id)!=null),"Preloading art created a unit before the first snapshot");
                battle.Sync(wave,"A","local");
                foreach(var u in live)
                {
                    var image=Visible(u);
                    if(u.kind=="minion" && (u.role=="melee" || u.role=="ranged" || u.role=="siege"))
                        Check(image.sprite.texture==Resources.Load<Texture2D>("Units/"+u.role+u.team),"Wrong live troop "+u.id);
                }
                VerifyRoles(battle,match.Catalog.heroes);
            }
        }
        UnityEngine.Object.DestroyImmediate(camera.gameObject);
        Debug.Log("UNIT_APPEARANCE_SMOKE_PASS authoritative wave, six troop skins, motion, death, fog, roster and special units");
    }

    static void VerifyRoles(Battlefield battle,ContentEntry[] roster)
    {
        var units=new List<Unit>();
        foreach(var entry in roster)units.Add(Make("test-hero-"+entry.id,"hero",hero:entry.id));
        foreach(var team in new[]{"A","E"})
            foreach(var role in new[]{"melee","ranged","siege"})units.Add(Make("test-"+role+team,"minion",role,team));
        foreach(var role in new[]{"costSpsbr","costSpsbrR","costUrchin","costBig","costLamb","costVagrant","costStar",
                    "costStone","costCleaner","costHarvester","bossIshar","bossSui","bossSami"})
            units.Add(Make("test-"+role,"minion",role));
        var black=Make("test-black","chess167");black.color167="black";units.Add(black);
        var white=Make("test-white","chess167");white.color167="white";units.Add(white);
        units.Add(Make("test-dummy","hero",hero:"trainingDummy176"));
        units.Add(Make("test-clone","theresisClone",hero:"theresis"));
        units.Add(Make("test-sentry","sentry","inesSentry"));units.Add(Make("sun167-test","sentry"));
        units.Add(Make("test-body","construct"));units.Add(Make("test-chest","trialChest"));
        units.Add(Make("test-beacon","support1512"));var drone=Make("test-drone","support1512");drone.support1512="drone";units.Add(drone);
        units.Add(Make("ew195-shadow-test","summon"));units.Add(Make("dusk1517-test","summon"));units.Add(Make("test-star","summon","costStar"));
        var snapshot=new Snapshot{time=100,units=units.ToArray(),events=Array.Empty<CombatEvent>()};
        battle.ResetPresentation();battle.Sync(snapshot,"A","");
        foreach(var u in units)Visible(u);
        var sentry=Visible(units.First(u=>u.id=="test-sentry"));
        Check(sentry.sprite.texture==Resources.Load<Texture2D>("Units/inesBlade149"),"Original Ines sentry blade");
        Check(Vector3.Dot(sentry.transform.right,Quaternion.Euler(56,0,0)*Vector3.down)>.999f,"Sentry tip must face down on the billboard");
        foreach(var u in units.Where(x=>x.id.StartsWith("test-hero-",StringComparison.Ordinal)))
            Check(Visible(u).sprite.texture==Resources.Load<Texture2D>("Actors/"+u.hero),"Expected original operator "+u.hero);
        foreach(var u in units.Where(x=>x.kind=="minion" && x.role.StartsWith("cost",StringComparison.Ordinal)))
            Check(Visible(u).sprite.texture==Resources.Load<Texture2D>("Units/"+u.role),"Expected original reinforcement "+u.role);
        Check(Visible(units.First(u=>u.id=="ew195-shadow-test")).sprite.texture==Resources.Load<Texture2D>("Units/wward"),"Original shadow summon");
        Check(Visible(units.First(u=>u.id=="dusk1517-test")).sprite.texture==Resources.Load<Texture2D>("Units/duskSummon1517"),"Original Dusk summon");
        Check(Visible(black).sprite.texture!=Visible(white).sprite.texture || Visible(black).color!=Visible(white).color,"Chess colors collapsed");
        var ordinary=units.Where(x=>x.kind=="minion" && (x.role=="melee" || x.role=="ranged" || x.role=="siege")).ToArray();
        foreach(var u in ordinary)
        {
            Check(Visible(u).sprite.texture==Resources.Load<Texture2D>("Units/"+u.role+u.team),"Wrong troop skin "+u.id);
            Check(Row(Visible(u))==0,"Missing idle pose "+u.id);u.anim="move";u.face=-1;
        }
        snapshot.time+=.2f;battle.Sync(snapshot,"A","");
        foreach(var u in ordinary){Check(Row(Visible(u))==1 && Visible(u).flipX,"Move or facing "+u.id);u.anim="attack";}
        snapshot.time+=.2f;battle.Sync(snapshot,"A","");
        foreach(var u in ordinary)Check(Row(Visible(u))==2,"Attack "+u.id);
        var changed=ordinary[2];changed.team="E";changed.role="ranged";
        snapshot.time+=.1f;battle.Sync(snapshot,"A","");
        Check(Visible(changed).sprite.texture==Resources.Load<Texture2D>("Units/rangedE"),"Stale skin under a reused unit ID");
        var victim=ordinary[0];var concealed=ordinary[1];
        snapshot.time+=.1f;snapshot.units=units.Where(u=>u!=victim && u!=concealed).ToArray();
        snapshot.events=new[]{new CombatEvent{id=1,type="minionDeath",time=snapshot.time,minion=victim.id}};
        battle.Sync(snapshot,"A","");
        Check(Row(Visible(victim))==3,"Confirmed troop death pose");
        Check(!GameObject.Find(concealed.id),"A hidden troop persisted without a death event");
        snapshot.time+=5;battle.Sync(snapshot,"A","");
        Check(!GameObject.Find(victim.id),"Expired troop corpse");
    }
}
