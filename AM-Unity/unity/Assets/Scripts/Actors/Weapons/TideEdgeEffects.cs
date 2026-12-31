#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
using static AshLan.Ink124;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Attack columns 12..17 sampled at 8x. F_L_Weapon is exchanged for
        // B_R_Weapon during the turn. Only the attached C_Weapon is sampled.
        static readonly Vector4[] skadiArc257D={
            new Vector4(-0.155583f,0.304152f,-0.807164f,0.197150f),
            new Vector4(-0.137487f,0.305032f,-0.762774f,0.081459f),
            new Vector4(-0.118971f,0.307185f,-0.695236f,-0.025838f),
            new Vector4(-0.116484f,0.307571f,-0.684734f,-0.039337f),
            new Vector4(-0.116484f,0.307571f,-0.684734f,-0.039337f),
            new Vector4(-0.116484f,0.307571f,-0.684734f,-0.039337f),
            new Vector4(-0.116484f,0.307571f,-0.684734f,-0.039337f),
            new Vector4(-0.005321f,0.309309f,-0.420328f,-0.078468f),
            new Vector4(0.009246f,0.293685f,-0.272433f,-0.129725f),
            new Vector4(0.028721f,0.282507f,-0.127283f,-0.138637f),
            new Vector4(0.052050f,0.276883f,0.004441f,-0.109873f),
            new Vector4(0.077941f,0.277657f,0.119683f,-0.101011f),
            new Vector4(0.104928f,0.285363f,0.263818f,-0.160884f),
            new Vector4(0.131449f,0.300193f,0.439171f,-0.175347f),
            new Vector4(0.155923f,0.321977f,0.631791f,-0.134121f),
            new Vector4(0.176838f,0.350196f,0.819506f,-0.028009f),
            new Vector4(0.192825f,0.383995f,0.905294f,0.163883f),
            new Vector4(0.202732f,0.422231f,0.946736f,0.372032f),
            new Vector4(0.205686f,0.463523f,0.941265f,0.585935f),
            new Vector4(0.201139f,0.506326f,0.888787f,0.794774f),
            new Vector4(0.220985f,0.596773f,0.866911f,0.630829f),
            new Vector4(0.131029f,0.664030f,0.695850f,0.964080f),
            new Vector4(0.040674f,0.690118f,0.462740f,1.160959f),
            new Vector4(-0.041203f,0.689782f,0.219996f,1.257664f),
            new Vector4(-0.111400f,0.672492f,-0.007488f,1.281512f),
            new Vector4(-0.169331f,0.644911f,-0.208061f,1.254251f),
            new Vector4(-0.215840f,0.611648f,-0.378006f,1.192764f),
            new Vector4(-0.252301f,0.575806f,-0.517640f,1.109560f),
            new Vector4(-0.283151f,0.523032f,-0.671330f,0.980936f),
            new Vector4(-0.294396f,0.434900f,-0.847912f,0.738279f),
            new Vector4(-0.284845f,0.374259f,-0.918643f,0.533949f),
            new Vector4(-0.270100f,0.333146f,-0.940015f,0.375677f),
            new Vector4(-0.255682f,0.304676f,-0.939363f,0.254649f),
            new Vector4(-0.243595f,0.284655f,-0.929586f,0.163097f),
            new Vector4(-0.235014f,0.270901f,-0.919980f,0.097103f),
            new Vector4(-0.228134f,0.260047f,-0.909036f,0.043326f),
            new Vector4(-0.223336f,0.251677f,-0.899950f,0.001262f),
            new Vector4(-0.220934f,0.245487f,-0.894163f,-0.029107f),
            new Vector4(-0.219371f,0.240111f,-0.889066f,-0.055153f),
            new Vector4(-0.219842f,0.236169f,-0.887615f,-0.072353f),
            new Vector4(-0.220984f,0.232699f,-0.887381f,-0.086670f),
            new Vector4(-0.221472f,0.230630f,-0.886535f,-0.096229f),
            new Vector4(-0.221229f,0.230134f,-0.886478f,-0.101019f),
            new Vector4(-0.220983f,0.229639f,-0.885380f,-0.105308f),
            new Vector4(-0.220735f,0.229145f,-0.883999f,-0.109465f),
            new Vector4(-0.220485f,0.228652f,-0.882482f,-0.113558f),
            new Vector4(-0.220232f,0.228160f,-0.880483f,-0.117405f),
            new Vector4(-0.219976f,0.227670f,-0.878465f,-0.121243f),
            new Vector4(-0.219719f,0.227180f,-0.876429f,-0.125070f),
        };

        static Vector4 TideKey257D(float f)
        {
            float sample=Mathf.Clamp((f-12f)*8f,0,skadiArc257D.Length-1);
            int k=Mathf.Min((int)sample,skadiArc257D.Length-2);
            // Avoid retracing the join at 14.5. This is a sub-frame only:
            // neither endpoint of an actual rendered sprite is adjusted.
            if(k==19 || k==20)
                return Vector4.LerpUnclamped(skadiArc257D[19],skadiArc257D[21],(sample-19)*.5f);
            return Vector4.LerpUnclamped(skadiArc257D[k],skadiArc257D[k+1],sample-k);
        }

        bool DrawTideEdge257D(Strike s,float t,float now)
        {
            if(bladeField257D==null || !inkSolo124)return false;
            if(!pigment124)PrepareInk124("skadi");
            if(!pigment124 || high124==null)return false;
            var e=s.launch;
            if(!bladeField257D.BladePose257D(e,Mathf.Max(0,now-snapshot.time),
                      out var feet,out var span,out var left,out var column))return false;
            if(!OnScreen(feet,span*1.55f))return true;
            if(column<0)
            {
                feet=Ground(s.start);
                if(Mathf.Abs(s.axis.x)>.05f)left=s.axis.x<0;
                column=14+Mathf.FloorToInt(4*t);
            }

            var x=left?-right124:right124;
            var y=up124;
            float weight=e.from==viewer?1:e.to==viewer?.83f:.59f;
            float fade=weight*(1-Ease((t-.24f)/.76f));
            var ink=high124;
            Vector3 At(Vector4 pt,float r)
                =>feet+span*(x*Mathf.LerpUnclamped(pt.x,pt.z,r)+y*Mathf.LerpUnclamped(pt.y,pt.w,r));
            // The upward sweep crests over the shoulder. Leave the crest
            // suspended as it dissolves, not a second strike behind the hero.
            float head=Mathf.Clamp(column,13,15);
            float tail=head<14?12.78f:Mathf.Min(head-.38f,13.18f+1.04f*t);
            var last=TideKey257D(tail);
            const int steps=32;
            float width=.012f;
            for(int i=1;i<=steps;i++)
            {
                float v=i/(float)steps;
                float f=Mathf.Lerp(tail,head,v);
                var next=TideKey257D(f);
                float w=.017f+(.235f-.07f*t)*Mathf.Sin(Mathf.PI*v*.77f);
                float a=fade*Ease(v*2.76f);
                var p=At(last,1);
                var q=At(next,1);
                var outerP=At(last,1+width*.28f);
                var outerQ=At(next,1+w*.28f);
                var insideP=At(last,1-width);
                var insideQ=At(next,1-w);
                var coreP=At(last,1-width*.58f);
                var coreQ=At(next,1-w*.58f);
                ink.Face(p,q,At(next,1.16f),At(last,1.16f),Cyan,a*.38f,0);
                ink.Face(insideP,insideQ,At(next,1-w*1.57f),At(last,1-width*1.57f),Azure,a*.52f,0);
                ink.Face(insideP,insideQ,coreQ,coreP,Night,a*.74f,a);
                ink.Face(coreP,coreQ,q,p,Sea,a,a*.71f);
                ink.Face(p,q,outerQ,outerP,Aqua,a,a*.58f);
                ink.Face(p,q,At(next,.974f),At(last,.974f),Star,a,a*.79f);
                if(i%7!=0)
                    ink.Face(At(last,1.084f),At(next,1.084f),At(next,1.096f),At(last,1.096f),
                             Sky,a*.79f,a*.087f);
                if(i%3==0)
                {
                    float drift=Mathf.Repeat(i*.618034f,1f);
                    var d=Vector3.Normalize(q-p);
                    var n=Vector3.Cross(camera.transform.forward,d);
                    var c=q+(q-feet)*(.08f+.06f*drift+.11f*t)+y*(.7f*t-1.30f*t*t);
                    ink.Gem(c,d*(.10f+.16f*drift),n*.054f,Ice,a*(.74f+.22f*drift));
                }
                width=w;
                last=next;
            }
            if(column<=15)
            {
                var handle=At(last,.1f);
                var tip=At(last,1);
                Vector3 normal=Vector3.Cross(camera.transform.forward,tip-handle).normalized;
                ink.Light(handle,tip,normal*.36f,Sky,fade*.64f);
                ink.Band(handle,tip,normal*.075f,Ice,fade*.11f,fade);
                ink.Soft(tip,x*.91f,y*.86f,Cyan,fade*.65f);
                ink.Star(tip,x*.70f,y*.64f,Star,fade*.91f);
            }

            if(HeroMeleeHit257D(e))
            {
                var at=Ground(s.start+s.axis)+y*2.21f;
                float flash=weight*(1-Ease(t/.50f));
                ink.Soft(at,x*1.22f,y*1.45f,Azure,flash*.63f);
                ink.Star(at,x*.93f-y*.21f,x*.35f+y*1.54f,Aqua,flash);
                ink.Star(at,x*.55f-y*.15f,x*.22f+y*.96f,Star,flash);
                for(int j=0;j<10;j++)
                {
                    float u=Mathf.Repeat(j*.618034f+e.id*.177f,1);
                    var rise=x*(3.6f*u-.98f)+y*(.72f+2*u+2.7f*Mathf.Repeat(j*.23f,1));
                    var c=at+rise*(.12f+.89f*t)-y*(1.96f*t*t);
                    var n=Vector3.Cross(camera.transform.forward,rise).normalized;
                    ink.Gem(c,rise*.087f,n*.063f,Sea,fade);
                    ink.Gem(c,rise*.051f,n*.043f,Ice,fade*.92f);
                }
            }
            return true;
        }
    }
}
#endif
