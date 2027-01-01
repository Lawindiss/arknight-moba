using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        sealed partial class Daybreak
        {
            // Read only the visible caster's action. No prediction, hidden target
            // lookup or follow point. Reconstructing from the current snapshot
            // also handles a replay seek or a player joining during recovery.
            static CombatEvent Latest(Actor actor,Snapshot view,string action,float life)
            {
                var events=view.events;
                if(events==null)return null;
                for(int i=events.Length-1;i>=0;i--)
                {
                    var e=events[i];
                    if(e!=null && e.from==actor.unit.id && e.type=="operator167" && e.hero=="nearl2"
                       && e.action==action && e.time<=view.time+.001f && e.time+life>view.time)return e;
                }
                return null;
            }
            static float Charging(Actor a,Snapshot view)
            {
#if UNITY_STANDALONE_WIN || UNITY_ANDROID
                if(!string.IsNullOrEmpty(view.winner))return 0;
                if(view.warnings167!=null)
                {
                    foreach(var warning in view.warnings167)
                        if(warning!=null && warning.owner==a.unit.id)return warning.remaining;
                    return 0;
                }
                // Older recordings only publish the warning event briefly.
                var mark=Latest(a,view,"rWarning",3);
                if(mark!=null && Latest(a,view,"rCancel",3)==null && Latest(a,view,"rArrival",3)==null)
                    return Clamp(3-(view.time-mark.time),0,3);
#endif
                return 0;
            }
            internal static void ReadPose(Actor a,Snapshot view)
            {
                a.solarFace=0;
                if(a.unit.stun>0)return;
                float primed=Charging(a,view);
                if(primed>0 && a.pose.row==0)
                {
                    a.solarCast=primed;
                    a.pose=new OperatorMotion.Pose(5,ChannelPhase(primed));
                    a.solarFace=a.unit.face<0?-1:1;
                    return;
                }
                var land=Latest(a,view,"rArrival",.36f);
                if(land!=null)
                {
                    // Land on the low key, then pull the lance up and back.
                    float u=Clamp01((view.time-land.time)/.36f);
                    a.pose=new OperatorMotion.Pose(5,(8+13*u)/24,13f/(24*.36f),21f/24);
                    a.solarFace=a.unit.face<0?-1:1;
                    return;
                }
                var dash=Latest(a,view,"rCharge",.48f);
                var end=Latest(a,view,"rChargeEnd",.52f);
                if(dash==null || (end!=null && end.time>=dash.time && view.time-end.time>.13f))return;
                if(end!=null && end.time>=dash.time)
                {
                    if(a.pose.row!=0 && a.pose.row!=1 && a.pose.row!=5)return;
                    float t=Clamp01((view.time-end.time)/.13f);
                    a.pose=new OperatorMotion.Pose(3,(13+9*t)/24,9/(24*.13f),22f/24);
                }
                else if(view.time-dash.time<=.31f)
                {
                    float u=Clamp01((view.time-dash.time)/.28f);
                    a.pose=new OperatorMotion.Pose(3,(7.8f+5.6f*u)/24,5.6f/(24*.28f),13.5f/24);
                }
                if(Abs(dash.dirX)>.02f)a.solarFace=dash.dirX<0?-1:1;
            }
            // Channel time is derived from one authoritative, public countdown.
            // No independent animation clock, timers, or gameplay displacement.
            static float Ramp(float t,float start,float length)=>SmoothStep(0,1,(t-start)/length);
            internal static float ChannelPhase(float left)
            {
                float t=Clamp(3-left,0,3);
                // Lift the blade, drive the point down and brace. Uncoil into the
                // same high key where the existing landing strip starts its swing.
                float k=t<.68f?5.95f*Ramp(t,0,.48f):
                        t<1.02f?5.95f+4.15f*Ramp(t,.68f,.34f):
                        t<2.36f?10.1f+4.55f*Ramp(t,1.02f,1.34f):
                        t<2.71f?14.65f+9.35f*Ramp(t,2.36f,.35f):
                        5.9f*Ramp(t,2.71f,.235f);
                return Repeat(k,24)/24;
            }
            internal static void GroundBody(Actor a)
            {
                if(a.liftedRig!=null)
                {
                    a.liftedRig.localPosition=Vector3.zero;
                    a.liftedRig=null;
                }
                if(a.airBody && a.airBody.enabled)
                {
                    a.airBody.enabled=false;
                    a.image.forceRenderingOff=false;
                }
            }
            static float Lift(float left)
            {
                float x=Clamp01(1-left/.26f);
                return 3.32f*x*x-.15f*Sin(PI*x);
            }
            internal static void LiftBody(Actor a,float left,Vector3 vertical)
            {
                if(left>=.26f || !a.image.enabled)return;
                var main=a.image;
                var offset=main.transform.InverseTransformVector(vertical*Lift(left));
#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
                if(a.idle257!=null && a.idle257.draw.enabled && !a.idle257.carrying258)
                {
                    a.liftedRig=a.idle257.draw.transform;
                    a.liftedRig.localPosition=offset;
                    return;
                }
#endif
                // The sprite lives on the selection root. Only lift a child
                // renderer, keeping the shadow, hit test, HUD and camera grounded.
                if(!a.airBody)
                {
                    var obj=new GameObject("Solar / launch"){layer=main.gameObject.layer};
                    obj.transform.SetParent(main.transform,false);
                    a.airBody=obj.AddComponent<SpriteRenderer>();
                    a.airBody.sharedMaterial=main.sharedMaterial;
                    a.airBody.sortingLayerID=main.sortingLayerID;
                }
                var body=a.airBody;
                body.sprite=main.sprite;body.flipX=main.flipX;body.color=main.color;
                body.sortingOrder=main.sortingOrder;
                body.transform.localPosition=offset;
                body.enabled=true;main.forceRenderingOff=true;
            }

            const uint sunGlass=0xffedac,edgeGold=0xffc85c;
            void DrawChannel(Actor a,Transform eye,float left)
            {
                float t=Clamp(3-left,0,3),wake=Ramp(t,0,.26f),wind=Ramp(t,.43f,1.94f);
                float hit=Exp(-Pow((t-.873f)/.126f,2)),launch=Ramp(t,2.58f,.40f);
                float breath=Sin(5.2f*t),y=a.solarCast>0?Lift(left):0;
                var center=up*(2.16f+y*.76f);
                rear.Start(a.root.transform.position);
                ink=rear;
                // Engraved floor: open, moving crests, not a second targeting area.
                var groundZ=Vector3.ProjectOnPlane(eye.up,Vector3.up).normalized;
                float radius=2.98f+.62f*wind+.55f*hit-.84f*launch;
                Glare(up*.12f,side,4.4f,1.45f,Tone(edgeGold,wake*.4f+.32f*hit));
                for(int s=0;s<4;s++)
                {
                    float start=PI*.5f*s+t*.49f;
                    for(int j=0;j<=15;j++)
                    {
                        float f=j/15f,B=start+f*1.42f;
                        var dir=side*Cos(B)+groundZ*Sin(B);
                        float w=.045f+.052f*Sin(PI*f);
                        float alpha=wake*(.42f+.4f*wind+.16f*hit)*Clamp01(7*f);
                        var p=dir*radius+Vector3.up*.1f;
                        int v=rear.V(p-dir*w,Tone(edgeGold,alpha),0,0,0);
                        rear.V(p+dir*w,Tone(ivory,alpha),0,0,0);
                        if(j>0)rear.Link(v);
                        if(j==15)Point(p-dir*.34f,p+dir*.48f,.128f,sunGlass,wake);
                    }
                }
                for(int i=0;i<18;i++)
                {
                    float r=i*2.39996f+.78f*t;
                    float v=Repeat(t*(.51f+.036f*(i%6))+.72f*i,1);
                    var p=(side*Cos(r)+groundZ*Sin(r))*(.96f+.31f*(i%7))*(1-.37f*v)+up*(v*(3.8f+wind*3.36f));
                    float alpha=Sin(PI*v)*wake;
                    Point(p,p+up*(.33f+1.57f*launch),.055f+.026f*(i%3),sunGlass,alpha,.55f);
                    Glare(p,up,.77f,.36f,Tone(edgeGold,.45f*alpha));
                }
                Glare(center,up,5.5f,3.57f,Tone(edgeGold,wake*(.33f+.26f*wind)));
                if(launch>.001f)
                {
                    Glare(up*4,up,9,2.72f,Tone(sunGlass,launch));
                    // One vertical column of light continues into the landing strike.
                    Point(Vector3.zero,up*10.5f,.47f,sunGlass,.77f*launch);
                    Point(Vector3.zero,up*10.5f,.16f,ivory,.94f*launch);
                }
                rear.Commit();
                ink=sheet;
                if(a.solarCast>0 && a.image.sprite)
                {
                    bool lit=Endpoints(a,Clamp(a.lastDrawnFrame,0,23),out var h,out var tip);
                    if(!lit){h+=up*y;tip+=up*y;}
                    var shaft=(tip-h).normalized;
                    float pulse=wake*(.48f+.34f*wind+.11f*breath);
                    Glare(tip,shaft,1.73f,.9f,Tone(edgeGold,pulse));
                    Point(h,tip+shaft*.31f,.15f,sunGlass,pulse);
                    float flare=.19f+.71f*hit+.65f*launch+.58f*Exp(-Pow((t-.51f)/.11f,2));
                    Point(tip-up*flare,tip+up*(1.97f*flare),.104f,ivory,wake,.34f);
                    Point(tip-side*flare,tip+side*flare,.077f,ivory,wake,.5f);
                }
            }

            void DrawDescent(Actor actor,Snapshot view,float elapsed,Transform eye)
            {
                float now=view.time+elapsed;
                var land=Latest(actor,view,"rArrival",.57f);
                var dash=Latest(actor,view,"rCharge",.44f);
                var end=Latest(actor,view,"rChargeEnd",.25f);
                var feet=actor.root.transform.position;
                float primed=Charging(actor,view);
                if(primed>0 && actor.unit.stun<=0)DrawChannel(actor,eye,Max(0,primed-elapsed));
                else rear.Hide();
                if(land!=null)
                {
                    float t=Max(0,now-land.time);
                    var stage=new Vector3(land.x-feet.x,.17f,land.z-feet.z);
                    float burst=1-SmoothStep(0,1,t/.26f);
                    var low=stage+up*.26f;
                    // Central dropping blade. The outer sun breaks apart into
                    // separate tapered facets before the weapon is raised.
                    var spear=up*(10.5f*(1-Clamp01(t/.235f)));
                    Point(low+spear,low-up*.35f,.92f,brass,burst,.67f);
                    Point(low+spear*1.3f,low,.37f,ivory,burst,.74f);
                    Glare(low,side,6,1.65f,Tone(lemon,burst));
                    Glare(low,up,5.4f,2.4f,Tone(brass,.82f*burst));
                    float radius=land.radius>.01f?land.radius:6.5f;
                    for(int i=0;i<13;i++)
                    {
                        float theta=i*2.4f+.17f*Sin(i*7.7f);
                        var dir=new Vector3(Cos(theta),0,Sin(theta));
                        float u=Clamp01((t-.032f*(i%3))/.39f);
                        float f=(1-Pow(1-u,6));
                        float alpha=(1-SmoothStep(0,1,(u-.28f)/.72f))*Clamp01(u*34);
                        var target=stage+dir*radius*f*(.83f+.17f*Cos(i*1.5f));
                        var off=Vector3.Cross(dir,Vector3.up);
                        var split=stage+dir*radius*f*(.52f+.09f*Sin(i*12.9f))+off*.46f;
                        var inner=stage+dir*(1.64f+.66f*Sin(i*14));
                        Point(inner,split,.13f,rust,.74f*alpha);
                        Point(split,target,.092f,lemon,.81f*alpha,.21f);
                        Point(split,split+dir*.78f+off*(i%2==0?.71f:-.56f),.066f,ivory,alpha);
                        float lift=(i%3==0?2.97f:1.25f)*4*u*(1-u);
                        var head=target+up*lift+dir*(.36f+.61f*u);
                        Point(target,head,.21f,brass,alpha,.29f);
                        Point(target,head,.066f,ivory,.92f*alpha,.24f);
                        Point(head+dir*.16f,head+dir*(.18f+.61f*u)+up*.37f,.11f,lemon,alpha,.6f);
                        Glare(target,up,.59f,.34f,Tone(lemon,alpha));
                    }
                }
                if(dash!=null && (end==null || end.time<dash.time))
                {
                    float t=Max(0,now-dash.time);
                    var axis=Vector3.ProjectOnPlane(new Vector3(dash.dirX,0,dash.dirZ),eye.forward).normalized;
                    var normal=Normal(axis);
                    var source=up*2.17f;
                    float opacity=1-SmoothStep(0,1,(t-.23f)/.1f);
                    float reach=Min(8.5f,1.6f+36*t);
                    for(int n=0;n<9;n++)
                    {
                        float d=(n%2==0?1:-1)*(.78f+.39f*(n/2));
                        var p=source+normal*d-axis*(.76f+.12f*(n%3));
                        var tail=p-axis*(reach*(.57f+.24f*Sin(n*11+15*t)))+normal*d*(.29f+.14f*Cos(n*13));
                        Point(tail,p+axis*1.42f,.21f,brass,opacity*.87f,.86f);
                        Point(tail,p+axis,.068f,ivory,opacity,.81f);
                    }
                    Glare(source-axis*1.6f,axis,reach*.79f,1.27f,Tone(brass,.55f*opacity));
                }
                if(end!=null)
                {
                    float u=Clamp01((now-end.time)/.245f);
                    var p=new Vector3(end.x-feet.x,.15f,end.z-feet.z);
                    for(int i=0;i<8;i++)
                    {
                        var v=side*Cos(i*2.4f)+up*Sin(i*2.4f);
                        var q=p+up*.88f+v*(.21f+u*(1.65f+.49f*(i%3)));
                        Point(q,q+v*(.9f-.6f*u),.145f,i%2==1?lemon:brass,1-u);
                    }
                }
            }
        }
    }
}
