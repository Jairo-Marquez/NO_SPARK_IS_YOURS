using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 public static class TesituraReview {
  public const string Product="NoSparkTesitura-Aventura-C01",Key="NoSpark.Tesitura";
  public const string BetaProduct="NoSparkUmbralBeta",BetaKey="NoSpark.UmbralBeta";
  public static bool BetaSelected {get{
#if UNITY_EDITOR
   return UnityEditor.SessionState.GetBool(BetaKey,false);
#else
   return Application.productName==BetaProduct;
#endif
  }}
  public static bool Selected {get{
#if UNITY_EDITOR
   return BetaSelected||PulidoMaestroReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
   return BetaSelected||PulidoMaestroReview.Selected||Application.productName==Product;
#endif
  }}
  public static void Configure(string[] args,string explicitRoot,bool reopen){
   if(BetaSelected){
    string betaParent=Path.GetFullPath(Path.Combine(Application.dataPath,"..","BetaData","UmbralData","ReviewRuns"));
    if(explicitRoot!=null&&!Path.GetFileName(explicitRoot.Replace('\\','/')).StartsWith("umbral-qa-tesitura-beta-",StringComparison.Ordinal))throw new ArgumentException("Raíz explícita reservada a QA de UMBRAL BETA.");
    ReviewRoot.UsePortableParent(betaParent);
    string betaRoot=ReviewRoot.ValidateRoot(explicitRoot??Path.Combine(betaParent,"umbral-review-beta"));
    ReviewRoot.Configure(betaRoot,explicitRoot==null?Directory.Exists(betaRoot):reopen);
    return;
   }
   string parent=Path.GetFullPath(Path.Combine(Application.dataPath,"..","TesituraData","UmbralData","ReviewRuns"));string id="umbral-review-tesitura-direccion";bool supplied=false;
   for(int i=0;i<args.Length;i++)if(args[i]=="--tesitura-profile"){if(supplied||i+1>=args.Length)throw new ArgumentException("Un perfil TESITURA requerido");id=args[++i];supplied=true;}
   if(!id.StartsWith("umbral-review-tesitura-",StringComparison.Ordinal))throw new ArgumentException("Identidad TESITURA requerida");
   if(explicitRoot!=null&&!Path.GetFileName(explicitRoot.Replace('\\','/')).StartsWith("umbral-qa-tesitura-",StringComparison.Ordinal))throw new ArgumentException("Raíz explícita reservada a QA sintética TESITURA");
   // Corrected internal builds may reopen only this operation's earned root, never a human or historical profile.
   const string earned="D:/Unity/OperacionTesitura/Candidata01/Windows/TesituraData/UmbralData/ReviewRuns/umbral-qa-tesitura-camp01";
   if(explicitRoot!=null&&Array.IndexOf(args,"--tesitura-resume")>=0&&Array.IndexOf(args,"--tesitura-campaign")>=0&&string.Equals(Path.GetFullPath(explicitRoot),Path.GetFullPath(earned),StringComparison.OrdinalIgnoreCase))parent=Path.GetDirectoryName(Path.GetFullPath(earned));
   ReviewRoot.UsePortableParent(parent);string root=explicitRoot??Path.Combine(parent,id);ReviewRoot.Configure(root,explicitRoot==null?Directory.Exists(root):reopen);
  }
 }
}
