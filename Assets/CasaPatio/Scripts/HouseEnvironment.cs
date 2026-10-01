using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace CasaPatio {
 // Interior lights of one storey; only the storey the visitor is on keeps its lights enabled.
 [Serializable] public class LightZone { public Transform house; public int level; public Light[] lights; }
 // One room's surfaces and the switches that light it. Its ambient light rises with those switches, so a lit room at
 // night looks as bright as in daytime while the outside stays dark.
 [Serializable] public class AmbientRoom { public Transform house; public int level; public LightCircuit[] circuits; public Renderer[] renderers; [NonSerialized] public float lastLevel=-1,lastBase=-1; }
 public class HouseEnvironment : MonoBehaviour {
  public static HouseEnvironment Instance {get;private set;}
  public HousePlayer player;public Light sun,moon;public AudioSource music,rainAudio;public AudioClip[] musicClips;public AudioLowPassFilter rainFilter;
  public ParticleSystem[] rain;public GameObject menu;public TextMesh status,tourText; public Transform[] tourStops;
  public string[] tourDescriptions;public Material sky;public Light[] gardenLights;public Material[] outdoorGlow;public Color outdoorGlowColor=new Color(1,.74f,.45f);
  public Transform clouds;public Material starMaterial;public LightZone[] zones;
  public AmbientRoom[] interiorRooms;public Color interiorDay=new Color(.60f,.61f,.60f);
  public Vector3 home;public float homeYaw;
  // Drone tour: a slow elliptical orbit around both houses and the shared garden.
  public Vector2 droneRadius=new Vector2(30,44);public float droneHeight=17,droneLap=90;
  bool drone,musicHold;float droneAngle;Vector3 droneReturn;float droneReturnYaw;
  public bool DroneActive=>drone;
  // Each phase starts at these hours and lasts as long as its song; when the song ends the next phase begins.
  static readonly float[] PhaseStart={5.5f,9f,17f,19.5f};
  static readonly string[] PhaseNames={"Amanecer","Día","Anochecer","Noche"};
  int phase=1,tour=-1;float phaseElapsed;bool raining,musicOn=true,covered;float notifyUntil,rainLevel,nextCoverCheck,nextZoneCheck;string notice="";
  float[] gardenBase;Transform zoneHouse;int zoneLevel=-1;MaterialPropertyBlock ambientBlock;readonly SphericalHarmonicsL2[] ambientSH=new SphericalHarmonicsL2[1];Transform[] cloudItems;float[] cloudSpeed;
  // Clouds travel with the wind and wrap around the site; rain makes them faster.
  public Vector3 wind=new Vector3(1,0,.35f);public float windSpeed=4.5f;
  public float Hour {get;private set;}
  public int Phase=>phase;
  public bool Raining=>raining;
  void Awake(){Instance=this;gardenBase=gardenLights.Select(l=>l?l.intensity:0).ToArray();ambientBlock=new MaterialPropertyBlock();
   if(interiorRooms!=null)foreach(var room in interiorRooms)foreach(var r in room.renderers)if(r)r.lightProbeUsage=LightProbeUsage.CustomProvided;}
  void Start(){Application.targetFrameRate=72;if(clouds){cloudItems=new Transform[clouds.childCount];cloudSpeed=new float[clouds.childCount];for(int i=0;i<cloudItems.Length;i++){cloudItems[i]=clouds.GetChild(i);cloudSpeed[i]=UnityEngine.Random.Range(.7f,1.4f);}}if(rainAudio){rainAudio.Stop();rainAudio.volume=0;}SetDay(1);UpdateZones();UpdateInteriorAmbient(true);Notify("Bienvenido a ENTRE PATIOS · Explora a tu ritmo");}
  public void Notify(string text){notice=text;notifyUntil=Time.time+6;}
  float PhaseLength=>musicClips!=null&&musicClips.Length>phase&&musicClips[phase]?musicClips[phase].length:180;
  // Menu presets jump to the start of a phase; the clock keeps running from there.
  public void SetDay(int value){
   phase=(value%4+4)%4;phaseElapsed=0;
   if(music&&musicClips.Length>phase){music.clip=musicClips[phase];music.time=0;if(musicOn)music.Play();}
   Notify("Ambiente: "+PhaseNames[phase]);UpdateClock(0);UpdateSky();
  }
  public void ToggleRain(){raining=!raining;foreach(var p in rain){if(raining)p.Play();else p.Stop();}Notify(raining?"Lluvia activada":"Cielo despejado");}
  public void ToggleMusic(){musicOn=!musicOn;if(musicOn){music.time=Mathf.Min(phaseElapsed,Mathf.Max(0,PhaseLength-1));music.Play();}else music.Pause();Notify(musicOn?"Música activada":"Música desactivada");}
  public void ToggleDrone(){
   drone=!drone;menu.SetActive(false);
   if(drone){droneReturn=player.transform.position;droneReturnYaw=player.transform.eulerAngles.y;var h=player.head.position;droneAngle=Mathf.Atan2(h.x/droneRadius.x,h.z/droneRadius.y);player.SetFlying(true);Notify("Vista dron · B / Tab abre el menú para volver");}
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
  public void HoldMusic(bool hold){musicHold=hold;if(!music)return;if(hold)music.Pause();else if(musicOn){music.time=Mathf.Min(phaseElapsed,Mathf.Max(0,PhaseLength-1));music.Play();}}
  public void ToggleMenu(){menu.SetActive(!menu.activeSelf);if(menu.activeSelf){var f=player.head.forward;f.y=0;f.Normalize();menu.transform.position=player.head.position+f*2.3f-Vector3.up*.15f;menu.transform.rotation=Quaternion.LookRotation(f);}}
  public void NextTour(){menu.SetActive(false);tour=(tour+1)%tourStops.Length;player.Teleport(tourStops[tour].position,tourStops[tour].eulerAngles.y);Notify((tour+1)+" / "+tourStops.Length+" · "+tourDescriptions[tour]);tourText.text=tourDescriptions[tour].Replace(" · ","\n");}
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
  void UpdateSky(){
   float s=SunHeight(Hour),daylight=Mathf.Clamp01((s+.1f)*4),low=Mathf.Clamp01(1-Mathf.Abs(s)*3.5f);
   float nightness=Mathf.Clamp01((.15f-s)*4);
   float azimuth=Mathf.Lerp(-110,110,Mathf.InverseLerp(6,18.75f,Hour));
   sun.transform.rotation=Quaternion.Euler(s*62,azimuth,0);
   sun.color=Color.Lerp(new Color(1,.52f,.30f),new Color(1,.96f,.88f),Mathf.Clamp01(s*2.2f));
   sun.intensity=Mathf.Clamp01(s*4)*1.35f*(raining?.6f:1);sun.shadows=sun.intensity>.05f?LightShadows.Soft:LightShadows.None;
   if(moon){moon.transform.rotation=Quaternion.Euler(42,azimuth+180,0);moon.intensity=.25f*Mathf.Clamp01((-s+.05f)*5);moon.enabled=moon.intensity>.01f;}
   var dayAmbient=Color.Lerp(new Color(.56f,.45f,.48f),new Color(.67f,.75f,.80f),Mathf.Clamp01(s*2.5f));
   var ambient=Color.Lerp(new Color(.08f,.10f,.18f),dayAmbient,daylight)*(raining?.72f:1);
   RenderSettings.ambientSkyColor=ambient;RenderSettings.ambientEquatorColor=ambient*.8f;RenderSettings.ambientGroundColor=ambient*.6f;
   RenderSettings.fogColor=Color.Lerp(ambient*1.05f,new Color(.95f,.66f,.50f),low*daylight*.45f);
   if(sky){sky.SetFloat("_Exposure",Mathf.Lerp(.16f,1.1f,daylight)*(raining?.75f:1));sky.SetFloat("_AtmosphereThickness",Mathf.Lerp(.95f,1.45f,low));sky.SetColor("_GroundColor",RenderSettings.fogColor);}
   for(int i=0;i<gardenLights.Length;i++)if(gardenLights[i]){gardenLights[i].intensity=gardenBase[i]*nightness;gardenLights[i].enabled=nightness>.01f;}
   if(outdoorGlow!=null)foreach(var m in outdoorGlow)if(m)m.SetColor("_EmissionColor",outdoorGlowColor*(2.4f*nightness));
   var cloudLit=Color.Lerp(new Color(.16f,.18f,.27f),Color.Lerp(new Color(1,.70f,.58f),new Color(1,1,1),Mathf.Clamp01(s*2.5f)),daylight)*(raining?.62f:1);
   Shader.SetGlobalColor("_CloudLit",cloudLit);Shader.SetGlobalColor("_CloudShade",cloudLit*.66f+ambient*.15f);
   Shader.SetGlobalVector("_CloudSunDir",s>0?-sun.transform.forward:(moon?-moon.transform.forward:Vector3.up));
   if(starMaterial){var c=starMaterial.GetColor("_BaseColor");c.a=Mathf.Clamp01((-s+.02f)*6)*(raining?.2f:1);starMaterial.SetColor("_BaseColor",c);}
  }
  // Only the storey the visitor stands on keeps its interior lights; outside, interiors rely on the fittings' glow.
  void UpdateZones(){
   if(zones==null||!player)return;
   Transform inHouse=null;int level=-1;var head=player.head.position;
   foreach(var house in zones.Select(z=>z.house).Distinct()){var l=house.InverseTransformPoint(head);if(Mathf.Abs(l.x)<6.3f&&l.z>-7.8f&&l.z<7.8f&&l.y>-.5f&&l.y<6){inHouse=house;level=l.y>2.85f?1:0;}}
   foreach(var z in zones){bool on=z.house==inHouse&&z.level==level;foreach(var l in z.lights)if(l)l.enabled=on;}
   zoneHouse=inHouse;zoneLevel=level;
  }
  // Interior ambient: outdoor ambient with the lights off, daytime ambient with the room's lights at 100 %.
  void UpdateInteriorAmbient(bool force=false){
   if(interiorRooms==null)return;
   var outdoor=RenderSettings.ambientProbe;var day=new SphericalHarmonicsL2();day.AddAmbientLight(interiorDay);
   float baseKey=outdoor[0,0]+outdoor[1,0]+outdoor[2,0];bool brighterOutside=baseKey>=day[0,0]+day[1,0]+day[2,0];
   foreach(var room in interiorRooms){
    float t=0;if(room.house==zoneHouse&&room.level==zoneLevel)foreach(var c in room.circuits)if(c)t=Mathf.Max(t,c.Output);
    if(!force&&Mathf.Abs(t-room.lastLevel)<.01f&&Mathf.Abs(baseKey-room.lastBase)<.004f)continue;
    room.lastLevel=t;room.lastBase=baseKey;
    ambientSH[0]=brighterOutside?outdoor:outdoor*(1-t)+day*t;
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
   if(cloudItems!=null){var dir=wind.normalized;float speed=windSpeed*(raining?1.8f:1);
    for(int i=0;i<cloudItems.Length;i++){var c=cloudItems[i];var p=c.position+dir*(speed*cloudSpeed[i]*Time.deltaTime);var flat=new Vector3(p.x,0,p.z);
     if(Vector3.Dot(flat,dir)>190)p-=dir*380;c.position=p;}}
   if(Time.time>nextZoneCheck){nextZoneCheck=Time.time+.3f;UpdateZones();}
   UpdateInteriorAmbient();
   int minutes=Mathf.FloorToInt(Hour*60);
   if(status)status.text=menu.activeSelf?"":Time.time<notifyUntil?notice:"ENTRE PATIOS  /  "+(minutes/60).ToString("00")+":"+(minutes%60).ToString("00")+"  "+PhaseNames[phase].ToUpper()+(raining?"  /  LLUVIA":"")+"\nB: menú   ·   Stick izq.: caminar   ·   Stick der. arriba: teletransporte";
  }
 }
}
