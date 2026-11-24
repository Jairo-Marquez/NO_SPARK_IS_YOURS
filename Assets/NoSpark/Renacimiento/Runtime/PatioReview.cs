using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Presentation selection only. The campaign remains r08.1 with the existing repository and rules.
    public static class PatioReview
    {
        public const string Key="NoSpark.Trama.Patio.T061",Product="NoSparkTrama-Patio-T061-20261115";
        public static bool IsEdition(string value)=>value==Product;
        public static bool Selected {get {
#if UNITY_EDITOR
            return IntegrationReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return IntegrationReview.Selected||IsEdition(Application.productName)&&Array.IndexOf(Environment.GetCommandLineArgs(),"--patio-reference")<0;
#endif
        }}
        public static void ValidateCampaign(string path)
        {
            string id=path==null?"":Path.GetFileName(path.Replace('\\','/'));
#if UNITY_EDITOR
            if(id.StartsWith("f04-test-",StringComparison.Ordinal))return;
#endif
            bool qa=id.StartsWith("trama-expansion-qa-patio-",StringComparison.Ordinal);
            if(!qa&&!id.StartsWith("trama-expansion-review-patio-",StringComparison.Ordinal)&&!id.StartsWith("trama-expansion-editor-patio-",StringComparison.Ordinal))throw new ArgumentException("T06.1 requires its own new campaign; historical campaigns are protected.");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"--patio-reference")>=0&&!qa)throw new ArgumentException("Reference switch is only available in a new registered QA campaign.");
        }
    }
}
