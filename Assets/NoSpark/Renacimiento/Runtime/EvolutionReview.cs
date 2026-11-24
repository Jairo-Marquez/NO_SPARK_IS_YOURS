using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public static class EvolutionReview
    {
        public const string Key="NoSpark.Evolucion.E07",Product="NoSparkEvolucion-E07-20261116";
        public static bool Selected {get{
            if(PulsoReview.Selected)return true;
#if UNITY_EDITOR
            return UnityEditor.SessionState.GetBool(Key,false);
#else
            return Application.productName==Product;
#endif
        }}
        public static void ValidateCampaign(string path){
            if(PulsoReview.Selected){PulsoReview.Validate(path);return;}
            string id=Path.GetFileName((path??"").Replace('\\','/'));
#if UNITY_EDITOR
            if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
            if(!id.StartsWith("evolucion-qa-",StringComparison.Ordinal)&&!id.StartsWith("evolucion-review-",StringComparison.Ordinal)&&!id.StartsWith("evolucion-editor-",StringComparison.Ordinal))throw new ArgumentException("EVOLUCIÓN requiere una campaña propia; se conservan las partidas de otras ediciones.");
        }
    }
}
