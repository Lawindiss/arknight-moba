#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static AshLan.Ink124;
using Cue=AshLan.SkillEventRouter.Cue;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Append-only combat event sequence. Never run a synthetic damage or timer simulation.
        struct Story4
        {
            internal CombatEvent e;
            internal Vector3 a,b;
            internal float span;
            internal int seq;
            internal bool extra, lastStrike;
        }
        readonly List<Story4> stories4=new List<Story4>(100);
        // Only attenuate the generic impact when the authored contact was
        // actually submitted this frame. Do not touch a crit or absorbed hit.
        readonly int[] contacts4=new int[48];
        int contactCount4;
        internal bool DrewContact4(int id)
        {
            if(!inkSolo124 || !running4 || FxQuality257D.Level<=0)return false;
            for(int i=0;i<contactCount4;i++)if(contacts4[i]==id)return true;
            return false;
        }
        int last4;
        bool running4;
        bool Own4(CombatEvent e)
        {
            if(e==null||!Ready4(e.hero,e.time)||!string.IsNullOrEmpty(e.hexProjectile206))return false;
            if(e.type=="hit" && e.audioSlot==3 && e.hero!="ascln")return false;
            switch(e.hero){
                case "mudrock":return e.type=="mudrock1512" && (e.action=="guardGain"||e.action=="guardBreak"||e.action=="cast"&&e.slot==0);
                case "typhon":return e.audioSlot==2;
                case "wang":return false;
                default:return true;
            }
        }
        bool Suppressed4(Cue c)
        {
            if(c.hero=="wang" && c.evt?.action=="boardBorn" && Ready4("wang",c.evt.time) &&
               snapshot.boards167!=null && snapshot.boards167.Length>0)return true;
            if(!Own4(c.evt))return false;
            if(c.hero=="nearl2" && c.slot==2 && c.evt.action!="rArrival")return false;
            if(c.hero=="mudrock"||c.hero=="wang"||SkillEventRouter.Warning81(c.evt))return false;
            if(c.hero=="ceobe"&&c.evt.type=="ceobeAxe149w")return false;
            if(c.hero=="swire2" && c.evt.action=="place")return false;
            return true;
        }
        static float Life4(CombatEvent e)
        {
            switch(e.type){
                case "skill":return e.hero=="ascln" && e.slot==2?1.48f:e.hero=="bagpipe" && e.slot==0?1.59f:.87f;
                case "attack":return e.hero=="typhon"?Max(.65f,e.flight40):.48f;
                case "hit":return e.audioSlot==3?.31f:e.hero=="chen"&&e.audioSlot==2?.32f:e.hero=="ceobe"&&e.audioSlot==1?.34f:.53f;
                case "mudrock1512":return e.action=="guardBreak"?.69f:.87f;
                case "jian193":return e.phase=="shiver"?0:e.phase=="rDetonate"?.73f:.58f;
                case "dusk1517":return e.action=="eHit"?.95f:e.action=="qHit"?.68f:0;
                case "gdglow1516":return e.action=="rMark"?.64f:e.action=="ePulse"||e.action=="rPulse"?.50f:0;
                case "v23wave":return .34f;
                case "v23field":return .91f;
                case "v23burst":return .62f;
                case "chen152":return e.action=="slash"?(e.slot==2?(e.final?.42f:.22f):.52f):0;
                case "operator167":return e.action=="rArrival"?1.36f:e.action=="sunBorn"?1.1f:0;
                case "duo149y":return e.action=="dashStart"?Max(.30f,e.duration+e.windup):e.action=="dashEnd"?.54f:e.action=="reloadEnd"?.45f:0;
                case "ceobeShot149w":case "schwarzShot149m":return e.slot==0||e.slot==2?.39f:0;
                case "swire158":return e.action=="explode"?.86f:e.action=="heal"?.89f:e.action=="shot"?.30f:0;
                default:return 0;
            }
        }
        // Never change the artwork in the middle of a visible flight because
        // an asynchronous upload finished. The two sets retain at most one snapshot.
        HashSet<string> defer4=new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> flight4=new HashSet<string>(StringComparer.Ordinal);
        void Defer4(Snapshot view){
            flight4.Clear();
            foreach(var shot in view.flyingProjectiles195??Array.Empty<WorldEffect>()){
                if(shot==null || string.IsNullOrEmpty(shot.id) || !Study4(shot.hero))continue;
                if(defer4.Contains(shot.id) || !Ready4(shot.hero,view.time))flight4.Add(shot.id);
            }
            var temp=defer4;defer4=flight4;flight4=temp;
        }
        void Sync4(Snapshot view)
        {
            running4=false;
            if(!inkSolo124||FxQuality257D.Level<=0){if(stories4.Count>0)Reset4();return;}
            if(view.time<time4 || view.time>time4+1.1f && !float.IsNegativeInfinity(time4))Reset4();
            Track4(view);Ask4(Visible(viewer)?.hero);
            if(view.roster!=null)foreach(var h in view.roster)Ask4(h?.hero);
            foreach(var u in view.units??Array.Empty<Unit>()){
                if(u?.kind!="hero"||!u.alive||!Study4(u.hero))continue;
                Ask4(u.hero);
                if(u.hero=="mudrock" || u.nearlLight258 || u.pulse4>0 || u.power4>0)running4=true;
            }
            if(time4==view.time){running4|=stories4.Count>0;return;}
            Defer4(view);time4=view.time;
            for(int i=stories4.Count-1;i>=0;i--)
                if(view.time-stories4[i].e.time>stories4[i].span)stories4.RemoveAt(i);
            int high=last4;
            foreach(var e in view.events??Array.Empty<CombatEvent>()){
                if(e==null||e.id<=last4 || e.time>view.time+.001f)continue;
                high=Max(high,e.id);
                if(!Own4(e))continue;
                float life=Life4(e);
                if(life<=0||view.time-e.time>=life||string.IsNullOrEmpty(e.from))continue;
                var owner=Visible(e.from);
                if(owner==null||owner.hero!=e.hero)continue;
                bool hit=e.type=="hit",auto=e.type=="attack";
                if(auto&&!e.attackLaunched188)continue;
                if((auto||hit)&&!string.IsNullOrEmpty(e.to)&&Visible(e.to)==null)continue;
                int serial=0;bool additional=false, lastStrike=false;
                if(hit){
                    bool repeated=false;
                    for(int i=stories4.Count-1;i>=0;i--){
                        var old=stories4[i].e;
                        if(old.time<e.time-.0005f)break;
                        if(old.type=="hit" && old.from==e.from && old.audioSlot==e.audioSlot)additional=true;
                        if(old.type=="hit"&&old.to==e.to&&old.from==e.from&&old.audioSlot==e.audioSlot){repeated=true;break;}
                    }
                    if(repeated)continue;
                    if(e.hero=="chen"&&e.audioSlot==2){
                        // One authoritative tick can hit many targets. Do not count victims.
                        foreach(var cut in view.events){
                            if(cut!=null && cut.from==e.from && cut.type=="chen152" && cut.slot==2 &&
                               cut.action=="hit" && cut.to==e.to && Abs(cut.time-e.time)<.001f){
                                serial=Max(cut.tick,0)%Cuts4.Length;
                                lastStrike=cut.final;
                                break;
                            }
                        }
                    }
                }
                var p=Place124(owner);
                var a=auto||hit?p:To4(e.ox,e.oz);
                var b=To4(e.x,e.z);
                if(e.type=="jian193" && e.fromPoint!=null && e.toPoint!=null && e.phase!="qReady"){
                    a=To4(e.fromPoint.x,e.fromPoint.z);b=To4(e.toPoint.x,e.toPoint.z);
                }
                if(e.type=="chen152"){a=p;b=To4(p.x+e.dx*e.range,p.z+e.dz*e.range);}
                if(e.type=="duo149y"&&e.action=="dashStart"||e.type=="schwarzShot149m"||e.type=="ceobeShot149w"){
                    a=To4(e.x,e.z);b=To4(e.tx,e.tz);
                }
                if(e.type=="swire158" && e.action=="shot"){
                    a=p;b=To4(p.x+e.dx*e.range,p.z+e.dz*e.range);
                }
                if(stories4.Count>=108)stories4.RemoveAt(0);
                stories4.Add(new Story4{e=e,a=a,b=b,span=life,seq=serial,extra=additional,lastStrike=lastStrike});
            }
            last4=high;
            running4|=stories4.Count>0;
        }
        void Draw4(float now,float elapsed)
        {
            if(!inkSolo124||FxQuality257D.Level<=0)return;
            cards4=stitches4=contactCount4=0;budget4=FxQuality257D.Level>=2?118:66;
            Stones4();CoinView4(now,elapsed);
            if(!running4)return;
            // New actions of the local player preempt decorative continuations and other lanes.
            for(int phase=0;phase<2;phase++)
            for(int i=stories4.Count-1;i>=0 && room4;i--){
                var entry=stories4[i];var e=entry.e;
                if((e.from==viewer)!=(phase==0))continue;
                float age=now-e.time; if(age<-.001f||age>=entry.span)continue;
                var owner=Visible(e.from);
                if(owner==null||owner.hero!=e.hero||!Ready4(e.hero,e.time))continue;
                bool hit=e.type=="hit";
                if(!hit&&!owner.alive)continue;
                if(!string.IsNullOrEmpty(e.to)&&(hit||e.type=="attack"||e.type=="gdglow1516")&&Visible(e.to)==null)continue;
                if(!OnScreen(entry.b,hit?7:22) && (hit||!OnScreen(entry.a,19)&&!OnScreen(Place124(owner),12)))continue;
                int before=cards4;
                float u=Max(0,age)/entry.span,alpha=e.from==viewer?1:e.to==viewer?.91f:.78f;
                var who=Place124(owner);
                switch(e.hero){
                    case "ascln":Shade4(entry,who,u,alpha);break;
                    case "mudrock":Shatter4(entry,who,u,alpha);break;
                    case "typhon":Quill4(entry,who,u,alpha);break;
                    case "jian":Obsidian4(entry,who,u,alpha);break;
                    case "dusk":Wash4(entry,who,u,alpha);break;
                    case "gdglow":Voltage4(entry,who,u,alpha);break;
                    case "dionysus":Aria4(entry,who,u,alpha);break;
                    case "chen":Chixiao4(entry,who,u,alpha);break;
                    case "nearl2":Sunlance4(entry,who,u,alpha);break;
                    case "bagpipe":Engine4(entry,who,u,alpha);break;
                    case "ceobe":Arsenal4(entry,who,u,alpha);break;
                    case "schwarz":Piercer4(entry,who,u,alpha);break;
                    case "swire2":Gild4(entry,who,u,alpha);break;
                }
                if(hit&&before<cards4&&contactCount4<contacts4.Length)contacts4[contactCount4++]=e.id;
            }
            foreach(var unit in snapshot.units??Array.Empty<Unit>()){
                if(!room4||unit?.kind!="hero" || !unit.alive || !Ready4(unit.hero))continue;
                if(unit.hero!="mudrock" && !unit.nearlLight258 && unit.power4<=elapsed && unit.pulse4<=elapsed)continue;
                var p=Place124(unit);
                if(!OnScreen(p,10))continue;
                int before=cards4;
                if(unit.hero=="mudrock" && unit.mudrock1512?.maxShields>0)Armor4(p,unit,now);
                else if(unit.hero=="nearl2" && unit.nearlLight258)SunAura258(unit,now);
                else if(unit.hero=="ascln")ShadeAura4(p,now,unit.power4,unit.pulse4);
                else if(unit.hero=="dusk")WashAura4(p,now,unit.power4);
                else if(unit.hero=="gdglow")OrbitGlow4(p,unit,now);
                else if(unit.hero=="ceobe")Arming4(p,now);
                else if(unit.hero=="schwarz")Sight4(p,now,unit.power4);
            }
        }
        bool Shot4(WorldEffect shot, Vector2 point,Vector2 axis,float now)
        {
            if(!Ready4(shot.hero) || defer4.Contains(shot.id) || string.IsNullOrEmpty(shot.owner) || !room4)return false;
            if(Visible(shot.owner)?.hero!=shot.hero)return false;
            Vector3 p=Ground(point)+up124*2.24f;
            if(!OnScreen(p,9))return false;
            var d=Aim4(new Vector3(axis.x,0,axis.y));
            float length=Min(7,Vector2.Distance(point,new Vector2(shot.ox,shot.oz)));
            int before=cards4;
            if(shot.hero=="typhon" && shot.slot==2)Arrow4(p,d,length,now);
            else if(shot.hero=="dusk"){
                bool bloom=Visible(shot.owner)?.power4>0;
                Brush4(p,d,length,now,shot.slot==0 || bloom);
                if(bloom && rich4){
                    var tail=p-d*(.54f*length);
                    Place4(79,tail,5.29f,2.91f,Bearing3(d),Hue4(0x30dac3,.74f),Air4-5);
                    Place4(68,p,1.85f,1.86f,now*67,Hue4(0xa8ffee),Air4+1);
                }
            }
            else if(shot.hero=="gdglow")Spark4(p,d,length,now,shot.slot==0);
            else if(shot.hero=="dionysus")EchoShot4(p,d,length,now);
            else if(shot.hero=="ceobe")Catapult4(p,d,length,now,shot.slot);
            else if(shot.hero=="schwarz")Bolt4(p,d,length,shot.slot,now);
            return before<cards4;
        }
    }
}
#endif
