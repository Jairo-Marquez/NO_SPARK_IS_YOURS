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
#if NOSPARK_V4_PLAYER && !UNITY_EDITOR
            if (!FoundryExpeditionReview.RenacerOrientationSelected)
                throw new InvalidOperationException("Edición no reconocida.");
#if DEVELOPMENT_BUILD && NOSPARK_QA_BACKGROUND
            if (Array.IndexOf(args,"--review-root")>=0)
            {
                int i=Array.IndexOf(args,"--review-root");
                if(i+1>=args.Length || Array.LastIndexOf(args,"--review-root")!=i ||
                    !System.IO.Path.GetFileName(args[i+1]).StartsWith("expedicion-fundicion-qa-orientacion-fondo-",StringComparison.Ordinal))
                    throw new ArgumentException("Se requiere el perfil sintético de esta edición.");
                string qaParent=System.IO.Path.Combine(Environment.GetEnvironmentVariable("LOCALAPPDATA"),
                    "NoSparkPruebas","UmbralData","ReviewRuns");
                ReviewRoot.UsePortableParent(qaParent);
                FoundryExpeditionReview.ValidateCampaign(args[i+1]);
                ReviewRoot.Configure(args[i+1],Array.IndexOf(args,"--review-reopen")>=0);
                return;
            }
#endif
            foreach(string arg in args)
                if(arg.StartsWith("--",StringComparison.Ordinal)
#if DEVELOPMENT_BUILD && NOSPARK_QA_BACKGROUND
                    && arg!="--nosp-qa-background" && arg!="--nosp-qa-manifest"
#endif
                    )
                    throw new ArgumentException("El juego solo admite su perfil local.");
            ReviewRoot.ConfigurePlayer();
#else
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
#if NOSPARK_FRIENDS_STORAGE
            if (path == null && FoundryExpeditionReview.RenacerOrientationSelected)
            {
                if (reopen) throw new ArgumentException("Explicit root required for reopen");
                ConfigureFriendsStorage();
                return;
            }
#endif
            // Edition admission guard before ReviewRoot touches a campaign; storage contract remains unchanged.
            if(Application.productName.StartsWith("NoSparkDespertar",StringComparison.Ordinal))ValidateDespertarCampaign(path);
            if(SinergiaReview.IsEdition(Application.productName))SinergiaReview.ValidateCampaign(path);
            if(ExpansionReview.IsEdition(Application.productName))ExpansionReview.ValidateCampaign(path);
            if(FoundryExpeditionReview.IsEdition(Application.productName))FoundryExpeditionReview.ValidateCampaign(path);else if(FoundryReview.IsEdition(Application.productName))FoundryReview.ValidateCampaign(path);
            if(VinculoReview.IsEdition(Application.productName))VinculoReview.ValidateCampaign(path,Application.productName);
#endif
            if(UmbralReview.Selected&&path==null){if(reopen)throw new ArgumentException("Reopen requires an explicit root");UmbralReview.ConfigurePortable();}
            else {if(UmbralReview.Selected)UmbralReview.Validate(path);ReviewRoot.Configure(path,reopen);}
#endif
        }
#if NOSPARK_FRIENDS_STORAGE && !UNITY_EDITOR
        static void ConfigureFriendsStorage()
        {
            const string campaign = "expedicion-fundicion-review-orientacion-amigos";
            string localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrEmpty(localData))
                throw new InvalidOperationException("Windows no proporcionó una carpeta de datos para tu usuario.");

            string parent = System.IO.Path.Combine(localData, "NoSparkPlaytest1211", "UmbralData", "ReviewRuns");
            string profile = System.IO.Path.Combine(parent, campaign);
            FoundryExpeditionReview.ValidateCampaign(profile);
            ReviewRoot.UsePortableParent(parent);
            ReviewRoot.Configure(profile, System.IO.Directory.Exists(profile));
        }
#endif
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
#if NOSPARK_V4_PLAYER && !UNITY_EDITOR
                Error=ReviewRoot.Explain(e);
                Debug.LogError(Error);
                if (ReviewRoot.IsConfigured) ReviewRoot.Release();
#else
                Error="No se pudo abrir el almacenamiento: "+e.Message;Debug.LogError(Error);
#if !UNITY_EDITOR
                if(UmbralReview.Selected)UmbralPlatform.ShowStorageError(Error);
#endif
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
#else
                Application.Quit(2);
#endif
#endif
            }
        }
        public static void Release(){
            if (ReviewRoot.IsConfigured && FoundryExpeditionReview.TramaSelected)
            {
                foreach (var menu in UnityEngine.Object.FindObjectsByType<R04Menu>()) menu.StoreArenaRecord();
                UmbralOptions.Save();
            }
            if(UmbralReview.Selected)UmbralOptions.Save();foreach(var host in UnityEngine.Object.FindObjectsByType<R01Host>())host.ReleaseForReview();ReviewProfiles.Direct();R01Host.FixtureOverride=null;ReviewRoot.Release();}
    }
}

