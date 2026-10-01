// Flat-shaded low-poly clouds. HouseEnvironment sets the global tint so clouds follow the time of day.
// Unlit and fog-free so distant clouds keep their colour against the sky.
Shader "CasaPatio/LowPolyCloud" {
 Properties { _Color("Color",Color)=(1,1,1,1) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" "RenderType"="Opaque"} Pass { Tags {"LightMode"="SRPDefaultUnlit"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;half3 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
 half4 _Color;half4 _CloudLit,_CloudShade;float4 _CloudSunDir;
 V vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.positionCS=TransformObjectToHClip(a.positionOS.xyz);
  float3 n=TransformObjectToWorldNormal(a.normalOS);half lit=saturate(dot(n,normalize(_CloudSunDir.xyz))*.6h+.45h+n.y*.15h);
  o.color=lerp(_CloudShade.rgb,_CloudLit.rgb,lit)*_Color.rgb;return o;}
 half4 frag(V i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return half4(i.color,1);}
 ENDHLSL
 } }
}
