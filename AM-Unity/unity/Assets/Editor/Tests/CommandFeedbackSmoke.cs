using System;
using System.Reflection;
using UnityEngine;
using UnityEditor.SceneManagement;
using AshLan;

public static class CommandFeedbackSmoke
{
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    delegate bool Anchor(Rect area,Rect mini,float now,out Vector2 center,out bool onMini);

    static void Check(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException("Command feedback: "+message);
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

            glyphs=(Texture2D)type.GetMethod("BuildCommandGlyphs",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,null);
            Check(glyphs && glyphs.width==3*glyphs.height && !glyphs.isReadable,"Immutable atlas");
            type.GetField("commandGlyphs",Private).SetValue(field,glyphs);
        }
        finally { UnityEngine.Object.DestroyImmediate(camera.gameObject); }
        Check(!glyphs,"Atlas leaked on dispose");
        Debug.Log("COMMAND_FEEDBACK_PASS immediate move, camera, minimap, attack, fog, expiry, cast, replay, disposal");
    }
}
