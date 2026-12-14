using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 public static class UmbralOptions {
   [Serializable] sealed class Values {public int version=2;public float master,ambience,effects,text,sensitivity=1;public bool reduced,assist,arrows,highContrast;public int width,height;public bool borderless;}
  static readonly Vector2Int[] windowSizes={new Vector2Int(960,540),new Vector2Int(1280,720),new Vector2Int(1600,900),new Vector2Int(1920,1080)};
  static Vector2Int savedSize,previousSize;
  static FullScreenMode previousMode;
  static bool savedBorderless;
  static bool changed;
  static bool allowRetry;
  static float displayDeadline;
  public static bool DisplayPending=>displayDeadline>0;
  public static int DisplaySeconds=>Mathf.Max(0,Mathf.CeilToInt(displayDeadline-Time.unscaledTime));
  public static bool DraftBorderless {get;private set;}
  public static Vector2Int DraftSize {get;private set;}
  static bool CanFit(Vector2Int size)=>size.x<=Screen.currentResolution.width&&size.y<=Screen.currentResolution.height;
  static bool SupportedSize(Vector2Int size)=>Array.IndexOf(windowSizes,size)>=0;
  public static void BeginDisplayDraft(){DraftBorderless=savedSize.x>0?savedBorderless:Screen.fullScreenMode==FullScreenMode.FullScreenWindow;DraftSize=savedSize.x>0?savedSize:new Vector2Int(1280,720);if(!CanFit(DraftSize))DraftSize=windowSizes[0];}
  public static void AdjustDisplayMode(){if(!DisplayPending)DraftBorderless=!DraftBorderless;}
  public static void AdjustDisplaySize(int direction){
   if(DisplayPending||direction==0||DraftBorderless)return;
   int index=Array.IndexOf(windowSizes,DraftSize);
   int next=Mathf.Clamp(index+Math.Sign(direction),0,windowSizes.Length-1);
   if(CanFit(windowSizes[next]))DraftSize=windowSizes[next];
  }
  static void ApplyDisplay(Vector2Int size,bool borderless){
   if(borderless){var desktop=Screen.currentResolution;Screen.SetResolution(desktop.width,desktop.height,FullScreenMode.FullScreenWindow);}
   else Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
  }
  public static void PreviewDisplay(){
   if(DisplayPending||!SupportedSize(DraftSize)||!CanFit(DraftSize))return;
   previousSize=new Vector2Int(Screen.width,Screen.height);previousMode=Screen.fullScreenMode;
   displayDeadline=Time.unscaledTime+12;
   ApplyDisplay(DraftSize,DraftBorderless);
  }
  public static void ConfirmDisplay(){
   if(!DisplayPending)return;
   if(DisplaySeconds==0){CancelDisplay();return;}
   if(DraftBorderless?Screen.fullScreenMode!=FullScreenMode.FullScreenWindow:Screen.fullScreenMode!=FullScreenMode.Windowed||Screen.width!=DraftSize.x||Screen.height!=DraftSize.y)return;
   savedSize=DraftSize;savedBorderless=DraftBorderless;displayDeadline=0;changed=true;Save();
  }
  public static void CancelDisplay(){
   if(!DisplayPending)return;
   displayDeadline=0;
   Screen.SetResolution(previousSize.x,previousSize.y,previousMode);
   // Unity applies the resolution at the end of the frame. Restore the draft from captured values.
   DraftBorderless=previousMode==FullScreenMode.FullScreenWindow;
   if(!DraftBorderless&&SupportedSize(previousSize))DraftSize=previousSize;
   else if(savedSize.x>0&&CanFit(savedSize))DraftSize=savedSize;
  }
  public static string Error {get;private set;}="";
   public static void Adjust(int i,int direction,bool confirm){
    if(i>=0&&i<9&&(direction!=0||i==3&&confirm||i>=6&&confirm))changed=true;
   if(i==0)ReviewProfiles.Master=Mathf.Clamp01(ReviewProfiles.Master+direction*.05f);
   if(i==1)ReviewProfiles.Ambience=Mathf.Clamp01(ReviewProfiles.Ambience+direction*.05f);
   if(i==2)ReviewProfiles.Effects=Mathf.Clamp01(ReviewProfiles.Effects+direction*.05f);
   if(i==3&&(direction!=0||confirm))ReviewProfiles.ReducedMotion=!ReviewProfiles.ReducedMotion;
    if(i==4)ReviewProfiles.TextScale=Mathf.Clamp(ReviewProfiles.TextScale+direction*.05f,1,1.15f);
    if(i==5)ReviewProfiles.AimSensitivity=Mathf.Clamp(ReviewProfiles.AimSensitivity+direction*.1f,.5f,1.5f);
    if(i==6&&(direction!=0||confirm))ReviewProfiles.AimAssist=!ReviewProfiles.AimAssist;
    if(i==7&&(direction!=0||confirm))ReviewProfiles.ArrowMovement=!ReviewProfiles.ArrowMovement;
    if(i==8&&(direction!=0||confirm))ReviewProfiles.HighContrast=!ReviewProfiles.HighContrast;
  }
  static bool SettingsEnabled=>UmbralReview.Selected||FoundryExpeditionReview.TramaSelected;
  static string FileName=>ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Root,FoundryExpeditionReview.TramaSelected?"trama-options.json":"umbral-options.json"),ReviewRoot.Root);
  public static void Load(){
   if(!SettingsEnabled||!ReviewRoot.IsConfigured)return;
   Error="";allowRetry=true;savedSize=default;displayDeadline=0;changed=false;
   try{
    if(!File.Exists(FileName))return;
    var v=JsonUtility.FromJson<Values>(File.ReadAllText(FileName));
    if(v==null||(v.version!=1&&v.version!=2)||!Valid(v.master)||!Valid(v.ambience)||!Valid(v.effects)||v.text<1||v.text>1.15f||float.IsNaN(v.text))throw new InvalidDataException("Opciones incompatibles. Se conservó el archivo anterior.");
    ReviewProfiles.Master=v.master;ReviewProfiles.Ambience=v.ambience;ReviewProfiles.Effects=v.effects;ReviewProfiles.TextScale=v.text;ReviewProfiles.ReducedMotion=v.reduced;ReviewProfiles.AimSensitivity=v.version>=2?Mathf.Clamp(v.sensitivity,.5f,1.5f):1;ReviewProfiles.AimAssist=v.version>=2&&v.assist;ReviewProfiles.ArrowMovement=v.version>=2&&v.arrows;ReviewProfiles.HighContrast=v.version>=2&&v.highContrast;
    if(TesituraReview.BetaSelected||PulidoMaestroReview.Selected){var size=new Vector2Int(v.width,v.height);if(SupportedSize(size)&&CanFit(size)){savedSize=size;savedBorderless=v.borderless;ApplyDisplay(size,v.borderless);}}
   }catch(Exception e)when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||e is ArgumentException){allowRetry=false;Error="Las opciones no se reconocen. Se conserva el archivo anterior.";Debug.LogWarning(Error);}
  }
  static bool Valid(float v)=>!float.IsNaN(v)&&v>=0&&v<=1;
  public static void Save(){if(!SettingsEnabled||!ReviewRoot.IsConfigured||(TesituraReview.BetaSelected||PulidoMaestroReview.Selected||FoundryExpeditionReview.TramaSelected)&&!changed)return;string tmp=null;try{string p=FileName;
   if (!string.IsNullOrEmpty(Error) && !allowRetry) return;
   ReviewRoot.ValidateChild(p+".bak",ReviewRoot.Root);tmp=p+".tmp-"+Guid.NewGuid().ToString("N");var v=new Values{master=ReviewProfiles.Master,ambience=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects,text=ReviewProfiles.TextScale,reduced=ReviewProfiles.ReducedMotion,sensitivity=ReviewProfiles.AimSensitivity,assist=ReviewProfiles.AimAssist,arrows=ReviewProfiles.ArrowMovement,highContrast=ReviewProfiles.HighContrast,width=savedSize.x,height=savedSize.y,borderless=savedBorderless};using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){byte[] bytes=System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(v,true));f.Write(bytes,0,bytes.Length);f.Flush(true);}if(File.Exists(p))File.Replace(tmp,p,p+".bak");else File.Move(tmp,p);Error="";changed=false;}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){Error="No se pudieron guardar las opciones. Revisa el espacio y los permisos.";Debug.LogWarning(Error);}finally{if(tmp!=null&&File.Exists(tmp))try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}}}
 }
}
