using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using CommonUsages = UnityEngine.XR.CommonUsages;
using InputDevice = UnityEngine.XR.InputDevice;
namespace CasaPatio {
 [RequireComponent(typeof(CharacterController))]
 public class HousePlayer : MonoBehaviour {
  public Transform head,leftHand,rightHand;public LineRenderer pointer;public Transform teleportMarker;public TextMesh hint;
  public float speed=1.8f;CharacterController body;bool triggerBefore,gripBefore,menuBefore,teleportBefore,turnReady=true;HouseInteraction held,focus;
  float pitch,yaw,fall;public bool Flying {get;private set;}bool floorTracking;Vector3 teleportTarget;bool teleportValid;bool xr;readonly List<XRInputSubsystem> subsystems=new();
  void Awake(){body=GetComponent<CharacterController>();}
  void Start(){Physics.IgnoreLayerCollision(2,9,true);SubsystemManager.GetSubsystems(subsystems);foreach(var s in subsystems)floorTracking|=s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);yaw=transform.eulerAngles.y;}
  void OnEnable(){Application.onBeforeRender+=TrackHead;}
  void OnDisable(){Application.onBeforeRender-=TrackHead;Cursor.lockState=CursorLockMode.None;}
  void TrackHead(){var d=InputDevices.GetDeviceAtXRNode(XRNode.Head);if(!d.isValid)return;xr=true;d.TryGetFeatureValue(CommonUsages.devicePosition,out var p);d.TryGetFeatureValue(CommonUsages.deviceRotation,out var q);head.localPosition=p+(floorTracking?Vector3.zero:Vector3.up*1.65f);head.localRotation=q;}
  void Hand(Transform t,InputDevice d){d.TryGetFeatureValue(CommonUsages.devicePosition,out var p);d.TryGetFeatureValue(CommonUsages.deviceRotation,out var q);t.localPosition=p+(floorTracking?Vector3.zero:Vector3.up*1.65f);t.localRotation=q;}
  void Update(){
   TrackHead();var l=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);var r=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);bool trigger=false,grip=false,menuButton=false,tp=false;Vector2 move=Vector2.zero;Vector2 turn=Vector2.zero;
   if(xr){Hand(leftHand,l);Hand(rightHand,r);l.TryGetFeatureValue(CommonUsages.primary2DAxis,out move);r.TryGetFeatureValue(CommonUsages.primary2DAxis,out turn);r.TryGetFeatureValue(CommonUsages.triggerButton,out trigger);r.TryGetFeatureValue(CommonUsages.gripButton,out grip);r.TryGetFeatureValue(CommonUsages.secondaryButton,out menuButton);tp=turn.y>.65f;leftHand.gameObject.SetActive(l.isValid);rightHand.gameObject.SetActive(r.isValid);}
   else{
    leftHand.gameObject.SetActive(false);rightHand.gameObject.SetActive(false);var k=Keyboard.current;var m=Mouse.current;
    if(k!=null){move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));trigger=k.eKey.isPressed;grip=k.gKey.isPressed;menuButton=k.tabKey.isPressed;tp=k.tKey.isPressed;if(k.escapeKey.wasPressedThisFrame)Cursor.lockState=CursorLockMode.None;}
    if(m!=null){if(m.rightButton.wasPressedThisFrame)Cursor.lockState=CursorLockMode.Locked;if(Cursor.lockState==CursorLockMode.Locked){var delta=m.delta.ReadValue();yaw+=delta.x*.1f;pitch=Mathf.Clamp(pitch-delta.y*.1f,-80,80);transform.rotation=Quaternion.Euler(0,yaw,0);head.localRotation=Quaternion.Euler(pitch,0,0);}trigger|=m.leftButton.isPressed;}
   }
   if(Flying){move=Vector2.zero;turn=Vector2.zero;tp=false;}
   body.height=Mathf.Clamp(head.localPosition.y+.15f,1,2.4f);body.center=new Vector3(head.localPosition.x,body.height*.5f,head.localPosition.z);
   var f=head.forward;f.y=0;f.Normalize();var right=head.right;right.y=0;right.Normalize();var motion=Vector3.ClampMagnitude(f*move.y+right*move.x,1)*speed;
   if(body.enabled){fall=body.isGrounded?-1:Mathf.Max(fall-9.81f*Time.deltaTime,-15);body.Move((motion+Vector3.up*fall)*Time.deltaTime);}
   if(Mathf.Abs(turn.x)<.3f)turnReady=true;if(turnReady&&Mathf.Abs(turn.x)>.7f&&!tp){var p=head.position;transform.RotateAround(p,Vector3.up,Mathf.Sign(turn.x)*30);turnReady=false;}
   if(menuButton&&!menuBefore)HouseEnvironment.Instance.ToggleMenu();menuBefore=menuButton;
   var origin=xr?rightHand:head;var ray=new Ray(origin.position,origin.forward);
   if(tp){ShowTeleport(ray);hint.text=teleportValid?"Suelta el stick para viajar":"Apunta a una zona libre del suelo";}
   else{
    if(teleportBefore&&teleportValid)Teleport(teleportTarget,transform.eulerAngles.y);teleportMarker.gameObject.SetActive(false);pointer.positionCount=2;pointer.SetPosition(0,ray.origin);var end=ray.GetPoint(4);focus=null;
    if(Physics.Raycast(ray,out var hit,4,~(1<<2),QueryTriggerInteraction.Ignore)){end=hit.point;focus=hit.collider.GetComponentInParent<HouseInteraction>();}
    pointer.SetPosition(1,end);pointer.startColor=pointer.endColor=focus?new Color(.4f,1,.82f):new Color(.6f,.8f,.8f,.35f);hint.text=focus?focus.Hint:"";
    if(trigger&&!triggerBefore&&focus){focus.Use();if(r.isValid)r.SendHapticImpulse(0,.25f,.08f);}
    if(grip&&!gripBefore&&focus){held=focus;held.BeginGrab(origin.position);}
    if(grip&&held)held.Drag(origin.position);if(!grip&&held){held.EndGrab();held=null;}
   }
   if(HouseEnvironment.Instance.menu.activeSelf)hint.text="";
   triggerBefore=trigger;gripBefore=grip;teleportBefore=tp;
   if(!Flying&&transform.position.y < -5)Teleport(HouseEnvironment.Instance.home,HouseEnvironment.Instance.homeYaw);
  }
  void ShowTeleport(Ray ray){pointer.positionCount=25;Vector3 prev=ray.origin;teleportValid=false;Vector3 velocity=ray.direction*8;
   for(int i=0;i<25;i++){float t=i*.065f;Vector3 p=ray.origin+velocity*t+Vector3.down*(4.9f*t*t);pointer.SetPosition(i,p);
    if(i>0&&Physics.Linecast(prev,p,out var hit,~(1<<2),QueryTriggerInteraction.Ignore)){teleportTarget=hit.point;teleportValid=hit.normal.y>.85f&&hit.collider.GetComponent<Walkable>()!=null&&Clear(hit.point);for(int j=i;j<25;j++)pointer.SetPosition(j,hit.point);break;}prev=p;}
   pointer.startColor=pointer.endColor=teleportValid?new Color(.3f,1,.75f):new Color(1,.45f,.32f);teleportMarker.gameObject.SetActive(teleportValid);if(teleportValid)teleportMarker.position=teleportTarget+Vector3.up*.025f;
  }
  bool Clear(Vector3 p){foreach(var c in Physics.OverlapCapsule(p+Vector3.up*.35f,p+Vector3.up*1.7f,.26f,~(1<<2),QueryTriggerInteraction.Ignore))if(c!=body&&c.GetComponent<Walkable>()==null)return false;return true;}
  // Drone tour: the body stops colliding and walking; on PC the view tilts down towards the houses.
  public void SetFlying(bool on){Flying=on;body.enabled=!on;fall=0;if(!xr){pitch=on?24:0;head.localRotation=Quaternion.Euler(pitch,0,0);}}
  public void FaceYaw(float angle){transform.rotation=Quaternion.Euler(0,angle,0);yaw=angle;}
  public void Teleport(Vector3 p,float angle){body.enabled=false;var offset=head.position-transform.position;offset.y=0;transform.position=p-offset+Vector3.up*.04f;transform.RotateAround(head.position,Vector3.up,Mathf.DeltaAngle(transform.eulerAngles.y,angle));yaw=transform.eulerAngles.y;body.enabled=true;fall=0;}
 }
}
