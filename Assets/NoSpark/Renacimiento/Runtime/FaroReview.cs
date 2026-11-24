using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 // Storage policy only: existing guarded environment, profiles and single repository remain authoritative.
 public static class FaroReview {
  public const string Key="NoSpark.Faro.Alpha",Product="NoSparkFaro-Alpha1";
  public static bool FullCampaign=>Selected;
  public static bool Selected {get {
#if UNITY_EDITOR
   return CosturaReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
   return CosturaReview.Selected||Application.productName==Product;
#endif
  }}
  public static string UserParent(string userBase)=>Path.Combine(userBase,"NoSpark","Faro","UmbralData","ReviewRuns");
  public static void Configure(string[] args){
   string userBase=null,id="umbral-review-faro";bool portable=false;
   for(int i=0;i<args.Length;i++){
    if(args[i]=="--faro-user-base"){if(userBase!=null||i+1>=args.Length||args[i+1].StartsWith("--",StringComparison.Ordinal))throw new ArgumentException("Una sola base de guardado explícita requerida");userBase=args[++i];}
    else if(args[i]=="--faro-profile"){if(id!="umbral-review-faro"||i+1>=args.Length)throw new ArgumentException("Perfil duplicado o ausente");id=args[++i];if(!id.StartsWith("umbral-review-faro-",StringComparison.Ordinal)&&!id.StartsWith("umbral-qa-faro-",StringComparison.Ordinal))throw new ArgumentException("Perfil FARO requerido");}
    else if(args[i]=="--faro-portable"){if(portable)throw new ArgumentException("Modo portátil duplicado");portable=true;}
   }
   if(portable&&userBase!=null)throw new ArgumentException("Elige almacenamiento de usuario o portátil");
   string parent=portable?Path.GetFullPath(Path.Combine(Application.dataPath,"..","FaroPortable","UmbralData","ReviewRuns")):UserParent(userBase??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData));
   ReviewRoot.UsePortableParent(parent);
   // Validate before querying existence. Never enumerate or auto-import legacy distributions.
   string root=ReviewRoot.ValidateRoot(Path.Combine(parent,id));ReviewRoot.Configure(root,Directory.Exists(root));
   for(int i=0;i<args.Length;i++)if(args[i]=="--faro-export"||args[i]=="--faro-import"){
    if(i+1>=args.Length)throw new ArgumentException("Falta el perfil o paquete de transferencia");
    string result=args[i]=="--faro-export"?ProfileTransfer.Export(args[++i],WorldGraph.EvolutionContent):ProfileTransfer.Import(args[++i],WorldGraph.EvolutionContent);
    Debug.Log("FARO transferencia explícita conservadora: "+result);
   }
  }
 }
}
