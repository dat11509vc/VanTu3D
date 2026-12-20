Shader "VanTu/Study/Court wall lime"{
 Properties{[MainTexture]_BaseMap("Limewash",2D)="white"{} [MainColor]_BaseColor("Lime",Color)=(1,1,1,1)
 [Normal]_BumpMap("Plaster grain",2D)="bump"{} _BumpScale("Grain",Float)=.75 _Metallic("Metal",Float)=0 _Smoothness("Finish",Float)=.13 _OcclusionStrength("Occlusion",Float)=1 _Surface("Surface",Float)=0}
 SubShader{Tags{"RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Pass {Name "Filtered coping shadow" Tags{"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex LitPassVertex
 #pragma fragment LitPassFragment
 #define _NORMALMAP 1

 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/BRDF.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Debug/Debugging3D.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/GlobalIllumination.hlsl"
 Light CourtSun(){return GetMainLight();}
 Light CourtSun(InputData data,half4 mask,AmbientOcclusionFactor ao){
     Light sun=GetMainLight(data,mask,ao);
     #if defined(MAIN_LIGHT_CALCULATE_SHADOWS) && !defined(_MAIN_LIGHT_SHADOWS_SCREEN)
     if(abs(data.normalWS.z)>.8 && distance(_WorldSpaceCameraPos,data.positionWS)<14.){
         float3 p=data.positionWS;half value=sun.shadowAttenuation*.25;
         [unroll] for(int a=-1;a<=1;a++)[unroll] for(int b=-1;b<=1;b++){
             if(a==0 && b==0)continue;
             float3 pos=p+float3(a*.045,b*.04,0);half w=(a==0 || b==0)?.125:.0625;
             value+=w*MainLightShadow(TransformWorldToShadowCoord(pos),pos,mask,_MainLightOcclusionProbes);
         }
         sun.shadowAttenuation=lerp(sun.shadowAttenuation,value,1.-smoothstep(9.,14.,distance(_WorldSpaceCameraPos,p)));
     }
     #endif
     return sun;
 }
 #define GetMainLight CourtSun
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 #undef GetMainLight
 #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Universal Render Pipeline/Lit/DepthNormals"
 }Fallback Off
}

