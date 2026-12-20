Shader "VanTu/MP1/Daylit lotus water" {
 Properties {
 _Waves("Surface slopes",2D)="gray"{}
 _Bed("Bed and stems",2D)="gray"{}
 _Horizon("MP1 in fixed daylight",2D)="gray"{}
 [HideInInspector]_Cull("Cull",Float)=2
 [HideInInspector]_ZWrite("Depth write",Float)=1
 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque"}
 Pass { Name "Pond daylight" Tags {"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_Waves);SAMPLER(sampler_Waves);
 TEXTURE2D(_Bed);SAMPLER(sampler_Bed);
 TEXTURE2D(_Horizon);SAMPLER(sampler_Horizon);
 float _VT_PondReviewClock,_VT_PondReviewSeconds;
 struct A{float4 p:POSITION;};struct V{float4 clip:SV_POSITION;float3 p:TEXCOORD0;};
 V vert(A a){V o;o.p=TransformObjectToWorld(a.p.xyz);o.clip=TransformWorldToHClip(o.p);return o;}
 half3 sky(float3 target,float2 at,int index,float lod){
    float3 d=normalize(target-float3(at.x,.065,at.y));
    float2 uv=float2(atan2(d.x,d.z)/(2*PI)+.5,(200.*index+12.+176.*saturate(asin(saturate(d.y))/1.53589))/1024.);
    return SAMPLE_TEXTURE2D_LOD(_Horizon,sampler_Horizon,uv,lod).rgb;
 }
 half4 frag(V i):SV_Target {
    float2 c=float2(-60,-79),radius=float2(16,21),p=i.p.xz;
    float2 s=(p-c)/radius;float rho=length(s);
    float tm=lerp(_Time.y,_VT_PondReviewSeconds,_VT_PondReviewClock);
    float4 bed=SAMPLE_TEXTURE2D(_Bed,sampler_Bed,s*.5+.5);
    float2 w1=SAMPLE_TEXTURE2D(_Waves,sampler_Waves,p/4.7+tm*float2(.010,-.024)).rg-.5;
    float2 w2=SAMPLE_TEXTURE2D(_Waves,sampler_Waves,float2(p.y+.25*p.x,-p.x)/2.35+tm*float2(-.016,.009)).rg-.5;
    float2 slopes=w1*.085+float2(-w2.y,w2.x)*.038+(bed.ba-.5)*.12;
    float3 n=normalize(float3(-slopes.x,1.,-slopes.y)),v=GetWorldSpaceNormalizeViewDir(i.p),re=reflect(-v,n);
    Light main=GetMainLight(TransformWorldToShadowCoord(i.p));
    float2 u=re.xz/radius;float b=dot(s,u),a=max(dot(u,u),.000001);
    float shore=max(0,(-b+sqrt(max(0,b*b+a*(1-dot(s,s)))))/a);
    float wallH=i.p.y+re.y*shore;float wall=1.-smoothstep(.49,.63,wallH);
    float distant=max(36.,80.-dot(p-c,re.xz));float3 target=i.p+re*distant;
    float2 ab=abs(s);int id=ab.x>ab.y?(s.x>0?1:2):(s.y>0?4:3);
    float2 dir=id==1?float2(12,0):id==2?float2(-12,0):id==3?float2(0,-16):float2(0,16);
    float rough=.65+saturate(distance(i.p,_WorldSpaceCameraPos)/75)*1.3;
    half3 refl=lerp(sky(target,c,0,rough),sky(target,c+dir,id,rough),smoothstep(.13,.89,max(ab.x,ab.y)));
    half3 nearbank=lerp(half3(.065,.077,.061),half3(.23,.23,.196),saturate(wallH/.60))*(.80+.20*bed.g);
    refl=lerp(refl,nearbank,wall);
    float shallow=smoothstep(.73,1.,rho);half3 body=lerp(half3(.023,.078,.067),half3(.111,.131,.083),shallow)*(.74+.44*bed.g);
    float fr=.021+.96*pow(1-saturate(dot(n,v)),5);
    float sparkle=.27*pow(saturate(dot(n,normalize(v+main.direction))),160);
    half sun=main.shadowAttenuation;body*=lerp(.62,1.,sun)*(1-.39*bed.r);
    return half4(lerp(body,refl,fr)+main.color*(sparkle*sun),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }Fallback "Universal Render Pipeline/Lit"
}
