Shader "Hidden/VanTu/North rear mask"{SubShader{Tags{"RenderPipeline"="UniversalPipeline"} Pass{Cull Back HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct A{float4 p:POSITION;};struct V{float4 p:SV_POSITION;float3 ws:TEXCOORD0;};
V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);o.ws=TransformObjectToWorld(i.p.xyz);return o;}
half4 frag(V i):SV_Target{float y=i.ws.z+148;float x=abs(i.ws.x);if(x<1.93&&y>197.7&&y<198.2&&i.ws.y>=3.8&&i.ws.y<=9.16)return half4(1,0,1,1);
 if(x<25.25 && abs(frac((x+3.5)/7.0-.5)-.5)*7<.73 && abs(y-197.8)<.73&&i.ws.y>=3.59&&i.ws.y<=4.34)return half4(0,1,1,1);
 return half4(.03,.03,.03,1);}
ENDHLSL}}}
