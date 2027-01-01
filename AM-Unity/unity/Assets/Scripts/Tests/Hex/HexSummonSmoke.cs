#if UNITY_STANDALONE_WIN
using UnityEngine;
using System;
using System.Collections;
using System.Reflection;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        internal int KnightFrame(string id)
        {
            if(id==null || !actors.TryGetValue(id,out var a) || !a.root.activeSelf || !a.image.enabled)return -1;
            if(a.art!=TideKnightArt || !a.image.sprite || a.sheet?.columns!=24 || a.image.sharedMaterial!=hexSummonMaterial)return -2;
            if((a.lastDrawnRow==2 || a.lastDrawnRow==3) && !a.image.flipX)return -3;
            return a.lastDrawnRow;
        }
    }

    public sealed partial class LanClient
    {
        IEnumerator HexSummonSmoke(string folder)
        {
            string prev=options.hero,team=options.team,map=options.map;
            bool draft=options.draft,record=options.record,training=options.training;
            options.hero="chen";options.team="A";options.map="sanctuary-forest-185";
            options.draft=options.training=options.record=false;
            LaunchHex254();
            float end=Time.realtimeSinceStartup+60;
            while((frontTransition || !hexPanel || !HasOffer(InputCaster()?.hex254)) && Time.realtimeSinceStartup<end)
                yield return null;
            if(!hexPanel){FailSmoke("knight opening "+notice);yield break;}
            ToggleHex(false);
            // Only create the test situation. Movement, target selection, attacks,
            // the last hit, death and removal are all authoritative match steps.
            void Set(string body)
            {
                string js="(()=>{const m=battle,p=m.players.find(v=>v.id==='local'),e=m.players.find(v=>v.team==='E'),k=m.units.find(v=>v.hexKnight206&&v.owner===p.id);"+body+"})()";
                typeof(EmbeddedMatch).GetMethod("Call",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(localMatch,new object[]{null,js});
            }
            Unit Knight()=>Array.Find(localView.units,u=>u.hexKnight206 && u.owner==LocalId);
            Set("m.t=9;p.x=0;p.z=0;p.dest=null;p.path=null;e.bot=false;e.path=null;e.dest=null;m.hexGrant206(p,'UC12');");
            yield return new WaitForSecondsRealtime(.7f);
            var initial=Knight();
            if(initial==null || battlefield.KnightFrame(initial.id)!=0){FailSmoke("knight idle "+initial?.id);yield break;}
            string id=initial.id;
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"60-knight-idle");
            Set("p.x=8;p.z=0;");
            end=Time.realtimeSinceStartup+4;
            while(Knight()!=null && Knight().x-initial.x<2 && Time.realtimeSinceStartup<end)yield return null;
            if(Knight()==null || Knight().x-initial.x<2){FailSmoke("knight follow");yield break;}
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"61-knight-follow");
            Set("p.x=k.x+6.8;e.x=k.x-3;e.z=k.z;e.stun=8;e.buffs={};e.hp=e.maxHp;p.target=null;");
            for(int row=2;row<=3;row++)
            {
                end=Time.realtimeSinceStartup+4;
                while(battlefield.KnightFrame(id)!=row && Time.realtimeSinceStartup<end)yield return null;
                if(battlefield.KnightFrame(id)!=row){FailSmoke("knight action "+row+" anim="+Knight()?.anim+" start="+Knight()?.actionStart);yield break;}
                string kind=row==2?"knightHit":"knightSkillHit";
                while(!Array.Exists(localView.events,x=>x.from==id && x.kind==kind) && Time.realtimeSinceStartup<end)
                    yield return null;
                yield return new WaitForEndOfFrame();SaveFrontFrame(folder,row==2?"62-knight-attack":"63-knight-skill");
                if(!Array.Exists(localView.events,x=>x.from==id && x.kind==kind)){FailSmoke("knight impact "+kind);yield break;}
                if(row==2)Set("k.hexCharges206=4;");
            }
            Set("m.damage(e,k,200000,false,true);");
            yield return new WaitForSecondsRealtime(.44f);
            if(battlefield.KnightFrame(id)!=4){FailSmoke("knight Die row="+battlefield.KnightFrame(id));yield break;}
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"64-knight-die");
            yield return new WaitForSecondsRealtime(1.1f);
            if(battlefield.KnightFrame(id)!=-1 || Knight()?.alive==true){FailSmoke("knight removed");yield break;}
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"65-knight-clear");
            Debug.Log("PORT_KNIGHT_PASS UC12 prepared, follow, hit, charged skill, death and cleanup");
            CloseLocal();
            options.hero=prev;options.team=team;options.map=map;
            options.record=record;options.draft=draft;options.training=training;
            yield return null;
        }
    }
}
#endif
