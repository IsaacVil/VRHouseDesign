using System.Linq;
using UnityEngine;
namespace CasaPatio {
 // Lights wired to one wall plate: the rocker turns them on/off, the knob sets the level, and the fittings' glow follows both.
 public class LightCircuit : MonoBehaviour {
  public Light[] lights;public Renderer[] glows;public Color glowColor=new Color(1,.78f,.52f);
  public bool on=true;public float level=1;
  float[] baseIntensity;Material[] glowMaterials;
  public float Output=>on?level:0;
  void Awake(){baseIntensity=lights.Select(l=>l?l.intensity:0).ToArray();glowMaterials=glows.Where(g=>g).Select(g=>g.material).ToArray();Apply();}
  public void Toggle(){on=!on;Apply();}
  public void Dim(){on=true;level=level<=.26f?1:level-.25f;Apply();}
  public void Apply(){
   if(baseIntensity==null)return;
   for(int i=0;i<lights.Length;i++)if(lights[i])lights[i].intensity=baseIntensity[i]*Output;
   foreach(var m in glowMaterials)m.SetColor("_EmissionColor",glowColor*(2.2f*Output));
  }
 }
}
