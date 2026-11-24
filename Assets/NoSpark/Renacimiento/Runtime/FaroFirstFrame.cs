using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed class FaroFirstFrame:MonoBehaviour {
  bool updated,rendered;void Update(){if(!updated){FaroStartup.Mark("scene.firstUpdate");updated=true;}}
  void OnGUI(){if(!rendered&&Event.current.type==EventType.Repaint){FaroStartup.Mark("scene.firstGUIRepaint");rendered=true;}if(updated&&rendered)Destroy(gameObject);}
 }
}
