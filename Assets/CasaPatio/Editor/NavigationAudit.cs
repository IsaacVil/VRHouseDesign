using UnityEngine;
using UnityEditor.SceneManagement;
using CasaPatio;
using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
public static class NavigationAudit {
 public static void Run(){
  EditorSceneManager.OpenScene("Assets/CasaPatio/EntrePatios.unity");var env=UnityEngine.Object.FindAnyObjectByType<HouseEnvironment>();env.menu.SetActive(false);
  foreach(var a in UnityEngine.Object.FindObjectsByType<HouseInteraction>())if(a.kind==InteractionKind.Door)a.movingPart.localRotation=Quaternion.Euler(a.openEuler);
  Physics.SyncTransforms();var log=new List<string>{"Circulación con puertas abiertas; cápsula de radio 23 cm entre 27 y 152 cm sobre el piso."};int errors=0;
  // House-local grid: the whole scaled footprint plus the private patio.
  const float step=.08f,minX=-6.3f,minZ=-7.8f;const int nx=158,nz=233;
  foreach(var house in new[]{GameObject.Find("01 · CASA SOL"),GameObject.Find("02 · CASA BRISA")})for(int level=0;level<2;level++){
   float y=level*3+.03f;
   bool[,] free=new bool[nx,nz],seen=new bool[nx,nz];var colliders=new Collider[64];
   for(int x=0;x<nx;x++)for(int z=0;z<nz;z++){
    Vector3 at=house.transform.TransformPoint(new Vector3(minX+x*step,y,minZ+z*step));
    int n=Physics.OverlapCapsuleNonAlloc(at+Vector3.up*.27f,at+Vector3.up*1.52f,.23f,colliders,~((1<<2)|(1<<9)),QueryTriggerInteraction.Ignore);
    bool clear=true;for(int j=0;j<n;j++)if(!colliders[j].GetComponent<Walkable>()){clear=false;break;}
    free[x,z]=clear&&Physics.Raycast(at+Vector3.up*.1f,Vector3.down,out var floor,.25f)&&floor.collider.GetComponent<Walkable>()!=null;
   }
   var levelStops=env.tourStops.Where(t=>t.IsChildOf(house.transform)&&t.parent.name==(level==0?"Planta baja":"Planta alta")).ToArray();
   var entrance=house.transform.InverseTransformPoint(levelStops.First(t=>t.name.EndsWith("Entrada")).position);
   var queue=new Queue<Vector2Int>();var seed=new Vector2Int(Mathf.RoundToInt((entrance.x-minX)/step),Mathf.RoundToInt((entrance.z-minZ)/step));
   if(free[seed.x,seed.y]){seen[seed.x,seed.y]=true;queue.Enqueue(seed);}else{errors++;log.Add("FAIL entrance blocked: "+house.name+" level "+level);}
   var dirs=new[]{new Vector2Int(1,0),new Vector2Int(-1,0),new Vector2Int(0,1),new Vector2Int(0,-1)};
   while(queue.Count>0){var p=queue.Dequeue();foreach(var d in dirs){var v=p+d;if(v.x<0||v.y<0||v.x>=nx||v.y>=nz||seen[v.x,v.y]||!free[v.x,v.y])continue;seen[v.x,v.y]=true;queue.Enqueue(v);}}
   var tex=new Texture2D(nx,nz);for(int x=0;x<nx;x++)for(int z=0;z<nz;z++)tex.SetPixel(x,z,!free[x,z]?Color.black:seen[x,z]?new Color(.50f,.8f,.65f):Color.red);
   foreach(var stop in levelStops){
    var local=house.transform.InverseTransformPoint(stop.position);int x=Mathf.RoundToInt((local.x-minX)/step),z=Mathf.RoundToInt((local.z-minZ)/step);
    bool ok=x>=0&&x<nx&&z>=0&&z<nz&&seen[x,z];if(!ok)errors++;log.Add((ok?"PASS ":"FAIL ")+stop.name+" position="+stop.position);if(x>=0&&x<nx&&z>=0&&z<nz)tex.SetPixel(x,z,Color.blue);
   }
   tex.Apply();File.WriteAllBytes("Documentation/navigation-"+house.name.Substring(0,2)+"-level-"+level+".png",tex.EncodeToPNG());UnityEngine.Object.DestroyImmediate(tex);
  }
  log.Add("Unreachable/blocked stations: "+errors);File.WriteAllLines("Documentation/navigation-audit.txt",log);Debug.Log(string.Join("\n",log));if(errors>0)throw new Exception("Navigation audit failed: "+errors);
 }
}
