Shader "VanTu/MP1/Inner and outer roof reflection" {
 Properties {
 [MainTexture]_BaseMap("Original grain",2D)="white"{}
 [MainColor]_BaseColor("Original finish",Color)=(1,1,1,1)
 [Normal]_BumpMap("Original normal",2D)="bump"{}
 _BumpScale("Normal scale",Float)=1
 _MetallicGlossMap("Original surface response",2D)="white"{}
 _Metallic("Metal",Float)=0
 _Smoothness("Smoothness",Float)=1
 _OcclusionStrength("Occlusion",Float)=1
 _Surface("Surface",Float)=0
 _EaveGloss("Captured filtered radiance",2DArray)=""{}
 _InnerGloss("Captured inner roof radiance",2DArray)=""{}
 [HideInInspector]_Cull("Cull",Float)=2
 [HideInInspector]_ZWrite("ZWrite",Float)=1
 [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader {Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {Name "Eave environment" Tags{"LightMode"="UniversalForwardOnly"} ZWrite On Cull [_Cull]
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex LitPassVertex
 #pragma fragment LitPassFragment
 #pragma shader_feature_local _NORMALMAP
 #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
 #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
 #pragma shader_feature_local_fragment _ _EAVE_MIDDLE _EAVE_UPPER
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #pragma multi_compile_fog
 // URP fallback remains the reference term, replaced by measured radiance below.
 #define _ENVIRONMENTREFLECTIONS_OFF 1
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D_ARRAY(_EaveGloss);SAMPLER(sampler_EaveGloss);
 float2 OctEave(float3 d){d/=dot(abs(d),1.0.xxx);float2 uv=d.xz;if(d.y<0)uv=(1-abs(uv.yx))*lerp(-1.,1.,step(0.,uv));return uv*.5+.5;}
 void EaveWeights(float3 p,out half mask,out half sideMix,out half face,out half side){
  #if defined(_EAVE_UPPER)
   const float4 shape=float4(13.9,8.4,1.2,2.8);const half layer=8;const float height=24.26;
  #elif defined(_EAVE_MIDDLE)
   const float4 shape=float4(21.64,15.14,2.,4.3);const half layer=4;const float height=18.56;
  #else
   const float4 shape=float4(30.1,20.1,3.8,7.);const half layer=0;const float height=12.56;
  #endif
  float frontDepth=shape.y-abs(p.z-34),sideDepth=shape.x-abs(p.x);
  sideMix=smoothstep(-1.2,1.2,frontDepth-sideDepth);
  face=layer+(p.z<34?0:2);side=layer+(p.x>0?1:3);
  mask=(1-smoothstep(shape.z,shape.w,min(frontDepth,sideDepth)))*smoothstep(height-1.,height-.1,p.y);
  // Preserve the existing RL1 projector cone, including a feather outside it.
  float3 q=p-float3(2.8146911,21.8039455,29.0677490);
  float f=dot(q,float3(-.47886825,.75459659,.44863054));
  float r=dot(q,float3(.68369097,.0000000745,.72977161));
  float u=dot(q,float3(.55068308,.65618896,-.51591086));
  if(f>.25&&f<40)mask*=smoothstep(.28674539,.34674539,max(abs(r),abs(u))/f);
 }
 half3 EaveGloss(float3 d,half rough,half f,half s,half mix){float2 uv=OctEave(d);half mip=saturate((rough-.25)/.75)*4;half3 a=SAMPLE_TEXTURE2D_ARRAY_LOD(_EaveGloss,sampler_EaveGloss,uv,f,mip).rgb;half3 b=SAMPLE_TEXTURE2D_ARRAY_LOD(_EaveGloss,sampler_EaveGloss,uv,s,mip).rgb;return lerp(a,b,mix);}

 TEXTURE2D_ARRAY(_InnerGloss);SAMPLER(sampler_InnerGloss);
 half InnerWeight(float3 p,out half layer,out float2 uv){
  #if defined(_EAVE_UPPER)
   const float4 shape=float4(13.9,8.4,1.2,2.8);layer=8;const float height=24.26;
  #elif defined(_EAVE_MIDDLE)
   const float4 shape=float4(21.64,15.14,2.,4.3);layer=4;const float height=18.56;
  #else
   const float4 shape=float4(30.1,20.1,3.8,7.);layer=0;const float height=12.56;
  #endif
  float depth=min(shape.y-abs(p.z-34),shape.x-abs(p.x));
  half weight=smoothstep(shape.z,shape.w,depth)*smoothstep(height-1.,height-.1,p.y);
  float3 q=p-float3(2.8146911,21.8039455,29.0677490);
  float f=dot(q,float3(-.47886825,.75459659,.44863054));
  float r=dot(q,float3(.68369097,.0000000745,.72977161));
  float u=dot(q,float3(.55068308,.65618896,-.51591086));
  if(f>.25&&f<40)weight*=smoothstep(.28674539,.34674539,max(abs(r),abs(u))/f);
  uv=saturate(float2(p.x/(shape.x*.45), (p.z-34)/(shape.y*.45))*.5+.5);
  return weight;
 }
 half3 InnerRadiance(float3 d,half rough,half layer,float2 positionUV){
  float2 uv=OctEave(d);half mip=saturate((rough-.25)/.75)*4;
  half3 south=SAMPLE_TEXTURE2D_ARRAY_LOD(_InnerGloss,sampler_InnerGloss,uv,layer,mip).rgb;
  half3 east=SAMPLE_TEXTURE2D_ARRAY_LOD(_InnerGloss,sampler_InnerGloss,uv,layer+1,mip).rgb;
  half3 north=SAMPLE_TEXTURE2D_ARRAY_LOD(_InnerGloss,sampler_InnerGloss,uv,layer+2,mip).rgb;
  half3 west=SAMPLE_TEXTURE2D_ARRAY_LOD(_InnerGloss,sampler_InnerGloss,uv,layer+3,mip).rgb;
  return .5*(lerp(west,east,positionUV.x)+lerp(south,north,positionUV.y));
 }
 half4 EaveBRDF(InputData data,SurfaceData surface){
  half mask,mix,face,side;EaveWeights(data.positionWS,mask,mix,face,side);float3 n=normalize(data.normalWS);
  half4 shaded=UniversalFragmentPBR(data,surface);
  UNITY_BRANCH if(mask>0){BRDFData finish=(BRDFData)0;InitializeBRDFData(surface,finish);half3 radiance=EaveGloss(reflect(-data.viewDirectionWS,n),finish.perceptualRoughness,face,side,mix);half fresnel=Pow4(1-saturate(dot(n,data.viewDirectionWS)));shaded.rgb+=mask*(radiance-_GlossyEnvironmentColor.rgb)*EnvironmentBRDFSpecular(finish,fresnel)*surface.occlusion;shaded.rgb=max(0,shaded.rgb);}
  half innerLayer;float2 innerUV;half inner=InnerWeight(data.positionWS,innerLayer,innerUV);
  UNITY_BRANCH if(inner>0){BRDFData finish=(BRDFData)0;InitializeBRDFData(surface,finish);half3 radiance=InnerRadiance(reflect(-data.viewDirectionWS,n),finish.perceptualRoughness,innerLayer,innerUV);half fresnel=Pow4(1-saturate(dot(n,data.viewDirectionWS)));shaded.rgb+=inner*(radiance-_GlossyEnvironmentColor.rgb)*EnvironmentBRDFSpecular(finish,fresnel)*surface.occlusion;shaded.rgb=max(0,shaded.rgb);}
  return shaded;
 }
 #define UniversalFragmentPBR EaveBRDF
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }Fallback "Universal Render Pipeline/Lit"
}
