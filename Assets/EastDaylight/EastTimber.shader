Shader "VanTu/MP1/East veranda daylight" {
Properties {
 [MainTexture]_BaseMap("Wood grain",2D)="white"{} [MainColor]_BaseColor("Timber",Color)=(1,1,1,1)
 [Normal]_BumpMap("Normal",2D)="bump"{} _BumpScale("Normal scale",Float)=1
 _MetallicGlossMap("Metal smooth",2D)="white"{} _Metallic("Metal",Float)=0 _Smoothness("Smoothness",Float)=1
 _OcclusionMap("Occlusion",2D)="white"{} _OcclusionStrength("Occlusion",Float)=1
 _Surface("Surface",Float)=0 [HideInInspector]_Cull("Cull",Float)=2 [HideInInspector]_ZWrite("Z write",Float)=1 [HideInInspector]_Cutoff("Cutoff",Float)=.5
 _EastGloss("Rough reflection",2DArray)=""{}
}
SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass{Name "Veranda timber" Tags{"LightMode"="UniversalForwardOnly"} Cull [_Cull] ZWrite On
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex EastVert
 #pragma fragment EastFrag
 #pragma shader_feature_local _NORMALMAP
 #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
 #pragma shader_feature_local_fragment _OCCLUSIONMAP
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
 #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
 #pragma multi_compile _ LOD_FADE_CROSSFADE
 #pragma multi_compile_instancing
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/Debugging3D.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"

 TEXTURE2D_ARRAY(_EastGloss); SAMPLER(sampler_EastGloss);
 float _VT_EastNoDiffuse, _VT_EastNoSpec;
 static half4 eastDiffuse;
 half influence(float3 p){
    return smoothstep(-35.2,-33.85,p.z)*(1.-smoothstep(-27.7,-26.7,p.z))*
        (1.-smoothstep(10.,13.,abs(p.x-55.)))*(1.-smoothstep(4.38,5.50,p.y));
 }
 half3 galleryGloss(half3 ray,half rough,float z){
    ray/=dot(abs(ray),half3(1,1,1));half2 uv=ray.xz;
    if(ray.y<0)uv=(1.-abs(uv.yx))*lerp(-1.,1.,step(0.,uv));
    uv=uv*.5+.5;float layer=clamp((z+33.85)/3,0,2),lo=min(floor(layer),1);half mip=saturate((rough-.25)/.75)*4.;
    return lerp(SAMPLE_TEXTURE2D_ARRAY_LOD(_EastGloss,sampler_EastGloss,uv,lo,mip).rgb,
                SAMPLE_TEXTURE2D_ARRAY_LOD(_EastGloss,sampler_EastGloss,uv,lo+1,mip).rgb,layer-lo);
 }
 half3 EastGI(BRDFData brdf,BRDFData coat,half coatMask,half3 gi,half occ,float3 p,half3 n,half3 view,float2 screenUV){
    half mask=influence(p);half3 result=half3(0,0,0);
    if(mask<=0){result=GlobalIllumination(brdf,coat,coatMask,gi,occ,p,n,view,screenUV);}
    else {
    half3 d=lerp(gi,eastDiffuse.rgb,mask*(1.-_VT_EastNoDiffuse));
    half3 ray=reflect(-view,n);half amount=mask*(1.-_VT_EastNoSpec);half3 spec=0;
    if(amount<1)spec=(1.-amount)*GlossyEnvironmentReflection(ray,p,brdf.perceptualRoughness,1,screenUV);
    if(amount>0)spec+=amount*galleryGloss(ray,brdf.perceptualRoughness,p.z);
    result=EnvironmentBRDF(brdf,d,spec,Pow4(1.-saturate(dot(n,view))))*occ;
    }
    return result;
 }
 #define GlobalIllumination EastGI
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #undef GlobalIllumination
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 struct EastVaryings { Varyings basePass; half3 incidentDiffuse:TEXCOORD11; };
 struct EastAttributes {Attributes source;half4 light:COLOR;};
 EastVaryings EastVert(EastAttributes input){
    EastVaryings o;o.basePass=LitPassVertex(input.source);o.incidentDiffuse=input.light.rgb*input.light.rgb;return o;
 }
 void EastFrag(EastVaryings i,out half4 color:SV_Target0){eastDiffuse=half4(i.incidentDiffuse,1);LitPassFragment(i.basePass,color);}
 ENDHLSL }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
}Fallback Off
}

