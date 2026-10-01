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
   var cloud=e.clouds.GetChild(0);var cloudStart=cloud.position;
   var hour=e.Hour;yield return new WaitForSeconds(2);Check(Vector3.Distance(cloudStart,cloud.position)>4,"Clouds drift with the wind ("+Vector3.Distance(cloudStart,cloud.position).ToString("F1")+" m in 2 s)");Check(e.Hour>hour,"Time of day advances on its own ("+hour.ToString("F3")+" -> "+e.Hour.ToString("F3")+")");
   Check(!e.rainAudio.isPlaying,"Rain is silent before it is turned on");e.ToggleRain();yield return new WaitForSeconds(1);Check(e.rain.All(p=>p.isPlaying)&&e.rainAudio.isPlaying,"Rain particles and audio start");e.ToggleRain();yield return new WaitForSeconds(2.5f);Check(!e.rainAudio.isPlaying&&e.rain.All(p=>!p.isEmitting),"Rain audio and particles stop");
   for(int i=0;i<4;i++){e.SetDay(i);yield return new WaitForSeconds(.4f);Check(e.music.clip==e.musicClips[i]&&e.music.isPlaying,"Day preset music "+i);}
   e.ToggleMusic();Check(!e.music.isPlaying,"Music mute");e.ToggleMusic();
   var tv=actions.First(a=>a.kind==InteractionKind.Television);tv.Use();yield return new WaitForSeconds(3);Check(tv.video.isPrepared&&tv.video.isPlaying,"TV video playback");tv.Use();Check(!tv.video.isPlaying,"TV pause");
   foreach(var a in actions.Where(a=>a.kind==InteractionKind.Pet)){
    // Aim like a visitor facing the pet: from about 1 m above and in front of it.
    var target=a.transform.position+Vector3.up*.12f;var from=target+Vector3.up*.9f+a.transform.forward*.6f;
    bool aimed=Physics.Raycast(from,(target-from).normalized,out var hit,3,~(1<<2),QueryTriggerInteraction.Ignore)&&hit.collider.GetComponentInParent<HouseInteraction>()==a;
    a.Use();Check(aimed&&a.active,"Pet can be pointed at and responds: "+a.title+(aimed?"":" (ray hit "+(hit.collider?hit.collider.name:"nothing")+")"));}
   e.ToggleDrone();yield return new WaitForSeconds(3);Check(e.DroneActive&&e.player.head.position.y>12,"Drone view flies over the houses (head at "+e.player.head.position.y.ToString("F1")+" m)");
   ScreenCapture.CaptureScreenshot(Path.Combine(output,"drone.png"));yield return new WaitForSeconds(.5f);e.ToggleDrone();yield return new WaitForSeconds(.5f);Check(!e.DroneActive&&e.player.head.position.y<3,"Drone view returns to the ground");
   var secret=actions.First(a=>a.kind==InteractionKind.Secret);secret.Use();yield return new WaitForSeconds(.5f);Check(secret.sound.isPlaying&&!e.music.isPlaying,"Hidden button plays its song and pauses the music");secret.Use();yield return new WaitForSeconds(.5f);Check(!secret.sound.isPlaying&&e.music.isPlaying,"Hidden button stops the song and the music resumes");
   for(int i=0;i<e.tourStops.Length;i++){e.NextTour();yield return new WaitForSeconds(.3f);Check(Vector3.Distance(e.player.transform.position,e.tourStops[i].position)<.7f,"Tour station "+i);}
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
   // A lit room at night should look about as bright as in daytime; with its lights off it stays dark.
   e.menu.SetActive(false);e.player.Teleport(new Vector3(-1.5f,.1f,-22.5f),-145);yield return new WaitForSeconds(1.5f);float day;
   yield return new WaitForEndOfFrame();day=Luminance();
   e.SetDay(3);foreach(var c in FindObjectsByType<LightCircuit>()){c.on=true;c.level=1;c.Apply();}yield return new WaitForSeconds(4);
   yield return new WaitForEndOfFrame();float lit=Luminance();ScreenCapture.CaptureScreenshot(Path.Combine(output,"night-living-on.png"));yield return new WaitForSeconds(.3f);
   foreach(var c in FindObjectsByType<LightCircuit>()){c.on=false;c.Apply();}yield return new WaitForSeconds(1);
   yield return new WaitForEndOfFrame();float dark=Luminance();ScreenCapture.CaptureScreenshot(Path.Combine(output,"night-living-off.png"));yield return new WaitForSeconds(.3f);
   foreach(var c in FindObjectsByType<LightCircuit>()){c.on=true;c.Apply();}
   Check(lit>day*.75f&&dark<lit*.6f,"Lit room at night looks like daytime (day "+day.ToString("F2")+", night lit "+lit.ToString("F2")+", night off "+dark.ToString("F2")+")");
   e.SetDay(3);yield return new WaitForSeconds(3);ScreenCapture.CaptureScreenshot(Path.Combine(output,"night.png"));yield return new WaitForSeconds(.3f);e.SetDay(1);yield return new WaitForSeconds(2);
   e.player.Teleport(e.home,e.homeYaw);e.ToggleMenu();yield return new WaitForSeconds(1);ScreenCapture.CaptureScreenshot(Path.Combine(output,"menu.png"));yield return new WaitForSeconds(.3f);Finish();
  }
  static float Luminance(){var t=ScreenCapture.CaptureScreenshotAsTexture();var px=t.GetPixels32();double sum=0;for(int i=0;i<px.Length;i+=7)sum+=.2126*px[i].r+.7152*px[i].g+.0722*px[i].b;Destroy(t);return (float)(sum/(px.Length/7)/255);}
  void Finish(){results.Add("Failures: "+failures);File.WriteAllLines(Path.Combine(output,"smoke-test.txt"),results);Application.Quit(failures==0?0:1);}
 }
}
#endif
