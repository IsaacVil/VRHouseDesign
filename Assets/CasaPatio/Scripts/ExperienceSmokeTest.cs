#if UNITY_STANDALONE || UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace CasaPatio {
 public class ExperienceSmokeTest : MonoBehaviour {
  readonly List<string> results=new();int failures;string output;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Launch(){if(Environment.GetCommandLineArgs().Contains("--smoke-test"))new GameObject("Automated smoke test").AddComponent<ExperienceSmokeTest>();}
  void Check(bool ok,string message){results.Add((ok?"PASS ":"FAIL ")+message);if(!ok)failures++;Debug.Log(results.Last());}
  IEnumerator Start(){
   output=Path.Combine(Environment.CurrentDirectory,"Documentation","RuntimeQA");Directory.CreateDirectory(output);yield return new WaitForSeconds(2);
   var e=HouseEnvironment.Instance;Check(e!=null,"Environment loaded");if(!e){Finish();yield break;}
   var actions=FindObjectsByType<HouseInteraction>(FindObjectsInactive.Include);Check(actions.Length>35,"Interactables loaded");
   e.menu.SetActive(false);
   foreach(var a in actions.Where(a=>a.kind==InteractionKind.Door)){var before=a.movingPart.localRotation;a.Use();yield return new WaitForSeconds(.55f);Check(Quaternion.Angle(before,a.movingPart.localRotation)>60,"Door opens: "+a.title);a.Use();}
   foreach(var a in actions.Where(a=>a.kind==InteractionKind.Blind)){Check(a.movingPart.GetComponentsInChildren<Renderer>().All(r=>!r.isPartOfStaticBatch),"Blind slats are not static-batched");var before=a.movingPart.localScale.y;a.Use();yield return new WaitForSeconds(.5f);Check(Mathf.Abs(a.movingPart.localScale.y-before)>.5f,"Blind changes");a.Use();}
   foreach(var rocker in actions.Where(a=>a.kind==InteractionKind.Light&&a.parameter==0)){var l=rocker.circuit.lights[0];float on=l.intensity;rocker.Use();bool off=l.intensity<.001f;rocker.Use();Check(on>0&&off&&Mathf.Approximately(l.intensity,on),"Switch turns light off and on: "+rocker.title);}
   var knob=actions.First(a=>a.kind==InteractionKind.Light&&a.parameter==1);var full=knob.circuit.lights[0].intensity;knob.Use();Check(knob.circuit.lights[0].intensity<full&&knob.circuit.lights[0].intensity>0,"Dimmer lowers intensity");

   var cloud=e.clouds.GetChild(0);var cloudStart=cloud.position;var hour=e.Hour;yield return new WaitForSeconds(2);Check(Vector3.Distance(cloudStart,cloud.position)>4,"Minecraft clouds drift with the wind ("+Vector3.Distance(cloudStart,cloud.position).ToString("F1")+" m in 2 s)");Check(e.sky.shader.name=="CasaPatio/Atmosphere","Procedural atmospheric sky loaded");Check(e.Hour>hour,"Time of day advances on its own ("+hour.ToString("F3")+" -> "+e.Hour.ToString("F3")+")");
   Check(!e.rainAudio.isPlaying,"Rain is silent before it is turned on");e.ToggleRain();yield return new WaitForSeconds(1);Check(e.rain.All(p=>p.isPlaying)&&e.rainAudio.isPlaying,"Rain particles and audio start");e.ToggleRain();yield return new WaitForSeconds(2.5f);Check(!e.rainAudio.isPlaying&&e.rain.All(p=>!p.isEmitting),"Rain audio and particles stop");
   for(int i=0;i<4;i++){e.SetDay(i);yield return new WaitForSeconds(.4f);Check(e.music.clip==e.musicClips[i]&&e.music.isPlaying,"Day preset music "+i);}
   e.ToggleMusic();Check(!e.music.isPlaying,"Music mute");e.ToggleMusic();
   var tv=actions.First(a=>a.kind==InteractionKind.Television);tv.Use();yield return new WaitForSeconds(3);Check(tv.video.isPrepared&&tv.video.isPlaying&&tv.video.clip.name=="tvVideo","User TV video playback");tv.Use();Check(!tv.video.isPlaying,"TV pause");
   foreach(var a in actions.Where(a=>a.kind==InteractionKind.Pet)){
    // Aim like a visitor facing the pet: from about 1 m above and in front of it.
    var target=a.transform.position+Vector3.up*.12f;var from=target+Vector3.up*.9f+a.transform.forward*.6f;
    bool aimed=Physics.Raycast(from,(target-from).normalized,out var hit,3,~(1<<2),QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<HouseInteraction>()==a;
    a.Use();Check(aimed&&a.active,"Pet can be pointed at and responds: "+a.title+(aimed?"":" (ray hit "+(hit.collider?hit.collider.name:"nothing")+")"));}
   e.ToggleDrone();yield return new WaitForSeconds(3);Check(e.DroneActive&&e.player.head.position.y>12,"Drone view flies over the houses (head at "+e.player.head.position.y.ToString("F1")+" m)");
   ScreenCapture.CaptureScreenshot(Path.Combine(output,"drone.png"));yield return new WaitForSeconds(.5f);e.player.HandleMenuButtons(false,true);e.player.HandleMenuButtons(false,false);yield return new WaitForSeconds(.5f);Check(!e.DroneActive&&e.player.head.position.y<3,"Drone view returns to the ground");
   Check(!e.player.pointer.enabled,"No desktop/drone pointer polygon");
   foreach(var v in FindObjectsByType<LiveView>())Check((v.viewCamera.cullingMask&((1<<2)|(1<<9)|(1<<10)))==0,"Mirror camera excludes pointer, HUD and interaction labels");
   e.menu.SetActive(false);e.player.HandleMenuButtons(true,false);Check(e.menu.activeSelf,"A opens climate menu");e.player.HandleMenuButtons(true,false);Check(e.menu.activeSelf,"Holding A does not toggle repeatedly");e.player.HandleMenuButtons(false,false);e.player.HandleMenuButtons(true,false);Check(!e.menu.activeSelf,"A closes menu");e.player.HandleMenuButtons(false,false);
   var secret=actions.First(a=>a.kind==InteractionKind.Secret);secret.Use();yield return new WaitForSeconds(.5f);Check(secret.sound.isPlaying&&!e.music.isPlaying&&e.AuraActive,"Aura farming starts and pauses background music");Check(e.auraConfetti.particleCount>0,"Aura confetti burst");Check(e.dancer&&e.dancer.gameObject.activeSelf&&Vector3.Distance(e.dancer.transform.position,e.player.head.position)<4,"Steve appears in front of the visitor");Check(e.sky.GetColor("_TopColor").g<.1f,"Aura sky turns purple");e.player.Teleport(e.home,e.homeYaw);yield return new WaitForSeconds(.15f);e.auraConfetti.transform.position=e.player.head.position+e.player.head.forward*1.5f+Vector3.up*.5f;e.auraConfetti.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);e.auraConfetti.Play();yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(output,"aura-farming.png"));yield return new WaitForSeconds(.3f);secret.Use();yield return new WaitForSeconds(.5f);Check(!secret.sound.isPlaying&&e.music.isPlaying&&!e.AuraActive&&e.auraConfetti.particleCount==0,"Second press stops aura, clears confetti and restores music/sky");Check(!e.dancer.gameObject.activeSelf,"Steve leaves when aura farming ends");
   var beforeTour=e.player.transform.position;e.NextTour();Check(Vector3.Distance(beforeTour,e.player.transform.position)<.01f,"Station guide never teleports the visitor");
   foreach(var blind in actions.Where(a=>a.kind==InteractionKind.Blind)){
    var from=blind.transform.position+blind.transform.parent.forward*.8f+Vector3.up*.1f;
    bool reachable=Physics.Raycast(from,(blind.transform.position-from).normalized,out var hit,1.2f,~((1<<2)|(1<<10)),QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<HouseInteraction>()==blind;
    Check(reachable,"Blind pull is reachable: "+blind.transform.position);
    var previous=blind.movingPart.localScale.y;blind.BeginGrab(blind.transform.position);blind.Drag(blind.transform.position+Vector3.up*.4f);yield return new WaitForSeconds(.6f);blind.EndGrab();Check(Mathf.Abs(previous-blind.movingPart.localScale.y)>.5f,"Grip physically pulls the blind: "+blind.transform.position);
   }
   foreach(var pet in actions.Where(a=>a.kind==InteractionKind.Pet&&a.sound))Check(Mathf.Approximately(pet.sound.volume,.5f),"Animal volume 50%: "+pet.title);
   e.SetDay(1);e.player.Teleport(new Vector3(-2.0f,.10f,-18.7f),90);e.player.head.rotation=Quaternion.LookRotation(new Vector3(-1.36f,1.2f,-18.7f)-e.player.head.position);yield return new WaitForSeconds(.6f);
   Check(e.player.GetComponent<InteractionPrompts>().VisibleCount>0,"Nearby visible switches display a label");ScreenCapture.CaptureScreenshot(Path.Combine(output,"interaction-label.png"));yield return new WaitForSeconds(.3f);
   e.player.Teleport(new Vector3(-2.4f,.10f,-25.7f),0);var mochi=actions.First(a=>a.kind==InteractionKind.Pet&&a.title.Contains("Mochi"));e.player.head.rotation=Quaternion.LookRotation(mochi.transform.position+Vector3.up*.25f-e.player.head.position);yield return new WaitForSeconds(.5f);
   Check(e.player.GetComponent<InteractionPrompts>().VisibleCount>0,"Nearby pet displays interaction label");ScreenCapture.CaptureScreenshot(Path.Combine(output,"pet-label.png"));yield return new WaitForSeconds(.3f);e.player.head.localRotation=Quaternion.identity;
   // Move the actual player capsule up and down both original staircases.
   foreach(var a in actions.Where(a=>a.kind==InteractionKind.Door))if(!a.active)a.Use();
   yield return new WaitForSeconds(1);e.player.enabled=false;
   var body=e.player.GetComponent<CharacterController>();
   foreach(var house in new[]{GameObject.Find("01 · CASA SOL"),GameObject.Find("02 · CASA BRISA")}){
    e.player.Teleport(house.transform.TransformPoint(new Vector3(-5.05f,.2f,-16.6f)),house.transform.eulerAngles.y);
    yield return null;
    float elapsed=0;while(house.transform.InverseTransformPoint(e.player.transform.position).z < -7.1f && elapsed<14){body.Move((house.transform.forward*1.2f+Vector3.down*2)*Time.deltaTime);elapsed+=Time.deltaTime;yield return null;}
    var top=house.transform.InverseTransformPoint(e.player.transform.position);
    Check(Mathf.Abs(top.y-3)<.15f&&top.z> -7.3f,"Walk UP original stairs: "+house.name+" "+top);
    ScreenCapture.CaptureScreenshot(Path.Combine(output,"stairs-"+house.name.Substring(0,2)+".png"));yield return new WaitForSeconds(.3f);
    elapsed=0;while(house.transform.InverseTransformPoint(e.player.transform.position).z > -16.6f && elapsed<14){body.Move((-house.transform.forward*1.2f+Vector3.down*3)*Time.deltaTime);elapsed+=Time.deltaTime;yield return null;}
    var bottom=house.transform.InverseTransformPoint(e.player.transform.position);
    Check(bottom.y<.25f&&bottom.z< -16.4f,"Walk DOWN original stairs: "+house.name+" "+bottom);
   }
   e.player.enabled=true;
   e.SetDay(1);e.player.Teleport(e.home,e.homeYaw);yield return new WaitForSeconds(3);ScreenCapture.CaptureScreenshot(Path.Combine(output,"courtyard.png"));yield return new WaitForSeconds(.3f);
   e.player.Teleport(new Vector3(-1.5f,.1f,-22.5f),-145);yield return new WaitForSeconds(1);ScreenCapture.CaptureScreenshot(Path.Combine(output,"living.png"));yield return new WaitForSeconds(.3f);
   e.player.Teleport(new Vector3(.4f,.1f,-18.2f),-80);yield return new WaitForSeconds(1);ScreenCapture.CaptureScreenshot(Path.Combine(output,"bathroom-mirror.png"));yield return new WaitForSeconds(.3f);
   // Every switch controls its own area, independently of the rest (both houses, both storeys, at night with the whole
   // house lit). Standing under its light and looking at the floor: switching it off darkens the area and its dimmer at
   // 50 % leaves it in between (switches that "fight" over a shared room fail here, because the others mask them), and
   // with every OTHER circuit off it still clearly lights its area on its own.
   e.menu.SetActive(false);e.SetDay(3);yield return new WaitForSeconds(1);
   var everyCircuit=FindObjectsByType<LightCircuit>();
   foreach(var rocker in actions.Where(a=>a.kind==InteractionKind.Light&&a.parameter==0)){
    var circuit=rocker.circuit;var light=circuit.lights[0];var ownKnob=actions.First(a=>a.kind==InteractionKind.Light&&a.parameter==1&&a.circuit==circuit);
    foreach(var c in everyCircuit){c.on=true;c.level=1;c.Apply();}
    var house=light.transform.root;var under=light.transform.position;under.y-=2.35f;
    e.player.Teleport(under,house.eulerAngles.y);yield return null;e.player.head.rotation=Quaternion.LookRotation(Vector3.down*1.1f+house.forward);
    yield return new WaitForSeconds(.3f);yield return new WaitForEndOfFrame();float allOn=Luminance();
    rocker.Use();yield return new WaitForSeconds(.3f);yield return new WaitForEndOfFrame();float off=Luminance();rocker.Use();
    ownKnob.Use();ownKnob.Use();yield return new WaitForSeconds(.3f);yield return new WaitForEndOfFrame();float half=Luminance();ownKnob.Use();ownKnob.Use();
    foreach(var c in everyCircuit)if(c!=circuit){c.on=false;c.Apply();}yield return new WaitForSeconds(.3f);yield return new WaitForEndOfFrame();float alone=Luminance();
    rocker.Use();yield return new WaitForSeconds(.3f);yield return new WaitForEndOfFrame();float allOff=Luminance();rocker.Use();
    if(rocker.title.Contains("Sala")&&light.transform.position.y<4&&house.name.StartsWith("01")){ScreenCapture.CaptureScreenshot(Path.Combine(output,"switch-living-alone.png"));yield return new WaitForSeconds(.3f);}
    string where=house.name.Substring(0,2)+(light.transform.position.y>4?" P1 ":" PB ")+rocker.title;
    Check(off<allOn*.7f,"Switch darkens its own area: "+where+" ("+allOn.ToString("F2")+" -> "+off.ToString("F2")+")");
    Check(half>off*1.08f&&half<allOn*.97f,"Dimmer at 50 % sits in between: "+where+" ("+half.ToString("F2")+")");
    Check(alone>allOff*1.3f,"Works on its own, whatever the others do: "+where+" (alone "+alone.ToString("F2")+" vs everything off "+allOff.ToString("F2")+")");
   }
   foreach(var c in everyCircuit){c.on=true;c.level=1;c.Apply();}e.player.head.localRotation=Quaternion.identity;e.SetDay(1);yield return new WaitForSeconds(1);
   // A lit room at night should look about as bright as in daytime; with its lights off it stays dark.
   e.menu.SetActive(false);e.player.Teleport(new Vector3(-1.5f,.1f,-22.5f),-145);yield return new WaitForSeconds(1.5f);float day;
   yield return new WaitForEndOfFrame();day=Luminance();
   // In daytime the switches still make a visible difference inside.
   foreach(var c in FindObjectsByType<LightCircuit>()){c.on=false;c.Apply();}yield return new WaitForSeconds(1);yield return new WaitForEndOfFrame();float dayOff=Luminance();ScreenCapture.CaptureScreenshot(Path.Combine(output,"day-living-off.png"));yield return new WaitForSeconds(.3f);
   foreach(var c in FindObjectsByType<LightCircuit>()){c.on=true;c.level=.5f;c.Apply();}yield return new WaitForSeconds(1);yield return new WaitForEndOfFrame();float dayHalf=Luminance();
   foreach(var c in FindObjectsByType<LightCircuit>()){c.level=1;c.Apply();}yield return new WaitForSeconds(1);
   Check(dayOff<day*.85f&&dayHalf>dayOff*1.04f&&dayHalf<day*.98f,"Switches and dimmer visibly change a room in daylight (off "+dayOff.ToString("F2")+", 50 % "+dayHalf.ToString("F2")+", 100 % "+day.ToString("F2")+")");
   e.SetDay(3);foreach(var c in FindObjectsByType<LightCircuit>()){c.on=true;c.level=1;c.Apply();}yield return new WaitForSeconds(4);
   yield return new WaitForEndOfFrame();float lit=Luminance();ScreenCapture.CaptureScreenshot(Path.Combine(output,"night-living-on.png"));yield return new WaitForSeconds(.3f);
   // The open plan at night from the living room towards dining and kitchen: light must fade smoothly, without cuts.
   e.player.Teleport(new Vector3(-1.6f,.1f,-23.0f),0);yield return null;e.player.head.rotation=Quaternion.LookRotation(new Vector3(-3.3f,1.0f,-18.5f)-e.player.head.position);
   yield return new WaitForSeconds(.5f);ScreenCapture.CaptureScreenshot(Path.Combine(output,"night-open-plan.png"));yield return new WaitForSeconds(.3f);
   foreach(var c in FindObjectsByType<LightCircuit>().Where(c=>c.name.Contains("Cocina")))c.Toggle();yield return new WaitForSeconds(.5f);ScreenCapture.CaptureScreenshot(Path.Combine(output,"night-open-plan-kitchen-off.png"));yield return new WaitForSeconds(.3f);
   foreach(var c in FindObjectsByType<LightCircuit>().Where(c=>c.name.Contains("Cocina")))c.Toggle();
   e.player.Teleport(new Vector3(-1.5f,.1f,-22.5f),-145);e.player.head.localRotation=Quaternion.identity;yield return new WaitForSeconds(.5f);
   // Dimming at night with the room's own dimmer knob: each press must darken the room a step further.
   var livingKnob=FindObjectsByType<HouseInteraction>().Where(a=>a.kind==InteractionKind.Light&&a.parameter==1&&a.title.Contains("Sala")).OrderBy(a=>Vector3.Distance(a.transform.position,e.player.head.position)).First();
   var levels=new List<float>{lit};for(int step=0;step<3;step++){livingKnob.Use();yield return new WaitForSeconds(.8f);yield return new WaitForEndOfFrame();levels.Add(Luminance());if(step==1)ScreenCapture.CaptureScreenshot(Path.Combine(output,"night-living-50.png"));}
   Check(levels[1]<levels[0]-.02f&&levels[2]<levels[1]-.02f&&levels[3]<levels[2]-.02f,"Night dimmer darkens the room step by step (100/75/50/25 %: "+string.Join(" / ",levels.Select(x=>x.ToString("F2")))+")");
   livingKnob.Use();yield return new WaitForSeconds(.5f);
   foreach(var c in FindObjectsByType<LightCircuit>()){c.on=false;c.Apply();}yield return new WaitForSeconds(1);
   yield return new WaitForEndOfFrame();float dark=Luminance();ScreenCapture.CaptureScreenshot(Path.Combine(output,"night-living-off.png"));yield return new WaitForSeconds(.3f);
   foreach(var c in FindObjectsByType<LightCircuit>()){c.on=true;c.Apply();}
   Check(lit>day*.75f&&dark<lit*.6f,"Lit room at night looks like daytime (day "+day.ToString("F2")+", night lit "+lit.ToString("F2")+", night off "+dark.ToString("F2")+")");
   // Leave the house after turning on its lights: neither direct lights nor ambient should switch off.
   var activeLights=FindObjectsByType<LightCircuit>().SelectMany(c=>c.lights).Where(l=>l).Distinct().ToArray();var intensities=activeLights.Select(l=>l.intensity).ToArray();
   e.player.Teleport(new Vector3(-5.05f,3.10f,-28.4f),0);yield return new WaitForSeconds(1);
   Check(activeLights.Select((l,i)=>l.enabled&&Mathf.Approximately(l.intensity,intensities[i])).All(x=>x),"Room lights remain enabled when visitor exits");
   Check(e.interiorRooms.All(room=>room.lastLevel>.99f),"Room ambient remains lit from outside");ScreenCapture.CaptureScreenshot(Path.Combine(output,"lights-from-outside.png"));yield return new WaitForSeconds(.3f);
   e.player.Teleport(e.home,e.homeYaw);e.SetDay(2);yield return new WaitForSeconds(1);ScreenCapture.CaptureScreenshot(Path.Combine(output,"sunset.png"));yield return new WaitForSeconds(.3f);e.SetDay(3);yield return new WaitForSeconds(3);ScreenCapture.CaptureScreenshot(Path.Combine(output,"night.png"));yield return new WaitForSeconds(.3f);e.SetDay(1);yield return new WaitForSeconds(2);
   e.player.Teleport(e.home,e.homeYaw);e.ToggleMenu();yield return new WaitForSeconds(1);ScreenCapture.CaptureScreenshot(Path.Combine(output,"menu.png"));yield return new WaitForSeconds(.3f);Finish();
  }
  static float Luminance(){var t=ScreenCapture.CaptureScreenshotAsTexture();var px=t.GetPixels32();double sum=0;for(int i=0;i<px.Length;i+=7)sum+=.2126*px[i].r+.7152*px[i].g+.0722*px[i].b;Destroy(t);return (float)(sum/(px.Length/7)/255);}
  void Finish(){results.Add("Failures: "+failures);File.WriteAllLines(Path.Combine(output,"smoke-test.txt"),results);Application.Quit(failures==0?0:1);}
 }
}
#endif
