Shader "VanTu/Kiln/Field" {
Properties {
 [MainTexture] _BaseMap ("Kiln color",2D)="white"{}
 _KilnMap ("Firing lot and finish",2D)="gray"{}
 _BareFace ("Fired face without imprinted joints",2D)="white"{}
 [MainColor] _BaseColor ("Tint", Color)=(1,1,1,1)
 [Normal] _BumpMap ("Ceramic normal",2D)="bump"{}
 _BumpScale ("Relief", Float)=0.6
 _MetallicGlossMap ("Finish",2D)="white"{}
 _Smoothness ("Smoothness",Range(0,1))=1
 _Metallic ("Metal",Range(0,1))=0
 _ParallaxMap ("Course height",2D)="black"{}
 _Parallax ("Parallax", Range(0,.05))=.007
 _OcclusionStrength ("Occlusion",Float)=1
 _Surface ("Surface",Float)=0
}
SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
Pass { Name "Forward" Tags {"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On 
HLSLPROGRAM
#pragma target 3.0
#pragma vertex LitPassVertex
#pragma fragment ShellFragment
#define _NORMALMAP 1

#define _PARALLAXMAP 1
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
#include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
#include "Kiln.hlsl"
half4 ShellFragment(Varyings i):SV_Target{
    float2 uv=i.uv;half3 v=GetViewDirectionTangentSpace(i.tangentWS,i.normalWS,GetWorldSpaceNormalizeViewDir(i.positionWS));
    ApplyPerPixelDisplacement(v,uv);SurfaceData sd;InitializeStandardLitSurfaceData(uv,sd);
    half4 lot=KilnLot(uv);sd.albedo*=lot.rgb*2.;sd.smoothness=lot.a;sd.metallic=0;
    InputData light;InitializeInputData(i,sd.normalTS,light);InitializeBakedGIData(i,light);
    half4 c=UniversalFragmentPBR(light,sd);c.rgb=MixFog(c.rgb,light.fogCoord);return c;
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/DepthNormals"
}
Fallback Off
}