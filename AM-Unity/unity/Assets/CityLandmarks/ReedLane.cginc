#ifndef ASH_REED_LANE
#define ASH_REED_LANE

// Same transverse offset as ashGrandSanctuary. The excursion ends before
// the first reeds, camps or side roads. Terrain colliders stay in world space.
float ReedShift(float s)
{
    return 2.4*saturate((s-20)/15)*saturate((162-s)/16);
}
void MoveMidShoulder(inout float3 world,float layer)
{
    float s=abs(world.x+world.z)*.70710678;
    float t=(world.z-world.x)*.70710678;
    float d=abs(t);
    // The foundation mesh must still sit on the undisturbed terrain.
    if(layer==2)return;
    float amount=ReedShift(s);
    if(layer==3)amount=max(amount,2.3*saturate((s-11)/4)*saturate((29-s)/6));
    float shift=amount*saturate(min((d-6)/3.8,(18.5-d)/8.7));
    world.xz+=float2(-.70710678,.70710678)*sign(t)*shift;
}

// Invert the two linear slopes to keep contact shadows aligned with walls.
// Sample the road at its own width so there is a small verge beyond each curb.
void WideLaneUV(float2 p,float2 extent,inout float2 shadeUV,inout float2 roadUV)
{
    float s=abs(p.x+p.y)*.70710678;
    float t=(p.y-p.x)*.70710678;
    float d=abs(t);
    float delta=ReedShift(s);
    float inset=delta*saturate(min((d-6)/(3.8+delta),(18.5-d)/(8.7-delta)));
    float2 unit=float2(.35355339,-.35355339)*sign(t)/extent;
    shadeUV+=unit*inset;
    roadUV+=unit*1.48*saturate((162-s)/16)*saturate(min(d/11.4,(18.5-d)/7.1));
}

// Soften the sunlit whites most. Leave deep colours readable under fog.
// Only the two environment materials call this, before compositing vision.
half3 ReedDusk(half3 rgb)
{
    half l=saturate(dot(rgb,half3(.24,.66,.10)));
    half light=smoothstep(.13,.83,l);
    half3 tint=lerp(half3(.935,.985,1.025),half3(.765,.785,.814),light);
    return lerp(rgb,l.xxx,.07)*tint+.011*(1-light);
}

// Baked pools on the paving and vegetation. No per-lamp loops or shadow maps.
sampler2D _ArcadeLight;
half3 ReedLighting(half3 rgb,float2 uv)
{
    half3 base=ReedDusk(rgb);
    half warmth=tex2D(_ArcadeLight,uv).r;
    return base+half3(.265,.132,.033)*warmth*(.72+.28*base);
}
#endif
