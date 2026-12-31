#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Windows-only opt-in review, independent of progression and live games.
        void CheckOperatorScaleSmokeArgs()
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-scaleSmoke");
            if(i<0)return;
            if(i+1>=args.Length || args[i+1].StartsWith("-",StringComparison.Ordinal))
            { FailSmoke("-scaleSmoke requires a fresh output folder");return; }
            StartCoroutine(RunSimulationSmoke(ScaleSmoke(args[i+1])));
        }

        IEnumerator ScaleSmoke(string output)
        {
            float until=Time.realtimeSinceStartup+60;
            while(!frontReady && loadFailure==null && Time.realtimeSinceStartup<until)yield return null;
            SimulationCheck(frontReady && frontCatalog?.heroes?.Length==45 && localMatch==null,
                "Scale catalogue "+loadFailure);
            Directory.CreateDirectory(output);
            var ids=Array.ConvertAll(frontCatalog.heroes,h=>h.id);
            var names=Array.ConvertAll(frontCatalog.heroes,h=>h.name);
            SimulationCheck(new HashSet<string>(ids).Count==46 && Array.IndexOf(ids,"duke234")>=0,
                "Scale catalogue duplicates");
            var cam=new GameObject("Operator size review").AddComponent<Camera>();
            cam.enabled=false;
            cam.farClipPlane=500;
            var target=RenderTexture.GetTemporary(1536,1152,24,RenderTextureFormat.ARGB32);
            var image=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            cam.targetTexture=target;
            try
            {
                using var field=new Battlefield(cam,new MapData {half=80},Texture2D.whiteTexture);
                using var poses=new StreamWriter(Path.Combine(output,"poses.csv"),false,Encoding.UTF8);
                using var roster=new StreamWriter(Path.Combine(output,"roster.csv"),false,Encoding.UTF8);
                poses.WriteLine("id,logicalRow,physicalRow,clip,atlasWidth,framePx,pivotX,pivotY,spawnScale,bodyRatio,actionScale,renderSpan,framesChecked");
                roster.WriteLine("group,position,id,name,path,action,captureFrame,baseScaleOrRigHeight,meshProjectedHeight,inkWidthPx,inkHeightPx,inkBottomFromAnchorPx");
                int frames=0;
                for(int group=0;group<5;group++)
                {
                    frames+=field.ReviewScaleGroup(group,ids,names,
                        poses,roster,output,image);
                    poses.Flush();
                    roster.Flush();
                    yield return null;
                }
                SimulationCheck(frames==44*8*24,"Unexpected scale frame total "+frames);
                Debug.Log($"PORT_SCALE_PASS heroes=45 sprites=44 frames={frames} mesh=1 screens=15");
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(target);
                Destroy(image);
                Destroy(cam.gameObject);
            }
        }
    }

    public sealed partial class Battlefield
    {
        const int ReviewLayer=29;
        static readonly string[] ReviewMotion={"Idle","Move","Attack","Q","E","R","Defeat","Pose"};

        static void ScaleRequire(bool ok,string message)
        {
            if(!ok)throw new InvalidDataException("Operator scale "+message);
        }

        static void ReviewSprite(Actor a,int row,int frame,Texture2D atlas,int cell)
        {
            var sprite=a.image.sprite;
            string key=ReviewMotion[row]+"_"+frame;
            if(!sprite || sprite.texture!=atlas || sprite.name!=key)
                throw new InvalidDataException($"{a.art} expected {key} got {sprite?.name} on {sprite?.texture?.name}");
            Rect rect=sprite.rect;
            ScaleRequire(Mathf.Abs(rect.x-frame*cell)<.1f && Mathf.Abs(rect.y-(7-row)*cell)<.1f &&
                Mathf.Abs(rect.width-cell)<.1f && Mathf.Abs(rect.height-cell)<.1f &&
                Mathf.Abs(sprite.pixelsPerUnit-cell)<.01f,a.art+" slice "+key);
            var c=a.sheet.clips[row];
            var anchor=c.scale>0?new Vector2(c.pivotX,c.pivotY):new Vector2(.5f,.03f);
            // Check the actual sliced foot anchor rather than the transparent margin.
            ScaleRequire((sprite.pivot-anchor*cell).sqrMagnitude<.01f,a.art+" pivot "+key);
        }

        // Feed normal travel distances for the walk cycle. DrawPose samples walk
        // from displacement, unlike the other rows which use pose.normalized.
        void ReviewPose(Actor a,int row,int frame,Vector3 at)
        {
            float phase=(frame+.5f)/24;
            a.root.transform.SetPositionAndRotation(at,viewAngle);
            if(row==1 && a.walkDistance>0)
            {
                a.stride=default;
                a.stride.Sample(at-Vector3.right*(phase*a.walkDistance),a.walkDistance,false);
            }
            a.pose=new OperatorMotion.Pose(row,phase);
            DrawPose(a,0);
            int source=a.sheet.rows[row];
            var clip=a.sheet.clips[source];
            float factor=clip.scale>0?clip.scale:1;
            ScaleRequire(a.lastDrawnFrame==frame && a.lastDrawnRow==source &&
                (a.root.transform.localScale-a.baseScale*factor).sqrMagnitude<.000001f &&
                (a.root.transform.position-at).sqrMagnitude<.000001f,
                $"{a.art} row {row} sample {frame} got {a.lastDrawnRow}/{a.lastDrawnFrame}");
        }

        int ReviewSpriteSet(Actor actor,StreamWriter log)
        {
            var sheet=actor.sheet;
            string id=actor.unit.hero;
            ScaleRequire(actor.art==id && actor.image && sheet?.prefab!=null &&
                sheet.columns==24 && sheet.clips?.Length==8 && sheet.prefab.motions.Length==8 &&
                actor.baseScale.x>0 && Mathf.Approximately(actor.baseScale.x,actor.baseScale.y),id+" spawn");
            var texture=Resources.Load<Texture2D>("Actors/"+id);
            ScaleRequire(texture && texture.width%24==0 && texture.height*3==texture.width,id+" atlas");
            float ratio=actor.baseScale.x/sheet.prefab.transform.localScale.x;
            ScaleRequire(Mathf.Abs(ratio-OperatorBodyScale(id))<.0001f,id+" body ratio");
            int cell=texture.width/24;
            for(int row=0;row<8;row++)
            {
                int source=sheet.rows[row];
                ScaleRequire(source==row || (row>=3 && row<=5 && source==2),id+" fallback "+row);
                var track=sheet.prefab.motions[row];
                ScaleRequire(track && track.length>0,id+" motion "+row);
                for(int f=0;f<24;f++)
                {
                    // A missing skill can intentionally show Attack. Also sample
                    // its unused physical strip without changing the alias map.
                    if(source!=row)
                    {
                        track.SampleAnimation(actor.root,SpriteSampleTime(track,(f+.5f)/24));
                        ReviewSprite(actor,row,f,texture,cell);
                        actor.lastDrawnRow=-1;
                    }
                    ReviewPose(actor,row,f,Vector3.zero);
                    ReviewSprite(actor,source,f,texture,cell);
                }
                var c=sheet.clips[source];
                var pivot=actor.image.sprite.pivot/cell;
                log.WriteLine(FormattableString.Invariant($"{id},{row},{source},{ReviewMotion[source]},{texture.width},{cell},{pivot.x:F6},{pivot.y:F6},{actor.baseScale.x:F6},{ratio:F6},{(c.scale>0?c.scale:1):F6},{actor.root.transform.localScale.x:F6},24"));
            }
            return 8*24;
        }

        float ReviewMesh(Actor actor,int row,int frame,Vector3 at)
        {
            var red=actor.red;
            actor.root.transform.position=at;
            string action=row==0?"idle":row==1?"move":"attack";
            red.model.Show(at,camera.transform.rotation,action,(frame+.5f)/24,false);
            var mesh=red.renderer.GetComponent<MeshFilter>().sharedMesh;
            ScaleRequire(red.height>0 && mesh && mesh.vertexCount>0,"duke234 "+action);
            float min=float.PositiveInfinity,max=float.NegativeInfinity;
            foreach(var vertex in mesh.vertices)
            {
                float y=Vector3.Dot(camera.transform.up,red.renderer.transform.TransformPoint(vertex)-at);
                min=Mathf.Min(min,y);
                max=Mathf.Max(max,y);
            }
            ScaleRequire(max-min>6.2f && max-min<6.9f && Mathf.Approximately(BodyHeight(actor),5.75f),
                "duke234 height or anchor "+action);
            return max-min;
        }

        // One orthographic projection for all five 3x3 panels. The camera moves
        // away from the live UI, no per-actor fitting and no rescaling the rig.
        internal int ReviewScaleGroup(int group,string[] ids,string[] names,StreamWriter poses,
            StreamWriter roster,string output,Texture2D image)
        {
            var batch=new Actor[9];
            var heights=new float[9];
            int checkedFrames=0;
            current=new Snapshot {time=1,units=Array.Empty<Unit>()};
            camera.transform.SetPositionAndRotation(-(viewAngle*Vector3.forward)*70,viewAngle);
            camera.orthographicSize=21;
            camera.aspect=4f/3;
            camera.backgroundColor=new Color(.089f,.127f,.15f,1);
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.cullingMask=1<<ReviewLayer;
            var previous=RenderTexture.active;
            try
            {
                for(int i=0;i<9;i++)
                {
                    string id=ids[group*9+i];
                    var unit=new Unit {id="scale-"+id,kind="hero",team="A",hero=id,alive=true,hp=100,maxHp=100,face=1};
                    var actor=batch[i]=Spawn(unit,"A");
                    actor.unit=unit;
                    actor.sortOrder=5;
                    if(id=="duke234")
                    {
                        ScaleRequire(actor.red!=null && actor.red.renderer,"duke234 mesh");
                        actor.red.renderer.gameObject.layer=ReviewLayer;
                    }
                    else
                    {
                        checkedFrames+=ReviewSpriteSet(actor,poses);
                        actor.image.gameObject.layer=ReviewLayer;
                    }
                }
                for(int row=0;row<3;row++)
                {
                    int frame=row==0?0:row==1?6:9;
                    for(int i=0;i<9;i++)
                    {
                        var actor=batch[i];
                        var at=viewAngle*new Vector3((i%3-1)*(56f/3),(1-i/3)*14-3.5f,0);
                        if(actor.red!=null)heights[i]=ReviewMesh(actor,row,frame,at);
                        else ReviewPose(actor,row,frame,at);
                    }
                    camera.Render();
                    RenderTexture.active=camera.targetTexture;
                    image.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                    image.Apply(false,false);
                    RenderTexture.active=previous;
                    var pixels=image.GetPixels32();
                    Color32 bg=pixels[0];
                    File.WriteAllBytes(Path.Combine(output,$"scale-{group+1}-{ReviewMotion[row]}.png"),image.EncodeToPNG());
                    for(int i=0;i<9;i++)
                    {
                        int left=i%3*512,bottom=(2-i/3)*384;
                        int x0=512,x1=-1,y0=384,y1=-1;
                        for(int y=0;y<384;y++)for(int x=0;x<512;x++)
                        {
                            var p=pixels[(y+bottom)*image.width+left+x];
                            if(Math.Abs(p.r-bg.r)+Math.Abs(p.g-bg.g)+Math.Abs(p.b-bg.b)<32)continue;
                            x0=Math.Min(x,x0);x1=Math.Max(x,x1);
                            y0=Math.Min(y,y0);y1=Math.Max(y,y1);
                        }
                        var a=batch[i];
                        string id=a.unit.hero;
                        ScaleRequire(x1>=x0 && y1>=y0,id+" blank "+ReviewMotion[row]);
                        if(id=="duke234")ScaleRequire(y1-y0+1>=170 && y1-y0+1<=187,
                            id+" out of band "+ReviewMotion[row]);
                        string kind=a.red==null?"sprite":"mesh";
                        float scale=a.red==null?a.baseScale.x:a.red.visualHeight;
                        roster.WriteLine(FormattableString.Invariant($"{group+1},{i+1},{id},{names[group*9+i]},{kind},{ReviewMotion[row]},{frame},{scale:F6},{heights[i]:F6},{x1-x0+1},{y1-y0+1},{y0-96}"));
                    }
                }
            }
            finally
            {
                RenderTexture.active=previous;
                foreach(var actor in batch)if(actor!=null)RemoveActor(actor);
            }
            return checkedFrames;
        }
    }
}
#endif
