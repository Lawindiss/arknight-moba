#if UNITY_EDITOR
using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        public void VerifySkillIndicators(MatchCatalog catalog)
        {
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
            Check(Pick("saria",0,0)==ally,"lowest health");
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
            var wall=new PathLine{points=new[]{new Point{x=4,z=-1},new Point{x=4,z=1},
                new Point{x=6,z=1},new Point{x=6,z=-1}}};
            skillWalls.Add(new SkillWall(wall));
            try
            {
                Check(FlashDestination(Vector2.right*9).x==9 &&
                    SkillClear(FlashDestination(Vector2.right*5)),"flash through and into wall");
                float sweep=SkillLanding(Vector2.zero,Vector2.right*10,false).x;
                Check(Mathf.Abs(sweep-3.2f)<.01f,"stopped before wall");
                Check(SkillLanding(Vector2.zero,Vector2.right*10,true).x==10,"blink over wall");
                Check(SkillLanding(Vector2.zero,Vector2.right*5,true).x<3.4f,"blocked landing");
            }
            finally {skillWalls.RemoveAt(skillWalls.Count-1);}
            Debug.Log("SKILL_INDICATOR_PASS edges, lock priority, fog, terrain");
        }
    }
}
#endif
