using System;
using UnityEngine;

namespace AshLan
{
    // Original pen strokes. Rasterize once at opening, never per actor, tick or particle.
    // Coordinates on each plate are 0..256 horizontally and 0..128 from the bottom.
    internal sealed class InesInk : IDisposable
    {
        internal readonly Texture2D blade,sweep,thread,cut,haze,star,rift,orbit,cinders;
        internal readonly Texture2D corona,mantle,rim,reveal,shards;
        static readonly Color32 Ink=new Color32(14,14,28,255),Slate=new Color32(58,65,93,244),
            Copper=new Color32(143,38,17,255),Flame=new Color32(255,75,18,255),
            Gold=new Color32(255,164,78,255),White=new Color32(255,242,207,255),
            Ice=new Color32(152,196,225,236),Mist=new Color32(92,99,137,111);

        // The bands between two quadratic curves have sharp, independently
        // placed tips. Use vertical spans to keep even the hooked edges clean.
        sealed class Plate
        {
            const int W=384,H=192;
            readonly Color32[] pixels=new Color32[W*H];

            public void Band(Color32 c,float x0,float y0,float a,float b,float x1,float y1)
            {
                int l=Mathf.Max(0,Mathf.RoundToInt(x0*W/256)),r=Mathf.Min(W,Mathf.RoundToInt(x1*W/256));
                for(int x=l;x<r;x++)
                {
                    float t=((x+.5f)*256/W-x0)/(x1-x0);
                    float f=4*t*(1-t),axis=y0+(y1-y0)*t;
                    int lo=Mathf.Max(0,Mathf.RoundToInt((axis+a*f)*H/128));
                    int hi=Mathf.Min(H,Mathf.RoundToInt((axis+b*f)*H/128));
                    for(int y=lo;y<hi;y++)pixels[y*W+x]=c;
                }
            }
            // Long luminous points and a hot centre in the same draw as the bloom.
            public void Flare(float cx,float cy,float rx,float ry)
            {
                for(int y=0;y<H;y++)
                {
                    float v=Mathf.Abs((y+.5f)*128/H-cy)/ry;
                    if(v>1)continue;
                    for(int x=0;x<W;x++)
                    {
                        float u=Mathf.Abs((x+.5f)*256/W-cx)/rx;
                        if(u>1)continue;
                        float star=u+v+29*u*v;
                        float glow=Mathf.Clamp01(1-1.75f*u*u-1.65f*v*v);
                        float a=Mathf.Max(Mathf.Clamp01(2.8f*(1-star)),.64f*glow*glow*glow);
                        if(a<.01f)continue;
                        Color col=Color.Lerp(Flame,White,Mathf.Clamp01((1.08f-star)*2.2f));
                        col.a=a;
                        pixels[y*W+x]=col;
                    }
                }
            }
            public void Ring()
            {
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    float u=(2*x+1f)/W-1,v=(2*y+1f)/H-1;
                    float r=Mathf.Sqrt(u*u+v*v);
                    if(r>.99f || r<.56f)continue;
                    float a=Mathf.Atan2(v,u);
                    float edge=Mathf.Abs(r-.878f);
                    float lit=.5f+.5f*Mathf.Cos(a*2+.7f);
                    Color col=Color.Lerp(Ice,Gold,lit);
                    col.a=.28f*Mathf.Clamp01(1-7*edge);
                    if(edge<.013f)col.a=.92f;
                    if(Mathf.Abs(r-.932f)<.009f && Mathf.Sin(a*3+.7f)>.06f)col=lit>.52f?White:Ice;
                    if(r>.66f && r<.82f && Mathf.Cos(12*a)>.994f)col=White;
                    pixels[y*W+x]=col;
                }
            }
            // Wind-torn shadow through the base of a sentry. Uneven, tapered
            // splits belong to the ground plane, not the projectile silhouette.
            public void Fissure()
            {
                for(int x=0;x<W;x++)
                {
                    float u=(x+.5f)/W;
                    float span=1-Mathf.Abs(2*u-1);
                    float env=Mathf.Sqrt(span);
                    float peak=Mathf.PerlinNoise(u*37,2.44f);
                    float mid=.48f+env*((peak-.5f)*.1f+.038f*Mathf.Sin(u*31));
                    float hi=env*(.035f+.26f*Mathf.Pow(Mathf.PerlinNoise(u*23,5.2f),2));
                    float lo=env*(.026f+.16f*Mathf.Pow(Mathf.PerlinNoise(u*32,4.7f),2));
                    for(int y=0;y<H;y++)
                    {
                        float d=(y+.5f)/H-mid;
                        float f=d>0?d/hi:-d/lo;
                        if(f>1.9f)continue;
                        Color color=f<.57f?Ink:f<1?Slate:Mist;
                        if(f>1)color.a*=Mathf.Clamp01(1.9f-f);
                        if(Mathf.Abs(d)<.022f*env && (span>.38f || peak>.47f))color=Flame;
                        if(Mathf.Abs(d)<.009f*span)color=White;
                        color.a*=Mathf.Clamp01(span*5);
                        pixels[y*W+x]=color;
                    }
                }
            }
            // An open circle swung vertically. The top edge is hot and
            // hair-thin, the lower edge cools to blue as it curls back.
            public void Corona()
            {
                for(int y=0;y<H;y++)for(int x=0;x<W;x++)
                {
                    float u=(2*x+1f)/W-1,v=(2*y+1f)/H-1;
                    float r=Mathf.Sqrt(u*u+v*v);
                    if(r<.66f || r>.99f)continue;
                    float a=Mathf.Atan2(v,u);
                    float force=Mathf.Clamp01((1+u)*.5f);
                    float gap=Mathf.Clamp01((2.86f-Mathf.Abs(a))/.55f);
                    float t=Mathf.Clamp01(.56f-v*1.9f);
                    float arc=.84f+.03f*Mathf.Sin(a*2.1f);
                    float d=r-arc;
                    Color c=Color.Lerp(Flame,Ice,t);
                    c.a=.46f*Mathf.Clamp01(1-Mathf.Abs(d)*8);
                    if(d<-.012f && d>-.11f*force*force)c=Ink;
                    if(Mathf.Abs(d)<.009f+force*.018f)c=Color.Lerp(Flame,Ice,t);
                    if(Mathf.Abs(d)<.009f && u>-.31f)c=Color.Lerp(White,Color.white,t);
                    if(Mathf.Abs(d-.055f-.04f*v)<.009f && v>-.17f)c=Flame;
                    if(Mathf.Abs(d+.05f)<.007f && v<-.12f)c=Color.white;
                    c.a*=gap;
                    pixels[y*W+x]=c;
                }
            }


            public Texture2D Bake(string name)
            {
                var tex=new Texture2D(W,H,TextureFormat.RGBA32,true)
                    {name="Ines_"+name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
                tex.SetPixels32(pixels);
                tex.Apply(true,true);
                return tex;
            }
        }

        // Bake the cool shadow and clustered glints together with the existing
        // rim. Grain is sampled once on a small grid, never per animation frame.
        static void SentryMist(Color32[] pixels,int n)
        {
            const int grid=64;
            var mist=new float[grid+1,grid+1];
            for(int y=0;y<=grid;y++)
            for(int x=0;x<=grid;x++)
                mist[x,y]=.67f*Mathf.PerlinNoise(9+x*.097f,3+y*.097f)+.33f*Mathf.PerlinNoise(x*.29f,y*.29f);
            var deep=new Color(.06f,.073f,.20f);
            var cool=new Color(.20f,.32f,.61f);
            var ice=new Color(.42f,.76f,1);
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=(x+.5f)/n,v=(y+.5f)/n,dx=u*2-1,dz=v*2-1;
                float rr=dx*dx+dz*dz;
                if(rr>.957f*.957f)continue;
                float r=Mathf.Sqrt(rr);
                int a=(int)(u*grid),b=(int)(v*grid);
                float s=u*grid-a,t=v*grid-b;
                float fog=Mathf.Lerp(Mathf.Lerp(mist[a,b],mist[a+1,b],s),
                    Mathf.Lerp(mist[a,b+1],mist[a+1,b+1],s),t);
                float curl=Mathf.Clamp01(1-Mathf.Abs(r-.889f+(fog-.5f)*.10f)*10);
                var color=Color.Lerp(deep,cool,(fog-.26f)*1.8f);
                color=Color.Lerp(color,ice,.66f*curl*curl);
                color.a=.145f+.12f*fog+.20f*rr+.085f*curl;
                // Overlap the inside edge by two texels so no unpainted seam
                // opens between the ground tint and the dark border.
                int index=y*n+x;
                Color border=pixels[index];
                pixels[index]=Color.Lerp(color,border,Mathf.Clamp01((r-.95f)*160));
            }

            // A local seed keeps particles stable when switching cameras and
            // does not advance the simulation or Unity's random state.
            var random=new System.Random(149);
            for(int j=0;j<13;j++)
            {
                float angle=2.4f*j+.3f,band=.40f+.36f*(j%5)/4;
                float cx=n*.5f*(1+band*Mathf.Cos(angle)),cy=n*.5f*(1+band*Mathf.Sin(angle));
                for(int k=0;k<22;k++)
                {
                    int x=(int)(cx+random.Next(-46,47)),y=(int)(cy+random.Next(-32,33));
                    float u=x*2f/n-1,v=y*2f/n-1;
                    if(u*u+v*v>.84f)continue;
                    float size=k==0?8:k<5?3.6f:1.6f;
                    int reach=Mathf.CeilToInt(size*1.5f);
                    for(int h=-reach;h<=reach;h++)
                    for(int w=-reach;w<=reach;w++)
                    {
                        float ax=Mathf.Abs(w)/size,ay=Mathf.Abs(h)/size;
                        float halo=Mathf.Clamp01(1-(ax*ax+ay*ay)*.48f);
                        float core=Mathf.Clamp01(1-Mathf.Max(ax,ay)-Mathf.Min(ax,ay)*3);
                        float light=core*(k==0?1:.73f)+halo*halo*(k==0?.38f:.18f);
                        int index=(y+h)*n+x+w;
                        var sparkle=Color.Lerp(ice,Color.white,core);
                        sparkle.a=k==0?.94f:.73f;
                        pixels[index]=Color.Lerp(pixels[index],sparkle,light);
                    }
                }
            }
        }

        static Texture2D RingPlate(bool sight)
        {
            const int n=512;
            var pixels=new Color32[n*n];
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++)
            {
                float u=(2*x+1-n)/(float)n,v=(2*y+1-n)/(float)n;
                float rr=u*u+v*v;
                if(rr>1 || rr<(sight?.90f:.68f))continue;
                float r=Mathf.Sqrt(rr);
                float phi=Mathf.Atan2(v,u);
                Color color;
                if(sight)
                {
                    // A contrasting shadow, fine gold perimeter, blue inner
                    // scallops and four small lozenges on the compass axes.
                    float d=1-r;
                    float diamond=Mathf.Abs(Mathf.Sin(phi*2))*.52f+Mathf.Abs(d-.026f)*1.13f;
                    float ticks=Mathf.Clamp01((Mathf.Cos(phi*24)-.27f)*6);
                    float amber=Mathf.Clamp01((.012f-Mathf.Abs(d-.013f))*250);
                    float blue=Mathf.Clamp01((.007f-Mathf.Abs(d-.036f))*200)*ticks;
                    color=Color.Lerp(new Color(.089f,.091f,.19f),new Color(.51f,.81f,1),blue);
                    color=Color.Lerp(color,new Color(1,.69f,.32f),amber);
                    color=Color.Lerp(color,new Color(1,.95f,.72f),Mathf.Clamp01((.021f-diamond)*215));
                    color.a=(.69f+.31f*Mathf.Max(amber,blue))*Mathf.Clamp01((.05f-d)*180);
                }
                else
                {
                    float wave=Mathf.Sin(3*phi+.42f);
                    float w=.014f+.008f*wave;
                    float d=Mathf.Abs(r-.924f);
                    float core=Mathf.Clamp01((w-d)*172);
                    float arc=Mathf.Clamp01(.61f+.51f*Mathf.Cos(phi+.42f)+.32f*wave);
                    float glow=Mathf.Clamp01(1-d/.061f);
                    float inner=Mathf.Clamp01((.008f-Mathf.Abs(r-.874f))*160)*Mathf.Clamp01(-wave);
                    color=Color.Lerp(new Color(1,.46f,.13f),new Color(1,.92f,.66f),core);
                    color.a=Mathf.Max(arc*(core*.68f+.36f*glow*glow),inner*.54f);
                }
                pixels[y*n+x]=color;
            }
            if(sight)SentryMist(pixels,n);
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,true)
                {name=sight?"Ines_Reveal":"Ines_Rim",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }

        public InesInk()
        {
            var p=new Plate();
            p.Band(Mist,3,21,-8,23,247,64);
            p.Band(Mist,13,99,-28,14,247,64);
            p.Band(Slate,4,81,-17,14,248,64);
            p.Band(Ink,11,70,-20,14,254,64);
            p.Band(Ink,10,35,3,14,232,63);
            p.Band(Flame,22,85,-14,-8,252,64);
            p.Band(Gold,47,44,0,5,246,64);
            p.Band(White,90,65,-4,2,255,64);
            p.Band(Copper,59,76,-8,-5,203,67);
            p.Band(White,167,68,-5,7,252,64);
            p.Band(Flame,12,102,-3,0,136,81);
            p.Band(Ice,34,27,-1,1,141,50);
            blade=p.Bake("SunLance");

            p=new Plate();
            p.Band(Mist,4,18,-25,10,242,125);
            p.Band(Slate,7,37,-32,16,241,125);
            p.Band(Ink,9,34,-36,-4,236,117);
            p.Band(Ink,34,54,-35,-26,213,119);
            p.Band(Flame,16,25,-27,-17,239,126);
            p.Band(Gold,43,18,-23,-14,238,123);
            p.Band(White,60,18,-22,-18,237,119);
            p.Band(Flame,117,17,-11,-7,251,94);
            p.Band(Gold,135,22,-10,-8,242,97);
            p.Band(Ink,75,11,-7,-4,182,32);
            p.Band(Ice,15,65,-15,-13,163,63);
            p.Band(Slate,176,103,1,6,207,121);
            sweep=p.Bake("BurningArc");

            p=new Plate();
            p.Band(Ink,2,64,-45,-25,254,64);
            p.Band(Copper,4,64,-43,-26,251,64);
            p.Band(Flame,4,64,-40,-29,251,64);
            p.Band(Gold,43,39,-13,-9,207,39);
            p.Band(Slate,3,64,29,39,253,64);
            p.Band(Flame,5,64,30,35,252,64);
            p.Band(White,118,26,-1,2,183,33);
            p.Band(Ice,57,101,3,6,195,94);
            p.Band(Flame,3,67,-57,-55,232,53);
            p.Band(Copper,32,89,18,20,250,69);
            thread=p.Bake("Wire");

            p=new Plate();
            p.Band(Mist,7,64,-38,41,244,64);
            p.Band(Ink,1,64,-19,16,232,61);
            p.Band(Flame,16,66,-11,10,255,62);
            p.Band(Gold,35,68,-6,6,228,60);
            p.Band(White,66,66,-3,4,236,61);
            p.Band(Ink,34,43,-6,-1,104,58);
            p.Band(Flame,47,84,0,6,141,75);
            cut=p.Bake("Strike");

            p=new Plate();p.Flare(128,64,127,63);star=p.Bake("Cross");
            p=new Plate();p.Ring();orbit=p.Bake("Orbit");
            p=new Plate();p.Fissure();rift=p.Bake("Rift");
            p=new Plate();p.Corona();corona=p.Bake("Corona");
            rim=RingPlate(false);
            reveal=RingPlate(true);
            p=new Plate();
            p.Band(Mist,15,121,-31,17,219,27);
            p.Band(Slate,4,115,-14,16,220,19);
            p.Band(Ink,19,124,-24,5,202,27);
            p.Band(Ink,25,75,-18,17,245,11);
            p.Band(Slate,33,53,-15,-1,224,19);
            p.Band(Ink,51,101,-8,13,218,19);
            p.Band(Ice,17,110,-20,-18,159,28);
            p.Band(Flame,30,52,-5,-3,215,17);
            p.Band(Ink,66,34,-17,-11,247,22);
            mantle=p.Bake("ShadowSpines");
            p=new Plate();
            p.Band(Slate,22,53,0,23,242,83);
            p.Band(Ink,22,58,-8,16,238,90);
            p.Band(Flame,12,64,-16,9,250,94);
            p.Band(Gold,64,66,-10,4,251,94);
            p.Band(White,49,65,-3,1,235,90);
            p.Band(Copper,44,43,-4,13,233,53);
            p.Band(Flame,57,47,-4,6,240,53);
            p.Band(White,112,45,-2,3,238,53);
            shards=p.Bake("Fangs");

            p=new Plate();
            // Repeatable cinders, no allocation and no consumption of game RNG.
            for(int i=0;i<32;i++)
            {
                float x=12+(i*79%216),y=6+(i*47%107);
                float dx=2+(i*13%9),dy=3+(i*19%11);
                p.Band(i%4==0?Slate:i%3==0?Ink:Flame,x,y,-2,2,x+dx,y+dy);
                if(i%3!=0)p.Band(i%2==0?Gold:White,x+.4f,y,-1.1f,.6f,x+dx*.8f,y+dy*.8f);
            }
            cinders=p.Bake("Cinders");

            const int n=96;
            haze=new Texture2D(n,n,TextureFormat.RGBA32,true)
                {name="Ines_Penumbra",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            var mask=new Color32[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float a=(x+.5f)*2/n-1,b=(y+.5f)*2/n-1;
                float edge=Mathf.Max(0,1-(a*a+b*b));
                float noise=Mathf.PerlinNoise(x*.091f,y*.091f);
                mask[y*n+x]=new Color(1,1,1,edge*edge*(.35f+.85f*noise));
            }
            haze.SetPixels32(mask);haze.Apply(true,true);
        }
        public void Dispose()
        {
            Battlefield.DestroyOwned(blade);Battlefield.DestroyOwned(sweep);Battlefield.DestroyOwned(thread);
            Battlefield.DestroyOwned(cut);Battlefield.DestroyOwned(haze);
            Battlefield.DestroyOwned(star);Battlefield.DestroyOwned(rift);
            Battlefield.DestroyOwned(orbit);Battlefield.DestroyOwned(cinders);
            Battlefield.DestroyOwned(corona);Battlefield.DestroyOwned(mantle);
            Battlefield.DestroyOwned(rim);Battlefield.DestroyOwned(reveal);Battlefield.DestroyOwned(shards);
        }
    }
}
