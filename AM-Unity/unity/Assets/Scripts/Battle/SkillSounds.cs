using System;
using System.Collections.Generic;

namespace AshLan
{
    public partial class CombatEvent
    {
        public string form, owner, group, orbId;
        public int serial;
        public bool clone, last;
    }

    sealed partial class BattleMedia
    {
        readonly Dictionary<string,Dictionary<string,string>> eventAudio=new Dictionary<string,Dictionary<string,string>>();
        static readonly string[] AmiyaCast={"q","e","r"};

        // All three banks follow the source game's authoritative phase events.
        // Reuse the same distance and concurrency limits as Jian and Texas.
        void RouteSkillSound(string hero,Dictionary<string,string> bank,Unit actor,CombatEvent e)
        {
            void Play(string key,float level,float x,float z,string cast=null)
            {
                if(!bank.TryGetValue(key,out var path))return;
                float gain=Gain(x,z);
                if(gain>0)PlayOperatorClip(e,path,gain*level,cast);
            }
            if(hero=="amiya")
            {
                string form=string.IsNullOrEmpty(e.form)?actor.amiya1512?.form??"caster":e.form;
                int slot=e.audioSlot;
                string sound;
                float volume=.2f;
                bool own=false;
                if(e.type=="attack" && !e.silent)
                {
                    sound=slot==2?"rAttack":slot==0 && form=="guard"?"qAttack":"a";
                    volume=.3f;own=true;
                }
                else if(e.type=="amiya1512")
                {
                    switch(e.action)
                    {
                        case "attackHit":sound=slot==2?"rHit":slot==1 && form=="caster"?"eHit":"hit";break;
                        case "cast":
                            if(slot<0 || slot>=3)return;
                            sound=AmiyaCast[slot];volume=.4f;own=true;break;
                        case "slash":sound=e.last?"rFinish":"rSlash";break;
                        case "heal":case "pulse":sound="heal";break;
                        case "shiftBegin":sound="shift";volume=.4f;own=true;break;
                        default:return;
                    }
                }
                else return;
                Play(form+"_"+sound,volume,own?actor.x:e.x,own?actor.z:e.z);
                return;
            }

            if(hero=="theresis")
            {
                string sound,cast;
                float level;
                switch(e.type)
                {
                    case "theresisQ" when e.phase=="hit":
                        bool shade=e.clone || actor.kind=="theresisClone";
                        sound=shade?"shadeHit":"qHit";cast=e.castId;level=shade?.19f:.28f;break;
                    case "theresisE" when e.phase=="orbLaunch" || e.phase=="orbHit" || e.phase=="orbEnd" && e.reason=="range":
                        sound=e.phase=="orbEnd"?"orbReach":e.phase;cast=e.orbId;
                        level=e.phase=="orbLaunch"?.43f:.28f;break;
                    case "theresisR" when e.phase=="cloneSpawn" || e.phase=="cloneEnd" && e.reason=="defeated":
                        sound=e.phase=="cloneSpawn"?"shadeBorn":"shadeDead";cast=e.group;
                        level=e.phase=="cloneSpawn"?.34f:.28f;break;
                    default:return;
                }
                // The three shades share a cast. One contact layer is enough.
                var owner=string.IsNullOrEmpty(e.owner)?e.from:e.owner;
                if(!string.IsNullOrEmpty(cast) && !Remember((owner,cast,0,sound,0)))return;
                Play(sound,level,e.x,e.z);
                return;
            }

            if(e.type=="attack" && !e.silent)
            {
                units.TryGetValue(e.to??"",out var target);
                if(actor.viviana196?.eRemaining>0 && target?.kind!="tower" && target?.kind!="base")return;
                Play(actor.viviana196?.enlightenedRemaining>0?"p_atk_lghtnswrd_s":"p_atk_lghtnswrd_n",.32f,actor.x,actor.z);
            }
            if(e.type=="hit" && e.audioSlot<0 && (e.n>0 || e.absorbed171>0) &&
                units.TryGetValue(e.to??"",out var basic))
                Play("p_imp_lghtnswrd_n",.27f,basic.x,basic.z);
            if(e.type!="viviana196")return;

            string phaseId=string.IsNullOrEmpty(e.castId)?e.life+"-"+e.serial:e.castId;
            bool First(string key)=>Remember((actor.id,phaseId,e.life,key,0));
            void Contact(string sound,float level,bool once=false)
            {
                var target=VisibleContact(e.hitTargets);
                if(target!=null && (!once || First(sound)))Play(sound,level,target.x,target.z);
            }
            string charge="viviana-charge-"+e.life;
            switch(e.phase)
            {
                case "qCast":Play("p_atk_shdswrd_dcast",.34f,e.x,e.z);break;
                case "qHit":
                    Play("p_atk_shdswrd_drel",e.final?.35f:.25f,e.x,e.z);
                    Contact("p_imp_shdswrd_d",.29f);break;
                case "eCast":
                    if(First("eCast"))Play("b_char_atkboost",.28f,e.x,e.z);
                    break;
                case "eAttack":
                    if(First("eAttack"))Play("p_atk_dblswrd_h",.34f,e.x,e.z);
                    Contact("p_imp_dblswrd_h",.29f,true);
                    break;
                case "rCharge":Play("p_atk_shdswrd_dcast",.26f,e.x,e.z,charge);break;
                case "rRelease":
                    StopCast(actor.id,charge);
                    Play("p_atk_lghtnswrd_s",.38f,e.x,e.z);break;
                case "rImpact":Contact("p_imp_lghtnswrd_s",.35f);break;
                case "shieldStart":Play("p_skill_vvshield",.3f,e.x,e.z);break;
                case "rEnd":StopCast(actor.id,charge);break;
            }
        }
    }
}
