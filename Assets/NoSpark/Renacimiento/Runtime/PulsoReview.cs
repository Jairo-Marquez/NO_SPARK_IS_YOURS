using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public static class PulsoReview
    {
        public const string Key="NoSpark.Pulso.P07",Product="NoSparkPulso-P07-20261116";
        public static bool Selected {get{
#if UNITY_EDITOR
            return UmbralReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return UmbralReview.Selected||Application.productName==Product;
#endif
        }}
        public static void Validate(string path){
            if(UmbralReview.Selected){UmbralReview.Validate(path);return;}
            string id=Path.GetFileName((path??"").Replace('\\','/'));
#if UNITY_EDITOR
            if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
            if(!id.StartsWith("pulso-qa-",StringComparison.Ordinal)&&!id.StartsWith("pulso-review-",StringComparison.Ordinal)&&!id.StartsWith("pulso-editor-",StringComparison.Ordinal))throw new ArgumentException("PULSO requiere una campaña propia; no migra partidas anteriores.");
        }
    }
}
