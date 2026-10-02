using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using CasaPatio;
public static class InteractionAudit {
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/CasaPatio/EntrePatios.unity");var lines=new List<string>();
  void Check(bool ok,string label){lines.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
  var e=UnityEngine.Object.FindAnyObjectByType<HouseEnvironment>();var actions=UnityEngine.Object.FindObjectsByType<HouseInteraction>();
  Check(!e.menu.GetComponentsInChildren<HouseInteraction>().Any(a=>a.kind==InteractionKind.Tour||a.kind==InteractionKind.Home),"No menu teleports");
  Check(e.player.GetComponent<InteractionPrompts>()!=null,"Proximity interaction labels installed");
  Check(e.auraConfetti&&!e.auraConfetti.main.playOnAwake,"Aura confetti burst configured, off on startup");
  Check(actions.Where(a=>a.kind==InteractionKind.Pet).All(a=>a.sound&&Mathf.Approximately(a.sound.volume,.50f)),"Pet volumes 50%");
  Check(UnityEngine.Object.FindObjectsByType<PetVoice>().All(v=>Mathf.Approximately(v.volume,.20f)),"Unprompted cat meows 20%");
  Check(e.dancer&&!e.dancer.gameObject.activeSelf,"Steve ready for aura farming, hidden on startup");
  Check(e.clouds.childCount>=10&&e.clouds.GetComponentsInChildren<MeshRenderer>().All(r=>r.sharedMaterial.shader.name=="CasaPatio/LowPolyCloud"),"Minecraft cloud layer");
  Check(actions.Where(a=>a.kind==InteractionKind.Secret).All(a=>a.title=="aura farming"),"Aura button names");
  Check(actions.Where(a=>a.kind==InteractionKind.Television).All(a=>a.video.clip.name=="tvVideo"),"User video on all TVs");
  Check(File.ReadAllBytes("Assets/StreamingAssets/tvVideo.mp4").SequenceEqual(File.ReadAllBytes("Contexto/Musica/tvVideo.mp4")),"Quest TV source matches supplied MP4 byte for byte");
  Check(UnityEngine.Object.FindObjectsByType<LiveView>().All(v=>(v.viewCamera.cullingMask&((1<<2)|(1<<9)|(1<<10)))==0),"Secondary cameras exclude interaction graphics");
  var settings=new SerializedObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset>("Assets/CasaPatio/Generated/QuestPipeline.asset"));Check(settings.FindProperty("m_AdditionalLightsRenderingMode").intValue==(int)UnityEngine.Rendering.Universal.LightRenderingMode.PerPixel,"Per-pixel lighting (no vertex-light triangles)");
  Check(e.sky.shader.name=="CasaPatio/Atmosphere","Atmospheric sky");
  // URP lights read their rendering layers from UniversalAdditionalLightData; out of sync, interior lamps light nothing.
  Check(UnityEngine.Object.FindObjectsByType<Light>().All(l=>(uint)l.GetUniversalAdditionalLightData().renderingLayers==(uint)l.renderingLayerMask),"Every lamp lights the rooms it belongs to (URP rendering layers in sync)");
  // Light seams: living room, dining, kitchen and hallway floors must share one ambient, so no hard cut appears between them.
  foreach(var house in new[]{"01 · CASA SOL","02 · CASA BRISA"})foreach(var storey in new[]{"Planta baja","Planta alta"}){
   var t=GameObject.Find(house).transform.Find(storey);var floors=new[]{"Piso sala","Piso comedor y cocina","Piso pasillo"}.Select(n=>t.Find(n).GetComponent<Renderer>()).ToArray();
   var groups=floors.Select(r=>Array.FindIndex(e.interiorRooms,room=>room.renderers.Contains(r))).Distinct().ToArray();
   Check(groups.Length==1&&groups[0]>=0&&e.interiorRooms[groups[0]].circuits.Length==3,"Open plan lit as one smooth ambient (3 switches): "+house+" "+storey);}
  var garden=GameObject.Find("JARDÍN COMPARTIDO · Fuente y descanso").transform;int flowers=0;
  foreach(Transform t in garden){if(!t.name.StartsWith("veg_flower"))continue;flowers++;var rr=t.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);Check(b.size.y>.25f&&b.size.y<.55f&&b.min.y>.38f&&b.max.y<.95f,"Flower planted upright in its bed "+flowers);}
  Check(flowers==20,"Four flower beds, five flowers each");
  File.WriteAllLines("Documentation/interaction-audit.txt",lines);Debug.Log(string.Join("\n",lines));
 }
}
