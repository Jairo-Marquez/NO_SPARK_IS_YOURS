using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Chosen before ReviewRoot and the single host, independently of any stored content.
    public static class FinalReview
    {
        public const string Key="NoSpark.LatidoFinal.L08",Product="NoSparkLatidoFinal-L08-20261116";
        public static bool Selected {get{
#if UNITY_EDITOR
            return EvolutionReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return EvolutionReview.Selected||Application.productName==Product;
#endif
        }}
        public static void ValidateCampaign(string path){
            if(EvolutionReview.Selected){EvolutionReview.ValidateCampaign(path);return;}
            string id=Path.GetFileName((path??"").Replace('\\','/'));
#if UNITY_EDITOR
            if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
            if(!id.StartsWith("latido-qa-",StringComparison.Ordinal)&&!id.StartsWith("latido-review-",StringComparison.Ordinal)&&!id.StartsWith("latido-editor-",StringComparison.Ordinal))throw new ArgumentException("LATIDO FINAL requiere su campaña propia; no se abren ni migran partidas de otras ediciones.");
        }
    }
}
