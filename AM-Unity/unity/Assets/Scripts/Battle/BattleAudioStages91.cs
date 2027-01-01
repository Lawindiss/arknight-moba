#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;

namespace AshLan
{
    public partial class CombatEvent
    {
        // Already present on the local public event. Never derive these from current form alone.
        public bool isQ1517, isR1517, nearlR167, nearlQ167, healing1512, active, aiming;
        public int tick, segment;
        public float flight40;
        public string objectId;
        [Serializable] public sealed class MeleeAudio91 { public string primary; public int seq; }
        public MeleeAudio91 melee1519;
    }

    sealed partial class BattleMedia
    {
        readonly Dictionary<string,float> hammerUntil91=new Dictionary<string,float>();

        // Retain only windups actually observed in this seat. A fresh frame with just an
        // attack state must not synthesize any prior sound when unmuting or priming.
        readonly List<CombatEvent> swings91=new List<CombatEvent>(2);

        void ObserveSwing91(CombatEvent e)
        {
            for(int i=swings91.Count-1;i>=0;i--)
            {
                var pending=swings91[i];
                if(pending.from==e.from && (pending.attack188Id==e.attack188Id || e.type=="attackWindup188"))
                    swings91.RemoveAt(i);
            }
            if(e.type=="attackWindup188")swings91.Add(e);
            if(e.type=="attackCancel188")
                for(int i=activeCues.Count-1;i>=0;i--)
                {
                    var v=activeCues[i];
                    if(v.owner==e.from && v.hero=="theresis" && v.cue=="attackSwing" && v.swing91==e.attack188Id)StopCue(i);
                }
        }

        void TickSwings91()
        {
            for(int i=swings91.Count-1;i>=0;i--)
            {
                var e=swings91[i];
                if(units.TryGetValue(e.from,out var u) && u.hero=="theresis" && u.alive &&
                   (string.IsNullOrEmpty(e.to) || units.ContainsKey(e.to)))
                {
                    var a=u.attack188;
                    if(a!=null && a.phase=="windup" && a.id==e.attack188Id && a.launchAt>a.startedAt && clock<=a.launchAt+.12f)
                    {
                        if(clock<a.launchAt-(a.launchAt-a.startedAt)*.55f)continue;
                        // Same owner, number and cue as RegentCue. The launch fallback is idempotent.
                        Cue(e,"theresis","attackSwing",u,u.x,u.z,.07f,number:a.id,linked:true);
                    }
                }
                swings91.RemoveAt(i);
            }
        }

        // Only a visible, living owner can carry an observed rise into later attacks.
        void PruneStages91(bool live)
        {
            if(!live){hammerUntil91.Clear();swings91.Clear();return;}
            if(hammerUntil91.Count==0)return;
            string expired;
            do {
                expired=null;
                foreach(var pair in hammerUntil91)
                    if(pair.Value<=clock || !units.TryGetValue(pair.Key,out var u) || u.hero!="mudrock" || !u.alive)
                    { expired=pair.Key;break; }
                if(expired!=null)hammerUntil91.Remove(expired);
            } while(expired!=null);
        }

        static bool SameCast91(Snapshot view,CombatEvent e,string type,string action)
        {
            foreach(var x in view.events)
                if(x!=null && !x.silent && x.from==e.from && x.type==type && Math.Abs(x.time-e.time)<.001f &&
                   (action==null?x.audioSlot==e.audioSlot:x.action==action))return true;
            return false;
        }

        // Reuse BattleMedia's bounded voices, timestamps and battle-level controls.
        // Replace an older tail of this actor's exact sound rather than dropping a new stroke.
        void Stage91(Unit u,CombatEvent e,string name,float gap=.065f,float scale=1f,float delay=0,
                     float limit=0,bool linked=false,string tag=null,string follow=null,bool origin=false)
        {
            if(name==null || !stages91.TryGetValue(u.hero,out var bank) || !bank.TryGetValue(name,out var row))return;
            float x=origin?u.x:e.x,z=origin?u.z:e.z;
            if(!(Gain(x,z)>0))return;
            if(throttles.TryGetValue((u.id,row.path,name),out float prior) && e.time-prior<gap)return;
            int first=-1,voices=0;
            for(int i=0;i<activeCues.Count;i++)
            {
                var v=activeCues[i];
                if(v.owner!=u.id || v.hero!=u.hero || v.cue!=name)continue;
                if(tag!=null && v.tag91==tag)return;
                if(first<0)first=i;
                ++voices;
            }
            if(voices>=3 && !linked)StopCue(first);
            Cue(e,u.hero,name,u,x,z,gap,identity:tag,delay:delay,limit:limit,linked:linked,
                level:scale,stage91:row,tag91:tag,follow91:follow);
        }

        bool StageEvent91(CombatEvent e,Unit u,Snapshot view)
        {
            if(u==null || u.kind!="hero" || string.IsNullOrEmpty(u.hero))return false;
            string h=u.hero;
            bool phased=stages91.ContainsKey(h);
            if(!u.alive || e.silent || e.time>clock+.1f)return phased;
            if(!string.IsNullOrEmpty(e.to) && !units.ContainsKey(e.to))return phased;

            // Public same-frame proof of transfer. Never play births on an arbitrary borrowed hero.
            if(e.type=="duke234" && h!="duke234" && (e.action=="amber" || e.action=="spawn") &&
               !string.IsNullOrEmpty(e.to) && units.TryGetValue(e.to,out var born) && born.alive &&
               born.kind==(e.action=="amber"?"amber234":"spawn234") && born.team==u.team && born.ownerId==u.id &&
               SameCast91(view,e,"duke234","take"))
            {
                CourtSound(e,u,view,born);
                return true;
            }
            if(!string.IsNullOrEmpty(e.hero) && e.hero!=h)return false;
            string a=e.action,t=e.type;
            int s=e.audioSlot;
            if(h=="theresis" && e.attack188Id>0 && (t=="attackWindup188" || t=="attackCancel188" || t=="attack"))
                ObserveSwing91(e);
            if(h=="viviana" && t=="hit" && s<0 && e.attackLaunched188 && e.attack188Id>0 && e.n>0 &&
               e.damageType160=="physical" && u.viviana196?.eRemaining>0 && !string.IsNullOrEmpty(e.to) &&
               units.TryGetValue(e.to,out var victim) && victim.kind!="tower" && victim.kind!="base")
            {
                // The physical basic and the E art strike have different hit messages and files.
                Cue(e,h,"hit",u,e.x,e.z,number:e.attack188Id);
                return true;
            }
            if(h=="ines" && t=="hit" && s==1 && e.n>0 && SameCast91(view,e,"inesCast149",null))
            {
                Cue(e,h,"inesEH",u,e.x,e.z,level:.875f);
                return true;
            }
            if(h=="talulah" && t=="talulah202" && e.phase=="rCancel")
            {
                CancelCue(u.id,h,"rCast");
                return true;
            }
            if(!phased)return false;
            // Suppress the common hit only when this family owns a specialized delivery below.
            if(t=="hit" && s<0)
            {
                if((e.n>0 || e.absorbed171>0) && !string.IsNullOrEmpty(e.to))
                {
                    switch(h)
                    {
                        case "bagpipe":case "chen":case "swire2":case "mudrock":
                            // In the old melee contact pass only the primary victim sounds.
                            if(e.melee1519!=null && e.melee1519.seq>0 && e.to==e.melee1519.primary)
                                Stage91(u,e,h=="mudrock" && hammerUntil91.ContainsKey(u.id)?"rHit":"hit");
                            break;
                        case "nearl2":return false;
                    }
                }
                return true;
            }
            if(t=="attack")
            {
                switch(h)
                {
                    case "schwarz":return s==2;  // paired schwarzShot149m
                    case "ceobe":return s==1;    // paired ceobeShot149w
                    case "mudrock":
                        if(!hammerUntil91.ContainsKey(u.id))return false;
                        Stage91(u,e,"rAttack",origin:true);return true;
                    case "nearl2":
                        if(e.nearlR167){Stage91(u,e,"atk_goldspear_h",origin:true);return true;}
                        if(e.nearlQ167){Shot(ClipAt(assets[h].audio,1),e,"attack",u.x,u.z);return true;}
                        break;
                    case "dusk":
                        if(!e.isQ1517 && !e.isR1517)return false;
                        Stage91(u,e,e.isQ1517?"q":"rAttack",.10f,origin:true);return true;
                    // These impacts were scheduled by the shot, never by an unrelated hit packet.
                    case "cqbw":case "silence2":
                        if(!e.healing1512 && !string.IsNullOrEmpty(e.to))
                        {
                            float dx=e.x-u.x,dz=e.z-u.z;
                            float flight=e.flight40>0?e.flight40:h=="cqbw"?Math.Max(.12f,(float)Math.Sqrt(dx*dx+dz*dz)/40f):.28f;
                            float remaining=flight-Math.Max(0f,clock-e.time);
                            if(remaining>=-.1f)Stage91(u,e,"hit",delay:Math.Max(0f,remaining),linked:true,follow:e.to);
                        }
                        break;
                }
                return false;
            }
            if(t=="skill")return s==2 && (h=="ceobe" || h=="nearl2");
            switch(h)
            {
                case "schwarz":
                    if(t=="schwarzShot149m" && (e.aiming || s==2))Stage91(u,e,"RA",origin:true);
                    if(t=="schwarzHit149m")Stage91(u,e,e.aiming || s==2?"RH":s==0?"QH":"AH");
                    break;
                case "ceobe":
                    if(t=="ceobeWindup149w" && s==2)
                    {
                        if(!e.active)CancelCue(u.id,h,"RWindup");
                        else Stage91(u,e,"RWindup",limit:e.duration,linked:true,origin:true);
                    }
                    if(t=="ceobeShot149w" && (s==1 || s==2))
                    {
                        if(s==2)CancelCue(u.id,h,"RWindup");
                        Stage91(u,e,s==1?"EA":"R",origin:true);
                    }
                    if(t=="ceobeHit149w" && s<=2)Stage91(u,e,s==2?"RH":s==1?"EAH":s==0?"QH":"AH");
                    break;
                case "bagpipe":case "haruka":
                    if(t!="duo149y")return false;
                    if(a=="hit")Stage91(u,e,s<0?"hit":s==1?"eh":s==2?"rh":null,
                        scale:s<0 && h=="bagpipe"?.30f/.34f:s==1 && h=="haruka"?.30f/.40f:1f);
                    if(a=="trapBreak" && h=="haruka")Stage91(u,e,"eh");
                    break;
                case "chen":
                    if(t!="chen152")return false;
                    if(a=="hit" && s==0)Stage91(u,e,"qh");
                    if(a=="slash" && s==2)
                    {
                        if(e.tick==0)Stage91(u,e,"rh",origin:true);
                        if(e.final)Stage91(u,e,"rend");
                    }
                    break;
                case "swire2":
                    if(t!="swire158")return false;
                    if(a=="heal")Stage91(u,e,"qh");
                    else if(a=="explode")Stage91(u,e,"eh");
                    else if(a=="shot")Stage91(u,e,"throw",origin:true);
                    else if(a=="coinHit")Stage91(u,e,"rh");
                    else if((a=="end" || a=="cancel") && s==2)Stage91(u,e,"end",origin:true);
                    break;
                case "mudrock":
                    if(t!="mudrock1512")return false;
                    if(a=="hammer")Stage91(u,e,"hit",scale:.35f/.36f,origin:true);
                    if(a=="rise")
                    {
                        if(e.duration>0)hammerUntil91[u.id]=e.time+e.duration;
                        Stage91(u,e,"rise",origin:true);
                    }
                    break;
                case "cqbw":
                    if(t!="cqbw1514" || string.IsNullOrEmpty(e.objectId))return false;
                    if(a=="attach" && s==2 && !string.IsNullOrEmpty(e.to))
                        Stage91(u,e,"rAttach",0,limit:e.duration,linked:true,tag:e.objectId,follow:e.to);
                    if(a=="explode" || a=="remove" || a=="cancel")
                    {
                        for(int i=activeCues.Count-1;i>=0;i--)
                            if(activeCues[i].owner==u.id && activeCues[i].cue=="rAttach" && activeCues[i].tag91==e.objectId)StopCue(i);
                        if(a=="explode" && s>=0 && s<=2)
                            Stage91(u,e,s==0?"qHit":s==1?"eHit":"rHit",0,tag:e.objectId);
                    }
                    break;
                case "gdglow":
                    if(t!="gdglow1516")return false;
                    if(a=="basicHit")Stage91(u,e,"hit",.12f);
                    else if(a=="passive")Stage91(u,e,"passive",.18f);
                    else if(a=="ePulse")Stage91(u,e,"eHit",.45f);
                    else if(a=="rPulse")Stage91(u,e,"rPulse",.45f);
                    else if(a=="rEnd")Stage91(u,e,"rEnd",.50f,origin:true);
                    break;
                case "dusk":
                    if(t!="dusk1517")return false;
                    if(a=="qHit")Stage91(u,e,"qHit",.12f,e.segment==0?1f:.22f/.35f);
                    if(a=="eHit")Stage91(u,e,"eHit",.15f);
                    if(a=="basicHit")Stage91(u,e,e.isR1517?"rHit":"hit",.10f);
                    break;
                case "nearl2":
                    if(t!="operator167")return false;
                    if(a=="qHit" && s==0)Stage91(u,e,"imp_goldspear_s");
                    if(a=="sunBorn" && s==1)Stage91(u,e,"skill_goldspearset");
                    if(a=="rArrival" && s==2)Stage91(u,e,"skill_goldspearboost",origin:true);
                    if(a=="rCharge" && e.slot==2){Stage91(u,e,"atk_goldspear_h",scale:.88f,origin:true);return true;}
                    if(a=="rChargeEnd" && e.slot==2){Stage91(u,e,"imp_goldspear_s",scale:.68f,origin:true);return true;}
                    break;
            }
            return false;
        }

        static readonly Dictionary<string, Dictionary<string, BattleCue>> stages91 =
            new Dictionary<string, Dictionary<string, BattleCue>>
        {
            ["schwarz"]=new Dictionary<string, BattleCue>
            {
                ["AH"]=new BattleCue("Audio/c630d915fc2aef3c3857099c0fd10563c8867472eade6df1684cb2dda7bb3c9a", 0.38f),
                ["QH"]=new BattleCue("Audio/79f3a3a51e0f073bf5bad2f8d013f834837e168b858830204d35d5428fb00d2f", 0.38f),
                ["RA"]=new BattleCue("Audio/dd02539ac66c1d9dd592bbc74974d2bad3ee044abb4f601c72443b37c0f8e1e2", 0.52f),
                ["RH"]=new BattleCue("Audio/c0b33a11cf999cf28226acfd112c4e64a6785d01c3b266417547002418b20066", 0.38f),
            },
            ["ceobe"]=new Dictionary<string, BattleCue>
            {
                ["AH"]=new BattleCue("Audio/d59f61da212d547d4ca541ebc0f7c7913ae5ea3cea4ef3ffa663c50d2be8c4e0", 0.45f),
                ["QH"]=new BattleCue("Audio/15d826543febcab8d7d067c38b22a59f1459b74e117ce52844a4f9c9065a68c3", 0.45f),
                ["EA"]=new BattleCue("Audio/c5ca5abccbc3a9ec846c52cf7f2f46da2d292056d7a30fbe1c8c2812f7642d95", 0.34f),
                ["EAH"]=new BattleCue("Audio/540083f445f34c296c4d0ae08c35fb149d005c16da992ea7205b2d7605917faf", 0.28f),
                ["RWindup"]=new BattleCue("Audio/4641e248fc82559fff26f092322d4bef3d914bb703ec5e4976362a2b2107e0d9", 0.55f),
                ["R"]=new BattleCue("Audio/4b5ad9f0274f83e246d58d801d00efa625ee8c372a0c818c2f3c10188c4886ef", 0.62f),
                ["RH"]=new BattleCue("Audio/cc0a398e01071768f42617870589b33594cafd4a2eec5f4d2979464f74e50653", 0.45f),
            },
            ["bagpipe"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/4aad24f18d18891908b1bb4f5f618e0f73d25778490170d5149e0f850b502142", 0.34f),
                ["eh"]=new BattleCue("Audio/3e4b7e8fa2961328392958199b1e8d00d6be14baf4b94f75c62aa82cea5cb017", 0.3f),
                ["rh"]=new BattleCue("Audio/d8cf97d15eacfce24c87f2a6e88a23c8e542459a6c452880216b554b8735491d", 0.3f),
            },
            ["haruka"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/b383fe2d76e17ab42ba12f966947405649c504f8dae136efb51304c607e0e38e", 0.3f),
                ["eh"]=new BattleCue("Audio/9cc179c4b521faab2a584f30593f493306fe52328516989a8c18e7df3e105c2a", 0.4f),
                ["rh"]=new BattleCue("Audio/71baae528ef792fce45f9b9c41f1760396b1bc3c7bf7c4cd6c3250a6b0a6c1e9", 0.3f),
            },
            ["chen"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/51ec8e740a6a6c7a5f3f5f9cc1ffcb16411cb8feea79f258462e42554352b90e", 0.3f),
                ["qh"]=new BattleCue("Audio/ea78c8c5e0f6360f5e1d5e9973f26f79423f33f64c5db8c53406fdba56fd5dc9", 0.4f),
                ["rh"]=new BattleCue("Audio/260b31419bd7dce175accc27c1ef1ab6b80fddfc276c83a2282cc2f63bc21782", 0.5f),
                ["rend"]=new BattleCue("Audio/28141841802dd544b906b9562229dfb7eb52c869979e7bee79cf8b55ff30265d", 0.58f),
            },
            ["swire2"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/260414bcfc46adaa3d839dd52c89cc850a25e7db5d552dd5e72492ee1aabf00e", 0.3f),
                ["qh"]=new BattleCue("Audio/5fd4eb2721aa9304c731eb5c4e808469fbf4bd9de6d13c4c565acd1ea9874dfb", 0.35f),
                ["eh"]=new BattleCue("Audio/7f5d23d5fa4d9e2ac01c2bf9fcd07a5ceb09b8689ce516bd7d4028701c437829", 0.22f),
                ["throw"]=new BattleCue("Audio/56d3e639eec63547e2fc5f543e9d68e995bf775a515c97b0185ba4db73c3d041", 0.27f),
                ["rh"]=new BattleCue("Audio/7097de3bdbae8df5db48cfb9c38277e7d707c3c184364c7b37c1e4a33909d714", 0.25f),
                ["end"]=new BattleCue("Audio/404acfae3a10ebc9398a891b296807d5fbf958a689aa986c7f4e72516890300e", 0.2f),
            },
            ["silence2"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/68caf6129a8503027fb214febe15eb63884049b47ff86fe2c25e55cb4e5bd533", 0.25f),
            },
            ["mudrock"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/1c3a26c532ee07d0166beeb10d7f38ab63c06eb7b67d40035c1a20d1a977344e", 0.36f),
                ["rise"]=new BattleCue("Audio/6add0024b2210fb4d4a244ebf3733ae76630ff529ce6eb828cb23833d7fa9601", 0.45f),
                ["rAttack"]=new BattleCue("Audio/80daf912e9281300a365a597b2ffd9ee0f5c76bc097184ebace7138022765243", 0.35f),
                ["rHit"]=new BattleCue("Audio/8f2e4e29f374e691519e32aaa6cccf060fa7ae5272aa2f2f51dd631b43252218", 0.36f),
            },
            ["cqbw"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/475dd67f357757e45ed290b4415a68131b27bea91bb2486d426033ce1e00b82c", 0.32f),
                ["qHit"]=new BattleCue("Audio/475dd67f357757e45ed290b4415a68131b27bea91bb2486d426033ce1e00b82c", 0.5f),
                ["eHit"]=new BattleCue("Audio/846ffc7378d1c6356311020147a5fb710ab17771eafcaf66b0ee9c1ead7acdf6", 0.5f),
                ["rAttach"]=new BattleCue("Audio/475b1299160c7e5f21dc911faac9a5eab26a361dffb383f99cbb17e72a6d1db0", 0.4f),
                ["rHit"]=new BattleCue("Audio/846ffc7378d1c6356311020147a5fb710ab17771eafcaf66b0ee9c1ead7acdf6", 0.5f),
            },
            ["gdglow"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/819bdef3ab915b718051093aeba6473bbae8830963e69507d03f558c7015dcbf", 0.28f),
                ["eHit"]=new BattleCue("Audio/794d05b90d49705493f1750e28ead6ea764e9994e18befa74500dff2b5fbdb38", 0.18f),
                ["passive"]=new BattleCue("Audio/02c932449b20a4cd0aae866c302c1c2fd1e4335654076d5aed218c334dc9bf05", 0.3f),
                ["rPulse"]=new BattleCue("Audio/db91d764b1b2242b9f00202d86788f8b45f0065231493554455db7e3b00d9578", 0.28f),
                ["rEnd"]=new BattleCue("Audio/77583c9dd1daddde0ba6f4414a7e547812203e7a2c60cdb30578191fa91febdc", 0.28f),
            },
            ["dusk"]=new Dictionary<string, BattleCue>
            {
                ["hit"]=new BattleCue("Audio/738b331ee802f3f0a7627c698ffcd37d1c253475b34808d4f2a5ee874c152569", 0.33f),
                ["q"]=new BattleCue("Audio/110b9b074c56a7a4665f0f464aa7bc67046fc37567cfc3c4cc2584f2c38bb8cf", 0.4f),
                ["qHit"]=new BattleCue("Audio/e0459a34d40cf9815670570d7cc056a00a122bb32a073eddb7a3efddc7bc6fce", 0.35f),
                ["eHit"]=new BattleCue("Audio/b55040e9d065a1fc662108fc791867479fb2e281495ba2a8f8e71ebd5dfffaf1", 0.45f),
                ["rAttack"]=new BattleCue("Audio/b8875e3b9939755193ed327ba7dbeb2eaba356c053633f7ecf56505baafe21eb", 0.4f),
                ["rHit"]=new BattleCue("Audio/c79359d81f1c54894064b28ab2cbad8cdb370884e48d1b6f306cdec79366ebf2", 0.33f),
            },
            ["nearl2"]=new Dictionary<string, BattleCue>
            {
                ["imp_goldspear_s"]=new BattleCue("Audio/529d6005a22887fdd1e14e8e42ed37d65f71ad4238c6d2cc72ee002cdf4e1c17", 0.25f),
                ["skill_goldspearset"]=new BattleCue("Audio/0cd382275ec25dce5b6cf1acd5bbebb9a2b736b7d9f41abb84e8f70c1fc432f3", 0.4f),
                ["atk_goldspear_h"]=new BattleCue("Audio/f2aeecef34c4addbcc48748fc2817801d9ed1fbf86b3515a343229abbc000093", 0.4f),
                ["skill_goldspearboost"]=new BattleCue("Audio/609dbb5ded43503fc10588089500f799f3b6d2e69a5cb8e0199dcb490a03a9fb", 0.55f),
            },
        };
    }
}
#endif
