#if UNITY_STANDALONE_WIN
using UnityEngine;
using System;
using System.Collections;

namespace AshLan
{
    public sealed partial class LanClient
    {
        HexSeat254 smokeHexFrame;
        IEnumerator HexPcSmoke(string folder)
        {
            string prev=options.hero,team=options.team,map=options.map;
            bool draft=options.draft,record=options.record,training=options.training;
            options.hero="chen";options.team="A";options.map="sanctuary-forest-185";
            options.draft=options.training=options.record=false;
            LaunchHex254();
            float end=Time.realtimeSinceStartup+60;
            while((frontTransition || !hexPanel || !HasOffer(InputCaster()?.hex254)) && Time.realtimeSinceStartup<end)
                yield return null;
            var h=InputCaster()?.hex254;
            if(localView?.hexMode!=true || !hexPanel || !HasOffer(h) || h.cards.Length!=3 || h.round!=0)
            {FailSmoke("hex opening "+notice);yield break;}
            yield return new WaitForSecondsRealtime(.55f);
            yield return new WaitForEndOfFrame();
            foreach(string id in h.cards)
            {
                var c=HexCatalog254.Get(id);
                if(c==null || !HexCatalog254.Art(c.icon) || !HexCatalog254.Art(HexCatalog254.Grade(c).frame))
                {FailSmoke("hex art "+id);yield break;}
            }
            SaveFrontFrame(folder,"50-hex-offer");
            // Render all catalog entries without changing the live offer, deck or match clock.
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-hexCards254")>=0)
            {
                var cards=HexCatalog254.All;
                if(cards.Length!=63){FailSmoke("hex catalog size");yield break;}
                foreach(var c in cards)HexCatalog254.Art(c.icon);
                yield return new WaitForSecondsRealtime(.45f);
                smokeHexFrame=new HexSeat254{token="ui-only"};
                for(int k=0;k<cards.Length;k+=3)
                {
                    smokeHexFrame.cards=new[]{cards[k].id,cards[k+1].id,cards[k+2].id};
                    foreach(var id in smokeHexFrame.cards)
                    {
                        var c=HexCatalog254.Get(id);
                        var tier=HexCatalog254.Grade(c);
                        if(!HexCatalog254.Art(c.icon) || !HexCatalog254.Art(tier.frame) || !HexCatalog254.Art(tier.badge))
                        { FailSmoke("missing hex art "+id);yield break; }
                    }
                    yield return new WaitForEndOfFrame();
                    SaveFrontFrame(folder,"cards-"+(k/3).ToString("D2"));
                }
                smokeHexFrame=null;
                Debug.Log("PORT_HEX_CATALOG_PASS ui-fixtures=63");
            }
            ToggleHex(true,h.cards[0]);
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"51-hex-details");
            ToggleHex(false);yield return null;yield return null;
            if(hexPanel){FailSmoke("hex cannot minimize");yield break;}
            ToggleHex(true);
            int pick=Array.FindIndex(h.cards,id=>HexCatalog254.Get(id).category!="active");
            if(pick<0)pick=Array.FindIndex(h.cards,id=>id!="S02" && id!="S05");
            string chosen=h.cards[pick];
            if(!ChooseHex(h,pick) || ChooseHex(h,pick)){FailSmoke("hex duplicate");yield break;}
            end=Time.realtimeSinceStartup+4;
            while((hexPanel || !HasHex(InputCaster()?.hex254,chosen)) && Time.realtimeSinceStartup<end)yield return null;
            if(hexPanel || InputCaster()?.hex254?.round!=1 || !HasHex(InputCaster()?.hex254,chosen))
            {FailSmoke("hex confirm "+notice);yield break;}
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"52-hex-strip");
            // Test-only grant to make aimed skills deterministic after the natural selection.
            typeof(EmbeddedMatch).GetMethod("Call",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .Invoke(localMatch,new object[]{null,"(()=>{const p=battle.players.find(p=>p.id==='local');battle.hexGrant206(p,'S02');})()"});
            yield return new WaitForSecondsRealtime(.4f);
            ToggleHex(true);
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"53-hex-slots");
            var me=InputCaster();
            if(!HasHex(me.hex254,"S02"))
            {FailSmoke("hex grants");yield break;}
            HexUse(me,"S02");
            if(aiming!=HexCast || !GroundOnly(aiming,slot) || SkillFootprint.For(me,slot,HexGuide()).radius!=5)
            {FailSmoke("hex aiming");yield break;}
            smokeSkillPointer=battlefield.GroundScreen(DesktopBattleArea(out _),me.x+2,me.z);
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"54-hex-aim");
            smokeSkillPointer=null;
            if(string.IsNullOrEmpty(battlefield.IndicatorHint)){FailSmoke("hex missing indicator");yield break;}
            LocalPoint(new Point{x=me.x+2,z=me.z},null);
            yield return new WaitForSecondsRealtime(.6f);
            if(HexCooldown(InputCaster()?.hex254,"S02")<=0 || aiming!=null)
            {FailSmoke("hex cooldown "+notice);yield break;}
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"55-hex-cast");
            typeof(EmbeddedMatch).GetMethod("Call",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .Invoke(localMatch,new object[]{null,"(()=>{const p=battle.players.find(p=>p.id==='local');battle.hexGrant206(p,'S04');})()"});
            yield return new WaitForSecondsRealtime(.35f);
            me=InputCaster();
            if(!HasHex(me.hex254,"S04") || HasHex(me.hex254,"S02")){FailSmoke("mirror upgrade");yield break;}
            HexUse(me,"S04");
            float tx=me.x+4;
            LocalPoint(new Point{x=tx,z=me.z},null);
            yield return new WaitForSecondsRealtime(.55f);
            if(string.IsNullOrEmpty(InputCaster().hex254.mirrorId)){FailSmoke("hex mirror create "+notice);yield break;}
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"57-hex-mirror");
            HexUse(InputCaster(),"S04");
            yield return new WaitForSecondsRealtime(.4f);
            if(!string.IsNullOrEmpty(InputCaster().hex254.mirrorId) || Mathf.Abs(InputCaster().x-tx)>.4f)
            {FailSmoke("hex swap "+notice);yield break;}
            typeof(EmbeddedMatch).GetMethod("Call",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)
                .Invoke(localMatch,new object[]{null,"(()=>{const p=battle.players.find(p=>p.id==='local');battle.hexGrant206(p,'S05');})()"});
            yield return new WaitForSecondsRealtime(.4f);
            if(!HasHex(InputCaster().hex254,"S05") || HasHex(InputCaster().hex254,"S02"))
            {FailSmoke("hex active upgrade");yield break;}
            HexUse(InputCaster(),"S05");
            yield return new WaitForSecondsRealtime(.6f);
            if(InputCaster()?.hex254?.foxUntil<=localView.time){FailSmoke("hex field "+notice);yield break;}
            yield return new WaitForEndOfFrame();SaveFrontFrame(folder,"56-hex-field");
            HexUse(InputCaster(),"S05");
            yield return new WaitForSecondsRealtime(.3f);
            if(InputCaster().hex254.foxUntil>localView.time){FailSmoke("hex recast");yield break;}
            Debug.Log("PORT_HEX_PASS choice="+chosen+" duplicate=blocked scripted=S02,S04,swap,S05,recast");
            CloseLocal();
            options.hero=prev;options.team=team;options.map=map;
            options.record=record;options.draft=draft;options.training=training;
            yield return null;
        }
    }
}
#endif
