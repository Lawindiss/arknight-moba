#if UNITY_STANDALONE_WIN
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.U2D;

namespace AshLan
{
    public sealed partial class Battlefield
    {
        bool pendingDuelPlates;
        Sprite alignedDuelFloor;

        // Only the expanded duel still uses the old floor print. Leave recordings
        // with the original or custom structure coordinates alone.
        static bool ExpandedDuel(MapData map,float hx,float hz)
        {
            const float tower=31.112698f,core=60.669762f;
            bool At(MapSite site,float p)=>site!=null && Mathf.Abs(site.x-p)<.01f && Mathf.Abs(site.z-p)<.01f;
            return map.id=="prts-duel149h" && Mathf.Abs(hx-114.4f)<.01f && Mathf.Abs(hz-114.4f)<.01f &&
                map.towersA?.Length==1 && map.towersE?.Length==1 && At(map.towersA[0],-tower) &&
                At(map.towersE[0],tower) && At(map.allyBase,-core) && At(map.enemyBase,core);
        }

        // Lane distances are in world units. The printed rings are at ±40/78,
        // but the expanded layout places its towers and cores at ±44/85.8.
        // Keep each circular plate rigid and ease the shift out in the paving.
        static float PlateShift(float along,float across)
        {
            float t=Mathf.Abs(along),w=Mathf.Abs(across);
            float Ease(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
            float shift=4*Ease(14,31,t)+3.8f*Ease(49,65,t);
            float width=Mathf.Lerp(10,20,Ease(40,65,t));
            return Mathf.Sign(along)*shift*(1-Ease(91,121,t))*(1-Ease(width,width+8,w));
        }

        // The legacy plates use a non-linear warp. Bake exactly the field triangles
        // into one small chart, independent of the active combat camera and GUI clip.
        RenderTexture plateChart;
        bool plateChartUnavailable;
        Texture AlignedPlateChart()
        {
            if(!alignedDuelFloor || !ordinaryGround.enabled || ordinaryGround.sprite!=alignedDuelFloor ||
                plateChartUnavailable)return null;
            if(plateChart && plateChart.IsCreated())return plateChart;
            var floor=alignedDuelFloor;
            var shader=Resources.Load<Shader>("Units/HexSummonSprite");
            if(!shader || !shader.isSupported){plateChartUnavailable=true;return null;}
            var prior=RenderTexture.active;
            var mat=new Material(shader){mainTexture=floor.texture};
            try
            {
                if(!plateChart)
                    plateChart=new RenderTexture(512,512,0,RenderTextureFormat.ARGB32)
                    {
                        name="PRTS / steel chart", filterMode=FilterMode.Trilinear,
                        useMipMap=true,autoGenerateMips=true,wrapMode=TextureWrapMode.Clamp
                    };
                if(!plateChart.Create()){plateChartUnavailable=true;return null;}
                var vertices=floor.vertices;
                var uv=floor.uv;
                var indices=floor.triangles;
                var scale=new Vector2(floor.pixelsPerUnit/floor.rect.width,floor.pixelsPerUnit/floor.rect.height);
                RenderTexture.active=plateChart;
                GL.Clear(true,true,Color.clear);
                GL.PushMatrix();
                try
                {
                    GL.LoadOrtho();
                    if(!mat.SetPass(0)){plateChartUnavailable=true;return null;}
                    GL.Begin(GL.TRIANGLES);
                    try
                    {
                        GL.Color(Color.white);
                        foreach(var i in indices)
                        {
                            var p=vertices[i];
                            GL.TexCoord2(uv[i].x,uv[i].y);
                            GL.Vertex3(.5f+p.x*scale.x,.5f+p.y*scale.y,0);
                        }
                    }
                    finally {GL.End();}
                }
                finally {GL.PopMatrix();}
                return plateChart;
            }
            finally
            {
                RenderTexture.active=prior;
                DestroyOwned(mat);
            }
        }

        static Sprite AlignDuelPlates(Sprite source)
        {
            // The knots straddle the printed edges. Mirror one quadrant and
            // extend the unchanged rim to the four corners of the square map.
            float[] lane={0,14,18,22.5f,27,31,40,49,53,57,61,65,91,96,101,106,111,116,121,125};
            float[] side={0,10,12,14,16,18,20,22,24,26,28,29};
            int columns=lane.Length*2-1,rows=side.Length*2-1;
            float Knot(float[] stops,int i)=>i<0?-stops[-i]:stops[i];
            var vertices=new Vector2[columns*rows];
            var indices=new ushort[(columns-1)*(rows-1)*6];
            var rect=source.rect;
            int index=0;
            void Triangle(int a,int b,int c)
            {
                indices[index++]=(ushort)a;
                indices[index++]=(ushort)b;
                indices[index++]=(ushort)c;
            }
            const float diagonal=.70710678f;
            var uv=new NativeArray<Vector2>(vertices.Length,Allocator.Temp);
            try
            {
                for(int y=0;y<rows;y++)
                for(int x=0;x<columns;x++)
                {
                    int i=y*columns+x;
                    float t=Knot(lane,x-columns/2),w=Knot(side,y-rows/2);
                    var point=new Vector2(t-w,t+w)*diagonal;
                    if(x==0 || y==0 || x==columns-1 || y==rows-1)
                        point*=114.4f/Mathf.Max(Mathf.Abs(point.x),Mathf.Abs(point.y));
                    var sample=Vector2.one*.5f+point/228.8f;
                    uv[i]=new Vector2(Mathf.Clamp01(sample.x),Mathf.Clamp01(sample.y));
                    var target=uv[i]+Vector2.one*(PlateShift(t,w)*diagonal/228.8f);
                    vertices[i]=Vector2.Scale(target,rect.size);
                    if(x==0 || y==0)continue;
                    // Mirror the diagonal too. At the rim, three corners of a
                    // cell can lie on the same straight edge of the sprite.
                    if((x<=columns/2)==(y<=rows/2))
                    {
                        Triangle(i-columns-1,i-1,i);
                        Triangle(i-columns-1,i,i-columns);
                    }
                    else
                    {
                        Triangle(i-columns-1,i-1,i-columns);
                        Triangle(i-columns,i-1,i);
                    }
                }
                // A private sprite shares the non-readable atlas. No pixel copy,
                // material switch, per-frame mesh update or extra draw call.
                var result=Sprite.Create(source.texture,rect,Vector2.one*.5f,source.pixelsPerUnit,0,SpriteMeshType.FullRect);
                result.name="PRTS duel / expanded plates";
                result.OverrideGeometry(vertices,indices);
                result.SetVertexAttribute(VertexAttribute.TexCoord0,uv);
                return result;
            }
            finally { uv.Dispose(); }
        }
    }
}
#endif
