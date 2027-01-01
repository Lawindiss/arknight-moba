using System;
using AshLan;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BattleLifecycleSmoke
{
    const string HeroId="smoke-operator", TroopId="smoke-troop";

    static void Expect(bool ok,string condition)
    {
        if(!ok)throw new InvalidOperationException("Battle lifecycle: "+condition);
    }

    static Unit Hero(bool alive=true,string anim="idle",float x=20,string hero="chen") =>
        new Unit {id=HeroId,hero=hero,kind="hero",team="E",alive=alive,anim=anim,x=x,face=1,hp=alive?100:0,maxHp=100,respawn=alive?0:16};

    static Unit Troop(float x,string team="E") =>
        new Unit {id=TroopId,role="melee",kind="minion",team=team,alive=true,anim="move",x=x,hp=60,maxHp=60,face=1};

    static WorldEffect Eye(float x,float radius,float detect=0) => new WorldEffect {x=x,r=radius,detectR=detect};

    static void Frame(Battlefield field,float time,Unit entity=null,WorldEffect eye=null,Unit roster=null,CombatEvent evt=null)
    {
        field.Sync(new Snapshot {time=time,units=entity==null?Array.Empty<Unit>():new[]{entity},
            roster=roster==null?Array.Empty<Unit>():new[]{roster},vision=eye==null?Array.Empty<WorldEffect>():new[]{eye},
            events=evt==null?Array.Empty<CombatEvent>():new[]{evt}}, "A","observer");
    }

    static int Row(string id)
    {
        var go=GameObject.Find(id);
        if(!go)return -1;
        var image=go.GetComponent<SpriteRenderer>();
        if(!image || !image.enabled || !image.sprite)return -1;
        var sprite=image.sprite;
        return Mathf.RoundToInt(sprite.texture.height/sprite.rect.height)-1-Mathf.RoundToInt(sprite.rect.y/sprite.rect.height);
    }

    static CombatEvent Kill(float time) => new CombatEvent{id=1,time=time,type="heroKill36",to=HeroId};
    static CombatEvent TroopKill(float time) => new CombatEvent{id=2,time=time,type="minionDeath",minion=TroopId};

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("BattleLifecycleSmoke.Run requires an isolated batch editor");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Lifecycle probe").AddComponent<Camera>();
        var map=new MapData{id="lifecycle-probe",half=80,brushes=new[]{
            new Brush {points28=new[]{new Point{x=-2,z=-2},new Point{x=2,z=-2},new Point{x=2,z=2},new Point{x=-2,z=2}}},
            new Brush {x=-15,z=0,rx=3,rz=1,a=.75f}}};
        try
        {
            using(var field=new Battlefield(camera,map,Texture2D.whiteTexture))
            {
                HeroLifetime(field);
                RosterAndFog(field);
                MinimapPortraits(field);
                FogPixels(field,map.half);
                TroopLifetime(field);
                ControlRecovery(field);
                BrushTint(field);
            }
            FloorLifetime(camera);
        }
        finally{UnityEngine.Object.DestroyImmediate(camera.gameObject);}
        Debug.Log("BATTLE_LIFECYCLE_PASS hero death, respawn, replay, roster, fog, minimap portraits and kills, troop death, brush detection, post-stun motion");
    }

    static void MinimapPortraits(Battlefield field)
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var refresh=typeof(Battlefield).GetMethod("RefreshMinimapMarkers",flags);
        var markers=(System.Collections.IList)typeof(Battlefield).GetField("mapPortraits",flags).GetValue(field);
        void Layout(int count,int size=120)
        {
            refresh.Invoke(field,new object[]{new Rect(0,0,size,size),"A","me"});
            Expect(markers.Count==count,"minimap portrait count "+markers.Count+" expected "+count);
        }
        T Read<T>(int i,string key)=>(T)markers[i].GetType().GetField(key).GetValue(markers[i]);
        field.ResetPresentation();
        var me=Hero(x:0,hero:"saria");me.id="me";me.team="A";
        var friend=Hero(x:0,hero:"eyja");friend.id="friend";friend.team="A";
        field.Sync(new Snapshot{time=1,units=new[]{friend,Hero(x:0),me}},"A","me");
        Layout(3);
        var center=Read<Rect>(0,"bounds").center;
        Expect(Read<string>(0,"hero")=="saria" && center==new Vector2(60,60),"minimap player priority");
        Expect(Read<string>(1,"hero")=="eyja" && Read<string>(2,"hero")=="chen" &&
            Read<Color>(1,"edge")!=Read<Color>(2,"edge"),"minimap team portraits");
        Expect(Read<Rect>(1,"bounds").center==center && Read<Rect>(2,"bounds").center==center &&
            Read<Rect>(0,"bounds").width>Read<Rect>(1,"bounds").width,"overlapping portraits moved off target");
        var group=new Unit[10];
        for(int i=0;i<9;i++){group[i]=Hero(x:0);group[i].id="stack"+i;}
        group[9]=me;
        field.Sync(new Snapshot{time=1.05f,units=group},"A","me");
        Layout(10,240);
        Expect(Read<bool>(0,"self"),"player must draw on top of the stack");
        for(int i=0;i<10;i++)Expect(Read<Rect>(i,"bounds").center==new Vector2(120,120),"ten-player pile displaced");
        friend.x=1;
        field.Sync(new Snapshot{time=1.08f,units=new[]{friend,Hero(x:0),me}},"A","me");
        Layout(3,240);
        Expect(Read<Rect>(1,"bounds").center==new Vector2(121.5f,120) &&
            Read<Rect>(2,"bounds").center==new Vector2(120,120),"nearby movement displaced portraits");
        Frame(field,1.1f,roster:Hero());Layout(0);
        var hidden=Kill(1.2f);hidden.x=50;
        Frame(field,1.2f,roster:Hero(false),evt:hidden);Layout(0);
        Frame(field,3,Hero(x:40));Layout(1);
        Frame(field,3.1f,roster:Hero(false),evt:Kill(3.1f));
        Frame(field,3.2f,roster:Hero(false),evt:Kill(3.1f));
        Layout(1,240);
        Expect(Read<bool>(0,"dead") && Read<Vector2>(0,"anchor")==new Vector2(180,120),
            "last seen kill not anchored on enlarged map");
        Frame(field,5);Layout(1);
        Frame(field,8);Layout(0);
        Frame(field,9,Hero(false),evt:Kill(9));Layout(1);
        Frame(field,9.1f,Hero());Layout(1);
        Expect(!Read<bool>(0,"dead"),"respawn kept kill mark");
        Frame(field,10,Hero(false),evt:Kill(10));Layout(1);
        Frame(field,1);Layout(0);
    }

    static void FloorLifetime(Camera camera)
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var floor=typeof(Battlefield).GetField("floorSprite",flags);
        var temporary=new Battlefield(camera,new MapData{half=80},Texture2D.whiteTexture);
        var created=(Sprite)floor.GetValue(temporary);
        Expect(created!=null,"missing procedural surface");
        temporary.Dispose();
        Expect(created==null,"procedural surface leaked");

        // On Play shutdown Unity can destroy the prefab before the client.
        var authored=new Battlefield(camera,new MapData{id="prts-duel149h",half=80},Texture2D.whiteTexture);
        var asset=(Sprite)floor.GetValue(authored);
        var layout=(ArenaArt)typeof(Battlefield).GetField("layout",flags).GetValue(authored);
        Expect(layout!=null && UnityEditor.EditorUtility.IsPersistent(asset),"expected imported ground sprite");
        UnityEngine.Object.DestroyImmediate(layout.gameObject);
        bool error=false;
        void OnLog(string message,string trace,LogType type)
        {
            if(type==LogType.Error || type==LogType.Exception)error=true;
        }
        Application.logMessageReceived+=OnLog;
        try { authored.Dispose(); }
        finally { Application.logMessageReceived-=OnLog; }
        Expect(!error && asset!=null,"teardown attempted to destroy the imported floor");
    }

    static void FogPixels(Battlefield field,float half)
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
        var texture=(Texture2D)typeof(Battlefield).GetField("fog",flags).GetValue(field);
        var draw=typeof(Battlefield).GetMethod("Fog",flags);
        int size=texture.width;
        Color32[] Render(params WorldEffect[] sources)
        {
            draw.Invoke(field,new object[]{sources,false});
            return texture.GetPixels32();
        }
        int center=size/2*size+size/2;
        var left=Eye(-19,18);
        var right=Eye(26,25);
        var solo=Render(left);
        var tower=Render(right);
        var pair=Render(left,right);
        var reverse=Render(right,left);
        Expect(pair[center].a+30<Math.Min(solo[center].a,tower[center].a),"no soft bridge between hero and tower");
        Expect(pair[0].a==164 && pair[center-size/8].a==0,"fog extremes");
        for(int i=0;i<pair.Length;i++)
        {
            var c=pair[i];
            Expect(c.a<=solo[i].a && c.a<=tower[i].a && c.a==reverse[i].a,"source monotonicity and order");
            Expect(c.r==10 && c.g==17 && c.b==30,"fog tint");
        }
        var border=Render(Eye(half,17),Eye(-half,17));
        Expect(border[center-size/2].a==0 && border[center+size/2-1].a==0 &&
            border[center].a==164,"clipped lights must not join distant sources");
        Expect(Array.TrueForAll(Render(null),p=>p.a==0) && Array.TrueForAll(Render(),p=>p.a==0),"spectator fog");
    }

    static void BrushTint(Battlefield field)
    {
        var friend=Hero(x:1);
        friend.id="brush-friend";
        void Check(float x,bool hidden)
        {
            var me=Hero(x:x);
            field.Sync(new Snapshot {time=50+x,units=new[]{me,friend},events=Array.Empty<CombatEvent>()},"E",HeroId);
            float Alpha(string id)=>GameObject.Find(id).GetComponent<SpriteRenderer>().color.a;
            Expect(Mathf.Abs(Alpha(HeroId)-(hidden?.55f:1))<.01f,"self brush tint at "+x);
            Expect(Alpha(friend.id)>.99f,"brush affected teammate");
        }
        Check(-15,true);
        Check(-8,false);
        Check(0,true);
        Check(5,false);
    }

    static void HeroLifetime(Battlefield field)
    {
        Frame(field,1,Hero(),Eye(20,8));Expect(Row(HeroId)==0,"living operator idle");
        var original=GameObject.Find(HeroId);
        Frame(field,1.1f,Hero(false,x:28),Eye(20,12),evt:Kill(1.1f));
        Expect(Row(HeroId)==6 && Mathf.Abs(original.transform.position.x-20)<.01f,"observed death plays at last rendered position");
        Frame(field,1.6f,Hero(false),Eye(20,8));Expect(Row(HeroId)==6,"death clip continues");
        Frame(field,2.05f,Hero(false),Eye(20,8));
        field.AnimateOperators(2.16f);Expect(Row(HeroId)==-1,"death hides at clip end even between snapshots");
        Frame(field,8,Hero(false));Expect(Row(HeroId)==-1,"no opaque corpse while waiting to respawn");
        Frame(field,17,Hero(x:35));Expect(Row(HeroId)==0 && GameObject.Find(HeroId)==original,"revive reuses operator and restores idle");
        Frame(field,17.1f,Hero(anim:"move",x:36));Expect(Row(HeroId)==1,"movement after respawn");

        field.ResetPresentation();
        Frame(field,1.2f,Hero(false),Eye(20,8),evt:Kill(1.1f));
        Expect(Row(HeroId)==-1,"seeking directly to a previously unobserved casualty hides it");
        Frame(field,4,Hero(hero:"theresis"));Frame(field,4.1f,Hero(false,hero:"theresis"),evt:Kill(4.1f));
        Expect(Row(HeroId)==-1,"an Idle fallback is not a defeat silhouette");
    }

    static void RosterAndFog(Battlefield field)
    {
        field.ResetPresentation();Frame(field,10,Hero(),Eye(20,5));
        var departed=GameObject.Find(HeroId);
        Frame(field,10.05f,null,Eye(-40,3),Hero());
        Expect(Row(HeroId)==-1,"living enemy disappears on vision loss");
        Frame(field,10.1f,Hero(),Eye(20,5));
        Expect(Row(HeroId)==0 && GameObject.Find(HeroId)!=departed,"revealed enemy has a current pose");
        Frame(field,10.2f,null,Eye(20,5),Hero(false),Kill(10.2f));
        Expect(Row(HeroId)==6,"previously visible enemy with roster-confirmed death");
        Frame(field,10.25f,null,Eye(-40,3),Hero(false));Expect(Row(HeroId)==-1,"enemy death cannot persist beyond vision");
        Frame(field,10.30f,null,Eye(20,5),Hero(false),Kill(10.2f));Expect(Row(HeroId)==-1,"global kill cannot create an unseen enemy");
        Frame(field,20,Hero(anim:"move"),Eye(20,5));Expect(Row(HeroId)==1,"revealed fresh life can move");
    }

    static void TroopLifetime(Battlefield field)
    {
        void ExpectCorpse(float t,float x,string team,WorldEffect eye)
        {
            Frame(field,t,Troop(x,team),eye);
            Frame(field,t+.05f,null,eye,evt:TroopKill(t+.05f));
            Expect(Row(TroopId)==3,"confirmed troop death at "+x+" for "+team);
        }
        field.ResetPresentation();
        ExpectCorpse(30,20,"E",Eye(20,8));
        Frame(field,30.2f,null,Eye(-40,6));Expect(Row(TroopId)==-1,"enemy troop corpse leaves open-ground vision");
        ExpectCorpse(32,0,"E",Eye(0,10));
        Frame(field,32.2f,null,Eye(4,10));Expect(Row(TroopId)==-1,"polygon brush conceals corpse from an outside source");
        ExpectCorpse(34,-15,"E",Eye(-10,9,5));
        Frame(field,34.2f,null,Eye(-10,9,4));Expect(Row(TroopId)==-1,"ellipse brush detector uses its actual radius");
        ExpectCorpse(36,0,"A",Eye(-40,3));
        Frame(field,36.2f,null,Eye(-40,3));Expect(Row(TroopId)==3,"allied corpse remains visible");
        Frame(field,38,null,Eye(-40,3));Expect(Row(TroopId)==-1,"allied corpse expires");
        ExpectCorpse(40,20,"E",null); // Unrestricted spectator replay.
        Frame(field,42);Expect(Row(TroopId)==-1,"spectator corpse expires");
    }

    static void ControlRecovery(Battlefield field)
    {
        field.ResetPresentation();
        var hero=Hero(anim:"attack");
        hero.attack188=new AttackMotion188{id=17,phase="windup",startedAt=50,launchAt=50.4f,endAt=51};
        Frame(field,50.1f,hero);Expect(Row(HeroId)==2,"attack windup visible");
        hero.stun=.3f;Frame(field,50.2f,hero);Expect(Row(HeroId)!=2,"stun interrupts windup");
        hero.stun=0;hero.anim="idle";Frame(field,50.55f,hero);Expect(Row(HeroId)==0,"cancelled attack does not resume after stun");
        hero.attack188=new AttackMotion188{id=18,phase="windup",startedAt=50.6f,launchAt=51,endAt=51.4f};
        Frame(field,50.7f,hero);Expect(Row(HeroId)==2,"new attack after stun plays");
        hero.attack188=null;hero.anim="move";Frame(field,51.5f,hero);Expect(Row(HeroId)==1,"movement is restored");
    }
}
