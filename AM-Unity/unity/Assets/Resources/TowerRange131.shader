Shader "Ash/PC/Range Dial"
{
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            // xy is a unit ground vector pointing towards the player. z is the
            // displayed state. w is a short attack pulse, never a hit prediction.
            float4 _Bearing;
            float4 _Dial; // scale, size in screen pixels, emphasis, visibility
            struct Input { float4 vertex : POSITION; float2 uv0 : TEXCOORD0; };
            struct Pixel { float4 pos : SV_POSITION; float2 uv0 : TEXCOORD0; };
            Pixel vert(Input i)
            {
                Pixel o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.uv0 = i.uv0;
                return o;
            }
            float ink(float x, float halfWidth, float aa)
            {
                return 1.0-smoothstep(halfWidth-aa,halfWidth+aa,abs(x));
            }
            fixed4 frag(Pixel i) : SV_Target
            {
                float2 uv = i.uv0;
                float r = length(uv);
                // Ground circle projected to an ellipse. Analytic coverage keeps
                // both axes crisp even if the user changes the HUD scale.
                float px = max(length(float2(ddx(r),ddy(r))), 0.0001);
                float scale = _Dial.x;
                float aa = .76/scale;
                float y = (1.0 - r) / (px*scale);
                float2 n = uv/max(r,.001);
                float pulse = _Bearing.w;
                float foe = step(.5,_Bearing.z);
                float inside = step(1.5,_Bearing.z);
                float locked = step(2.5,_Bearing.z);
                float bearing = dot(n,_Bearing.xy);
                float focus = smoothstep(.73,.993,bearing)*foe;
                float close = max(_Dial.z,focus);
                float size = min(_Dial.y/scale,1.0/(px*scale));
                float detail = smoothstep(42,105,size);
                float gain = saturate(.52 + .18*close + .18*inside + .22*locked);
                float3 ally = float3(.175,.835,1.0);
                float3 amber = float3(1.0,.706,.26);
                float3 hot = lerp(float3(1.0,.374,.193),float3(1.0,.075,.22),locked);
                float3 tint = lerp(ally,lerp(amber,hot,inside),foe);
                float3 light = lerp(tint, float3(1.0,.996,.94), .35 + .14*close);
                // Distances in the local tangent direction. No derivative is
                // taken on the angular seam, nor through frac().
                float turns = atan2(n.y,n.x)*.15915494309;
                float sector = frac(turns*8.0+.5)-.5;
                float span = size*.7853981634;
                float x = abs(sector)*span;
                float flank = abs(sector);
                float ruler = abs(frac(sector*4.0+.5)-.5)*(.25*span);
                float minor = abs(frac(sector*8.0+.5)-.5)*(.125*span);
                float tip = ink(y,.92+.18*inside,aa);
                float rim = ink(y,2.15+.20*inside,aa);
                float soft = exp2(-abs(y)*.38);
                float edge = saturate(y+.45)*exp2(-abs(y)*.112);
                float notch = detail*(1.0-smoothstep(4.5-aa,5.0+aa,x));
                tip *= 1.0-notch;
                // Split inboard fillet, long and short graduations, and eight
                // open lozenges with two gold or ice-coloured shoulders.
                float fillet = ink(y-4.0,.48,aa)*smoothstep(6,8,x);
                fillet *= (1.0-smoothstep(.318,.344,flank))*.79+.16;
                float marks = ink(ruler,.68,aa)*ink(y-6.65,2.65,aa)*smoothstep(6,8,x);
                float small = ink(minor,.46,aa)*ink(y-5.55,1.35,aa)*smoothstep(8,11,x);
                small *= smoothstep(92,157,size);
                float collar = ink(x-9.0,3.0,aa)*ink(y-.25,1.38,aa);
                float gemD = abs(y)+x*.94;
                float gem = ink(gemD-4.25,.93,1.08*aa);
                float dotInk = ink(gemD,1.55,aa);
                float ornament = max(max(gem,dotInk),collar)*detail;
                float ticks = max(fillet*.78,max(marks*.82,small*.52))*detail;
                // The illuminated edge faces the player only after a real shot.
                float flare = focus*locked;
                float beam = exp2(-abs(y-1.5)*.110)*flare*(.36+.50*pulse);
                float twin = ink(y-10.7,.72,aa)*smoothstep(.939,.988,bearing)*locked*detail;
                float trace = max(tip,max(ticks,max(ornament,twin)));
                float backing = max(rim*.61,max(ink(gemD,5.64,aa)*detail*.91,ticks*.46));
                float aura = saturate((.23+.12*close+.11*inside)*edge+.22*soft+beam);
                float3 baseInk = lerp(float3(.026,.086,.12),float3(.19,.037,.035),foe);
                float3 rgb = lerp(tint,baseInk,backing);
                rgb = lerp(rgb,lerp(tint,light,saturate(tip*.61+ornament+twin+.15*close)),trace);
                rgb = lerp(rgb,float3(1,.90,.74),saturate(ornament*.21+flare*pulse*.32)*trace);
                float a = max(max(backing*.72,aura),trace*(gain+.14));
                a *= _Dial.w*(1.0-smoothstep(19.0,29.0,y))*(1.0-smoothstep(6.0,9.5,-y));
                return fixed4(rgb,saturate(a));
            }
            ENDCG
        }
    }
}
