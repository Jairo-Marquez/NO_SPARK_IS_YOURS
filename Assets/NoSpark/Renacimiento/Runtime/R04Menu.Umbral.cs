using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 public sealed partial class R04Menu {
  public void HandleUmbralOptions(){
   if(TesituraReview.BetaSelected||PulidoMaestroReview.Selected){HandleBetaOptions();return;}
   if(Input.UIBack){page="main";focus=0;UmbralOptions.Save();return;}
   if(Input.UINext)focus=Mathf.Min(8,focus+1);if(Input.UIPrevious)focus=Mathf.Max(0,focus-1);
   UmbralOptions.Adjust(focus,Input.UIAdjust,Input.UIConfirm);
   if(Input.UIConfirm&&focus==8){page="main";focus=0;UmbralOptions.Save();}
  }
  void DrawUmbralOptions(){
   if(TesituraReview.BetaSelected||PulidoMaestroReview.Selected){DrawBetaOptions();return;}
   GUI.Label(new Rect(1220,330,560,60),"Opciones",title);
   string[] names={"Volumen general","M\u00fasica y ambientes","Efectos","Movimiento reducido","Texto de interfaz","Sensibilidad de apuntado","Asistencia de apuntado","Preset de movimiento","Alto contraste"};
   for(int i=0;i<names.Length;i++){
    float y=370+i*54;GUI.Label(new Rect(1230,y,530,32),(focus==i?"> ":"")+names[i]+" \u00b7 "+OptionValue(i),small);
    if(GUI.Button(new Rect(1640,y,75,27),"-")){focus=i;UmbralOptions.Adjust(i,-1,false);}
    if(GUI.Button(new Rect(1720,y,55,27),"+")){focus=i;UmbralOptions.Adjust(i,1,false);}
   }
   Button(8,"Volver",875);GUI.Label(new Rect(1230,930,530,48),"Arriba/abajo \u00b7 elegir   izquierda/derecha \u00b7 ajustar   Esc \u00b7 volver",small);
  }
  string OptionValue(int i){
   if(i==0)return ReviewProfiles.Master.ToString("P0");if(i==1)return ReviewProfiles.Ambience.ToString("P0");if(i==2)return ReviewProfiles.Effects.ToString("P0");if(i==3)return ReviewProfiles.ReducedMotion?"S\u00ed":"No";if(i==4)return ReviewProfiles.TextScale.ToString("0.00")+"x";if(i==5)return ReviewProfiles.AimSensitivity.ToString("0.0x");if(i==6)return ReviewProfiles.AimAssist?"S\u00ed":"No";if(i==7)return ReviewProfiles.ArrowMovement?"Flechas":"WASD";return ReviewProfiles.HighContrast?"S\u00ed":"No";
  }
  bool betaControls;GUIStyle betaOptionButton;
  void OpenBetaOptions(){betaControls=false;UmbralOptions.BeginDisplayDraft();}
  void LeaveBetaOptions(){UmbralOptions.CancelDisplay();UmbralOptions.Save();page="main";focus=0;}
  void HandleBetaOptions(){
   if(UmbralOptions.DisplayPending){if(Input.UIBack||UmbralOptions.DisplaySeconds==0)UmbralOptions.CancelDisplay();else if(Input.UIConfirm)UmbralOptions.ConfirmDisplay();return;}
   if(betaControls){if(Input.UIBack||Input.UIConfirm){betaControls=false;focus=12;}return;}
   if(Input.UIBack){LeaveBetaOptions();return;}
   if(Input.UINext)focus=Mathf.Min(13,focus+1);if(Input.UIPrevious)focus=Mathf.Max(0,focus-1);AdjustBetaOption(focus,Input.UIAdjust,Input.UIConfirm);
  }
  void AdjustBetaOption(int row,int direction,bool confirm){
   if(row<9)UmbralOptions.Adjust(row,direction,confirm);else if(row==9&&(direction!=0||confirm))UmbralOptions.AdjustDisplayMode();else if(row==10)UmbralOptions.AdjustDisplaySize(direction);else if(row==11&&confirm)UmbralOptions.PreviewDisplay();else if(row==12&&confirm)betaControls=true;else if(row==13&&confirm)LeaveBetaOptions();
  }
  void DrawBetaOptions(){
   if(betaOptionButton==null)betaOptionButton=new GUIStyle(GUI.skin.button){wordWrap=true};betaOptionButton.fontSize=small.fontSize;
   if(UmbralOptions.DisplayPending){GUI.Label(new Rect(1220,330,560,72),"Conservar la pantalla?",title);GUI.Label(new Rect(1220,435,560,90),"Se restaurar\u00e1 el modo anterior en "+UmbralOptions.DisplaySeconds+" s.",small);if(GUI.Button(new Rect(1220,580,265,66),"Conservar \u00b7 Enter / A",betaOptionButton))UmbralOptions.ConfirmDisplay();if(GUI.Button(new Rect(1495,580,265,66),"Revertir \u00b7 Esc / B",betaOptionButton))UmbralOptions.CancelDisplay();return;}
   if(betaControls){GUI.Label(new Rect(1220,330,560,65),"Controles de PC",title);GUI.Label(new Rect(1220,410,550,345),"WASD o flechas \u00b7 mover\nSensibilidad y asistencia \u00b7 apuntado\nRat\u00f3n \u00b7 apuntar   Izquierdo \u00b7 aguja\nEspacio \u00b7 esquivar   Q \u00b7 pulso\nE \u00b7 leer, usar o cruzar\nE / X \u00b7 prestar; Derecho / RB \u00b7 ordenar\nR \u00b7 recuperar el latido   K \u00b7 banco   V \u00b7 cambiar aguja\nM \u00b7 mapa   Esc \u00b7 pausa",small);if(GUI.Button(new Rect(1220,777,550,54),"Volver \u00b7 Esc / B",betaOptionButton)){betaControls=false;focus=12;}return;}
   GUI.Label(new Rect(1220,307,560,42),"Opciones",title);var size=UmbralOptions.DraftSize;string[] values={"Volumen general \u00b7 "+ReviewProfiles.Master.ToString("P0"),"M\u00fasica y ambientes \u00b7 "+ReviewProfiles.Ambience.ToString("P0"),"Efectos \u00b7 "+ReviewProfiles.Effects.ToString("P0"),"Movimiento reducido \u00b7 "+(ReviewProfiles.ReducedMotion?"S\u00ed":"No"),"Texto \u00b7 "+ReviewProfiles.TextScale.ToString("0.00")+"x","Sensibilidad \u00b7 "+ReviewProfiles.AimSensitivity.ToString("0.0x"),"Asistencia \u00b7 "+(ReviewProfiles.AimAssist?"S\u00ed":"No"),"Movimiento \u00b7 "+(ReviewProfiles.ArrowMovement?"Flechas":"WASD"),"Contraste \u00b7 "+(ReviewProfiles.HighContrast?"Alto":"Normal"),"Modo \u00b7 "+(UmbralOptions.DraftBorderless?"Pantalla sin bordes":"Ventana"),UmbralOptions.DraftBorderless?"Resoluci\u00f3n \u00b7 escritorio":"Resoluci\u00f3n \u00b7 "+size.x+" x "+size.y,"Aplicar pantalla","Ver controles","Volver"};
   for(int row=0;row<values.Length;row++){float y=350+row*39;if(row<11){GUI.Label(new Rect(1220,y,420,34),(focus==row?"> ":"")+values[row],small);bool enabled=GUI.enabled;GUI.enabled=enabled&&(row!=10||!UmbralOptions.DraftBorderless);if(GUI.Button(new Rect(1645,y,54,32),"-",betaOptionButton)){focus=row;AdjustBetaOption(row,-1,false);}if(GUI.Button(new Rect(1707,y,54,32),"+",betaOptionButton)){focus=row;AdjustBetaOption(row,1,false);}GUI.enabled=enabled;}else if(GUI.Button(new Rect(1220,y,541,34),(focus==row?">  ":"")+values[row],betaOptionButton)){focus=row;AdjustBetaOption(row,0,true);}}
   GUI.Label(new Rect(1220,930,550,40),"Arriba/abajo \u00b7 elegir   izquierda/derecha \u00b7 ajustar   Enter \u00b7 activar",small);
  }
 }
}
