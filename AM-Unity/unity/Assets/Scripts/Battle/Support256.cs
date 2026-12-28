#if UNITY_STANDALONE_WIN
using UnityEngine;

namespace AshLan
{
    public partial class Unit { public bool healing128; }
#if !UNITY_EDITOR
    public sealed partial class Battlefield
    {
        internal Unit Patient128(Rect area,Vector2 cursor,Unit me)
        {
            var head=PointedPlate(cursor);
            Unit best=null;
            float distance=22;
            foreach(var a in actors.Values)
            {
                var u=a.unit;
                if(!u.alive || !seen.Contains(u.id) || !a.root.activeSelf || u.team!=me.team ||
                    u.kind!="hero" || u.hp>=u.maxHp || u.trainingDummy176)continue;
                float x=me.x-u.x,z=me.z-u.z;
                if(x*x+z*z>me.range*me.range+.001f)continue;
                if(a==head)return u;
                var top=ActorPoint(area,a,1);
                float d=TargetDistance(area,cursor,a,top);
                if(d<distance){best=u;distance=d;}
            }
            return best;
        }
    }
    public sealed partial class LanClient
    {
        bool PointPatient128(Rect area,Vector2 cursor,bool click)
        {
            var me=InputCaster();
            if(aiming!=null || me?.healing128!=true || !me.alive)return false;
            var patient=battlefield.Patient128(area,cursor,me);
            if(patient!=null)
            {
                pendingCursorAttack=false;
                Order(new BattleOrder{type="attack",target=patient.id,p=new Point{x=patient.x,z=patient.z}});
                return true;
            }
            // Do not send a hostile order while the attack slot is converted to a heal.
            return !click;
        }
    }
#endif
}
#endif
