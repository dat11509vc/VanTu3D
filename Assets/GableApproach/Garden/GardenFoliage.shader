Shader "VanTu/Garden foliage" {
 Properties { _Wind("Gentle tip motion (m)",Range(0,.05))=.018 }
 SubShader {
  Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off
  Pass {
   Tags { "LightMode"="UniversalForward" }
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
   #pragma multi_compile_fragment _ _SHADOWS_SOFT
   #pragma multi_compile_fog
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   CBUFFER_START(UnityPerMaterial)
   float _Wind;
   CBUFFER_END
   float _VT_GardenReview;
   struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;half4 color:COLOR;};
   struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;half3 color:TEXCOORD2;half fog:TEXCOORD3;};
   Varyings vert(Attributes v){Varyings o;float3 p=TransformObjectToWorld(v.positionOS.xyz);float t=_VT_GardenReview>0?3.25:_Time.y;
    p.xz+=float2(1,.43)*sin(t*1.1+p.x*.52+p.z*.31)*_Wind*v.uv.y*v.uv.y;
    o.positionWS=p;o.positionCS=TransformWorldToHClip(p);o.normalWS=TransformObjectToWorldNormal(v.normalOS);o.color=v.color.rgb;o.fog=ComputeFogFactor(o.positionCS.z);return o;}
   half4 frag(Varyings i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target {
    half3 n=normalize(i.normalWS)*IS_FRONT_VFACE(face,1,-1);Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
    half diffuse=saturate(dot(n,sun.direction)*.75+.25);half3 light=SampleSH(n)*.8+sun.color*diffuse*lerp(.45,1,sun.shadowAttenuation);
    return half4(MixFog(i.color*light,i.fog),1);
   }
   ENDHLSL
  }
 }
}
