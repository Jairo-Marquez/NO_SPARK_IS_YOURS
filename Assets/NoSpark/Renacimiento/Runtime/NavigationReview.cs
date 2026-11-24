using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Separate presentation edition. No save migration and no new gameplay authority.
    public static class NavigationReview
    {
        public const string Key="NoSpark.Trama.Navigation.T066",Product="NoSparkTrama-T066-QA-20261115";
        public static bool Selected {get {
#if UNITY_EDITOR
            return EcosReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return EcosReview.Selected||Application.productName==Product;
#endif
        }}
        public static void ValidateCampaign(string path)
        {
            if(EcosReview.Selected){EcosReview.ValidateCampaign(path);return;}
            string id=Path.GetFileName((path??"").Replace('\\','/'));
#if UNITY_EDITOR
            if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
            if(!id.StartsWith("trama-expansion-qa-t066-",StringComparison.Ordinal)&&!id.StartsWith("trama-expansion-editor-t066-",StringComparison.Ordinal))throw new ArgumentException("T06.6 solo admite sus raices nuevas de comprobacion interna.");
        }
    }
}
