#if UNITY_STANDALONE_WIN || UNITY_ANDROID
using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    [Serializable] public sealed class UlpianBuff254
    {
        public float t;
        public int charges;
    }
    public partial class AudioBuffs { public UlpianBuff254 ulpian1; }

    internal sealed partial class SkillPresentation
    {
        // The 2.5.4 throw is cosmetic. Damage is resolved immediately by the
        // simulation. Never infer an actionable return point from these paths.
        struct AnchorFlight
        {
            public string owner;
            public Vector2 from,to;
            public int slot;
            public float at,travel;
            public bool recalled,contactAtAnchor;
        }
        readonly List<AnchorFlight> anchorFlights=new List<AnchorFlight>(12);
        readonly List<Unit> tideCharges=new List<Unit>(10);
        Texture2D tideHead,tideSpray,tideStars,tideEdge;
        bool ulpianActive=>anchorFlights.Count!=0 || tideCharges.Count!=0;
        const int TideOrder=BattleEffectPool.ImpactOrder-5;
        static readonly Vector4 TideSprite=new Vector4(21,0,0,0);
        static readonly Vector4 TideGlow=new Vector4(11,0,0,0);

        void PrepareUlpian()
        {
            if(tideHead)return;
            tideHead=Resources.Load<Texture2D>("SkillLinks/ulpian_skadi2_09");
            tideStars=Resources.Load<Texture2D>("SkillLinks/ulpian_star_56_1");
            tideSpray=Resources.Load<Texture2D>("SkillLinks/ulpian_water_75");
            tideEdge=Resources.Load<Texture2D>("SkillLinks/ulpian_daoguang_02");
        }

        void ResetUlpian()
        {
            anchorFlights.Clear();
            tideCharges.Clear();
        }

        void SyncUlpian(Snapshot previous)
        {
            tideCharges.Clear();
            foreach(var u in snapshot.units??Array.Empty<Unit>())
            {
                if(u?.hero!="ulpian" || u.kind!="hero" || !u.alive)continue;
                PrepareUlpian();
                var buff=u.buffs?.ulpian1;
                if(buff!=null && buff.t>0 && buff.charges>0 && tideCharges.Count<10)tideCharges.Add(u);
            }
            for(int i=anchorFlights.Count-1;i>=0;i--)
            {
                var f=anchorFlights[i];
                var owner=Visible(f.owner);
                if(owner?.hero!="ulpian" || !owner.alive || snapshot.time>=f.at+f.travel+.68f)
                    anchorFlights.RemoveAt(i);
            }
            // Reuse the visibility-filtered, deduplicated cast, not the raw
            // network event. The delayed R landing can outlive this burst.
            foreach(var b in bursts)
            {
                var c=b.cue;
                if(c.hit || c.hero!="ulpian" || (c.slot!=0 && c.slot!=2) || Visible(c.from)?.alive!=true)continue;
                bool known=false;
                foreach(var f in anchorFlights)
                    if(f.owner==c.from && f.slot==c.slot && f.at==c.time){known=true;break;}
                if(known)continue;
                float length=Vector2.Distance(c.target,c.origin);
                bool recalled=c.slot==2 && length<=.1f;
                if(c.slot==2 && !recalled && previous?.units!=null && snapshot.time-previous.time<.35f)
                    foreach(var prior in previous.units)
                        if(prior?.id==c.from && UlpianRecast.Ready(prior,team) &&
                           !UlpianRecast.Ready(Visible(c.from),team) &&
                           Vector2.SqrMagnitude(new Vector2(prior.anchor.x,prior.anchor.z)-c.target)<.16f)
                        {recalled=true;break;}
                if(!recalled && (!(length>.001f) || length>100))continue;
                float travel=recalled?0:Mathf.Max(.15f,length/65f);
                if(snapshot.time>=c.time+travel+.68f)continue;
                if(anchorFlights.Count==12)anchorFlights.RemoveAt(0);
                anchorFlights.Add(new AnchorFlight{owner=c.from,slot=c.slot,from=c.origin,to=c.target,
                    at=c.time,travel=travel,recalled=recalled});
            }
            // R damage is immediate in 2.5.4, while the anchor flies a little
            // longer. Remember the matched hit even after the burst expires,
            // or the tail of the fallback landing will reappear on its own.
            for(int i=0;i<anchorFlights.Count;i++)
            {
                var f=anchorFlights[i];
                if(f.slot!=2 || f.contactAtAnchor)continue;
                foreach(var b in bursts)
                {
                    var c=b.cue;
                    if(!c.hit || c.hero!="ulpian" || c.from!=f.owner || c.slot!=2 ||
                        (c.target-f.to).sqrMagnitude>=1)continue;
                    float dt=c.time-f.at;
                    if(Mathf.Abs(dt)>.001f && Mathf.Abs(dt-f.travel)>.08f)continue;
                    f.contactAtAnchor=true;
                    anchorFlights[i]=f;
                    break;
                }
            }
        }

        void DrawUlpian(float now)
        {
            if(!tideHead)return;
            foreach(var f in anchorFlights)
            {
                float age=now-f.at;
                if(age<0)continue;
                if(!f.recalled && age<f.travel)DrawTideShot(f,age);
                if(f.slot==2 && !f.contactAtAnchor && age>=f.travel)DrawTideLanding(f,age-f.travel);
            }
            foreach(var unit in tideCharges)
            {
                var buff=unit.buffs.ulpian1;
                float left=buff.t-(now-snapshot.time);
                if(left<=0)continue;
                var center=Ground(new Vector2(unit.x,unit.z));
                if(!OnScreen(center,5))continue;
                float strength=Mathf.Clamp01(left*5);
                int charges=Math.Min(3,buff.charges);
                for(int i=0;i<charges;i++)
                {
                    float phase=now*2.25f+i*2*Mathf.PI/charges;
                    float y=Mathf.Sin(phase);
                    var point=center+camera.transform.right*(Mathf.Cos(phase)*2.47f)
                        +camera.transform.up*(1.13f+y*.63f);
                    var facing=camera.transform.rotation*Quaternion.AngleAxis(180-phase*Mathf.Rad2Deg,Vector3.forward);
                    pool.Draw(point,facing,new Vector2(2.02f,1.06f),TideSprite,
                        new Color(.46f,.97f,1f,strength*(.76f-.2f*y)),tideHead,fixedOrder:TideOrder);
                }
                pool.Draw(center+camera.transform.up*(1.15f+.45f*Mathf.Sin(3*now)),camera.transform.rotation,
                    new Vector2(5,3.8f),TideSprite,new Color(.58f,.91f,1f,.71f*strength),tideSpray,fixedOrder:TideOrder-1);
            }
            // Clip and contact events remain owned by WeaponPresentation.
            // Add the cutting edge only on an actual launch, never on windup.
            foreach(var strike in strikes)
            {
                if(strike.launch.hero!="ulpian" || strike.contact)continue;
                float t=(now-strike.launch.time)/strike.duration;
                if(t<0 || t>=.87f)continue;
                var center=Ground(strike.start+strike.axis*.56f)+camera.transform.up*2.4f;
                if(!OnScreen(center,6))continue;
                float side=(strike.launch.attack188Id&1)==0?1:-1;
                float power=Mathf.Sin(Mathf.PI*t/.87f);
                var sweep=Billboard(strike.axis)*Quaternion.AngleAxis(side*(65-135*t),Vector3.forward);
                float reach=Mathf.Clamp(strike.axis.magnitude+1.6f,4.5f,9);
                pool.Draw(center,sweep,new Vector2(reach,6.1f),TideGlow,
                    new Color(.48f,.94f,1f,.88f*power),tideEdge,fixedOrder:TideOrder);
            }
        }

        void DrawTideShot(AnchorFlight f,float age)
        {
            var axis=f.to-f.from;
            float fraction=age/f.travel;
            var p=f.from+axis*fraction;
            var center=Ground(p)+Vector3.up*(3-Floor+.3f*Mathf.Sin(fraction*Mathf.PI));
            var start=Ground(f.from)+Vector3.up*(3-Floor);
            var span=center-start;
            if(!OnScreen((center+start)*.5f,span.magnitude*.5f+5))return;
            var rotation=Billboard(axis);
            var up=Vector3.Cross(camera.transform.forward,span);
            if(up.sqrMagnitude>.001f)
            {
                var facing=Quaternion.LookRotation(Vector3.Cross(span,up),up);
                int links=Mathf.Clamp(Mathf.CeilToInt(span.magnitude/1.2f),1,12);
                float step=span.magnitude/links;
                for(int i=0;i<links;i++)
                {
                    float k=(i+.5f)/links;
                    var pos=start+span*k-Vector3.up*(.48f*Mathf.Sin(Mathf.PI*k));
                    bool thin=(i&1)!=0;
                    pool.Draw(pos,facing,new Vector2(step*1.24f,thin?.29f:.55f),
                        new Vector4(1,thin?.82f:.39f,0,0),thin?new Color(.04f,.20f,.27f,.93f):new Color(.22f,.71f,.86f,.94f),
                        fixedOrder:TideOrder-2);
                }
            }
            if(f.slot==0)
            {
                // Range sparks stay in the firing plane, never camera-locked.
                var flat=Quaternion.AngleAxis(-Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg,Vector3.up)*Horizontal;
                var cross=new Vector2(-axis.y,axis.x).normalized*1.34f;
                for(int i=-1;i<=1;i+=2)
                    pool.Draw(Ground(p+cross*i),flat,new Vector2(3.12f,1.75f),TideGlow,new Color(.34f,.83f,1,.67f),tideStars);
            }
            // Four trailing images sampled by time rather than display FPS.
            for(int i=4;i>=0;i--)
            {
                float u=(age-i/60f)/f.travel;
                if(u<0)continue;
                var at=i==0?center:Ground(f.from+axis*u)+Vector3.up*(3-Floor+.3f*Mathf.Sin(u*Mathf.PI));
                float scale=i==0?1:1-(i-1)*.18f;
                // A thin steel edge preserves the white flukes on pale tiles.
                // Keep the four afterimages cooler and dimmer than the tip.
                if(i==0)
                    pool.Draw(at,rotation,new Vector2(5.22f,1.87f),TideSprite,
                        new Color(.015f,.14f,.22f,.9f),tideHead,fixedOrder:TideOrder);
                var color=i==0?new Color(.85f,.98f,1,1):new Color(.39f,.81f,1,.36f-(i-1)*.085f);
                pool.Draw(at,rotation,new Vector2(5,1.7f)*scale,TideSprite,color,tideHead,
                    fixedOrder:i==0?TideOrder+1:TideOrder-i);
            }
        }

        void DrawTideLanding(AnchorFlight f,float age)
        {
            if(age>=.68f)return;
            var at=Ground(f.to);
            if(!OnScreen(at,8))return;
            var clip=library.Lookup("ulpian",2)?.hit;
            if(clip==null || age>=clip.duration)return;
            var tex=SkillLibrary.Resolve(clip);
            if(!tex)return;
            int cell=Mathf.Clamp((int)(16*age/clip.duration),0,15);
            DrawTideContact(clip,tex,at+Vector3.up*1.87f,cell,1);
        }

        // Only the contact spray shrinks. The line, recast boundary, icon and
        // hit positions still come straight from the simulation. Tag -15 fades
        // the opaque core independently of the surrounding water in the shader.
        void DrawTideContact(SkillLibrary.Clip clip,Texture2D tex,Vector3 center,int cell,float opacity)
        {
            bool hook=clip.slot==0;
            float span=clip.span*(hook?.84f:.90f);
            pool.Draw(center,camera.transform.rotation,Vector2.one*span,
                new Vector4(-5,cell,4,4),new Color(1,1,1,opacity*(hook?.60f:.68f)),
                tex,fixedOrder:TideOrder-5);
        }
    }
}
#endif
