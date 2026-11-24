using System;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity
{
    public static class ReviewStorageBootstrap
    {
        public const string RootKey="NoSpark.Forja.ReviewRoot",ReopenKey="NoSpark.Forja.ReviewReopen";
        public static string AuthorizedParent=>ReviewRoot.AuthorizedParent;
        public static bool IsConfigured=>ReviewRoot.IsConfigured;
        public static void ValidateReopen(string root){ReviewRoot.Configure(root,true);ReviewRoot.Release();}
        public static string Error {get;private set;}="";
        public static void ConfigureArguments(string[] args)
        {
            string path=null;bool reopen=false;
            for(int i=0;i<args.Length;i++)
            {
                if(args[i]=="--review-root"){if(path!=null||i+1>=args.Length||args[i+1].StartsWith("--",StringComparison.Ordinal))throw new ArgumentException("Exactly one --review-root value required");path=args[++i];}
                else if(args[i]=="--review-reopen"){if(reopen)throw new ArgumentException("Duplicate --review-reopen");reopen=true;}
            }
if(PulidoMaestroReview.Selected){PulidoMaestroReview.Configure(args,path,reopen);return;}
if(TesituraReview.Selected){TesituraReview.Configure(args,path,reopen);return;}
if(LatidoVivoReview.Selected){LatidoVivoReview.Configure(args,path,reopen);return;}
if(ConvergenciaReview.Selected){ConvergenciaReview.Configure(args,path,reopen);return;}
if(CosturaReview.Selected){CosturaReview.Configure(args,path,reopen);return;}
if(FaroReview.Selected&&path==null){if(reopen)throw new ArgumentException("Explicit root required for reopen");FaroReview.Configure(args);return;}
if(UmbralReview.Selected){if(path==null){if(reopen)throw new ArgumentException("Explicit root required for reopen");UmbralReview.ConfigurePortable();}else{if(FaroReview.Selected&&!System.IO.Path.GetFileName(path.Replace('\\','/')).StartsWith("umbral-qa-faro-",StringComparison.Ordinal))throw new ArgumentException("Explicit FARO roots are reserved for synthetic QA");UmbralReview.Validate(path);ReviewRoot.Configure(path,reopen);}return;}
#if !UNITY_EDITOR
            // Edition admission guard before ReviewRoot touches a campaign; storage contract remains unchanged.
            if(Application.productName.StartsWith("NoSparkDespertar",StringComparison.Ordinal))ValidateDespertarCampaign(path);
            if(SinergiaReview.IsEdition(Application.productName))SinergiaReview.ValidateCampaign(path);
            if(ExpansionReview.IsEdition(Application.productName))ExpansionReview.ValidateCampaign(path);
            if(FoundryExpeditionReview.IsEdition(Application.productName))FoundryExpeditionReview.ValidateCampaign(path);else if(FoundryReview.IsEdition(Application.productName))FoundryReview.ValidateCampaign(path);
            if(VinculoReview.IsEdition(Application.productName))VinculoReview.ValidateCampaign(path,Application.productName);
#endif
            if(UmbralReview.Selected&&path==null){if(reopen)throw new ArgumentException("Reopen requires an explicit root");UmbralReview.ConfigurePortable();}
            else {if(UmbralReview.Selected)UmbralReview.Validate(path);ReviewRoot.Configure(path,reopen);}
        }
        public static void ValidateDespertarCampaign(string path)
        {
            string id=path==null?"":System.IO.Path.GetFileName(path.Replace('\\','/'));
            if(!id.StartsWith("despertar-review-",StringComparison.Ordinal)&&!id.StartsWith("despertar-qa-",StringComparison.Ordinal))throw new ArgumentException("DESPERTAR requires its own new campaign; original/QA profiles from other editions are rejected before access");
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Initialize()
        {
            Error="";
            try
            {
#if UNITY_EDITOR
                if(!ReviewRoot.IsConfigured)ReviewRoot.Configure(UnityEditor.SessionState.GetString(RootKey,""),UnityEditor.SessionState.GetBool(ReopenKey,false));
                UnityEditor.SessionState.SetBool(ReopenKey,true);
#else
                ConfigureArguments(Environment.GetCommandLineArgs());
#endif
                if(UmbralReview.Selected)UmbralOptions.Load();
                Application.quitting-=Release;Application.quitting+=Release;
            }
            catch(Exception e)
            {
                Error="No se pudo abrir el almacenamiento: "+e.Message;Debug.LogError(Error);
#if !UNITY_EDITOR
                if(UmbralReview.Selected)UmbralPlatform.ShowStorageError(Error);
#endif
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit(2);
#endif
            }
        }
        public static void Release(){if(UmbralReview.Selected)UmbralOptions.Save();foreach(var host in UnityEngine.Object.FindObjectsByType<R01Host>())host.ReleaseForReview();ReviewProfiles.Direct();R01Host.FixtureOverride=null;ReviewRoot.Release();}
    }
}

