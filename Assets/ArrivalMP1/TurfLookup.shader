Shader "VanTu/Study/Short grass lookup"{
 Properties{
 [MainTexture]_BaseMap("Existing ground",2D)="white"{}
 [MainColor]_BaseColor("Tint",Color)=(1,1,1,1)
 [Normal]_BumpMap("Unused legacy normal",2D)="bump"{}
 _BumpScale("Normal scale",Float)=1
 _MetallicGlossMap("Unused legacy surface",2D)="white"{}
 _Smoothness("Smoothness",Float)=.1
 _Metallic("Metal",Float)=0
 _TurfMap("Original grass albedo",2D)="white"{}
 [Normal]_TurfNormal("Original grass relief",2D)="bump"{}
 _TurfVariation("Linear macro variation",2D)="gray"{}
 _Land("Distant wooded edge",2D)="white"{}
 [HideInInspector]_Cull("Cull",Float)=2
 [HideInInspector]_Surface("Surface",Float)=0
 [HideInInspector]_ZWrite("Depth",Float)=1
 [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
 Pass{Name "Short grass" Tags{"LightMode"="UniversalForwardOnly"} ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex LitPassVertex
 #pragma fragment LitPassFragment
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #pragma shader_feature_local_fragment _ VT_GROUND_HORIZON
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_TurfVariation);SAMPLER(sampler_TurfVariation);
 TEXTURE2D(_TurfMap);SAMPLER(sampler_TurfMap);
 TEXTURE2D(_TurfNormal);SAMPLER(sampler_TurfNormal);
 TEXTURE2D(_Land);SAMPLER(sampler_Land);
 #include "Assets/CourtyardSky/Distances.hlsl"
 float TurfHash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float TurfNoise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3.-2.*f);return lerp(lerp(TurfHash(i),TurfHash(i+float2(1,0)),f.x),lerp(TurfHash(i+float2(0,1)),TurfHash(i+1.),f.x),f.y);}
 half4 Turf(InputData d,SurfaceData s){
   float2 uv=d.positionWS.xz*.5;
   half3 grass=SAMPLE_TEXTURE2D(_TurfMap,sampler_TurfMap,uv).rgb;
   float2 fieldUV=(d.positionWS.xz+float2(128.,156.))/256.;
   float variation;
   [branch] if(all(fieldUV>=.5/256.)&&all(fieldUV<=1.-.5/256.)) variation=SAMPLE_TEXTURE2D_LOD(_TurfVariation,sampler_TurfVariation,fieldUV,0).r*.26-.13;
   else variation=(TurfNoise(d.positionWS.xz*.11)-.5)*.16+(TurfNoise(d.positionWS.xz*.031+float2(6.3,1.2))-.5)*.10;
   s.albedo=grass*(1.+variation);s.metallic=0;s.smoothness=.1;s.occlusion=1;s.alpha=1;
   if(d.normalWS.y>.7){half3 n=UnpackNormal(SAMPLE_TEXTURE2D(_TurfNormal,sampler_TurfNormal,uv));d.normalWS=normalize(half3(n.x,n.z,n.y));}
   half4 ground=UniversalFragmentPBR(d,s);
   #if defined(VT_GROUND_HORIZON)
     float3 ray=normalize(d.positionWS-_WorldSpaceCameraPos);
     float outside=max(abs(d.positionWS.x)-90,abs(d.positionWS.z+28)-120);
     float distance=length(d.positionWS-_WorldSpaceCameraPos);
     float soften=smoothstep(3.,100.,outside)*smoothstep(18.,115.,distance);
     half3 fields=half3(.205,.238,.145)*(1.+.065*sin(d.positionWS.x*.029+d.positionWS.z*.016)+.035*sin(d.positionWS.z*.068));
     ground.rgb=lerp(ground.rgb,fields,soften*.76);
     float depth=-TransformWorldToView(d.positionWS).z;
     ground.rgb=lerp(ground.rgb,terrain(ray,620,0).rgb,smoothstep(105.,280.,depth)*smoothstep(0.,34.,outside));
   #endif
   return ground;
 }
 #define UniversalFragmentPBR Turf
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }Fallback "Universal Render Pipeline/Lit"
}
