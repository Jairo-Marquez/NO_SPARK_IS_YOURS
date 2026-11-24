using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Edition admission only. Uses the existing storage, session and gameplay authorities.
    public static class VinculoReview
    {
        public const string Product="NoSparkVinculo-V03-V02-20261114";
        public const string NarrativeProduct="NoSparkVinculo-V05-V02-20261114";
        public static bool IsNarrativeEdition(string product)=>string.Equals(product,NarrativeProduct,StringComparison.Ordinal);
        public static bool IsEdition(string product)=>string.Equals(product,Product,StringComparison.Ordinal)||IsNarrativeEdition(product);
        public static bool NarrativePlayer=>PlayerCandidate&&IsNarrativeEdition(Application.productName);
        public static string PlayerLabel(string product)=>IsNarrativeEdition(product)?"VÍNCULO V05 · identidad narrativa experimental · Player":string.Equals(product,Product,StringComparison.Ordinal)?"OPERACIÓN VÍNCULO · V03 · aventura V02 · diseño provisional":"";
        public static bool IsQaCampaign(string path,string product)=>IsEdition(product)&&CampaignId(path).StartsWith(IsNarrativeEdition(product)?"vinculo-v05-qa-":"vinculo-v03-qa-",StringComparison.Ordinal);
        static string CampaignId(string path)=>path==null?"":Path.GetFileName(path.Replace('\\','/'));
        public static bool PlayerCandidate {
            get {
#if UNITY_EDITOR
                return false;
#else
                return IsEdition(Application.productName);
#endif
            }
        }
        public static void ValidateCampaign(string path)=>ValidateCampaign(path,Product);
        public static void ValidateCampaign(string path,string product)
        {
            if(!IsEdition(product))throw new ArgumentException("Edición VÍNCULO desconocida; almacenamiento rechazado.");
            string id=CampaignId(path),prefix=IsNarrativeEdition(product)?"vinculo-v05-":"vinculo-v03-";
            if(!id.StartsWith(prefix+"review-",StringComparison.Ordinal)&&!id.StartsWith(prefix+"qa-",StringComparison.Ordinal))throw new ArgumentException("VÍNCULO requiere una campaña propia de su edición; campaña ajena rechazada antes de acceso a almacenamiento.");
        }
    }
}
