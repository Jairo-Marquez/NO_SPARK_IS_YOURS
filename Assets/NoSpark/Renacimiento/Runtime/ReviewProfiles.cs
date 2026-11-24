using System;
using System.IO;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity
{
    // Profile selection, not another save model or writer. Every operation uses FixtureRepository.
    public static class ReviewProfiles
    {
        public static string Active {get;private set;}
        public static string LatestError {get;private set;}="";
        public static bool LatestCanalFlow { get; private set; }
        public static float Master=.72f,Ambience=.65f,Effects=.8f,TextScale=1,AimSensitivity=1;
        public static bool ReducedMotion=false,AimAssist=false,ArrowMovement=false,HighContrast=false;
        public static string Create()
        {
            string id=UmbralReview.Selected?DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+"-"+Guid.NewGuid().ToString("N").Substring(0,12):DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+"-"+Guid.NewGuid().ToString("N");
            string path=Path.Combine(FixtureRepository.AllowedRoot,"Profiles",id);
            if(UmbralReview.Selected&&Path.Combine(path,"r04-synthetic.json.tmp-"+new string('0',32)).Length>=260)throw new PathTooLongException("Extrae la Alpha en una carpeta con una ruta mÃ¡s corta. El progreso anterior permanece intacto.");
            using(var repo=new FixtureRepository(path,(TesituraReview.Selected||FaroReview.FullCampaign)?WorldGraph.TesituraContent:CosturaReview.Selected?WorldGraph.CosturaContent:UmbralReview.Selected?WorldGraph.EvolutionContent:null))repo.Commit((TesituraReview.Selected||FaroReview.FullCampaign)?new SaveData{Content=WorldGraph.TesituraContent}:CosturaReview.Selected?CosturaReview.InitialSnapshot():FoundryExpeditionReview.Selected?FoundryExpeditionReview.InitialSnapshot(FoundryExpeditionReview.TramaSelected):new SaveData{Content=EvolutionReview.Selected?WorldGraph.EvolutionContent:FinalReview.Selected?WorldGraph.FinalContent:EcosReview.Selected?WorldGraph.EcosContent:ExpansionReview.Selected?WorldGraph.ExpansionContent:FoundryExpeditionReview.Selected?WorldGraph.ExpeditionContent:FoundryReview.Selected?WorldGraph.FoundryContent:StableIds.Content},0);
            Active=path;LatestError="";return path;
        }
        public static bool Select(string path)
        {try{using(var repo=new FixtureRepository(path,(TesituraReview.Selected||FaroReview.FullCampaign)?WorldGraph.TesituraContent:CosturaReview.Selected?WorldGraph.CosturaContent:UmbralReview.Selected?WorldGraph.EvolutionContent:FoundryExpeditionReview.TramaSelected&&!FoundryExpeditionReview.DownstreamSelected?WorldGraph.ExpeditionContent:null)){var snapshot=repo.Load();if(!snapshot.Valid()||FoundryExpeditionReview.TramaSelected&&(!snapshot.ExpeditionSnapshot||snapshot.Revision==0||snapshot.ArchiveSnapshot&&!FoundryExpeditionReview.ArchiveSelected))return false;LatestCanalFlow=snapshot.ExpeditionCanalFlow;}Active=path;LatestError="";return true;}catch(Exception e) when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){LatestError=e.Message;return false;}}
        public static string FindLatest()
        {
            LatestError="";Active=null;LatestCanalFlow=false;string root=ReviewRoot.ValidateChild(Path.Combine(FixtureRepository.AllowedRoot,"Profiles"),FixtureRepository.AllowedRoot);if(!Directory.Exists(root))return null;
            var paths=Directory.GetDirectories(root);Array.Sort(paths,StringComparer.Ordinal);Array.Reverse(paths);
            foreach(var path in paths){if(Select(path))return path;if(UmbralReview.Selected){Active=null;return null;}}return null;
        }
        public static void Direct(){Active=null;}
    }
}

