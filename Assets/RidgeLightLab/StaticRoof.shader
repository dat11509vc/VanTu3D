Shader "VanTu/Interior/Static roof bounce"{
Properties{
[HideInInspector]_Origin("Source",Vector)=(0,0,0,0)
[HideInInspector]_Forward("Beam",Vector)=(0,0,1,0)
[HideInInspector]_Right("Tangent",Vector)=(1,0,0,0)
[HideInInspector]_Up("Bitangent",Vector)=(0,1,0,0)
[HideInInspector]_Half("Half field slope",Float)=0.286745
_BaseMap("Timber grain",2D)="white"{} _BaseColor("Pigment",Color)=(1,1,1,1) _Field("Direct field and depth",2D)="black"{}}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-30" "RenderType"="Transparent"}
Pass{Tags{"LightMode"="UniversalForward"} Blend One One ZWrite Off ZTest Equal Cull Back ColorMask RGB
HLSLPROGRAM
#pragma target 3.5
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Field);
CBUFFER_START(UnityPerMaterial)
float4 _BaseColor,_BaseMap_ST,_Origin,_Right,_Up,_Forward;float _Half;
CBUFFER_END
struct Out{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float2 uv:TEXCOORD1;};
Out vert(float4 p:POSITION,float2 uv:TEXCOORD0){Out o;o.ws=TransformObjectToWorld(p.xyz);o.pos=TransformObjectToHClip(p.xyz);o.uv=TRANSFORM_TEX(uv,_BaseMap);return o;}
half3 tap(int2 pos,float depth){float4 sample=LOAD_TEXTURE2D(_Field,clamp(pos,0,255));return abs(sample.a-depth)<.09?sample.rgb:0;}
half4 frag(Out i):SV_Target{
 float3 dir=i.ws-_Origin.xyz;float depth=dot(dir,_Forward.xyz);clip(depth-.25);
 float2 uv=float2(dot(dir,_Right.xyz),dot(dir,_Up.xyz))/(2*_Half*depth)+.5;
 clip(min(min(uv.x,uv.y),1-max(uv.x,uv.y)));
 float2 st=uv*256-.5;int2 cell=(int2)floor(st);float2 blend=frac(st);
 half3 field=lerp(lerp(tap(cell,depth),tap(cell+int2(1,0),depth),blend.x),lerp(tap(cell+int2(0,1),depth),tap(cell+int2(1,1),depth),blend.x),blend.y);
 return half4(field*_BaseColor.rgb*SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb,0);
}
ENDHLSL}}}

