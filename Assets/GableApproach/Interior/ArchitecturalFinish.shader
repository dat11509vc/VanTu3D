Shader "VanTu/Interior/Architectural finish"
{
 Properties { [MainTexture]_BaseMap("Grain or stone",2D)="white"{} [MainColor]_Tint("Pigment",Color)=(1,1,1,1) }
 SubShader
 {
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass
  {
   Name "Interior finish"
   Tags{"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   CBUFFER_START(UnityPerMaterial)
   half4 _Tint;
   CBUFFER_END
   struct Input {float4 position:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct Interpolator {float4 position:SV_POSITION;float2 uv:TEXCOORD0;half3 light:TEXCOORD1;};
   Interpolator Vert(Input v)
   {
    Interpolator o;
    o.position=TransformObjectToHClip(v.position.xyz);
    o.uv=v.uv;
    o.light=v.color.rgb;
    return o;
   }
   half4 Frag(Interpolator i):SV_Target
   {
    return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_Tint.rgb*i.light,1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
