Shader "Hidden/VTLab/Normal zones"{SubShader{Tags{"RenderPipeline"="UniversalPipeline"}
Pass{Tags{"LightMode"="UniversalForwardOnly"} HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
struct O{float4 pos:SV_POSITION;float3 normal:TEXCOORD0;};
O vert(float4 p:POSITION,float3 n:NORMAL){O o;o.pos=TransformObjectToHClip(p.xyz);o.normal=TransformObjectToWorldNormal(n);return o;}
half4 frag(O i):SV_Target{float3 n=normalize(i.normal);if(n.z<-.38&&abs(n.y)<.29){if(n.x<-.38)return half4(1,0,1,1);if(n.x>.38)return half4(0,1,1,1);}return half4(1,1,0,1);}
ENDHLSL
}}}
