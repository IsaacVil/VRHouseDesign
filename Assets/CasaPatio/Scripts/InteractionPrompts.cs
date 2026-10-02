using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
namespace CasaPatio {
 // Small depth-tested labels in the same mint text as the hint line: nearby objects only, no labels through walls or in
 // secondary camera textures. A faint offset shadow keeps them readable on light walls; they fade in as you approach.
 public class InteractionPrompts : MonoBehaviour {
  class Entry {public HouseInteraction action;public Transform label;public TextMesh text,shadow;public Vector3 localAnchor;public Collider collider;}
  static readonly Color Mint=new Color(.78f,1,.92f),Shade=new Color(.02f,.05f,.05f,.55f);
  readonly List<Entry> entries=new();HousePlayer player;float nextCheck;
  public int VisibleCount=>entries.Count(e=>e.label.gameObject.activeSelf);
  void Start(){
   player=GetComponent<HousePlayer>();
   foreach(var a in FindObjectsByType<HouseInteraction>()){
    if(a.transform.IsChildOf(HouseEnvironment.Instance.menu.transform))continue;
    var c=a.GetComponentsInChildren<Collider>().Where(x=>x.enabled).OrderByDescending(x=>x.gameObject.layer==9).FirstOrDefault();if(!c)continue;
    var root=new GameObject("Ayuda · "+a.title);root.layer=10;
    var text=MakeText(root,Mint);var shadowObject=new GameObject("Sombra");shadowObject.layer=10;shadowObject.transform.SetParent(root.transform,false);shadowObject.transform.localPosition=new Vector3(.0012f,-.0012f,.0015f);var shadow=MakeText(shadowObject,Shade);
    foreach(var rr in root.GetComponentsInChildren<Renderer>()){rr.shadowCastingMode=ShadowCastingMode.Off;rr.receiveShadows=false;}
    Vector3 anchor=c.bounds.center+Vector3.up*((a.kind==InteractionKind.Pet||a.kind==InteractionKind.Appliance||a.kind==InteractionKind.Television)?c.bounds.extents.y+.12f:.13f);
    entries.Add(new Entry{action=a,label=root.transform,text=text,shadow=shadow,localAnchor=a.transform.InverseTransformPoint(anchor),collider=c});root.SetActive(false);
   }
  }
  TextMesh MakeText(GameObject g,Color color){var t=g.AddComponent<TextMesh>();t.font=player.hint.font;t.fontSize=64;t.characterSize=.0105f;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=color;g.GetComponent<MeshRenderer>().sharedMaterial=HouseEnvironment.Instance.tourText.GetComponent<Renderer>().sharedMaterial;return t;}  // depth-tested world text, unlike the HUD
  string Label(HouseInteraction a){switch(a.kind){
   case InteractionKind.Pet:return "Acariciar";
   case InteractionKind.Light:return a.parameter==1?"Cambiar intensidad":player.Focus==a?(a.circuit.on?"Apagar luz":"Encender luz"):"Encender / Regular luz";
   case InteractionKind.Door:return "Abrir / Jalar";
   case InteractionKind.Blind:return "Jalar persiana";
   case InteractionKind.Television:return a.active?"Pausar TV":"Reproducir TV";
   case InteractionKind.Appliance:return a.active?"Apagar":"Encender";
   case InteractionKind.Secret:return HouseEnvironment.Instance.AuraActive?"aura farming · detener":"aura farming";
   default:return "Interactuar";
  }}
  void LateUpdate(){
   if(!player)return;
   bool refresh=Time.time>=nextCheck;if(refresh)nextCheck=Time.time+.12f;
   var camera=player.head;int visible=0;
   foreach(var e in entries){
    if(!e.action||!e.collider)continue;
    Vector3 target=e.collider.ClosestPoint(camera.position);float distance=Vector3.Distance(camera.position,target);
    if(refresh){
     bool show=!HouseEnvironment.Instance.menu.activeSelf&&!player.Flying&&distance<2.4f&&Vector3.Dot(camera.forward,(target-camera.position).normalized)>.15f;
     if(e.action.kind==InteractionKind.Light){if(e.action.parameter==1&&player.Focus!=e.action)show=false;if(e.action.parameter==0&&player.Focus&&player.Focus.kind==InteractionKind.Light&&player.Focus.circuit==e.action.circuit&&player.Focus.parameter==1)show=false;}
     if(show&&Physics.Raycast(camera.position,(target-camera.position).normalized,out var hit,distance+.025f,~((1<<2)|(1<<10)),QueryTriggerInteraction.Ignore))show=hit.collider.GetComponentInParent<HouseInteraction>()==e.action;
     if(show&&visible++>=4&&player.Focus!=e.action)show=false;
     e.label.gameObject.SetActive(show);
    }
    if(!e.label.gameObject.activeSelf)continue;
    var label=Label(e.action);e.text.text=e.shadow.text=label;var anchor=e.action.transform.TransformPoint(e.localAnchor);e.label.position=anchor+(camera.position-anchor).normalized*.09f;  // pulled towards the eye so walls and door leaves never cut the text
    e.label.rotation=Quaternion.LookRotation(e.label.position-camera.position);
    // Fully visible within 1.4 m, fading out towards 2.4 m; the focused object is always fully visible.
    float alpha=player.Focus==e.action?1:Mathf.Clamp01((2.4f-distance)/1f);var c=Mint;c.a=alpha;e.text.color=c;var sh=Shade;sh.a*=alpha;e.shadow.color=sh;
   }
  }
  void OnDestroy(){foreach(var e in entries)if(e.label)Destroy(e.label.gameObject);}
 }
}
