using System;
using AshLan;
using UnityEngine;

public static class FreeCameraSmoke
{
    const float Half=150, Dock=.12f;
    const string Self="free-camera-hero";

    static void Check(bool ok,string reason)
    {
        if(!ok)throw new InvalidOperationException("Free camera: "+reason);
    }

    static Vector2 Ground(Camera camera,float x=.5f,float y=(1+Dock)*.5f)
    {
        var ray=camera.ViewportPointToRay(new Vector3(x,y,0));
        Check(new Plane(Vector3.up,Vector3.zero).Raycast(ray,out var t),"missing ground");
        var p=ray.GetPoint(t);
        return new Vector2(p.x,p.z);
    }

    static void Near(Vector2 actual,Vector2 expected,string reason) =>
        Check(Vector2.Distance(actual,expected)<.002f,reason+" "+actual+" vs "+expected);

    public static void Run()
    {
        var camera=new GameObject("Free camera probe").AddComponent<Camera>();
        camera.aspect=16f/9;
        try
        {
            using var field=new Battlefield(camera,new MapData{half=Half},Texture2D.whiteTexture){SmoothMovement=true};
            void Frame(float t,float x)=>field.Sync(new Snapshot{time=t,units=new[]{
                new Unit{id=Self,kind="hero",hero="chen",team="A",alive=true,hp=100,maxHp=100,
                    speed=10,anim="move",x=x,z=-8}}},"A",Self);
            void Layout()=>field.Viewport(new Rect(0,0,1,1),Dock);

            Check(field.CameraLocked && Mathf.Approximately(field.CameraScale,1),"unexpected defaults");
            Frame(1,12);
            Layout();
            var hero=GameObject.Find(Self).transform;
            Near(Ground(camera),new Vector2(12,-8),"initial center above dock");
            Frame(1.05f,12.5f);
            field.AnimateOperators(1.06f);
            Near(Ground(camera),new Vector2(hero.position.x,-8),"lost the displayed actor during interpolation");

            // Unlock in the middle of a segment, not only at its endpoint.
            var frozen=Ground(camera);
            field.SetCameraLock(false);
            field.AnimateOperators(1.10f);
            Near(Ground(camera),frozen,"unlock jumped to the latest snapshot");
            Frame(1.10f,13);
            field.AnimateOperators(1.12f);
            Layout();
            Near(Ground(camera),frozen,"follow resumed on a new tick");
            field.AnimateOperators(1.18f);
            Check(Mathf.Abs(hero.position.x-13)<.001f,"unlock stopped the actor");

            field.RecenterCamera();
            Check(!field.CameraLocked,"recenter forced follow");
            Near(Ground(camera),new Vector2(13,-8),"recenter missed the actor");
            Frame(1.15f,13.5f);
            field.AnimateOperators(1.25f);
            Near(Ground(camera),new Vector2(13,-8),"recenter did not stay free");

            field.SetCameraLock(true);
            Near(Ground(camera),new Vector2(13.5f,-8),"relock missed the actor");
            var pointer=new Vector2(.81f,.33f);
            field.ZoomCameraAt(pointer,.7f);
            Near(Ground(camera),new Vector2(13.5f,-8),"zoom unlocked the follow camera");
            Check(field.CameraLocked,"zoom disabled follow");
            field.SetCameraScale(1);
            var mini=new Rect(5,5,90,90);
            var focus=field.MinimapPoint(mini,new Vector2(59,41));
            field.LookAtGround(focus.x,focus.z);
            Check(!field.CameraLocked,"map focus kept following");
            Near(Ground(camera),new Vector2(30,30),"map orientation or dock offset");

            var anchor=Ground(camera,pointer.x,pointer.y);
            field.ZoomCameraAt(pointer,.61f);
            Near(Ground(camera,pointer.x,pointer.y),anchor,"free zoom moved the pointer target");
            field.ZoomCameraAt(pointer,1);
            Near(Ground(camera),new Vector2(30,30),"zoom round trip drifted");

            float original=camera.orthographicSize;
            field.SetCameraScale(-1);
            Check(Mathf.Approximately(field.CameraScale,.55f) && camera.orthographicSize<original,"near zoom limit");
            field.SetCameraScale(9);
            Check(Mathf.Approximately(field.CameraScale,1.35f) && camera.orthographicSize>original,"far zoom limit");
            field.SetCameraScale(.8f);
            var destination=Ground(camera,.625f,(1+Dock)*.5f+.1f);
            field.PanCamera(new Vector2(.125f,.1f));
            Near(Ground(camera),destination,"pan ignored tilt, aspect or zoom");

            // Project a known world point into a scaled, offset GUI area, then
            // send the resulting click through the live ground-command path.
            var area=new Rect(31,48,1280,720);
            var world=new Vector3(destination.x-7,0,destination.y+4);
            var uv=camera.WorldToViewportPoint(world);
            var click=new Vector2(area.x+area.width*uv.x,area.y+area.height*(1-uv.y));
            Point picked=null;
            Check(field.IssuePoint(area,click,"A",false,(p,u)=>picked=p,true,true) && picked!=null,"ground click rejected");
            Near(new Vector2(picked.x,picked.z),new Vector2(world.x,world.z),"ground click drifted");

            field.Overview=true;
            Layout();
            field.ZoomCameraAt(pointer,1.1f);
            Check(camera.orthographicSize>original,"overview stayed zoomed in");
            field.Overview=false;
            Layout();
            Check(!field.CameraLocked && Mathf.Approximately(field.CameraScale,.8f),"overview changed mode");
            Near(Ground(camera),destination,"overview forgot the free center");

            foreach(float sign in new[]{-1f,1f})
            {
                field.LookAtGround(sign*1000,-sign*1000);
                field.PanCamera(new Vector2(sign*10,-sign*10));
                var corner=Ground(camera,sign>0?1:0,sign>0?Dock:1);
                Check(Mathf.Abs(corner.x)<=Half+.01f && Mathf.Abs(corner.y)<=Half+.01f,"past map bounds");
                field.ZoomCameraAt(pointer,1.2f);
                var bounded=Ground(camera,sign>0?1:0,sign>0?Dock:1);
                Check(Mathf.Abs(bounded.x)<=Half+.01f && Mathf.Abs(bounded.y)<=Half+.01f,"zoom escaped map bounds");
                var edge=Ground(camera);
                field.PanCamera(new Vector2(-sign*.02f,sign*.02f));
                Check((edge.x-Ground(camera).x)*sign>0,"stuck beyond the clamped edge");
                field.SetCameraScale(.8f);
            }

            Vector2 FramedHero()=>Ground(camera,.45f,1-.59f*(1-Dock));
            field.ConfigurePlayerCamera(true);
            Layout();
            Near(FramedHero(),new Vector2(13.5f,-8),"fixed follow did not reset the free camera");
            float playerSize=camera.orthographicSize;
            field.SetCameraLock(false);
            field.Overview=true;
            field.LookAtGround(-80,80);
            field.SetCameraScale(1.35f);
            field.ZoomCameraAt(pointer,.6f);
            Layout();
            Check(!field.CameraLocked && !field.Overview && Mathf.Approximately(field.CameraScale,.82f) &&
                Mathf.Approximately(camera.orthographicSize,playerSize),"player camera changed zoom or overview");
            Near(Ground(camera),new Vector2(-80,80),"player minimap did not focus");
            field.SetCameraLock(true);
            Near(FramedHero(),new Vector2(13.5f,-8),"release missed hero");
            camera.aspect=32f/9;
            Layout();
            Check(Mathf.Approximately(camera.orthographicSize*2,playerSize),"ultrawide exposed extra map");
            camera.aspect=16f/9;
            Layout();
            Frame(1.20f,14);
            field.AnimateOperators(1.30f);
            Near(FramedHero(),new Vector2(14,-8),"held follow lost the moving hero");
            field.SetCameraLock(false);
            Frame(1.25f,14.5f);
            field.AnimateOperators(1.35f);
            Near(FramedHero(),new Vector2(14,-8),"free view drifted after release");
            field.SetCameraLock(true);
            field.SmoothMovement=false;
            float time=2;
            foreach(float aspect in new[]{4f/3,16f/9,20f/9})
            foreach(float x in new[]{-Half+1,Half-1})
            foreach(float z in new[]{-Half+1,Half-1})
            {
                camera.aspect=aspect;
                field.Sync(new Snapshot{time=time++,units=new[]{
                    new Unit{id=Self,kind="hero",hero="chen",team="A",alive=true,hp=100,maxHp=100,
                        speed=10,anim="idle",x=x,z=z}}},"A",Self);
                Layout();
                Near(FramedHero(),new Vector2(x,z),"edge follow");
                field.LookAtGround(x,z);
                Near(Ground(camera),new Vector2(x,z),"edge inspection");
                field.SetCameraLock(true);
                Near(FramedHero(),new Vector2(x,z),"edge release");
                var sky=new Vector2(x<0?area.x+3:area.xMax-3,area.center.y);
                Check(!field.IssuePoint(area,sky,"A",false,(p,u)=>{},true,true),"horizon accepted ground click");
            }
        }
        finally{UnityEngine.Object.DestroyImmediate(camera.gameObject);}
        Debug.Log("FREE_CAMERA_PASS follow unlock recenter pan zoom ground minimap overview bounds");
    }
}
