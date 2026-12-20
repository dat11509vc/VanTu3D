Shader "VanTu/MP1/Worked stone" {
 Properties {
 [MainTexture]_BaseMap("Dressed face and smoothness",2D)="white"{}
 [MainColor]_BaseColor("Cut tint",Color)=(1,1,1,1)
 [Normal]_BumpMap("Relief",2D)="bump"{}
 _BumpScale("Relief scale",float)=.88
 _Smoothness("Smoothness",Range(0,1))=1
 _Metallic("Metal",float)=0
 _Mineral("Mineral surface",2D)="gray"{}
 _Contact("Porch diffuse visibility",2D)="white"{}
 [HideInInspector]_Surface("Surface",float)=0
 [HideInInspector]_Cutoff("Cutoff",float)=.5
 [HideInInspector]_Cull("Cull",float)=2
 [HideInInspector]_ZWrite("ZWrite",float)=1
 }
 SubShader {Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
 Pass {Name "Stone in daylight" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex LitPassVertex
 #pragma fragment LitPassFragment
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #pragma multi_compile_fog
 #pragma shader_feature_local_fragment _PORCH_CONTACT
 #define _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A 1
 #define _NORMALMAP 1
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_Mineral);SAMPLER(sampler_Mineral);
 TEXTURE2D(_Contact);SAMPLER(sampler_Contact);
 float4 _Mineral_ST;
 void StoneSurface(float2 uv,out SurfaceData s){
    InitializeStandardLitSurfaceData(uv,s);
    half3 grain=SAMPLE_TEXTURE2D(_Mineral,sampler_Mineral,uv*_Mineral_ST.xy).rgb-.5;
    s.albedo*=1.+.31*grain.b;
    s.normalTS=normalize(s.normalTS+half3(grain.rg*.95,0));
 }
 half4 StoneLight(InputData d,SurfaceData s){
    #if defined(_PORCH_CONTACT)
    half visibility=SAMPLE_TEXTURE2D(_Contact,sampler_Contact,saturate((d.positionWS.xz-float2(-29,15))/float2(58,38))).r;
    d.bakedGI*=lerp(1.,visibility,.88);
    #endif
    return UniversalFragmentPBR(d,s);
 }
 #define InitializeStandardLitSurfaceData StoneSurface
 #define UniversalFragmentPBR StoneLight
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }Fallback "Universal Render Pipeline/Lit"
}
