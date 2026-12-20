Shader "VanTu/MP1/Backlit lotus" {
 Properties {
 [MainTexture]_BaseMap("Botanical atlas",2D)="white"{}
 [MainColor]_BaseColor("Tint",Color)=(1,1,1,1)
 _Metallic("Metal",Float)=0
 _Smoothness("Waxy surface",Range(0,1))=.22
 _Surface("Surface",Float)=0
 [HideInInspector]_Cull("Cull",Float)=0
 [HideInInspector]_ZWrite("Depth",Float)=1
 }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
 Pass {Name "Petal daylight" Tags {"LightMode"="UniversalForwardOnly"} Cull Off ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex LotusVertex
 #pragma fragment LitPassFragment
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #include "LotusWind.hlsl"
 half4 PetalBRDF(InputData d,SurfaceData s){
    half3 n=normalize(d.normalWS);n*=dot(n,d.viewDirectionWS)<0?-1.:1.;d.normalWS=n;
    Light sun=GetMainLight(d.shadowCoord);
    half through=saturate(-dot(n,sun.direction));half petal=saturate((s.albedo.r-s.albedo.g)*3.);
    d.bakedGI+=sun.color*through*(.16+.20*petal)*lerp(.25,1.,sun.shadowAttenuation);
    return UniversalFragmentPBR(d,s);
 }
 #define UniversalFragmentPBR PetalBRDF
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 Varyings LotusVertex(Attributes input)
 {
    input.positionOS.xyz = MoveLotusObject(input.positionOS.xyz);
    return LitPassVertex(input);
 }
 ENDHLSL
 }
 Pass {
    Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"}
    ZWrite On ZTest LEqual ColorMask 0 Cull Off
    HLSLPROGRAM
    #pragma target 3.0
    #pragma vertex LotusShadowVertex
    #pragma fragment ShadowPassFragment
    #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
    #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
    #include "LotusWind.hlsl"
    Varyings LotusShadowVertex(Attributes input)
    {
        input.positionOS.xyz = MoveLotusObject(input.positionOS.xyz);
        return ShadowPassVertex(input);
    }
    ENDHLSL
 }
 Pass {
    Name "DepthOnly" Tags {"LightMode"="DepthOnly"}
    ZWrite On ColorMask R Cull Off
    HLSLPROGRAM
    #pragma target 3.0
    #pragma vertex LotusDepthVertex
    #pragma fragment DepthOnlyFragment
    #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
    #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
    #include "LotusWind.hlsl"
    Varyings LotusDepthVertex(Attributes input)
    {
        input.position.xyz = MoveLotusObject(input.position.xyz);
        return DepthOnlyVertex(input);
    }
    ENDHLSL
 }
 }Fallback "Universal Render Pipeline/Lit"
}
