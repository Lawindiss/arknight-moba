using System;
using System.Collections;
using System.Reflection;
using AshLan;
using UnityEditor;
using UnityEngine;

public static class UiEffectCacheSmoke
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;

    static void Check(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException(message);
    }

    public static void Run()
    {
        var owner=new GameObject("UI cache smoke");
        owner.SetActive(false);
        try
        {
            var client=owner.AddComponent<LanClient>();
            CheckArtwork();
            CheckRoster();
            CheckCaptions(client);
            CheckProfile(client);
            CheckEffects(owner);
        }
        finally { UnityEngine.Object.DestroyImmediate(owner); }
        Debug.Log("UI_EFFECT_CACHE_PASS roster, profile, skills, cooldowns and effect reuse");
    }

    static void CheckArtwork()
    {
        if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;

        // Check the actual imported textures, including assets already in the editor cache.
        // A small sample tolerates block compression while catching a colour wash at import.
        const int size=128;
        var previous=RenderTexture.active;
        var buffer=RenderTexture.GetTemporary(size,size,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        var pixels=new Texture2D(size,size,TextureFormat.RGBA32,false);
        try
        {
            void CheckColour(string file,int spread)
            {
                var art=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/"+file+".png");
                Check(art!=null,"Missing UI art "+file);
                Graphics.Blit(art,buffer);
                RenderTexture.active=buffer;
                pixels.ReadPixels(new Rect(0,0,size,size),0,0,false);
                int vivid=0;
                foreach(var c in pixels.GetPixels32())
                    if(c.a>=192 && Math.Max(c.r,Math.Max(c.g,c.b))-Math.Min(c.r,Math.Min(c.g,c.b))>=spread)
                        ++vivid;
                Check(vivid>=size*size/100,"Lost colour in "+file+" ("+vivid+" saturated samples)");
            }
            CheckColour("FrontEnd/Posters/exusiai",145);
            CheckColour("FrontEnd/Portraits/exusiai",145);
            CheckColour("SkillIcons/ulpian_0",135);
            CheckColour("Relief/GardenSanctuary/Minimap",105);
        }
        finally
        {
            RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(buffer);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
        Debug.Log("INTERFACE_ART_PASS imported poster, portrait, skill and minimap colours");
    }

    static void CheckRoster()
    {
        var method=typeof(LanClient).GetMethod("DeploymentRowVisible",BindingFlags.NonPublic|BindingFlags.Static);
        var visible=(Func<Rect,float,float,bool>)Delegate.CreateDelegate(typeof(Func<Rect,float,float,bool>),method);
        int Count(float scroll)
        {
            int n=0;
            for(int i=0;i<34;i++)
                if(visible(new Rect(0,i/5*140,100,136),scroll,369))n++;
            return n;
        }
        Check(Count(0)==15 && Count(115)==20 && Count(611)==14,"Partially visible roster rows");
        Check(visible(new Rect(0,840,100,136),611,369),"Last operator not drawn");
    }

    static void CheckCaptions(LanClient client)
    {
        var method=typeof(LanClient).GetMethod("SkillText",Hidden);
        var text=(Func<int,char,string,float,string>)Delegate.CreateDelegate(typeof(Func<int,char,string,float,string>),client,method);
        var first=text(1,'E',"test",1.99f);
        Check(first=="E  test 2s" && ReferenceEquals(first,text(1,'E',"test",1.01f)),"Rounding or hot path allocation");
        Check(text(1,'E',"test",1f)=="E  test 1s" && text(1,'E',"test",0f)=="E  test ","Cooldown not cleared");
        Check(text(1,'W',"test",0f)=="W  test " && text(1,'W',"new",0f)=="W  new ","Key or hero change");
        Check(text(4,'F',"heal",.05f)=="F  heal 1s","Summoner slot");
    }

    static void CheckProfile(LanClient client)
    {
        var type=typeof(LanClient);
        var style=new GUIStyle {font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"),fontSize=13,wordWrap=true};
        type.GetField("depText",Hidden).SetValue(client,style);
        type.GetField("depWhiteSmall",Hidden).SetValue(client,style);
        var entry=new ContentEntry{skills=new[]{"one","two","three"},skillDescriptions=new[]{"a long line to wrap"}};
        var method=type.GetMethod("MeasureProfile",Hidden);
        float Layout(float width,string keys)=>(float)method.Invoke(client,new object[]{entry,width,keys,style.font});
        var rows=(IList)type.GetField("profileLines",Hidden).GetValue(client);
        GUIContent Row(int i)=> (GUIContent)rows[i].GetType().GetField("text").GetValue(rows[i]);
        float height=Layout(200,"QER");
        var first=Row(0);
        Check(height>0 && rows.Count==2 && first.text=="Q   one" && Row(1).text=="a long line to wrap","Selected skill layout");
        Check(Layout(200,"QER")==height && ReferenceEquals(first,Row(0)),"Layout rebuilt on stable view");
        type.GetField("profileSkill",Hidden).SetValue(client,1);
        Layout(200,"QER");
        Check(rows.Count==1 && Row(0).text=="E   two","Switching skills kept stale text");
        Layout(200,"QWE");
        Check(Row(0).text=="W   two","Keys did not update");
        var before=Row(0);
        Layout(110,"QWE");
        Check(!ReferenceEquals(before,Row(0)),"Resize kept stale line breaks");
        entry=new ContentEntry{skills=new[]{"new"}};
        Layout(110,"QWE");
        Check(rows.Count==1 && Row(0).text=="Q   new","Previous profile leaked");
    }

    static void CheckEffects(GameObject owner)
    {
        var type=typeof(Battlefield).Assembly.GetType("AshLan.VivianaPresentation",true);
        var camera=owner.AddComponent<Camera>();
        using var fx=(IDisposable)Activator.CreateInstance(type,owner.transform,camera,(Func<float,float,float>)((x,z)=>0));
        var sync=type.GetMethod("Sync");
        var caster=new Unit{id="test",hero="viviana",alive=true,viviana196=new Viviana{life=1}};
        var view=new Snapshot{time=1,units=new[]{caster},vivianaProjectiles196=new[]{new WorldEffect{x=2,z=3}}};
        void Draw()=>sync.Invoke(fx,new object[]{view,"A"});
        Draw();
        var initial=owner.GetComponentsInChildren<MeshRenderer>(true);
        Check(initial.Length==3 && Array.TrueForAll(initial,r=>r.enabled),"Initial projectile group");
        view.vivianaProjectiles196=null;
        Draw();
        Check(Array.TrueForAll(initial,r=>!r.enabled),"Expired projectiles");
        view.events=new[]{new CombatEvent{id=1,life=1,type="viviana196",from="test",phase="qHit",time=1}};
        Draw();Draw();
        Check(owner.GetComponentsInChildren<MeshRenderer>(true).Length==3 &&
              initial[0].enabled && initial[1].enabled && !initial[2].enabled,"Duplicate burst or stale renderer");
        var block=new MaterialPropertyBlock();
        initial[1].GetPropertyBlock(block);
        Check(block.GetVector("_Shape").x==1,"Reused orb did not switch to ring");
        type.GetMethod("Reset").Invoke(fx,null);
        Check(Array.TrueForAll(initial,r=>!r.enabled),"Effects survived seek");
    }
}
