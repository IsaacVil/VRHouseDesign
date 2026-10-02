using UnityEngine;
using System.Linq;
using UnityEngine.Video;
namespace CasaPatio {
 public enum InteractionKind { Door, Blind, Light, Television, Appliance, Pet, Day, Rain, Music, Tour, Home, Menu, Drone, Secret }
 public class HouseInteraction : MonoBehaviour {
  public InteractionKind kind;
  public string title, description;
  public Transform movingPart;
  public Vector3 openEuler = new Vector3(0,90,0);
  public LightCircuit circuit;
  public Renderer indicator;
  public VideoPlayer video;
  public AudioSource sound;
  public Transform head;public float idleWag=8;
  public int parameter;
  public bool active;
  Quaternion closedRotation,tailBase,headBase; Vector3 closedScale; float amount; bool held;
  Vector3 grabHand;Vector3 grabDirection; float grabStart; float heldAngle;
  public string Hint => title + "  ·  " + (kind==InteractionKind.Door ? "Gatillo: abrir / Grip: jalar" : kind==InteractionKind.Blind ? "Gatillo: alternar / Grip: jalar" : kind==InteractionKind.Light ? (parameter==0?"Gatillo: encender / apagar":"Gatillo: regular intensidad") : "Gatillo: interactuar");
  void Awake() { if(movingPart){closedRotation=movingPart.localRotation;closedScale=movingPart.localScale;tailBase=movingPart.rotation;} if(head)headBase=head.rotation; }
  void Start(){
#if UNITY_ANDROID && !UNITY_EDITOR
   if(video){video.source=VideoSource.Url;video.url=Application.streamingAssetsPath+"/tvVideo.mp4";}
#endif
  }
  public void Use(){
   var env=HouseEnvironment.Instance;
   // Hidden button: plays its song once, pausing the background music; pressing again stops it.
   if(kind==InteractionKind.Secret){bool stop=FindObjectsByType<HouseInteraction>().Any(a=>a.kind==InteractionKind.Secret&&a.sound&&a.sound.isPlaying);foreach(var other in FindObjectsByType<HouseInteraction>().Where(a=>a.kind==InteractionKind.Secret)){if(other.sound)other.sound.Stop();other.active=false;}active=!stop;if(active){sound.Play();env.SetAura(true);env.Notify(description);}else{sound.Stop();env.SetAura(false);}return;}
   if(sound) sound.Play();
   switch(kind){
    case InteractionKind.Day: env.SetDay(parameter); break;
    case InteractionKind.Rain: env.ToggleRain();break;
    case InteractionKind.Music: env.ToggleMusic();break;
    case InteractionKind.Tour: env.NextTour();break;
    case InteractionKind.Home: env.Notify("Camina físicamente para explorar");break;
    case InteractionKind.Menu: env.ToggleMenu();break;
    case InteractionKind.Drone: env.ToggleDrone();break;
    case InteractionKind.Light:
     if(!circuit)break;
     if(parameter==0)circuit.Toggle();else circuit.Dim();
     env.Notify(title+" · "+(circuit.on?Mathf.RoundToInt(circuit.level*100)+" %":"apagada"));break;
    case InteractionKind.Television:
     active=!active; if(video){if(active)video.Play();else if(!FindObjectsByType<HouseInteraction>().Any(a=>a!=this&&a.kind==InteractionKind.Television&&a.active))video.Pause();}
     if(indicator)indicator.enabled=active;break;
    case InteractionKind.Pet:
     active=true;CancelInvoke(nameof(StopPet));Invoke(nameof(StopPet),3);env.Notify(description);break;
    default:active=!active;break;
   }
  }
  void StopPet(){active=false;}
  public void BeginGrab(Vector3 hand){if((kind!=InteractionKind.Door&&kind!=InteractionKind.Blind)||!movingPart)return;held=true;grabHand=hand;grabDirection=hand-movingPart.position;grabDirection.y=0;grabStart=amount;heldAngle=amount;}
  public void Drag(Vector3 hand){if(!held)return;if(kind==InteractionKind.Blind){heldAngle=Mathf.Clamp01(grabStart-(hand.y-grabHand.y)/.35f);return;}var d=hand-movingPart.position;d.y=0;if(d.sqrMagnitude>.015f) heldAngle=Mathf.Clamp01(grabStart+Vector3.SignedAngle(grabDirection,d,Vector3.up)/openEuler.y);}
  public void EndGrab(){if(!held)return;held=false;active=amount>.35f;}
  void Update(){
   if(kind==InteractionKind.Secret){if(active&&!sound.isPlaying){active=false;HouseEnvironment.Instance.SetAura(false);}return;}
   amount=Mathf.MoveTowards(amount,held?heldAngle:(active?1:0),Time.deltaTime*2.4f);
   if(kind==InteractionKind.Pet){
    // Tail wags around the vertical; petting speeds it up and the head nods.
    if(movingPart)movingPart.rotation=Quaternion.AngleAxis(Mathf.Sin(Time.time*(active?16:2.2f))*(active?30:idleWag),Vector3.up)*tailBase;
    if(head)head.rotation=Quaternion.AngleAxis(active?Mathf.Sin(Time.time*7)*9:0,transform.right)*headBase;
    return;
   }
   if(!movingPart)return;
   if(kind==InteractionKind.Door) movingPart.localRotation=closedRotation*Quaternion.Euler(openEuler*amount);
   if(kind==InteractionKind.Blind){var s=closedScale;s.y=Mathf.Lerp(closedScale.y,.06f,amount);movingPart.localScale=s;}
   if(kind==InteractionKind.Appliance&&active)movingPart.Rotate(0,0,Time.deltaTime*180,Space.Self);
   // Rocker tilts with the on/off state; the dimmer knob turns with the level.
   if(kind==InteractionKind.Light&&circuit)movingPart.localRotation=closedRotation*(parameter==0?Quaternion.Euler(circuit.on?-9:9,0,0):Quaternion.Euler(0,0,-circuit.Output*240));
  }
 }
}
