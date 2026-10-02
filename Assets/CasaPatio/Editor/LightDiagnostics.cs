using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using CasaPatio;
// Measures how much one room lamp actually adds, with the ambient switched off, to diagnose weak interior lights.
public static class LightDiagnostics {
 static int shot;
 static float Render(Camera c){var rt=new RenderTexture(320,200,24);c.targetTexture=rt;c.Render();c.Render();c.Render();RenderTexture.active=rt;var t=new Texture2D(320,200,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,320,200),0,0);File.WriteAllBytes("Documentation/diag-"+(shot++)+".png",t.EncodeToPNG());var px=t.GetPixels32();RenderTexture.active=null;c.targetTexture=null;Object.DestroyImmediate(t);Object.DestroyImmediate(rt);double s=0;foreach(var p in px)s+=.2126*p.r+.7152*p.g+.0722*p.b;return (float)(s/px.Length/255);}
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/CasaPatio/EntrePatios.unity");var log=new List<string>();
  var house=GameObject.Find("01 · CASA SOL").transform;var ground=house.Find("Planta baja");
  var lights=Object.FindObjectsByType<Light>();var living=ground.GetComponentsInChildren<Light>().First(l=>l.name=="Luz regulable"&&Vector3.Distance(l.transform.position,house.TransformPoint(new Vector3(-3.3f,2.435f,-4.4f)))<.1f);
  var floor=ground.Find("Piso sala").GetComponent<Renderer>();
  var asset=(UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
  log.Add("pipeline "+asset.name+" renderingLayers="+asset.useRenderingLayers+" maxAdditional="+asset.maxAdditionalLightsCount+" mode="+asset.additionalLightsRenderingMode);
  log.Add("living light URP layers="+living.GetUniversalAdditionalLightData().renderingLayers+" type="+living.type+" intensity="+living.intensity+" range="+living.range+" layers="+living.renderingLayerMask+" enabled="+living.enabled+" pos="+living.transform.position);
  log.Add("floor: layers="+floor.renderingLayerMask+" material="+floor.sharedMaterial.name+" color="+floor.sharedMaterial.color);
  RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=Color.black;RenderSettings.fog=false;
  var sun=Object.FindObjectsByType<Light>().Where(l=>l.type==LightType.Directional);foreach(var s in sun)s.enabled=false;
  var cam=new GameObject("diag").AddComponent<Camera>();cam.transform.position=living.transform.position+Vector3.down*.9f+house.forward*.2f;cam.transform.rotation=Quaternion.LookRotation(Vector3.down*1.1f+house.forward);cam.fieldOfView=75;cam.nearClipPlane=.05f;
  foreach(var l in lights)if(l.type!=LightType.Directional)l.enabled=false;
  log.Add("all lamps off: "+Render(cam).ToString("F3"));
  living.enabled=true;log.Add("living lamp only: "+Render(cam).ToString("F3"));
  var mask=living.renderingLayerMask;living.renderingLayerMask=-1;log.Add("living lamp, all rendering layers: "+Render(cam).ToString("F3"));living.renderingLayerMask=mask;
  living.intensity*=3;log.Add("living lamp x3 intensity: "+Render(cam).ToString("F3"));living.intensity/=3;
  foreach(var l in lights)if(l.type!=LightType.Directional)l.enabled=true;log.Add("all lamps on: "+Render(cam).ToString("F3"));
  var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/CasaPatio/Generated/QuestRenderer.asset");log.Add("renderer mode: "+data.renderingMode);
  var mode=data.renderingMode;data.renderingMode=RenderingMode.Forward;
  foreach(var l in lights)if(l.type!=LightType.Directional)l.enabled=false;log.Add("FORWARD all lamps off: "+Render(cam).ToString("F3"));
  living.enabled=true;log.Add("FORWARD living lamp only: "+Render(cam).ToString("F3"));
  living.intensity*=3;log.Add("FORWARD living lamp x3: "+Render(cam).ToString("F3"));living.intensity/=3;
  data.renderingMode=mode;
  File.WriteAllLines("Documentation/light-diagnostics.txt",log);Debug.Log(string.Join("\n",log));
 }
}
