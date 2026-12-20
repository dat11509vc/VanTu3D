Shader "Hidden/VanTu/Frame stations"{SubShader{Tags{"RenderPipeline"="UniversalPipeline"} Pass{Cull Back HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A{float4 p:POSITION;float2 uv:TEXCOORD1;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.uv=i.uv;return o;}
half4 frag(V i):SV_Target{int id=(int)floor(i.uv.x*6)+6*(int)floor(i.uv.y*4);return id<4?half4(1,0,1,1):id<12?half4(0,1,1,1):id<20?half4(1,1,0,1):half4(0,1,0,1);}
ENDHLSL}}}
