Shader "VanTu/MP1/Courtyard daylight" {
 Properties {
 _Day("Daylight hemisphere",2D)="white"{}
 _Land("Landscape bands",2D)="white"{}
 _SunDir("Direction to sun",Vector)=(-.461373,.697827,-.54788,0)
 }
 SubShader {Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off
 Pass {
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_Day);SAMPLER(sampler_Day);TEXTURE2D(_Land);SAMPLER(sampler_Land);
 float4 _SunDir;
 struct V {float4 clip:SV_POSITION;float3 ray:TEXCOORD0;};
 V vert(float4 p:POSITION){V o;o.clip=TransformObjectToHClip(p.xyz);o.ray=p.xyz;return o;}
 #include "Distances.hlsl"
 half4 frag(V i):SV_Target{
    float3 ray=normalize(i.ray);float el=asin(clamp(ray.y,-1.,1.));
    half4 air=SAMPLE_TEXTURE2D_LOD(_Day,sampler_Day,float2(longitude(ray.xz),saturate(el*.63661977)),0);
    float chord=length(ray-_SunDir.xyz);
    float disc=1-smoothstep(.00365,.0057,chord);
    half3 light=air.rgb+half3(1.05,.89,.65)*air.a*(disc+.057*exp(-chord*37.));
    if(ray.y<.19){
        half4 far=terrain(ray,4700,2),mid=terrain(ray,1760,1),near=terrain(ray,620,0);
        light=lerp(light,far.rgb,far.a);light=lerp(light,mid.rgb,mid.a);light=lerp(light,near.rgb,near.a);
    }
    return half4(light,1);
 }
 ENDHLSL
 }
 }Fallback Off
}
