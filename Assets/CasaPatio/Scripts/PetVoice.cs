using UnityEngine;
namespace CasaPatio {
 // Unprompted sounds: every 10–30 s the pet makes a sound (quieter than its petting sound); rareChance of those use the rare clip instead.
 [RequireComponent(typeof(AudioSource))]
 public class PetVoice : MonoBehaviour {
  public AudioClip common,rare;[Range(0,1)]public float rareChance=.4f;[Range(0,1)]public float volume=.2f;public Vector2 interval=new Vector2(10,30);
  AudioSource voice;float next;
  void Awake(){voice=gameObject.AddComponent<AudioSource>();var template=GetComponent<AudioSource>();voice.spatialBlend=1;voice.rolloffMode=AudioRolloffMode.Linear;voice.minDistance=template.minDistance;voice.maxDistance=template.maxDistance;voice.volume=volume;voice.playOnAwake=false;Schedule();}
  void Schedule(){next=Time.time+Random.Range(interval.x,interval.y);}
  void Update(){if(Time.time<next)return;Schedule();var clip=rare&&Random.value<rareChance?rare:common;if(clip)voice.PlayOneShot(clip);}
 }
}
