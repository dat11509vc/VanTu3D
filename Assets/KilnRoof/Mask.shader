Shader "Hidden/VTQA/KilnMask" { Properties{_Tint("Tier",Color)=(1,0,1,1) _Raised("Tile patch",Float)=0}
SubShader{Tags{"RenderPipeline"="UniversalPipeline"} Pass{Cull Back
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
float4 _Tint;float _Raised;float4 _VT_CourseEye;
struct Input{float4 p:POSITION;float4 seat:TEXCOORD1;};
float4 vert(Input i):SV_POSITION{float w=smoothstep(12.,34.,distance(TransformObjectToWorld(i.p.xyz),_VT_CourseEye.xyz));i.p.y+=_Raised*w*(i.seat.x-.008*w*w);return TransformObjectToHClip(i.p.xyz);}
half4 frag():SV_Target{return _Tint;}
ENDHLSL
}}}
