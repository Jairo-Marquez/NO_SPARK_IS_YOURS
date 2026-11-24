using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // One edition chosen before storage/host creation. No save schema or gameplay flag.
    public static class IntegrationReview
    {
        public const string Key="NoSpark.Trama.Integration.T065", Product="NoSparkTrama-T065-20261115";
        public static bool IsEdition(string value)=>value==Product;
        public static bool Selected {get {
#if UNITY_EDITOR
            return NavigationReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return NavigationReview.Selected||IsEdition(Application.productName);
#endif
        }}
        public static void ValidateCampaign(string path)
        {
            if(NavigationReview.Selected){NavigationReview.ValidateCampaign(path);return;}
            string id=path==null?"":Path.GetFileName(path.Replace('\\','/'));
#if UNITY_EDITOR
            if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
            if(!id.StartsWith("trama-expansion-review-t065-",StringComparison.Ordinal)&&!id.StartsWith("trama-expansion-qa-t065-",StringComparison.Ordinal)&&!id.StartsWith("trama-expansion-editor-t065-",StringComparison.Ordinal))throw new ArgumentException("T06.5 requiere su propia campaña; otras ediciones están protegidas.");
        }
    }
}
