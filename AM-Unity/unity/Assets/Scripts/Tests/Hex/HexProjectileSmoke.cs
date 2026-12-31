#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        internal bool BoundHexShot(string shot,string card) =>
            hexLaunches.TryGetValue(shot,out var e) && e.hexProjectile206==card;
        internal int LiveHexShots=>hexLaunches.Count;
        internal static float ContactShape(string card)=>HexContact(card,0,0).x;
    }

    public sealed partial class Battlefield
    {
        internal bool BoundShot(string shot,string card)=>skills.BoundHexShot(shot,card);
        // Inspect the normal renderers after Sync + Animate. Unrelated hit sparks
        // and weapon textures cannot satisfy the card's shader check.
        internal bool ShotFrame(float shape)=>ShotFrame(shape,null,Vector2.zero);
        internal bool ShotFrame(float shape,Vector2? sample,Vector2 travel)
        {
            var props=new MaterialPropertyBlock();
            foreach(var r in scene.GetComponentsInChildren<MeshRenderer>())
            {
                if(!r.enabled || r.name!="Skill effect" || r.sortingOrder!=BattleEffectPool.ImpactOrder ||
                    !r.sharedMaterial || !r.sharedMaterial.shader.isSupported)continue;
                r.GetPropertyBlock(props);
                if(shape>=0 && !Mathf.Approximately(props.GetVector("_Shape").x,shape))continue;
                if(!sample.HasValue)return true;
                var at=sample.Value;
                var expected=new Vector3(at.x,Height(at.x,at.y)+.32f,at.y)+camera.transform.up*2.52f;
                var actual=r.transform.position;
                if(travel!=Vector2.zero)
                {
                    var forward=Vector3.ProjectOnPlane(new Vector3(travel.x,0,travel.y),camera.transform.forward);
                    if(Vector3.Angle(forward,r.transform.right)>.5f)continue;
                    // The shader's tracer head is offset from the quad centre.
                    actual+=r.transform.right*(.255f*r.transform.localScale.x);
                }
                if(Vector3.Distance(expected,actual)<.02f)return true;
            }
            return false;
        }
        internal bool ShotsCleared()=>skills.LiveHexShots==0 && !ShotFrame(-1);
    }

    public sealed partial class LanClient
    {
        // Give one replacement to each fixture. All attacks, timings, coordinates,
        // enemy visibility and impacts come from the same VM as regular matches.
        IEnumerator HexProjectileSmoke(string folder)
        {
            var output=Path.Combine(folder,"projectiles");
            Directory.CreateDirectory(output);
            HexCatalog254.Load();
            var cards=Array.FindAll(HexCatalog254.All,c=>c.category=="projectile");
            if(cards.Length!=14){FailSmoke("hex projectile catalog");yield break;}
            var heroes=new[]{"exusiai","ceobe","schwarz","typhon","gdglow","eyja","duke234"};
            // Full, non-AI seats isolate the shot. At t=9 an auto-filled bot
            // could already have chosen a global debuff and stunned the runner.
            var observers=new[]{"gladiia","saria","texas2","logos","ulpian","haruka","skadi","talulah"};
            using var match=new EmbeddedMatch();
            var call=typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.Instance|BindingFlags.NonPublic);
            var cam=new GameObject("Projectile playback").AddComponent<Camera>();
            cam.enabled=false;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.farClipPlane=1000;
            const int w=960,h=540;
            var rt=RenderTexture.GetTemporary(w,h,24);
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);
            cam.targetTexture=rt;
            Battlefield field=null;
            void Capture(string file)
            {
                var prior=RenderTexture.active;
                try
                {
                    cam.Render();
                    RenderTexture.active=rt;
                    image.ReadPixels(new Rect(0,0,w,h),0,0,false);
                    image.Apply(false,false);
                    File.WriteAllBytes(Path.Combine(output,file+".png"),image.EncodeToPNG());
                }
                finally {RenderTexture.active=prior;}
            }
            try
            {
                using var csv=new StreamWriter(Path.Combine(output,"samples.csv"));
                csv.WriteLine("card,hero,shot,launch,flight,contact,expired");
                using var motion=new StreamWriter(Path.Combine(output,"moving.csv"));
                motion.WriteLine("card,hero,shot,launch,flight,contact,expired,startX,startZ,flightX,flightZ,hitX,hitZ,endX,endZ");
                for(int test=0;test<cards.Length*2;test++)
                {
                    int index=test%cards.Length;
                    var card=cards[index];
                    bool moving=test>=cards.Length;
                    string hero=heroes[index%heroes.Length];
                    string targetId=moving?"runner":"stationary";
                    int side=index%2==0?-1:1;
                    string placement=moving?"u.x=-10;u.z="+(side*4)+";":"u.x=11;u.z=0;";
                    string tag=card.id+(moving?"-moving":"");
                    var opt=new MatchOptions{hero=hero,map="sanctuary-forest-185",hexMode=true,team="A"};
                    opt.seats=new Seat[10];
                    opt.seats[0]=new Seat{id="local",team="A",hero=hero,dukeTrialUnlocked=true,summons=opt.summons};
                    opt.seats[5]=new Seat{id=targetId,team="E",hero="chen",summons=opt.summons};
                    for(int i=0;i<observers.Length;i++)
                        opt.seats[i<4?i+1:i+2]=new Seat{id="observer"+i,team=i<4?"A":"E",hero=observers[i],summons=opt.summons};
                    var data=match.Begin(opt);
                    if(field==null)
                    {
                        field=new Battlefield(cam,data,Texture2D.whiteTexture);
                        field.Viewport(new Rect(0,0,1,1));
                    }
                    field.ResetPresentation();
                    call.Invoke(match,new object[]{null,
                        "(()=>{const p=battle.players.find(q=>q.id==='local'),u=battle.players.find(q=>q.id==='"+targetId+"');"+
                        "battle.t=9;p.x=0;p.z=0;p.cd=0;"+placement+"u.bot=false;"+
                        "if(!battle.hexGrant206(p,'"+card.id+"'))throw Error('grant');})()"});
                    var frame=match.Step(0);
                    field.PrepareCamera(frame,"local");
                    field.Sync(frame,"A","local");
                    if(!match.Order(new BattleOrder{type="attack",target=targetId}.CommandJson()))
                    {FailSmoke("hex attack "+tag);yield break;}
                    yield return null;
                    string shot=null;
                    float start=-1,mid=-1,hit=-1;
                    Vector2 origin=default,previousTarget=default,flight=default,contact=default,end=default;
                    WorldEffect previousShot=null;
                    for(int tick=0;tick<25;tick++)
                    {
                        frame=match.Step(1);
                        field.Sync(frame,"A","local");
                        field.AnimateOperators(frame.time+.045f);
                        var target=Array.Find(frame.units,u=>u.id==targetId);
                        if(target==null){FailSmoke("hex target lost "+tag);yield break;}
                        end=new Vector2(target.x,target.z);
                        foreach(var ev in frame.events)
                        {
                            if(ev.from!="local" || ev.to!=targetId)continue;
                            if(shot==null && ev.type=="attack" && ev.hexProjectile206==card.id)
                            {
                                shot=ev.projectile195Id;start=ev.time;origin=end;
                                // Turn across the shot only once the weapon has fired.
                                if(moving && !match.RemoteOrder(targetId,new BattleOrder{type="move",z=-side}))
                                {FailSmoke("hex move rejected "+tag);yield break;}
                            }
                            if(ev.type=="hex206" && ev.kind=="projectileHit" && ev.cardId==card.id)
                            {hit=ev.time;contact=new Vector2(ev.x,ev.z);}
                        }
                        if(moving && shot!=null && hit<0)
                        {
                            var q=Array.Find(frame.flyingProjectiles195??Array.Empty<WorldEffect>(),v=>v.id==shot);
                            if(q==null){FailSmoke("hex lost flight "+tag);yield break;}
                            var pos=new Vector2(q.x,q.z);
                            if(previousShot!=null)
                            {
                                var step=pos-new Vector2(previousShot.x,previousShot.z);
                                if(step.x>=0 || !field.ShotFrame(19,pos,step))
                                {FailSmoke("hex heading or head position "+tag+" "+frame.time);yield break;}
                            }
                            previousShot=q;
                            if(mid<0)flight=pos;
                        }
                        if(shot!=null && hit<0 && mid<0 && frame.time-start>.09f)
                        {
                            if(!field.BoundShot(shot,card.id) || !field.ShotFrame(19))
                            {FailSmoke("hex visual flight "+tag);yield break;}
                            mid=frame.time;
                            Capture(tag+"-flight");
                            yield return null;
                        }
                        if(hit<0){previousTarget=end;continue;}
                        if(mid<0 || field.BoundShot(shot,card.id) || !field.ShotFrame(SkillPresentation.ContactShape(card.id)))
                        {FailSmoke("hex visual hit "+tag);yield break;}
                        // Damage resolves before movement within this tick. Anchor
                        // the burst to the impact event, never chase the next pose.
                        if(moving && ((origin.y-end.y)*side<1 || Vector2.Distance(previousTarget,contact)>.02f ||
                            !field.ShotFrame(SkillPresentation.ContactShape(card.id),contact,Vector2.zero)))
                        {FailSmoke("hex moving impact "+tag+" "+contact+" "+previousTarget);yield break;}
                        Capture(tag+"-hit");
                        break;
                    }
                    if(hit<0){FailSmoke("hex visual missing contact "+tag);yield break;}
                    frame=match.Step(8);
                    field.Sync(frame,"A","local");
                    field.AnimateOperators(frame.time+.045f);
                    if(!field.ShotsCleared()){FailSmoke("hex stale flight "+tag);yield break;}
                    string row=FormattableString.Invariant($"{card.id},{hero},{shot},{start:F2},{mid:F2},{hit:F2},{frame.time:F2}");
                    if(moving)motion.WriteLine(row+FormattableString.Invariant($",{origin.x:F3},{origin.y:F3},{flight.x:F3},{flight.y:F3},{contact.x:F3},{contact.y:F3},{end.x:F3},{end.y:F3}"));
                    else csv.WriteLine(row);
                    yield return null;
                }
            }
            finally
            {
                field?.Dispose();
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(image);
                UnityEngine.Object.Destroy(cam.gameObject);
            }
            Debug.Log("PORT_HEX_SHOTS_PASS cards=14 heroes=7 flight=14 impact=14 cleared=14");
            Debug.Log("PORT_HEX_MOVING_PASS cards=14 heroes=7 left=14 north=7 south=7 heading=14 impact=14 cleared=14");
        }
    }
}
#endif
