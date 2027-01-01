// Only scenery in front of a visible hero can obscure the billboard.
// Use the same screen-space threshold for all layers of a thick wall.
float _AshHeroCount;
float4 _AshHeroFeet[10];

void FadeHeroCover(float3 world, float2 pixel)
{
    float fade=0;
    [loop] for(int k=0;k<_AshHeroCount;k++)
    {
        float4 hero=_AshHeroFeet[k];
        float3 delta=world-hero.xyz;
        if(delta.y<.18 || abs(delta.x)>hero.w*.58)continue;
        float3 eye=mul((float3x3)UNITY_MATRIX_V,delta);
        if(eye.z<=0)continue;
        float2 q=eye.xy/hero.w;
        q.y-=.36;
        q*=float2(1.85,1.27);
        fade=max(fade,1-smoothstep(.35,1.0,dot(q,q)));
    }
    if(fade>0)
    {
        float noise=frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
        clip(noise+.001-fade*.88);
    }
}
