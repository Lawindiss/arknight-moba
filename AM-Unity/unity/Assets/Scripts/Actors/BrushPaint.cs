using UnityEngine;

namespace AshLan
{
    internal sealed partial class BrushImpact
    {
        sealed partial class Pulse
        {
            static readonly Color Ink=C(0x14192e);
            static float Fade(float t,float start,float end)=>1-Mathf.SmoothStep(0,1,(t-start)/(end-start));
            static float Snap(float t,float speed)=>1-Mathf.Exp(-Mathf.Max(t,0)*speed);
            Vector3 Angle(float radians)=>right*Mathf.Cos(radians)+up*Mathf.Sin(radians);
            Vector3 Normal(Vector3 d)=>up*Vector3.Dot(d,right)-right*Vector3.Dot(d,up);
            void Wash(Vector3 p,Vector3 d,float w,float h,Color c,bool dust=false,float seedValue=0)
            {
                if(c.a<.008f)return;
                Vector3 x=d*w,y=Normal(d)*h;
                int m=dust?3:2;
                paint.V(p-x-y,c,-1,-1,m,seedValue);
                paint.V(p-x+y,c,-1,1,m,seedValue);
                int i=paint.V(p+x-y,c,1,-1,m,seedValue);
                paint.V(p+x+y,c,1,1,m,seedValue);paint.Link(i);
            }

            // A taper with an asymmetric shoulder, a cut-out near the heel and a
            // second bevel on the long edge. UVs carry a progressive dry-brush mask.
            void Stroke(Vector3 tail,Vector3 tip,float w,float bow,Color c,float erosion=0,int tooth=1)
            {
                if(c.a<=.005f || w<=.001f)return;
                Vector3 d=tip-tail,n=Normal(d.normalized);
                for(int j=0;j<=7;j++)
                {
                    float t=j==0?0:j==1?.11f:j==2?.21f:j==3?.33f:j==4?.51f:j==5?.66f:j==6?.83f:1;
                    float b=j==0?.02f:j==1?.73f:j==2?.55f:j==3?1:j==4?.78f:j==5?.56f:j==6?.29f:.004f;
                    var mid=tail+t*d+n*(4*t*(1-t)*bow);
                    float lip=j==3?.43f:j==4?1.18f:1;
                    int k=paint.V(mid-n*(w*b*lip*tooth),c,t,-1,1,erosion);
                    paint.V(mid+n*(w*b*tooth),c,t,1,1,erosion);
                    if(j>0)paint.Link(k);
                }
            }
            void Facet(Vector3 p,Vector3 d,float length,float width,Color c)
            {
                if(c.a<=.004f)return;
                var n=Normal(d)*width;
                var q=p+length*d;
                paint.V(p,c,0,0,4);
                paint.V(p+length*.16f*d+n,c,1,.16f,4);
                int i=paint.V(p+length*.43f*d-n*.67f,c,-1,.43f,4);
                paint.V(q,c,0,1,4);paint.Link(i);
            }
            void LocalFlash(float t,float w)
            {
                float a=Fade(t,.063f,.245f),s=w*(.74f+.26f*Snap(t,33));
                var d=Angle(.54f);
                var u=Angle(-.19f);
                Vector3 tail=-d*s*.88f,tip=d*s*1.33f;
                Stroke(tail,tip,.32f*s,.16f*s,A(Ink,a));
                Stroke(tail,tip,.19f*s,.16f*s,A(tone,a));
                Stroke(-u*s*.75f,u*s*.81f,.11f*s,-.05f*s,A(hot,a));
                Wash(Vector3.zero,d,s,.63f*s,A(tone,Fade(t,.02f,.14f)));
                for(int i=0;i<4;i++)
                {
                    var v=Angle(2.28f*i+.65f);
                    Facet(v*s*(.41f+2.75f*t),v,s*(.38f-.74f*t),.085f*s,A(C(0xbde873),a));
                }
            }

            // Tufts in the upper canopy catch the impulse in travelling bands.
            // Each strip hinges at its own public root. The cut bank opens first,
            // the pale edges appear during the reversal and die back into the bed.
            void Wake(float t)
            {
                for(int i=0;i<tufts;i++)
                {
                    var pivot=anchors[i];
                    var offset=new Vector2(pivot.x,pivot.z);
                    float dist=offset.magnitude;
                    float side=Vector2.Dot(offset,new Vector2(-axis.y,axis.x))<0?-1:1;
                    float lag=t-(.011f+dist*.019f+.032f*R(153+i));
                    if(lag<0)continue;
                    bool fan=area || form==Form.Heavy;
                    var planar=fan?offset.normalized:axis*(form==Form.Slash?.36f:1f)+new Vector2(-axis.y,axis.x)*side*.94f;
                    // Dampen at the edge; retain independent blade phases.
                    planar*=Mathf.Lerp(1.1f,.71f,dist/4.8f)*(.85f+.3f*R(i+170));
                    var bent=new Vector3(planar.x,0,planar.y);
                    float a=Mathf.SmoothStep(0,1,lag/.032f)*Fade(t,.28f,.59f);
                    float spring=Mathf.Sin(lag*(23+R(116+i)*5)+.28f)*Mathf.Exp(-6.8f*lag);
                    float h=.81f+R(i+303)*1.09f;
                    var drift=right*(.21f+.64f*R(714+i))*SideSign(i)+up*h;
                    var blade=drift*(1-.86f*Mathf.Abs(spring))+bent*(spring*3.03f);
                    var q=pivot+blade;
                    float bend=side*(.087f+R(i+201)*.23f);
                    Stroke(pivot,q,.24f,bend,A(C(0x1d402f),a*.78f));
                    var light=Color.Lerp(C(0x8da45d),C(0xebedb5),Mathf.Abs(spring));
                    Stroke(pivot+blade*.13f,q+up*.085f,.16f,bend*.74f,A(light,a*(.52f+.34f*R(411+i))));
                    if(lag<.24f)
                        Stroke(pivot+blade*.38f,q,.078f,bend*.34f,A(hot,a*Fade(lag,.033f,.19f)*.76f));
                }
            }

            void Paint(float t)
            {
                float force=Snap(t+.009f,38);
                Vector3 p=up*(.19f+.23f*force);
                float weight=Fade(t,.090f,.235f);
                float peel=1-weight;
                float s=scale;
                float flash=Fade(t,.031f,.078f);
                bool slam=form==Form.Heavy;
                // Dark wedge under the fold. Its silhouette follows the sweep and
                // opens up a small break in the static lower grass canopy.
                float fold=Fade(t,.102f,.38f)*Snap(t,45);
                var slit=p-up*.68f;
                Wash(slit,forward,4.2f*s,(area||slam?2.6f:1.45f)*s,A(C(0x0a2321),fold*.86f),true,seed*.015f);
                if(!area && !slam)
                    Stroke(slit-forward*3.6f,slit+forward*3.43f,1.04f*fold,.26f,A(C(0x10282c),fold*.84f),t*1.8f);
                if(t<.59f)Wake(t);
                // Air wakes shear across the ground; they never form a full circle.
                if(t<.34f)
                {
                    for(int i=0;i<(slam?10:5);i++)
                    {
                        float h=t-R(13+i)*.055f;
                        if(h<0)continue;
                        var dir=area||slam?Angle(i*2.4f):forward*(R(19+i)*.72f+.35f)+cross*(R(37+i)-.5f);
                        var x=dir*Snap(h,9)*(1.35f+2.24f*R(22+i))*s;
                        var toneDust=form==Form.Frost?C(0xbfe8ed):form==Form.Fire?C(0x562e36):C(0xcabd87);
                        Wash(x+up*(h*2-.45f),right,(.53f+h*3.9f)*s,(.41f+2.5f*h)*s,
                            A(toneDust,(slam?.56f:.26f)*Fade(h,.047f,.28f)),true,i*3+h);
                    }
                    for(int i=0;i<3;i++)
                    {
                        float side=i==1?-1:1;
                        float dist=Snap(t,11)*(1.7f+.56f*i);
                        var a=-forward*(1.36f+i*.53f)+cross*(dist*.41f*side)-up*.4f;
                        Stroke(a,a+forward*(1.66f+2*force),.09f,dist*side*.73f,
                            A(C(0xe4f9cd),.53f*Fade(t,.042f,.26f)),t*3,side>0?1:-1);
                    }
                }
                if(t<.28f)
                {
                    float reach=force*(2.25f+.63f*s);
                    var f=forward*s;var n=cross*s;
                    switch(form)
                    {
                        case Form.Slash:
                            // Narrow scabbard cut with a torn parallel afterimage.
                            var d=(f+.54f*n).normalized;
                            Vector3 l=p-d*(reach*.94f),r=p+d*(reach*1.22f);
                            Stroke(l,r,.63f,-.87f,A(Ink,weight),peel);
                            Stroke(l+n*.08f,r+n*.08f,.39f,-.8f,A(tone,weight),peel);
                            Stroke(l,r,.15f,-.81f,A(hot,weight),peel);
                            Stroke(l-n*.63f,r*.84f,.105f,-.88f,A(tone,weight),peel);
                            break;
                        case Form.Heavy:
                            // A blunt, descending hammer and a fan of ochre splinters.
                            var floor=p-up*.7f;
                            Stroke(floor+up*3.9f-f*1.8f,floor-f*.18f,.92f,.38f,A(Ink,weight),peel);
                            Stroke(floor+up*3.6f-f*1.6f,floor,.57f,.42f,A(tone,weight),peel);
                            for(int i=0;i<7;i++){
                                var v=Angle(.12f+R(84+i)*2.83f);
                                Facet(floor+v*(.26f+peel),v,reach*(.36f+R(110+i)),.42f*weight,A(i%2==0?tone:Ink,weight));
                            }
                            break;
                        case Form.Shot:
                            Vector3 head=p+f*reach*1.55f,tail=p-f*reach;
                            Stroke(tail,head,.75f,.07f,A(Ink,weight),peel);
                            Stroke(tail+n*.04f,head,.43f,.05f,A(tone,weight),peel);
                            Stroke(tail*.71f,head,.192f,.04f,A(hot,weight),peel);
                            for(int i=0;i<4;i++){
                                float sign=i%2==0?1:-1;
                                var q=p+f*(.13f+.4f*i)+n*(sign*force*(.42f+i*.13f));
                                Stroke(q-f*.41f,q+f*(.94f+R(141+i)*1.5f)+n*(sign*.18f),.118f,.04f,A(hot,weight),peel);
                            }
                            break;
                        case Form.Arts:
                            for(int i=0;i<8;i++){
                                var v=Angle(2.4f*i+.57f*force+.81f*R(83+i));
                                var q=p+v*reach*(.42f+.79f*R(411+i))+up*t*4;
                                Facet(q*.56f,v,1.4f*weight,.27f,A(shade,weight));
                                Stroke(q*.46f,q,.47f,SideSign(i)*.71f,A(i%2==0?hot:tone,weight),peel);
                            }
                            break;
                        case Form.Fire:
                            for(int i=0;i<7;i++){
                                var x=p+Angle(i*2.4f)*force*(.25f+R(36+i)*1.4f)+up*(t*5);
                                float a=Fade(t,.064f+.008f*i,.20f+.012f*i);
                                Wash(x,up,1.5f,.94f,A(i%2==0?shade:tone,a*.9f),true,i+t*3);
                                var end=x+up*force*(1.1f+1.6f*R(i+8))+f*(R(i+5)-.22f)*1.73f;
                                Stroke(x-up*.86f,end,.53f*a,.52f*SideSign(i),A(tone,a),1-a);
                                Stroke(x-up*.54f,Vector3.Lerp(x,end,.84f),.24f*a,.32f*SideSign(i),A(C(0xffdf77),a),1-a);
                            }
                            break;
                        case Form.Lightning:
                            float arc=Fade(t,.074f,.154f);
                            for(int i=0;i<4;i++)
                            {
                                Vector3 v=i==0?f:Angle(2.41f*i+1.35f);
                                var node=p-v*.38f;
                                for(int j=0;j<5;j++){
                                    var next=node+v*(.59f+R(i*10+j)*.63f)+Normal(v)*SideSign(j)*(.26f+.71f*R(110+j+i*9));
                                    Stroke(node-v*.07f,next,.27f-j*.026f,0,A(shade,arc));
                                    Stroke(node-v*.07f,next,.127f-j*.014f,0,A(hot,arc));
                                    if(j==2)Stroke(next,next+v*.85f-Normal(v)*1.08f,.073f,0,A(tone,arc));
                                    node=next;
                                }
                            }
                            break;
                        case Form.Frost:
                            for(int i=0;i<9;i++){
                                var v=Angle(2.39f*i+.44f*R(i));
                                var q=p+v*(reach*.4f+2*t);
                                float len=(.62f+R(i+1)*1.92f)*force;
                                Facet(q,v,len,.37f,A(shade,weight));
                                Facet(q+Normal(v)*.115f,v,len,.26f,A(tone,weight));
                            }
                            break;
                    }
                    // The dark counterstroke stays slightly longer than the white core.
                    float glint=Fade(t,.052f,.16f);
                    if(glint>0)
                    {
                        Wash(p,forward,3.91f*s,2.1f*s,A(tone,glint*.60f));
                        var main=slam?up:form==Form.Slash?(forward+cross*.56f).normalized:form==Form.Fire?up:forward;
                        for(int j=0;j<4;j++)
                        {
                            float sign=SideSign(j);
                            var v=j==0?main:(main*(R(j*23+19)*1.6f-.86f)+Normal(main)*(sign*(.4f+.7f*R(203+j)))).normalized;
                            float span=(j==0?(area?1.81f:3.35f):.91f+1.18f*R(250+j))*(.68f+force*.42f)*s;
                            var notch=Normal(v)*(sign*.39f);
                            if(j>0){
                                var at=p+v*(span*.75f+peel)+notch;
                                Facet(at,v,.48f+.46f*R(22+j),.14f,A(hot,glint));
                            }
                            Stroke(p-v*.76f,p+v*span,.48f,.14f,A(Ink,glint*.94f),1-glint);
                            Stroke(p-v*.51f,p+v*span,.33f,.09f,A(tone,glint),1-glint);
                            Stroke(p-v*.4f,p+v*span*.86f,.18f,.05f,A(hot,flash),1-flash);
                        }
                        Wash(p,main,1.86f*s,1.12f*s,A(hot,flash*.95f));
                    }
                }
                Debris(t);
            }

            static float SideSign(int i)=>i%2==0?1:-1;
            void Debris(float t)
            {
                bool smash=form==Form.Heavy;
                for(int i=0;i<31;i++)
                {
                    float age=t-.089f*R(i*9+7);
                    if(age<0)continue;
                    bool leaf=i<16;
                    float life=leaf?.335f+.23f*R(i+214):.15f+.235f*R(i+71);
                    if(age>life)continue;
                    float fade=Fade(age,life*.57f,life);
                    float side=SideSign(i);
                    float r=R(160+i);
                    var drift=area||smash?Angle(2.4f*i+R(i+109)*1.16f)
                        :forward*((form==Form.Shot?1.59f:.88f)*r-.26f)+cross*side*(.31f+.74f*R(i+13));
                    var start=drift*(.59f+1.04f*R(239+i));
                    var q=start+drift*scale*(.66f+R(i+23))*3.16f*Snap(age,6);
                    float lift=(6.75f+9.28f*R(i+19))*(smash?1.3f:1);
                    float height=age*(lift-23.6f*age);
                    if(leaf && i%3==0)q+=right*(age*.82f*Mathf.Sin(age*19+i));
                    fade*=Mathf.Clamp01((height+1.1f)*2);
                    if(fade<.01f)continue;
                    q+=up*height;
                    if(!leaf)
                    {
                        var d=(drift+up*((lift-47.2f*age)*.055f)).normalized;
                        float len=(.22f+.86f*r)*fade;
                        if(form==Form.Frost || form==Form.Arts)Facet(q,d,len,.13f,A(tone,fade));
                        else Stroke(q-d*len,q,.096f+.058f*r,.015f,A(i%3==1?hot:tone,fade));
                        if(i%3==0)Wash(q,d,.47f,.28f,A(tone,fade*.89f));
                        continue;
                    }
                    // Each airborne blade turns around its spine, then rolls
                    // edge-on. A darker reverse face appears on the next half turn.
                    float spin=age*(9+21*R(i+341))*side;
                    float roll=Mathf.Cos(age*(19+22*r)+i*2.4f);
                    var along=Angle(spin+i*2.72f);
                    var n=Normal(along);
                    bool ash=form==Form.Fire && i%3==0;
                    float w=(.109f+.141f*r)*(.13f+.87f*Mathf.Abs(roll));
                    float lenLeaf=(.70f+1.03f*R(i+77))*(form==Form.Slash && i%2==0?.64f:1f)*(ash?.51f:1);
                    var baseColor=ash?C(0x342134):roll>0?C(0x77986a):C(0x224837);
                    var tip=ash?C(0xfe5932):C(0xc9db85);
                    for(int j=0;j<5;j++)
                    {
                        float u=j*.25f;
                        var mid=q+along*((u-.5f)*lenLeaf)+n*(u*(1-u)*roll*.56f);
                        var edge=n*w*(j==0?.19f:j==1?.89f:j==2?1:j==3?.68f:.015f);
                        var color=A(Color.Lerp(baseColor,tip,u*u),fade);
                        if(!ash && j>=2)
                            color=Color.Lerp(color,A(hot,fade),.64f*Fade(age,.04f,.22f));
                        int a=paint.V(mid-edge,color,-1,u,6,i);
                        paint.V(mid+edge,color,1,u,6,i);
                        if(j!=0)paint.Link(a);
                    }
                }
            }
        }
    }
}
