#if UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        public void VerifySkillIndicators(MatchCatalog catalog)
        {
            VerifySkillPreview();
            void Check(bool ok,string stage)
            {
                if(!ok)throw new InvalidOperationException("Skill guide: "+stage);
            }
            SkillFootprint Skill(string hero,int index,float range=0)
            {
                var entry=Array.Find(catalog.heroes,h=>h.id==hero);
                return SkillFootprint.For(new Unit{hero=hero,range=range},index,entry.aim[index]);
            }
            bool Inside(string hero,int index,float x,float z,float length=12)=>
                Skill(hero,index).Contains(new Vector2(x,z),Vector2.right*length,Vector2.right);

            Check(Inside("surtr",1,10,2,10) && !Inside("surtr",1,10,2.01f,10) &&
                !Inside("surtr",1,10.01f,0,10),"Surtr second slash");
            Check(Inside("mlynar",1,4,2,4) && !Inside("mlynar",1,4,2.01f,4) &&
                !Skill("mlynar",1).fixedLength,"Mlynar dash crossing");
            Check(Inside("dionysus",0,14,1.9f,14) && !Inside("dionysus",0,14.01f,0,14) &&
                !Inside("dionysus",0,-.01f,0,14),"Dionysus double wave");
            Check(Inside("chen",0,6,6) && !Inside("chen",0,6,6.1f) && !Inside("chen",0,9.01f,0),"Chen sector");
            Check(Inside("chen",1,12,3.5f) && !Inside("chen",1,12.01f,0) &&
                !Inside("chen",1,-.1f,0) && !Inside("chen",1,8,-3.51f),"flat strip edges");
            Check(Inside("ulpian",0,-2.7f,0) && Inside("ulpian",0,14.69f,0) &&
                !Inside("ulpian",0,14.71f,0) && !Inside("ulpian",0,12,2.71f),"round ends");
            Check(Inside("eyja",1,12,5.39f) && !Inside("eyja",1,12,5.41f),"ground circle");
            Check(Inside("logos",2,-3,6) && !Inside("logos",2,-6,3),"wide sector");
            Check(Inside("texas2",2,12,7.75f) && !Inside("texas2",2,12,7.76f),"landing hit");
            Check(Skill("schwarz",0,27).reach==27 && Skill("schwarz",0,14).reach==20,"extended projectile");
            Check(Skill("exusiai",2).area==SkillArea.Dash && !Inside("exusiai",2,3,0),"dash is not a hit");

            Unit Hero(string id,string team,float x)=>new Unit {id=id,hero="chen",kind="hero",team=team,
                x=x,hp=500,maxHp=1000,alive=true,level=1};
            var me=Hero("local","A",0);
            var ally=Hero("guide-ally","A",7);
            var foe=Hero("guide-foe","E",11);
            var far=Hero("guide-far","E",23);
            Unit Pick(string id,int slot,float x)=>SkillTarget(me,Skill(id,slot),new Vector2(x,0));
            Sync(new Snapshot{time=30,units=new[]{me,ally,foe,far}},"A",me.id);
            Check(Pick("gladiia",2,15)==foe && Pick("gladiia",2,15.1f)==null,"four unit lock tolerance");
            Check(Pick("logos",1,23)==foe,"out of range lock");
            Check(Pick("haruka",0,7)==ally && Pick("haruka",0,11)==me,"shield fallback");
            Check(Pick("exusiai",1,11)==ally,"link priority");
            ally.hp=200;
            var medic=new Unit{hero="saria",kind="hero",alive=true,saria1511=new SariaCharges{charges=2}};
            var drug=SkillFootprint.For(medic,1,null);
            var punch=SkillFootprint.For(medic,2,null);
            Check(drug.area==SkillArea.Aura && drug.reach==11.7f && drug.dual &&
                punch.area==SkillArea.Strip && punch.reach==6 && punch.radius==2.3f,"medic self and punch areas");
            var phase=new CalciumState{phase="brace",reach=12,remaining=.75f};
            medic.saria1511.fist=phase;
            Check(!CalciumState.PreviewArea(medic) && SkillFootprint.For(medic,2,null).reach==12,"charge follows distance");
            phase.phase="drive";
            Check(!CalciumState.PreviewArea(medic),"no second circle during travel");
            foreach(var stateName in new[]{"ready","ground"})
            {
                phase.phase=stateName;
                var area=SkillFootprint.For(medic,2,null);
                Check(CalciumState.PreviewArea(medic) && area.area==SkillArea.Aura && area.dual &&
                    area.reach==14.4f,"calcium preview "+stateName);
            }
            medic.stun=.1f;
            Check(!CalciumState.PreviewArea(medic),"interrupt clears channel preview");
            medic.stun=0;phase.remaining=0;
            Check(!CalciumState.PreviewArea(medic),"timeout clears second cast preview");
            medic.saria1511.fist=null;
            Check(!CalciumState.PreviewArea(medic),"no residual circle after cast");
            var dart=Skill("saria",0);
            Check(dart.area==SkillArea.Strip && dart.fixedLength && dart.dual && !dart.NeedsTarget &&
                Inside("saria",0,13.5f,1.2f,13.5f) && !Inside("saria",0,13.51f,1,13.5f),"injector shape");
            Check(InjectorContact(me,dart,Vector2.right)==ally,"injured ally takes first dart");
            ally.hp=ally.maxHp;
            Check(InjectorContact(me,dart,Vector2.right)==foe && InjectorContact(me,dart,Vector2.left)==null,
                "healthy ally must not block a dart");
            ally.hp=200;
            Sync(new Snapshot{time=31,units=new[]{me,ally,far}},"A",me.id);
            Check(Pick("logos",1,11)==null && Pick("gladiia",2,11)==null,"hidden target");
            var camp=Hero("guide-camp","N",10.8f);
            camp.kind="camp";camp.hero=null;camp.camp="red";
            Sync(new Snapshot{time=32,units=new[]{me,ally,foe,camp}},"A",me.id);
            Check(SummonerTarget(me,"smite",Vector2.zero,null)==camp &&
                SummonerTarget(me,"smite",Vector2.zero,foe)==null,"smite explicit and automatic");
            camp.x=10.82f;
            Check(SummonerTarget(me,"smite",Vector2.zero,camp)==null,"smite range");
            foe.x=12.6f;
            Check(SummonerTarget(me,"ignite",SkillPosition(foe),foe)==foe,"ignite boundary");
            foe.x=12.61f;
            Check(SummonerTarget(me,"exhaust",SkillPosition(foe),foe)!=foe,"exhaust boundary");
            var creep=Hero("low","E",5);
            creep.kind="minion";creep.hero=null;creep.hp=300;
            var healthy=Hero("healthy","E",2);
            healthy.kind="minion";healthy.hero=null;
            foe.x=9;camp.x=7;
            var line=new AimShape{range=10,shape="line"};
            Unit Smart()=>SmartTarget(me,1,line,null);
            Sync(new Snapshot{time=33,units=new[]{me,ally,healthy,creep,camp,foe,far}},"A",me.id);
            Check(Smart()==foe && SmartTarget(me,0,null,"smite")==camp,"hero priority and smite filter");
            Check(SummonerTarget(me,"ignite",SkillPosition(creep),creep)==foe &&
                SmartTarget(me,0,null,"ignite")==foe && SmartTarget(me,0,null,"ignite",camp.id)==null,
                "ignite ignores non-operators under pointer and stale locks");
            foe.x=12.61f;
            Check(SummonerTarget(me,"ignite",SkillPosition(camp),camp)==null &&
                SmartTarget(me,0,null,"ignite")==null && SummonerTarget(me,"exhaust",SkillPosition(camp),camp)==camp,
                "no ignite fallback to lane or jungle");
            foe.x=10.1f;
            Check(Smart()==camp,"neutral over low minion");
            HeroesOnly=true;
            Check(Smart()==null,"heroes only and out of range");
            HeroesOnly=false;
            camp.alive=false;
            Check(Smart()==creep,"dead camp and low minion threshold");
            creep.hp=301;
            Check(Smart()==healthy,"nearest ordinary minion");
            foe.x=5;
            Sync(new Snapshot{time=34,units=new[]{me,ally,far}},"A",me.id);
            Check(Smart()==null && SmartTarget(me,0,null,"flash")==null,"hidden target or manual flash");
            Debug.Log("SMART_CAST_TARGET_PASS priority, threshold, range, visibility, smite, heroes only");
            Check(Skill("talulah",1).angle==100 && Skill("talulah",2).radius==22,"actual counter and rain extent");
            Check(Inside("hellagur",2,6,2) && !Inside("hellagur",2,6,2.01f),"full width vs half width");
            Check(Inside("wang",2,25,13) && !Inside("wang",2,25,13.1f),"board corners");
            me.hero="lee";
            var cards=SkillPaths.For(null,me,0,Vector2.right,Vector2.right*14);
            Check(cards.Count==3 && cards.Contains(new Unit{x=13,z=1.9f}) &&
                !cards.Contains(new Unit{x=13,z=3}) && !cards.Contains(new Unit{x=-.1f}),"three charms");
            var intercept=Hero("front","E",5);
            var back=Hero("rear","E",13);
            var intercepted=SkillPaths.For(new Snapshot{units=new[]{me,back,intercept}},me,0,Vector2.right,Vector2.right*14);
            Check(intercepted.Contains(intercept) && !intercepted.Contains(back) && intercepted[1].end.x==5,"charms stop at front hero");
            me.hero="duke234";
            var frontCreep=new Unit{kind="minion",team="E",x=4,alive=true};
            var column=SkillPaths.For(new Snapshot{units=new[]{me,back,frontCreep,intercept}},me,2,Vector2.right,Vector2.right*32);
            Check(column.stoppedBy==intercept && column.Contains(intercept) && column.Contains(frontCreep) &&
                !column.Contains(back) && column[0].end.x==5,"blood column pierces to first hero");
            intercept.duke234=new DukeState{guardRemaining=.2f};
            column=SkillPaths.For(new Snapshot{units=new[]{me,back,intercept}},me,2,Vector2.right,Vector2.right*32);
            Check(column.stoppedBy==back && !column.Contains(intercept),"immune front hero");
            me.hero="lee";
            var second=Hero("guide-low","A",14);
            second.hp=150;
            var rescue=new AimShape{range=28,shape="circle"};
            Sync(new Snapshot{time=35,units=new[]{me,second,ally,foe}},"A",me.id);
            Check(SmartTarget(me,2,rescue,null)==second,"injured ally priority");
            ally.hp=40;
            Check(SmartTarget(me,2,rescue,null,second.id)==second,"explicit rescue does not switch");
            second.hp=700;
            Check(SmartTarget(me,2,rescue,null,second.id)==null,"Lee 70% cutoff");
            me.hero="skadi";
            me.skillLv=new[]{1,1,3};
            var leap=SkillFootprint.For(me,2,rescue);
            Check(!OperatorTargeting.Locked(me,2) && leap.area==SkillArea.Disk &&
                leap.reach==20 && leap.radius==6.5f,"Skadi ground leap");
            me.hero="swire2";
            Check(CoinHeal(me,14)==me && CoinHeal(me,14,new Vector2(ally.x+2.5f,0))==ally,"coin heal manual or self");
            me.hp=me.maxHp;
            Check(CoinHeal(me,14)==ally && CoinHeal(me,14,onlyId:second.id)==second,"coin heal automatic");
            second.hp=second.maxHp;
            Check(CoinHeal(me,14,new Vector2(second.x,0))==null && CoinHeal(me,14,onlyId:second.id)==null,
                "full-health selection cannot switch to another ally");
            me.hp=500;
            me.hero="cqbw";
            foe.x=9;foe.z=0;
            var grenade=SkillPaths.For(current,me,0,Vector2.right,Vector2.right*18);
            Check(grenade.Count==1 && Mathf.Abs(grenade[0].end.x-7.75f)<.001f &&
                grenade.Contains(foe) && !grenade.Contains(new Unit{x=13}),"grenade blocked by front hero");
            var fan=SkillPaths.For(current,me,2,Vector2.right,Vector2.right*25);
            Check(fan.Count==3 && fan[1].impact.x==9 && Mathf.Abs(fan[0].end.y+7.7254f)<.001f &&
                Mathf.Abs(fan[2].end.y-7.7254f)<.001f,"D12 angles and attached centre");
            Check(Mathf.Abs(Skill("ascln",1).radius-6.3f)<.001f,"Ascalon landing scale");
            Check(Bottles(Vector2.zero,0).count==1 && Bottles(Vector2.zero,4).count==17 &&
                Bottles(Vector2.zero,8).count==17 && Bottles(Vector2.zero,1).Contains(new Vector2(5.3f,0)),
                "coin groups and trigger radius");
            me.hero="magallan";me.trio209=new CompanionState{mode="laser"};
            var drone=new Unit{kind="drone",owner=me.id,mode="laser",team=me.team,z=6};
            var swarm=new Snapshot{trioSummons209=new[]{drone,
                new Unit{kind="drone",owner=me.id,mode="laser",team=me.team,z=13},
                new Unit{kind="drone",owner=me.id,mode="laser",team=me.team,z=4,returning=true}}};
            var beams=SkillPaths.For(swarm,me,2,Vector2.right,Vector2.right*16);
            Check(beams.Count==2 && beams.Contains(new Unit{x=15,z=6.8f}) && !beams.Contains(new Unit{x=16.1f,z=6}) &&
                !beams.Contains(new Unit{x=10,z=2}),"laser origins and finite ends");
            me.hero="chongyue";
            var fist=SkillPaths.For(current,me,0,Vector2.right,Vector2.right*5);
            Check(fist.Contains(new Unit{x=8,z=1.5f}) && !fist.Contains(new Unit{x=4,z=0}) &&
                !fist.Contains(new Unit{x=8.01f,z=0}),"dash is not the fist");
            me.hero="kaltsit";me.kaltsit201=new KaltsitState{petId="pet"};
            var pet=new Unit{id="pet",kind="summon",owner=me.id,role="kaltsit-mon3tr",alive=true,x=1,z=9};
            var dash=SkillPaths.For(new Snapshot{units=new[]{pet,me}},me,1,Vector2.right,new Vector2(5,9));
            Check(dash.fromPet && dash.Contains(new Unit{x=3,z=10}) && !dash.Contains(new Unit{x=3,z=0}),"pet path starts at pet");
            me.hero="chen";
            Debug.Log("SKILL_GEOMETRY_PASS rescue, blade widths, board, charms, drones, fist and Mon3tr");
            var wall=new PathLine{points=new[]{new Point{x=4,z=-1},new Point{x=4,z=1},
                new Point{x=6,z=1},new Point{x=6,z=-1}}};
            skillWalls.Add(new SkillWall(wall));
            try
            {
                Check(Bottles(Vector2.right*5,3).count==0 && Bottles(Vector2.zero,4).count==1 &&
                    Bottles(Vector2.left*2,4).count==5,"whole bottle groups only");
                Check(FlashDestination(Vector2.right*9).x==9 &&
                    SkillClear(FlashDestination(Vector2.right*5)),"flash through and into wall");
                float sweep=SkillLanding(Vector2.zero,Vector2.right*10,false).x;
                Check(Mathf.Abs(sweep-3.2f)<.01f,"stopped before wall");
                var slide=GuestWalk(new Vector2(3.349f,0),new Vector2(.25f,.22f));
                Check(slide.y>.21f && slide.x<=.0011f && slide.x>=0,"guest walk keeps the parallel component");
                Check(SkillLanding(Vector2.zero,Vector2.right*10,true).x==10,"blink over wall");
                Check(SkillLanding(Vector2.zero,Vector2.right*5,true).x<3.4f,"blocked landing");
            }
            finally {skillWalls.RemoveAt(skillWalls.Count-1);}
            var bend=new PathLine{points=new[]{new Point{x=-3,z=-1.5f},new Point{x=0,z=0},
                new Point{x=3,z=0},new Point{x=3,z=3},new Point{x=-3,z=3}}};
            skillWalls.Add(new SkillWall(bend));
            try
            {
                var from=new Vector2(.26f,-.6501f);
                var delta=GuestWalk(from,new Vector2(-.12f,.09f));
                Check(delta.x<-.11f && delta.magnitude<=.15001f && SkillClear(from+delta),
                    "guest walk stalled on an inside bend");
            }
            finally {skillWalls.RemoveAt(skillWalls.Count-1);}
            Debug.Log("SKILL_INDICATOR_PASS edges, lock priority, fog, terrain");
        }
    }
}
#endif
