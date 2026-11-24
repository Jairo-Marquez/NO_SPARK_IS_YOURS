using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public static class FoundryReview
    {
        public const string Product="NoSparkVinculo-V07-Fundicion-20261114";
        public static bool IsEdition(string p)=>string.Equals(p,Product,StringComparison.Ordinal);
        public static bool Selected {get {
#if UNITY_EDITOR
            return UnityEditor.SessionState.GetBool("NoSpark.Vinculo.V07",false);
#else
            return IsEdition(Application.productName);
#endif
        }}
        public static void ValidateCampaign(string path)
        {
            string id=path==null?"":Path.GetFileName(path.Replace('\\','/'));
            if(!id.StartsWith("vinculo-v07-review-",StringComparison.Ordinal)&&!id.StartsWith("vinculo-v07-qa-",StringComparison.Ordinal))throw new ArgumentException("V07 requiere una campaña propia; no se abre almacenamiento de otra edición.");
        }
    }
}
