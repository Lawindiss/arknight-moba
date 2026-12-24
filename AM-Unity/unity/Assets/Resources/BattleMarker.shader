Shader "Ash/Battle Marker"
{
    Properties { _Color ("Team color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct Vertex { float4 vertex:POSITION; float3 normal:NORMAL; };
            struct Shaded { float4 position:SV_POSITION; half light:TEXCOORD0; };
            Shaded vert(Vertex v)
            {
                Shaded o;
                o.position = UnityObjectToClipPos(v.vertex);
                half3 normal = UnityObjectToWorldNormal(v.normal);
                o.light = .55 + .45 * saturate(dot(normal,normalize(half3(-.4,.8,-.4))));
                return o;
            }
            fixed4 frag(Shaded i):SV_Target { return fixed4(_Color.rgb*i.light,1); }
            ENDCG
        }
    }
}
