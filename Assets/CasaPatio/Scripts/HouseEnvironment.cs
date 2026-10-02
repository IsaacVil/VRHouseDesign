using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace CasaPatio {
 // Interior light group; its switches stay authoritative when the visitor leaves.
 [Serializable] public class LightZone { public Transform house; public int level; public Light[] lights; }
 // One room's surfaces and the switches that light it. Its ambient light rises with those switches, so a lit room at
 // night looks as bright as in daytime while the outside stays dark.
 [Serializable] public class AmbientRoom { public Transform house; public int level; public LightCircuit[] circuits; public Renderer[] renderers; public float share=1; [NonSerialized] public float lastLevel=-1,lastBase=-1; }
 public class HouseEnvironment : MonoBehaviour {
  public static HouseEnvironment Instance {get;private set;}
  public HousePlayer player;public Light sun,moon;public AudioSource music,rainAudio;public AudioClip[] musicClips;public AudioLowPassFilter rainFilter;
  public ParticleSystem[] rain;public GameObject menu;public TextMesh status,tourText; public Transform[] tourStops;
  public string[] tourDescriptions;public Material sky;public Light[] gardenLights;public Material[] outdoorGlow;public Color outdoorGlowColor=new Color(1,.74f,.45f);
  public Transform clouds;public Material starMaterial;public LightZone[] zones;
  public AmbientRoom[] interiorRooms;public Color interiorDay=new Color(.60f,.61f,.60f);
  // Daylight reaching a room through its windows, as a fraction of the outdoor ambient: switches always matter.
  [Range(0,1)] public float indoorDaylight=.55f;
  public SteveDance dancer;
  public Vector3 home;public float homeYaw;
  // Drone tour: a slow elliptical orbit around both houses and the shared garden.
  public Vector2 droneRadius=new Vector2(30,44);public float droneHeight=17,droneLap=90;
  public ParticleSystem auraConfetti;public bool AuraActive {get;private set;}
  public void SetAura(bool on){AuraActive=on;HoldMusic(on);if(dancer){if(on)dancer.Appear(player.head);else dancer.Vanish();}if(auraConfetti){auraConfetti.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);if(on){auraConfetti.transform.position=player.head.position+Vector3.up*.8f+player.head.forward*.6f;auraConfetti.Play();}}UpdateSky();}
  bool drone,musicHold;float droneAngle;Vector3 droneReturn;float droneReturnYaw;
  public bool DroneActive=>drone;
  // Each phase starts at these hours and lasts as long as its song; when the song ends the next phase begins.
  static readonly float[] PhaseStart={5.5f,9f,17f,19.5f};
  static readonly string[] PhaseNames={"Amanecer","Día","Anochecer","Noche"};
  int phase=1,tour=-1;float phaseElapsed;bool raining,musicOn=true,covered;float notifyUntil,rainLevel,nextCoverCheck,nextZoneCheck;string notice="";
  float[] gardenBase;MaterialPropertyBlock ambientBlock;readonly SphericalHarmonicsL2[] ambientSH=new SphericalHarmonicsL2[1];Transform[] cloudItems;
  // Minecraft-style cloud layer: tiles of one periodic field that drift together with the wind and wrap around the site.
  public Vector3 wind=new Vector3(1,0,.25f);public float windSpeed=3.2f;public float cloudField=480;
  public float Hour {get;private set;}
  public int Phase=>phase;
  public bool Raining=>raining;
  void Awake(){Instance=this;gardenBase=gardenLights.Select(l=>l?l.intensity:0).ToArray();ambientBlock=new MaterialPropertyBlock();
   if(interiorRooms!=null)foreach(var room in interiorRooms)foreach(var r in room.renderers)if(r)r.lightProbeUsage=LightProbeUsage.CustomProvided;}
  void Start(){Application.targetFrameRate=72;if(clouds){cloudItems=new Transform[clouds.childCount];for(int i=0;i<cloudItems.Length;i++)cloudItems[i]=clouds.GetChild(i);}if(rainAudio){rainAudio.Stop();rainAudio.volume=0;}SetDay(1);UpdateZones();UpdateInteriorAmbient(true);Notify("Bienvenido a ENTRE PATIOS · Explora a tu ritmo");}
  public void Notify(string text){notice=text;notifyUntil=Time.time+6;}
  float PhaseLength=>musicClips!=null&&musicClips.Length>phase&&musicClips[phase]?musicClips[phase].length:180;
  // Menu presets jump to the start of a phase; the clock keeps running from there.
  public void SetDay(int value){
   phase=(value%4+4)%4;phaseElapsed=0;
   if(music&&musicClips.Length>phase){music.clip=musicClips[phase];music.time=0;if(musicOn&&!musicHold)music.Play();}
   Notify("Ambiente: "+PhaseNames[phase]);UpdateClock(0);UpdateSky();
  }
  public void ToggleRain(){raining=!raining;foreach(var p in rain){if(raining)p.Play();else p.Stop();}Notify(raining?"Lluvia activada":"Cielo despejado");}
  public void ToggleMusic(){musicOn=!musicOn;if(musicOn&&!musicHold){music.time=Mathf.Min(phaseElapsed,Mathf.Max(0,PhaseLength-1));music.Play();}else music.Pause();Notify(musicOn?"Música activada":"Música desactivada");}
  public void ToggleDrone(){
   drone=!drone;menu.SetActive(false);
   if(drone){droneReturn=player.transform.position;droneReturnYaw=player.transform.eulerAngles.y;var h=player.head.position;droneAngle=Mathf.Atan2(h.x/droneRadius.x,h.z/droneRadius.y);player.SetFlying(true);Notify("Vista dron · B / Esc para salir · A / Tab para menú");}
   else{player.SetFlying(false);player.Teleport(droneReturn,droneReturnYaw);Notify("Vista dron desactivada");}
  }
  void UpdateDrone(){
   droneAngle+=Mathf.PI*2/droneLap*Time.deltaTime;
   var target=new Vector3(Mathf.Sin(droneAngle)*droneRadius.x,droneHeight+Mathf.Sin(droneAngle*2)*2.5f,Mathf.Cos(droneAngle)*droneRadius.y);
   var toCentre=-target;toCentre.y=0;player.FaceYaw(Quaternion.LookRotation(toCentre).eulerAngles.y);
   player.transform.position+=target-player.head.position;
   if(menu.activeSelf){var f=player.head.forward;f.y=0;f.Normalize();menu.transform.position=player.head.position+f*2.3f-Vector3.up*.15f;menu.transform.rotation=Quaternion.LookRotation(f);}
  }
  // Pauses the background music while another track plays; the clock keeps running meanwhile.
  public void HoldMusic(bool hold){musicHold=hold;if(!music)return;if(hold)music.Pause();else if(musicOn&&!musicHold){music.time=Mathf.Min(phaseElapsed,Mathf.Max(0,PhaseLength-1));music.Play();}}
  public void ToggleMenu(){menu.SetActive(!menu.activeSelf);if(menu.activeSelf){var f=player.head.forward;f.y=0;f.Normalize();menu.transform.position=player.head.position+f*2.3f-Vector3.up*.15f;menu.transform.rotation=Quaternion.LookRotation(f);}}
  public void NextTour(){menu.SetActive(false);tour=(tour+1)%tourStops.Length;Notify((tour+1)+" / "+tourStops.Length+" · "+tourDescriptions[tour]);tourText.text=tourDescriptions[tour].Replace(" · ","\n");}
  void UpdateClock(float dt){
   if(musicOn&&!musicHold&&music&&music.clip){
    if(music.isPlaying)phaseElapsed=music.time;
    else if(phaseElapsed>PhaseLength-1.5f){SetDay(phase+1);return;}
    else{music.time=phaseElapsed;music.Play();}
   }else phaseElapsed+=dt;
   if(phaseElapsed>=PhaseLength-.05f){SetDay(phase+1);return;}
   float start=PhaseStart[phase],end=PhaseStart[(phase+1)%4];if(end<start)end+=24;
   Hour=Mathf.Repeat(Mathf.Lerp(start,end,Mathf.Clamp01(phaseElapsed/PhaseLength)),24);
  }
  // Sun height: 0 at sunrise (6:00) and sunset (18:45), 1 at midday, negative at night.
  static float SunHeight(float h)=>Mathf.Sin(Mathf.PI*(h-6f)/12.75f);
  // Sky palette keyed by sun height (-1..1): zenith, horizon, horizon glow towards the sun, and how strong that glow is.
  struct SkyKey{public float s;public Color top,horizon,glow,belt;public float strength;public SkyKey(float s,Color top,Color horizon,Color glow,Color belt,float strength){this.s=s;this.top=top;this.horizon=horizon;this.glow=glow;this.belt=belt;this.strength=strength;}}
  static readonly SkyKey[] Dawn={
   new SkyKey(-1f,new Color(.006f,.010f,.035f),new Color(.03f,.045f,.10f),new Color(.05f,.06f,.12f),new Color(.05f,.05f,.10f),0),
   new SkyKey(-.18f,new Color(.02f,.035f,.10f),new Color(.10f,.09f,.20f),new Color(.36f,.18f,.30f),new Color(.17f,.11f,.23f),.42f),
   new SkyKey(-.04f,new Color(.10f,.13f,.32f),new Color(.78f,.42f,.42f),new Color(1f,.48f,.26f),new Color(.62f,.40f,.58f),1.25f),
   new SkyKey(.07f,new Color(.22f,.34f,.62f),new Color(1f,.72f,.52f),new Color(1f,.62f,.30f),new Color(.80f,.62f,.70f),1.1f),
   new SkyKey(.25f,new Color(.20f,.44f,.80f),new Color(.80f,.86f,.92f),new Color(1f,.86f,.62f),new Color(.80f,.80f,.86f),.35f),
   new SkyKey(1f,new Color(.11f,.36f,.80f),new Color(.64f,.80f,.95f),new Color(.95f,.95f,.90f),new Color(.70f,.80f,.92f),.08f)};
  // Sunsets run warmer and redder than sunrises.
  static readonly SkyKey[] Dusk={
   new SkyKey(-1f,new Color(.006f,.010f,.035f),new Color(.03f,.045f,.10f),new Color(.05f,.06f,.12f),new Color(.05f,.05f,.10f),0),
   new SkyKey(-.18f,new Color(.02f,.03f,.09f),new Color(.10f,.08f,.19f),new Color(.40f,.15f,.24f),new Color(.18f,.10f,.22f),.42f),
   new SkyKey(-.04f,new Color(.13f,.11f,.32f),new Color(.92f,.40f,.32f),new Color(1f,.38f,.16f),new Color(.70f,.38f,.55f),1.35f),
   new SkyKey(.07f,new Color(.24f,.30f,.58f),new Color(1f,.62f,.38f),new Color(1f,.52f,.22f),new Color(.86f,.58f,.66f),1.2f),
   new SkyKey(.25f,new Color(.20f,.42f,.78f),new Color(.86f,.84f,.85f),new Color(1f,.78f,.52f),new Color(.82f,.78f,.84f),.4f),
   new SkyKey(1f,new Color(.11f,.36f,.80f),new Color(.64f,.80f,.95f),new Color(.95f,.95f,.90f),new Color(.70f,.80f,.92f),.08f)};
  static SkyKey Sample(SkyKey[] keys,float s){
   if(s<=keys[0].s)return keys[0];
   for(int i=1;i<keys.Length;i++)if(s<=keys[i].s){var a=keys[i-1];var b=keys[i];float t=Mathf.SmoothStep(0,1,(s-a.s)/(b.s-a.s));
    return new SkyKey(s,Color.Lerp(a.top,b.top,t),Color.Lerp(a.horizon,b.horizon,t),Color.Lerp(a.glow,b.glow,t),Color.Lerp(a.belt,b.belt,t),Mathf.Lerp(a.strength,b.strength,t));}
   return keys[keys.Length-1];
  }
  // Aura farming: a violet sunrise frozen on the horizon in front of the visitor.
  static readonly SkyKey Aura=new SkyKey(0,new Color(.20f,.05f,.42f),new Color(1f,.48f,.74f),new Color(1f,.60f,.36f),new Color(.66f,.36f,.86f),1.45f);
  // Sun direction for an angle along its daily arc: 0 = rising in the east, π/2 = highest, π = setting in the west.
  static Vector3 SunPosition(float angle){var arc=(Vector3.up*Mathf.Cos(10*Mathf.Deg2Rad)+Vector3.back*Mathf.Sin(10*Mathf.Deg2Rad));return (Vector3.right*Mathf.Cos(angle)+arc*Mathf.Sin(angle)).normalized;}
  void UpdateSky(){
   float s=SunHeight(Hour),daylight=Mathf.Clamp01((s+.1f)*4);
   float nightness=Mathf.Clamp01((.15f-s)*4);
   // Fixed sun path: rises due east (+X), crosses high over the site (Costa Rica, ~10° N, so it leans slightly south)
   // and sets due west; the moon runs the opposite way.
   var sunPosition=SunPosition(Mathf.PI*(Hour-6f)/12.75f);
   sun.transform.rotation=Quaternion.LookRotation(-sunPosition);
   sun.color=Color.Lerp(new Color(1,.52f,.30f),new Color(1,.96f,.88f),Mathf.Clamp01(s*2.2f));
   sun.intensity=Mathf.Clamp01(s*4)*1.35f*(raining?.6f:1);sun.shadows=sun.intensity>.05f?LightShadows.Soft:LightShadows.None;
   if(moon){moon.transform.rotation=Quaternion.LookRotation(sunPosition.y<0?sunPosition:-SunPosition(Mathf.PI*.35f));moon.intensity=.25f*Mathf.Clamp01((-s+.05f)*5);moon.enabled=moon.intensity>.01f;}
   var key=Sample(Hour>12?Dusk:Dawn,s);var sunDirection=-sun.transform.forward;var sunColor=sun.color;
   if(AuraActive){
    // A violet sunrise held just above the eastern horizon, wherever the visitor looks.
    key=Aura;nightness=.35f;sunDirection=SunPosition(.07f);sunColor=new Color(1,.70f,.55f);
    sun.color=new Color(1,.62f,.72f);sun.intensity=.9f;sun.transform.rotation=Quaternion.LookRotation(-SunPosition(.42f));
   }
   if(raining){float r=.62f;key.top=Color.Lerp(key.top,new Color(.25f,.29f,.34f)*Mathf.Max(daylight,.15f),r);key.horizon=Color.Lerp(key.horizon,new Color(.45f,.49f,.53f)*Mathf.Max(daylight,.15f),r);key.strength*=.35f;}
   var ambient=Color.Lerp(key.top,key.horizon,.55f)*Mathf.Lerp(.9f,1.05f,daylight);
   if(!AuraActive)ambient=Color.Lerp(ambient,new Color(.67f,.75f,.80f),Mathf.Clamp01(s*2.5f)*.6f)*(raining?.8f:1);
   RenderSettings.ambientSkyColor=ambient;RenderSettings.ambientEquatorColor=Color.Lerp(ambient,key.horizon,.4f)*.85f;RenderSettings.ambientGroundColor=ambient*.55f;
   RenderSettings.fogColor=Color.Lerp(key.horizon,key.top,.15f);
   if(sky){
    sky.SetColor("_TopColor",key.top);sky.SetColor("_HorizonColor",key.horizon);sky.SetColor("_GlowColor",key.glow);sky.SetColor("_BeltColor",key.belt);sky.SetFloat("_Glow",key.strength);
    sky.SetColor("_GroundColor",RenderSettings.fogColor);sky.SetColor("_SunColor",sunColor);sky.SetVector("_SunDirection",sunDirection);
    sky.SetVector("_MoonDirection",moon?-moon.transform.forward:Vector3.up);sky.SetFloat("_Night",nightness);
   }
   for(int i=0;i<gardenLights.Length;i++)if(gardenLights[i]){gardenLights[i].intensity=gardenBase[i]*nightness;gardenLights[i].enabled=nightness>.01f;}
   if(outdoorGlow!=null)foreach(var m in outdoorGlow)if(m)m.SetColor("_EmissionColor",outdoorGlowColor*(2.4f*nightness));
   // Clouds: lit tops take the sun's colour at dawn and dusk, undersides pick up the sky.
   var cloudLit=Color.Lerp(new Color(.20f,.22f,.33f),Color.Lerp(Color.Lerp(key.glow,Color.white,.45f),Color.white,Mathf.Clamp01(s*3)),daylight);
   if(AuraActive)cloudLit=new Color(1f,.78f,.92f);if(raining)cloudLit*=.72f;
   Shader.SetGlobalColor("_CloudLit",cloudLit);Shader.SetGlobalColor("_CloudShade",Color.Lerp(cloudLit*.62f,key.top,.25f));
   if(starMaterial){var c=starMaterial.GetColor("_BaseColor");c.a=0;starMaterial.SetColor("_BaseColor",c);}
  }
  // Switches own light state, independent of the visitor. Only costly shadow maps use a proximity budget.
  void UpdateZones(){
   if(zones==null||!player)return;
   var lights=zones.SelectMany(z=>z.lights).Where(l=>l).Distinct().ToArray();
   var shadowed=lights.Where(l=>l.type==LightType.Spot&&l.intensity>.01f).OrderBy(l=>(l.transform.position-player.head.position).sqrMagnitude).Take(2).ToArray();
   foreach(var l in lights){l.enabled=true;if(l.type==LightType.Spot)l.shadows=shadowed.Contains(l)?LightShadows.Soft:LightShadows.None;}
  }
  // Interior ambient: daylight through the windows with the lights off, full daytime brightness with them at 100 %.
  void UpdateInteriorAmbient(bool force=false){
   if(interiorRooms==null)return;
   var outdoor=RenderSettings.ambientProbe*indoorDaylight;var day=new SphericalHarmonicsL2();day.AddAmbientLight(interiorDay);
   float baseKey=outdoor[0,0]+outdoor[1,0]+outdoor[2,0];
   foreach(var room in interiorRooms){
    // A room lit by several switches (the open plan) takes their average: each one counts, none overrides the others.
    float t=0;int n=0;foreach(var c in room.circuits)if(c){t+=c.Output;n++;}t=n>0?t/n:0;
    if(!force&&Mathf.Abs(t-room.lastLevel)<.01f&&Mathf.Abs(baseKey-room.lastBase)<.004f)continue;
    room.lastLevel=t;room.lastBase=baseKey;
    ambientSH[0]=outdoor*(1-t*room.share)+day*(t*room.share);
    ambientBlock.Clear();ambientBlock.CopySHCoefficientArraysFrom(ambientSH);
    foreach(var r in room.renderers)if(r)r.SetPropertyBlock(ambientBlock);
   }
  }
  // Rain fades in and out, and sounds muffled when the visitor is under a roof.
  void UpdateRain(){
   if(!rainAudio)return;
   rainLevel=Mathf.MoveTowards(rainLevel,raining?1:0,Time.deltaTime*.6f);
   if(rainLevel>0&&!rainAudio.isPlaying)rainAudio.Play();
   if(rainLevel<=0&&rainAudio.isPlaying)rainAudio.Stop();
   if(player&&Time.time>nextCoverCheck){nextCoverCheck=Time.time+.4f;covered=Physics.Raycast(player.head.position,Vector3.up,15,~((1<<2)|(1<<9)),QueryTriggerInteraction.Ignore);}
   rainAudio.volume=rainLevel*(covered?.18f:.30f);
   if(rainFilter)rainFilter.cutoffFrequency=Mathf.Lerp(rainFilter.cutoffFrequency,covered?1400:22000,Time.deltaTime*3);
  }
  void Update(){
   UpdateClock(Time.deltaTime);UpdateSky();UpdateRain();if(drone)UpdateDrone();
   if(cloudItems!=null){var step=wind.normalized*(windSpeed*(raining?1.8f:1)*Time.deltaTime);float half=cloudField/2;
    foreach(var c in cloudItems){var p=c.position+step;var centre=c.GetComponent<Renderer>().bounds.center;
     if(centre.x>half)p.x-=cloudField;else if(centre.x<-half)p.x+=cloudField;if(centre.z>half)p.z-=cloudField;else if(centre.z<-half)p.z+=cloudField;c.position=p;}}
   if(Time.time>nextZoneCheck){nextZoneCheck=Time.time+.3f;UpdateZones();}
   UpdateInteriorAmbient();
   int minutes=Mathf.FloorToInt(Hour*60);
   if(status)status.text=menu.activeSelf?"":Time.time<notifyUntil?notice:"ENTRE PATIOS  /  "+(minutes/60).ToString("00")+":"+(minutes%60).ToString("00")+"  "+PhaseNames[phase].ToUpper()+(raining?"  /  LLUVIA":"")+"\nA: menú   ·   Camina físicamente   ·   B: salir del dron";
  }
 }
}
