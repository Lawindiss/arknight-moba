//////////////////////////////////////////
//
// NOTE: This is *not* a valid shader file
//
///////////////////////////////////////////
Shader "Torappu/Particles/Dissolve/Dissolve Double" {
Properties {

_TintColor ("Tint Color", Color) = (0.5,0.5,0.5,0.5)

_MainTex ("MainTex", 2D) = "white" { }

_DissolveTex_01 ("DissolveTex", 2D) = "white" { }

_DissolveTex_02 ("DissolveTex", 2D) = "white" { }

_Amount_01 ("Amount_01", Range(0, 1)) = 0.5

_BorderWidth_01 ("Border Width_01", Range(0.0001, 1)) = 0.10000000149011612

_Amount_02 ("Amount_02", Range(0, 1)) = 0.5

_BorderWidth_02 ("Border Width_02", Range(0.0001, 1)) = 0.10000000149011612

[Enum(One, 1, OneMinusSrcAlpha, 10)] _DstBlend ("DstBlend One:ADD OneMinusSrcAlpha: AB", Float) = 1.0

[Enum(Off, 0, LEqual, 4)] _ZTest ("ZTest", Float) = 4.0

[Enum(UnityEngine.Rendering.CullMode)] _CullMode ("CullMode", Float) = 2.0

}
SubShader {
 Tags { "IGNOREPROJECTOR" = "true" "QUEUE" = "Transparent" "RenderType" = "Transparent" }
 Pass {
  Tags { "IGNOREPROJECTOR" = "true" "QUEUE" = "Transparent" "RenderType" = "Transparent" }
 ZTest Off
 ZWrite Off
 Cull Off
  GpuProgramID 50024
}
}
}