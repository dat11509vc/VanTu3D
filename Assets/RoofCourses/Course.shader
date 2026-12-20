Shader "VanTu/Courses/Seated ceramic" {
Properties {
 [MainTexture] _BaseMap ("Kiln color",2D)="white"{}
 _BareFace ("Fired face without imprinted joints",2D)="white"{}
 [MainColor] _BaseColor ("Tint", Color)=(1,1,1,1)
 [Normal] _BumpMap ("Ceramic normal",2D)="bump"{}
 _BumpScale ("Relief", Float)=0.6
 _MetallicGlossMap ("Finish",2D)="white"{}
 _Smoothness ("Smoothness",Range(0,1))=1
 _Metallic ("Metal",Range(0,1))=0
 _ParallaxMap ("Course height",2D)="black"{}
 _Parallax ("Parallax", Range(0,.05))=.007
 _OcclusionStrength ("Occlusion",Float)=1
 _Surface ("Surface",Float)=0
}
SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
Pass { Name "Forward" Tags {"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On 
HLSLPROGRAM
#pragma target 3.0
#pragma vertex CourseVertex
#pragma fragment CourseFragment
#define _NORMALMAP 1
#define _METALLICSPECGLOSSMAP 1
#define _PARALLAXMAP 1
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
float4 _VT_CourseEye;
struct CourseInput {float4 pos:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;float4 seat:TEXCOORD1;};
Varyings CourseVertex(CourseInput v) {
    Attributes a=(Attributes)0;
    float d=distance(TransformObjectToWorld(v.pos.xyz),_VT_CourseEye.xyz);
    float w=smoothstep(12.,34.,d);
    v.pos.y+=w*(v.seat.x-.008*w*w);
    float3 n=lerp(v.normal,v.seat.yzw,w);
    n=dot(n,n)>.0001?normalize(n):v.seat.yzw;
    a.positionOS=v.pos;a.texcoord=v.uv;a.normalOS=n;a.tangentOS=v.tangent;return LitPassVertex(a);}

TEXTURE2D(_BareFace); SAMPLER(sampler_BareFace);
half4 CourseFragment(Varyings input):SV_Target {
    float w=smoothstep(12.,34.,distance(input.positionWS,_VT_CourseEye.xyz));
    float2 uv=input.uv;
    half3 view=GetViewDirectionTangentSpace(input.tangentWS,input.normalWS,GetWorldSpaceNormalizeViewDir(input.positionWS));
    ApplyPerPixelDisplacement(view,uv);
    SurfaceData sd;InitializeStandardLitSurfaceData(uv,sd);
    sd.albedo=lerp(SAMPLE_TEXTURE2D(_BareFace,sampler_BareFace,input.uv).rgb*_BaseColor.rgb,sd.albedo,w);
    sd.normalTS=normalize(lerp(half3(0,0,1),sd.normalTS,w));
    InputData lighting;InitializeInputData(input,sd.normalTS,lighting);InitializeBakedGIData(input,lighting);
    half4 c=UniversalFragmentPBR(lighting,sd);c.rgb=MixFog(c.rgb,lighting.fogCoord);return c;
}
ENDHLSL
}
Pass { Name "Shadow" Tags {"LightMode"="ShadowCaster"} Cull Back ZWrite On ColorMask 0
HLSLPROGRAM
#pragma target 3.0
#pragma vertex CourseVertex
#pragma fragment ShadowPassFragment
#pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
float4 _VT_CourseEye;
struct CourseInput {float4 pos:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;float4 seat:TEXCOORD1;};
Varyings CourseVertex(CourseInput v) {
    Attributes a=(Attributes)0;
    float d=distance(TransformObjectToWorld(v.pos.xyz),_VT_CourseEye.xyz);
    float w=smoothstep(12.,34.,d);
    v.pos.y+=w*(v.seat.x-.008*w*w);
    float3 n=lerp(v.normal,v.seat.yzw,w);
    n=dot(n,n)>.0001?normalize(n):v.seat.yzw;
    a.positionOS=v.pos;a.texcoord=v.uv;a.normalOS=n;return ShadowPassVertex(a);}
ENDHLSL
}
Pass { Name "Depth" Tags {"LightMode"="DepthOnly"} Cull Back ZWrite On ColorMask R
HLSLPROGRAM
#pragma target 3.0
#pragma vertex CourseVertex
#pragma fragment DepthOnlyFragment
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
float4 _VT_CourseEye;
struct CourseInput {float4 pos:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;float4 seat:TEXCOORD1;};
Varyings CourseVertex(CourseInput v) {
    Attributes a=(Attributes)0;
    float d=distance(TransformObjectToWorld(v.pos.xyz),_VT_CourseEye.xyz);
    float w=smoothstep(12.,34.,d);
    v.pos.y+=w*(v.seat.x-.008*w*w);
    float3 n=lerp(v.normal,v.seat.yzw,w);
    n=dot(n,n)>.0001?normalize(n):v.seat.yzw;
    a.position=v.pos;a.texcoord=v.uv;return DepthOnlyVertex(a);}
ENDHLSL
}
Pass { Name "Normals" Tags {"LightMode"="DepthNormals"} Cull Back ZWrite On 
HLSLPROGRAM
#pragma target 3.0
#pragma vertex CourseVertex
#pragma fragment DepthNormalsFragment
#define _NORMALMAP 1
#define _METALLICSPECGLOSSMAP 1
#define _PARALLAXMAP 1
#pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
float4 _VT_CourseEye;
struct CourseInput {float4 pos:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;float4 seat:TEXCOORD1;};
Varyings CourseVertex(CourseInput v) {
    Attributes a=(Attributes)0;
    float d=distance(TransformObjectToWorld(v.pos.xyz),_VT_CourseEye.xyz);
    float w=smoothstep(12.,34.,d);
    v.pos.y+=w*(v.seat.x-.008*w*w);
    float3 n=lerp(v.normal,v.seat.yzw,w);
    n=dot(n,n)>.0001?normalize(n):v.seat.yzw;
    a.positionOS=v.pos;a.texcoord=v.uv;a.normal=n;a.tangentOS=v.tangent;return DepthNormalsVertex(a);}
ENDHLSL
}
}
Fallback Off
}
