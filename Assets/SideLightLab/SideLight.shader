Shader "VanTu/Study/Measured side light" {
 Properties { [MainTexture]_BaseMap("Albedo",2D)="white"{} [MainColor]_BaseColor("Tint",Color)=(1,1,1,1) _Transfer("Static diffuse",2D)="black"{} _Gain("Witness calibration",Float)=1 _Part("0 floor 1 shaft 2 gauge",Float)=0 }
 SubShader {Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"} Pass { Name "Static hall diffuse" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Transfer);SAMPLER(sampler_Transfer);
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseMap_ST,_BaseColor;float _Gain,_Part;
 CBUFFER_END
 struct A{float4 vertex:POSITION;float2 uv:TEXCOORD0;};struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float2 uv:TEXCOORD1;};
 V Vert(A a){V o;o.ws=TransformObjectToWorld(a.vertex.xyz);o.pos=TransformWorldToHClip(o.ws);o.uv=a.uv;return o;}
 half4 Frag(V i):SV_Target{
 float x=i.ws.x,y=i.ws.z+148,h=i.ws.y;float2 st=i.uv;
 if(_Part<.5)st=float2(5+372*(x+23.79)/47.58,5+126*(y-173.2)/24.09)/float2(384,256);
 else if(_Part<1.5){float k=round((x+17.5)/7);float j=y<182?0:(y<189.7?1:2);float cy=j<.5?178.4:(j<1.5?185.6:193.8);
 float phase=frac(atan2(y-cy,x-(7*k-17.5))/6.2831853+1);
 st=float2(64*k+3+58*phase,142+38*j+32*saturate((h-3.945)/8.245))/float2(384,256);}
 half3 light=SAMPLE_TEXTURE2D_LOD(_Transfer,sampler_Transfer,st,0).rgb*_Gain;
 half3 albedo=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,TRANSFORM_TEX(i.uv,_BaseMap)).rgb*_BaseColor.rgb;
 return half4(albedo*light,1);}
 ENDHLSL }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 } FallBack Off }