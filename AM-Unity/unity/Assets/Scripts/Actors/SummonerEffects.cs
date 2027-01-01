using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    public partial class Unit { public int spellFlags; }

    public sealed partial class Battlefield
    {
        internal SpriteRenderer SpellPose(Unit visible)
        {
            if(visible!=null && actors.TryGetValue(visible.id,out var a) && a.image &&
                a.image.enabled && a.image.sprite && a.image.gameObject.activeInHierarchy)return a.image;
            return null;
        }

        // Sample after pose interpolation, without falling back to hidden roster data.
        internal bool SpellPosition(Unit visible,out Vector3 feet)
        {
            if(visible!=null && actors.TryGetValue(visible.id,out var a) && a.root && a.root.activeSelf)
            {
                feet=a.root.transform.position;
                return true;
            }
            feet=default;
            return false;
        }
    }

    internal sealed partial class SkillPresentation
    {
        enum Glyph { Flash, Heal, Ignite, Exhaust, Smite, Ghost, Barrier }
        const int SpellLimit=32, HistorySize=28;
        const string MagicPath="SkillFX/Summoner/";
        const float Spin=Mathf.PI*2;
        sealed class SpellTrace
        {
            internal CombatEvent cast;
            internal SpriteRenderer impression;
            internal Glyph glyph;
            internal string owner;
            internal float length;
            internal Vector2 origin, impact;
            internal bool showOrigin, broken;
            internal float release, hit;
            internal int lastHit;
            internal Vector2 fromHit;
            internal readonly Vector3[] points=new Vector3[HistorySize];
            internal readonly float[] dates=new float[HistorySize];
            internal int samples;
            internal Vector3 velocity;
            internal float lastAdvance;

            internal void Reset(CombatEvent e,Glyph g,float duration,string unit)
            {
                cast=e;glyph=g;owner=unit;length=duration;
                release=hit=lastAdvance=-100;
                fromHit=origin=impact=default;velocity=default;
                lastHit=samples=0;
                broken=showOrigin=false;
            }
            internal void Free()
            {
                cast=null;owner=null;samples=0;impression=null;
            }
        }

        readonly List<SpellTrace> activeSpells=new List<SpellTrace>(SpellLimit);
        readonly Stack<SpellTrace> dormantSpells=new Stack<SpellTrace>(SpellLimit);
        readonly Queue<int> recentSpells=new Queue<int>(64);
        readonly Transform spellParent;
        SummonerBatch groundPaint,airPaint;
        Material crossfire,afterCut;
        readonly SpriteRenderer[] blinkPool=new SpriteRenderer[10];
        readonly MaterialPropertyBlock blinkProps=new MaterialPropertyBlock();
        static readonly int BlinkAtlas=Shader.PropertyToID("_MainTex");
        static readonly int BlinkPhase=Shader.PropertyToID("_Phase");
        float actionScale=1;
        void Shed(SpellTrace row)
        {
            if(!row.impression)return;
            row.impression.enabled=false;
            row.impression.sprite=null;
            row.impression=null;
        }
        void Impression(SpellTrace row,Battlefield field,Unit u,float age)
        {
            if(!row.showOrigin || !u.alive || age>.235f){Shed(row);return;}
            if(!row.impression)
            {
                var renderer=field.SpellPose(u);
                if(!renderer)return;
                foreach(var r in blinkPool)
                {
                    if(r.enabled)continue;
                    r.transform.SetPositionAndRotation(Ground(row.origin),renderer.transform.rotation);
                    r.transform.localScale=renderer.transform.lossyScale;
                    r.sprite=renderer.sprite;r.flipX=renderer.flipX;
                    r.enabled=true;row.impression=r;break;
                }
            }
            if(!row.impression)return;
            row.impression.GetPropertyBlock(blinkProps);
            blinkProps.SetTexture(BlinkAtlas,row.impression.sprite.texture);
            blinkProps.SetFloat(BlinkPhase,age/.235f);
            row.impression.SetPropertyBlock(blinkProps);
        }
        Vector3 horizontal,vertical,eye;

        void WarmSpells()
        {
            if(crossfire)return;
            var shader=Resources.Load<Shader>(MagicPath+"Crossfire");
            var color=Resources.Load<Texture2D>(MagicPath+"Summoner");
            var flow=Resources.Load<Texture2D>(MagicPath+"Flow");
            if(!shader || !color || !flow)throw new InvalidOperationException("Summoner FX resources missing");
            crossfire=new Material(shader){name="Summoner / shared ink",mainTexture=color};
            crossfire.SetTexture("_Flow",flow);
            afterCut=new Material(Resources.Load<Shader>(MagicPath+"Fracture")){name="Summoner / afterimage"};
            for(int i=0;i<blinkPool.Length;i++)
            {
                var r=new GameObject("Flash / retained pose").AddComponent<SpriteRenderer>();
                r.transform.SetParent(spellParent,false);
                r.sharedMaterial=afterCut;r.enabled=false;r.sortingOrder=5710;
                r.receiveShadows=false;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                blinkPool[i]=r;
            }
            groundPaint=new SummonerBatch(spellParent,crossfire,"Summoner / ground",2640,1248);
            airPaint=new SummonerBatch(spellParent,crossfire,"Summoner / action",7460,1280);
            for(int i=0;i<SpellLimit;i++)dormantSpells.Push(new SpellTrace());
        }
        void Retire(int index)
        {
            var trace=activeSpells[index];Shed(trace);trace.Free();
            dormantSpells.Push(trace);activeSpells.RemoveAt(index);
        }
        void ClearSpells()
        {
            while(activeSpells.Count>0)Retire(activeSpells.Count-1);
            recentSpells.Clear();
            groundPaint?.Hide();airPaint?.Hide();
        }
        void DisposeSpells()
        {
            ClearSpells();
            groundPaint?.Dispose();airPaint?.Dispose();
            groundPaint=airPaint=null;
            Battlefield.DestroyOwned(crossfire);crossfire=null;
            foreach(var r in blinkPool)if(r)Battlefield.DestroyOwned(r.gameObject);
            Battlefield.DestroyOwned(afterCut);afterCut=null;
            dormantSpells.Clear();
        }

        static bool Persistent(Glyph g)=>g==Glyph.Barrier || g==Glyph.Ghost || g==Glyph.Exhaust;
        static float Tail(Glyph g)=>g==Glyph.Barrier?.34f:g==Glyph.Exhaust?.30f:.21f;
        static bool ActiveSpell(Unit u,Glyph g)
        {
            // Older replays have no presence bit. Their recorded expiry is authoritative.
            if(g==Glyph.Barrier && u.shield<=0)return false;
            int bit=g==Glyph.Ghost?1:g==Glyph.Barrier?2:4;
            return (u.spellFlags&8)==0 || (u.spellFlags&bit)!=0;
        }
        void ObserveBarrier(SpellTrace trace,Unit u)
        {
            foreach(var hit in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(hit==null || hit.id<=trace.cast.id || hit.id<=trace.lastHit || hit.type!="hit" ||
                   hit.absorbed171<=0 || hit.to!=u.id || hit.time<trace.cast.time ||
                   hit.time>snapshot.time+.001f || hit.time>=trace.cast.time+trace.length)continue;
                trace.lastHit=hit.id;trace.hit=hit.time;
                var source=Visible(hit.from);
                trace.fromHit=source==null?default:new Vector2(source.x-u.x,source.z-u.z);
            }
        }
        void SyncSpells()
        {
            float now=snapshot.time;
            // A reappearing event must not retrigger a cast after death, fog or a seek.
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null||e.type!="summon"||e.id<=0||e.time>now+.025f||recentSpells.Contains(e.id))continue;
                if(recentSpells.Count==64)recentSpells.Dequeue();
                recentSpells.Enqueue(e.id);
                var actor=Visible(e.from);
                if(actor==null)continue;
                Glyph g;float length;
                switch(e.kind)
                {
                    case "flash":g=Glyph.Flash;length=.62f;break;
                    case "heal":g=Glyph.Heal;length=.84f;break;
                    case "ignite":g=Glyph.Ignite;length=.73f;break;
                    case "exhaust":g=Glyph.Exhaust;length=4;break;
                    case "smite":g=Glyph.Smite;length=.72f;break;
                    case "ghost":g=Glyph.Ghost;length=6;break;
                    case "barrier":g=Glyph.Barrier;length=5;break;
                    default:continue;
                }
                bool targeted=g==Glyph.Exhaust || g==Glyph.Ignite || g==Glyph.Smite;
                var unit=targeted?Visible(e.to):actor;
                if(unit==null || now-e.time>=length)continue;
                WarmSpells();
                if(Persistent(g))
                    for(int i=activeSpells.Count-1;i>=0;i--)
                        if(activeSpells[i].owner==unit.id && activeSpells[i].glyph==g)Retire(i);
                if(activeSpells.Count==SpellLimit)Retire(0);
                var row=dormantSpells.Pop();
                row.Reset(e,g,length,unit.id);
                row.impact=targeted?new Vector2(e.tx,e.tz):new Vector2(e.x,e.z);
                if(g==Glyph.Flash)
                {
                    // Never synthesize a hidden blink origin, or use an unconfirmed click.
                    // Only an explicitly disclosed origin is valid. In particular a
                    // guessed "previous" foot would draw the wrong side of a wall.
                    row.origin=new Vector2(e.originX,e.originZ);
                    row.showOrigin=e.team==actor.team && !string.IsNullOrEmpty(e.team);
                    row.showOrigin&=(row.origin-row.impact).sqrMagnitude<101;
                }
                activeSpells.Add(row);
            }
            for(int i=activeSpells.Count-1;i>=0;i--)
            {
                var row=activeSpells[i];var g=row.glyph;
                var u=Visible(row.owner);
                if(u==null){Retire(i);continue;}
                if(!Persistent(g))
                {
                    if(now-row.cast.time>=row.length)Retire(i);
                    continue;
                }
                if(!u.alive){Retire(i);continue;}
                if(row.release<0)
                {
                    if(g==Glyph.Barrier)ObserveBarrier(row,u);
                    if(g==Glyph.Ghost)TrackWind(row,Ground(new Vector2(u.x,u.z)),now);
                    var end=row.cast.time+row.length;
                    if(now>=end-.0001f || !ActiveSpell(u,g))
                    {
                        row.release=Mathf.Min(now,end);
                        row.broken=g==Glyph.Barrier && now<end-.001f && u.shield<=0 && now-row.hit<=.105f;
                    }
                }
                if(row.release>=0 && now-row.release>=Tail(g))Retire(i);
            }
            if(activeSpells.Count==0){groundPaint?.Hide();airPaint?.Hide();}
        }

        // Run after the camera and actor poses have advanced. A trail should follow the
        // rendered feet, including on the two frames between simulation snapshots.
        internal void DrawSpells(float now,Battlefield field)
        {
            if(activeSpells.Count==0||snapshot==null)return;
            horizontal=camera.transform.right;vertical=camera.transform.up;eye=camera.transform.forward;
            groundPaint.Begin();airPaint.Begin();
            // Reduce only ancillary light in a burst of nearby casts. This never
            // decides visibility, changes a telegraph radius or shortens a state.
            actionScale=1;
            if(activeSpells.Count>=3)
            {
                int nearby=0;
                foreach(var track in activeSpells)
                    if(now-track.cast.time<.59f && OnScreen(Ground(track.impact),6))nearby++;
                actionScale=Mathf.Lerp(1,.60f,Ramp(nearby,2,6));
            }
            for(int k=0;k<activeSpells.Count;k++)
            {
                var row=activeSpells[k];float age=now-row.cast.time;
                var g=row.glyph;
                if(age<0 || !Persistent(g)&&age>=row.length)continue;
                var owner=Visible(row.owner);
                if(owner==null)continue;
                float exit=now-(row.release>=0?row.release:row.cast.time+row.length);
                Vector3 p;
                if(Persistent(g))
                {
                    if(!owner.alive || exit>Tail(g) || !field.SpellPosition(owner,out p))continue;
                    p.y+=.10f;
                }
                else p=Ground(row.impact);
                if(!OnScreen(p,g==Glyph.Heal?17:12)){row.samples=0;Shed(row);continue;}
                if(g==Glyph.Flash)Impression(row,field,owner,age);
                switch(g)
                {
                    case Glyph.Flash: Displace(row,p,age);break;
                    case Glyph.Heal: Rescue(row,p,age,field);break;
                    case Glyph.Ignite: Combust(p,age);break;
                    case Glyph.Smite: Lance(p,age);break;
                    case Glyph.Ghost: Slipstream(row,p,age,exit,now);break;
                    case Glyph.Exhaust: Suppress(p,age,exit);break;
                    case Glyph.Barrier: Deploy(row,p,age,exit,now);break;
                }
            }
            groundPaint.Submit();airPaint.Submit();
        }

        static float Ramp(float t,float start,float end)=>Mathf.Clamp01((t-start)/(end-start));
        static float Rise(float t,float end)
        {
            float z=1-Mathf.Clamp01(t/end);return 1-z*z*z;
        }
        static float Fade(float t,float start,float end)
        {
            float z=Ramp(t,start,end);return 1-z*z*(3-2*z);
        }
        static float Snap(float t,float end)
        {
            float a=Mathf.Clamp01(t/end)-1;
            return 1+a*a*(2.62f*a+1.62f);
        }
        static Vector3 PlaneDirection(float phi)=>new Vector3(Mathf.Cos(phi),0,Mathf.Sin(phi));
        Vector3 Lateral(float phi)=>horizontal*Mathf.Cos(phi)+vertical*Mathf.Sin(phi);
        void Sign(int tile,Vector3 p,float width,float h,float opacity,float angle=0,
            float phase=0,float dissolve=0,float wind=0, uint tint=0xffffff)
        {
            if(opacity<.004f || dissolve>=1)return;
            float c=Mathf.Cos(angle),s=Mathf.Sin(angle);
            airPaint.Paint(tile,p,(horizontal*c+vertical*s)*width,(vertical*c-horizontal*s)*h,
                opacity,phase,dissolve,wind,tint);
        }
        void Print(int tile,Vector3 p,float w,float h,float opacity,float rotation=0,
            float phase=0,float erosion=0,float wind=0, uint tint=0xffffff)
        {
            if(opacity<.004f || erosion>=1)return;
            var a=PlaneDirection(rotation);
            groundPaint.Paint(tile,p,a*w,Vector3.Cross(a,Vector3.up)*h,opacity,phase,erosion,wind,tint);
        }
    }
}
