using UnityEngine;
namespace CasaPatio {
 // Renders a fixed camera into a surface while the visitor is nearby. For mirrors the camera sits on the glass
 // looking straight out, so the mirror shows what is directly in front of it.
 public class LiveView : MonoBehaviour {
  public Camera viewCamera;public Renderer surface;public bool mirror;public Transform viewer;public float interval=.2f;float nextFrame;
  void LateUpdate(){
   if(!viewCamera||!surface||!viewer||Time.time<nextFrame||Vector3.Distance(viewer.position,transform.position)>7)return;
   nextFrame=Time.time+interval;
   surface.enabled=false;viewCamera.Render();surface.enabled=true;
  }
 }
}
