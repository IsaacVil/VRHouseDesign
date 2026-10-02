// Sky dome. HouseEnvironment drives the palette from the time of day: a zenith-to-horizon gradient, a warm glow that
// spreads along the horizon on the sun's side at dawn and dusk, the pink "Belt of Venus" opposite the sun, a sun halo
// and disc, the moon and stars. Clouds are separate Minecraft-style meshes (CasaPatio/LowPolyCloud).
Shader "CasaPatio/Atmosphere" {
 Properties {
  _TopColor("Zenith",Color)=(.17,.43,.76,1) _HorizonColor("Horizon",Color)=(.67,.81,.91,1) _GroundColor("Below horizon",Color)=(.35,.40,.42,1)
  _GlowColor("Horizon glow towards the sun",Color)=(1,.55,.3,1) _Glow("Glow strength",Range(0,2))=0
  _BeltColor("Anti-sun band",Color)=(.85,.55,.65,1) _SunColor("Sun",Color)=(1,.95,.8,1)
  _SunDirection("Sun direction",Vector)=(.3,.8,.2,0) _MoonDirection("Moon direction",Vector)=(-.3,.6,-.2,0)
  _Night("Night",Range(0,1))=0
 }
 SubShader { Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"} Cull Off ZWrite Off
 Pass { HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 p:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 p:SV_POSITION;float3 dir:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
 half4 _TopColor,_HorizonColor,_GroundColor,_GlowColor,_BeltColor,_SunColor;float4 _SunDirection,_MoonDirection;half _Night,_Glow;
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 V vert(A a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.p=TransformObjectToHClip(a.p.xyz);o.dir=a.p.xyz;return o;}
 half4 frag(V i):SV_Target {
  UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
  float3 d=normalize(i.dir);float h=d.y;float up=saturate(h);
  float3 sunDir=normalize(_SunDirection.xyz);float mu=dot(d,sunDir);
  // Base gradient: a soft horizon band that widens near the ground, the zenith colour higher up.
  half3 color=lerp(_HorizonColor.rgb,_TopColor.rgb,pow(up,.42));
  // Glow along the horizon, strongest towards the sun's azimuth and fading with height.
  float2 flatD=normalize(d.xz+1e-5);float2 flatSun=normalize(sunDir.xz+1e-5);float towards=dot(flatD,flatSun)*.5+.5;
  float band=exp(-max(h-.02,0)*5.5)*(.35+.65*pow(towards,3));
  color=lerp(color,_GlowColor.rgb,saturate(band*_Glow*.9));
  // Belt of Venus: a pink band just above the horizon opposite the sun.
  color=lerp(color,_BeltColor.rgb,saturate(exp(-abs(h-.09)*16)*pow(1-towards,2.5)*_Glow*.55));
  // Sun: broad scattering halo, tight corona and disc (only above the horizon).
  float sunUp=smoothstep(-.06,.02,sunDir.y);
  color+=_SunColor.rgb*(pow(saturate(mu),6)*.10+pow(saturate(mu),60)*.30+pow(saturate(mu),900)*.9)*sunUp*(1-_Night*.9);
  color=lerp(color,_SunColor.rgb*1.6+.25,smoothstep(.99955,.9997,mu)*sunUp);
  // Below the horizon the dome fades into a ground haze that matches the fog.
  color=lerp(color,_GroundColor.rgb,smoothstep(.0,-.08,h));
  // Stars, twinkling gently, only well above the horizon.
  float2 uv=float2(atan2(d.z,d.x)*.15915494+.5,asin(clamp(d.y,-1,1))*.31830989+.5)*float2(900,450);
  float2 cell=floor(uv);float rnd=hash(cell);float2 local=frac(uv)-float2(hash(cell+3),hash(cell+9));
  float star=(1-smoothstep(.02,.11,length(local)))*step(.9962,rnd)*smoothstep(.05,.3,h)*_Night;
  color+=star*lerp(float3(.62,.75,1),float3(1,.9,.7),hash(cell+21))*(.7+.3*sin(_Time.y*(.6+rnd*1.7)+rnd*200));
  // Moon with a cool halo.
  float3 moonDir=normalize(_MoonDirection.xyz);float mm=dot(d,moonDir);
  color+=float3(.42,.52,.78)*(pow(saturate(mm),40)*.10+pow(saturate(mm),400)*.18)*_Night;
  color=lerp(color,float3(.88,.90,.97),smoothstep(.99975,.99985,mm)*_Night);
  // Tiny dithering against gradient banding on the headset display.
  color+=(hash(i.p.xy)-.5)/255;
  return half4(color,1);
 }
 ENDHLSL }
 }
}
