Shader "Hidden/AshLan/HallSurface"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _Region;
        float4 _Size;
        float _Sweep;

        struct Varyings
        {
            float4 position : SV_POSITION;
            float2 uv : TEXCOORD0;
        };
        Varyings Vertex(appdata_img input)
        {
            Varyings output;
            output.position=UnityObjectToClipPos(input.vertex);
            output.uv=input.texcoord.xy;
            return output;
        }

        // Keep the original alpha on posters with transparent backgrounds.
        fixed4 Poster(Varyings input) : SV_Target
        {
            fixed4 c=tex2D(_MainTex,input.uv);
            c.a*=1-smoothstep(_Region.x,_Region.y,input.uv.x);
            return c;
        }

        // Signed distance from the card edge in design units, independent of DPI.
        fixed4 Shadow(Varyings input) : SV_Target
        {
            float2 q=abs(input.uv-.5)*_Size.xy-(_Size.xy*.5-_Size.z);
            float distanceToEdge=length(max(q,0))+min(max(q.x,q.y),0);
            float density=1-smoothstep(-_Size.z,_Size.z,distanceToEdge);
            return fixed4(.03,.10,.17,density*.32);
        }

        fixed4 Highlight(Varyings input) : SV_Target
        {
            float2 local=(input.uv-_Region.xy)/_Region.zw;
            fixed4 c=tex2D(_MainTex,input.uv);
            float light=1-smoothstep(0,.24,abs(local.x-.15*local.y-_Sweep));
            c.rgb=lerp(c.rgb*1.06,1,light*.32);
            return c;
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Poster
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Shadow
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex Vertex
            #pragma fragment Highlight
            ENDCG
        }
    }
}
