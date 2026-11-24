using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 public static class ConvergenciaReview {
  public const string Product="NoSparkConvergencia-AlfaIntegral-C01",Key="NoSpark.Convergencia.Alfa";
  public static bool Selected {get {
#if UNITY_EDITOR
   return LatidoVivoReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
   return LatidoVivoReview.Selected||Application.productName==Product;
#endif
  }}
  public static void Configure(string[] args,string explicitRoot,bool reopen){
   string parent=Path.GetFullPath(Path.Combine(Application.dataPath,"..","ConvergenciaData","UmbralData","ReviewRuns"));
   string id="umbral-review-convergencia-direccion";bool specified=false;
   for(int i=0;i<args.Length;i++)if(args[i]=="--convergencia-profile"){if(specified||i+1>=args.Length)throw new ArgumentException("Un perfil CONVERGENCIA requerido");id=args[++i];specified=true;}
   if(!id.StartsWith("umbral-review-convergencia-",StringComparison.Ordinal))throw new ArgumentException("Identidad CONVERGENCIA requerida");
   if(explicitRoot!=null&&!Path.GetFileName(explicitRoot.Replace('\\','/')).StartsWith("umbral-qa-convergencia-",StringComparison.Ordinal))throw new ArgumentException("Raíz explícita reservada a QA sintética CONVERGENCIA");
   ReviewRoot.UsePortableParent(parent);string root=explicitRoot??Path.Combine(parent,id);ReviewRoot.Configure(root,explicitRoot==null?Directory.Exists(root):reopen);
  }
 }
}
