Shader "VanTu/MP1/Meadow beyond court"{
 Properties{
 [MainTexture]_BaseMap("Existing ground",2D)="white"{}
 [MainColor]_BaseColor("Existing tint",Color)=(1,1,1,1)
 [Normal]_BumpMap("Existing carved normal",2D)="bump"{}
 _BumpScale("Normal scale",Float)=1
 _MetallicGlossMap("Surface",2D)="white"{}
 _Smoothness("Smoothness",Float)=.22
 _Metallic("Metal",Float)=0
 _Land("Distant wooded edge",2D)="white"{}
 [HideInInspector]_Cull("Cull",Float)=2
 [HideInInspector]_Surface("Surface",Float)=0
 [HideInInspector]_ZWrite("Depth",Float)=1
 [HideInInspector]_Cutoff("Cutoff",Float)=.5
 }
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
 Pass{Name "Edge of site" Tags{"LightMode"="UniversalForwardOnly"} ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex LitPassVertex
 #pragma fragment LitPassFragment
 #pragma shader_feature_local _NORMALMAP
 #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_Land);SAMPLER(sampler_Land);
 #include "Distances.hlsl"
 half4 Meadow(InputData d,SurfaceData s){
    half4 ground=UniversalFragmentPBR(d,s);float3 ray=normalize(d.positionWS-_WorldSpaceCameraPos);
    float outside=max(abs(d.positionWS.x)-90,abs(d.positionWS.z+28)-120);
    float distance=length(d.positionWS-_WorldSpaceCameraPos);
    float soften=smoothstep(3.,100.,outside)*smoothstep(18.,115.,distance);
    half3 fields=half3(.205,.238,.145)*(1.+.065*sin(d.positionWS.x*.029+d.positionWS.z*.016)+.035*sin(d.positionWS.z*.068));
    ground.rgb=lerp(ground.rgb,fields,soften*.76);
    // Match the first band across the far plane, including views to the far corners.
    float depth=-TransformWorldToView(d.positionWS).z;
    ground.rgb=lerp(ground.rgb,terrain(ray,620,0).rgb,smoothstep(105.,280.,depth)*smoothstep(0.,34.,outside));
    return ground;
 }
 #define UniversalFragmentPBR Meadow
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }Fallback "Universal Render Pipeline/Lit"
}
