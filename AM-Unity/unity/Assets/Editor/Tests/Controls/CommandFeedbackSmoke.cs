using System;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;
using AshLan;

public static class CommandFeedbackSmoke
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    delegate bool Anchor(Rect area,Rect mini,float now,out Vector2 center,out bool onMini);
    delegate bool Choose(Vector2 cursor,bool held,float now,out int kind,out Vector2 ground);

    static void CheckMapPings(Battlefield field,Rect view,Rect mini)
    {
        var type=typeof(Battlefield);
        var begin=(Func<Rect,Rect,Vector2,bool,float,Rect?,bool>)Delegate.CreateDelegate(typeof(Func<Rect,Rect,Vector2,bool,float,Rect?,bool>),
            field,type.GetMethod("BeginMapPing",Private));
        var choose=(Choose)Delegate.CreateDelegate(typeof(Choose),field,type.GetMethod("UpdateMapPing",Private));
        var expire=(Action<float>)Delegate.CreateDelegate(typeof(Action<float>),field,type.GetMethod("ExpireMapPingsAt",Private));
        var list=(System.Collections.IList)type.GetField("mapPings",Private).GetValue(field);
        var big=new Rect(5,105,240,240);
        var at=big.center+new Vector2(60,-30);
        Check(begin(view,big,at,true,1,null) && !choose(at+Vector2.left*40,true,1,out _,out _) &&
            choose(at+Vector2.left*40,false,1,out int kind,out var ground) &&
            kind==1 && ground==new Vector2(50,25),"Enlarged map question mark at press location");
        Check(begin(view,mini,view.center,false,2.2f,null) &&
            choose(view.center+Vector2.down*40,false,2.25f,out kind,out ground) &&
            kind==2 && ground.magnitude<.01f,"World danger ping");
        Check(begin(view,mini,mini.center,true,3,null) && choose(mini.center+new Vector2(50,35),false,3,out kind,out ground) &&
            kind==3 && ground.magnitude<.01f,"Small map flag");
        Check(begin(view,mini,mini.min,true,4,null) && !choose(mini.min,false,4,out _,out _),"Edge cancel");
        Check(begin(view,mini,view.center,false,4.2f,null) && !choose(view.center+Vector2.right*30,false,4.1f,out _,out _),
            "Quick middle drag sent an alert");
        expire(5.99f);Check(list.Count==3,"Marker expired early");
        expire(6);Check(list.Count==2,"First marker did not expire after five seconds");
        expire(8);Check(list.Count==0,"Markers survived five seconds");
        var directions=new[]{Vector2.left,Vector2.down,Vector2.right};
        for(int i=0;i<directions.Length;i++)
            Check(begin(view,mini,view.center,false,9,view) &&
                choose(view.center+directions[i]*50,false,9,out kind,out ground) && kind==i+1 &&
                ground.magnitude<.01f,"Touch wheel direction "+i);
        Check(begin(view,mini,mini.min,false,10,view) && !choose(mini.min,false,10,out _,out _),"Touch edge cancel");
        expire(14);Check(list.Count==0,"Touch marker expiry");
    }

    static void Check(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException("Command feedback: "+message);
    }

    static void CheckRifleAim(Battlefield field,Action<BattleOrder> note)
    {
        var attack=new BattleOrder{type="attack",action="cursorAttack",target="rifleTarget"};
        float time=2;
        foreach(string hero in new[]{"exusiai","ray"})
        {
            var me=new Unit{id=hero,kind="hero",hero=hero,team="A",alive=true,anim="idle",face=1,range=12,hp=100,maxHp=100};
            var foe=new Unit{id=attack.target,kind="minion",team="E",role="melee",alive=true,x=-5,anim="idle",hp=50,maxHp=50};
            void Sync(bool visible=true)
            {
                time+=.05f;
                field.Sync(new Snapshot{time=time,units=visible ? new[]{me,foe} : new[]{me}},"A",me.id);
            }
            Sync();
            var image=GameObject.Find(me.id).GetComponent<SpriteRenderer>();
            bool Raised()=>image.sprite.name.StartsWith("Attack_",StringComparison.Ordinal);
            void Aim()
            {
                note(attack);
                note(new BattleOrder{type="move",x=1});
                field.AnimateOperators(time+.016f);
            }
            Aim();
            Check(Raised() && image.flipX && me.attack188==null && me.x==0,hero+" initial aim only");
            Sync();
            Check(!Raised(),hero+" no shot after rejection");
            me.basicAttackCd199=.1f;
            Sync();Aim();Check(!Raised(),hero+" cooldown");
            me.basicAttackCd199=0;
            foe.x=40;Sync();Aim();Check(!Raised(),hero+" out of range");
            foe.x=-5;Sync(false);Aim();Check(!Raised(),hero+" hidden");
            me.stun=.25f;
            Sync();Aim();Check(!Raised(),hero+" controlled");
        }
    }

    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Isolated batch editor required");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var camera=new GameObject("Command camera").AddComponent<Camera>();
        camera.aspect=2;
        Texture2D glyphs=null;
        try
        {
            using var field=new Battlefield(camera,new MapData{half=100},Texture2D.whiteTexture);
            var type=typeof(Battlefield);
            var note=(Action<BattleOrder>)Delegate.CreateDelegate(typeof(Action<BattleOrder>),field,type.GetMethod("NoteCommand",Private));
            var anchor=(Anchor)Delegate.CreateDelegate(typeof(Anchor),field,type.GetMethod("CommandAnchor",Private));
            var view=new Rect(0,100,1000,500);
            var mini=new Rect(5,105,90,90);
            float now=Time.unscaledTime;
            void Sync(float time,float x,bool visible=true)
            {
                var unit=new Unit{id="target",kind="minion",team="E",role="melee",alive=true,x=x,anim="move",face=1,hp=50,maxHp=50};
                field.Sync(new Snapshot{time=time,units=visible?new[]{unit}:Array.Empty<Unit>(),roster=new[]{unit}},"A","observer");
            }
            Sync(1,3);
            CheckMapPings(field,view,mini);
            var move=new BattleOrder{type="moveTo",x=0,z=0};
            note(move);
            Check(anchor(view,mini,now,out var point,out var small) && !small && (point-view.center).magnitude<.1f,
                "Ground marker must be visible before the next simulation tick");
            camera.transform.position+=Vector3.right*4;
            Check(anchor(view,mini,now,out var shifted,out small) && !small && shifted.x<point.x-5,"Camera tracking");
            camera.transform.position-=Vector3.right*4;
            Check(!anchor(view,mini,now+.5f,out _,out _),"Expired order");
            note(new BattleOrder{type="moveTo",x=80,z=60});
            Check(anchor(view,mini,now,out point,out small) && small && (point-new Vector2(86,123)).magnitude<.1f,
                "Off-screen destination on minimap");
            var attack=new BattleOrder{type="attack",target="target",p=new Point{x=-90,z=-90}};
            note(attack);
            Check(anchor(view,mini,now,out point,out small) && !small && point.x>view.center.x,"Target feet");
            Sync(1.05f,7);
            Check(anchor(view,mini,now,out shifted,out small) && shifted.x>point.x,"Visible target tracking");
            Sync(1.1f,10,false);
            Check(!anchor(view,mini,now,out _,out _),"Do not use hidden roster position");
            Sync(1.15f,10);
            Check(!anchor(view,mini,now,out _,out _),"Do not resurrect lost target");
            note(move);
            note(new BattleOrder{type="skill"});
            Check(!anchor(view,mini,now,out _,out _),"Overlap with cast");
            note(move);
            Sync(.25f,2);
            Check(!anchor(view,mini,now,out _,out _),"Rewind cleanup");
            CheckRifleAim(field,note);

            glyphs=(Texture2D)type.GetMethod("BuildCommandGlyphs",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
            Check(glyphs && glyphs.width==3*glyphs.height && !glyphs.isReadable,"Immutable atlas");
            type.GetField("commandGlyphs",Private).SetValue(field,glyphs);
        }
        finally { UnityEngine.Object.DestroyImmediate(camera.gameObject); }
        Check(!glyphs,"Atlas leaked on dispose");
        Debug.Log("COMMAND_FEEDBACK_PASS immediate move, camera, minimap, attack, fog, expiry, cast, replay, disposal");
    }
}
