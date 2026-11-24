using System;
using System.IO;
namespace NoSpark.Renacimiento.Unity
{
    public static class FoundryExpeditionReview
    {
        public const string Product="NoSparkFundicion-PrimeraExpedicion-C01";
        public const string TramaProduct="NoSparkFundicion-Trama-C03";
        public const string ArchiveProduct="NoSparkFundicion-Fichas-C05";
        public const string DispatchProduct="NoSparkFundicion-Fichas-C07";
        public const string ReturnProduct="NoSparkFundicion-Fichas-C08";
        public const string MapProduct="NoSparkFundicion-Fichas-C08-Mapa";
        public static bool RoomPlanSelected => UnityEngine.Application.productName==MapProduct;
        public static bool ArchiveSelected => IsArchiveEdition(UnityEngine.Application.productName);
        static bool IsArchiveEdition(string product)=>product==ArchiveProduct||product==DispatchProduct||product==ReturnProduct||product==MapProduct;
        public const string DownstreamProduct="NoSparkFundicion-Vivero-C04";
        public static bool DownstreamSelected => ArchiveSelected || string.Equals(UnityEngine.Application.productName, DownstreamProduct, StringComparison.Ordinal);
        public const string ProfilePrefix="expedicion-fundicion-";
        public static bool IsEdition(string product)=>string.Equals(product,Product,StringComparison.Ordinal)||string.Equals(product,TramaProduct,StringComparison.Ordinal)||string.Equals(product,DownstreamProduct,StringComparison.Ordinal)||IsArchiveEdition(product);
        public static bool TramaSelected => DownstreamSelected || string.Equals(UnityEngine.Application.productName, TramaProduct, StringComparison.Ordinal);
        public static bool PlayerCandidate
        {
            get
            {
#if UNITY_EDITOR
                return false;
#else
                return IsEdition(UnityEngine.Application.productName);
#endif
            }
        }
        public static bool Selected
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool("NoSpark.Fundicion.Expedition.C01",false);
#else
                return PlayerCandidate;
#endif
            }
        }
        public static void ValidateCampaign(string path)
        {
            string id=path==null?"":Path.GetFileName(path.Replace('\\','/'));
            if(!id.StartsWith(ProfilePrefix+"review-",StringComparison.Ordinal)&&!id.StartsWith(ProfilePrefix+"qa-",StringComparison.Ordinal))throw new ArgumentException("La primera expedición requiere un perfil propio.");
        }
        public static NoSpark.Renacimiento.SaveData InitialSnapshot(bool trama=false)
        {
            return new NoSpark.Renacimiento.SaveData
            {
                Content=NoSpark.Renacimiento.WorldGraph.ExpeditionContent,
                Restorations=new[]{NoSpark.Renacimiento.StableIds.Lighting,NoSpark.Renacimiento.WorldGraph.Air},
                UnlockedRoutes=new[]{NoSpark.Renacimiento.WorldGraph.East,NoSpark.Renacimiento.WorldGraph.Shortcuts},
                DiscoveredSpaces=new[]{NoSpark.Renacimiento.StableIds.Bank,NoSpark.Renacimiento.StableIds.Encounter,NoSpark.Renacimiento.StableIds.Beyond,NoSpark.Renacimiento.WorldGraph.FoundryEntry},
                ClearedSpaces=trama ? Array.Empty<string>() : new[]{NoSpark.Renacimiento.StableIds.Encounter},
                Equipment=new NoSpark.Renacimiento.EquipmentData{Needle=(int)NoSpark.Renacimiento.NeedleKind.Thrown,Pulse=(int)NoSpark.Renacimiento.PulseForm.Original},
                Temporary=new NoSpark.Renacimiento.TemporaryData{Space=NoSpark.Renacimiento.StableIds.Bank,Integrity=100,EncounterCleared=true},
                Checkpoint=NoSpark.Renacimiento.StableIds.Bank
            };
        }
    }
}
