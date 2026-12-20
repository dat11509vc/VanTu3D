Shader "VanTu/Interior/Rear lime and joinery"{
Properties{_Pigment("Linear pigment and finish response",Vector)=(1,1,1,1) _Roughness("Roughness",Float)=.85 _LocalField("Indirect room field",Float)=1 [MainTexture]_BaseMap("Grain",2D)="white"{} _Incident("Room diffuse and contact",2D)="white"{}}
SubShader{Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
Pass{Tags{"LightMode"="UniversalForwardOnly"} Cull Back
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Incident);SAMPLER(sampler_Incident);
CBUFFER_START(UnityPerMaterial)
float _Roughness,_LocalField;float4 _Pigment;
CBUFFER_END
struct A{float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 light:TEXCOORD1;};
struct V{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float4 uv:TEXCOORD1;float3 ws:TEXCOORD2;};
V vert(A a){V o;o.pos=TransformObjectToHClip(a.pos.xyz);o.ws=TransformObjectToWorld(a.pos.xyz);o.n=TransformObjectToWorldNormal(a.n);o.uv=float4(a.uv,a.light);return o;}
half4 frag(V i):SV_Target{
 half3 grain=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb;half4 f=SAMPLE_TEXTURE2D(_Incident,sampler_Incident,i.uv.zw);
 half3 locality=.16*f.rgb*f.rgb;half3 n=normalize(i.n);half3 indirect=max(0,SampleSH(n))*lerp(1,f.a,_LocalField)*.72;
 half3 view=GetWorldSpaceNormalizeViewDir(i.ws);half3 ray=reflect(-view,n);
 half3 spec=GlossyEnvironmentReflection(ray,i.ws,_Roughness,1,GetNormalizedScreenSpaceUV(i.pos));
 half edge=.035+.10*Pow4(1-saturate(dot(n,view)));
 half3 reflected=spec*edge*(1-_Roughness)*f.a;
 return half4(grain*_Pigment.rgb*(locality*_LocalField+indirect)+reflected*_Pigment.a,1);
}
ENDHLSL}
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
}}
