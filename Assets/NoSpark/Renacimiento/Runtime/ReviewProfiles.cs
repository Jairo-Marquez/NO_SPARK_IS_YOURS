using System;
using System.IO;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity
{
    // Profile selection, not another save model or writer. Every operation uses FixtureRepository.
    public static class ReviewProfiles
    {
        public static string Active {get;private set;}
        static string newPatioProfile;

        internal static void MarkNewPatio(string profile) => newPatioProfile = profile;

        internal static bool ConsumeNewPatio(string profile)
        {
            bool fresh = profile != null && string.Equals(newPatioProfile,profile,StringComparison.OrdinalIgnoreCase);
            newPatioProfile = null;
            return fresh;
        }
        public static string LatestError {get;private set;}="";
        public static bool LatestCanalFlow { get; private set; }
        public static float Master=.72f,Ambience=.65f,Effects=.8f,TextScale=1,AimSensitivity=1;
        public static bool ReducedMotion=false,AimAssist=false,ArrowMovement=false,HighContrast=false;
        public static string Create(bool reviewAtTesa=false,RescueReviewStart rescueStart=RescueReviewStart.Passage)
        {
            string id=ReviewRoot.LocalPlayer||UmbralReview.Selected?DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+"-"+Guid.NewGuid().ToString("N").Substring(0,12):DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+Guid.NewGuid().ToString("N");
            string path=Path.Combine(FixtureRepository.AllowedRoot,"Profiles",id);
            if(UmbralReview.Selected&&Path.Combine(path,"r04-synthetic.json.tmp-"+new string('0',32)).Length>=260)throw new PathTooLongException("Extrae la Alpha en una carpeta con una ruta mÃ¡s corta. El progreso anterior permanece intacto.");
            using(var repo=new FixtureRepository(path,(TesituraReview.Selected||FaroReview.FullCampaign)?WorldGraph.TesituraContent:CosturaReview.Selected?WorldGraph.CosturaContent:UmbralReview.Selected?WorldGraph.EvolutionContent:null))repo.Commit((TesituraReview.Selected||FaroReview.FullCampaign)?new SaveData{Content=WorldGraph.TesituraContent}:CosturaReview.Selected?CosturaReview.InitialSnapshot():FoundryExpeditionReview.RenacerRescueSelected?GameSession.StartRescue(rescueStart):FoundryExpeditionReview.RenacerR08ASelected?GameSession.StartArrival(reviewAtTesa):FoundryExpeditionReview.Selected?FoundryExpeditionReview.InitialSnapshot(FoundryExpeditionReview.TramaSelected):new SaveData{Content=EvolutionReview.Selected?WorldGraph.EvolutionContent:FinalReview.Selected?WorldGraph.FinalContent:EcosReview.Selected?WorldGraph.EcosContent:ExpansionReview.Selected?WorldGraph.ExpansionContent:FoundryExpeditionReview.Selected?WorldGraph.ExpeditionContent:FoundryReview.Selected?WorldGraph.FoundryContent:StableIds.Content},0);
            Active=path;LatestError="";return path;
        }
        public static bool Select(string path)
        {try{using(var repo=new FixtureRepository(path,(TesituraReview.Selected||FaroReview.FullCampaign)?WorldGraph.TesituraContent:CosturaReview.Selected?WorldGraph.CosturaContent:UmbralReview.Selected?WorldGraph.EvolutionContent:FoundryExpeditionReview.TramaSelected&&!FoundryExpeditionReview.DownstreamSelected?WorldGraph.ExpeditionContent:null)){var snapshot=repo.Load();if(!snapshot.Valid()||FoundryExpeditionReview.TramaSelected&&(!snapshot.ExpeditionSnapshot||snapshot.Revision==0||snapshot.ArchiveSnapshot&&!FoundryExpeditionReview.ArchiveSelected))return false;LatestCanalFlow=snapshot.ExpeditionCanalFlow;
                LatestError=repo.Recovered && ReviewRoot.LocalPlayer
                ? "Se ha recuperado la última copia válida de Historia."
                : "";
            }
            Active=path;
            return true;}catch(Exception e) when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||e is ArgumentException){LatestError=ReviewRoot.LocalPlayer?ReviewRoot.Explain(e):e.Message;return false;}}
        public static string FindLatest()
        {
            newPatioProfile=null;LatestError="";Active=null;LatestCanalFlow=false;string root=ReviewRoot.ValidateChild(Path.Combine(FixtureRepository.AllowedRoot,"Profiles"),FixtureRepository.AllowedRoot);if(!Directory.Exists(root))return null;
            var paths=Directory.GetDirectories(root);Array.Sort(paths,StringComparer.Ordinal);Array.Reverse(paths);
            foreach(var path in paths)
            {
                if(ReviewRoot.LocalPlayer)
                {
                    string saved=ReviewRoot.ValidateChild(Path.Combine(path,"historia.json"),root);
                    if(!File.Exists(saved) && !File.Exists(ReviewRoot.ValidateChild(saved+".bak",root)))continue;
                }
                if(Select(path))return path;
                if(UmbralReview.Selected||ReviewRoot.LocalPlayer)
                {
                    if(LatestError=="") LatestError="No se reconoce el guardado. Se ha conservado intacto.";
                    Active=null;
                    return null;
                }
            }
            return null;
        }
        public static void Direct(){Active=null;newPatioProfile=null;}
    }
}

