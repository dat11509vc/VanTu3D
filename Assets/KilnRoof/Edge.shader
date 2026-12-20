Shader "VanTu/Kiln/Grazing ceramic" {
 Properties{
 [MainTexture]_BaseMap("Clay face",2D)="white"{} [MainColor]_BaseColor("Firing",Color)=(1,1,1,1)
 [Normal]_BumpMap("Grain",2D)="bump"{} _BumpScale("Grain strength",Float)=.77
 _MetallicGlossMap("Finish",2D)="white"{} _Smoothness("Smoothness",Float)=1 _Metallic("Metal",Float)=0
 _Bed("Measured S2 bed normals",2D)="gray"{} _OcclusionStrength("Occlusion",Float)=1 _Surface("Surface",Float)=0
 }
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass{Name "Firing at the eave" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex LitPassVertex
 #pragma fragment Edge
 #define _NORMALMAP 1
 #define _METALLICSPECGLOSSMAP 1
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 TEXTURE2D(_Bed);SAMPLER(sampler_Bed);
 half4 Edge(Varyings i):SV_Target{
    SurfaceData sd;InitializeStandardLitSurfaceData(i.uv,sd);
    InputData d;InitializeInputData(i,sd.normalTS,d);
    float pixelWidth=-TransformWorldToView(i.positionWS).z*2./(_ScreenParams.y*abs(UNITY_MATRIX_P._m11));
    float w=smoothstep(.012,.040,pixelWidth);
    half3 bed=normalize(SAMPLE_TEXTURE2D(_Bed,sampler_Bed,(i.positionWS.xz-float2(25.5,13.6))/float2(4.8,4.4)).xyz*2.-1.);
    w*=smoothstep(-.90,-.45,dot(normalize(i.normalWS),bed));d.normalWS=normalize(lerp(d.normalWS,bed,w*.92));
    InitializeBakedGIData(i,d);half4 color=UniversalFragmentPBR(d,sd);color.rgb=MixFog(color.rgb,d.fogCoord);return color;
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }Fallback Off
}


