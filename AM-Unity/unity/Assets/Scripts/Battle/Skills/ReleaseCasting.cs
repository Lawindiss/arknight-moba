using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Only keyboard presses can arm a release. The skill bar still uses
        // point-and-click so dragging over the HUD cannot issue an order.
        int releasePreference=-1;
        KeyCode releaseKey;
        string releaseAction;
        int releaseSlot;
        bool releaseRequested;

        bool CastOnRelease
        {
            get
            {
                if(releasePreference<0)releasePreference=PlayerPrefs.GetInt(controlPrefsKey+".release",0);
                return releasePreference==1;
            }
        }

        void ChooseCastMode(bool enabled)
        {
            releasePreference=enabled?1:0;
            PlayerPrefs.SetInt(controlPrefsKey+".release",releasePreference);
            PlayerPrefs.Save();
            if(releaseKey!=KeyCode.None)aiming=null;
            ClearRelease();
        }

        // Only a confirmed follow-up can wait through the last three ticks
        // of recovery. A grenade keeps its ground target. A second slash or
        // dash instead preserves the direction relative to the moving caster.
        const float EarlyWindow=.1501f;
        BattleOrder waitingCast;
        string waitingHero,waitingOwner;
        int waitingStage;
        float confirmedAt,confirmedWall;
        Vector2 waitingVector;

        static bool NearFollowUp(Unit me,int i,float cooldown)
        {
            if(cooldown<=0 || cooldown>EarlyWindow || me?.alive!=true)return false;
            if(me.hero=="cqbw")return i==0 && me.cqbw1514?.qCharges>0 && me.cqbw1514.qReadyGap>0;
            if(me.hero=="surtr" || me.hero=="mlynar")
                return i==1 && me.skillStock?.eWindow>cooldown && me.skillStock.eDelay>0;
            return me.hero=="skadi" && i==1 && me.skadi210?.CanContinue==true &&
                me.skadi210.eWindowRemaining>cooldown;
        }

        bool WaitForFollowUp(BattleOrder cmd)
        {
            if(cmd.type!="skill" || cmd.p==null)return false;
            var me=InputCaster();
            if(!NearFollowUp(me,cmd.i,CastCooldown(me,"skill",cmd.i)))return false;
            waitingCast=cmd;
            waitingOwner=me.id;
            waitingHero=me.hero;
            waitingStage=me.hero=="skadi"?me.skadi210.eStage:0;
            waitingVector=new Vector2(cmd.p.x-me.x,cmd.p.z-me.z);
            confirmedAt=localView.time;
            confirmedWall=Time.unscaledTime;
            return true;
        }

        bool SameFollowUp(Unit me)
        {
            if(me.hero=="cqbw")return me.cqbw1514?.qCharges>0;
            if(me.hero=="skadi")return me.skadi210?.CanContinue==true && me.skadi210.eStage==waitingStage;
            return (me.hero=="surtr" || me.hero=="mlynar") && me.skillStock?.eWindow>0;
        }

        void SendReadyFollowUp()
        {
            var cmd=waitingCast;
            if(cmd==null)return;
            var me=InputCaster();
            if(!BattlePointerReady || dockMenu || aiming!=null || me?.alive!=true || me.id!=waitingOwner ||
                me.hero!=waitingHero || me.stun>0 || localView.time<confirmedAt ||
                localView.time-confirmedAt>.2201f || Time.unscaledTime-confirmedWall>.25f ||
                !SameFollowUp(me))
            {
                waitingCast=null;
                return;
            }
            float cd=CastCooldown(me,"skill",cmd.i);
            if(cd>0)
            {
                if(!NearFollowUp(me,cmd.i,cd))waitingCast=null;
                return;
            }
            waitingCast=null;
            if(localView.time<=confirmedAt || SkillBlocked(me,cmd.i,SkillGuide(ActiveOperator(me),cmd.i))!=null)return;
            if(me.hero!="cqbw")
            {
                cmd.x=cmd.p.x=me.x+waitingVector.x;
                cmd.z=cmd.p.z=me.z+waitingVector.y;
            }
            Order(cmd);
        }

        void ClearRelease()
        {
            releaseKey=KeyCode.None;
            releaseAction=null;
            releaseSlot=-1;
        }

        void ReadCastKey(KeyCode key,int index,bool learn=false,bool summon=false)
        {
            if(Input.GetKeyDown(key))PressCastKey(key,index,learn,summon);
        }

        void PressCastKey(KeyCode key,int index,bool learn,bool summon)
        {
            ClearRelease();
            if(!learn && !summon && index==2 && InputCaster() is Unit caster && caster.hero=="saria")
            {
                if(Aim("skill",index))BeginFist(caster,key,false);
                return;
            }
            releaseRequested=!learn && !TouchInterface && CastOnRelease;
            try
            {
                if(summon)BattleHotkey("summon",index);
                else SkillKeyDown(index,learn);
                string action=summon?"summon":"skill";
                if(!releaseRequested || aiming!=action || slot!=index)return;
                releaseKey=key;
                releaseAction=action;
                releaseSlot=index;
            }
            finally {releaseRequested=false;}
        }

        void PollCastRelease()
        {
            if(releaseKey==KeyCode.None)return;
            if(aiming!=releaseAction || slot!=releaseSlot){ClearRelease();return;}
            if(!Application.isFocused || !BattlePointerReady || TouchInterface)
            {
                DismissDesktopAim(Time.frameCount);
                return;
            }
            // The regular mouse path owns a simultaneous manual confirmation
            // or right-click cancel, including movement and minimap gestures.
            if(Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1))
            {
                ClearRelease();
                return;
            }
            if(!Input.GetKeyUp(releaseKey))
            {
                if(!Input.GetKey(releaseKey))DismissDesktopAim(Time.frameCount);
                return;
            }
            var area=DesktopBattleArea(out var cursor);
            ReleaseAtCursor(area,cursor);
        }

        void ReleaseAtCursor(Rect area,Vector2 cursor)
        {
            if(releaseKey==KeyCode.None)return;
            bool valid=aiming==releaseAction && slot==releaseSlot;
            ClearRelease();
            if(!valid)return;
            if(!BattlePointerReady || dockMenu || !WorldInput(area,cursor) || BattleMini(area).Contains(cursor) ||
                InputCaster()?.alive!=true || DropCoolingAim())
            {
                DismissDesktopAim(Time.frameCount);
                return;
            }
            suppressLeftFrame=Time.frameCount;
            if(!battlefield.IssuePoint(area,cursor,options.team,true,LocalPoint,true,GroundOnly(aiming,slot),
                LocalId,aiming=="skill"?slot:-1,aiming=="skill"?CurrentAim(slot):null))
                DismissDesktopAim(Time.frameCount);
        }
    }
}
