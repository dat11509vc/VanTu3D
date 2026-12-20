Shader "Hidden/VTQA/Court flights" {
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
 Pass { Tags{"LightMode"="UniversalForwardOnly"} Cull Back
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct Vary {float4 pos:SV_POSITION;float y:TEXCOORD0;};
 Vary Vert(float4 p:POSITION){Vary o;float3 world=TransformObjectToWorld(p.xyz);o.pos=TransformWorldToHClip(world);o.y=world.y;return o;}
 half4 Frag(Vary p):SV_Target {return p.y<=1.201 ? half4(1,0,1,1) : p.y<=2.401 ? half4(0,1,1,1) : half4(1,1,0,1);}
 ENDHLSL
 } }
}
