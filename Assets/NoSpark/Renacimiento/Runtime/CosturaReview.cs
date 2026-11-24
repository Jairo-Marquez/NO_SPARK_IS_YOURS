using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 public static class CosturaReview {
  public const string Key="NoSpark.Trama.Fase2.Costura",Product="NoSparkTrama-Costura-C05";
  public static bool Selected {get{
#if UNITY_EDITOR
   return ConvergenciaReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
   return ConvergenciaReview.Selected||Application.productName==Product;
#endif
  }}
  public static bool Demo=>Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--costura-demo")>=0;
  public static SaveData InitialSnapshot(){
   if(!Demo)return new SaveData{Content=WorldGraph.CosturaContent};
   var resource=Resources.Load<TextAsset>("NoSpark/Renacimiento/Costura/core-synthetic");if(!resource)throw new InvalidOperationException("Falta el escenario preparado de revisión");
   var d=FixtureRepository.Decode(resource.text);if(d.Content!=WorldGraph.CosturaContent||d.Revision!=0||d.FinalRestored||d.CosturaPriority!=0||d.Temporary.Space!=WorldGraph.FoundryStore||Array.Exists(d.DiscoveredSpaces,WorldGraph.CosturaSpace))throw new InvalidOperationException("Escenario de revisión inválido");return d;
  }
  public static void Configure(string[] args,string explicitRoot,bool reopen){
   string parent=Path.GetFullPath(Path.Combine(Application.dataPath,"..","CosturaFase5Data","UmbralData","ReviewRuns"));
   string id="umbral-review-costura-direccion";
   for(int i=0;i<args.Length;i++)if(args[i]=="--costura-profile"){if(i+1>=args.Length||id!="umbral-review-costura-direccion")throw new ArgumentException("Un perfil Costura requerido");id=args[++i];}
   if(!id.StartsWith("umbral-review-costura-",StringComparison.Ordinal))throw new ArgumentException("Identidad de revisión Costura requerida");
   ReviewRoot.UsePortableParent(parent);
   string root=explicitRoot??Path.Combine(parent,id);
   if(explicitRoot!=null&&!Path.GetFileName(root.Replace('\\','/')).StartsWith("umbral-qa-costura-",StringComparison.Ordinal))throw new ArgumentException("Raíz explícita reservada a QA sintética Costura");
   ReviewRoot.Configure(root,explicitRoot==null?Directory.Exists(root):reopen);
  }
 }
}
