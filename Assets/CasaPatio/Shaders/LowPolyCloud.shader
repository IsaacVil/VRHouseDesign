// Minecraft-style clouds: flat slabs shaded per face (top brightest, bottom darkest, sides in between), slightly
// translucent and fading out with distance. HouseEnvironment sets the global tint so clouds follow the time of day.
Shader "CasaPatio/LowPolyCloud" {
 Properties { _Color("Color",Color)=(1,1,1,1) _Alpha("Opacity",Range(0,1))=.82 _FadeStart("Fade start",Float)=150 _FadeEnd("Fade end",Float)=230 }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent"} Pass { Tags {"LightMode"="SRPDefaultUnlit"} Cull Back ZWrite On Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;float3 normalOS:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 positionCS:SV_POSITION;half4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
 half4 _Color;half _Alpha;float _FadeStart,_FadeEnd;half4 _CloudLit,_CloudShade;
 V vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);float3 world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(world);
  float3 n=TransformObjectToWorldNormal(a.normalOS);
  // Minecraft face shading: top 1.0, sides 0.9 / 0.8, bottom 0.7.
  half shade=n.y>.5h?1:n.y<-.5h?.7h:abs(n.x)>.5h?.9h:.8h;
  half3 c=lerp(_CloudShade.rgb,_CloudLit.rgb,saturate((shade-.7h)/.3h))*_Color.rgb;
  float dist=length((world-_WorldSpaceCameraPos).xz);
  o.color=half4(c,_Alpha*(1-saturate((dist-_FadeStart)/(_FadeEnd-_FadeStart))));return o;}
 half4 frag(V i):SV_Target {UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return i.color;}
 ENDHLSL
 } }
}
