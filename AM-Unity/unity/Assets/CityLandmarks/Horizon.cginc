#ifndef ASH_HORIZON
#define ASH_HORIZON
// World coordinates keep the haze fixed as the player pans.
float AshVapor(float2 p)
{
    float2 q=floor(p),a=frac(p);
    a=a*a*(3-2*a);
    float4 h=frac((q.x+float4(0,1,0,1))*.131+(q.y+float4(0,0,1,1))*.379);
    h=frac(h*(h+37.7)*19.35);
    return lerp(lerp(h.x,h.y,a.x),lerp(h.z,h.w,a.x),a.y);
}
half3 AshHorizon(float2 p)
{
    float2 q=p*float2(.052,.078)+_Time.y*float2(.009,-.004);
    float h=AshVapor(q);
    h+=.48*AshVapor(q*2.43+h);
    h+=.18*AshVapor(q*5.74);
    half3 c=lerp(half3(.045,.118,.173),half3(.105,.217,.285),saturate(h));
    return c+half3(.072,.092,.097)*smoothstep(.81,1.47,h);
}
#endif
