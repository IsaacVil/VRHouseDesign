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
  // Keyboard walking is a desktop preview aid. XR locomotion comes exclusively from tracked physical movement.
  public float speed=1.8f;CharacterController body;bool triggerBefore,gripBefore,menuBefore,exitBefore;HouseInteraction held,focus;
  Vector3 previousRoomOffset;float pitch,yaw,fall;public bool Flying {get;private set;}bool floorTracking,xr;
  readonly List<XRInputSubsystem> subsystems=new();
  public HouseInteraction Focus=>focus;
  public bool XRActive=>xr;
  void Awake(){body=GetComponent<CharacterController>();}
  void Start(){Physics.IgnoreLayerCollision(2,9,true);SubsystemManager.GetSubsystems(subsystems);foreach(var s in subsystems)floorTracking|=s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);yaw=transform.eulerAngles.y;if(teleportMarker)teleportMarker.gameObject.SetActive(false);}
  void OnEnable(){Application.onBeforeRender+=TrackHead;}
  void OnDisable(){Application.onBeforeRender-=TrackHead;Cursor.lockState=CursorLockMode.None;if(pointer)pointer.enabled=false;}
  void TrackHead(){var d=InputDevices.GetDeviceAtXRNode(XRNode.Head);if(!d.isValid)return;xr=true;d.TryGetFeatureValue(CommonUsages.devicePosition,out var p);d.TryGetFeatureValue(CommonUsages.deviceRotation,out var q);head.localPosition=p+(floorTracking?Vector3.zero:Vector3.up*1.65f);head.localRotation=q;}
  void Hand(Transform t,InputDevice d){d.TryGetFeatureValue(CommonUsages.devicePosition,out var p);d.TryGetFeatureValue(CommonUsages.deviceRotation,out var q);t.localPosition=p+(floorTracking?Vector3.zero:Vector3.up*1.65f);t.localRotation=q;}
  public void HandleMenuButtons(bool primary,bool secondary){
   var e=HouseEnvironment.Instance;
   if(secondary&&!exitBefore&&e.DroneActive)e.ToggleDrone();
   if(primary&&!menuBefore)e.ToggleMenu();menuBefore=primary;exitBefore=secondary;
  }
  void Update(){
   TrackHead();var l=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);var r=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
   bool trigger=false,grip=false,menu=false,exit=false;Vector2 move=Vector2.zero;
   if(xr){
    Hand(leftHand,l);Hand(rightHand,r);
    // Deliberately never read either stick: no artificial translation, snap turn or teleport in Quest.
    r.TryGetFeatureValue(CommonUsages.triggerButton,out trigger);r.TryGetFeatureValue(CommonUsages.gripButton,out grip);
    r.TryGetFeatureValue(CommonUsages.primaryButton,out menu);r.TryGetFeatureValue(CommonUsages.secondaryButton,out exit);
    leftHand.gameObject.SetActive(l.isValid);rightHand.gameObject.SetActive(r.isValid);
   }else{
    leftHand.gameObject.SetActive(false);rightHand.gameObject.SetActive(false);var k=Keyboard.current;var m=Mouse.current;
    if(k!=null){move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));trigger=k.eKey.isPressed;grip=k.gKey.isPressed;menu=k.tabKey.isPressed;exit=k.escapeKey.isPressed;if(k.escapeKey.wasPressedThisFrame)Cursor.lockState=CursorLockMode.None;}
    if(m!=null){if(m.rightButton.wasPressedThisFrame)Cursor.lockState=CursorLockMode.Locked;if(Cursor.lockState==CursorLockMode.Locked){var delta=m.delta.ReadValue();yaw+=delta.x*.1f;pitch=Mathf.Clamp(pitch-delta.y*.1f,-80,80);transform.rotation=Quaternion.Euler(0,yaw,0);head.localRotation=Quaternion.Euler(pitch,0,0);}trigger|=m.leftButton.isPressed;}
   }
   HandleMenuButtons(menu,exit);
   if(Flying)move=Vector2.zero;
   body.height=Mathf.Clamp(head.localPosition.y+.15f,1,2.4f);var trackedOffset=new Vector3(head.localPosition.x,0,head.localPosition.z);body.center=(xr?previousRoomOffset:trackedOffset)+Vector3.up*(body.height*.5f);
   var f=head.forward;f.y=0;f.Normalize();var right=head.right;right.y=0;right.Normalize();
   if(body.enabled){fall=body.isGrounded?-1:Mathf.Max(fall-9.81f*Time.deltaTime,-15);var physical=xr?transform.TransformVector(trackedOffset-previousRoomOffset):Vector3.zero;body.Move(physical+(Vector3.ClampMagnitude(f*move.y+right*move.x,1)*speed+Vector3.up*fall)*Time.deltaTime);if(xr)transform.position-=physical;}
   body.center=trackedOffset+Vector3.up*(body.height*.5f);previousRoomOffset=trackedOffset;
   var origin=xr?rightHand:head;var ray=new Ray(origin.position,origin.forward);focus=null;
   if((!Flying||HouseEnvironment.Instance.menu.activeSelf)&&Physics.Raycast(ray,out var hit,3,~((1<<2)|(1<<10)),QueryTriggerInteraction.Ignore))focus=hit.collider.GetComponentInParent<HouseInteraction>();
   hint.text=focus&&!HouseEnvironment.Instance.menu.activeSelf?focus.Hint:"";
   if(trigger&&!triggerBefore&&focus){focus.Use();if(r.isValid)r.SendHapticImpulse(0,.2f,.06f);}
   if(grip&&!gripBefore&&focus){held=focus;held.BeginGrab(origin.position);}
   if(grip&&held)held.Drag(origin.position);if(!grip&&held){held.EndGrab();held=null;}
   triggerBefore=trigger;gripBefore=grip;
  }
  // Render after the drone has moved the rig. A desktop ray starting inside the camera never becomes a triangle.
  void LateUpdate(){
   if(!pointer)return;pointer.enabled=xr&&focus&&(!Flying||HouseEnvironment.Instance.menu.activeSelf);
   if(!pointer.enabled)return;
   var ray=new Ray(rightHand.position+rightHand.forward*.08f,rightHand.forward);
   if(Physics.Raycast(ray,out var hit,3,~((1<<2)|(1<<10)),QueryTriggerInteraction.Ignore)){
    pointer.positionCount=2;pointer.SetPosition(0,ray.origin);pointer.SetPosition(1,hit.point);pointer.startColor=pointer.endColor=new Color(.95f,.92f,.78f);
   }else pointer.enabled=false;
  }
  public void SetFlying(bool on){Flying=on;body.enabled=!on;fall=0;if(pointer)pointer.enabled=false;if(!xr){pitch=on?24:0;head.localRotation=Quaternion.Euler(pitch,0,0);}}
  public void FaceYaw(float angle){transform.rotation=Quaternion.Euler(0,angle,0);yaw=angle;}
  // Internal placement only: initialization, returning from drone, and automated scene tests. No user teleport action.
  public void Teleport(Vector3 p,float angle){body.enabled=false;var offset=head.position-transform.position;offset.y=0;transform.position=p-offset+Vector3.up*.04f;transform.RotateAround(head.position,Vector3.up,Mathf.DeltaAngle(transform.eulerAngles.y,angle));yaw=transform.eulerAngles.y;body.enabled=!Flying;fall=0;}
 }
}
