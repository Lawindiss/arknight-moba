using System;
using System.IO;
using System.Reflection;
using AshLan;
using UnityEditor.SceneManagement;
using UnityEngine;

// -batchmode -executeMethod TerrainVisionSmoke.Run [-visionEvidence <directory>]
// Pixel assertions run with or without a graphics device.
public static class TerrainVisionSmoke
{
    static void Check(bool ok,string message)
    {
        if(!ok)throw new InvalidDataException("Terrain vision: "+message);
    }

    public static void Run()
    {
        Check(Application.isBatchMode,"requires an isolated batch editor");
        string output=ReliefAuthoring.Argument("-visionEvidence",null);
        if(output!=null)Directory.CreateDirectory(output);
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        using var match=new EmbeddedMatch();
        var map=match.Begin(new MatchOptions{map="sanctuary-forest-185",grandSanctuary=true});
        var view=match.Step(1);
        Check(map.GardenSanctuary && map.sightWalls?.Length==36 && map.brushes.Length==30,"live map geometry");
        var hero=Array.Find(view.units,u=>u.id=="local");
        var camera=new GameObject("Vision camera").AddComponent<Camera>();
        camera.enabled=false;
        camera.farClipPlane=1200;
        camera.aspect=1.6f;
        using var field=new Battlefield(camera,map,Texture2D.whiteTexture);
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var fog=(Texture2D)typeof(Battlefield).GetField("fog",hidden).GetValue(field);
        var terrain=typeof(Battlefield).GetField("terrainVision",hidden).GetValue(field);
        var visible=(Func<float,float,WorldEffect[],bool>)Delegate.CreateDelegate(typeof(Func<float,float,WorldEffect[],bool>),
            terrain,terrain.GetType().GetMethod("Visible",hidden));
        var draw=(Action<WorldEffect[],bool>)Delegate.CreateDelegate(typeof(Action<WorldEffect[],bool>),field,
            typeof(Battlefield).GetMethod("Fog",hidden));
        var call=typeof(EmbeddedMatch).GetMethod("Call",hidden);
        // Place fixtures after the opening fountain gate releases the players.
        call.Invoke(match,new object[]{null,"battle.t=6; 'ready'"});
        WorldEffect Eye(float x,float z,float detect=0)
        {
            // Ask the running simulation for the same eye a live frame sends.
            string script=FormattableString.Invariant($"(()=>{{const m=battle,p=m.players.find(u=>u.id==='local'),a=p.x,b=p.z;p.x={x};p.z={z};")+
                "try{return JSON.stringify(m.visionSources(p.team).find(v=>v.kind==='hero'&&v.x===p.x&&v.z===p.z));}finally{p.x=a;p.z=b;}})()";
            var eye=JsonUtility.FromJson<WorldEffect>((string)call.Invoke(match,new object[]{null,script}));
            Check(eye?.sightRadii?.Length==32 && eye.x==x && eye.z==z,"missing or misplaced terrain contour");
            eye.detectR=detect;
            return eye;
        }
        float Alpha(float x,float z)=>fog.GetPixelBilinear(.5f+x/(2*map.halfX),.5f+z/(2*map.halfZ)).a;
        float time=1;
        void Show(params WorldEffect[] eyes)
        {
            if(eyes.Length>0){hero.x=eyes[0].x;hero.z=eyes[0].z;}
            field.Sync(new Snapshot{time=time++,units=new[]{hero},vision=eyes},"A","local");
        }
        void Capture(string name,float x,float z)
        {
            if(output==null)return;
            ReliefSmoke.Capture(camera,output,name,new Vector3(x,1,z),56,0,26,1440,900);
        }

        var lane=new[]{Eye(23,23)};
        Show(lane);
        float diagonal=26/Mathf.Sqrt(2);
        Check(lane[0].sightRadii[4]>=300 && lane[0].sightRadii[12]<=150,"lane too round");
        // Both destinations have a clear line from this spot. The lane, not
        // a circle with masked-off wedges, accounts for the difference.
        Check(visible(23+diagonal,23+diagonal,lane) && !visible(23+diagonal,23-diagonal,lane),"lane and flank at equal distance");
        Check(Alpha(23+diagonal,23+diagonal)<.18f && Alpha(23+diagonal,23-diagonal)>.6f,"terrain mask on open ground");
        Check(visible(23-diagonal,23-diagonal,lane) && visible(23,13,lane),"rear and side sight");
        Capture("lane",23,23);
        if(output!=null)
        {
            Show(Eye(-53,-11));
            Capture("fork",-53,-11);
            Show(Eye(60,60));
            Capture("open",60,60);
            Show(Eye(0,0));
            Capture("bridge",0,0);
            Show(Eye(-42,51));
            Capture("cross",-42,51);
            Show(Eye(-70,30));
            Capture("camp",-70,30);
        }
        var solo=new[]{Eye(0,36)};
        Show(solo);
        Check(Alpha(0,36)<.01f && Alpha(18,41)>.7f && Alpha(-12,36)<.01f,"wall occlusion");
        Check(Alpha(3,40)<.1f && Alpha(6,40)>.35f,"illuminated wall face and shaded far side");
        Check(visible(12,35,solo) && !visible(12,36,solo) && !visible(18,41,solo),"hard line of sight under soft edge");
        Check(Alpha(12,35)>.1f && Alpha(12,36)>Alpha(12,35) && Alpha(12,36)<Alpha(18,41),"wall shadow gradient");
        float west=solo[0].sightRadii[16]*.1f;
        Check(Alpha(1.5f-west,36)>.01f && Alpha(1.5f-west,36)<Alpha(-west,36) &&
            Alpha(-west,36)>.2f && Alpha(-west,36)<.5f && Alpha(-west-6,36)>.7f,"sight range falloff");
        Capture("wall",0,36);
        Show(Eye(0,36,26));
        Check(Alpha(18,41)>.7f && !visible(12,36,new[]{Eye(0,36,26)}),"detection crossed a wall");
        Show(Eye(0,36),Eye(13,36));
        Check(Alpha(18,41)<.01f && visible(12,36,new[]{Eye(0,36),Eye(13,36)}),"allied sight behind wall");
        var union=fog.GetPixels32();
        Show(Eye(13,36),Eye(0,36));
        var reverse=fog.GetPixels32();
        for(int i=0;i<union.Length;i++)Check(union[i].a==reverse[i].a,"source order");

        var outside=new[]{Eye(-9,9)};
        Show(outside);
        Check(Alpha(-14,14)<.55f && !visible(-14,14,outside) && !visible(-21,21,outside),"lit grass leaked sight");
        Check(Alpha(-16,16)>.6f && Alpha(-21,21)>.6f,"brush interior and shadow");
        Capture("river-outside",-10,10);
        var inside=new[]{Eye(-16,16)};
        Show(inside);
        Check(Alpha(-9,9)<.01f && Alpha(-21,21)<.01f && visible(-14,14,inside) && visible(-21,21,inside),"sight from brush");
        Capture("river-inside",-10,10);
        Show(Eye(-9,9,14));
        Check(Alpha(-16,16)<.01f && Alpha(-21,21)>.6f,"bounded detection");
        Show(Eye(-34,21));
        Capture("jungle",-34,21);
        // Extend just the sector behind river grass to isolate detection
        // range from this particular observer's natural sight distance.
        var sweep=new[]{Eye(-34,21,26)};
        for(int i=25;i<=30;i++)sweep[0].sightRadii[i]=300;
        Show(sweep);
        float beyondSweep=Alpha(-17,0);
        Check(!visible(-17,0,sweep),"sweep reached beyond its range");
        sweep[0].detectR=30;
        Show(sweep);
        Check(visible(-17,0,sweep) && beyondSweep>Alpha(-17,0)+.08f,"sweep radius ignored at lane edge");
        Show();
        Check(Array.TrueForAll(fog.GetPixels32(),p=>p.a==0),"spectator view");
        Show(Eye(0,36));
        Check(Alpha(18,41)>.7f,"return to team view");
        var tower=new WorldEffect{x=13,z=36,r=25,kind="tower"};
        Show(Eye(0,36),tower);
        Check(Alpha(18,41)<.01f,"tower sight");
        Show(Eye(0,36));
        Check(Alpha(18,41)>.7f,"destroyed tower kept sight");
        field.SmoothMovement=true;
        field.Sync(new Snapshot{time=time-.9f,units=new[]{hero},vision=new[]{Eye(0,36),tower}},"A","local");
        var advance=(Action<float>)Delegate.CreateDelegate(typeof(Action<float>),field,typeof(Battlefield).GetMethod("AdvanceFog",hidden));
        var stamp=typeof(Battlefield).GetField("fogFadeStart",hidden);
        void Advance(float seconds)=>advance((float)stamp.GetValue(field)+seconds);
        Advance(.05f);
        Check(Alpha(18,41)>.32f && Alpha(18,41)<.42f,"intermediate blend");
        Advance(.085f);
        Check(Alpha(18,41)>.05f && Alpha(18,41)<.17f,"motion should continue until next sight update");
        Advance(.11f);
        Check(Alpha(18,41)<.01f,"finished blend");
        draw(solo,true);
        Advance(.04f);
        Check(Alpha(18,41)>.2f && Alpha(18,41)<.4f,"intermediate return to shadow");
        draw(solo,true);
        Advance(.11f);
        Check(Alpha(18,41)>.7f,"repeated snapshot left a partial shadow");
        field.SmoothMovement=false;
        if(output!=null)
        {
            var crowded=match.Step(720);
            var eyes=crowded.vision;
            draw(eyes,false);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            for(int i=0;i<50;i++)
            {
                foreach(var eye in eyes)if(eye.kind=="hero" || eye.kind=="minion")eye.x+=.14f;
                draw(eyes,false);
            }
            clock.Stop();
            var partial=fog.GetPixels32();
            draw(null,false);
            draw(eyes,false);
            var fresh=fog.GetPixels32();
            for(int i=0;i<fresh.Length;i++)Check(fresh[i].a==partial[i].a,"stale texel after movement");
            Debug.Log("VISION_PROFILE sources="+eyes.Length+" meanMs="+clock.Elapsed.TotalMilliseconds/50);
        }
        Debug.Log("TERRAIN_VISION_PASS contours, walls, brush, detection, allies, spectator, size="+fog.width);
    }
}
