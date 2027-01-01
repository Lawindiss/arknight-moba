#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using System;
using UnityEngine;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {

        // Read the *projected* field. Its direction stays at cast heading and
        // its centre moves with the caster. Height is decoration above the rim,
        // never a world-space offset to the range or a full screen decal.
        void Scriptorium124(Script124 k,LogosField f,float now)
        {
            bool hostile=f.team!=team;
            bool mastered=Evolved124(k.caster,2);
            Ink124 edge=hostile?Coral:Sky, deep=hostile?Red:Night, air=hostile?Ember:Azure;
            Ink124 trim=mastered?Gold:Ice;
            const int n=96;
            float span=f.arc*Mathf.Deg2Rad;
            float start=f.dir-span*.5f;
            float age=Mathf.Max(0,now-k.rStart);
            float progress=Mathf.Repeat(age/.6f,1);
            float pulse=1-Mathf.SmoothStep(0,1,Mathf.Min(1,progress*2.5f));
            float open=Mathf.SmoothStep(0,1,age/.29f);
            float glow=.83f+.17f*pulse;
            var center=Ground(new Vector2(f.x,f.z));
            var d=low124;
            Vector3 last=Vector3.zero,prevOut=Vector3.zero;
            for(int i=0;i<=n;i++)
            {
                float a=start+span*i/n;
                var outward=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var side=new Vector3(-outward.z,0,outward.x);
                var rim=Ground(new Vector2(f.x+f.rad*outward.x,f.z+f.rad*outward.z));
                if(i>0)
                {
                    // Constant weight outside, paler around the actor to avoid hiding the lane.
                    d.Tri(last,center,rim,deep,.284f+.044f*pulse,.075f);
                    d.Face(last,rim,rim-outward*2.91f,last-prevOut*2.91f,air,.27f*glow,0);
                    d.Face(last,rim,rim-outward*.96f,last-prevOut*.96f,edge,.45f*glow,.017f);
                    d.Face(last+prevOut*.074f,rim+outward*.074f,rim-outward*.36f,last-prevOut*.36f,Ink,.95f,.84f);
                    d.Face(last,rim,rim-outward*.177f,last-prevOut*.177f,edge,1,.94f);
                    d.Face(last,rim,rim-outward*.065f,last-prevOut*.065f,Star,.88f,.39f);
                    if((i-1)%12<10)
                        d.Face(last-prevOut*.78f,rim-outward*.78f,rim-outward*.874f,last-prevOut*.874f,edge,.76f,.68f);
                    if((i-1)%8<6)
                        d.Face(last-prevOut*1.94f,rim-outward*1.94f,rim-outward*2.018f,last-prevOut*2.018f,trim,.52f,.4f);
                    float pos=progress*.73f+.17f;
                    var waveA=Vector3.Lerp(center,last,pos);
                    var waveB=Vector3.Lerp(center,rim,pos);
                    float strength=Mathf.Sin(progress*Mathf.PI)*.12f;
                    d.Face(waveA,waveB,waveB-outward*1.83f,waveA-prevOut*1.83f,edge,strength,0);
                    d.Face(waveA,waveB,waveB-outward*.096f,waveA-prevOut*.096f,edge,strength*1.61f,0);
                }
                if((i&1)==0)
                {
                    float size=i%8==0?.72f:i%4==0?.46f:.23f;
                    d.Band(rim-outward*1.03f,rim-outward*(1.03f+size),side*.087f,trim,.87f,.57f);
                }
                if(i==0 || i==n)
                {
                    var w=side*(i==0?1:-1);
                    d.Face(center,rim,rim+w*1.78f,center+w*.22f,air,.21f,0);
                    d.Band(center,rim,w*.38f,Ink,.86f,1);
                    d.Band(center,rim,w*.156f,edge,.76f,1);
                    d.Band(center+outward*3.4f+w*.49f,rim-outward*1.9f+w*.49f,w*.078f,trim,.44f,.88f);
                    for(int j=1;j<=4;j++)
                        d.Gem(Vector3.Lerp(center,rim,.16f+j*.16f),outward*.44f,w*.16f,Ice,.91f);
                }
                if(i%8==0)
                {
                    var p=rim-outward*1.01f;
                    d.Gem(p,outward*.94f,side*.53f,Ink,.99f);
                    d.Gem(p,outward*.75f,side*.39f,edge,.95f);
                    d.Gem(p,outward*.52f,side*.27f,deep,1);
                    d.Gem(p,outward*.31f,side*.116f,trim,.97f);
                    if(i%16==0)Spire124(p,i/16,age,open,pulse,edge,trim,air);
                    else d.Star(rim-outward*.24f,outward*.48f,side*.41f,Ice,.91f);
                }
                prevOut=outward;last=rim;
            }
            // Lift scattered ink fragments between the inscriptions. Keep the
            // moving ring inside the static edge, and never span the dead angle.
            for(int j=0;j<27;j++)
            {
                float phase=Mathf.Repeat(j*.618034f+age*(.41f+.034f*(j%5)),1);
                float h=start+(.025f+.95f*Mathf.Repeat(j*.381966f+.04f*phase,1))*span;
                float r=f.rad*(.55f+.38f*Mathf.Repeat(j*.76f,1));
                var at=Ground(new Vector2(f.x+Mathf.Cos(h)*r,f.z+Mathf.Sin(h)*r));
                var q=at+up124*(.17f+phase*(1.5f+.71f*(j%4)));
                var axis=up124+right124*.35f;
                float a=Mathf.Sin(Mathf.PI*phase)*open;
                high124.Band(q-axis*.81f,q,right124*.057f,edge,0,a*.66f);
                high124.Gem(q,axis*.27f,right124*.079f,Ink,a*.93f);
                high124.Gem(q,axis*.176f,right124*.051f,j%3==0?trim:edge,a);
            }
            var x=right124;
            var y=up124;
            // Floating quills flank the shoulders. The middle is left open for the face.
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 h=x*s;
                for(int j=0;j<(haveScripts?1:3);j++)
                {
                    float a=(.83f-.32f*j)+.061f*Mathf.Sin(2.1f*age+j);
                    var v=h*Mathf.Cos(a)+y*Mathf.Sin(a);
                    var w=y*Mathf.Cos(a)-h*Mathf.Sin(a);
                    float size=(1.12f-.173f*j)*open;
                    var p=center+y*(3.14f-.4f*j)+v*(3.14f+(.27f*pulse));
                    if(haveScripts)
                    {
                        var spark=p+h*.73f;
                        high124.Star(spark,x*.78f,y*1.08f,trim,open*glow);
                        high124.Band(spark-y*1.9f,spark,h*.074f,edge,0,open*.91f);
                    }
                    else Quill124(p,v*size,w*size,j==0?trim:edge,open*(1-j*.14f),j==0);
                }
                d.Arc(center,Vector3.right,Vector3.forward,3.6f+.28f*pulse,.135f,age+s*1.57f,2.54f,edge,.81f,23);
            }
        }

        void Spire124(Vector3 foot,int index,float t,float open,float pulse,Ink124 edge,Ink124 trim,Ink124 air)
        {
            var d=high124;
            var x=right124;
            var y=up124;
            bool anchor=index==0 || index==6 || index==3;
            float h=(anchor?4.43f:3.18f)+.24f*Mathf.Sin(t*3.1f+index)+pulse*.39f;
            var p=foot+y*(open*h);
            float strength=open*(anchor?.97f:.83f);
            d.Light(foot,p,x*.75f,air,.32f*strength);
            d.Band(foot,p,x*.096f,edge,.82f*strength,.21f*strength);
            d.Star(foot,x*.9f,y*.73f,Ice,strength*.93f);
            d.Gem(p,y*1.33f,x*.43f,Ink,strength);
            d.Gem(p,y*1.14f,x*.31f,trim,strength);
            d.Gem(p,y*.94f,x*.22f,Ink,strength);
            d.Gem(p,y*.49f,x*.098f,edge,strength);
            for(int s=-1;s<=1;s+=2)
            {
                var left=p+x*(s*.51f);
                d.Band(left-y*.39f,left+y*.39f,x*.083f,edge,strength*.91f,strength*.54f);
                d.Gem(left+y*.64f,y*.13f,x*.084f,Ice,strength);
                float a=Mathf.Repeat(.94f*t+.27f*index+.21f*s,1);
                var glint=foot+x*s*(.34f+a*.49f)+y*(a*(h+1.13f));
                d.Gem(glint,y*.29f,x*.057f,trim,Mathf.Sin(Mathf.PI*a)*strength);
            }
            if(anchor)d.Star(p+y*1.12f,x*.65f,y*.73f,Star,strength*(.68f+.32f*pulse));
        }
    }
}
#endif
