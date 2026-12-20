Shader "VanTu/R36/Daylit enclosure" {
 Properties {
  [MainTexture]_BaseMap("Plaster",2D)="white"{}
  [MainColor]_BaseColor("Plaster tint",Color)=(1,1,1,1)
  _Visibility("Sky and courtyard sun visibility",2D)="white"{}
  [HideInInspector]_Cull("Cull",Float)=2
 }
 SubShader {
  Tags {"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry"}
  Pass {
   Name "Inside face" Tags {"LightMode"="UniversalForwardOnly"}
   HLSLPROGRAM
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
   TEXTURE2D(_Visibility); SAMPLER(sampler_Visibility);
   CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST; half4 _BaseColor;
   CBUFFER_END
   struct A {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;};
   V Vert(A a){V o;o.world=TransformObjectToWorld(a.vertex.xyz);o.pos=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(a.normal);o.uv=TRANSFORM_TEX(a.uv,_BaseMap);return o;}
   half4 Frag(V i):SV_Target {
    half3 n=normalize(i.normal);float2 st=saturate(float2((i.world.x+24)/48,(i.world.y-3.6)/9));
    half2 vis=SAMPLE_TEXTURE2D(_Visibility,sampler_Visibility,st).rg;
    Light sun=GetMainLight();half3 direct=sun.color*saturate(dot(sun.direction,n))*vis.g;
    half3 indirect=max(SampleSH(n),half3(.014,.014,.014))*(.20+.80*vis.r);
    return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*_BaseColor.rgb*(direct+indirect),1);
   }
   ENDHLSL
  }
  UsePass "Universal Render Pipeline/Lit/DepthOnly"
  UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }
}
