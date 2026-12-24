Shader "AshLan/HoverOutline"
{
    Properties
    {
        _MainTex ("Atlas", 2D) = "white" {}
        _Frame ("Sprite rectangle", Vector) = (0,0,1,1)
        _Width ("Width in pixels", Float) = 3
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Frame;
            float _Width;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                // Pad the geometry so a boot or weapon touching the frame
                // boundary can still have a complete outline.
                v.vertex.xy *= 1.32;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = _Frame.xy + ((v.texcoord.xy-.5)*1.32+.5)*_Frame.zw;
                return o;
            }

            half mask(float2 uv)
            {
                float2 low = _Frame.xy;
                float2 high = low + _Frame.zw;
                float2 pad = .5*_MainTex_TexelSize.xy;
                half a = tex2D(_MainTex,clamp(uv,low+pad,high-pad)).a;
                return all(uv>=low) && all(uv<=high) ? smoothstep(.16,.65,a) : 0;
            }

            half peak(float2 uv,float2 x,float2 y)
            {
                return max(max(mask(uv+x),mask(uv-x)),max(mask(uv+y),mask(uv-y)));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float2 x=ddx(i.uv)*_Width, y=ddy(i.uv)*_Width;
                half center=mask(i.uv);
                half inner=peak(i.uv,x*.48,y*.48);
                half edge=max(peak(i.uv,x,y),peak(i.uv,(x+y)*.707,(x-y)*.707));
                half rim=peak(i.uv,x*1.38,y*1.38);
                half3 red=lerp(half3(1,.015,.018),half3(1,.15,.11),inner);
                half3 color=lerp(half3(.25,0,.012),red,max(inner,edge));
                return half4(color,max(max(inner,edge),.84*rim)*(1-center));
            }
            ENDCG
        }
    }
}

