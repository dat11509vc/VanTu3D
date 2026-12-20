Shader "VanTu/Study/North enclosure"{
Properties{[MainTexture]_BaseMap("Finish",2D)="white"{} [MainColor]_BaseColor("Pigment",Color)=(1,1,1,1) [Normal]_BumpMap("Relief",2D)="bump"{} _SkyField("Directional sky transfer",2D)="white"{} _Bounce("Reflected courtyard sun",2D)="black"{} _Metallic("Metal",Range(0,1))=0 _Smoothness("Smoothness",Range(0,1))=.4 _BumpScale("Relief strength",Float)=.6}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass{Name "North daylight" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
HLSLPROGRAM
#pragma target 3.0
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_BumpMap);SAMPLER(sampler_BumpMap);TEXTURE2D(_SkyField);SAMPLER(sampler_SkyField);TEXTURE2D(_Bounce);SAMPLER(sampler_Bounce);
CBUFFER_START(UnityPerMaterial)
half4 _BaseColor;float4 _BaseMap_ST;half _BumpScale,_Metallic,_Smoothness;
CBUFFER_END
struct A{float4 p:POSITION;float3 n:NORMAL;float4 t:TANGENT;float2 uv:TEXCOORD0;half4 ao:COLOR;};
struct V{float4 p:SV_POSITION;float3 ws:TEXCOORD0;half3 n:TEXCOORD1;half4 t:TEXCOORD2;float2 uv:TEXCOORD3;half ao:TEXCOORD4;};
V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.ws=TransformObjectToWorld(i.p.xyz);o.n=TransformObjectToWorldNormal(i.n);o.t=half4(TransformObjectToWorldDir(i.t.xyz),i.t.w*GetOddNegativeScale());o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.ao=i.ao.r;return o;}
half4 frag(V i):SV_Target{
half4 pigment=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;
half3 nn=normalize(i.n),tt=normalize(i.t.xyz-dot(i.t.xyz,nn)*nn),b=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
half3 n=normalize(tt*b.x+cross(nn,tt)*i.t.w*b.y+nn*b.z);
float2 field=(float2(6,3)+saturate((i.ws.xy-float2(-24.6,3.6))/float2(49.2,9))*float2(504,122))/float2(512,128);
half3 sky=SAMPLE_TEXTURE2D(_SkyField,sampler_SkyField,field).rgb;
InputData d=(InputData)0;d.positionWS=i.ws;d.normalWS=n;d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(i.ws);d.bakedGI=max(0,SampleSH(n))*sky*i.ao;half3 bounce=SAMPLE_TEXTURE2D(_Bounce,sampler_Bounce,saturate((i.ws.xy-float2(-24.6,3.6))/float2(49.2,9))).rgb;d.bakedGI+=GetMainLight().color*bounce*(1-n.y)*i.ao;d.shadowCoord=TransformWorldToShadowCoord(i.ws);d.shadowMask=half4(1,1,1,1);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.p);
SurfaceData s=(SurfaceData)0;s.albedo=pigment.rgb;s.smoothness=_Smoothness;s.metallic=_Metallic;s.occlusion=i.ao;s.normalTS=b;s.alpha=1;
return UniversalFragmentPBR(d,s);}
ENDHLSL}
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
}Fallback Off}
