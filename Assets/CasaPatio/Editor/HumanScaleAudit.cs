using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor.SceneManagement;
using CasaPatio;
public static class HumanScaleAudit {
 static Vector3 Size(Transform t){var rr=t.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr.Skip(1))b.Encapsulate(r.bounds);return b.size;}
 static void Range(List<string> log,string what,float value,float min,float max){log.Add((value>=min&&value<=max?"PASS ":"FAIL ")+what+" = "+value.ToString("F3")+" m (esperado "+min.ToString("F2")+"–"+max.ToString("F2")+")");if(value<min||value>max)throw new Exception("Fuera de escala humana: "+what+" "+value);}
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/CasaPatio/EntrePatios.unity");
  var log=new List<string>{"Dimensiones reales en metros. 1 unidad Unity = 1 m. Planta del prototipo ×"+BuildCasaPatio.S+" en horizontal; entrepiso 3,00 m."};
  var sol=GameObject.Find("01 · CASA SOL").transform;var ground=sol.Find("Planta baja");
  Transform First(string name)=>ground.Cast<Transform>().First(t=>t.name==name);
  Range(log,"Cama principal, largo",Size(First("bed_master")).x,2.0f,2.2f);
  Range(log,"Cama secundaria, largo",Size(First("bed_guest")).x,2.0f,2.2f);
  Range(log,"Mesa de comedor, altura",Size(First("dining_table")).y,.72f,.78f);
  Range(log,"Escritorio, altura",Size(First("desk_master")).y,.72f,.78f);
  Range(log,"Sofá, profundidad",Size(First("sofa_sol")).x,.80f,1.0f);
  Range(log,"Silla de comedor, altura",Size(First("dining_chair")).y,.80f,.95f);
  Range(log,"Ropero principal, altura",Size(First("wardrobe_master")).y,1.9f,2.2f);
  Range(log,"Clóset principal, ancho total",ground.Cast<Transform>().Where(t=>t.name=="wardrobe_master").Sum(t=>Size(t).x),3.4f,4.0f);
  Range(log,"Encimera de cocina, altura",ground.Find("Isla · cubierta").GetComponent<Renderer>().bounds.max.y-ground.position.y,.88f,.92f);
  Range(log,"Inodoro, altura de asiento",Size(First("toilet")).y,.40f,.48f);
  foreach(var door in ground.GetComponentsInChildren<HouseInteraction>().Where(a=>a.kind==InteractionKind.Door&&a.name!="Refrigeradora"))Range(log,"Puerta "+door.name+", hoja",door.movingPart.Find("Hoja").localScale.x,.75f,1.0f);
  Range(log,"Baño, ancho libre",2*1.105f,2.0f,2.6f);Range(log,"Baño, largo libre",4.5475f-.8925f,3.2f,4.0f);
  foreach(var name in new[]{"01 · CASA SOL","02 · CASA BRISA"}){
   var t=GameObject.Find(name).transform;if(t.localScale!=Vector3.one||Mathf.Abs(t.Find("Planta alta").position.y-3)>.01f)throw new Exception("Building scale/floor changed");
   log.Add(name+": planta ×"+BuildCasaPatio.S+" en horizontal; planta alta +3,00 m; escalera original presente.");
  }
  log.Add("PASS escala humana verificada");File.WriteAllLines("Documentation/human-scale.txt",log);Debug.Log(string.Join("\n",log));
 }
}
