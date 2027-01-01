using System;
using UnityEngine;

namespace AshLan
{
    public sealed partial class LanClient
    {
        // Simple one-colour signs on a 24-unit grid. Rasterize each shape
        // once, then let the GPU filter it down to the requested HUD size.
        enum Mark
        {
            Operators, Loadout, Trial, Target, Replay, Workshop,
            Battle, Squad, Brand, Advance, Adjust, Check, Wedge,
            Back, Sound, Mute, Help, Gear, Eye, Home, Copy, Close, Edit, Chevron, Credit,
            Triangle, Diamond, Pentagon, Hexagon, Heptagon, Count
        }

        readonly Texture2D[] marks=new Texture2D[(int)Mark.Count];

        Texture2D MarkTexture(Mark mark)
        {
            int slot=(int)mark;
            if(marks[slot]==null)marks[slot]=new Stencil(mark==Mark.Wedge?256:96).Bake(mark);
            return marks[slot];
        }

        void DrawMark(Rect area,Mark mark,Color ink)
        {
            if(Event.current.type!=EventType.Repaint || area.width<=0 || area.height<=0)return;
            GUI.DrawTexture(area,MarkTexture(mark),ScaleMode.StretchToFill,true,0,ink,0,0);
        }

        void ReleaseMarks()
        {
            if(hallSurface!=null)
            {
                if(Application.isPlaying)Destroy(hallSurface);
                else DestroyImmediate(hallSurface);
                hallSurface=null;
            }
            surfaceChecked=false;
            for(int i=0;i<marks.Length;i++)
            {
                if(marks[i]==null)continue;
                if(Application.isPlaying)Destroy(marks[i]);
                else DestroyImmediate(marks[i]);
                marks[i]=null;
            }
        }

        sealed class Stencil
        {
            readonly int side;
            readonly byte[] mask;
            readonly float scale;
            public Stencil(int size)
            {
                side=size*2;
                mask=new byte[side*side];
                scale=side/24f;
            }

            // Scanline fill uses pixel centres, including on horizontal edges.
            void Path(bool cut,params float[] xy)
            {
                var spans=new float[xy.Length/2];
                for(int row=0;row<side;row++)
                {
                    float y=(row+.5f)/scale;
                    int count=0;
                    for(int i=0,j=xy.Length-2;i<xy.Length;j=i,i+=2)
                    {
                        float a=xy[i+1],b=xy[j+1];
                        if((a>y)==(b>y))continue;
                        spans[count++]=xy[i]+(y-a)*(xy[j]-xy[i])/(b-a);
                    }
                    if(count==0)continue;
                    Array.Sort(spans,0,count);
                    for(int i=0;i+1<count;i+=2)
                    {
                        int from=Mathf.Max(0,Mathf.CeilToInt(spans[i]*scale-.5f));
                        int to=Mathf.Min(side,Mathf.CeilToInt(spans[i+1]*scale-.5f));
                        for(int x=from;x<to;x++)mask[row*side+x]=cut?(byte)0:(byte)1;
                    }
                }
            }

            void Dot(float x,float y,float radius,bool cut=false)
            {
                for(int v=0;v<side;v++)
                {
                    float dy=(v+.5f)/scale-y;
                    float remain=radius*radius-dy*dy;
                    if(remain<=0)continue;
                    float dx=Mathf.Sqrt(remain);
                    int min=Mathf.Max(0,Mathf.CeilToInt((x-dx)*scale-.5f));
                    int max=Mathf.Min(side,Mathf.CeilToInt((x+dx)*scale-.5f));
                    for(int u=min;u<max;u++)mask[v*side+u]=cut?(byte)0:(byte)1;
                }
            }

            public Texture2D Bake(Mark mark)
            {
                switch(mark)
                {
                    case Mark.Operators:
                        Path(false,1,5,17,5,17,22,1,22);
                        Path(true,3,7,15,7,15,19,13,16,10,15,8,15,5,16,3,19);
                        Dot(9,11.4f,2.8f);
                        Path(false,5,1,21,1,21,18,19,18,19,3,5,3);
                        break;
                    case Mark.Loadout:
                        Path(false,1,7,12,1,23,7,12,13);
                        Path(false,1,12,4,10.4f,12,15,20,10.4f,23,12,12,18);
                        Path(false,1,17,4,15.4f,12,20,20,15.4f,23,17,12,23);
                        break;
                    case Mark.Triangle:
                    case Mark.Diamond:
                    case Mark.Pentagon:
                    case Mark.Hexagon:
                    case Mark.Heptagon:
                        int sides=3+(int)mark-(int)Mark.Triangle;
                        float cy=sides==3?14:12;
                        var points=new float[2*sides];
                        foreach(float radius in new[]{11.8f,8.6f,5.8f})
                        {
                            for(int i=0;i<sides;i++)
                            {
                                float angle=2*Mathf.PI*i/sides;
                                points[2*i]=12+radius*Mathf.Sin(angle);
                                points[2*i+1]=cy-radius*Mathf.Cos(angle);
                            }
                            Path(radius==8.6f,points);
                        }
                        break;
                    case Mark.Credit:
                        Path(false,12,1,23,21,1,21);
                        Path(true,12,5,19.5f,19,4.5f,19);
                        Path(false,12,8,17,17,7,17);
                        Dot(12,14,1.3f,true);
                        break;
                    case Mark.Trial:
                        Path(false,6,2,18,2,18,9,16,13,13.4f,15,13.4f,19,18,20,18,22,6,22,6,20,10.6f,19,10.6f,15,8,13,6,9);
                        Path(false,6,4,1,4,1,9,4,12,9,14,8,12,5,10.5f,3,8,3,6,6,6);
                        Path(false,18,4,23,4,23,9,20,12,15,14,16,12,19,10.5f,21,8,21,6,18,6);
                        Path(true,8.5f,6.6f,11,6.6f,12,4.1f,13,6.6f,15.5f,6.6f,13.6f,8.3f,14.2f,10.7f,12,9.25f,9.8f,10.7f,10.4f,8.3f);
                        break;
                    case Mark.Target:
                        Dot(12,12,9.2f); Dot(12,12,7.1f,true); Dot(12,12,3.1f);
                        Path(false,11,0,13,0,13,7,11,7);
                        Path(false,11,17,13,17,13,24,11,24);
                        Path(false,0,11,7,11,7,13,0,13);
                        Path(false,17,11,24,11,24,13,17,13);
                        break;
                    case Mark.Replay:
                        Dot(12.1f,12,10.5f); Dot(12.1f,12,8.3f,true);
                        Path(true,0,5,6,8,6,12.5f,0,12.5f);
                        Path(false,.3f,1.9f,6.9f,8.5f,.3f,8.5f);
                        Path(false,9.4f,7.1f,17.5f,12,9.4f,16.9f);
                        break;
                    case Mark.Workshop:
                        Path(false,1,5,7.4f,2,7.4f,19,1,22);
                        Path(false,9,2,15,5,15,22,9,19);
                        Path(false,16.6f,5,23,2,23,19,16.6f,22);
                        break;
                    case Mark.Battle:
                        Path(false,1,1,6.5f,2,19,14.5f,16,17.5f,2,6);
                        Path(false,13.2f,19.4f,20.1f,12.5f,22,14.4f,19.5f,17,23.5f,21,21,23.5f,17,19.5f,15,21.4f);
                        Path(true,5,14,18,1,23,1,11,13,8,17);
                        Path(false,1,14.4f,3,12.4f,10.6f,20,8.6f,22,6.4f,19.8f,2.6f,23.6f,.4f,21.4f,4.2f,17.6f);
                        Path(false,5,15,18,2,23,1,22,6,8.2f,18.2f);
                        break;
                    case Mark.Squad:
                        Dot(4.7f,9,3); Dot(19.3f,9,3);
                        Path(false,0,19,0,15.2f,4.5f,12.5f,8,14,16,14,19.5f,12.5f,24,15.2f,24,19);
                        Dot(12,7.8f,5.15f,true);
                        Path(true,3.8f,20,3.8f,15,12,10.4f,20.2f,15,20.2f,20);
                        Dot(12,7.8f,3.7f);
                        Path(false,5.3f,21,5.3f,16,10,13.3f,14,13.3f,18.7f,16,18.7f,21);
                        break;
                    case Mark.Brand:
                        Path(false,0,21,11.4f,1,14.3f,6,5.8f,21);
                        Path(false,8.4f,21,15.6f,8.3f,23,21,17.4f,21,15.6f,17.5f,13.6f,21);
                        break;
                    case Mark.Advance:
                        Path(false,1,3,6,3,13,12,6,21,1,21,8,12);
                        Path(false,11,3,16,3,23,12,16,21,11,21,18,12);
                        break;
                    case Mark.Adjust:
                        for(int i=0;i<3;i++)
                        {
                            float y=5+7*i,x=i==1?8:16;
                            Path(false,2,y-1,22,y-1,22,y+1,2,y+1);
                            Dot(x,y,3.1f); Dot(x,y,1.1f,true);
                        }
                        break;
                    case Mark.Check: Path(false,1,12,3.5f,9.5f,9.2f,15,20,4,22.5f,6.5f,9,20);break;
                    case Mark.Wedge:
                        // The last column is solid so clamped UVs extend the
                        // flat section of a slanted panel without a second quad.
                        Path(false,0,24,24-2/scale,0,24,0,24,24);
                        break;
                    case Mark.Chevron: Path(false,5,2.4f,7.8f,0,20,12,7.8f,24,5,21.6f,14.1f,12);break;
                    case Mark.Back:
                        Path(false,1,12,10.5f,2.5f,12,4,5,11,22,11,22,13,5,13,12,20,10.5f,21.5f);
                        break;
                    case Mark.Home:
                        Path(false,1,11,12,1.5f,23,11,21.8f,12.6f,20,11,20,21.6f,4,21.6f,4,11,2.2f,12.6f);
                        Path(true,6,9.3f,12,4.2f,18,9.3f,18,19.6f,13.6f,19.6f,13.6f,14,10.4f,14,10.4f,19.6f,6,19.6f);
                        break;
                    case Mark.Gear:
                        Dot(12,12,8.7f);
                        for(int i=0;i<8;i++)
                        {
                            float a=i*Mathf.PI*.25f,x=Mathf.Cos(a),y=Mathf.Sin(a);
                            Path(false,12+7*x-2.2f*y,12+7*y+2.2f*x,12+11*x-1.5f*y,12+11*y+1.5f*x,
                                 12+11*x+1.5f*y,12+11*y-1.5f*x,12+7*x+2.2f*y,12+7*y-2.2f*x);
                        }
                        Dot(12,12,6,true); Dot(12,12,3);
                        break;
                    case Mark.Sound:
                    case Mark.Mute:
                        if(mark==Mark.Sound)
                        {
                            Dot(12,12,10.3f); Dot(12,12,8.5f,true);
                            Dot(12,12,6.1f); Dot(12,12,4.3f,true);
                            Path(true,0,0,15,0,15,24,0,24);
                            Path(true,14,0,14,12,22,0);
                            Path(true,14,24,14,12,22,24);
                        }
                        else Path(false,14,9,15.4f,7.6f,18.5f,10.6f,21.5f,7.6f,23,9,20,12,23,15,21.5f,16.4f,
                            18.5f,13.4f,15.4f,16.4f,14,15,17,12);
                        Path(false,1,8,5,8,12,2,12,22,5,16,1,16);
                        break;
                    case Mark.Eye:
                        Path(false,0,12,3,8.1f,6,5.9f,9,4.7f,12,4.3f,15,4.7f,18,5.9f,21,8.1f,24,12,21,15.9f,
                            18,18.1f,15,19.3f,12,19.7f,9,19.3f,6,18.1f,3,15.9f);
                        Path(true,2.7f,12,5,9.2f,8.6f,7.1f,12,6.5f,15.4f,7.1f,19,9.2f,21.3f,12,
                            19,14.8f,15.4f,16.9f,12,17.5f,8.6f,16.9f,5,14.8f);
                        Dot(12,12,3.7f);
                        break;
                    case Mark.Help: Dot(12,12,10.8f);Dot(12,12,8.9f,true);break;
                    case Mark.Copy:
                        Path(false,2,1,16,1,16,3,4,3,4,17,2,17);
                        Path(false,7,6,21,6,21,23,7,23);
                        Path(true,9,8,19,8,19,21,9,21);
                        break;
                    case Mark.Edit:
                        Path(false,2,21,3.5f,15,14.8f,3.8f,19.9f,8.9f,8.4f,20);
                        Path(false,16,2.6f,18,0.6f,23.1f,5.7f,21.1f,7.7f);
                        Path(false,12,19,22,19,22,21,12,21);
                        break;
                    case Mark.Close:
                        Path(false,3.4f,5,5,3.4f,12,10.4f,19,3.4f,20.6f,5,13.6f,12,20.6f,19,19,20.6f,
                            12,13.6f,5,20.6f,3.4f,19,10.4f,12);
                        break;
                }
                int size=side/2;
                var pixels=new Color32[size*size];
                for(int v=0;v<size;v++)
                for(int u=0;u<size;u++)
                {
                    int i=v*2*side+u*2;
                    int n=mask[i]+mask[i+1]+mask[i+side]+mask[i+side+1];
                    pixels[(size-1-v)*size+u]=new Color32(255,255,255,(byte)((n*255+2)/4));
                }
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,mark!=Mark.Wedge)
                {
                    name="UI "+mark,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,
                    hideFlags=HideFlags.HideAndDontSave
                };
                texture.SetPixels32(pixels);
                texture.Apply(true,true);
                return texture;
            }
        }
    }
}
