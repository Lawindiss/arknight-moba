#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using UnityEngine;

namespace AshLan
{
    [Serializable]
    public sealed class Board88
    {
        public string id, owner, team;
        public float x, z, start, end, half;
    }

    public partial class Snapshot { public Board88[] boards167; }
    public partial class CombatEvent { public float half; }

    internal sealed partial class SkillPresentation
    {
        // Do not infer active boards from animation duration. A seek may jump
        // directly into the middle of a cast. Only use this observer's view.
        void Fields88(float now)
        {
            var fields=snapshot.boards167;
            if(fields==null)return;
            int drawn=0;
            foreach(var b in fields)
            {
                if(b==null || !(b.start<=now && now<b.end) || !(b.half>0 && b.half<=40))continue;
                if(!(Mathf.Abs(b.x)<512 && Mathf.Abs(b.z)<512))continue;
                if(drawn++>=10)break;
                DrawBoard88(new Vector2(b.x,b.z),b.half,b.team,now-b.start,false);
            }
        }

        void DrawBoard88(Vector2 center,float halfExtent,string side,float age,bool casting)
        {
            var at=Ground(center);
            if(!OnScreen(at,halfExtent*1.42f))return;
            #if !UNITY_EDITOR
            if(Ready4("wang"))Table4(at,halfExtent,age,casting,side);
#endif
            var tint=!string.IsNullOrEmpty(team) && !string.IsNullOrEmpty(side) && team!=side?
                new Color(.894f,.635f,.408f):new Color(.914f,.745f,.365f);
            // Draw below actors. Reuse the pooled quad, property block and
            // premultiplied pass in both phases. It is never a collider.
            pool.Draw(at,Horizontal,new Vector2(2*halfExtent,2*halfExtent),
                new Vector4(22,halfExtent,age,casting?1:0),tint,fixedOrder:-40);
        }
    }
}
#endif
