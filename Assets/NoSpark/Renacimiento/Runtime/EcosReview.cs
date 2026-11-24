using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Chosen before storage and host creation. Never inferred from a save file.
    public static class EcosReview
    {
        public const string Key="NoSpark.Ecos.E05",Product="NoSparkEcos-E05-20261115";
        public static bool Selected {get {
#if UNITY_EDITOR
            return FinalReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return FinalReview.Selected||Application.productName==Product;
#endif
        }}
        public static void ValidateCampaign(string path){
            if(FinalReview.Selected){FinalReview.ValidateCampaign(path);return;}
            string id=Path.GetFileName((path??"").Replace('\\','/'));
#if UNITY_EDITOR
            if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
            if(!id.StartsWith("ecos-qa-",StringComparison.Ordinal)&&!id.StartsWith("ecos-review-",StringComparison.Ordinal)&&!id.StartsWith("ecos-editor-",StringComparison.Ordinal))throw new ArgumentException("ECOS requiere su campaña propia nueva; otras ediciones no se abren ni migran.");
        }
    }
}
