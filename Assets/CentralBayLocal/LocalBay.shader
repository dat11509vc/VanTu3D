Shader "VanTu/Interior/Central bay localized" {
 Properties { [Toggle(_LOCAL_POST)] _PostFill("Post contact occlusion",Float)=0  [Toggle(_LOCAL_FLOOR)] _FloorFill("Use existing room sky",Float)=0  [HideInInspector] _Emitter0("Emitter0",Vector)=(0,0,0,0) [HideInInspector] _Direction0("Direction0",Vector)=(0,0,0,0) [HideInInspector] _Radiance0("Radiance0",Vector)=(0,0,0,0) [HideInInspector] _Falloff0("Falloff0",Vector)=(0,0,0,0) [HideInInspector] _Emitter1("Emitter1",Vector)=(0,0,0,0) [HideInInspector] _Direction1("Direction1",Vector)=(0,0,0,0) [HideInInspector] _Radiance1("Radiance1",Vector)=(0,0,0,0) [HideInInspector] _Falloff1("Falloff1",Vector)=(0,0,0,0)
 [MainTexture]_BaseMap("Colour",2D)="white"{} [MainColor]_Tint("Pigment",Color)=(1,1,1,1) [Normal]_NormalMap("Tooling",2D)="bump"{} _RoughMap("Surface roughness",2D)="white"{} _Transfer("Diffuse transfer",2D)="black"{} _Gain("Calibration",Float)=1 _Roughness("Roughness scale",Float)=1 _Metal("Metal fraction",Range(0,1))=0 _Glow("Luminous optic",Float)=0 _SpecScale("Specular",Float)=1 }
 SubShader {Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {Name "Bay finish" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma shader_feature_local_fragment _ _LOCAL_FLOOR _LOCAL_POST
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_NormalMap);SAMPLER(sampler_NormalMap);TEXTURE2D(_RoughMap);SAMPLER(sampler_RoughMap);TEXTURE2D(_Transfer);SAMPLER(sampler_Transfer);
 CBUFFER_START(UnityPerMaterial)
 half4 _Tint;half _Roughness,_Metal,_Gain,_Glow,_SpecScale;
 float4 _Emitter0,_Direction0,_Radiance0,_Falloff0,_Emitter1,_Direction1,_Radiance1,_Falloff1;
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
 #if defined(_LOCAL_FLOOR)
 float2 st=(i.ws.xz-float2(-4.34,29.56))/float2(8.68,9.04);
 light=max(0,SampleSH(n))+SAMPLE_TEXTURE2D_LOD(_Transfer,sampler_Transfer,saturate(st),0).rgb*_Gain;
 #elif defined(_LOCAL_POST)
 float2 st=i.uv.zw*float2(3,1.5)-float2(1,0);half4 transfer=SAMPLE_TEXTURE2D_LOD(_Transfer,sampler_Transfer,st,0);light=max(0,SampleSH(n))*saturate(transfer.a)+transfer.rgb*_Gain;
 #endif
 half3 colour=base*(1-_Metal)*light+base*_Glow;
 // The baked field contains direct and indirect diffuse. The local lights contribute only the view-dependent lobe here.
 [unroll] for(int k=0;k<2;k++){
 float3 pos=k==0?_Emitter0.xyz:_Emitter1.xyz;half4 fall=k==0?_Falloff0:_Falloff1;
 float3 delta=pos-i.ws;float ds=max(dot(delta,delta),0.000061);Light l=(Light)0;
 l.direction=delta*rsqrt(ds);l.color=k==0?_Radiance0.rgb:_Radiance1.rgb;
 l.distanceAttenuation=DistanceAttenuation(ds,fall.xy)*AngleAttenuation(k==0?_Direction0.xyz:_Direction1.xyz,l.direction,fall.zw);
 l.shadowAttenuation=1;
 half3 h=SafeNormalize(eye+l.direction);half nl=saturate(dot(n,l.direction)),nv=max(.02,saturate(dot(n,eye))),nh=saturate(dot(n,h)),vh=saturate(dot(eye,h));float a=rough*rough,a2=a*a;float denom=nh*nh*(a2-1)+1;float D=a2/(3.14159*denom*denom+.00001);float V=.5/(nl*sqrt(nv*nv*(1-a2)+a2)+nv*sqrt(nl*nl*(1-a2)+a2)+.0001);half3 F=f0+(1-f0)*pow(1-vh,5);colour+=l.color*(l.distanceAttenuation*l.shadowAttenuation*nl*D*V*_SpecScale)*F;}
 return half4(colour,1);}
 ENDHLSL}
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 }FallBack Off }