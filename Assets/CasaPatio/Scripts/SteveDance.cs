using UnityEngine;
namespace CasaPatio {
 // Steve appears in front of the visitor during aura farming and does the "6-7" dance: both arms held out in front,
 // palms up, see-sawing up and down in turn, with a little hop and a head bob. Parts pivot at the neck,
 // shoulders and hips (Tools/convert_steve.py).
 public class SteveDance : MonoBehaviour {
  public Transform head,body,armLeft,armRight,legLeft,legRight;public float tempo=2.3f;
  Quaternion headRest,armLeftRest,armRightRest,legLeftRest,legRightRest;Vector3 bodyRest,side,upright;float started;
  void Awake(){headRest=head.localRotation;armLeftRest=armLeft.localRotation;armRightRest=armRight.localRotation;legLeftRest=legLeft.localRotation;legRightRest=legRight.localRotation;bodyRest=transform.GetChild(0).localPosition;
   // The parts live in the FBX's own (Blender, Z-up) frame: express Steve's side and up axes in it.
   side=armLeft.parent.InverseTransformDirection(transform.right);upright=armLeft.parent.InverseTransformDirection(transform.up);}
  Quaternion Turn(float degrees,Vector3 axis)=>Quaternion.AngleAxis(degrees,axis);
  // Stands 2.2 m in front of the viewer on whatever floor is there, facing them.
  public void Appear(Transform viewer){
   var f=viewer.forward;f.y=0;if(f.sqrMagnitude<.01f)f=viewer.up;f.Normalize();var at=viewer.position+f*2.2f;
   if(Physics.Raycast(at+Vector3.up*.5f,Vector3.down,out var hit,6,~((1<<2)|(1<<9)|(1<<10)),QueryTriggerInteraction.Ignore))at=hit.point;else at.y=viewer.position.y-1.6f;
   transform.position=at;transform.rotation=Quaternion.LookRotation(-f);started=Time.time;gameObject.SetActive(true);  // the scene keeps him inactive until now
  }
  public void Vanish(){gameObject.SetActive(false);}
  void Update(){
   float t=(Time.time-started)*tempo*Mathf.PI*2,beat=Mathf.Sin(t);
   // Arms forward at shoulder height, see-sawing 22 degrees in opposite phase ("six" up, "seven" down).
   armLeft.localRotation=Turn(-78+beat*22,side)*armLeftRest;
   armRight.localRotation=Turn(-78-beat*22,side)*armRightRest;
   head.localRotation=Turn(Mathf.Sin(t*.5f)*12,upright)*Turn(Mathf.Sin(t*2)*6,side)*headRest;
   // A small hop on every beat with the legs stepping in turn (Minecraft legs have no knees, so he never sinks into the floor).
   float hop=Mathf.Abs(Mathf.Sin(t))*.03f;transform.GetChild(0).localPosition=bodyRest+Vector3.up*hop;
   legLeft.localRotation=Turn(beat*9,side)*legLeftRest;legRight.localRotation=Turn(-beat*9,side)*legRightRest;
  }
 }
}
