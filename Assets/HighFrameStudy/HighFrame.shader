Shader "VanTu/MP1/Timber with upper roof reflection" {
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
 _Facing("Positive-axis irradiance",3D)="black"{}
 _Away("Negative-axis irradiance",3D)="black"{}

 _PorchRadiance("Prefiltered daylight",2DArray)=""{}
 _RoofRadiance("Existing lower-roof filtered radiance",2DArray)=""{}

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
 #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
 #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE3D(_Facing); SAMPLER(sampler_Facing);
 TEXTURE3D(_Away); SAMPLER(sampler_Away);
 TEXTURE2D_ARRAY(_PorchRadiance); SAMPLER(sampler_PorchRadiance);
#include "Assets/PorchLight/PorchCoefficients.hlsl"
 float _VT_PorchDisableDiffuse;
 float _VT_PorchDisableSpecular;
 half3 GlossSample(float2 uv,half layer,half mip){
    return SAMPLE_TEXTURE2D_ARRAY_LOD(_PorchRadiance,sampler_PorchRadiance,uv,layer,mip).rgb;
 }
 half3 ReflectedCourt(float3 p,half3 direction,half roughness){
    direction/=dot(abs(direction),half3(1,1,1));
    half2 uv=direction.xz;
    if(direction.y<0)uv=(1-abs(uv.yx))*lerp(-1.,1.,step(0.,uv));
    uv=uv*.5+.5;half mip=saturate((roughness-.25)/.75)*4.;
    half side=smoothstep(-1.4,1.4,abs(p.x)-24.2-(abs(p.z-37.35)-12.4));
    half3 inner=0;
    if(side<1){
        if(p.z>=37.35)inner=GlossSample(uv,4,mip);
        else {
            half t=smoothstep(19.5,23.15,p.z);
            inner=t>=1?GlossSample(uv,1,mip):GlossSample(uv,0,mip);
            if(t>0&&t<1)inner=lerp(inner,GlossSample(uv,1,mip),t);
        }
    }
    if(side>0)inner=lerp(inner,GlossSample(uv,p.x<0?2:3,mip),side);
    return inner;
 }
 
 TEXTURE2D_ARRAY(_RoofRadiance);SAMPLER(sampler_RoofRadiance);
 half3 UpperFrameReflection(float3 p,float3 d,half rough){
    d/=dot(abs(d),1.0.xxx);float2 uv=d.xz;
    if(d.y<0)uv=(1-abs(uv.yx))*lerp(-1.,1.,step(0.,uv));uv=uv*.5+.5;
    float frontDepth=20.1-abs(p.z-34),sideDepth=30.1-abs(p.x);
    half sideMix=smoothstep(-1.2,1.2,frontDepth-sideDepth);
    half face=p.z<34?0:2,side=p.x>0?1:3,mip=saturate((rough-.25)/.75)*4.;
    half3 a=SAMPLE_TEXTURE2D_ARRAY_LOD(_RoofRadiance,sampler_RoofRadiance,uv,face,mip).rgb;
    half3 b=SAMPLE_TEXTURE2D_ARRAY_LOD(_RoofRadiance,sampler_RoofRadiance,uv,side,mip).rgb;
    return lerp(a,b,sideMix);
 }
 half UpperFrameWeight(float3 p){
    float outside=max(abs(p.x)-24.2,abs(p.z-37.35)-12.4);
    half weight=smoothstep(-1.1,.35,outside)*smoothstep(12.9,14.7,p.y)*smoothstep(3.25,3.70,p.y);
    // Keep the approved RL1 projector cone outside this new term.
    float3 q=p-float3(2.8146911,21.8039455,29.0677490);
    float f=dot(q,float3(-.47886825,.75459659,.44863054));
    float r=dot(q,float3(.68369097,.0000000745,.72977161));
    float u=dot(q,float3(.55068308,.65618896,-.51591086));
    if(f>.25&&f<40)weight*=smoothstep(.28674539,.34674539,max(abs(r),abs(u))/f);
    return weight;
 }

 half4 PorchBRDF(InputData data,SurfaceData surface) {
    float3 n=normalize(data.normalWS), p=data.positionWS;
    float outside=max(abs(p.x)-24.2,abs(p.z-37.35)-12.4);
    half mask=smoothstep(-1.1,.35,outside)*(1.-smoothstep(12.9,14.7,p.y))*smoothstep(3.25,3.70,p.y);
    UNITY_BRANCH if(mask>0){
    float3 uvw=((p+.42*n-float3(-31.5,3.7,11.5))/float3(1.5,1.1,1.5)+.5)/float3(43,11,31);
    half3 positive=SAMPLE_TEXTURE3D_LOD(_Facing,sampler_Facing,uvw,0).rgb;
    half3 negative=SAMPLE_TEXTURE3D_LOD(_Away,sampler_Away,uvw,0).rgb;
    half energy=dot(n*n,lerp(negative,positive,step(0.,n)));
    data.bakedGI+=GetMainLight().color*(StoneSpectrum*energy*mask*(1.-_VT_PorchDisableDiffuse));
    }
    half4 shaded=UniversalFragmentPBR(data,surface);
    if(mask*(1.-_VT_PorchDisableSpecular)>0){
        BRDFData finish=(BRDFData)0;InitializeBRDFData(surface,finish);
        half3 reflected=ReflectedCourt(p,reflect(-data.viewDirectionWS,n),finish.perceptualRoughness);
        half fresnel=Pow4(1.-saturate(dot(n,data.viewDirectionWS)));
        // The seven source finishes all use URP's uniform environment fallback.
        shaded.rgb+=mask*(1.-_VT_PorchDisableSpecular)*(reflected-_GlossyEnvironmentColor.rgb)*EnvironmentBRDFSpecular(finish,fresnel)*surface.occlusion;
        shaded.rgb=max(0,shaded.rgb);
    }
    half upperWeight=UpperFrameWeight(p);
    UNITY_BRANCH if(upperWeight>0){
        BRDFData finish=(BRDFData)0;InitializeBRDFData(surface,finish);
        half3 radiance=UpperFrameReflection(p,reflect(-data.viewDirectionWS,n),finish.perceptualRoughness);
        half fresnel=Pow4(1.-saturate(dot(n,data.viewDirectionWS)));
        shaded.rgb+=upperWeight*(radiance-_GlossyEnvironmentColor.rgb)*EnvironmentBRDFSpecular(finish,fresnel)*surface.occlusion;
        shaded.rgb=max(0,shaded.rgb);
    }
    return shaded;
 }
 #define UniversalFragmentPBR PorchBRDF
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 } Fallback "Universal Render Pipeline/Lit"
}
