Shader "VanTu/Lab/Static diffuse from hall"{
 Properties{ [MainColor]_BaseColor("Clay",Color)=(.66,.60,.49,1) _Smoothness("Smoothness",Range(0,1))=.13 _UseField("Use measured diffuse",Float)=1 _MaskKnownRoof("Fixed roof blocks survey sun",Float)=1 }
 SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass { Name "Hall daylight" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
 #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/Debugging3D.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;half _Smoothness;half _UseField;half _MaskKnownRoof;
 CBUFFER_END
 // In this fixed receiver position the surveyed roof intercepts every sampled sun ray.
 Light RoofMainLight(){return GetMainLight();}
 Light RoofMainLight(InputData data,half4 mask,AmbientOcclusionFactor ao){Light l=GetMainLight(data,mask,ao);
 half sameSun=step(.9999,dot(l.direction,half3(-.461373,.697827,-.547880)));
 l.color*=1-_UseField*_MaskKnownRoof*sameSun;return l;}
 #define GetMainLight RoofMainLight
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #undef GetMainLight
 struct Input{float4 positionOS:POSITION;float3 normalOS:NORMAL;float4 diffuse:COLOR;};
 struct Vary{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half3 diffuse:TEXCOORD2;half3 vertexLight:TEXCOORD3;half fog:TEXCOORD4;};
 Vary Vert(Input v){Vary o;o.world=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(v.normalOS);o.diffuse=v.diffuse.rgb;o.vertexLight=VertexLighting(o.world,o.normal);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 half4 Frag(Vary v):SV_Target{InputData d=(InputData)0;d.positionWS=v.world;d.normalWS=NormalizeNormalPerPixel(v.normal);d.viewDirectionWS=GetWorldSpaceNormalizeViewDir(v.world);d.shadowCoord=TransformWorldToShadowCoord(v.world);d.fogCoord=v.fog;d.vertexLighting=v.vertexLight;d.bakedGI=lerp(SampleSH(d.normalWS),v.diffuse,_UseField);d.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(v.positionCS);d.shadowMask=half4(1,1,1,1);
 SurfaceData s=(SurfaceData)0;s.albedo=_BaseColor.rgb;s.smoothness=_Smoothness;s.normalTS=half3(0,0,1);s.occlusion=1;s.alpha=1;half4 c=UniversalFragmentPBR(d,s);c.rgb=MixFog(c.rgb,v.fog);return c;}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 } FallBack Off
}



