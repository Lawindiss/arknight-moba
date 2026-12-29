#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Native mesh and particle passes sampled together, premultiplied with
        // RGB emission independent of alpha. All sheets are 6 x 4.
        static readonly string[] scriptNames={"0loop","1loop","2loop","0hit","1hit","2hit"};
        static readonly int[] scriptTiles={208,216,288,192,192,192};
        static readonly Vector3[] scriptBounds={
            new Vector3(-1,3,16),new Vector3(-.48f,3.55f,17),new Vector3(0,6.3f,23),
            new Vector3(0,.15f,13.6f),new Vector3(0,.15f,10.8f),new Vector3(0,.15f,13.6f)};
        readonly Texture2D[] scriptPhases=new Texture2D[6];
        bool triedScripts,haveScripts;

        void LoadScripts()
        {
            if(triedScripts)return;
            triedScripts=true;
            try
            {
                for(int i=0;i<scriptNames.Length;i++)
                {
                    string path=Path.Combine(Application.streamingAssetsPath,"ScriptFX",scriptNames[i]+".png");
                    var tex=scriptPhases[i]=new Texture2D(2,2,TextureFormat.RGBA32,false)
                        {name="Logos | "+scriptNames[i],filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(path),true) ||
                       tex.width!=scriptTiles[i]*6 || tex.height!=scriptTiles[i]*4)throw new InvalidDataException(path);
                }
                haveScripts=true;
            }
            catch(Exception error)
            {
                ReleaseScripts();
                Debug.LogWarning("ScriptFX using built-in visuals. "+error.Message);
            }
        }

        void ReleaseScripts()
        {
            for(int i=0;i<scriptPhases.Length;i++)
            {
                if(scriptPhases[i])Battlefield.DestroyOwned(scriptPhases[i]);
                scriptPhases[i]=null;
            }
            haveScripts=false;
        }

        void ScriptTile(int i,Vector3 origin,float frame,float scale,float alpha,bool left=false)
        {
            if(alpha<=.002f)return;
            var size=scriptBounds[i];
            float flip=left?-1:1;
            var pivot=origin+(right124*(size.x*flip)+up124*size.y)*scale;
            float span=size.z*scale;
            pool.Draw(pivot,camera.transform.rotation,new Vector2(span*flip,span),
                new Vector4(-2,Mathf.Clamp((int)frame,0,23),6,4),new Color(1,1,1,alpha),
                scriptPhases[i],fixedOrder:i<3?-61:BattleEffectPool.ImpactOrder);
        }

        // Crossfade only at the wrap so that uncontrolled particles do not pop.
        void ScriptAura(int slot,Vector3 foot,Unit owner,float age)
        {
            float f=Mathf.Repeat(age,1.1f)*20;
            float a=Mathf.SmoothStep(0,1,age/.19f)*(slot==2?.91f:.98f);
            float blend=Mathf.SmoothStep(0,1,(f-20)*.5f);
            float scale=slot==2?.84f:1;
            ScriptTile(slot,foot,f+2,scale,a*(1-blend),owner.face<0);
            if(blend>0)ScriptTile(slot,foot,f-20,scale,a*blend,owner.face<0);
        }

        void ScriptStart(Burst b,Vector3 p,float t)
        {
            int slot=b.cue.slot;
            var tex=SkillLibrary.Resolve(b.clip);
            if(!tex){Opening124(p,slot,t,scripts124[b.cue.from]);return;}
            float span=b.clip.span*(slot==2?1.45f:1.28f);
            // These original clips have 10, 4 and 16 occupied cells respectively.
            int frame=Mathf.Min(15,(int)(16*t));
            var rot=camera.transform.rotation;
            if(slot==2 && scripts124[b.cue.from].caster.logos195?.field is LogosField field)
                rot=Billboard(new Vector2(Mathf.Cos(field.dir),Mathf.Sin(field.dir)));
            pool.Draw(p+up124*2.35f,rot,span,new Vector4(0,frame,.064f,0),
                new Color(1,1,1,1-t*t*.46f),tex);
        }
    }
}
#endif
