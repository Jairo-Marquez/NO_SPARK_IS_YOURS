using System;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public static class ExpansionReview
    {
        public const string Key="NoSpark.Trama.Expansion",Product="NoSparkTrama-ViveroEmbalse-20261115";
        public static bool IsEdition(string name)=>name==TesituraReview.BetaProduct||name==TesituraReview.Product||name==LatidoVivoReview.Product||name==ConvergenciaReview.Product||name==CosturaReview.Product||name==FaroReview.Product||name==TravesiaReview.Product||name==UmbralReview.Product||name==PulsoReview.Product||name==EvolutionReview.Product||name==FinalReview.Product||name==EcosReview.Product||name==NavigationReview.Product||name==Product||PatioReview.IsEdition(name)||IntegrationReview.IsEdition(name);
        public static bool Selected {get {
#if UNITY_EDITOR
            return IntegrationReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return IsEdition(Application.productName);
#endif
        }}
        public static void ValidateCampaign(string path){
            if(IntegrationReview.Selected){IntegrationReview.ValidateCampaign(path);return;}
            if(PatioReview.IsEdition(Application.productName)){PatioReview.ValidateCampaign(path);return;}
            var id=path==null?"":Path.GetFileName(path.Replace('\\','/'));
            if(!id.StartsWith("trama-expansion-",StringComparison.Ordinal)
#if UNITY_EDITOR
                &&!id.StartsWith("f04-test-",StringComparison.Ordinal)
#endif
                )throw new ArgumentException("TRAMA requiere su propia campaña nueva; no se abre almacenamiento histórico.");
        }
    }
}
