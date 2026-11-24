using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Presentation {
  int umbralPauseChoice;
  void HandleUmbralPause(){var i=host.Input;if(i.UINext)umbralPauseChoice=Mathf.Min(6,umbralPauseChoice+1);if(i.UIPrevious)umbralPauseChoice=Mathf.Max(0,umbralPauseChoice-1);UmbralOptions.Adjust(umbralPauseChoice-1,i.UIAdjust,i.UIConfirm);if(i.UIConfirm){if(umbralPauseChoice==0){UmbralOptions.Save();host.ResumeFromUI();}if(umbralPauseChoice==6){UmbralOptions.Save();host.ReturnToMenu();}}}
  void DrawUmbralPause(float w){
   Panel(new Rect(w/2-325,130,650,440));FinalLabel(new Rect(w/2-300,143,600,42),"Un respiro",true);
   string[] values={"Continuar","Volumen general · "+ReviewProfiles.Master.ToString("P0"),"Música y ambientes · "+ReviewProfiles.Ambience.ToString("P0"),"Efectos · "+ReviewProfiles.Effects.ToString("P0"),"Movimiento reducido · "+(ReviewProfiles.ReducedMotion?"Sí":"No"),"Texto · "+ReviewProfiles.TextScale.ToString("0.00")+"×","Volver al menú"};
   for(int n=0;n<7;n++){float y=193+n*43;if(GUI.Button(new Rect(w/2-300,y,470,36),(n==umbralPauseChoice?"› ":"")+values[n])){umbralPauseChoice=n;if(n==0){UmbralOptions.Save();host.ResumeFromUI();}else if(n==6){UmbralOptions.Save();host.ReturnToMenu();}else if(n==4)UmbralOptions.Adjust(3,0,true);}if(n>0&&n<6){if(GUI.Button(new Rect(w/2+180,y,45,36),"−"))UmbralOptions.Adjust(n-1,-1,false);if(GUI.Button(new Rect(w/2+232,y,45,36),"+"))UmbralOptions.Adjust(n-1,1,false);}}
   FinalLabel(new Rect(w/2-300,503,600,40),"↑↓ / cruceta · elegir   ←→ · ajustar   Enter / A · confirmar");
  }
 }
}
