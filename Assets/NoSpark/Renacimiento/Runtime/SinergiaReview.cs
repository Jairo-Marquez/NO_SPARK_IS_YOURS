using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Edition admission/composition only. No storage or gameplay authority.
    public static class SinergiaReview
    {
        public static bool IsEdition(string product)=>product!=null&&product.StartsWith("NoSparkSinergia-C-",StringComparison.Ordinal);
        public static bool PlayerCandidate {
            get {
#if UNITY_EDITOR
                return false;
#else
                return IsEdition(Application.productName);
#endif
            }
        }
        public static void ValidateCampaign(string path)
        {
            string id=path==null?"":Path.GetFileName(path.Replace('\\','/'));
            if(!id.StartsWith("sinergia-c-review-",StringComparison.Ordinal)&&!id.StartsWith("sinergia-c-qa-",StringComparison.Ordinal))throw new ArgumentException("SINERGIA C requires its own campaign; other editions/conditions rejected before storage access");
        }
    }
}
