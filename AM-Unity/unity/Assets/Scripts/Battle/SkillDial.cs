using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        Material touchAimMaterial;
        void DrawAimHandle(Rect button,MobileBattleLayout layout,MobileTouchState state)
        {
            if(Event.current.type!=EventType.Repaint)return;
            bool held=state.CapturingSkill;
            bool cancel=state.Dragging && !state.CanCast(layout);
            var edge=cancel?Battlefield.DialCancel:Battlefield.DialCyan;
            Glass(button,edge,100,held?1.4f:2.3f);
            if(!held)return;
            // Use the same drag vector that feeds MobileAimPointer. An off-centre
            // touch should not make the thumb jump back to the button centre.
            var hub=state.Point-state.Delta;
            Battlefield.DrawSkillDial(ref touchAimMaterial,hub,state.DialDelta,state.DragRadius,
                state.Dragging,cancel);
        }
    }

    public sealed partial class Battlefield
    {
        internal static readonly Color DialCyan=new Color32(91,233,255,255);
        internal static readonly Color DialCancel=new Color32(255,93,109,255);
        static readonly Color DialInk=new Color32(6,18,28,229);
        static readonly Color DialIce=new Color32(235,254,255,255);

        // Ground ticks stay still as aim turns. Sample the same height map as the
        // hit outline, and keep the pointer continuous between the tick marks.
        const int DialSteps=112;
        static readonly Vector2[] DialSamples=MakeDialSamples();
        static Vector2[] MakeDialSamples()
        {
            var result=new Vector2[DialSteps];
            for(int i=0;i<result.Length;i++)
            {
                float t=i*(2*Mathf.PI/DialSteps);
                result[i]=new Vector2(Mathf.Cos(t),Mathf.Sin(t));
            }
            return result;
        }

        void DrawCastReach(Rect area,Vector2 origin,float reach,Vector2 dir,Color tint)
        {
            var center=GroundScreen(area,origin.x,origin.y);
            Vector2 before=DialSamples[DialSteps-1];
            var prev=GroundScreen(area,origin.x+before.x*reach,origin.y+before.y*reach);
            for(int i=0;i<DialSteps;i++)
            {
                var v=DialSamples[i];
                var p=GroundScreen(area,origin.x+v.x*reach,origin.y+v.y*reach);
                bool active=Vector2.Dot(dir,(before+v)*.5f)>.975f;
                if(active || (i&1)!=0)
                {
                    Stroke(prev,p,active?4:2.6f,Opacity(AimShade,active?.86f:.51f));
                    Stroke(prev,p,active?2.25f:1.24f,active?tint:Opacity(HitBlue,.74f));
                }
                if(i%14==0 && !active)
                {
                    var normal=(p-center).normalized;
                    Edge(p-normal*2,p+normal*3,Opacity(HitBlue,.87f),1.3f);
                }
                prev=p;
                before=v;
            }
            if(dir.sqrMagnitude<.001f)return;
            var rim=GroundScreen(area,origin.x+dir.x*reach,origin.y+dir.y*reach);
            if((rim-center).sqrMagnitude>625)CastChevron(rim,(rim-center).normalized,6,tint);
        }

        void GuideReach(Rect area,Actor actor,AimShape guide,Vector2 pointer)
        {
            if(guide.range<=0 || guide.shape=="self" || guide.shape=="selfCircle" ||
                guide.shape=="buff" || !TryGroundPoint(area,pointer,out var ground))return;
            var origin=actor.root.transform.position;
            var dir=new Vector2(ground.x-origin.x,ground.z-origin.z).normalized;
            BeginIndicator();
            try {DrawCastReach(area,new Vector2(origin.x,origin.z),Mathf.Min(90,guide.range),dir,DialCyan);}
            finally {GL.End();GL.PopMatrix();}
        }

        static void CastChevron(Vector2 rim,Vector2 dir,float size,Color tint)
        {
            var across=new Vector2(-dir.y,dir.x);
            var tip=rim+dir*size;
            var a=rim+across*size;
            var b=rim-across*size;
            Stroke(a,tip,4.4f,DialInk);Stroke(b,tip,4.4f,DialInk);
            Stroke(a,tip,2.1f,tint);Stroke(b,tip,2.1f,tint);
        }

        // A fixed number of vertices in the existing HUD pass. No new textures,
        // labels, timers or pointer hits while dragging.
        internal static void DrawSkillDial(ref Material material,Vector2 hub,Vector2 delta,float radius,bool drag,bool cancel)
        {
            float distance=delta.magnitude;
            var dir=distance>.001f?delta/distance:Vector2.right;
            var side=new Vector2(-dir.y,dir.x);
            float pull=Mathf.Min(distance,radius);
            bool aiming=drag && !cancel;
            bool full=aiming && distance>=radius;
            var tint=cancel?DialCancel:DialCyan;
            float s=Mathf.Clamp(radius/48,.7f,1);
            var thumb=hub+dir*pull;
            var rim=hub+dir*radius;

            BeginIndicatorBatch(ref material);
            try
            {
                const int segments=64;
                float step=Mathf.PI*2/segments;
                float cs=Mathf.Cos(step),sn=Mathf.Sin(step);
                var prev=Vector2.right;
                for(int i=0;i<segments;i++)
                {
                    var next=new Vector2(prev.x*cs-prev.y*sn,prev.y*cs+prev.x*sn);
                    var a=hub+prev*radius;var b=hub+next*radius;
                    float facing=Vector2.Dot((prev+next)*.5f,dir);
                    bool lit=aiming && facing>.93f;
                    Tri(hub,a,b,lit?Opacity(tint,full?.27f:.18f):cancel?
                        new Color32(84,6,22,109):new Color32(4,22,38,88));
                    Stroke(a,b,lit?6:3.6f,DialInk);
                    Stroke(a,b,lit?3.5f:1.35f,lit && full?DialIce:Opacity(tint,lit||cancel?.99f:.82f));
                    if(i%4==0)
                    {
                        bool major=i%16==0;
                        float length=(major?7:4)*s;
                        Stroke(a-prev*3*s,a-prev*(3*s+length),major?2:1.25f,Opacity(DialIce,major?.92f:.62f));
                    }
                    prev=next;
                }

                if(aiming)
                {
                    if(pull>10*s)Edge(hub,thumb-dir*6*s,tint,2.1f*s);
                    if(radius-pull>14*s)
                        Stroke(thumb+dir*10*s,rim-dir*2*s,1.45f,Opacity(DialIce,.68f));
                    if(pull>15*s)
                    {
                        var offset=side*3.2f*s;
                        Tri(hub+offset,hub-offset,hub+dir*5*s,DialIce);
                        Tri(hub-offset,hub+offset,hub-dir*4*s,DialIce);
                    }
                    CastChevron(rim+dir*(full?11:3)*s,dir,7*s,full?DialIce:tint);
                }
                if(!drag)return;
                float r=(cancel?12:10.5f)*s;
                prev=Vector2.right;
                for(int i=0;i<32;i++)
                {
                    var p=new Vector2(prev.x*(cs*cs-sn*sn)-prev.y*(2*sn*cs),
                                      prev.y*(cs*cs-sn*sn)+prev.x*(2*sn*cs));
                    var a=thumb+prev*r;var b=thumb+p*r;
                    Tri(thumb,a,b,cancel?new Color32(157,17,34,255):DialInk);
                    Stroke(a,b,3.8f,DialInk);Stroke(a,b,2.1f,full?DialIce:tint);
                    prev=p;
                }
                if(cancel)
                {
                    var v=new Vector2(4.4f,4.4f)*s;var w=new Vector2(-v.x,v.y);
                    Stroke(thumb-v,thumb+v,2.6f,DialIce);Stroke(thumb-w,thumb+w,2.6f,DialIce);
                }
                else
                {
                    var tip=thumb+dir*(6*s);
                    var tail=thumb-dir*(4*s);
                    Tri(tip,tail+side*4.7f*s,thumb,full?DialIce:tint);
                    Tri(tip,thumb,tail-side*4.7f*s,DialIce);
                }
            }
            finally {GL.End();GL.PopMatrix();}
        }
    }
}
