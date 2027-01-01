using System.Collections.Generic;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        Texture2D calciumInk;
        readonly List<Unit> gauntlets=new List<Unit>(2);

        void WarmCalcium()
        {
            if(calciumInk==null)calciumInk=Resources.Load<Texture2D>("SkillFX/CalciumInk");
        }
        void InkPlate(int tile,Vector3 point,Quaternion rotation,float w,float h,float a,bool floor=false)
        {
            if(a<.008f || calciumInk==null)return;
            pool.Draw(point,rotation,new Vector2(w,h),new Vector4(-2,tile,4,4),
                new Color(1,1,1,Mathf.Min(1,a)),calciumInk,fixedOrder:floor?TrailOrder+1:0);
        }

        static float Swell(float u){u=1-Mathf.Clamp01(u);return 1-u*u*u;}
        Quaternion ShotFacing(Vector2 axis,out Vector3 forward)
        {
            var t=camera.transform;
            var relative=t.InverseTransformDirection(new Vector3(axis.x,0,axis.y));
            var heading=t.rotation*Quaternion.AngleAxis(Mathf.Atan2(relative.y,relative.x)*Mathf.Rad2Deg,Vector3.forward);
            forward=heading*Vector3.right;
            return heading;
        }
        bool InjectorFlight(WorldEffect shot,Vector2 point)
        {
            var origin=new Vector2(shot.ox,shot.oz);
            var axis=new Vector2(shot.tx,shot.tz)-origin;
            if(axis.sqrMagnitude<.0001f)axis=point-origin;
            if(axis.sqrMagnitude<.0001f)return false;
            var at=Ground(point);
            if(!OnScreen(at,5))return false;
            WarmCalcium();
            var pose=ShotFacing(axis,out var tangent);
            float length=(point-origin).magnitude;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(length/10));
            // The tail leaves her raised barrel, then follows only sampled server
            // positions. Never infer an unseen endpoint from the victim.
            var cam=camera.transform;
            float sign=Vector3.Dot(cam.right,tangent)>=0?1:-1;
            // Hand-to-world handoff. In the first frames even vertical shots
            // start at the muzzle on the facing side of the two-dimensional rig.
            var hub=at+cam.up*Mathf.Lerp(3.17f,1.70f,t)+cam.right*(3.03f*sign*(1-t));
            hub-=tangent*(1.16f-.35f*t);
            InkPlate(0,hub,pose,4.25f+.55f*t,1.85f,.98f);
            return true;
        }

        bool MedicBurst(Burst b,float age)
        {
            var c=b.cue;
            var ct=camera.transform;
            bool needle=c.evt?.action=="injector";
            var pos=Ground(c.target);
            var rot=ShotFacing(c.direction,out var along);
            float gain=ReduceFlashes?.69f:1;
            if(c.slot==0 && needle && !c.hit)
            {
                var unit=Visible(c.from);
                if(unit==null || !unit.alive || unit.stun>0)return true;
                float f=age-.16f;
                if(f<-.10f || f>.21f)return true;
                float posX=Vector3.Dot(along,ct.right)<0?-1:1;
                var muzzle=Ground(new Vector2(unit.x,unit.z))+ct.up*3.17f+ct.right*(3.28f*posX);
                float spark=f<.025f?Swell((f+.10f)/.125f):Mathf.Max(0,1-(f-.025f)/.165f);
                float e=Swell(f/.125f);
                InkPlate(1,muzzle+along*(e*.38f),rot,.84f+2.36f*e,.8f+1.75f*e,spark*gain);
                return true;
            }
            if(c.slot==0 && c.hit && (needle || c.evt?.type=="hit"))
            {
                bool heal=needle;
                var center=pos+ct.up*1.75f;
                float p=Swell(age/.20f);
                float a=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.06f)/(heal?.34f:.19f)));
                if(heal && b.clip!=null && age<b.clip.duration)
                {
                    var tex=SkillLibrary.Resolve(b.clip);
                    if(tex!=null)DrawClip(b.clip,tex,age,pos,c.direction,true,.68f*gain,false,.8f);
                }
                if(heal)
                    InkPlate(2,center+ct.right*1.34f+ct.up*p*1.8f,ct.rotation,1.2f+p*1.36f,1.25f+p*1.36f,a*gain);
                else
                {
                    InkPlate(14,center,rot,2.62f+5.19f*p,2.1f+4.02f*p,a*gain);
                    InkPlate(3,center,rot,1.6f+2.65f*p,1.55f+1.9f*p,a*gain);
                }
                return true;
            }
            if(c.slot!=2)return false;
            if(c.hit && c.evt?.type=="hit")
            {
                float p=Swell(age/.24f),a=1-Mathf.Clamp01(age/.31f);
                var center=pos+ct.up*1.74f;
                InkPlate(3,center,rot,3.5f+p*3,3+p*1.6f,gain*a);
                InkPlate(9,center,rot,1+p*7,2+p*5,gain*a);
                return true;
            }
            if(c.evt?.action!="calcium")return false;
            // Contact appears only on the authoritative completion of R2.
            float spread=Swell(age/.39f);
            float fade=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.2f)/.59f));
            InkPlate(7,pos,Horizontal,4+spread*11,4+spread*11,fade*gain,true);
            InkPlate(11,pos,Horizontal,4+spread*25,4+spread*25,(1-spread)*.96f,true);
            InkPlate(9,pos+ct.up*(spread*2),ct.rotation,3+spread*14,3+spread*9,fade*gain);
            for(int j=0;j<3;j++)
            {
                float local=age-.041f*j;
                if(local<0 || local>.44f)continue;
                float open=Swell(local/.18f);
                float fall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,.44f,local));
                float size=(1-fall)*open;
                float side=j==1?-1:1;
                var ridge=pos+ct.right*(side*(2+open*(j==2?5:2.2f)))+ct.up*(1.1f*size-(j==2?1:0));
                var tilt=ct.rotation*Quaternion.AngleAxis(-side*16,Vector3.forward);
                InkPlate(15,ridge,tilt,3+2*open,(j==2?2.8f:4.4f)*size,.84f*gain*(1-fall));
            }
            return false;
        }
        // Leave the ordinary contact intact if fog, load or pooling dropped
        // the authored impact. Never suppress shield and critical feedback.
        internal bool HasMedicineContact(int id)
        {
            if(!calciumInk)return false;
            foreach(var b in bursts)
            {
                var c=b.cue;
                if(c.hero=="saria" && c.hit && (c.slot==0 || c.slot==2) &&
                   c.evt?.type=="hit" && c.evt.id==id)return true;
            }
            return false;
        }

        void DrawGauntlets(float elapsed)
        {
            var ct=camera.transform;
            foreach(var u in gauntlets)
            {
                var s=CalciumState.Read(u);
                if(s==null)continue;
                var at=Ground(new Vector2(u.x,u.z));
                if(!OnScreen(at,12))continue;
                var dir=new Vector2(s.dx,s.dz);
                var r=ShotFacing(dir,out var axis);
                var side=ct.right*(s.FacingLeft(camera)?-1:1);
                float t=s.age+elapsed;
                float gain=ReduceFlashes?.68f:1;
                if(s.phase=="brace")
                {
                    float k=s.charge;
                    var hand=at+side*Mathf.Lerp(1.44f,1.06f,Swell(t/.67f))+ct.up*1.99f;
                    var spin=ct.rotation*Quaternion.AngleAxis(-t*74,Vector3.forward);
                    float a=Mathf.Min(1,t*6)*gain;
                    float w=2+1.42f*k+.16f*Mathf.Sin(t*19);
                    InkPlate(4,hand,spin,w,w,a*.95f);
                    float whirl=w*1.28f+.08f*Mathf.Sin(27*t);
                    InkPlate(12,hand,ct.rotation*Quaternion.AngleAxis(t*142,Vector3.forward),
                        whirl,whirl,a*(.65f+.31f*k));
                    // Telegraph the selected heading from under the knuckles.
                    var forward=new Vector3(dir.x,0,dir.y);
                    if(forward.sqrMagnitude>.1f)
                        InkPlate(5,at+forward*(2.65f+k*1.4f),Quaternion.LookRotation(Vector3.up,Vector3.Cross(Vector3.up,forward)),2.5f+k*1.66f,3.4f+.9f*k,a*.51f,true);
                    if(k>.87f)
                    {
                        float peak=Mathf.Clamp01((k-.87f)/.13f);
                        float flash=peak*(1-Mathf.Clamp01((t-1.5f)/.19f));
                        float size=3.68f+flash*4.43f;
                        InkPlate(13,hand,ct.rotation,size,1.6f+2.1f*flash,gain*peak*(.7f+.3f*flash));
                    }
                    for(int j=0;j<2;j++)
                    {
                        float f=Mathf.Repeat(t*1.95f+j*.5f,1);
                        float size=8.25f-6.4f*Swell(f);
                        InkPlate(9,hand,spin*Quaternion.AngleAxis(j*94,Vector3.forward),size,size,
                            a*Mathf.Sin(f*Mathf.PI)*(.52f+.35f*k));
                    }

                }
                else if(s.phase=="drive")
                {
                    float k=s.charge;
                    float phase=t/Mathf.Max(.05f,s.age+s.remaining);
                    float extension=Swell(phase/.35f);
                    var face=at+ct.up*1.9f+axis*(1.05f+1.42f*extension);
                    float w=4.4f+k*2.2f;
                    InkPlate(6,face-axis*(w*.74f),r,(5+k*6)*extension,4.3f+k*2.3f,.94f*gain);
                    InkPlate(5,face,r,w,w,.99f*gain);
                    InkPlate(9,face-axis*1.5f,r,5+6*extension,5+4*k,gain*.84f);
                    InkPlate(6,at-axis*2,r,5+4*k,2.65f,.45f*gain);
                }
                else if(s.phase=="ready" && t<.32f)
                {
                    float f=Swell(t/.32f);
                    InkPlate(7,at,Horizontal,3+f*6,3+f*6,(1-t/.32f)*.65f,true);
                    InkPlate(9,at+ct.up*1.3f+axis*1.7f,r,2+9*f,2+6*f,(1-t/.32f)*gain);
                }
                else if(s.phase=="ground")
                {
                    var spin=Horizontal*Quaternion.AngleAxis(42*t,Vector3.forward);
                    float up=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.2f,.63f,t));
                    float fall=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.69f,.98f,t));
                    float k=Swell(t/.76f);
                    var fist=at+ct.up*(1.9f+1.63f*up-3.12f*fall)+side*(1.23f+up*.57f);
                    InkPlate(8,at,spin,12-k*4,12-k*4,Mathf.Min(.76f,4*t),true);
                    InkPlate(4,fist,ct.rotation*Quaternion.AngleAxis(t*-95,Vector3.forward),1.7f+2*k,1.7f+2*k,gain*k);
                    InkPlate(12,fist,ct.rotation*Quaternion.AngleAxis(t*114,Vector3.forward),2+1.63f*up,2+1.63f*up,gain*k);
                    InkPlate(9,at+ct.up*(1+up-fall),spin,11-6*fall,11-6*fall,k*.94f);
                    if(fall>.02f)InkPlate(6,fist+ct.up*1.6f,ct.rotation*Quaternion.AngleAxis(-86,Vector3.forward),4.2f,2.9f,gain*fall);
                }
            }
        }
    }
}
