using System;
using UnityEngine;

namespace AshLan
{
    public partial class Unit
    {
        // Original 206 actions are supplied by every current authoritative view.
        public float actionStart,actionDuration;
    }

    public sealed partial class Battlefield
    {
        const string TideKnightArt="Units/tideknight206";
        Material hexSummonMaterial;
        void AttachVisibleSprite(SpriteRenderer sprite)
        {
            // Terrain includes a raised decorative lip around both deployment pads.
            // Keep projected heroes and summons readable above that lip. Preserve
            // the actor's world position, screen pick bounds and operator priority.
            if(hexSummonMaterial==null)
            {
                var shader=Resources.Load<Shader>("Units/HexSummonSprite");
                if(shader==null || !shader.isSupported)return;
                hexSummonMaterial=new Material(shader);
            }
            sprite.sharedMaterial=hexSummonMaterial;
        }

        static void SampleTideKnight(Actor a,Snapshot frame)
        {
            var u=a.unit;
            // The archive has no walk cycle. As in 2.5.4 the original Idle
            // accompanies actual nav movement. Never borrow a different rig.
            int row=u.anim=="attack"?2:u.anim=="skill"?3:0;
            float age=frame.time-u.actionStart;
            if(row!=0 && age>=0 && age<u.actionDuration && u.stun<=0)
            {
                // 2.5.4's face field uses Z. Screen left/right here is X.
                // Lock to the attack's original aim, including across the hit.
                if(a.lastDrawnRow!=row)
                    foreach(var e in frame.events??Array.Empty<CombatEvent>())
                    {
                        if(e.type!="hex206" || e.from!=u.id || Mathf.Abs(e.time-u.actionStart)>.05f ||
                           e.kind!=(row==2?"knightAttack":"knightSkill"))continue;
                        if(Mathf.Abs(e.targetX-e.x)>.025f)a.image.flipX=e.targetX<e.x;
                        break;
                    }
                a.pose=new OperatorMotion.Pose(row,age/u.actionDuration,1/u.actionDuration);
            }
            else
            {
                float speed=1/a.sheet.sourceDurations[0];
                a.pose=new OperatorMotion.Pose(0,Mathf.Repeat(frame.time*speed,1),speed,1,true);
            }
        }

        bool FinishTideKnight(Actor a,Snapshot frame,float previous)
        {
            // Disappearing into fog and being recalled by an owner's death
            // are not kills. Only finish a witnessed knightDie at its last location.
            if(float.IsNegativeInfinity(a.troopDeathAt))
            {
                foreach(var e in frame.events??Array.Empty<CombatEvent>())
                {
                    if(e.type!="hex206" || e.kind!="knightDie" || e.from!=a.unit.id ||
                       e.time<previous || e.time>frame.time)continue;
                    a.troopDeathAt=e.time;a.blendDuration=0;
                    if(a.shadow!=null)a.shadow.enabled=false;
                    break;
                }
            }
            float time=frame.time-a.troopDeathAt,duration=a.sheet.sourceDurations[4];
            if(time<0 || time>=duration || !CorpseVisible(a.unit,frame.vision))return false;
            if(!a.root.activeSelf)a.root.SetActive(true);
            a.pose=new OperatorMotion.Pose(4,time/duration,1/duration);
            DrawPose(a,0);
            return true;
        }
    }
}
