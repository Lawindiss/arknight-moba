using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace AshLan
{
    internal sealed partial class SkillPresentation
    {
        // Follow only the actual, living sentry in the viewer's projection.
        // No TTL guesses, lingering decals, or reconstruction from a hidden owner.
        const float SunReach=9.2f; // mechanics167.e.radius (including damage reduction)
        readonly List<Unit> solarSentries=new List<Unit>(2);
        readonly List<SentryDisc> solarDiscs=new List<SentryDisc>(2);
        Texture2D solarField;
        void PrepareSun()
        {
            if(solarField)return;
            const int N=384;
            var pixels=new Color32[N*N];
            for(int y=0;y<N;y++)
            for(int x=0;x<N;x++)
            {
                float u=(2*x+1f)/N-1,v=(2*y+1f)/N-1;
                float r=Sqrt(u*u+v*v);
                if(r>1)continue;
                float a=Atan2(v,u);
                // Pale blade gold, layered sun rays and an inset enamel border.
                // The central inlay stays translucent beneath units.
                float lobe=Cos(8*a),fine=Cos(16*a);
                float glint=.5f+.5f*Cos(a*3.0f+2*r);
                float filigree=Abs(Sin(4*a))*.31f+Abs(r-.59f);
                float kite=Clamp01((.27f-filigree)*110);
                float bevel=Clamp01((.011f-Abs(.246f-filigree))*190);
                float flute=Clamp01((.085f-Abs(Sin(a*12)))*21)*Clamp01((.882f-r)*55)*Clamp01((r-.38f)*36);
                float mist=PerlinNoise(9+u*3.8f,10+v*3.8f)*.76f+PerlinNoise(9+u*13,10+v*13)*.24f;
                float flare=Clamp01((r-.67f)*3.4f);
                float gleam=flare*flare+.45f*glint+.39f*mist+.25f*bevel;
                var c=Color.Lerp(new Color(1,.793f,.332f),new Color(1,.97f,.781f),gleam*.8f);
                c.a=.135f+.078f*mist+.065f*glint+.103f*flare+.029f*kite+.071f*bevel+.062f*flute;
                if(r>.864f)
                {
                    float diamond=Abs(Sin(4*a))*.216f+Abs(r-.931f);
                    float edge=Clamp01((.014f-Abs(r-.975f))*240);
                    float dash=Clamp01((.012f-Abs(r-.904f))*180)*Clamp01((lobe+.65f)*4);
                    float tick=Clamp01((.16f-Abs(Sin(a*32)))*11)*Clamp01((.014f-Abs(r-.936f))*210);
                    float shape=Clamp01((.061f-diamond)*250);
                    float enamel=Clamp01((.034f-diamond)*230);
                    float line=Max(Max(edge,dash),Max(tick,shape));
                    c=Color.Lerp(c,new Color(.28f,.238f,.177f,.55f),Clamp01((r-.89f)*32));
                    c=Color.Lerp(c,new Color(1,.863f,.483f,1),line);
                    c=Color.Lerp(c,new Color(1,.988f,.884f,1),Max(enamel,edge*(.68f+.22f*fine)));
                    c.a*=Clamp01((1-r)*260);
                }
                pixels[y*N+x]=c;
            }
            solarField=new Texture2D(N,N,TextureFormat.RGBA32,true){
                name="Radiant / daylight inlay",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear
            };
            solarField.SetPixels32(pixels);
            solarField.Apply(true,true);
        }

        void DrawSolarFields(float now)
        {
            int i=0;
            foreach(var sun in solarSentries)
            {
                var at=Ground(new Vector2(sun.x,sun.z));
                if(!OnScreen(at,SunReach))continue;
                PrepareSun();
                if(i>=solarDiscs.Count)solarDiscs.Add(new SentryDisc());
                solarDiscs[i++].Draw(pool,at,SunReach,height,solarField,now);
            }
        }
        void DisposeSun()
        {
            foreach(var disc in solarDiscs)disc.Dispose();
            solarDiscs.Clear();
            Battlefield.DestroyOwned(solarField);
        }
    }
}
