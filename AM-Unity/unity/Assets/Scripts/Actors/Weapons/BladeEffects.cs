#if (UNITY_STANDALONE_WIN || UNITY_ANDROID) && !UNITY_EDITOR
using UnityEngine;
using static AshLan.Ink124;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        // Skill layers render just before DrawPose. Sample a COPY of the
        // interpolation cursor to get the same feet and frame as the sprite.
        internal bool BladePose257D(CombatEvent e,float elapsed,out Vector3 feet,out float span,
                                    out bool left,out int column)
        {
            feet=default;span=0;left=false;column=-1;
            if(e.from==null || !actors.TryGetValue(e.from,out var a) || a.art!=e.hero ||
               !a.root || !a.root.activeSelf || !a.image || a.sheet==null || a.sheet.columns!=24 ||
               a.unit?.alive!=true || a.unit.hero!=e.hero)return false;
            var path=a.path;
            feet=a.blendDuration>0?path.Sample(elapsed+firstFrame):a.root.transform.position;
            span=a.baseScale.x;
            left=a.image.flipX;
            if(a.pose.row==2 && a.unit.attack188?.id==e.attack188Id)
                column=Mathf.Clamp(Mathf.FloorToInt(a.pose.At(elapsed)*24),0,23);
            return span>0;
        }
    }

    internal sealed partial class SkillPresentation
    {
        internal Battlefield bladeField257D;

        // F_Weapon, visible Attack row: xy hilt, zw tip. Extracted directly
        // from the 2.5.4 rig, at 8 samples per sprite from column 6 to 12.
        // Coordinates already include the same pivot and standing scale as
        // bake-actors254. Mesh width is specified independently from reach.
        static readonly Vector4[] bladeArc257D={
            new Vector4(0.092106f,0.709388f,-0.235369f,1.243918f),
            new Vector4(0.119492f,0.702372f,-0.148162f,1.268540f),
            new Vector4(0.146201f,0.691831f,-0.058188f,1.283107f),
            new Vector4(0.181565f,0.671620f,0.070480f,1.286526f),
            new Vector4(0.215094f,0.643281f,0.206428f,1.267299f),
            new Vector4(0.248474f,0.600147f,0.366448f,1.212105f),
            new Vector4(0.273419f,0.541745f,0.531620f,1.107962f),
            new Vector4(0.281220f,0.470141f,0.680241f,0.946442f),
            new Vector4(0.262573f,0.390360f,0.786257f,0.722816f),
            new Vector4(0.211204f,0.317250f,0.814515f,0.456535f),
            new Vector4(0.133667f,0.269772f,0.746994f,0.194164f),
            new Vector4(0.075866f,0.258174f,0.654599f,0.043970f),
            new Vector4(0.074244f,0.259115f,0.650345f,0.037931f),
            new Vector4(0.072623f,0.260065f,0.646008f,0.031932f),
            new Vector4(0.071005f,0.261023f,0.641590f,0.025975f),
            new Vector4(0.069390f,0.261986f,0.637092f,0.020058f),
            new Vector4(0.067763f,0.262947f,0.632450f,0.014062f),
            new Vector4(0.066128f,0.263917f,0.627687f,0.008051f),
            new Vector4(0.064496f,0.264895f,0.622840f,0.002089f),
            new Vector4(0.062873f,0.265869f,0.617916f,-0.003838f),
            new Vector4(0.061285f,0.266823f,0.612998f,-0.009631f),
            new Vector4(0.059711f,0.267783f,0.608043f,-0.015319f),
            new Vector4(0.058135f,0.268749f,0.602991f,-0.020987f),
            new Vector4(0.056584f,0.269678f,0.597884f,-0.026649f),
            new Vector4(0.055147f,0.270577f,0.593117f,-0.031752f),
            new Vector4(0.053716f,0.271482f,0.588303f,-0.036790f),
            new Vector4(0.052297f,0.272365f,0.583423f,-0.041833f),
            new Vector4(0.050988f,0.273181f,0.578842f,-0.046484f),
            new Vector4(0.049774f,0.273977f,0.574598f,-0.050639f),
            new Vector4(0.048563f,0.274779f,0.570309f,-0.054761f),
            new Vector4(0.047399f,0.275493f,0.566031f,-0.058925f),
            new Vector4(0.046450f,0.276146f,0.562624f,-0.062054f),
            new Vector4(0.045502f,0.276801f,0.559190f,-0.065163f),
            new Vector4(0.044583f,0.277401f,0.555758f,-0.068309f),
            new Vector4(0.043776f,0.277936f,0.552725f,-0.071042f),
            new Vector4(0.043103f,0.278428f,0.550266f,-0.073141f),
            new Vector4(0.042431f,0.278913f,0.547782f,-0.075256f),
            new Vector4(0.041804f,0.279308f,0.545328f,-0.077453f),
            new Vector4(0.041266f,0.279678f,0.543272f,-0.079217f),
            new Vector4(0.040846f,0.280009f,0.541741f,-0.080434f),
            new Vector4(0.040435f,0.280305f,0.540181f,-0.081729f),
            new Vector4(0.040052f,0.280544f,0.538644f,-0.083078f),
            new Vector4(0.039669f,0.280783f,0.537102f,-0.084422f),
            new Vector4(0.039448f,0.280972f,0.536314f,-0.085005f),
            new Vector4(0.039244f,0.281124f,0.535537f,-0.085630f),
            new Vector4(0.039062f,0.281226f,0.534773f,-0.086314f),
            new Vector4(0.038880f,0.281327f,0.534008f,-0.086998f),
            new Vector4(0.038698f,0.281429f,0.533242f,-0.087680f),
            new Vector4(0.038615f,0.281499f,0.532939f,-0.087905f),
        };

        static Vector4 BladePoint257D(float column)
        {
            float sample=Mathf.Clamp((column-6)*8,0,bladeArc257D.Length-1);
            int k=Mathf.Min((int)sample,bladeArc257D.Length-2);
            return Vector4.LerpUnclamped(bladeArc257D[k],bladeArc257D[k+1],sample-k);
        }

        // Only confirmed hits (including absorbed attacks) receive contact
        // sparks. A blocked or cancelled attack can keep its physical swing.
        bool HeroMeleeHit257D(CombatEvent e)
        {
            if(e.whiff || e.attack188Id<=0 || Visible(e.to)==null || snapshot.events==null)return false;
            for(int i=snapshot.events.Length-1;i>=0;i--)
            {
                var h=snapshot.events[i];
                if(h!=null && h.type=="hit" && h.audioSlot<0 && h.attack188Id==e.attack188Id &&
                    h.from==e.from && h.to==e.to && (h.n>0 || h.absorbed171>0) && h.time<=snapshot.time)
                    return true;
            }
            return false;
        }

        bool DrawBlade257D(Strike s,float t,float now)
        {
            if(bladeField257D==null || !inkSolo124)return false;
            if(!pigment124)PrepareInk124("talulah");
            if(!pigment124 || high124==null)return false;
            var e=s.launch;
            if(!bladeField257D.BladePose257D(e,Mathf.Max(0,now-snapshot.time),
                      out var feet,out var span,out var left,out var column))return false;
            if(!OnScreen(feet,span*1.55f))return true;

            // Stop carrying a committed arc if the caster has already entered
            // another pose. A moving unit cannot drag old fire across the field.
            if(column<0)
            {
                feet=Ground(s.start);
                if(Mathf.Abs(s.axis.x)>.05f)left=s.axis.x<0;
                column=7+Mathf.FloorToInt(6*t);
            }
            var x=left?-right124:right124;
            var y=up124;
            var ink=high124;
            var local=e.from==viewer;
            float visibility=local?1:e.to==viewer?.83f:.6f;
            float decay=1-Ease((t-.28f)/.72f);
            float a=visibility*decay;
            int end=Mathf.Clamp(column,7,12);
            Vector3 Offset(Vector4 k,float radial)
                =>feet+span*(x*Mathf.LerpUnclamped(k.x,k.z,radial)+y*Mathf.LerpUnclamped(k.y,k.w,radial));

            // The outside edge terminates at the actual weapon tip on each
            // sprite change. The trailing ribbon tightens only towards the end.
            var pose=BladePoint257D(end);
            var tip=Offset(pose,1);
            var hilt=Offset(pose,.14f);
            float tail=6.10f+.81f*t+.13f*t*t;
            tail=Mathf.Min(tail,end-.18f);
            // Concentrate subdivisions on the fast overhead cut. The final
            // half of the source animation is a nearly stationary recovery.
            float cut=Mathf.Min(7.5f,end);
            const int steps=27;
            var prev=BladePoint257D(tail);
            float prior=0,priorWidth=.018f;
            int total=end==7?steps:steps+5;
            for(int i=1;i<=total;i++)
            {
                float f=i<=steps?Mathf.Lerp(tail,cut,(float)i/steps):Mathf.Lerp(cut,end,(i-steps)/5f);
                var next=BladePoint257D(f);
                float v=(float)i/total;
                float width=.016f+(.31f-.10f*t)*Mathf.Sin(Mathf.PI*.76f*v);
                float opacity=a*Ease(v*2.5f);
                var p=Offset(prev,1);
                var q=Offset(next,1);
                var pIn=Offset(prev,1-priorWidth);
                var qIn=Offset(next,1-width);
                var pCore=Offset(prev,1-priorWidth*.61f);
                var qCore=Offset(next,1-width*.61f);
                ink.Face(Offset(prev,1.13f),Offset(next,1.13f),q,p,Ember,0,opacity*.36f);
                ink.Face(pIn,qIn,Offset(next,1-width*1.54f),Offset(prev,1-priorWidth*1.54f),
                         Red,opacity*.44f,0);
                ink.Face(pIn,qIn,qCore,pCore,Red,opacity*.80f,opacity);
                ink.Face(pCore,qCore,q,p,Magma,opacity,opacity*.90f);
                ink.Face(p,q,Offset(next,1-width*.25f),Offset(prev,1-priorWidth*.25f),Gold,opacity,opacity*.57f);
                ink.Face(p,q,Offset(next,.977f),Offset(prev,.977f),Star,opacity,prior*.78f);
                if(i>4 && i<steps-2)
                    ink.Face(Offset(prev,1.052f),Offset(next,1.052f),Offset(next,1.066f),Offset(prev,1.066f),
                             Coral,prior*.68f,opacity*.14f);
                prev=next;prior=opacity;priorWidth=width;
            }
            Vector3 blade=tip-hilt;
            Vector3 normal=Vector3.Cross(camera.transform.forward,blade).normalized;
            ink.Light(hilt,tip,normal*.43f,Ember,a*.72f);
            ink.Band(hilt,tip,normal*.126f,Ochre,.09f*a,.96f*a);
            ink.Band(hilt+.12f*blade,tip,normal*.059f,Star,.13f*a,a);
            ink.Soft(tip,x*.78f,y*.72f,Ember,a*.81f);
            ink.Star(tip,x*(.38f+.18f*decay),y*.43f,Sand,a);

            // A compact corona only on the visible recipient. Do not convert
            // a cancelled wind-up, a hidden unit or a whiff into a hit effect.
            if(HeroMeleeHit257D(e))
            {
                Vector3 contact=Ground(s.start+s.axis)+y*2.20f;
                float flash=visibility*(1-Ease((t-.04f)/.56f));
                ink.Soft(contact,x*1.46f,y*1.27f,Red,flash*.63f);
                ink.Star(contact,x*1.12f-y*.26f,y*.84f+x*.2f,Coral,flash);
                ink.Star(contact,x*.67f,y*.51f,Star,flash);
                for(int j=0;j<13;j++)
                {
                    float w=Mathf.Repeat(.618034f*j+.137f*e.id,1);
                    float ang=2.399963f*j+.57f;
                    var dir=x*Mathf.Cos(ang)+y*Mathf.Sin(ang);
                    var at=contact+dir*((.18f+1.96f*t)*(1.5f+w))+y*(.45f*t-1.39f*t*t);
                    var across=Vector3.Cross(camera.transform.forward,dir);
                    float flame=visibility*(1-Ease((t-.1f-w*.26f)/.63f));
                    ink.Gem(at,dir*(.11f+.32f*decay),across*.081f,Ember,flame);
                    ink.Gem(at,dir*(.08f+.20f*decay),across*.034f,j%3==0?Sand:Gold,flame);
                }
            }
            return true;
        }
    }
}
#endif
