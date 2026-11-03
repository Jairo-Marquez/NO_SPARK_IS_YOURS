using UnityEngine;using NoSpark.StageA;
namespace NoSpark.ViveroAlpha {
 public sealed class AlphaDirector:MonoBehaviour {
  StageASession s;int buds;public AlphaWallet Wallet {get;private set;}=new AlphaWallet();
  public void Built(StageASession owner){s=owner;buds=0;if(s.Phase==TrialPhase.Entry)Wallet=new AlphaWallet();}
  public bool TryBud(Vector2 p){if(buds>=4)return false;
   foreach(var r in s.Covers(s.RoomIndex))if(r.Contains(p))return false;
   if(Mathf.Abs(p.x)>8.5f||Mathf.Abs(p.y)>3)return false;
   if(!s.TrySpawnEnemy(EnemyKind.Brote,p))return false;buds++;return true;
  }
  void OnGUI(){if(!s||s.Input==null)return;
   if(s.Phase==TrialPhase.Finished || s.Phase==TrialPhase.Defeated)Wallet.End();
   if(s.Phase==TrialPhase.Workshop && GUI.Button(new Rect(16,Screen.height*.82f,300,32),"Curar 30 · 25 remaches (una vez)")){if(Wallet.BuyHeal())s.Player.Integrity.Heal(30);}
   GUI.Box(new Rect(16,Screen.height*.17f,230,32),$"REMACHES {Wallet.Money} · obtenidos {Wallet.Earned}");
   var style=new GUIStyle(GUI.skin.box){fontSize=18};
   foreach(var e in s.Enemies)if(e.kind==EnemyKind.Jardinero && e.Alive)
    GUI.Box(new Rect(Screen.width*.3f,Screen.height*.18f,Screen.width*.4f,38),$"JARDINERO DE VÁLVULAS · {e.Health:0}/3500",style);
  }
 }
}