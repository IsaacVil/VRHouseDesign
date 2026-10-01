using UnityEngine;
namespace CasaPatio {
 public class WorldTextAtlas : MonoBehaviour {
  public Font font;public Material material;
  void OnEnable(){Font.textureRebuilt+=Rebuild;Rebuild(font);}
  void OnDisable(){Font.textureRebuilt-=Rebuild;}
  void Rebuild(Font changed){if(changed==font&&material)material.mainTexture=font.material.mainTexture;}
 }
}
