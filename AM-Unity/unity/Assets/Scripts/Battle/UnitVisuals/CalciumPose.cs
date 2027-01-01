using System;
using UnityEngine;

namespace AshLan
{
    [Serializable]
    public sealed class CalciumState
    {
        public string phase;
        public float dx,dz,age,charge,reach,remaining;

        internal static CalciumState Read(Unit u)
        {
            if(u==null || u.hero!="saria" || u.kind!="hero" || !u.alive || u.hexMirror206 || u.stun>0)return null;
            var f=u.saria1511?.fist;
            return string.IsNullOrEmpty(f?.phase)?null:f;
        }

        internal static bool PreviewArea(Unit caster)
        {
            var state=Read(caster);
            return state!=null && state.remaining>0 && (state.phase=="ready" || state.phase=="ground");
        }

        internal bool Posing=>phase=="brace" || phase=="drive" || phase=="ground";
        internal bool FacingLeft(Camera camera)=>Vector3.Dot(camera.transform.right,new Vector3(dx,0,dz))<0;
    }

    public sealed partial class Battlefield
    {
        // The separate sheet keeps the default actor's eight poses, including
        // idle, stagger and death, byte-for-byte usable by the normal sampler.
        Sprite[] calciumPoses;
        bool triedCalcium;
        void PrepareCalcium()
        {
            if(triedCalcium)return;
            triedCalcium=true;
            var texture=Resources.Load<Texture2D>("Actors/CalciumPoses");
            if(texture==null || texture.width!=texture.height || texture.width%8!=0)return;
            int side=texture.width/8;
            calciumPoses=new Sprite[64];
            var pivot=new Vector2(.51004026f,.06350792f);
            for(int i=0;i<64;i++)
            {
                var crop=new Rect(i%8*side,(7-i/8)*side,side,side);
                calciumPoses[i]=Sprite.Create(texture,crop,pivot,side,0,SpriteMeshType.FullRect);
            }
        }
        void DisposeCalcium()
        {
            if(calciumPoses!=null)foreach(var frame in calciumPoses)if(frame)DestroyOwned(frame);
            calciumPoses=null;
        }
        int CalciumFrame(Actor a,float elapsed)
        {
            var s=CalciumState.Read(a.unit);
            if(s==null || a.motion.Stunned)return -1;
            // A short deceleration may never overrule another order.
            bool recover=s.phase=="ready" && s.age+elapsed<.16f && a.pose.row==0;
            if(!recover && !s.Posing)return -1;
            PrepareCalcium();
            if(calciumPoses==null)return -1;
            float t=s.age+elapsed;
            switch(s.phase)
            {
                case "brace":
                    if(t<.97f)return Mathf.Clamp(Mathf.RoundToInt(t*15.46f),0,15);
                    return 15-Mathf.FloorToInt(Mathf.PingPong((t-.97f)*8,3.99f));
                case "drive":
                    return 16+Mathf.Clamp(Mathf.RoundToInt(15*t/Mathf.Max(.06f,s.remaining+s.age)),0,15);
                case "ready":return 32+Mathf.Clamp((int)(t*50),0,7);
                case "ground":return 40+Mathf.Clamp((int)(t*24),0,23);
                default:return -1;
            }
        }
    }
}
