using System.Linq;
using UnityEngine;
using UnityEngine.Video;
namespace CasaPatio {
 // A single decoder and audio stream, spatially attached to the closest switched-on screen.
 public class TelevisionAudio : MonoBehaviour {
  public AudioSource source;HouseInteraction[] screens;
  void Start(){screens=FindObjectsByType<HouseInteraction>().Where(a=>a.kind==InteractionKind.Television).ToArray();}
  void LateUpdate(){var e=HouseEnvironment.Instance;if(!e||!source||screens==null)return;HouseInteraction nearest=null;float best=float.MaxValue;foreach(var tv in screens){if(!tv.active)continue;float d=(tv.transform.position-e.player.head.position).sqrMagnitude;if(d<best){best=d;nearest=tv;}}if(nearest)source.transform.position=nearest.transform.position;}
 }
}
