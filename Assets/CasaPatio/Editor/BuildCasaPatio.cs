using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Video;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEditor.Build;
using CasaPatio;

public static class BuildCasaPatio {
 const string Root="Assets/CasaPatio/";
 // The counterpart's prototype is enlarged in plan only: storey height (3 m) and stair risers stay as drawn.
 public const float S=1.7f;
 // Distance from the garden centre to each house origin; fronts face away from the shared garden.
 public const float HouseDistance=20;
 public static readonly Vector3 Home=new Vector3(3,.1f,-6.2f);public const float HomeYaw=200;
 // Finished floor above the structural slab (porcelain) and in wood-floored bedrooms.
 const float F=.008f,FW=.010f;
 // Yaw that turns an imported catalogue model so its front looks along +Z.
 const float FrontYaw=0;
 static Material plaster,wood,stone,dark,brass,water,leaf,cream,teal,terra,white,glass,glow,porcelain,quartz,tile,tileDark,aluminium,steel,frosted,carcass,blackGlass,linen,sage,deck,cloud;
 static readonly List<LightZone> zones=new();static readonly List<AmbientRoom> ambientRooms=new();static readonly List<Material> outdoorGlow=new();static readonly List<Renderer> dynamicRenderers=new();
 static HouseEnvironment env;static HousePlayer player;static List<Light> garden=new();static List<Transform> stops=new();static List<string> descriptions=new();
 static GameObject diningPendant,islandPendant;static Renderer bathMirrorLight;
 static Dictionary<string,Material> converted=new();static Font font;static Material textMaterial;static int renderTargets;
 [Serializable] public class MeshData {public string name,kind;public Vector3[] vertices;public int[] triangles;}
 [Serializable] public class MeshList {public MeshData[] meshes;}
 [Serializable] public class ModernMaterial {public string albedo,normal;public float[] color;public float metallic,smoothness;public bool transparent,emissive,pixel;}
 [Serializable] public class ModernItem {public string name,source,id,label;public float[] size;public int triangles;public ModernMaterial[] materials;}
 [Serializable] public class ModernCatalog {public ModernItem[] items;}
 static Dictionary<string,ModernItem> catalog;static readonly Dictionary<string,Material[]> modernMaterials=new();
 [MenuItem("Entre Patios/1. Generar experiencia")]
 public static void Generate(){
  Directory.CreateDirectory(Root+"Generated");Directory.CreateDirectory(Root+"Materials/Modern");
  // Render targets are recreated on every run; remove the previous ones instead of accumulating them.
  foreach(var old in Directory.GetFiles(Root+"Generated").Select(f=>f.Replace('\\','/')).Where(f=>f.EndsWith(".renderTexture")||(f.EndsWith(".mat")&&!new[]{"WorldText.mat","Sky.mat","Pointer.mat","Nube.mat","Estrellas.mat","HudText.mat"}.Any(f.EndsWith))))AssetDatabase.DeleteAsset(old);
  EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);garden.Clear();stops.Clear();descriptions.Clear();converted.Clear();modernMaterials.Clear();zones.Clear();ambientRooms.Clear();explicitRoom.Clear();outdoorGlow.Clear();dynamicRenderers.Clear();renderTargets=0;
  catalog=JsonUtility.FromJson<ModernCatalog>(File.ReadAllText(Root+"Art/Modern/manifest.json")).items.ToDictionary(i=>i.name);PrepareModernImports();
  font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  plaster=Mat("Cal cálida",new Color(.93f,.92f,.89f));wood=Mat("Roble natural",new Color(.55f,.32f,.16f));stone=Mat("Piedra caliza",new Color(.61f,.63f,.63f));dark=Mat("Grafito",new Color(.055f,.085f,.09f));brass=Mat("Latón",new Color(.72f,.5f,.21f),.6f);water=Mat("Agua turquesa",new Color(.10f,.52f,.56f),.4f);leaf=Mat("Salvia",new Color(.25f,.38f,.23f));cream=Mat("Lino",new Color(.89f,.85f,.73f));teal=Mat("Bosque",new Color(.23f,.33f,.34f));terra=Mat("Terracota",new Color(.42f,.39f,.35f));white=Mat("Cerámica",new Color(.95f,.94f,.87f));glow=Mat("Luz cálida",new Color(.95f,.93f,.88f));glow.EnableKeyword("_EMISSION");glow.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;glow.SetColor("_EmissionColor",new Color(1,.78f,.52f)*2.2f);
  porcelain=Mat("Porcelanato",new Color(.80f,.78f,.74f),0,.45f);quartz=Mat("Cuarzo",new Color(.90f,.89f,.86f),0,.55f);tile=Mat("Azulejo",new Color(.86f,.86f,.84f),0,.7f);tileDark=Mat("Piso de baño",new Color(.33f,.34f,.34f),0,.35f);aluminium=Mat("Aluminio negro",new Color(.05f,.05f,.05f),.6f,.5f);steel=Mat("Acero inoxidable",new Color(.70f,.70f,.69f),1,.62f);carcass=Mat("Mueble grafito",new Color(.12f,.12f,.13f),0,.3f);blackGlass=Mat("Vidrio negro",new Color(.02f,.02f,.025f),0,.9f);linen=Mat("Textil lino",new Color(.82f,.80f,.74f),0,.1f);sage=Mat("Frente salvia",new Color(.47f,.55f,.49f),0,.3f);deck=Mat("Deck",new Color(.45f,.33f,.22f),0,.2f);
  cloud=new Material(Shader.Find("CasaPatio/LowPolyCloud"));AssetDatabase.CreateAsset(cloud,Root+"Generated/Nube.mat");
  glass=Mat("Vidrio claro",new Color(.72f,.85f,.90f,.22f),0,.95f);Transparent(glass,true);frosted=Mat("Vidrio esmerilado",new Color(.90f,.93f,.94f,.75f),0,.6f);Transparent(frosted,true);
  var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/textures/Wood095_1K-JPG/Wood095_1K-JPG_Color.jpg");if(texture){wood.SetTexture("_BaseMap",texture);wood.SetColor("_BaseColor",new Color(.7f,.55f,.35f));deck.SetTexture("_BaseMap",texture);deck.SetTextureScale("_BaseMap",new Vector2(3,3));}
  textMaterial=new Material(Shader.Find("CasaPatio/WorldText"));textMaterial.mainTexture=font.material.mainTexture;AssetDatabase.CreateAsset(textMaterial,Root+"Generated/WorldText.mat");var atlas=new GameObject("World text atlas").AddComponent<WorldTextAtlas>();atlas.font=font;atlas.material=textMaterial;
  ConfigurePipeline();
  env=new GameObject("ENTRE PATIOS · Ambiente").AddComponent<HouseEnvironment>();env.home=Home;env.homeYaw=HomeYaw;
  env.sun=new GameObject("Sol").AddComponent<Light>();env.sun.type=LightType.Directional;env.sun.shadows=LightShadows.Soft;env.sun.shadowBias=.05f;env.sun.shadowNormalBias=.25f;env.sun.intensity=1.35f;env.sun.transform.rotation=Quaternion.Euler(52,-30,0);RenderSettings.sun=env.sun;env.sun.renderingLayerMask=-1;
  env.moon=new GameObject("Luna").AddComponent<Light>();env.moon.type=LightType.Directional;env.moon.shadows=LightShadows.None;env.moon.color=new Color(.55f,.65f,1);env.moon.intensity=0;env.moon.renderingLayerMask=-1;
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.67f,.75f,.8f);RenderSettings.ambientEquatorColor=new Color(.55f,.60f,.63f);RenderSettings.ambientGroundColor=new Color(.43f,.43f,.40f);RenderSettings.fog=true;RenderSettings.fogColor=new Color(.67f,.77f,.80f);RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=60;RenderSettings.fogEndDistance=180;
  env.sky=new Material(Shader.Find("CasaPatio/Atmosphere"));env.sky.SetFloat("_SunSize",.04f);env.sky.SetFloat("_SunSizeConvergence",6);env.sky.SetColor("_SkyTint",new Color(.5f,.5f,.5f));AssetDatabase.CreateAsset(env.sky,Root+"Generated/Sky.mat");RenderSettings.skybox=env.sky;
  Ground();BuildHouse("01 · CASA SOL",new Vector3(0,0,-HouseDistance),0,terra,true);BuildHouse("02 · CASA BRISA",new Vector3(0,0,HouseDistance),180,teal,false);Garden();Sky();BuildPlayer();BuildMenu();AudioAndWeather();
  var televisions=UnityEngine.Object.FindObjectsByType<HouseInteraction>().Where(a=>a.kind==InteractionKind.Television).ToArray();
  var sharedPlayer=televisions[0].video;var sharedScreen=televisions[0].indicator.sharedMaterial;
  foreach(var tv in televisions.Skip(1)){UnityEngine.Object.DestroyImmediate(tv.video);tv.video=sharedPlayer;tv.indicator.sharedMaterial=sharedScreen;}
  var tvAudio=Group("Audio espacial de TV").AddComponent<AudioSource>();tvAudio.playOnAwake=false;tvAudio.spatialBlend=1;tvAudio.volume=.35f;tvAudio.minDistance=1;tvAudio.maxDistance=9;tvAudio.rolloffMode=AudioRolloffMode.Linear;tvAudio.dopplerLevel=0;
  sharedPlayer.audioOutputMode=VideoAudioOutputMode.AudioSource;sharedPlayer.controlledAudioTrackCount=1;sharedPlayer.EnableAudioTrack(0,true);sharedPlayer.SetTargetAudioSource(0,tvAudio);sharedPlayer.gameObject.AddComponent<TelevisionAudio>().source=tvAudio;
  env.player=player;env.gardenLights=garden.ToArray();env.zones=zones.ToArray();env.interiorRooms=ambientRooms.ToArray();env.outdoorGlow=outdoorGlow.Distinct().ToArray();env.tourStops=stops.ToArray();env.tourDescriptions=descriptions.ToArray();
  foreach(var live in UnityEngine.Object.FindObjectsByType<LiveView>())live.viewer=player.head;
  // Parts that interactions move or scale (blinds, drums, blades) must stay dynamic: static batching would freeze them.
  var moving=UnityEngine.Object.FindObjectsByType<HouseInteraction>().Where(a=>a.movingPart).Select(a=>a.movingPart).ToArray();
  foreach(var renderer in UnityEngine.Object.FindObjectsByType<MeshRenderer>())
   if(!renderer.GetComponent<TextMesh>()&&!renderer.GetComponentInParent<HouseInteraction>()&&!moving.Any(m=>renderer.transform.IsChildOf(m))&&!dynamicRenderers.Contains(renderer)&&!renderer.transform.IsChildOf(env.clouds)&&!renderer.GetComponentInParent<HousePlayer>()&&!renderer.GetComponentInParent<LiveView>()&&!renderer.transform.IsChildOf(env.menu.transform)&&renderer.gameObject.activeInHierarchy){
    var flags=StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic;
    // Walls, slabs and roofs hide whatever is behind them, so the other house is not drawn from inside one.
    if(renderer.name.StartsWith("Prototipo")||renderer.name.StartsWith("Muro"))flags|=StaticEditorFlags.OccluderStatic;
    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,flags);}
  // URP reads a light's rendering layers from its UniversalAdditionalLightData, not from Light.renderingLayerMask:
  // without this copy every lamp stays on layer 1 and lights nothing indoors.
  foreach(var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include)){var data=l.GetUniversalAdditionalLightData();data.renderingLayers=(uint)l.renderingLayerMask;data.shadowRenderingLayers=(uint)l.renderingLayerMask;EditorUtility.SetDirty(data);}
  StaticOcclusionCulling.smallestOccluder=1;StaticOcclusionCulling.smallestHole=.25f;StaticOcclusionCulling.Compute();
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Root+"EntrePatios.unity",true)};
  EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Root+"EntrePatios.unity");AssetDatabase.SaveAssets();
  Validate();Debug.Log("CASA_PATIO_GENERATED_SUCCESS");
 }
 static void ConfigurePipeline(){
  var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();renderer.renderingMode=RenderingMode.ForwardPlus;AssetDatabase.CreateAsset(renderer,Root+"Generated/QuestRenderer.asset");
  var pipeline=UniversalRenderPipelineAsset.Create(renderer);pipeline.name="EntrePatios Quest";pipeline.msaaSampleCount=4;pipeline.renderScale=1;pipeline.supportsHDR=false;pipeline.shadowDistance=55;pipeline.shadowCascadeCount=4;pipeline.mainLightShadowmapResolution=2048;pipeline.maxAdditionalLightsCount=8;pipeline.supportsCameraDepthTexture=false;pipeline.supportsCameraOpaqueTexture=false;
  var pipelineSO=new SerializedObject(pipeline);pipelineSO.FindProperty("m_AdditionalLightsRenderingMode").intValue=(int)LightRenderingMode.PerPixel;pipelineSO.FindProperty("m_AdditionalLightShadowsSupported").boolValue=true;
  // Rendering layers keep each room's lights on that room's floor and furniture, so light does not bleed through walls.
  pipelineSO.FindProperty("m_SupportsLightLayers").boolValue=true;pipelineSO.ApplyModifiedPropertiesWithoutUndo();
  AssetDatabase.CreateAsset(pipeline,Root+"Generated/QuestPipeline.asset");GraphicsSettings.defaultRenderPipeline=pipeline;SetAllQuality(pipeline);QualitySettings.vSyncCount=0;QualitySettings.shadowDistance=55;QualitySettings.lodBias=1;
 }
 static void SetAllQuality(UniversalRenderPipelineAsset pipeline){int original=QualitySettings.GetQualityLevel();for(int i=0;i<QualitySettings.names.Length;i++){QualitySettings.SetQualityLevel(i,false);QualitySettings.renderPipeline=pipeline;}QualitySettings.SetQualityLevel(original,false);}
 static void PrepareBuild(){SetAllQuality(AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Root+"Generated/QuestPipeline.asset"));foreach(var file in Directory.GetFiles(Root+"Audio").Where(f=>(f.EndsWith(".mp3")||f.EndsWith(".ogg"))&&!f.Contains("bark")&&!f.Contains("cat_"))){var importer=(AudioImporter)AssetImporter.GetAtPath(file);var settings=importer.defaultSampleSettings;if(settings.loadType!=AudioClipLoadType.Streaming){settings.loadType=AudioClipLoadType.Streaming;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.6f;importer.defaultSampleSettings=settings;importer.SaveAndReimport();}}AssetDatabase.SaveAssets();}
 static Material Mat(string name,Color color,float metal=0,float smooth=-1){string path=Root+"Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.color=color;m.SetFloat("_Smoothness",smooth>=0?smooth:metal>0?.65f:.24f);m.SetFloat("_Metallic",metal);m.enableInstancing=true;return m;}
 static void Transparent(Material m,bool on){m.SetFloat("_Surface",on?1:0);m.SetFloat("_Blend",0);m.SetFloat("_SrcBlend",(int)(on?BlendMode.SrcAlpha:BlendMode.One));m.SetFloat("_DstBlend",(int)(on?BlendMode.OneMinusSrcAlpha:BlendMode.Zero));m.SetFloat("_ZWrite",on?0:1);if(on)m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetOverrideTag("RenderType",on?"Transparent":"Opaque");m.renderQueue=on?3000:-1;m.SetShaderPassEnabled("ShadowCaster",!on);}
 static GameObject Group(string name,Transform parent=null,Vector3 pos=default){var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;return g;}
 static GameObject Shape(string name,Transform parent,Vector3 pos,Vector3 scale,Material mat,PrimitiveType type=PrimitiveType.Cube,bool collision=true){var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;if(!collision)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;}
 // Axis-aligned box between two corners in the parent's space.
 static GameObject Box(string name,Transform p,Vector3 min,Vector3 max,Material mat,bool collision=true)=>Shape(name,p,(min+max)/2,max-min,mat,PrimitiveType.Cube,collision);
 static void FloorBox(string name,Transform p,Vector3 min,Vector3 max,Material mat){Box(name,p,min,max,mat).AddComponent<Walkable>();}
 static TextMesh Text(string value,Transform parent,Vector3 pos,float size,Color color,TextAnchor anchor=TextAnchor.MiddleCenter){var g=Group(value.Split('\n')[0],parent,pos);var t=g.AddComponent<TextMesh>();t.text=value;t.font=font;t.fontSize=64;t.characterSize=size;t.anchor=anchor;t.alignment=TextAlignment.Center;t.color=color;g.GetComponent<MeshRenderer>().sharedMaterial=textMaterial;t.characterSize=size*.35f;return t;}
 static Bounds BoundsOf(GameObject g){var rr=g.GetComponentsInChildren<Renderer>();if(rr.Length==0)return new Bounds(Vector3.zero,Vector3.one);var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b;}
 // Kenney nature and car kits (vegetation and vehicles only), scaled to a target width.
 static GameObject Model(string name,Transform parent,Vector3 pos,float yaw,float width,string category,bool collision=true){
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Root+"Art/"+category+"/"+name+".fbx");if(!prefab)throw new Exception("Falta modelo: "+name);
  var item=UnityEngine.Object.Instantiate(prefab);item.name=name;item.transform.position=Vector3.zero;item.transform.rotation=Quaternion.identity;item.transform.localScale=Vector3.one;
  var b=BoundsOf(item);float scale=width/Mathf.Max(name.StartsWith("flower")?b.size.y:b.size.x,.01f);
  foreach(var r in item.GetComponentsInChildren<Renderer>()){
   var mats=r.sharedMaterials;for(int i=0;i<mats.Length;i++){var old=mats[i];string key=category+"_"+(old?old.name:"Default");if(!converted.TryGetValue(key,out var m)){var c=old&&old.HasProperty("_Color")?old.GetColor("_Color"):Color.white;if(category=="Nature"&&(key.Contains("leaf")||key.Contains("grass")))c=new Color(.29f,.47f,.20f);
    if(key.Contains("woodBark"))c=new Color(.38f,.27f,.17f);
    m=Mat(key,c);if(old&&old.mainTexture)m.SetTexture("_BaseMap",old.mainTexture);converted[key]=m;}mats[i]=m;}r.sharedMaterials=mats;
  }
  var holder=Group(name,parent,pos);item.transform.SetParent(holder.transform,false);item.transform.localScale=Vector3.one*scale;item.transform.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z)*scale;holder.transform.localRotation=Quaternion.Euler(0,yaw,0);
  if(collision){var col=holder.AddComponent<BoxCollider>();col.center=new Vector3(0,b.size.y*scale/2,0);col.size=b.size*scale;}
  return holder;
 }
 // Modern furniture (Tools/convert_furniture.py, Tools/model_fixtures.py): FBX without materials plus a manifest of URP finishes.
 static void PrepareModernImports(){
  foreach(var item in catalog.Values){
   var model=(ModelImporter)AssetImporter.GetAtPath(ModelPath(item.name));if(model==null)throw new Exception("Falta modelo: "+item.name);
   if(model.materialImportMode!=ModelImporterMaterialImportMode.None||model.importAnimation||model.importCameras||model.importLights){model.materialImportMode=ModelImporterMaterialImportMode.None;model.importAnimation=false;model.importCameras=false;model.importLights=false;model.SaveAndReimport();}
   foreach(var m in item.materials)if(!string.IsNullOrEmpty(m.normal)){var texture=(TextureImporter)AssetImporter.GetAtPath(m.normal);if(texture.textureType!=TextureImporterType.NormalMap){texture.textureType=TextureImporterType.NormalMap;texture.SaveAndReimport();}}
   // Pixel-art pets keep crisp texels.
   foreach(var m in item.materials.Where(m=>m.pixel&&!string.IsNullOrEmpty(m.albedo))){var texture=(TextureImporter)AssetImporter.GetAtPath(m.albedo);if(texture.filterMode!=FilterMode.Point||texture.mipmapEnabled||texture.textureCompression!=TextureImporterCompression.Uncompressed){texture.filterMode=FilterMode.Point;texture.mipmapEnabled=false;texture.textureCompression=TextureImporterCompression.Uncompressed;texture.SaveAndReimport();}}
  }
 }
 static string ModelPath(string name)=>Root+"Art/"+(name.StartsWith("pet_")||name.StartsWith("char_")?"Pets/":"Modern/")+name+".fbx";
 static Material[] ModernMaterials(string name){
  if(modernMaterials.TryGetValue(name,out var cached))return cached;
  var item=catalog[name];var result=new Material[item.materials.Length];
  for(int i=0;i<result.Length;i++){
   var d=item.materials[i];string path=Root+"Materials/Modern/"+name+"_"+i+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
   var c=new Color(d.color[0],d.color[1],d.color[2]).gamma;c.a=d.color[3];m.color=c;
   m.SetTexture("_BaseMap",string.IsNullOrEmpty(d.albedo)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(d.albedo));
   var normal=string.IsNullOrEmpty(d.normal)?null:AssetDatabase.LoadAssetAtPath<Texture2D>(d.normal);m.SetTexture("_BumpMap",normal);if(normal)m.EnableKeyword("_NORMALMAP");else m.DisableKeyword("_NORMALMAP");
   m.SetFloat("_Metallic",d.metallic);m.SetFloat("_Smoothness",d.smoothness);m.enableInstancing=true;Transparent(m,d.transparent);
   if(name.StartsWith("veg_")&&d.transparent&&!string.IsNullOrEmpty(d.albedo)){Transparent(m,false);m.SetFloat("_AlphaClip",1);m.SetFloat("_Cutoff",.45f);m.EnableKeyword("_ALPHATEST_ON");m.SetFloat("_Cull",0);m.doubleSidedGI=true;}
   // Outdoor fittings: emission is switched on at dusk by HouseEnvironment.
   if(d.emissive){m.EnableKeyword("_EMISSION");m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;m.SetColor("_EmissionColor",new Color(.002f,.002f,.002f));outdoorGlow.Add(m);}else m.DisableKeyword("_EMISSION");
   EditorUtility.SetDirty(m);result[i]=m;
  }
  return modernMaterials[name]=result;
 }
 // Places a catalogue model at real size with its base on pos. facing is where its front looks: 0=+Z, 90=+X, 180=-Z, -90=-X.
 static GameObject Furn(string name,Transform parent,Vector3 pos,float facing,bool collision=true){
  var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(name));if(!prefab)throw new Exception("Falta modelo: "+name);
  // Keep the root rotation: it carries the FBX axis conversion from Blender (Z up) to Unity (Y up).
  var item=UnityEngine.Object.Instantiate(prefab);item.name=name;item.transform.position=Vector3.zero;
  var mats=ModernMaterials(name);foreach(var r in item.GetComponentsInChildren<Renderer>()){var slots=new Material[r.sharedMaterials.Length];for(int i=0;i<slots.Length;i++)slots[i]=mats[Mathf.Min(i,mats.Length-1)];r.sharedMaterials=slots;}
  // The manifest records the real width; this also absorbs any FBX unit conversion.
  var b=BoundsOf(item);float k=catalog[name].size[0]/Mathf.Max(b.size.x,.001f);item.transform.localScale*=k;
  var holder=Group(name,parent,pos);item.transform.SetParent(holder.transform,false);item.transform.localPosition=new Vector3(-b.center.x,-b.min.y,-b.center.z)*k;holder.transform.localRotation=Quaternion.Euler(0,facing+FrontYaw,0);
  if(collision){var size=b.size*k;
   // Beds and sofas: a low box for the mattress or seat and a tall one for the headboard or backrest (at local -Z),
   // so a pet lying on them sticks out of the collider and can be pointed at.
   if(Seats.TryGetValue(name,out var seat)){var c=holder.AddComponent<BoxCollider>();c.center=new Vector3(0,seat.x/2,0);c.size=new Vector3(size.x,seat.x,size.z);var back=holder.AddComponent<BoxCollider>();back.center=new Vector3(0,size.y/2,-size.z/2+seat.y/2);back.size=new Vector3(size.x,size.y,seat.y);}
   else{var c=holder.AddComponent<BoxCollider>();c.center=new Vector3(0,size.y/2,0);c.size=size;}}
  return holder;
 }
 // Mattress or seat height and headboard or backrest depth, in metres (measured on the models).
 static readonly Dictionary<string,Vector2> Seats=new(){{"bed_master",new Vector2(.56f,.14f)},{"bed_guest",new Vector2(.56f,.14f)},{"sofa_sol",new Vector2(.54f,.26f)},{"sofa_brisa",new Vector2(.54f,.26f)},{"armchair",new Vector2(.52f,.24f)}};
 static float Height(string name)=>catalog[name].size[1];
 static float Depth(string name)=>catalog[name].size[2];
 static HouseInteraction Action(GameObject g,InteractionKind kind,string title,string description=""){var a=g.AddComponent<HouseInteraction>();a.kind=kind;a.title=title;a.description=description;return a;}
 static void Floor(string name,Transform p,Vector3 pos,Vector3 size,Material mat){var g=Shape(name,p,pos,size,mat);g.AddComponent<Walkable>();}
 static void Ground(){
  Floor("Pradera",null,new Vector3(0,-.16f,0),new Vector3(400,.2f,400),leaf);
  var grass=Mat("Césped",new Color(.52f,.61f,.36f));var tex=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/textures/grass/Grass005_1K-JPG_Color.jpg");if(tex){grass.SetTexture("_BaseMap",tex);grass.SetTextureScale("_BaseMap",new Vector2(4.5f,5));}
  // Lawn in tiles so each patch receives the garden lights next to it.
  for(int ix=0;ix<4;ix++)for(int iz=0;iz<10;iz++)Floor("Jardín permeable",null,new Vector3(-10.875f+ix*7.25f,-.045f,-36.9f+iz*8.2f),new Vector3(7.25f,.04f,8.2f),grass);
  // Varied low-poly trees inside the garden walls and a looser grove outside them.
  string[] trees={"tree_oak","tree_detailed","tree_fat","tree_pineRoundC","tree_tall","tree_default","tree_plateau","tree_simple","tree_cone","tree_pineTallA_detailed","tree_blocks"};
  var rng=new System.Random(4);int k=0;float R()=>(float)rng.NextDouble();
  for(int side=-1;side<=1;side+=2){Shape("Muro de jardín",null,new Vector3(side*14.5f,.45f,0),new Vector3(.25f,.9f,82),stone);
   for(int z=-36;z<=36;z+=6){Model(trees[k++%trees.Length],null,new Vector3(side*(12.4f+R()*.8f),0,z+R()*2),R()*360,2.4f+R()*1.6f,"Nature",false);if(k%2==0)Model("plant_bush",null,new Vector3(side*11.9f,0,z+3),R()*360,1.4f,"Nature",false);}}
  for(int i=0;i<46;i++){float side=i%2==0?-1:1;Model(trees[k++%trees.Length],null,new Vector3(side*(19+R()*30),0,-70+R()*140),R()*360,3+R()*3,"Nature",false);}
 }
 static void BuildHouse(string name,Vector3 position,float angle,Material accent,bool sol){
  var house=Group(name);var p=house.transform;
  var meshes=JsonUtility.FromJson<MeshList>(File.ReadAllText(Root+"Models/PrototypeComplete.json"));
  int meshIndex=0;var walls=new List<Rect>();var roomPieces=new List<(Renderer renderer,int key)>();
  foreach(var data in meshes.meshes){
   // Laundry/terrace wall: rebuilt below with a real doorway.
   if(data.name.Contains("[186952]"))continue;
   var vertices=data.vertices.Select(v=>new Vector3(v.x*S,v.y,v.z*S)).ToArray();
   string path=Root+"Generated/Complete_"+(meshIndex++).ToString("D3")+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
   if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}mesh.Clear();mesh.name=data.name;mesh.vertices=vertices;mesh.triangles=data.triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.uv=vertices.Select(v=>new Vector2(v.x+v.z,v.y)).ToArray();EditorUtility.SetDirty(mesh);
   var material=data.kind=="roof"||data.kind=="rail"?dark:data.kind=="floor"||data.kind=="stair"?stone:data.kind=="ceiling"?white:plaster;
   // Walls, floors and ceilings are cut into the faces of each room and the exterior faces: each room gets its own
   // lights and ambient, and the facade stays dark at night while the rooms are lit. The prototype's large triangles are
   // first sliced along the storey heights and the room boundaries so every piece lies in a single room.
   var buckets=new Dictionary<int,List<Vector3>>();
   bool split=data.kind=="wall"||data.kind=="floor"||data.kind=="ceiling";
   for(int t=0;t<data.triangles.Length;t+=3){
    var tri=new[]{vertices[data.triangles[t]],vertices[data.triangles[t+1]],vertices[data.triangles[t+2]]};var normal=Vector3.Cross(tri[1]-tri[0],tri[2]-tri[0]).normalized;
    var polys=new List<Vector3[]>{tri};
    if(split){foreach(var y in new[]{2.8f,5.65f})polys=Slice(polys,1,y);foreach(var x in RoomLinesX)polys=Slice(polys,0,x);foreach(var z in RoomLinesZ)polys=Slice(polys,2,z);}
    foreach(var poly in polys){var centre=poly.Aggregate(Vector3.zero,(acc,v)=>acc+v)/poly.Length;int key=split?AmbientKey(centre+normal*.06f):-1;
     if(!buckets.TryGetValue(key,out var list))buckets[key]=list=new List<Vector3>();for(int i=1;i<poly.Length-1;i++){list.Add(poly[0]);list.Add(poly[i]);list.Add(poly[i+1]);}}
   }
   bool first=true;
   foreach(var bucket in buckets){
    var piece=mesh;if(!first){string piecePath=Root+"Generated/Complete_"+(meshIndex++).ToString("D3")+".asset";piece=AssetDatabase.LoadAssetAtPath<Mesh>(piecePath);if(!piece){piece=new Mesh();AssetDatabase.CreateAsset(piece,piecePath);}}
    first=false;var pv=bucket.Value.ToArray();piece.Clear();piece.name=data.name+" "+bucket.Key;piece.indexFormat=pv.Length>65000?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;piece.vertices=pv;piece.triangles=Enumerable.Range(0,pv.Length).ToArray();piece.RecalculateNormals();piece.RecalculateBounds();piece.uv=pv.Select(v=>new Vector2(v.x+v.z,v.y)).ToArray();EditorUtility.SetDirty(piece);
    var g=Group("Prototipo · "+data.kind+" · "+data.name+(bucket.Key<0?" · exterior":" · interior "+bucket.Key),p);g.AddComponent<MeshFilter>().sharedMesh=piece;
    var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
    g.AddComponent<MeshCollider>().sharedMesh=piece;if(data.kind=="floor"||data.kind=="stair")g.AddComponent<Walkable>();
    roomPieces.Add((renderer,bucket.Key));
   }
   if(data.kind=="wall")walls.Add(Rect.MinMaxRect(vertices.Min(v=>v.x),vertices.Min(v=>v.z),vertices.Max(v=>v.x),vertices.Max(v=>v.z)));
  }
  LaundryTerraceWall(p);walls.Add(Rect.MinMaxRect(-.80f*S,2.67f*S,-.65f*S,4.42f*S+.008f));
  // The prototype's walls meet face to face without overlapping, which leaves hairline cracks at every joint.
  // A plaster post straddles each joint from floor to ceiling and seals it.
  for(int i=0;i<walls.Count;i++)for(int j=i+1;j<walls.Count;j++){var a=walls[i];var b=walls[j];
   float gx=Mathf.Max(b.xMin-a.xMax,a.xMin-b.xMax),gz=Mathf.Max(b.yMin-a.yMax,a.yMin-b.yMax);
   float oz0=Mathf.Max(a.yMin,b.yMin),oz1=Mathf.Min(a.yMax,b.yMax),ox0=Mathf.Max(a.xMin,b.xMin),ox1=Mathf.Min(a.xMax,b.xMax);
   if(gx>-.001f&&gx<.012f&&oz1-oz0>.05f){float x=Mathf.Abs(b.xMin-a.xMax)<Mathf.Abs(a.xMin-b.xMax)?(a.xMax+b.xMin)/2:(a.xMin+b.xMax)/2;for(int lv=0;lv<2;lv++)SplitBox("Esquinero",p,new Vector3(x-.02f,lv*2.85f,oz0-.003f),new Vector3(x+.02f,lv==0?2.85f:5.6f,oz1+.003f),plaster,lv,2,false);}
   else if(gz>-.001f&&gz<.012f&&ox1-ox0>.05f){float z=Mathf.Abs(b.yMin-a.yMax)<Mathf.Abs(a.yMin-b.yMax)?(a.yMax+b.yMin)/2:(a.yMin+b.yMax)/2;for(int lv=0;lv<2;lv++)SplitBox("Esquinero",p,new Vector3(ox0-.003f,lv*2.85f,z-.02f),new Vector3(ox1+.003f,lv==0?2.85f:5.6f,z+.02f),plaster,lv,0,false);}
  }
  for(int level=0;level<2;level++){
   var storey=Group(level==0?"Planta baja":"Planta alta",p,new Vector3(0,level*3,0)).transform;FurnishLevel(storey,name,accent,level,sol);
   zones.Add(new LightZone{house=p,level=level,lights=storey.GetComponentsInChildren<Light>().Where(l=>!garden.Contains(l)).ToArray()});
  }
  // Upper terrace: continuous guard rails along the two open edges.
  GuardRail(p,new Vector3(2.47f,3,7.58f),7.15f,0);GuardRail(p,new Vector3(6.02f,3,6.19f),2.78f,90);
  Box("Franja de entrepiso",p,new Vector3(-3.9f,2.73f,-7.87f),new Vector3(6.2f,2.95f,-7.78f),dark);
  // Ground-floor entrance is reached beside and under the exterior stair.
  FloorBox("Acceso bajo escalera",p,new Vector3(-9.6f,-.03f,-9.6f),new Vector3(-4.0f,.04f,-7.78f),stone);
  // Sidewalk along the rest of the facade, from the stair access to the east path, meeting the parking.
  FloorBox("Acera frontal",p,new Vector3(-4.0f,-.03f,-9.4f),new Vector3(9.6f,.04f,-7.78f),stone);
  // The prototype's first riser is 0.29 m; a 0.13 m landing evens it out with the 0.167 m risers above.
  FloorBox("Descanso inferior escalera",p,new Vector3(-6.2f,-.03f,-17.7f),new Vector3(-3.9f,.13f,-15.8f),stone);
  Stop(p,new Vector3(-5.05f,.2f,-16.6f),0,name+" · Escalera a planta alta");
  // Parking for two cars beside the stair; side paths run from the street to the shared garden and meet the other house's.
  FloorBox("Parqueo",p,new Vector3(-3.9f,-.06f,-18.0f),new Vector3(6.6f,.04f,-9.4f),Mat("Asfalto",new Color(.22f,.25f,.25f)));
  foreach(var x in new[]{.5f,3.25f,6.0f})Box("Línea de parqueo",p,new Vector3(x-.04f,.04f,-16.6f),new Vector3(x+.04f,.046f,-11.0f),white,false);
  Car(p,new Vector3(1.88f,.045f,-13.7f),sol);
  Text("VISITAS  ·  "+(sol?"01":"02"),p,new Vector3(4.6f,.05f,-17.2f),.10f,Color.white).transform.localRotation=Quaternion.Euler(90,180,0);
  FloorBox("Camino este",p,new Vector3(9.6f,-.04f,-18.0f),new Vector3(11.0f,.04f,20f),stone);
  FloorBox("Camino oeste",p,new Vector3(-11.0f,-.04f,-18.0f),new Vector3(-9.6f,.04f,20f),stone);
  FloorBox("Patio privado",p,new Vector3(-9.6f,-.06f,7.78f),new Vector3(9.6f,.02f,10.6f),stone);
  foreach(var x in new[]{-7.5f,0f,7.5f})Bollard(p,new Vector3(x,.02f,10.35f));
  // Clothesline in the private patio, behind the open laundry bay.
  foreach(var x in new[]{-5.60f,-3.24f}){Box("Poste tendedero",p,new Vector3(x-.03f,0,9.22f),new Vector3(x+.03f,1.9f,9.28f),dark);Box("Travesaño tendedero",p,new Vector3(x-.02f,1.82f,8.85f),new Vector3(x+.02f,1.86f,9.65f),dark,false);}
  for(int k=0;k<3;k++){float z=8.95f+k*.3f;Box("Tendedero · cuerda",p,new Vector3(-5.57f,1.82f,z-.008f),new Vector3(-3.27f,1.836f,z+.008f),cream,false);Box("Ropa tendida",p,new Vector3(-5.2f+k*.55f,1.25f,z-.01f),new Vector3(-4.75f+k*.55f,1.82f,z+.01f),k%2==0?white:accent,false);}
  foreach(var (renderer,key) in roomPieces)explicitRoom[renderer]=key;
  AssignRooms(p);
  p.position=position;p.rotation=Quaternion.Euler(0,angle,0);p.localScale=Vector3.one;
 }
 // Both houses park the same sedan; Casa Brisa's uses a slate-blue copy of the Kenney colour atlas.
 static void Car(Transform p,Vector3 pos,bool sol){
  var car=Model("sedan",p,pos,0,1.8f,"Cars");SecretButton(p,car);if(sol)return;
  var blue=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Art/Cars/Textures/colormap_blue.png");
  foreach(var r in car.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(m=>{var copy=Mat(m.name+" azul",m.color);copy.SetTexture("_BaseMap",blue);return copy;}).ToArray();
 }
 // Easter egg: a small button on the bumper that faces the street (house-local -Z), out of sight from the house.
 static void SecretButton(Transform p,GameObject car){
  var b=BoundsOf(car);var g=Shape("Botón misterioso",p,new Vector3(b.center.x+.45f,b.min.y+b.size.y*.32f,b.min.z-.008f),new Vector3(.045f,.045f,.018f),dark,PrimitiveType.Cylinder);g.transform.localRotation=Quaternion.Euler(90,0,0);
  Shape("Anillo",g.transform,new Vector3(0,.3f,0),new Vector3(1.25f,.4f,1.25f),brass,PrimitiveType.Cylinder,false);
  Text("aura farming",p,new Vector3(b.center.x+.45f,b.min.y+b.size.y*.32f+.12f,b.min.z-.04f),.023f,Color.white);
  var a=Action(g,InteractionKind.Secret,"aura farming","aura farming");var audio=g.AddComponent<AudioSource>();audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/aura_farmer.mp3");audio.spatialBlend=0;audio.volume=.75f;audio.playOnAwake=false;a.sound=audio;
 }
 static void Bollard(Transform p,Vector3 pos){Furn("bollard",p,pos,0);var l=Group("Luz de baliza",p,pos+Vector3.up*.75f).AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.78f,.52f);l.intensity=.9f;l.range=3.6f;l.shadows=LightShadows.None;l.renderingLayerMask=1;garden.Add(l);}
 // Rooms of one storey in house-local metres. Each room gets its own rendering layer so its lights stay inside it.
 static int Room(Vector3 l){
  bool In(float x0,float x1,float z0,float z1)=>l.x>=x0&&l.x<=x1&&l.z>=z0&&l.z<=z1;
  if(In(-5.95f,-.34f,-7.52f,-1.02f)||In(-5.95f,-1.36f,-1.02f,4.5475f)||In(-1.36f,1.105f,-1.02f,.6375f))return 0;
  if(In(-.34f,5.95f,-7.52f,-1.1475f))return 1;
  if(In(1.36f,5.95f,-.8925f,4.5475f))return 2;
  if(In(-1.105f,1.105f,.8925f,4.5475f))return 3;
  if(In(-5.95f,-1.36f,4.8025f,7.65f))return 4;
  if(In(-1.105f,6.2f,4.8025f,7.9f))return 5;
  return -1;
 }
 // Boundaries used by Room(): wall centre lines and faces of the scaled plan.
 static readonly float[] RoomLinesX={-5.95f,-1.36f,-1.105f,-.595f,-.34f,1.105f,1.36f,5.95f};
 static readonly float[] RoomLinesZ={-7.52f,-1.1475f,-1.02f,-.8925f,.6375f,.8925f,4.5475f,4.8025f,7.52f};
 // Cuts convex polygons with the plane coordinate[axis]=value; polygons lying in the plane are kept whole.
 static List<Vector3[]> Slice(List<Vector3[]> polys,int axis,float value){
  var result=new List<Vector3[]>();
  foreach(var poly in polys){
   var d=poly.Select(v=>{float x=v[axis]-value;return Mathf.Abs(x)<1e-4f?0:x;}).ToArray();
   if(d.All(x=>x>=0)||d.All(x=>x<=0)){result.Add(poly);continue;}
   var below=new List<Vector3>();var above=new List<Vector3>();
   for(int i=0;i<poly.Length;i++){int j=(i+1)%poly.Length;if(d[i]<=0)below.Add(poly[i]);if(d[i]>=0)above.Add(poly[i]);
    if((d[i]<0&&d[j]>0)||(d[i]>0&&d[j]<0)){var m=Vector3.Lerp(poly[i],poly[j],d[i]/(d[i]-d[j]));below.Add(m);above.Add(m);}}
   if(below.Count>=3)result.Add(below.ToArray());if(above.Count>=3)result.Add(above.ToArray());
  }
  return result;
 }
 // Room of a point just in front of a face: -1 outside the house, on the open terrace or above the ceiling.
 static int AmbientKey(Vector3 q){if(q.y>5.65f||q.y<-.05f)return -1;int room=Room(q);if(room<0||room==5)return -1;return (q.y>=2.85f?1:0)*8+room;}
 static uint RoomBit(int level,int room)=>1u<<(1+level*6+room);
 static uint StoreyBits(int level){uint m=0;for(int r=0;r<6;r++)m|=RoomBit(level,r);return m;}
 // Surfaces outside every room: lit by the sun, moon and garden lights (layer 0) and the terrace lights only.
 static uint Exterior=>1u|RoomBit(0,5)|RoomBit(1,5);
 // Faces whose room is known when they are built (prototype faces, halves of split walls): level*8+room, -1 outside.
 static readonly Dictionary<Renderer,int> explicitRoom=new();
 // Rooms an object belongs to: its own room, or every room within 30 cm when it sits inside a wall (doors, frames).
 static int[] RoomsAround(Vector3 c){int r=Room(c);if(r>=0)return new[]{r};var set=new List<int>();foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back}){r=Room(c+d*.3f);if(r>=0&&!set.Contains(r))set.Add(r);}return set.ToArray();}
 // Rendering layers keep each room's lights inside it; ambient groups let a room's switches set its brightness.
 // Objects shared by two rooms (doors, frames) are lit by both and take the brighter room's ambient.
 static void AssignRooms(Transform house){
  var storeys=new[]{house.Find("Planta baja"),house.Find("Planta alta")};
  var groups=new Dictionary<string,(int level,int[] rooms,List<Renderer> list)>();
  foreach(var r in house.GetComponentsInChildren<Renderer>(true)){
   if(r is ParticleSystemRenderer)continue;
   int level;int[] rooms;
   if(explicitRoom.TryGetValue(r,out int k)){if(k<0){r.renderingLayerMask=Exterior;continue;}level=k/8;rooms=new[]{k%8};}
   else{
    var c=house.InverseTransformPoint(r.bounds.center);int storey=r.transform.IsChildOf(storeys[1])?1:r.transform.IsChildOf(storeys[0])?0:-1;
    if(storey<0&&(c.y<-.3f||c.y>5.75f)){r.renderingLayerMask=Exterior;continue;}
    level=storey>=0?storey:c.y>=2.85f?1:0;rooms=RoomsAround(c);
   }
   if(rooms.Length==0){r.renderingLayerMask=Exterior;continue;}
   uint mask=0;foreach(var room in rooms)mask|=RoomBit(level,room);if(rooms.Contains(5)||(level==0&&rooms.Contains(4)))mask|=1u;
   r.renderingLayerMask=mask;
   var ambient=rooms.Where(x=>x!=5).OrderBy(x=>x).ToArray();if(ambient.Length==0)continue;
   string key=level+":"+string.Join(",",ambient);
   if(!groups.TryGetValue(key,out var g))groups[key]=g=(level,ambient,new List<Renderer>());g.list.Add(r);
  }
  for(int level=0;level<2;level++)foreach(var l in storeys[level].GetComponentsInChildren<Light>(true)){int room=Room(house.InverseTransformPoint(l.transform.position));l.renderingLayerMask=(int)(garden.Contains(l)?1u|(room>=0?RoomBit(level,room):0):room<0?StoreyBits(level):RoomBit(level,room));}
  var circuits=house.GetComponentsInChildren<LightCircuit>(true);
  int LightLevel(Light l)=>l.transform.IsChildOf(storeys[1])?1:0;
  // One ambient per room (the open plan included), so its brightness varies smoothly; local light comes from each lamp.
  foreach(var g in groups.Values){var lit=circuits.Where(c=>c.lights.Any(l=>l&&LightLevel(l)==g.level&&g.rooms.Contains(Room(house.InverseTransformPoint(l.transform.position))))).ToArray();
   // Where several switches share a room the ambient is kept to 30 %, so each switch's own lamps clearly mark its area.
   ambientRooms.Add(new AmbientRoom{house=house,level=g.level,renderers=g.list.ToArray(),circuits=lit,share=lit.Length>1?.3f:1});}
 }
 // A wall block cut along `axis` into two halves, each lit as part of the room its outer face looks into.
 static void SplitBox(string name,Transform p,Vector3 min,Vector3 max,Material mat,int level,int axis,bool collision=true){
  float mid=(min[axis]+max[axis])/2;
  for(int side=0;side<2;side++){var a=min;var b=max;if(side==0)b[axis]=mid;else a[axis]=mid;
   var half=Box(name,p,a,b,mat,collision);var probe=(a+b)/2;probe[axis]+=(side==0?-1:1)*((b[axis]-a[axis])/2+.3f);
   int room=Room(probe);explicitRoom[half.GetComponent<Renderer>()]=room<0?-1:level*8+room;}
 }
 static int buildLevel;
 static void LaundryTerraceWall(Transform p){
  // Prototype wall [186952] (x -0.80..-0.65, z 2.67..4.42 before scaling) with a 0.95 m doorway on each storey.
  // Upstairs it stops at the ceiling (5.70 m) so it never pokes through the sloping roof.
  float x0=-.80f*S,x1=-.65f*S,z0=2.67f*S,z1=4.42f*S+.008f,d0=6.35f,d1=7.30f;
  for(int level=0;level<2;level++){float b=level*3,top=level==0?3:5.7f;
   SplitBox("Muro lavandería-terraza",p,new Vector3(x0,b,z0),new Vector3(x1,top,d0),plaster,level,0);
   SplitBox("Muro lavandería-terraza",p,new Vector3(x0,b,d1),new Vector3(x1,top,z1),plaster,level,0);
   SplitBox("Muro lavandería-terraza · dintel",p,new Vector3(x0,b+2.10f,d0),new Vector3(x1,top,d1),plaster,level,0);
  }
 }
 static void GuardRail(Transform p,Vector3 pos,float length,float yaw){var root=Group("Baranda de balcón",p,pos);root.transform.localRotation=Quaternion.Euler(0,yaw,0);
  Shape("Pasamanos",root.transform,new Vector3(0,1.05f,0),new Vector3(length,.055f,.07f),dark);
  for(float x=-length/2;x<=length/2+.001f;x+=.12f)Shape("Barrote",root.transform,new Vector3(x,.53f,0),new Vector3(.024f,1.01f,.024f),dark,PrimitiveType.Cube,false);
  var c=root.AddComponent<BoxCollider>();c.center=new Vector3(0,.55f,0);c.size=new Vector3(length,1.1f,.08f);
 }
 // Fills the part of an enlarged prototype opening that the door leaf does not need. It overlaps the wall
 // it continues by 2 cm and is 4 mm thicker than it, so no seam of light shows at the joint.
 static void Filler(Transform p,Vector3 min,Vector3 max){var s=max-min;int axis=s.x<s.z?0:2;min[axis]-=.002f;max[axis]+=.002f;SplitBox("Relleno de vano",p,min,max,plaster,buildLevel,axis);}
 static void FurnishLevel(Transform p,string name,Material accent,int level,bool sol){
  Material fronts=sol?wood:sage;buildLevel=level;
  // Finished floors, one per room so each room receives its own lights.
  FloorBox("Piso sala",p,new Vector3(-5.95f,0,-7.52f),new Vector3(-.595f,F,-1.02f),porcelain);
  FloorBox("Piso comedor y cocina",p,new Vector3(-5.95f,0,-1.02f),new Vector3(-1.36f,F,4.5475f),porcelain);
  FloorBox("Piso pasillo",p,new Vector3(-1.36f,0,-1.02f),new Vector3(1.105f,F,.6375f),porcelain);
  FloorBox("Piso lavandería",p,new Vector3(-5.95f,0,4.8025f),new Vector3(-1.36f,F,7.65f),porcelain);
  FloorBox("Piso terraza",p,new Vector3(-1.105f,0,4.8025f),new Vector3(6.08f,F,7.65f),deck);
  FloorBox("Tarima dormitorio principal",p,new Vector3(-.34f,0,-7.52f),new Vector3(5.95f,FW,-1.1475f),wood);
  FloorBox("Tarima dormitorio secundario",p,new Vector3(1.36f,0,-.8925f),new Vector3(5.95f,FW,4.5475f),wood);
  FloorBox("Piso baño",p,new Vector3(-1.105f,0,.8925f),new Vector3(1.105f,FW,3.45f),tileDark);
  // Doors: the enlarged openings keep a standard leaf and are closed with plaster on the other side.
  Door(p,"Puerta de entrada",new Vector3(-5.90f,0,-7.65f),1.0f,Vector3.right,Vector3.forward,accent,.26f);
  Box("Vidrio lateral de entrada",p,new Vector3(-4.86f,.02f,-7.66f),new Vector3(-4.27f,2.06f,-7.64f),frosted);
  Box("Marco lateral",p,new Vector3(-4.29f,0,-7.72f),new Vector3(-4.25f,2.10f,-7.58f),aluminium,false);Box("Marco lateral",p,new Vector3(-4.88f,2.06f,-7.72f),new Vector3(-4.25f,2.10f,-7.58f),aluminium,false);
  Filler(p,new Vector3(-.46f,0,-1.1475f),new Vector3(.12f,2.12f,-.8925f));Door(p,"Dormitorio principal",new Vector3(1.07f,0,-1.02f),.95f,Vector3.left,Vector3.back,wood);
  Filler(p,new Vector3(1.105f,0,.135f),new Vector3(1.36f,2.12f,.632f));Door(p,"Dormitorio secundario",new Vector3(1.2325f,0,-.765f),.90f,Vector3.forward,Vector3.right,wood);
  Filler(p,new Vector3(-.258f,0,.6375f),new Vector3(.255f,2.12f,.8925f));Door(p,"Baño",new Vector3(1.105f,0,.765f),.85f,Vector3.left,Vector3.forward,wood);
  Filler(p,new Vector3(-3.10f,0,4.5475f),new Vector3(-2.39f,2.12f,4.8025f));Door(p,"Lavandería",new Vector3(-1.39f,0,4.675f),1.0f,Vector3.left,Vector3.forward,wood);
  Door(p,"Salida a terraza",new Vector3(-1.2325f,0,7.30f),.95f,Vector3.back,Vector3.right,dark);
  // Windows sit in the prototype openings; blinds start folded so the view stays open.
  Window(p,new Vector3(-2.675f,1.515f,-7.65f),2.19f,1.15f,0);Window(p,new Vector3(2.80f,1.515f,-7.65f),3.04f,1.15f,0);
  Window(p,new Vector3(-4.615f,1.60f,4.675f),2.03f,.98f,180);Window(p,new Vector3(3.67f,1.515f,4.675f),2.72f,1.15f,180);
  Window(p,new Vector3(.105f,1.90f,4.675f),1.63f,.38f,180,false,true);
  if(level==1)Window(p,new Vector3(-3.665f,1.515f,7.65f),4.57f,1.15f,180);
  Living(p,sol,accent);Kitchen(p,fronts);Bathroom(p);MasterBedroom(p,accent);GuestBedroom(p);Laundry(p);Terrace(p,level);
  // Lights: each wall plate has an on/off rocker and a dimmer knob; the fittings' glow follows the circuit.
  // Open plan: stronger, wider lamps carry the local light; the shared ambient only fills in (see AssignRooms).
  var living=RoomLight(p,new Vector3(-3.3f,2.585f,-4.4f),7f,4.2f);var dining=PendantLight(p,new Vector3(-3.3f,1.70f,-1.45f));
  Switch(p,new Vector3(-4.0f,1.2f,-7.52f),0,"Sala y comedor",new[]{living.light,dining},PendantGlow(diningPendant).Append(living.panel).ToArray());
  var kitchen=RoomLight(p,new Vector3(-4.4f,2.585f,3.3f),7f,4.2f);var island=PendantLight(p,new Vector3(-3.33f,1.70f,2.36f));
  Switch(p,new Vector3(-1.36f,1.2f,1.3f),-90,"Cocina",new[]{kitchen.light,island},PendantGlow(islandPendant).Append(kitchen.panel).ToArray());
  var hall=RoomLight(p,new Vector3(.38f,2.585f,-.2f),5f,3f);
  var master=RoomLight(p,new Vector3(2.8f,2.585f,-4.3f));Switch(p,new Vector3(1.32f,1.2f,-1.1475f),180,"Dormitorio principal",new[]{master.light},new[]{master.panel});
  var guest=RoomLight(p,new Vector3(3.65f,2.585f,1.85f));Switch(p,new Vector3(1.36f,1.2f,.38f),90,"Dormitorio",new[]{guest.light},new[]{guest.panel});
  Switch(p,new Vector3(-.1f,1.2f,.6375f),180,"Pasillo",new[]{hall.light},new[]{hall.panel});
  // Bathroom switch inside the bathroom, on the latch side of the door.
  var bath=RoomLight(p,new Vector3(0,2.585f,2.3f),4,1.8f);Switch(p,new Vector3(-.1f,1.2f,.8925f),0,"Baño",new[]{bath.light},new[]{bath.panel,bathMirrorLight});
  var laundry=RoomLight(p,new Vector3(-3.6f,2.585f,6.2f),4.2f,1.8f);Switch(p,new Vector3(-2.8f,1.2f,4.8025f),0,"Lavandería",new[]{laundry.light},new[]{laundry.panel});
  var plaque=Group("Identidad de la casa",p,new Vector3(-2.64f,2.30f,-7.83f));Shape("Placa",plaque.transform,Vector3.zero,new Vector3(2,.32f,.03f),dark);Text(name+(level==0?" · PB":" · P1"),plaque.transform,new Vector3(0,0,-.022f),.078f,new Color(.95f,.83f,.56f));
  foreach(var z in new[]{-3.55f,-5.25f})Shape("Enchufe",p,new Vector3(-.60f,.30f,z),new Vector3(.012f,.08f,.08f),white);
  Pets(p,sol,level);
  string prefix=name+(level==0?" · Planta baja · ":" · Planta alta · ");
  Stop(p,new Vector3(-5.2f,.08f,-6.6f),20,prefix+"Entrada");
  Stop(p,new Vector3(-1.5f,.08f,-2.5f),-145,prefix+"Sala y comedor");
  Stop(p,new Vector3(-2.0f,.08f,.85f),-45,prefix+"Cocina con isla");
  Stop(p,new Vector3(-2.9f,.08f,6.3f),-90,prefix+"Lavandería y salida a terraza");
  Stop(p,new Vector3(1.7f,.08f,-2.4f),118,prefix+"Dormitorio principal");
  Stop(p,new Vector3(2.4f,.08f,.6f),62,prefix+"Dormitorio y estudio");
  Stop(p,new Vector3(.68f,.08f,1.45f),-50,prefix+"Baño");
  Stop(p,new Vector3(level==0?2.0f:.4f,.08f,level==0?9.0f:6.0f),0,prefix+(level==0?"Patio y jardín compartido":"Terraza sobre el jardín"));
 }
 // Casa Sol: Mochi, a long-haired shih tzu, lies on the ground-floor sofa looking into the room; Rukia, a blue-point
 // Siamese, sploots on the upstairs bed. Casa Brisa: Max the schnauzer greets at the entrance and Canela the pomeranian sleeps on her bed.
 static void Pets(Transform p,bool sol,int level){
  if(sol&&level==0)Pet(p,"pet_shihtzu",new Vector3(-3.90f,F+.53f,-4.95f),70,"Acariciar a Mochi","Mochi mueve la cola desde el sillón.",10);
  if(sol&&level==1){
   var cat=Pet(p,"pet_cat",new Vector3(4.55f,FW+.555f,-3.95f),68,"Acariciar a Rukia","Rukia ronronea sobre la cama.",6,"cat_purr");
   var voice=cat.gameObject.AddComponent<PetVoice>();voice.common=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/cat_meow.mp3");voice.rare=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/cat_meow2.mp3");voice.rareChance=.4f;
  }
  if(!sol&&level==0){
   Pet(p,"pet_schnauzer",new Vector3(-4.45f,F,-5.95f),200,"Acariciar a Max","Max te da la bienvenida en la entrada.",12);
   Shape("Cama de perro",p,new Vector3(-2.65f,F+.05f,-6.95f),new Vector3(.75f,.05f,.62f),linen,PrimitiveType.Cylinder);Shape("Cojín de la cama",p,new Vector3(-2.65f,F+.105f,-6.95f),new Vector3(.58f,.012f,.48f),cream,PrimitiveType.Cylinder,false);
   Pet(p,"pet_pomeranian",new Vector3(-2.65f,F+.12f,-6.95f),150,"Acariciar a Canela","Canela duerme… pero mueve la cola.",0);
  }
 }
 static HouseInteraction Pet(Transform p,string model,Vector3 pos,float facing,string title,string description,float idleWag,string sound="dog_bark"){
  var g=Furn(model,p,pos,facing);var parts=g.GetComponentsInChildren<Transform>();
  var zone=Group("Zona de caricia",g.transform);zone.layer=9;var box=g.GetComponent<BoxCollider>();var hit=zone.AddComponent<BoxCollider>();hit.center=box.center+Vector3.up*.08f;hit.size=box.size+new Vector3(.35f,.30f,.35f);
  var a=Action(g,InteractionKind.Pet,title,description);a.movingPart=parts.FirstOrDefault(t=>t.name=="Tail");a.head=parts.FirstOrDefault(t=>t.name=="Head");a.idleWag=idleWag;
  var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/"+sound+".mp3");if(!clip)return a;
  var audio=g.AddComponent<AudioSource>();audio.clip=clip;audio.spatialBlend=1;audio.rolloffMode=AudioRolloffMode.Linear;audio.minDistance=1;audio.maxDistance=10;audio.volume=.50f;audio.dopplerLevel=0;audio.playOnAwake=false;a.sound=audio;return a;
 }
 static void Living(Transform p,bool sol,Material accent){
  // The sofa faces the TV wall and leaves a 1.5 m route from the entrance along the west wall.
  Furn(sol?"rug_sol":"rug_brisa",p,new Vector3(-3.05f,F,-4.4f),90,false);
  Furn(sol?"sofa_sol":"sofa_brisa",p,new Vector3(-4.05f,F,-4.4f),90);
  Furn("coffee_table",p,new Vector3(-2.72f,F,-4.4f),90);
  Furn("plant_small",p,new Vector3(-2.72f,F+Height("coffee_table"),-4.1f),0,false);
  Furn("armchair",p,new Vector3(-1.5f,F,-6.3f),-40);
  Furn("floor_lamp",p,new Vector3(-4.45f,F,-6.0f),90,false);
  Furn("tv_console",p,new Vector3(-.595f-Depth("tv_console")/2,F,-4.4f),-90);
  TV(p,new Vector3(-.632f,1.40f,-4.4f),-90,1.45f);
  Furn("plant_floor",p,new Vector3(-1.05f,F,-7.05f),0);
  Furn("art_city",p,new Vector3(-5.95f+Depth("art_city")/2,1.62f-Height("art_city")/2,-4.4f),90,false);
  // Dining for six with a pendant above the table.
  Furn("dining_table",p,new Vector3(-3.3f,F,-1.45f),0);
  for(int s=-1;s<=1;s+=2)for(int x=-1;x<=1;x+=2)Furn("dining_chair",p,new Vector3(-3.3f+x*.45f,F,-1.45f+s*.62f),s<0?0:180);
  Furn("dining_chair",p,new Vector3(-4.48f,F,-1.45f),90);Furn("dining_chair",p,new Vector3(-2.12f,F,-1.45f),-90);
  diningPendant=Furn("pendant_globes",p,new Vector3(-3.3f,2.60f-Height("pendant_globes"),-1.45f),0,false);
  Furn("art_black",p,new Vector3(-5.95f+Depth("art_black")/2,1.58f-Height("art_black")/2,-1.45f),90,false);
 }
 // Base cabinet run in a local frame: x runs along the wall from the origin, z=0 is the wall and fronts face +z.
 static Transform Run(Transform p,string name,Vector3 origin,float facing,float[] modules,Material front,int sink=-1,int oven=-1){
  var g=Group(name,p,origin).transform;g.localRotation=Quaternion.Euler(0,facing,0);float length=modules.Sum();
  Box("Zócalo",g,new Vector3(0,0,0),new Vector3(length,.10f,.52f),carcass,false);
  Box("Cuerpo",g,new Vector3(0,.10f,0),new Vector3(length,.86f,.58f),carcass);
  float x=0;
  for(int i=0;i<modules.Length;i++){float w=modules[i];
   if(i==oven){
    Box("Cajón",g,new Vector3(x+.002f,.12f,.58f),new Vector3(x+w-.002f,.20f,.60f),front,false);
    Box("Horno",g,new Vector3(x+.002f,.22f,.58f),new Vector3(x+w-.002f,.80f,.605f),blackGlass,false);
    Box("Tirador horno",g,new Vector3(x+.06f,.73f,.61f),new Vector3(x+w-.06f,.75f,.635f),steel,false);
    Box("Placa de inducción",g,new Vector3(x+.01f,.90f,.05f),new Vector3(x+w-.01f,.906f,.56f),blackGlass,false);
    foreach(var c in new[]{new Vector2(.16f,.17f),new Vector2(w-.16f,.17f),new Vector2(.16f,.43f),new Vector2(w-.16f,.43f)})Shape("Zona de cocción",g,new Vector3(x+c.x,.9065f,c.y),new Vector3(.18f,.0005f,.18f),dark,PrimitiveType.Cylinder,false);
    Box("Campana",g,new Vector3(x,1.55f,0),new Vector3(x+w,1.62f,.50f),steel,false);Box("Chimenea campana",g,new Vector3(x+w/2-.15f,1.62f,0),new Vector3(x+w/2+.15f,2.60f,.25f),steel,false);
   }else{
    int n=w>.75f?2:1;for(int k=0;k<n;k++)Box("Frente",g,new Vector3(x+k*w/n+.002f,.12f,.58f),new Vector3(x+(k+1)*w/n-.002f,.80f,.60f),front,false);
   }
   if(i==sink){Furn("counter_sink",g,new Vector3(x+w/2,.90f-Height("counter_sink"),.31f),0,false);Furn("faucet_kitchen",g,new Vector3(x+w/2,.90f,.06f+Depth("faucet_kitchen")/2-.03f),0,false);}
   x+=w;
  }
  // Counter, interrupted where the sink module brings its own slab.
  float start=0;x=0;
  for(int i=0;i<=modules.Length;i++){if(i==modules.Length||i==sink){if(x>start)Box("Encimera de cuarzo",g,new Vector3(start,.86f,0),new Vector3(x,.90f,.62f),quartz);if(i<modules.Length)start=x+modules[i];}if(i<modules.Length)x+=modules[i];}
  return g;
 }
 static void UpperCabinets(Transform g,float from,float to,Material front){Box("Alacena",g,new Vector3(from,1.50f,0),new Vector3(to,2.25f,.32f),carcass);int n=Mathf.Max(1,Mathf.RoundToInt((to-from)/.45f));for(int k=0;k<n;k++)Box("Frente alacena",g,new Vector3(from+k*(to-from)/n+.002f,1.51f,.32f),new Vector3(from+(k+1)*(to-from)/n-.002f,2.24f,.34f),front,false);}
 static void Kitchen(Transform p,Material fronts){
  // L-shaped kitchen: cooking along the west wall, sink under the window, island with seating towards the dining room.
  var west=Run(p,"Cocina · muro oeste",new Vector3(-5.95f,0,4.5475f),90,new[]{.62f,.63f,.60f,.80f},fronts,-1,2);
  UpperCabinets(west,0,1.25f,fronts);UpperCabinets(west,1.85f,2.65f,fronts);
  Run(p,"Cocina · bajo ventana",new Vector3(-3.35f,0,4.5475f),180,new[]{.815f,.90f,.265f},fronts,1);
  // Integrated fridge column with an opening panel door.
  var fridge=Group("Refrigeradora",p,new Vector3(-5.30f,0,1.50f));fridge.transform.localRotation=Quaternion.Euler(0,90,0);var f=fridge.transform;
  Box("Columna",f,new Vector3(-.40f,0,-.65f),new Vector3(.40f,.10f,0),carcass);Box("Columna",f,new Vector3(-.40f,2.10f,-.65f),new Vector3(.40f,2.60f,0),carcass);
  Box("Lateral",f,new Vector3(-.40f,0,-.65f),new Vector3(-.38f,2.10f,0),carcass);Box("Lateral",f,new Vector3(.38f,0,-.65f),new Vector3(.40f,2.10f,0),carcass);
  Box("Interior refrigerador",f,new Vector3(-.38f,.10f,-.65f),new Vector3(.38f,2.10f,-.62f),white,false);
  for(int shelf=0;shelf<4;shelf++)Box("Estante",f,new Vector3(-.37f,.55f+shelf*.38f,-.60f),new Vector3(.37f,.565f+shelf*.38f,-.08f),glass,false);
  Box("Cajón de verduras",f,new Vector3(-.36f,.12f,-.60f),new Vector3(.36f,.40f,-.10f),frosted,false);
  var fridgePivot=Group("Bisagra refrigeradora",f,new Vector3(.40f,0,0));Box("Puerta refrigeradora",fridgePivot.transform,new Vector3(-.798f,.11f,0),new Vector3(-.002f,2.09f,.035f),fronts);Box("Tirador",fridgePivot.transform,new Vector3(-.74f,.85f,.035f),new Vector3(-.72f,1.55f,.06f),dark,false);
  var fridgeAction=Action(fridge,InteractionKind.Door,"Refrigeradora · abrir");fridgeAction.movingPart=fridgePivot.transform;fridgeAction.openEuler=new Vector3(0,100,0);
  // Island with a waterfall quartz top and an overhang for three stools.
  Box("Isla · zócalo",p,new Vector3(-4.15f,0,2.24f),new Vector3(-2.51f,.10f,2.77f),carcass,false);Box("Isla · cuerpo",p,new Vector3(-4.21f,.10f,2.18f),new Vector3(-2.45f,.86f,2.83f),carcass);
  for(int k=0;k<3;k++)Box("Frente isla",p,new Vector3(-4.21f+k*.5867f+.002f,.12f,2.83f),new Vector3(-4.21f+(k+1)*.5867f-.002f,.80f,2.85f),fronts,false);
  Box("Isla · cubierta",p,new Vector3(-4.25f,.86f,1.88f),new Vector3(-2.41f,.90f,2.85f),quartz);Box("Isla · costado",p,new Vector3(-4.25f,0,1.88f),new Vector3(-4.21f,.86f,2.85f),quartz);Box("Isla · costado",p,new Vector3(-2.45f,0,1.88f),new Vector3(-2.41f,.86f,2.85f),quartz);
  foreach(var x in new[]{-3.85f,-3.33f,-2.81f})Furn("bar_stool",p,new Vector3(x,F,1.62f),0);
  islandPendant=Furn("pendant_globes",p,new Vector3(-3.33f,2.60f-Height("pendant_globes"),2.36f),0,false);
  Furn("plant_small",p,new Vector3(-2.72f,.90f,2.62f),0,false);
  var blender=Furn("kitchen_blender",p,new Vector3(-3.62f,.90f,4.25f),180);var rotor=Group("Cuchillas",p,new Vector3(-3.62f,1.07f,4.25f));rotor.transform.localRotation=Quaternion.Euler(-90,0,0);
  Shape("Cuchilla",rotor.transform,Vector3.zero,new Vector3(.075f,.012f,.004f),steel,PrimitiveType.Cube,false);Shape("Cuchilla",rotor.transform,Vector3.zero,new Vector3(.012f,.075f,.004f),steel,PrimitiveType.Cube,false);Shape("Contenido de licuadora",rotor.transform,new Vector3(0,0,.05f),new Vector3(.09f,.09f,.07f),terra,PrimitiveType.Sphere,false);
  var bl=Action(blender,InteractionKind.Appliance,"Licuadora · encender");bl.movingPart=rotor.transform;
 }
 static void Bathroom(Transform p){
  // 2.2 x 3.65 m: vanity and toilet on the west wall, walk-in shower across the far end, door swing kept clear.
  Box("Mueble de lavamanos",p,new Vector3(-1.105f,.10f,1.40f),new Vector3(-.625f,.76f,2.30f),carcass);Box("Zócalo lavamanos",p,new Vector3(-1.105f,FW,1.44f),new Vector3(-.665f,.10f,2.26f),carcass,false);
  for(int k=0;k<2;k++)Box("Cajón lavamanos",p,new Vector3(-.625f,.12f+k*.32f,1.402f),new Vector3(-.605f,.42f+k*.32f,2.298f),wood,false);
  Box("Cubierta lavamanos",p,new Vector3(-1.105f,.76f,1.38f),new Vector3(-.605f,.79f,2.32f),quartz);
  Furn("vessel_sink",p,new Vector3(-.84f,.79f,1.85f),90,false);
  Furn("faucet_bath",p,new Vector3(-1.105f+Depth("faucet_bath")/2+.01f,.79f,1.85f),90,false);
  var mirror=Furn("mirror_frame",p,new Vector3(-1.105f+Depth("mirror_frame")/2,1.17f,1.85f),90,false);
  Mirror(p,new Vector3(-1.105f+Depth("mirror_frame")+.003f,1.17f+Height("mirror_frame")/2,1.85f),90,new Vector2(.53f,.83f));
  bathMirrorLight=Box("Luz de espejo",p,new Vector3(-1.10f,2.12f,1.60f),new Vector3(-1.06f,2.15f,2.10f),glow,false).GetComponent<Renderer>();
  Box("Revestimiento",p,new Vector3(-1.105f,FW,.8925f),new Vector3(-1.097f,1.20f,3.45f),tile,false);
  Furn("toilet",p,new Vector3(-1.105f+Depth("toilet")/2,FW,2.85f),90);
  Box("Pulsador",p,new Vector3(-1.097f,.98f,2.74f),new Vector3(-1.085f,1.13f,2.96f),steel,false);
  Shape("Portarrollos",p,new Vector3(-1.07f,.70f,3.20f),new Vector3(.03f,.11f,.03f),steel,PrimitiveType.Cylinder,false).transform.localRotation=Quaternion.Euler(0,0,90);
  // Shower: tiled walls, raised tray, fixed glass panel with a 0.9 m entry, rain head.
  Box("Plato de ducha",p,new Vector3(-1.105f,0,3.45f),new Vector3(1.105f,.03f,4.5475f),tileDark).AddComponent<Walkable>();
  Box("Desagüe lineal",p,new Vector3(-.9f,.03f,4.42f),new Vector3(.9f,.032f,4.47f),steel,false);
  Box("Azulejo ducha",p,new Vector3(-1.105f,.03f,3.45f),new Vector3(-1.097f,2.40f,4.5475f),tile,false);Box("Azulejo ducha",p,new Vector3(1.097f,.03f,3.45f),new Vector3(1.105f,2.40f,4.5475f),tile,false);
  Box("Azulejo ducha",p,new Vector3(-1.105f,.03f,4.539f),new Vector3(1.105f,1.70f,4.5475f),tile,false);Box("Azulejo ducha",p,new Vector3(-1.105f,2.10f,4.539f),new Vector3(1.105f,2.40f,4.5475f),tile,false);
  Box("Azulejo ducha",p,new Vector3(-1.105f,1.70f,4.539f),new Vector3(-.72f,2.10f,4.5475f),tile,false);Box("Azulejo ducha",p,new Vector3(.93f,1.70f,4.539f),new Vector3(1.105f,2.10f,4.5475f),tile,false);
  Box("Mampara",p,new Vector3(-1.105f,.03f,3.445f),new Vector3(.20f,2.0f,3.455f),glass);Box("Perfil mampara",p,new Vector3(-1.105f,1.98f,3.44f),new Vector3(.20f,2.0f,3.46f),aluminium,false);Box("Perfil mampara",p,new Vector3(.18f,.03f,3.44f),new Vector3(.20f,2.0f,3.46f),aluminium,false);
  // Rain head and mixer on the west wall, the same wall as the vanity and mirror.
  Box("Brazo de ducha",p,new Vector3(-1.097f,2.16f,3.99f),new Vector3(-.62f,2.18f,4.01f),aluminium,false);Box("Regadera",p,new Vector3(-.75f,2.14f,3.85f),new Vector3(-.45f,2.155f,4.15f),aluminium,false);
  Shape("Mezcladora",p,new Vector3(-1.095f,1.10f,4.0f),new Vector3(.14f,.008f,.14f),aluminium,PrimitiveType.Cylinder,false).transform.localRotation=Quaternion.Euler(0,0,90);
  Box("Palanca mezcladora",p,new Vector3(-1.09f,1.095f,3.96f),new Vector3(-1.05f,1.105f,4.04f),steel,false);
  Box("Toallero",p,new Vector3(1.085f,1.25f,2.25f),new Vector3(1.10f,1.27f,2.85f),steel,false);Box("Toalla",p,new Vector3(1.06f,.85f,2.30f),new Vector3(1.085f,1.27f,2.80f),linen,false);
  Box("Alfombra de baño",p,new Vector3(-.40f,FW,1.60f),new Vector3(.30f,FW+.01f,2.10f),linen,false);
 }
 static void MasterBedroom(Transform p,Material accent){
  // Bed against the windowless east wall, a 3.7 m closet on the interior wall, desk beside the window, TV opposite the bed.
  Furn("rug_bedroom",p,new Vector3(3.9f,FW,-4.3f),-90,false);
  Furn("bed_master",p,new Vector3(5.95f-Depth("bed_master")/2,FW,-4.3f),-90);
  foreach(var z in new[]{-5.33f,-3.27f}){Furn("nightstand_master",p,new Vector3(5.95f-Depth("nightstand_master")/2,FW,z),-90);Furn("table_lamp",p,new Vector3(5.75f,FW+Height("nightstand_master"),z),-90,false);}
  Furn("bed_bench",p,new Vector3(5.95f-Depth("bed_master")-Depth("bed_bench")/2-.05f,FW,-4.3f),-90);
  Furn("art_abstract",p,new Vector3(5.95f-Depth("art_abstract")/2,1.30f,-4.3f),-90,false);
  foreach(var x in new[]{2.27f,4.10f})Furn("wardrobe_master",p,new Vector3(x,FW,-1.1475f-Depth("wardrobe_master")/2),180);
  Box("Remate de clóset",p,new Vector3(1.355f,2.02f,-1.1475f-Depth("wardrobe_master")),new Vector3(5.015f,2.60f,-1.1475f),plaster);
  Furn("desk_master",p,new Vector3(-.34f+Depth("desk_master")/2,FW,-6.3f),90);Furn("desk_chair_master",p,new Vector3(.62f,FW,-6.3f),-90);
  Laptop(p,new Vector3(-.02f,FW+Height("desk_master"),-6.25f),90);Furn("table_lamp_globe",p,new Vector3(-.18f,FW+Height("desk_master"),-6.78f),90,false);
  TV(p,new Vector3(-.305f,1.40f,-4.3f),90,1.25f);
  Furn("armchair",p,new Vector3(5.25f,FW,-6.75f),-45);Furn("plant_floor",p,new Vector3(.80f,FW,-7.12f),0);
 }
 static void GuestBedroom(Transform p){
  // Window wall kept clear; wardrobe on the wall shared with the master bedroom, desk in the corner beside the window.
  Furn("rug_bedroom",p,new Vector3(3.6f,FW,1.85f),-90,false);
  Furn("bed_guest",p,new Vector3(5.95f-Depth("bed_guest")/2,FW,1.85f),-90);
  foreach(var z in new[]{.76f,2.94f}){Furn("nightstand_guest",p,new Vector3(5.95f-Depth("nightstand_guest")/2,FW,z),-90);Furn("table_lamp_globe",p,new Vector3(5.75f,FW+Height("nightstand_guest"),z),-90,false);}
  Furn("wardrobe_guest",p,new Vector3(4.4f,FW,-.8925f+Depth("wardrobe_guest")/2),0);
  Furn("desk_guest",p,new Vector3(1.36f+Depth("desk_guest")/2,FW,3.5f),90);Furn("desk_chair_guest",p,new Vector3(2.15f,FW,3.5f),-90);
  Furn("plant_small",p,new Vector3(1.55f,FW+Height("desk_guest"),3.85f),0,false);Laptop(p,new Vector3(1.62f,FW+Height("desk_guest"),3.45f),90);
  Furn("art_black",p,new Vector3(1.36f+Depth("art_black")/2,1.30f,3.5f),90,false);
  TV(p,new Vector3(1.395f,1.40f,1.85f),90,1.10f);
 }
 static void Laundry(Transform p){
  // Large-capacity washer and dryer (0.70 x 1.00 m) under a utility counter, open shelves above.
  for(int k=0;k<2;k++){
   float z=5.22f+k*.74f;var unit=Furn("washer",p,new Vector3(-5.95f+Depth("washer")/2,F,z),90);
   var drum=Group("Tambor",p,new Vector3(-5.95f+Depth("washer")-.03f,F+.48f,z));drum.transform.localRotation=Quaternion.Euler(0,90,0);
   Shape("Tambor",drum.transform,Vector3.zero,new Vector3(.40f,.005f,.40f),dark,PrimitiveType.Cylinder,false).transform.localRotation=Quaternion.Euler(90,0,0);Shape("Paleta",drum.transform,new Vector3(0,0,.01f),new Vector3(.05f,.30f,.01f),steel,PrimitiveType.Cube,false);
   Action(unit,InteractionKind.Appliance,k==0?"Lavadora · encender":"Secadora · encender").movingPart=drum.transform;
  }
  Box("Encimera de lavandería",p,new Vector3(-5.95f,1.005f,4.84f),new Vector3(-5.16f,1.045f,6.34f),quartz);
  for(int k=0;k<2;k++)Box("Repisa",p,new Vector3(-5.95f,1.65f+k*.40f,4.84f),new Vector3(-5.63f,1.68f+k*.40f,6.34f),wood);
  for(int k=0;k<3;k++)Box("Canasta",p,new Vector3(-5.92f,1.68f,4.95f+k*.46f),new Vector3(-5.66f,1.90f,5.33f+k*.46f),linen,false);
 }
 static void Terrace(Transform p,int level){
  Furn("terrace_set",p,new Vector3(2.3f,F,6.25f),90);
  Furn("plant_floor",p,new Vector3(5.55f,F,5.3f),0);Furn("plant_floor",p,new Vector3(-.55f,F,5.3f),0);
  if(level==1)Furn("lounge_chair",p,new Vector3(4.6f,F,6.5f),20);
  // Wall sconces on the bedroom facade light the terrace after dusk (garden-controlled, not on a switch).
  foreach(var x in new[]{1.9f,5.5f}){Furn("wall_sconce",p,new Vector3(x,2.02f,4.8025f+Depth("wall_sconce")/2),0,false);var l=Group("Aplique de terraza",p,new Vector3(x,2.12f,5.05f)).AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.78f,.52f);l.intensity=1.3f;l.range=4.5f;l.shadows=LightShadows.None;garden.Add(l);}
 }
 static void Laptop(Transform p,Vector3 pos,float facing){var g=Group("Portátil",p,pos);g.transform.localRotation=Quaternion.Euler(0,facing,0);Box("Base portátil",g.transform,new Vector3(-.16f,0,-.11f),new Vector3(.16f,.015f,.11f),aluminium,false);var lid=Group("Pantalla portátil",g.transform,new Vector3(0,.015f,-.11f));lid.transform.localRotation=Quaternion.Euler(-15,0,0);Box("Tapa",lid.transform,new Vector3(-.16f,0,-.008f),new Vector3(.16f,.21f,0),aluminium,false);Box("Pantalla",lid.transform,new Vector3(-.15f,.01f,0),new Vector3(.15f,.20f,.001f),glass,false);}
 // hinge: hinge-side corner on the wall centre line; along: direction from hinge to latch; swing: side the leaf opens towards.
 static void Door(Transform p,string name,Vector3 hinge,float width,Vector3 along,Vector3 swing,Material mat,float wall=.255f){
  float yaw=Mathf.Atan2(-along.z,along.x)*Mathf.Rad2Deg;var g=Group(name,p,hinge);g.transform.localRotation=Quaternion.Euler(0,yaw,0);
  // A positive turn swings the leaf towards the frame's local -Z.
  float sign=Vector3.Dot(swing,Quaternion.Euler(0,yaw,0)*Vector3.back)>0?1:-1;
  // The leaf hinges on the wall face it opens towards, 3 cm inside the jamb, and stops at 90°: it never enters the side wall.
  var pivot=Group("Bisagra",g.transform,new Vector3(.03f,0,-sign*(wall/2-.03f)));float leaf=width-.07f;
  Shape("Hoja",pivot.transform,new Vector3(leaf/2,1.045f,0),new Vector3(leaf,2.05f,.04f),mat);
  for(int side=-1;side<=1;side+=2)Shape("Manilla",pivot.transform,new Vector3(leaf-.09f,1.0f,side*.04f),new Vector3(.14f,.022f,.022f),aluminium);
  for(int side=0;side<2;side++)Shape("Marco",g.transform,new Vector3(side*width,1.05f,0),new Vector3(.04f,2.10f,wall+.02f),aluminium);
  Shape("Dintel",g.transform,new Vector3(width/2,2.08f,0),new Vector3(width+.04f,.04f,wall+.02f),aluminium);
  Shape("Umbral",g.transform,new Vector3(width/2,F/2+.0015f,0),new Vector3(width,F+.003f,wall),stone).AddComponent<Walkable>();
  var a=Action(g,InteractionKind.Door,name);a.movingPart=pivot.transform;a.openEuler=new Vector3(0,sign*90,0);
 }
 // center on the wall centre line; facing points into the room that holds the blind.
 static void Window(Transform p,Vector3 center,float width,float height,float facing,bool blind=true,bool privacy=false){
  var g=Group("Ventana",p,center);g.transform.localRotation=Quaternion.Euler(0,facing,0);var t=g.transform;
  Shape("Marco inferior",t,new Vector3(0,-height/2+.02f,0),new Vector3(width,.04f,.08f),aluminium);Shape("Marco superior",t,new Vector3(0,height/2-.02f,0),new Vector3(width,.04f,.08f),aluminium);
  for(int s=-1;s<=1;s+=2)Shape("Jamba",t,new Vector3(s*(width/2-.02f),0,0),new Vector3(.04f,height,.08f),aluminium);
  int panes=Mathf.Max(1,Mathf.RoundToInt(width/1.3f));for(int k=1;k<panes;k++)Shape("Montante",t,new Vector3(-width/2+k*width/panes,0,0),new Vector3(.035f,height,.06f),aluminium);
  Shape("Vidrio",t,Vector3.zero,new Vector3(width-.06f,height-.06f,.012f),privacy?frosted:glass);
  Shape("Alféizar",t,new Vector3(0,-height/2-.015f,.15f),new Vector3(width+.04f,.03f,.06f),quartz,PrimitiveType.Cube,false);
  if(!blind)return;
  var slats=Group("Persiana plegable",t,new Vector3(0,height/2-.03f,.17f));for(int i=0;i<12;i++)Shape("Lama",slats.transform,new Vector3(0,-i*height/12,0),new Vector3(width-.06f,.040f,.06f),cream,PrimitiveType.Cube,false);
  Shape("Cabezal persiana",t,new Vector3(0,height/2,.17f),new Vector3(width,.05f,.07f),aluminium,PrimitiveType.Cube,false);
  var pull=Shape("Control persiana",t,new Vector3(width/2-.16f,-.24f,.24f),new Vector3(.05f,.18f,.05f),brass);pull.layer=9;pull.GetComponent<BoxCollider>().size=new Vector3(1.8f,1.3f,1.6f);var a=Action(pull,InteractionKind.Blind,"Persiana · plegar/desplegar");a.movingPart=slats.transform;a.active=true;
 }
 static (Light light,Renderer panel) RoomLight(Transform p,Vector3 pos,float range=4.8f,float intensity=2.4f){var panel=Shape("Panel LED",p,pos,new Vector3(.60f,.03f,.60f),glow,PrimitiveType.Cube,false).GetComponent<Renderer>();dynamicRenderers.Add(panel);var g=Group("Luz regulable",p,pos-Vector3.up*.15f);var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.90f,.78f);l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;return (l,panel);}  // soft point light: spot cones and low-resolution shadows drew hard cuts
 static Light PendantLight(Transform p,Vector3 pos){var g=Group("Luz colgante",p,pos);var l=g.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.80f,.58f);l.intensity=2.4f;l.range=4.5f;l.shadows=LightShadows.None;return l;}
 // Pendant globes glow through their own albedo, so only the white glass lights up.
 static Renderer[] PendantGlow(GameObject pendant){
  var source=ModernMaterials("pendant_globes")[0];string path=Root+"Materials/Modern/pendant_globes_glow.mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
  if(!m){m=new Material(source);AssetDatabase.CreateAsset(m,path);}else m.CopyPropertiesFromMaterial(source);
  m.EnableKeyword("_EMISSION");m.SetTexture("_EmissionMap",source.GetTexture("_BaseMap"));m.SetColor("_EmissionColor",new Color(.002f,.002f,.002f));m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
  var renderers=pendant.GetComponentsInChildren<Renderer>();foreach(var r in renderers){r.sharedMaterial=m;dynamicRenderers.Add(r);}return renderers;
 }
 // Two-gang wall plate on the wall face: rocker (on/off) above, dimmer knob below. facing points out of the wall.
 static void Switch(Transform p,Vector3 pos,float facing,string room,Light[] lights,Renderer[] glows){
  var g=Group("Interruptor · "+room,p,pos);g.transform.localRotation=Quaternion.Euler(0,facing,0);var t=g.transform;
  Furn("switch_plate",t,new Vector3(0,-.075f,Depth("switch_plate")/2),0,false);
  var circuit=g.AddComponent<LightCircuit>();circuit.lights=lights;circuit.glows=glows.Where(r=>r).ToArray();foreach(var r in circuit.glows)dynamicRenderers.Add(r);
  var rocker=Group("Tecla",t,new Vector3(0,.035f,.009f));Furn("switch_rocker",rocker.transform,new Vector3(0,-.025f,Depth("switch_rocker")/2),0,false);
  var c=rocker.AddComponent<BoxCollider>();c.center=new Vector3(0,0,.006f);c.size=new Vector3(.05f,.06f,.03f);
  var a=Action(rocker,InteractionKind.Light,"Luz · "+room);a.circuit=circuit;a.movingPart=rocker.transform;a.parameter=0;
  var knob=Group("Perilla",t,new Vector3(0,-.04f,.009f));Furn("dimmer_knob",knob.transform,new Vector3(0,-.017f,Depth("dimmer_knob")/2),0,false);
  knob.AddComponent<SphereCollider>().radius=.025f;
  var d=Action(knob,InteractionKind.Light,"Intensidad · "+room);d.circuit=circuit;d.movingPart=knob.transform;d.parameter=1;
 }
 // Wall-mounted TV; facing is the direction the screen looks.
 static void TV(Transform p,Vector3 pos,float facing,float width){var g=Group("TV interactivo",p,pos);g.transform.localRotation=Quaternion.Euler(0,facing+180,0);Shape("Marco TV",g.transform,Vector3.zero,new Vector3(width,width*.575f,.045f),dark);var screen=Shape("Pantalla",g.transform,new Vector3(0,0,-.024f),new Vector3(width*.97f,width*.55f,1),dark,PrimitiveType.Quad,false);var rt=new RenderTexture(640,360,0);rt.name="TV "+(++renderTargets).ToString("D2");AssetDatabase.CreateAsset(rt,Root+"Generated/"+rt.name+".renderTexture");var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetTexture("_BaseMap",rt);AssetDatabase.CreateAsset(m,Root+"Generated/"+rt.name+".mat");screen.GetComponent<Renderer>().sharedMaterial=m;
  var video=g.AddComponent<VideoPlayer>();video.clip=AssetDatabase.LoadAssetAtPath<VideoClip>(Root+"Audio/tvVideo.webm");video.renderMode=VideoRenderMode.RenderTexture;video.targetTexture=rt;video.isLooping=true;video.playOnAwake=false;video.audioOutputMode=VideoAudioOutputMode.None;
  var a=Action(g,InteractionKind.Television,"Televisor · reproducir/pausar");a.video=video;a.indicator=screen.GetComponent<Renderer>();a.indicator.enabled=false;
 }
 // Mirror: a fixed camera on the glass looks straight out, so the reflection shows what faces the mirror.
 static void Mirror(Transform p,Vector3 pos,float facing,Vector2 size){
  var g=Group("Espejo",p,pos);g.transform.localRotation=Quaternion.Euler(0,facing+180,0);var s=Shape("Reflejo",g.transform,Vector3.zero,new Vector3(size.x,size.y,1),white,PrimitiveType.Quad,false);
  var v=g.AddComponent<LiveView>();v.mirror=true;v.surface=s.GetComponent<Renderer>();v.viewCamera=ViewCamera("Reflejo",v.surface,new Vector2Int(208,320),true);
  var cam=v.viewCamera.transform;cam.SetParent(g.transform,false);cam.localPosition=new Vector3(0,0,-.04f);cam.localRotation=Quaternion.Euler(0,180,0);v.viewCamera.fieldOfView=64;
 }
 static Camera ViewCamera(string name,Renderer screen,Vector2Int size,bool mirror){var cam=new GameObject(name+" Camera").AddComponent<Camera>();cam.enabled=false;cam.nearClipPlane=.05f;cam.farClipPlane=40;cam.stereoTargetEye=StereoTargetEyeMask.None;cam.cullingMask=~((1<<2)|(1<<9)|(1<<10));var data=cam.GetUniversalAdditionalCameraData();data.allowXRRendering=false;data.renderShadows=false;var rt=new RenderTexture(size.x,size.y,16);rt.name=name+" "+(++renderTargets).ToString("D2");AssetDatabase.CreateAsset(rt,Root+"Generated/"+rt.name+".renderTexture");cam.targetTexture=rt;var mat=new Material(Shader.Find("Universal Render Pipeline/Unlit"));mat.SetTexture("_BaseMap",rt);if(mirror){mat.SetTextureScale("_BaseMap",new Vector2(-1,1));mat.SetTextureOffset("_BaseMap",new Vector2(1,0));}AssetDatabase.CreateAsset(mat,Root+"Generated/"+rt.name+".mat");screen.sharedMaterial=mat;return cam;}
 static void Stop(Transform p,Vector3 pos,float yaw,string description){var g=Group("Estación · "+description,p,pos);g.transform.localRotation=Quaternion.Euler(0,yaw,0);stops.Add(g.transform);descriptions.Add(description);}
 static void Garden(){
  var p=Group("JARDÍN COMPARTIDO · Fuente y descanso").transform;
  Floor("Plaza central",p,new Vector3(0,0,0),new Vector3(9,.08f,7.2f),stone);
  Floor("Unión de patios",p,new Vector3(0,.015f,0),new Vector3(2.3f,.09f,18.8f),cream);
  Floor("Paso a camino oeste",p,new Vector3(-7.05f,0,0),new Vector3(5.1f,.08f,1.4f),stone);
  Shape("Base fuente",p,new Vector3(0,.15f,0),new Vector3(2.8f,.16f,2.8f),dark,PrimitiveType.Cylinder);
  Shape("Agua del estanque",p,new Vector3(0,.31f,0),new Vector3(2.50f,.025f,2.50f),water,PrimitiveType.Cylinder,false);
  for(int i=0;i<32;i++){float a=i*Mathf.PI*2/32;var rim=Shape("Borde de piedra",p,new Vector3(Mathf.Sin(a)*1.35f,.30f,Mathf.Cos(a)*1.35f),new Vector3(.29f,.31f,.23f),stone);rim.transform.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);}
  Shape("Columna fuente",p,new Vector3(0,.68f,0),new Vector3(.34f,.48f,.34f),stone,PrimitiveType.Cylinder);Shape("Plato superior",p,new Vector3(0,1.13f,0),new Vector3(1.07f,.075f,1.07f),stone,PrimitiveType.Cylinder);
  Shape("Agua del plato",p,new Vector3(0,1.17f,0),new Vector3(.95f,.01f,.95f),water,PrimitiveType.Cylinder,false);
  // Recorded fountain, audible only near the plaza.
  var audio=Group("Sonido de fuente",p,new Vector3(0,.8f,0)).AddComponent<AudioSource>();audio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/fountain_water.ogg");audio.loop=true;audio.playOnAwake=true;audio.spatialBlend=1;audio.volume=.55f;audio.rolloffMode=AudioRolloffMode.Linear;audio.minDistance=1.5f;audio.maxDistance=11;audio.dopplerLevel=0;
  var soil=Mat("Tierra de jardinera",new Color(.12f,.09f,.065f));
  for(int side=-1;side<=1;side+=2)for(int z=-1;z<=1;z+=2){
   Vector3 at=new Vector3(side*3.5f,0,z*2.7f);
   Shape("Jardinera",p,at+Vector3.up*.20f,new Vector3(1.35f,.4f,.9f),stone);
   Shape("Tierra",p,at+Vector3.up*.402f,new Vector3(1.23f,.018f,.78f),soil,PrimitiveType.Cube,false);
   // Quaternius flowers (CC0): a tulip group in the middle, single tulips and lilies around it, violets at the edge.
   int bed=(side+1)+(z+1)/2;
   Veg("veg_flower_group",p,at+new Vector3(0,.411f,0),.46f,bed*70);
   foreach(var (dx,dz,n) in new[]{(-.42f,-.2f,"veg_flower_pink"),(.42f,.2f,"veg_flower_pink"),(.42f,-.22f,"veg_flower_yellow"),(-.42f,.22f,"veg_flower_yellow")})Veg(n,p,at+new Vector3(dx,.411f,dz),.36f+((int)(dx*10+dz*7+bed)&3)*.03f,bed*40+dx*200);
   foreach(var dx in new[]{-.18f,.2f})Veg("veg_violets",p,at+new Vector3(dx,.411f,z*.27f),.09f,bed*33+dx*300);
  }
  // Pergola rest area in the east garden, between the plaza and the side path.
  Floor("Deck del descanso",p,new Vector3(7.3f,.07f,0),new Vector3(4.2f,.12f,5),deck);
  for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)Shape("Pilar pérgola",p,new Vector3(7.3f+x*1.85f,1.5f,z*2.25f),new Vector3(.14f,3,.14f),wood);
  for(int i=0;i<12;i++)Shape("Listón pérgola",p,new Vector3(7.3f,3.02f,-2.4f+i*.44f),new Vector3(4.1f,.16f,.12f),wood);
  Furn("lounge_chair",p,new Vector3(8.35f,.13f,-1.15f),-110);Furn("lounge_chair",p,new Vector3(8.35f,.13f,1.15f),-70);Furn("lounge_table",p,new Vector3(7.75f,.13f,0),0);Furn("plant_floor",p,new Vector3(5.75f,.13f,2.0f),0);
  var lantern=Mat("Luz exterior",new Color(.95f,.93f,.88f));lantern.EnableKeyword("_EMISSION");lantern.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;lantern.SetColor("_EmissionColor",new Color(.002f,.002f,.002f));outdoorGlow.Add(lantern);
  foreach(var z in new[]{-1.1f,1.1f}){Shape("Farol de pérgola",p,new Vector3(7.3f,2.7f,z),new Vector3(.22f,.12f,.22f),lantern,PrimitiveType.Cylinder,false);Shape("Cable",p,new Vector3(7.3f,2.86f,z),new Vector3(.01f,.2f,.01f),dark,PrimitiveType.Cube,false);GardenLight(p,new Vector3(7.3f,2.55f,z),1.1f,4);}
  // West bench facing the fountain.
  Furn("garden_bench",p,new Vector3(-3.95f,.04f,0),90);
  // Lamp posts beside the side paths and bollards along the walk between the two patios.
  for(int side=-1;side<=1;side+=2)for(int z=-19;z<=19;z+=19){var at=new Vector3(side*11.7f,0,z);Shape("Poste de luz",p,at+Vector3.up*1.65f,new Vector3(.09f,3.3f,.09f),dark);Shape("Farol",p,at+Vector3.up*3.22f,new Vector3(.42f,.13f,.42f),lantern,PrimitiveType.Cylinder,false);GardenLight(p,at+Vector3.up*3.05f,2,8);}
  foreach(var z in new[]{-8.2f,-5.2f,5.2f,8.2f})foreach(var x in new[]{-1.55f,1.55f})Bollard(p,new Vector3(x,0,z));
  GardenPlants(p);
  Stop(null,new Vector3(2.35f,.12f,-2f),-45,"Fuente central · patios conectados y descanso bajo pérgola");
 }
 // Vegetation scaled to a target height; small plants cast no shadows.
 static GameObject Veg(string name,Transform p,Vector3 pos,float height,float yaw){var g=Furn(name,p,pos,yaw,false);g.transform.localScale=Vector3.one*(height/Height(name));foreach(var r in g.GetComponentsInChildren<Renderer>())r.shadowCastingMode=height<.7f?ShadowCastingMode.Off:ShadowCastingMode.On;return g;}
 // Shared garden planting: flowering shrubs along the side walls, low hedges at the edge of each private patio,
 // shrubs at the pergola, and tufts of grass and ferns across the lawn (kept off paths, plaza and deck).
 static void GardenPlants(Transform p){
  var rng=new System.Random(11);float R()=>(float)rng.NextDouble();
  string[] shrubs={"veg_bush_flowers","veg_bush","veg_bush_berries"};int k=0;
  for(int side=-1;side<=1;side+=2)for(float z=-33;z<=33;z+=6){if(Mathf.Abs(Mathf.Abs(z)-19)<1.5f)continue;var n=shrubs[k++%3];Veg(n,p,new Vector3(side*(13.4f-R()*.5f),0,z+R()*2-1),n=="veg_bush"?1.05f:.9f+R()*.25f,R()*360);}
  for(int s=-1;s<=1;s+=2)foreach(var x in new[]{-8.4f,-7.2f,-6.0f,-4.8f,-3.6f,-2.4f,2.4f,3.6f})Veg("veg_hedge",p,new Vector3(x,0,s*8.95f),.62f,s>0?0:180);
  foreach(var at in new[]{new Vector3(4.9f,0,3.1f),new Vector3(9.7f,0,3.1f),new Vector3(4.9f,0,-3.1f),new Vector3(9.7f,0,-3.1f)})Veg(k++%2==0?"veg_bush_flowers":"veg_bush_berries",p,at,.85f,R()*360);
  bool Clear(Vector3 q)=>!(Mathf.Abs(q.x)<4.9f&&Mathf.Abs(q.z)<4f)&&Mathf.Abs(q.x)>1.6f&&!(q.x>4.7f&&q.x<9.8f&&Mathf.Abs(q.z)<3.2f)&&!(Mathf.Abs(q.x)>9.3f&&Mathf.Abs(q.x)<11.3f)&&Mathf.Abs(q.x)<14.1f&&!(Mathf.Abs(q.x)>11.3f&&Mathf.Abs(Mathf.Abs(q.z)-19)<1f)&&(Mathf.Abs(q.z)<8.4f||Mathf.Abs(q.x)>11.3f)&&!(q.x<-6f&&Mathf.Abs(q.z)<1.2f);
  int placed=0;for(int i=0;i<600&&placed<110;i++){var q=new Vector3(R()*28-14,0,R()*56-28);if(!Clear(q))continue;placed++;
   float roll=R();if(roll<.45f)Veg("veg_grass",p,q,.28f+R()*.14f,R()*360);else if(roll<.75f)Veg("veg_tall_grass",p,q,.42f+R()*.2f,R()*360);else if(roll<.9f)Veg("veg_fern",p,q,.38f+R()*.15f,R()*360);else Veg("veg_violets",p,q,.08f,R()*360);}
 }
 static void GardenLight(Transform p,Vector3 pos,float intensity,float range){var l=Group("Luz de jardín",p,pos).AddComponent<Light>();l.color=new Color(1,.76f,.47f);l.intensity=intensity;l.range=range;l.type=LightType.Point;l.shadows=LightShadows.None;l.renderingLayerMask=1;garden.Add(l);}
 // Minecraft clouds: a periodic field of 12 × 12 m cells, 4 m thick, 72 m up, built as 8 × 8-cell tiles that drift
 // together with the wind and wrap seamlessly (HouseEnvironment). Shapes come from two octaves of tiling value noise.
 const int CloudField=40,CloudTile=8;const float CloudCell=12,CloudThickness=4,CloudHeight=72;
 static void Sky(){
  var root=Group("Cielo · nubes Minecraft");env.clouds=root.transform;env.cloudField=CloudField*CloudCell;
  var rng=new System.Random(37);
  float[,] Lattice(int n){var l=new float[n,n];for(int i=0;i<n;i++)for(int j=0;j<n;j++)l[i,j]=(float)rng.NextDouble();return l;}
  float Noise(float[,] l,float x,float y){int n=l.GetLength(0);float fx=x*n/CloudField,fy=y*n/CloudField;int x0=Mathf.FloorToInt(fx),y0=Mathf.FloorToInt(fy);float tx=Mathf.SmoothStep(0,1,fx-x0),ty=Mathf.SmoothStep(0,1,fy-y0);
   float L(int a,int b)=>l[((a%n)+n)%n,((b%n)+n)%n];return Mathf.Lerp(Mathf.Lerp(L(x0,y0),L(x0+1,y0),tx),Mathf.Lerp(L(x0,y0+1),L(x0+1,y0+1),tx),ty);}
  var coarse=Lattice(8);var fine=Lattice(20);var filled=new bool[CloudField,CloudField];
  for(int x=0;x<CloudField;x++)for(int z=0;z<CloudField;z++)filled[x,z]=Noise(coarse,x,z)*.68f+Noise(fine,x,z)*.32f>.585f;
  bool Filled(int x,int z)=>filled[((x%CloudField)+CloudField)%CloudField,((z%CloudField)+CloudField)%CloudField];
  for(int tx=0;tx<CloudField/CloudTile;tx++)for(int tz=0;tz<CloudField/CloudTile;tz++){
   var vertices=new List<Vector3>();var normals=new List<Vector3>();var triangles=new List<int>();
   void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 n){if(Vector3.Dot(Vector3.Cross(b-a,c-a),n)<0){var t=b;b=d;d=t;}int i=vertices.Count;vertices.AddRange(new[]{a,b,c,d});normals.AddRange(new[]{n,n,n,n});triangles.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});}
   for(int cx=0;cx<CloudTile;cx++)for(int cz=0;cz<CloudTile;cz++){int x=tx*CloudTile+cx,z=tz*CloudTile+cz;if(!filled[x,z])continue;
    float x0=cx*CloudCell,x1=x0+CloudCell,z0=cz*CloudCell,z1=z0+CloudCell,y0=0,y1=CloudThickness;
    Quad(new Vector3(x0,y1,z0),new Vector3(x1,y1,z0),new Vector3(x1,y1,z1),new Vector3(x0,y1,z1),Vector3.up);
    Quad(new Vector3(x0,y0,z0),new Vector3(x1,y0,z0),new Vector3(x1,y0,z1),new Vector3(x0,y0,z1),Vector3.down);
    if(!Filled(x+1,z))Quad(new Vector3(x1,y0,z0),new Vector3(x1,y1,z0),new Vector3(x1,y1,z1),new Vector3(x1,y0,z1),Vector3.right);
    if(!Filled(x-1,z))Quad(new Vector3(x0,y0,z0),new Vector3(x0,y1,z0),new Vector3(x0,y1,z1),new Vector3(x0,y0,z1),Vector3.left);
    if(!Filled(x,z+1))Quad(new Vector3(x0,y0,z1),new Vector3(x1,y0,z1),new Vector3(x1,y1,z1),new Vector3(x0,y1,z1),Vector3.forward);
    if(!Filled(x,z-1))Quad(new Vector3(x0,y0,z0),new Vector3(x1,y0,z0),new Vector3(x1,y1,z0),new Vector3(x0,y1,z0),Vector3.back);}
   if(vertices.Count==0)continue;
   string path=Root+"Generated/Nubes_"+tx+"_"+tz+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
   mesh.Clear();mesh.name="Nubes "+tx+" "+tz;mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(triangles,0);mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
   var g=Group("Nubes "+tx+"·"+tz,root.transform,new Vector3((tx*CloudTile-CloudField/2)*CloudCell,CloudHeight,(tz*CloudTile-CloudField/2)*CloudCell));g.layer=2;
   g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=cloud;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;r.lightProbeUsage=LightProbeUsage.Off;
  }
 }
 static ParticleSystem Particles(string name,Transform p,Vector3 pos,Color color,float count,float life,float size){var g=Group(name,p,pos);var ps=g.AddComponent<ParticleSystem>();var main=ps.main;main.startColor=color;main.startSize=size;main.startLifetime=life;main.maxParticles=1500;var emission=ps.emission;emission.rateOverTime=count;var renderer=g.GetComponent<ParticleSystemRenderer>();var mat=AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/Partículas.mat");if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));mat.SetFloat("_Surface",1);mat.SetFloat("_Blend",0);mat.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);mat.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);mat.SetFloat("_ZWrite",0);mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");mat.renderQueue=3000;AssetDatabase.CreateAsset(mat,Root+"Materials/Partículas.mat");}renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;return ps;}
 static void BuildPlayer(){var root=Group("Visitante · Quest + PC",null,Home);root.transform.rotation=Quaternion.Euler(0,HomeYaw,0);var body=root.AddComponent<CharacterController>();body.radius=.23f;body.height=1.75f;body.center=new Vector3(0,.875f,0);body.stepOffset=.24f;body.skinWidth=.025f;root.layer=2;
  player=root.AddComponent<HousePlayer>();var head=Group("Main Camera",root.transform,new Vector3(0,1.65f,0));head.tag="MainCamera";var cam=head.AddComponent<Camera>();cam.nearClipPlane=.05f;cam.farClipPlane=400;cam.fieldOfView=75;cam.GetUniversalAdditionalCameraData().renderPostProcessing=false;head.AddComponent<AudioListener>();player.head=head.transform;
  player.leftHand=Group("Mano izquierda",root.transform).transform;player.rightHand=Group("Mano derecha",root.transform).transform;
  foreach(var hand in new[]{player.leftHand,player.rightHand}){var g=Shape("Mando",hand,new Vector3(0,0,.025f),new Vector3(.06f,.055f,.13f),dark,PrimitiveType.Capsule,false);g.layer=2;Shape("Punta",hand,new Vector3(0,0,.12f),new Vector3(.018f,.018f,.018f),glow,PrimitiveType.Sphere,false);}
  var pointer=Group("Puntero de interacción");pointer.layer=2;player.pointer=pointer.AddComponent<LineRenderer>();player.pointer.enabled=false;player.pointer.sharedMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));player.pointer.sharedMaterial.color=new Color(.95f,.92f,.78f);AssetDatabase.CreateAsset(player.pointer.sharedMaterial,Root+"Generated/Pointer.mat");player.pointer.startWidth=.0025f;player.pointer.endWidth=.0015f;player.pointer.positionCount=2;player.pointer.useWorldSpace=true;player.pointer.shadowCastingMode=ShadowCastingMode.Off;
  player.teleportMarker=Shape("Destino de teletransporte",null,Vector3.zero,new Vector3(.60f,.018f,.60f),water,PrimitiveType.Cylinder,false).transform;player.teleportMarker.gameObject.SetActive(false);
  // HUD lines: drawn over everything (an object right in front of the face can no longer hide them) and closer to the eyes.
  var hud=new Material(textMaterial){name="HudText"};hud.SetFloat("_ZTest",(float)CompareFunction.Always);hud.renderQueue=4000;AssetDatabase.CreateAsset(hud,Root+"Generated/HudText.mat");
  player.hint=Text("",head.transform,new Vector3(0,-.17f,.85f),.018f,new Color(.75f,1,.90f));env.status=Text("",head.transform,new Vector3(0,-.27f,.9f),.014f,Color.white);
  player.hint.GetComponent<Renderer>().sharedMaterial=hud;env.status.GetComponent<Renderer>().sharedMaterial=hud;
  foreach(var t in root.GetComponentsInChildren<Transform>())t.gameObject.layer=2;root.AddComponent<InteractionPrompts>();
 }
 static void Button(Transform p,string label,Vector3 pos,float width,InteractionKind kind,int arg=0){var g=Group(label,p,pos);Shape("Botón",g.transform,Vector3.zero,new Vector3(width,.21f,.06f),teal);Text(label,g.transform,new Vector3(0,0,-.035f),width<.5f?.034f:.042f,Color.white);var a=Action(g,kind,label);a.parameter=arg;}
 static void BuildMenu(){var menu=Group("Menú inmersivo · ENTRE PATIOS");env.menu=menu;menu.transform.position=player.head.position+player.head.forward*2.3f-Vector3.up*.15f;menu.transform.rotation=Quaternion.LookRotation(player.head.forward);var p=menu.transform;
  Shape("Panel flotante",p,new Vector3(0,0,.08f),new Vector3(2.3f,1.90f,.065f),dark);Shape("Línea de acento",p,new Vector3(-1.07f,0,.035f),new Vector3(.022f,1.68f,.02f),brass,PrimitiveType.Cube,false);
  Text("ENTRE PATIOS",p,new Vector3(0,.70f,0),.115f,new Color(.96f,.86f,.64f));Text("Una visita. Dos formas de habitar.",p,new Vector3(0,.49f,0),.051f,Color.white);
  // Presets jump to a time of day; the clock then keeps running and the songs follow it.
  Button(p,"AMANECER",new Vector3(-.78f,.23f,0),.48f,InteractionKind.Day,0);Button(p,"DÍA",new Vector3(-.26f,.23f,0),.48f,InteractionKind.Day,1);Button(p,"ANOCHECER",new Vector3(.26f,.23f,0),.48f,InteractionKind.Day,2);Button(p,"NOCHE",new Vector3(.78f,.23f,0),.48f,InteractionKind.Day,3);
  Button(p,"LLUVIA",new Vector3(-.70f,-.06f,0),.62f,InteractionKind.Rain);Button(p,"MÚSICA",new Vector3(0,-.06f,0),.62f,InteractionKind.Music);Button(p,"VISTA DRON",new Vector3(.70f,-.06f,0),.62f,InteractionKind.Drone);
  Button(p,"EXPLORAR",new Vector3(0,-.35f,0),1.80f,InteractionKind.Menu);
  foreach(var t in menu.GetComponentsInChildren<Transform>())t.gameObject.layer=9;
  env.tourText=Text("Camina físicamente para explorar",p,new Vector3(0,-.58f,0),.025f,new Color(.73f,.84f,.81f));Text("Gatillo: activar · Grip: jalar · A: menú · B: salir del dron\nPC: WASD · clic der. mirar · E usar · Tab menú · Esc: salir del dron",p,new Vector3(0,-.80f,0),.023f,Color.white);
 }
 static void AudioAndWeather(){env.music=env.gameObject.AddComponent<AudioSource>();env.music.loop=false;env.music.volume=.23f;env.music.playOnAwake=false;env.musicClips=new[]{"dawn","noon","sunset","night"}.Select(n=>AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/"+n+".mp3")).ToArray();
  // Rain is silent until the menu turns it on; HouseEnvironment fades it and muffles it under a roof.
  var rainSource=Group("Lluvia · ambiente",env.transform);env.rainAudio=rainSource.AddComponent<AudioSource>();env.rainAudio.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+"Audio/rain_ambience.ogg");env.rainAudio.loop=true;env.rainAudio.volume=0;env.rainAudio.playOnAwake=false;env.rainAudio.spatialBlend=0;env.rainFilter=rainSource.AddComponent<AudioLowPassFilter>();env.rainFilter.cutoffFrequency=22000;
  var rain=new List<ParticleSystem>();
  // Emitters cover the garden, the side yards and the fronts, never the roofs.
  foreach(var (center,size) in new[]{(new Vector3(0,9,0),new Vector2(28,21)),(new Vector3(-10.2f,9,-20),new Vector2(7.6f,18)),(new Vector3(10.2f,9,-20),new Vector2(7.6f,18)),(new Vector3(-10.2f,9,20),new Vector2(7.6f,18)),(new Vector3(10.2f,9,20),new Vector2(7.6f,18)),(new Vector3(0,9,-34),new Vector2(28,9)),(new Vector3(0,9,34),new Vector2(28,9))}){
   var ps=Particles("Lluvia exterior",null,center,new Color(.64f,.76f,.85f,.45f),size.x*size.y*1.1f,1.1f,.022f);ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);var main=ps.main;main.playOnAwake=false;main.startSpeed=9;main.gravityModifier=.1f;main.maxParticles=Mathf.CeilToInt(size.x*size.y*1.4f);
   var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(size.x,size.y,.1f);ps.transform.rotation=Quaternion.Euler(90,0,0);
   var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.renderMode=ParticleSystemRenderMode.Stretch;renderer.lengthScale=3;renderer.velocityScale=.06f;rain.Add(ps);}
  env.rain=rain.ToArray();
  var confetti=Particles("aura farming · confeti",null,Vector3.zero,Color.white,0,4,.045f);confetti.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
  var cm=confetti.main;cm.loop=false;cm.duration=.1f;cm.playOnAwake=false;cm.simulationSpace=ParticleSystemSimulationSpace.World;cm.startLifetime=new ParticleSystem.MinMaxCurve(2.5f,4f);cm.startSpeed=new ParticleSystem.MinMaxCurve(1,2.4f);cm.gravityModifier=.25f;cm.maxParticles=180;cm.startRotation3D=true;
  var colors=new Gradient();colors.SetKeys(new[]{new GradientColorKey(new Color(1,.75f,.2f),0),new GradientColorKey(new Color(.9f,.2f,.8f),.35f),new GradientColorKey(new Color(.3f,.8f,1),.7f),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(1,1)});cm.startColor=new ParticleSystem.MinMaxGradient(colors){mode=ParticleSystemGradientMode.RandomColor};
  var ce=confetti.emission;ce.rateOverTime=0;ce.SetBursts(new[]{new ParticleSystem.Burst(0,160)});var cs=confetti.shape;cs.shapeType=ParticleSystemShapeType.Sphere;cs.radius=.8f;
  var rotation=confetti.rotationOverLifetime;rotation.enabled=true;rotation.z=new ParticleSystem.MinMaxCurve(-5,5);
  var cr=confetti.GetComponent<ParticleSystemRenderer>();cr.renderMode=ParticleSystemRenderMode.Mesh;var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cr.mesh=cube.GetComponent<MeshFilter>().sharedMesh;UnityEngine.Object.DestroyImmediate(cube);confetti.gameObject.layer=2;env.auraConfetti=confetti;
  // Steve (Minecraft, CC BY 4.0) dances the "6-7" in front of the visitor while aura farming lasts.
  var steve=Furn("char_steve",null,Vector3.zero,0,false);steve.name="Steve · aura farming";var dance=steve.AddComponent<SteveDance>();var parts=steve.GetComponentsInChildren<Transform>();
  Transform Part(string n)=>parts.First(t=>t.name==n);dance.head=Part("Head");dance.body=Part("Body");dance.armLeft=Part("ArmLeft");dance.armRight=Part("ArmRight");dance.legLeft=Part("LegLeft");dance.legRight=Part("LegRight");
  foreach(var r in steve.GetComponentsInChildren<Renderer>())dynamicRenderers.Add(r);steve.SetActive(false);env.dancer=dance;

 }
 [MenuItem("Entre Patios/2. Validar escena")]
 public static void Validate(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(scene.path!=Root+"EntrePatios.unity")EditorSceneManager.OpenScene(Root+"EntrePatios.unity");
  var actions=UnityEngine.Object.FindObjectsByType<HouseInteraction>(FindObjectsInactive.Include);var report=new List<string>{"ENTRE PATIOS - Validación de escena",DateTime.UtcNow.ToString("u")};
  foreach(InteractionKind kind in Enum.GetValues(typeof(InteractionKind))){int count=actions.Count(a=>a.kind==kind);report.Add(kind+": "+count);if(kind!=InteractionKind.Home&&kind!=InteractionKind.Tour&&count==0)throw new Exception("Interacción ausente: "+kind);}
  foreach(var a in actions){if(a.kind==InteractionKind.Television&&(a.video==null||a.video.clip==null))throw new Exception("TV sin video");}
  var e=UnityEngine.Object.FindAnyObjectByType<HouseEnvironment>();if(e.tourStops.Length<12||e.musicClips.Any(c=>c==null)||e.player==null||e.rainAudio.clip==null)throw new Exception("Configuración incompleta");
  if(e.rainAudio.playOnAwake)throw new Exception("La lluvia no debe sonar al iniciar");
  foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>())if(r.sharedMaterials.Any(m=>m==null||m.shader==null))throw new Exception("Material ausente: "+r.name);
  Physics.SyncTransforms();
  foreach(var stop in e.tourStops){bool floor=Physics.Raycast(stop.position+Vector3.up*.3f,Vector3.down,out var hit,1);report.Add("Estación "+stop.name+": suelo="+floor);if(!floor)throw new Exception("Sin suelo: "+stop.name);}
  report.Add("Validación estructural: OK. Prueba física con visor aún requerida.");Directory.CreateDirectory("Documentation");File.WriteAllLines("Documentation/scene-validation.txt",report);Debug.Log(string.Join("\n",report));
 }
 public static void ConfigureAndroid(){
  PlayerSettings.companyName="Proyecto VR";PlayerSettings.productName="Entre Patios";PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.proyectovr.entrepatios");PlayerSettings.bundleVersion="1.1.0";PlayerSettings.Android.bundleVersionCode=2;PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel29;PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);PlayerSettings.SetApiCompatibilityLevel(NamedBuildTarget.Android,ApiCompatibilityLevel.NET_Standard);PlayerSettings.colorSpace=ColorSpace.Linear;PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;PlayerSettings.Android.optimizedFramePacing=true;PlayerSettings.runInBackground=true;PlayerSettings.Android.useCustomKeystore=false;EditorUserBuildSettings.buildAppBundle=false;
  var serialized=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);var active=serialized.FindProperty("activeInputHandler");if(active!=null){active.intValue=1;serialized.ApplyModifiedPropertiesWithoutUndo();}AssetDatabase.SaveAssets();
 }
 [MenuItem("Entre Patios/3. Compilar APK Quest")]
 public static void BuildAndroid(){PrepareBuild();ConfigureAndroid();Validate();Directory.CreateDirectory("Builds/Quest");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Root+"EntrePatios.unity"},locationPathName="Builds/Quest/EntrePatios.apk",target=BuildTarget.Android,options=BuildOptions.None});File.WriteAllText("Documentation/android-build.txt",report.summary.result+"\n"+report.summary.totalSize+" bytes\n"+report.summary.totalTime);if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Android build failed: "+report.summary.result);Debug.Log("QUEST_APK_BUILD_SUCCESS");}
 public static void BuildLinux(){PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64,false);PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64,new[]{GraphicsDeviceType.Vulkan});PrepareBuild();EditorSceneManager.OpenScene(Root+"EntrePatios.unity");PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);var desktopXR=UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);desktopXR.InitManagerOnStart=false;EditorUtility.SetDirty(desktopXR);foreach(var loader in desktopXR.Manager.activeLoaders.ToArray())desktopXR.Manager.TryRemoveLoader(loader);EditorUtility.SetDirty(desktopXR.Manager);AssetDatabase.SaveAssets();Validate();Directory.CreateDirectory("Builds/Linux");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Root+"EntrePatios.unity"},locationPathName="Builds/Linux/EntrePatios.x86_64",target=BuildTarget.StandaloneLinux64,options=BuildOptions.None});if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Linux build failed");}
 public static void Review(){Generate();Capture();}
 public static void ReviewAndBuild(){Generate();Capture();NavigationAudit.Run();HumanScaleAudit.Run();InteractionAudit.Run();BuildLinux();}
 // House-local point to world, for Casa Sol (sol) or the rotated Casa Brisa.
 static Vector3 W(Vector3 local,bool sol=true)=>sol?local+new Vector3(0,0,-HouseDistance):new Vector3(-local.x,local.y,HouseDistance-local.z);
 public static void Capture(){EditorSceneManager.OpenScene(Root+"EntrePatios.unity");Directory.CreateDirectory("Documentation/Previews");foreach(var f in Directory.GetFiles("Documentation/Previews","*.png"))File.Delete(f);var cam=UnityEngine.Object.FindAnyObjectByType<HousePlayer>().head.GetComponent<Camera>();cam.stereoTargetEye=StereoTargetEyeMask.None;cam.transform.SetParent(null);var e=UnityEngine.Object.FindAnyObjectByType<HouseEnvironment>();e.menu.SetActive(false);cam.useOcclusionCulling=false;
  foreach(var blind in UnityEngine.Object.FindObjectsByType<HouseInteraction>().Where(a=>a.kind==InteractionKind.Blind))blind.movingPart.localScale=new Vector3(1,.06f,1);
  // Daylight cloud colours (HouseEnvironment sets them at runtime) and doors open, to check that open leaves clear the walls.
  Shader.SetGlobalColor("_CloudLit",Color.white);Shader.SetGlobalColor("_CloudShade",new Color(.72f,.76f,.84f));Shader.SetGlobalVector("_CloudSunDir",new Vector3(.3f,.8f,.2f));
  foreach(var door in UnityEngine.Object.FindObjectsByType<HouseInteraction>().Where(a=>a.kind==InteractionKind.Door))door.movingPart.localRotation=Quaternion.Euler(door.openEuler);
  Shot(cam,"01-conjunto",new Vector3(26,24,-44),new Vector3(0,0,-6));
  Shot(cam,"02-sala-sol",W(new Vector3(-1.0f,1.6f,-2.4f)),W(new Vector3(-4.0f,.9f,-5.6f)));
  Shot(cam,"03-descanso",new Vector3(3.8f,1.7f,-3.6f),new Vector3(9.2f,.8f,.6f));
  Shot(cam,"04-patio",new Vector3(3.4f,1.7f,-5.6f),W(new Vector3(-1,1.4f,7)));
  Shot(cam,"05-escalera",W(new Vector3(-13,4,-24)),W(new Vector3(-5,2,-12)));
  Shot(cam,"06-planta-alta",W(new Vector3(-1.0f,4.6f,-2.4f)),W(new Vector3(-4.0f,3.9f,-5.6f)));
  Shot(cam,"07-dormitorio",W(new Vector3(1.0f,1.6f,-1.8f)),W(new Vector3(4.9f,.7f,-4.6f)));
  Shot(cam,"07b-closet",W(new Vector3(4.6f,1.6f,-6.6f)),W(new Vector3(2.6f,1.0f,-1.4f)));
  Shot(cam,"08-cocina",W(new Vector3(-1.9f,1.6f,-.4f)),W(new Vector3(-4.8f,1.0f,3.6f)));
  Shot(cam,"08b-comedor",W(new Vector3(-1.6f,1.6f,1.2f)),W(new Vector3(-3.8f,.7f,-2.0f)));
  Shot(cam,"09-terraza",W(new Vector3(-.6f,4.6f,5.2f)),W(new Vector3(4.0f,3.6f,7.4f)));
  Shot(cam,"10-bano",W(new Vector3(.75f,1.6f,1.05f)),W(new Vector3(-.9f,1.0f,3.4f)));
  Shot(cam,"10b-ducha",W(new Vector3(.8f,1.6f,1.2f)),W(new Vector3(-.4f,1.2f,4.5f)));
  Shot(cam,"11-dormitorio-2",W(new Vector3(1.8f,1.6f,-.1f)),W(new Vector3(5.0f,.7f,2.6f)));
  Shot(cam,"12-lavanderia",W(new Vector3(-2.0f,1.6f,5.5f)),W(new Vector3(-5.6f,.8f,6.0f)));
  Shot(cam,"13-casa-brisa",W(new Vector3(-1.0f,1.6f,-2.4f),false),W(new Vector3(-4.0f,.9f,-5.6f),false));
  Shot(cam,"14-entrada",W(new Vector3(-2.0f,1.6f,-11.5f)),W(new Vector3(-5.0f,1.2f,-7.6f)));
  Shot(cam,"17-terraza-puerta",W(new Vector3(1.2f,4.5f,7.0f)),W(new Vector3(-1.4f,5.1f,6.6f)));
  Shot(cam,"18-pasillo",W(new Vector3(-2.4f,1.6f,-.4f)),W(new Vector3(.5f,1.2f,.7f)));
  Shot(cam,"19-mochi-sofa",W(new Vector3(-2.2f,1.3f,-4.2f)),W(new Vector3(-4.0f,.6f,-5.0f)));
  Shot(cam,"20-max-canela",W(new Vector3(-1.2f,1.5f,-4.2f),false),W(new Vector3(-3.6f,.4f,-6.5f),false));
  Shot(cam,"25-rukia-cama",W(new Vector3(3.6f,4.2f,-2.6f)),W(new Vector3(4.6f,3.55f,-4.0f)));
  Shot(cam,"26-boton-auto",W(new Vector3(2.4f,1.0f,-17.2f)),W(new Vector3(2.2f,.45f,-15.6f)));
  Shot(cam,"21-interruptor",W(new Vector3(-1.85f,1.35f,1.3f)),W(new Vector3(-1.36f,1.2f,1.3f)));
  Shot(cam,"22-cielo",new Vector3(0,1.7f,-2),new Vector3(40,28,70));
  Shot(cam,"23-puerta-lavanderia",W(new Vector3(-2.6f,1.5f,3.2f)),W(new Vector3(-1.5f,1.1f,6.4f)));
  Shot(cam,"24-bano-puerta",W(new Vector3(-.3f,1.5f,2.6f)),W(new Vector3(1.0f,1.1f,1.0f)));
  Plan(cam,"15-planta-baja",W(new Vector3(0,2.45f,0)));Plan(cam,"16-planta-alta",W(new Vector3(0,5.45f,0)));
 }
 static void Shot(Camera c,string name,Vector3 pos,Vector3 target){c.orthographic=false;c.fieldOfView=75;c.nearClipPlane=.05f;c.transform.position=pos;c.transform.LookAt(target);Render(c,name);}
 // Top-down section just below the ceiling, for checking the furniture layout.
 static void Plan(Camera c,string name,Vector3 pos){c.orthographic=true;c.orthographicSize=8.6f;c.nearClipPlane=.01f;c.transform.position=pos;c.transform.rotation=Quaternion.Euler(90,0,0);Render(c,name);c.orthographic=false;}
 static void Render(Camera c,string name){var rt=new RenderTexture(1600,1000,24);c.targetTexture=rt;c.Render();c.Render();RenderTexture.active=rt;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();File.WriteAllBytes("Documentation/Previews/"+name+".png",texture.EncodeToPNG());RenderTexture.active=null;c.targetTexture=null;UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(rt);}
}
