using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 public static class LatidoVivoReview {
  public const string Product="NoSparkLatidoVivo-Experiencia-C01",Key="NoSpark.LatidoVivo";
  public static bool Selected {get {
#if UNITY_EDITOR
   return TesituraReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
   return TesituraReview.Selected||Application.productName==Product;
#endif
  }}
  public static void Configure(string[] args,string explicitRoot,bool reopen){
   string parent=Path.GetFullPath(Path.Combine(Application.dataPath,"..","LatidoVivoData","UmbralData","ReviewRuns"));
   string id="umbral-review-latido-vivo-direccion";bool specified=false;
   for(int i=0;i<args.Length;i++)if(args[i]=="--latido-vivo-profile"){if(specified||i+1>=args.Length)throw new ArgumentException("Un perfil LATIDO VIVO requerido");id=args[++i];specified=true;}
   if(!id.StartsWith("umbral-review-latido-vivo-",StringComparison.Ordinal))throw new ArgumentException("Identidad LATIDO VIVO requerida");
   if(explicitRoot!=null&&!Path.GetFileName(explicitRoot.Replace('\\','/')).StartsWith("umbral-qa-latido-vivo-",StringComparison.Ordinal))throw new ArgumentException("Raíz explícita reservada a QA sintética LATIDO VIVO");
   // Only this operation's exact earned QA root may be resumed by a corrected conductor, without copying or migration.
   const string earned="D:/Unity/OperacionLatidoVivo/Candidata03/Windows/LatidoVivoData/UmbralData/ReviewRuns/umbral-qa-latido-vivo-camp01";
   if(explicitRoot!=null&&Array.IndexOf(args,"--latido-vivo-resume")>=0&&Array.IndexOf(args,"--latido-vivo-campaign")>=0&&string.Equals(Path.GetFullPath(explicitRoot),Path.GetFullPath(earned),StringComparison.OrdinalIgnoreCase))parent=Path.GetDirectoryName(Path.GetFullPath(earned));
   ReviewRoot.UsePortableParent(parent);string root=explicitRoot??Path.Combine(parent,id);ReviewRoot.Configure(root,explicitRoot==null?Directory.Exists(root):reopen);
  }
 }
}
