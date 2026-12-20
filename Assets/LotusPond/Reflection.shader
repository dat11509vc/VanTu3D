Shader "VanTu/MP1/Lotus reflection" {
 Properties { _BaseMap("Plant atlas",2D)="white"{} _Waves("Slopes",2D)="gray"{} }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-20"}
 Pass {Name "Reflected lotus" Tags {"LightMode"="UniversalForwardOnly"} Cull Off ZTest LEqual ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "LotusWind.hlsl"
 TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);TEXTURE2D(_Waves);SAMPLER(sampler_Waves);
 float _VT_PondReviewClock,_VT_PondReviewSeconds;
 struct A {float4 p:POSITION;float2 uv:TEXCOORD0;};
 struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float height:TEXCOORD2;};
 V vert(A a){
    float3 q=TransformObjectToWorld(a.p.xyz);float h=max(.001,.006-q.y);float3 eye=_WorldSpaceCameraPos;
    q.xz=MoveLotus(float3(q.x,.012-q.y,q.z)).xz;
    float t=saturate((eye.y-.013)/max(.001,eye.y-q.y));float3 p=lerp(eye,q,t);p.y=.013;
    float tm=lerp(_Time.y,_VT_PondReviewSeconds,_VT_PondReviewClock);
    float2 slope=SAMPLE_TEXTURE2D_LOD(_Waves,sampler_Waves,p.xz/4.7+tm*float2(.010,-.024),1).rg-.5;
    p.xz+=slope*(.045+.30*h);V o;o.p=TransformWorldToHClip(p);o.uv=a.uv;o.w=p;o.height=h;return o;
 }
 half4 frag(V i):SV_Target{
    float2 p=(i.w.xz-float2(-60,-79))/float2(16,21);clip(.978-dot(p,p));
    float3 v=GetWorldSpaceNormalizeViewDir(i.w);float fr=.021+.94*pow(1-abs(v.y),5);
    float fade=1.-smoothstep(32.,44.,distance(i.w,_WorldSpaceCameraPos));float tm=lerp(_Time.y,_VT_PondReviewSeconds,_VT_PondReviewClock);
    float signal=SAMPLE_TEXTURE2D(_Waves,sampler_Waves,i.w.xz/1.9-tm*.012).g;
    half3 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb*.39+half3(.010,.026,.021);
    return half4(c,fr*(.66+.30*signal)*fade);
 }
 ENDHLSL
 }}
}
