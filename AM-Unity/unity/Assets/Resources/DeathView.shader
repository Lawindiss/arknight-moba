Shader "Hidden/AshLan/DeathView"
{
    Properties { _MainTex ("World", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 frag(v2f_img i) : SV_Target
            {
                half4 c=tex2D(_MainTex,i.uv);
                half gray=dot(c.rgb,half3(.2126,.7152,.0722));
                return half4(gray,gray,gray,c.a);
            }
            ENDCG
        }
    }
}
