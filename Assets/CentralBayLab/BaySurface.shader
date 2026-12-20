Shader "VanTu/Study/Central bay finish" {
 Properties { [MainTexture]_BaseMap("Colour",2D)="white"{} [MainColor]_Tint("Pigment",Color)=(1,1,1,1) [Normal]_NormalMap("Tooling",2D)="bump"{} _RoughMap("Surface roughness",2D)="white"{} _Transfer("Diffuse transfer",2D)="black"{} _Gain("Calibration",Float)=1 _Roughness("Roughness scale",Float)=1 _Metal("Metal fraction",Range(0,1))=0 _Glow("Luminous optic",Float)=0 _SpecScale("Specular",Float)=1 }
 SubShader {Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {Name "Bay finish" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_NormalMap);SAMPLER(sampler_NormalMap);TEXTURE2D(_RoughMap);SAMPLER(sampler_RoughMap);TEXTURE2D(_Transfer);SAMPLER(sampler_Transfer);
 CBUFFER_START(UnityPerMaterial)
 half4 _Tint;half _Roughness,_Metal,_Gain,_Glow,_SpecScale;
 CBUFFER_END
 struct A{float4 vertex:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;float2 field:TEXCOORD1;};
 struct V{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;half3 n:TEXCOORD1;half4 t:TEXCOORD2;float4 uv:TEXCOORD3;};
 V Vert(A a){V o;o.ws=TransformObjectToWorld(a.vertex.xyz);o.pos=TransformWorldToHClip(o.ws);o.n=TransformObjectToWorldNormal(a.normal);o.t=half4(TransformObjectToWorldDir(a.tangent.xyz),a.tangent.w*GetOddNegativeScale());o.uv=float4(a.uv,a.field);return o;}
 half4 Frag(V i):SV_Target{
 half3 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv.xy).rgb*_Tint.rgb;
 half rough=clamp(SAMPLE_TEXTURE2D(_RoughMap,sampler_RoughMap,i.uv.xy).r*_Roughness,.15,.96);
 half3 bump=UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalMap,sampler_NormalMap,i.uv.xy),.65);
 half3 nn=normalize(i.n);half3 t=i.t.xyz-dot(i.t.xyz,nn)*nn;half3 n=nn;
 if(dot(t,t)>.0001){t=normalize(t);n=normalize(t*bump.x+cross(nn,t)*i.t.w*bump.y+nn*bump.z);}
 half3 eye=GetWorldSpaceNormalizeViewDir(i.ws);half3 f0=lerp(half3(.04,.04,.04),base,_Metal);
 half3 light=SAMPLE_TEXTURE2D_LOD(_Transfer,sampler_Transfer,i.uv.zw,0).rgb*_Gain;
 half3 colour=base*(1-_Metal)*light+base*_Glow;
 // The baked field contains direct and indirect diffuse. The local lights contribute only the view-dependent lobe here.
 #if defined(_ADDITIONAL_LIGHTS)
 uint count=GetAdditionalLightsCount();
 for(uint k=0;k<count;k++){Light l=GetAdditionalLight(k,i.ws,half4(1,1,1,1));half3 h=SafeNormalize(eye+l.direction);half nl=saturate(dot(n,l.direction)),nv=max(.02,saturate(dot(n,eye))),nh=saturate(dot(n,h)),vh=saturate(dot(eye,h));float a=rough*rough,a2=a*a;float denom=nh*nh*(a2-1)+1;float D=a2/(3.14159*denom*denom+.00001);float V=.5/(nl*sqrt(nv*nv*(1-a2)+a2)+nv*sqrt(nl*nl*(1-a2)+a2)+.0001);half3 F=f0+(1-f0)*pow(1-vh,5);colour+=l.color*(l.distanceAttenuation*l.shadowAttenuation*nl*D*V*_SpecScale)*F;}
 #endif
 return half4(colour,1);}
 ENDHLSL}
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }FallBack Off }