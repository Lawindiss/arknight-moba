using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        void Displace(SpellTrace row,Vector3 p,float t)
        {
            // Split the wake along the *resolved* blink. It contracts in thickness,
            // never travels between the two positions like a dash projectile.
            Vector3 cut=p+vertical*1.45f;
            float clear=Fade(t,.055f,.21f);
            if(row.showOrigin && t<.45f)
            {
                Vector3 start=Ground(row.origin)+vertical*1.48f;
                Vector3 axis=cut-start;
                Vector3 side=Vector3.Cross(axis,eye).normalized;
                float gap=axis.magnitude;
                if(gap>.85f)
                {
                    float squeeze=Rise(t,.115f);
                    for(int k=-1;k<=1;k+=2)
                    {
                        var collapse=start+side*((1-squeeze)*k*1.5f);
                        Sign(5,collapse,k*(3.9f-2.2f*squeeze),6.4f-1.8f*squeeze,clear,
                            -.22f,t*2,Ramp(t,.075f,.19f),.032f);
                    }
                    if(t<.16f)
                    {
                        float tear=Fade(t,.025f,.155f);
                        airPaint.Paint(0,(start+cut)*.5f,axis*1.05f,side*(.65f+3.8f*tear),tear,
                            -t*5,Ramp(t,.065f,.16f),.060f);
                        airPaint.Paint(3,start+axis*.27f,axis*.82f,side*5.3f,clear,-t*2.6f,
                            Ramp(t,.075f,.2f),.012f);
                    }
                    Sign(6,start,7*clear,5.4f,.8f*clear,.3f);
                    for(int j=0;j<6;j++)
                    {
                        float m=Ramp(t,.007f*j,.31f+.019f*j);
                        var plume=Lateral(1.69f*j+.5f)*(1.6f+j%4*.68f)*Rise(m,.84f);
                        var at=start+plume-vertical*(1.5f*m*m);
                        Sign(4,at,.42f+.21f*(j%3),.65f+.40f*(j%3),Fade(m,.23f,1),
                            j*2.3f+5*m,t,Ramp(m,.46f,1));
                    }
                }
            }
            float strike=Fade(t,.052f,.205f);
            float flare=.6f+.4f*Snap(t,.066f);
            float shock=Rise(t,.305f);
            Print(2,p,3.4f+7*shock,3.4f+7*shock,Fade(t,.075f,.31f),.27f+t*.85f,t,Ramp(t,.1f,.34f),.046f);
            Sign(6,cut,10*flare,5.1f,.77f*actionScale*Fade(t,.036f,.204f),.11f);
            Sign(1,cut,8.5f*flare,9.6f*flare*strike,strike*.99f,-.57f,t,Ramp(t,.086f,.206f));
            Sign(3,cut,9*flare,6*flare,strike*.46f*actionScale,-.15f,t,Ramp(t,.082f,.238f));
            for(int j=0;j<10;j++)
            {
                float life=Ramp(t,j%4*.012f,.28f+.037f*(j%8));
                float angle=2.39f*j+.2f;
                var dir=Lateral(angle);
                float q=Rise(life,.96f);
                var at=cut+dir*(.67f+(2.8f+j%4*.92f)*q)-vertical*life*life*1.15f;
                float h=.67f+.28f*(j%3);
                Sign(4,at,h*(.61f-.34f*q),h*(2.3f-1.62f*q),Ramp(t,0,.037f)*Fade(life,.20f,1)*actionScale,
                    angle-.91f+life*life*1.6f,t,Ramp(life,.62f,1));
            }
            Sign(7,cut,8.9f+3.6f*Rise(t,.42f),8.9f+3*t,Fade(t,.16f,.60f),-.2f,t,Ramp(t,.25f,.64f));
        }

        void MedicalSpiral(Vector3 feet,int side,float t)
        {
            // A twist travels up each flank. Only a narrow lip crosses the operator.
            float life=Ramp(t,0,.57f);
            float lift=Rise(life,.96f);
            float outAlpha=Fade(t,.24f,.57f)*actionScale;
            if(outAlpha<.01f)return;
            Vector3 prev=default,prevSide=default;
            float last=0;
            const int slices=20;
            for(int i=0;i<=slices;i++)
            {
                float f=i/(float)slices;
                float theta=f*3.32f+life*2.09f-1.67f;
                float sine=Mathf.Sin(theta),cosine=Mathf.Cos(theta);
                float r=(2.20f+.87f*Mathf.Sin(f*3.14f)+.12f*sine);
                float h=.10f+f*(1.12f+3.96f*lift)+life*.82f;
                var q=feet+horizontal*(side*r*cosine)+vertical*(h+.46f*sine);
                var across=(horizontal*(.26f+.54f*Mathf.Abs(cosine))+vertical*(side*.82f*sine)).normalized;
                float width=Mathf.Sin(f*3.14f)*(.47f+.88f*Mathf.Abs(cosine))*(1-.3f*life);
                var normal=across*width;
                float a=outAlpha*Ramp(f,0,.11f)*Fade(f,.84f,1)*(.49f+.45f*Mathf.Abs(cosine));
                if(i>0)
                {
                    var batch=sine>.92f?groundPaint:airPaint;
                    batch.Section(11,prev,q,prevSide,normal,(i-1)/(float)slices,f,last,a,-t*1.72f,.035f);
                }
                prev=q;prevSide=normal;last=a;
            }
        }

        void Rescue(SpellTrace row,Vector3 p,float t,Battlefield field)
        {
            var received=row.cast.hitTargets;
            float diameter=2*(row.cast.radius>0?row.cast.radius:12.6f);
            float size=diameter*(.16f+.84f*Rise(t,.38f))*1.20f;
            float alpha=received==null||received.Length==0?.32f:.69f;
            Print(10,p,size,size,actionScale*alpha*Fade(t,.070f,.32f),.12f+t*.27f,t,Ramp(t,.173f,.39f));
            if(received==null)return;
            foreach(string id in received)
            {
                var patient=Visible(id);
                if(patient?.alive!=true || !field.SpellPosition(patient,out var feet))continue;
                feet.y+=.1f;
                if(!OnScreen(feet,7))continue;
                float swell=Rise(t,.26f);
                Print(14,feet,3.5f+3.6f*swell,3.5f+3.6f*swell,.8f*actionScale*Fade(t,.125f,.414f),-swell*1.2f,t,Ramp(t,.18f,.45f),.055f);
                Sign(12,feet+vertical*1.65f,6.9f,5.4f,.72f*actionScale*Fade(t,.061f,.417f),0,t,.0f,.036f);
                for(int k=-1;k<=1;k+=2)
                {
                    float a=Mathf.Max(0,t-(k==1?.042f:0));
                    float climb=Rise(a,.61f);
                    float side=k*(1.89f+.6f*Mathf.Sin(climb*3.12f));
                    var pos=feet+horizontal*side+vertical*(.30f+3.48f*climb);
                    float lift=Fade(a,.21f,.582f);
                    MedicalSpiral(feet,k,a);
                    Sign(9,pos,-k*(2.3f+1.84f*climb),2.14f+3.18f*climb,lift*.71f*actionScale,
                        k*(.03f+climb*.56f),a*1.32f,Ramp(a,.12f,.52f),.046f);
                }
                // A cut medical tab rises on the shoulder, clear of face and nameplate.
                float lockTime=Mathf.Max(t-.055f,0);
                float seal=Snap(lockTime,.195f);
                float vis=Ramp(t,.045f,.087f)*Fade(t,.43f,.69f);
                var emblem=feet+horizontal*2.65f+vertical*(1.62f+Rise(t,.46f)*1.93f+t*.39f);
                Sign(15,emblem,3.9f-seal,3.9f-seal,vis*.60f,.23f*(1-seal),t,Ramp(t,.29f,.52f));
                Sign(8,emblem,2.15f*seal,2.15f*seal,vis,0,t,Ramp(t,.45f,.69f));
                for(int j=0;j<9;j++)
                {
                    float age=Ramp(t,.029f*j,.48f+.044f*j);
                    float flank=(1.25f+.61f*(j%4))*(j%2==0?1:-1);
                    float w=.24f+.18f*(j%3);
                    var dust=feet+horizontal*(flank+.25f*Mathf.Sin(j+age*3))+
                        vertical*(.3f+(.8f+3.1f*age)*(1+.12f*(j%3)));
                    Sign(13,dust,w,w,Mathf.Sin(age*Mathf.PI),.073f*j);
                }
            }
        }

        void Combust(Vector3 p,float t)
        {
            // One impact. A short, non-looping painted flipbook, never an aura.
            float boom=Fade(t,.045f,.154f);
            var root=p+vertical*.85f;
            Print(47,p,7.4f,6.1f,Fade(t,.12f,.58f),-.36f,t,Ramp(t,.17f,.62f),.057f);
            Sign(55,root+vertical*.62f,7.85f*Rise(t+.029f,.089f),6.9f,boom,.09f,t*3,Ramp(t,.045f,.19f),.036f);
            Sign(6,root+horizontal*.6f,7.1f,4.1f,boom*actionScale,.56f,t,0,0,0xffb137);
            if(t<.52f)
            {
                float f=15*Mathf.Clamp01(t/.51f);
                int step=Mathf.Min(14,(int)f);
                float blend=f-step;
                var center=root+vertical*1.27f+horizontal*.51f;
                float h=(5.2f+1.18f*Rise(t,.15f))*(.73f+.27f*actionScale);
                Sign(16+step,center,5.92f,h,1-.75f*blend,-.19f,t*2.5f,0,.071f);
                Sign(17+step,center,5.92f,h,blend,-.19f,t*2.5f,0,.071f);
                Sign(16+Mathf.Min(step+2,15),root-horizontal*1.58f+vertical*.88f,
                    -3.3f,4.57f,Fade(t,.11f,.33f),.23f,t*1.94f,0,.09f);
            }
            for(int j=0;j<14;j++)
            {
                float life=Ramp(t,(j%5)*.017f,.297f+.041f*(j%10));
                float arc=.62f+1.77f*(j%4);
                float dx=(j%2==0?1:-1)*(1.65f+.52f*(j%6));
                Vector3 at=root+horizontal*(dx*Rise(life,.94f))+
                    vertical*(life*(arc+4)-life*life*(j%3+4));
                float scale=.23f+.095f*(j%3);
                Sign(j%4==0?43:4,at,scale,scale*(3.5f-life*2),Ramp(t,0,.056f)*Fade(life,.22f,.98f)*actionScale,
                    Mathf.Atan2(arc-6*life,dx)-.88f,t,Ramp(life,.58f,.96f),0,j%3==0?0xff651dU:0xffba59U);
            }
        }

        void Lance(Vector3 p,float t)
        {
            // Resolve immediately at the authoritative camp. The column collapses
            // from its upper end, then the ground scar cools and flakes away.
            float impact=Rise(t+.012f,.10f);
            float shaft=Fade(t,.073f,.244f);
            var floor=p+vertical*.12f;
            float height=13.1f*(.38f+.62f*Fade(t,.095f,.224f));
            float w=(2.58f+2.09f*impact)*shaft*(.57f+.43f*actionScale);
            Print(47,p,9,9,Fade(t,.21f,.675f),0,t,Ramp(t,.29f,.70f),.031f);
            float fissure=5+5.55f*Rise(t,.195f);
            Print(41,p,fissure,fissure,(.68f+.32f*actionScale)*Fade(t,.232f,.68f),.095f,t,Ramp(t,.31f,.68f),.009f);
            float dust=3.7f+9.4f*Rise(t,.4f);
            Print(42,p,dust,dust,Fade(t,.102f,.488f)*.94f,-.65f,t*.55f,Ramp(t,.123f,.5f),.094f);
            Print(46,p,dust,dust,Fade(t,.048f,.26f),t*1.6f,t,Ramp(t,.073f,.3f),.029f);
            var apex=floor+vertical*(height*.455f);
            Sign(44,apex,6.79f,height*1.11f,actionScale*Fade(t,.079f,.253f),0,-5.1f*t,Ramp(t,.088f,.284f),.047f);
            Sign(40,apex,w,height,shaft,0,-3.42f*t,Ramp(t,.127f,.265f),.026f);
            Sign(45,floor+vertical*.88f,impact*8.36f,impact*5.4f,actionScale*Fade(t,.066f,.214f),0,t*2,Ramp(t,.11f,.254f),.071f);
            for(int i=0;i<13;i++)
            {
                float z=Ramp(t,.014f*(i%4),.29f+.05f*(i%6));
                float angle=i*2.39996f;
                Vector3 chip=p+PlaneDirection(angle)*((3.16f+.77f*(i%4))*Rise(z,1))+
                    vertical*(Mathf.Sin(Mathf.PI*z)*(1.15f+(i%4)*.68f));
                bool stone=i%3==0;
                float s=stone?.75f:.33f;
                Sign(stone?43:4,chip,s,s*(stone?1.26f:3.31f-z*1.86f),
                    actionScale*Ramp(t,0,.06f)*Fade(z,.48f,.98f),angle+z*(stone?4:1),z,Ramp(z,.67f,1));
            }
        }
    }
}
