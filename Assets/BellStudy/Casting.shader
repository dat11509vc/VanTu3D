Shader "VanTu/Study/Cast pavilion bronze" {
 Properties {
 [MainTexture]_BaseMap("Timber grain",2D)="white"{}
 [MainColor]_BaseColor("Finish",Color)=(1,1,1,1)
 [Normal]_BumpMap("Grain normal",2D)="bump"{}
 _BumpScale("Normal scale",Float)=1
 _MetallicGlossMap("Metal and smoothness",2D)="white"{}
 _Metallic("Metal",Float)=0
 _Smoothness("Smoothness",Float)=1
 _OcclusionStrength("Occlusion",Float)=1
 _Surface("Surface",Float)=0
 _Canopy("Cast environment",Cube)="black"{}
 [HideInInspector]_Cull("Cull",Float)=2
 [HideInInspector]_ZWrite("ZWrite",Float)=1
 [HideInInspector]_Cutoff("Cutoff",Float)=0.5
 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass {Name "Timber daylight" Tags {"LightMode"="UniversalForwardOnly"} ZWrite On Cull [_Cull]
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex LitPassVertex
 #pragma fragment LitPassFragment
 #pragma shader_feature_local _NORMALMAP
 #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
 #define _ENVIRONMENTREFLECTIONS_OFF 1
 #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURECUBE(_Canopy);SAMPLER(sampler_Canopy);
 half4 CastBRDF(InputData data,SurfaceData surface){
    half4 result=UniversalFragmentPBR(data,surface);
    BRDFData finish=(BRDFData)0;InitializeBRDFData(surface,finish);
    half3 dir=reflect(-data.viewDirectionWS,normalize(data.normalWS));
    half mip=PerceptualRoughnessToMipmapLevel(finish.perceptualRoughness);
    half3 radiance=SAMPLE_TEXTURECUBE_LOD(_Canopy,sampler_Canopy,dir,mip).rgb;
    half fresnel=Pow4(1.-saturate(dot(data.normalWS,data.viewDirectionWS)));
    result.rgb=max(0,result.rgb+(radiance-_GlossyEnvironmentColor.rgb)*EnvironmentBRDFSpecular(finish,fresnel)*surface.occlusion);
    return result;
 }
 #define UniversalFragmentPBR CastBRDF
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 } Fallback "Universal Render Pipeline/Lit"
}
