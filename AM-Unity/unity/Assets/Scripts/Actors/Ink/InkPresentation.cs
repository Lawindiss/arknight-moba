#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;
#if !UNITY_EDITOR
using static AshLan.Ink124;
#endif

namespace AshLan
{
    // These fields already exist on the visible view. Do not consult the match,
    // reconstruct unseen targets or add a second combat clock.
    public partial class CombatEvent { public bool enhanced,burst; public string fieldOwner,projectileId; }

#if !UNITY_EDITOR
    internal sealed partial class SkillPresentation
    {
        const float Tau124=Mathf.PI*2;
        sealed class Script124
        {
            public Unit caster;
            public int life;
            public bool qBright,eBright;
            public float qStart,eStart,rStart;
        }
        readonly Dictionary<string,Script124> scripts124=new Dictionary<string,Script124>(4);
        readonly List<CombatEvent> seals124=new List<CombatEvent>(16);
        // The desktop projection includes confirmed decay events, but not the private status table.
        readonly List<CombatEvent> decay124=new List<CombatEvent>(12);
        bool inkSolo124,hasInk124;
        int priorEvent124;
        Texture2D pigment124;
        Strokes124 low124,high124;
        Vector3 right124,up124;
        Vector3 Place124(Unit u)=>Ground(new Vector2(u.x,u.z));
        static bool Evolved124(Unit u,int slot)=>u?.logos195?.evolved is bool[] a && a.Length>slot && a[slot];
        void PrepareInk124(string hero)
        {
            if(hero=="logos")LoadScripts();
            if(hero=="eyja")PrepareStreams125();
            if(pigment124 || (hero!=null && hero!="logos" && !IsVolley257(hero) && hero!="eyja" && hero!="talulah" && hero!="skadi"))return;
            pigment124=Strokes124.Palette();
            low124=new Strokes124("Ink | range planes");
            high124=new Strokes124("Ink | live strokes");
        }
        void ClearInk124()
        {
            inkSolo124=hasInk124=false;
            priorEvent124=0;ClearSpring125();ClearVolley257();
            scripts124.Clear();seals124.Clear();decay124.Clear();
            dawnStates124.Clear();
            low124?.Clear();high124?.Clear();
        }
        void DisposeInk124()
        {
            low124?.Dispose();high124?.Dispose();
            low124=high124=null;
            if(pigment124)Battlefield.DestroyOwned(pigment124);
            pigment124=null;
            ReleaseStreams125();ReleaseScripts();triedScripts=false;
        }
        void SyncInk124(bool local)
        {
            if(!local || string.IsNullOrEmpty(viewer))
            {
                if(inkSolo124)ClearInk124();
                hasInk124=false;
                SyncSpring125(snapshot.time);
                return;
            }
            inkSolo124=true;
            if(!pigment124)PrepareInk124(null);
            hasInk124=false;
            BeginVolley257();
            float now=snapshot.time;
            foreach(var k in scripts124.Values)k.caster=null;
            foreach(var u in snapshot.units??Array.Empty<Unit>())
            {
                if(u==null || !u.alive || string.IsNullOrEmpty(u.id))continue;
                if(u.kind!="hero")continue;
                if(IsVolley257(u.hero)){PrepareInk124(u.hero);WatchVolley257(u,now);continue;}
                if(u.hero!="logos" || u.logos195==null)continue;
                PrepareInk124(u.hero);
                var state=u.logos195;
                if(!scripts124.TryGetValue(u.id,out var k) || k.life!=state.life)
                    scripts124[u.id]=k=new Script124{life=state.life,qStart=now,eStart=now,rStart=now};
                k.caster=u;
                if(!state.Qactive){k.qBright=false;k.qStart=now;}
                if(!state.Eactive){k.eBright=false;k.eStart=now;}
                if(!state.Ractive)k.rStart=now;
                hasInk124|=state.Qactive || state.Eactive || state.Ractive;
            }
            int high=priorEvent124;
            foreach(var e in snapshot.events??Array.Empty<CombatEvent>())
            {
                if(e==null || e.id<=priorEvent124 || e.time>now+.0001f)continue;
                high=Math.Max(high,e.id);
                if(IsVolley257(e.hero))Event257(e,now);
                if(e.type=="logos195projectileClear")
                {
                    // A visible projectile may leave a final fleck at its last
                    // public position. Do not manufacture trails through fog.
                    if(e.fieldOwner!=null && scripts124.TryGetValue(e.fieldOwner,out var caster) &&
                        caster.caster!=null && !string.IsNullOrEmpty(e.projectileId) && lastShots!=null &&
                        Visible(e.from)!=null)
                        foreach(var s in lastShots)
                            if(s.id==e.projectileId && s.owner==e.from && s.team!=caster.caster.team)
                            {AddSeal124(e);break;}
                    continue;
                }
                if(string.IsNullOrEmpty(e.from) || !scripts124.TryGetValue(e.from,out var k) ||
                    k.caster==null || e.life!=k.life)continue;
                switch(e.type)
                {
                    case "logos195qCast":k.qBright=e.enhanced;k.qStart=e.time;break;
                    case "logos195qShot":k.qBright=e.enhanced;break;
                    case "logos195eCast":k.eBright=e.enhanced;k.eStart=e.time;break;
                    case "logos195eTick":k.eBright=e.enhanced;break;
                    case "logos195rCast":k.rStart=e.time;break;
                    case "logos195decay":
                        if(string.IsNullOrEmpty(e.to))break;
                        for(int i=decay124.Count-1;i>=0;i--)
                            if(decay124[i].from==e.from && decay124[i].to==e.to)decay124.RemoveAt(i);
                        if(e.burst)AddSeal124(e);
                        else if(e.stacks>0 && Visible(e.to)?.alive==true)
                        {
                            if(decay124.Count>=48)decay124.RemoveAt(0);
                            decay124.Add(e);
                        }
                        break;
                    case "logos195evolve":case "logos195qEnd":case "logos195eEnd":case "logos195rEnd":
                        AddSeal124(e);break;
                }
            }
            priorEvent124=high;
            hasInk124|=PruneVolley257(now);
            for(int i=seals124.Count-1;i>=0;i--)
            {
                var e=seals124[i];
                bool cleared=e.type=="logos195projectileClear";
                if(now-e.time>=SealTime124(e) || !scripts124.TryGetValue(cleared?e.fieldOwner:e.from,out var k) ||
                   k.caster==null || (cleared?Visible(e.from)==null:k.life!=e.life) || (e.burst && Visible(e.to)==null))
                    seals124.RemoveAt(i);
            }
            for(int i=decay124.Count-1;i>=0;i--)
            {
                var e=decay124[i];
                if(now-e.time>=4 || Visible(e.to)?.alive!=true || !scripts124.TryGetValue(e.from,out var k) ||
                    k.caster==null || e.life!=k.life)decay124.RemoveAt(i);
            }
            hasInk124|=seals124.Count>0 || decay124.Count>0;
            SyncSpring125(now);
        }
        static float SealTime124(CombatEvent e)=>e.type=="logos195evolve"?.65f:e.burst?.32f:.24f;
        void AddSeal124(CombatEvent e)
        {
            if(seals124.Count>=32)seals124.RemoveAt(0);
            seals124.Add(e);
        }
        bool hunterInk;
        void BeginInk124()
        {
            hunterInk=snapshot?.typhonFields?.Length>0;
            if(!inkSolo124 && !springActive125 && !hunterInk)return;
            if(hunterInk && !pigment124)PrepareInk124("typhon");
            low124?.Clear();high124?.Clear();
            ornament257=0;
            right124=camera.transform.right;up124=camera.transform.up;
        }
        void FlushInk124(float now,float elapsed)
        {
            if(!inkSolo124 && !springActive125 && !hunterInk)return;
            if(inkSolo124)DrawDawnState124(now);
            if(!pigment124)return;
            if(springActive125)DrawSpring125(now);
            DrawVolley257(now);
            if(hunterInk)DrawHunterFields(now);
            if(hasInk124)
            {
                foreach(var k in scripts124.Values)
                {
                    var u=k.caster;
                    if(u==null)continue;
                    var lg=u.logos195;
                    Vector3 p=Place124(u);
                    if(lg.Qactive && OnScreen(p,8))
                    {
                        if(haveScripts)ScriptAura(0,p,u,now-k.qStart);
                        Mantle124(k,p,now);
                    }
                    if(lg.Eactive && lg.Eremaining>elapsed && !string.IsNullOrEmpty(lg.ETarget))
                    {
                        var enemy=Visible(lg.ETarget);
                        if(enemy?.alive==true && enemy.kind=="hero" && enemy.team!=u.team && OnScreen(p,26))
                        {
                            if(haveScripts)
                            {
                                ScriptAura(1,p,u,now-k.eStart);
                            }
                            Chain124(k,p,Place124(enemy),now);
                        }
                        continue;
                    }
                    var f=lg.field;
                    if(lg.Ractive && lg.Rremaining>elapsed && f!=null && f.owner==u.id &&
                        f.team==u.team && f.life==lg.life && f.expires>now && f.rad>0 && f.rad<64 &&
                        f.arc>0 && f.arc<=360 && OnScreen(p,f.rad+4))
                    {
                        if(haveScripts)ScriptAura(2,p,u,now-k.rStart);
                        Scriptorium124(k,f,now);
                    }
                }
                foreach(var e in seals124)
                {
                    float age=now-e.time;
                    if(age>=0 && age<SealTime124(e))Seal124(e,age/SealTime124(e));
                }
                foreach(var e in decay124)
                {
                    if(now-e.time>=4)continue;
                    var u=Visible(e.to);
                    if(u?.alive!=true)continue;
                    var feet=Place124(u);
                    // Separate hostile and allied stacks on neutral objectives.
                    if(scripts124[e.from].caster.team!=team)feet-=up124*.58f;
                    if(OnScreen(feet,3))Decay124(feet,Mathf.Min(5,e.stacks));
                }
            }
            low124.Submit(pool,pigment124,-24);
            high124.Submit(pool,pigment124,BattleEffectPool.ImpactOrder-1);
        }

        static bool IsQuill124(WorldEffect shot)=>shot.hero=="logos" &&
            shot.id?.StartsWith("logos195-q-",StringComparison.Ordinal)==true;
        bool InkCue124(Burst b,float age)
        {
            var c=b.cue;
            if(c.hero=="eyja" && c.slot==2 && (Visible(c.from)?.spring125!=null||springActive125))return true;
            if(c.hero!="logos" || (uint)c.slot>2)return false;
            PrepareInk124(c.hero);
            float t=Mathf.Clamp01(age/b.length);
            if(!scripts124.TryGetValue(c.from,out var k) || k.caster==null)return true;
            if(c.hit)
            {
                var p=Ground(c.target);
                if(!OnScreen(p,7))return true;
                if(haveScripts)
                {
                    float size=c.slot==2?1.29f:c.slot==1?1.14f:1;
                    ScriptTile(3+c.slot,p+up124*2.14f,t*24,size,1-Mathf.SmoothStep(0,1,(t-.72f)/.28f));
                }
                else InkHit124(p,c.slot,t,k);
            }
            else if(OnScreen(Place124(k.caster),8))ScriptStart(b,Place124(k.caster),t);
            return true;
        }
    }
#endif
}
#endif
