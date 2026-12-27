#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Exercise the ordinary room path. Inject only the key-down edge,
        // preserving the same routing, scheduled orders and projected snapshots.
        IEnumerator TalulahKeysSmoke(string folder)
        {
            string previous=controlScheme;
            bool wasTraining=options.training;
            void Press(KeyCode key,bool learn=false)=>ReadSkillBindings(learn,code=>code==key);
            string Keys(string id,bool mouse)
            {
                string result="";
                for(int i=0;i<FourthSkill.Count(id);i++)result+=FourthSkill.KeyChar(id,mouse,FourthSkill.DisplaySlot(id,i));
                return result;
            }
            if(Keys("talulah",false)!="Q ER" || Keys("talulah",true)!="QWER" ||
               Keys("ulpian",false)!="QER" || Keys("ulpian",true)!="QWE" ||
               Keys("chongyue",false)!="Q ER" || Keys("chongyue",true)!="QWER" ||
               Keys("crownslayer",false)!="Q ER" || Keys("crownslayer",true)!="QWER" ||
               FourthSkill.FollowKey("ulpian",false)!=KeyCode.Space)
            {FailSmoke("operator key map");yield break;}
            try
            {
                options.hero="talulah";options.training=false;options.trial=false;
                controlScheme="ark";
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"15-talu-profile");
                LaunchDeployment(false);
                float until=Time.realtimeSinceStartup+60;
                while((frontTransition || localView==null) && Time.realtimeSinceStartup<until)yield return null;
                var me=InputCaster();
                if(me?.hero!="talulah" || FourthSkill.Rank(me)!=1 || me.points!=1 ||
                    me.skillLv==null || Array.Exists(me.skillLv,r=>r!=0) || BattleFollowKey!=KeyCode.F1)
                {FailSmoke("Talulah initial ranks "+notice);yield break;}
                var layout=TouchLayout(new Rect(0,0,Screen.width/InterfaceScale,Screen.height/InterfaceScale));
                for(int i=0;i<4;i++)
                {
                    var buttons=new MobileTouchState();
                    var tap=new[]{new BattleTouch(41,TouchPhase.Began,layout.Skill(i).center)};
                    if(buttons.Read(layout,tap,1,false,4,true,true)!=MobileAction.Aim || buttons.Slot!=i)
                    {FailSmoke("Talulah touch slot "+i);yield break;}
                    if(i==3)continue;
                    buttons.Reset();
                    tap[0]=new BattleTouch(42,TouchPhase.Began,layout.Learn(i).center);
                    if(buttons.Read(layout,tap,1,false,4,true,true)!=MobileAction.Learn || buttons.Slot!=i)
                    {FailSmoke("Talulah touch upgrade "+i);yield break;}
                }
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"16-talu-prts");
                touchLayoutSmoke=true;
                yield return null;
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"17-talu-touch");
                touchLayoutSmoke=false;
                controlScheme="lol";
                yield return null;
                if(BattleFollowKey!=KeyCode.Space){FailSmoke("Talulah LOL camera");yield break;}
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"18-talu-lol");
                Press(KeyCode.E);
                if(aiming!="skill" || slot!=3){FailSmoke("Talulah E command");yield break;}
                DismissDesktopAim(Time.frameCount);
                controlScheme="ark";
                Press(KeyCode.E,true);
                Press(KeyCode.C);
                yield return null;
                if(InputCaster()?.points!=1 || aiming!=null){FailSmoke("Talulah E auto-rank");yield break;}
                Press(KeyCode.Space,true);
                until=Time.realtimeSinceStartup+5;
                while(InputCaster()?.skillLv[1]==0 && Time.realtimeSinceStartup<until)yield return null;
                if(InputCaster()?.skillLv[1]!=1 || InputCaster()?.points!=0)
                {FailSmoke("Talulah Ctrl+Space did not spend one point");yield break;}
                Press(KeyCode.Space);
                until=Time.realtimeSinceStartup+3;
                while(!FourthSkill.ShieldSlash(InputCaster()) && Time.realtimeSinceStartup<until)yield return null;
                me=InputCaster();
                if(!FourthSkill.ShieldSlash(me) || me.skillCd[1]<=0 || CastCooldown(me,"skill",1)!=0)
                {FailSmoke("Talulah shield recast missing");yield break;}
                controlScheme="lol";
                Press(KeyCode.W);
                if(aiming!="skill" || slot!=1 || CurrentAim(1)?.shape!="cone")
                {FailSmoke("Talulah W recast");yield break;}
                yield return new WaitForEndOfFrame();
                SaveFrontFrame(folder,"19-talu-counter");
                LocalPoint(new Point{x=me.x+6,z=me.z+1},null);
                until=Time.realtimeSinceStartup+2;
                while(FourthSkill.ShieldSlash(InputCaster()) && Time.realtimeSinceStartup<until)yield return null;
                if(FourthSkill.ShieldSlash(InputCaster()) || CastCooldown(InputCaster(),"skill",1)<=0)
                {FailSmoke("Talulah counter did not return to cooldown");yield break;}
                Debug.Log("PORT_TALULAH_KEYS_PASS PRTS=Q,Space,E,R LOL=Q,W,E,R auto=1 ctrlSpace=1 recast=ok touch=4 learn=3");
            }
            finally
            {
                touchLayoutSmoke=false;
                controlScheme=previous;
                options.training=wasTraining;
                if(localView!=null)CloseLocal();
            }
            yield return null;
        }
    }
}
#endif