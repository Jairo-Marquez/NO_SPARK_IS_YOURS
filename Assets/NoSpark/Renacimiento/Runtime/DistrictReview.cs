using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Explicit Editor experiment. No Player identity, save field or campaign authority.
    public static class DistrictReview
    {
        public const string Key="NoSpark.Trama.Districts.T062";
        public static bool Selected {get {
#if UNITY_EDITOR
            return IntegrationReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
            return IntegrationReview.Selected || FoundryExpeditionReview.Selected;
#endif
        }}
        public static string Resource(string id)
        {
            if(id==StableIds.Encounter)return "lav-entrada";
            if(id==StableIds.Beyond)return "lav-galeria";
            if(id==WorldGraph.Regulator)return "lav-ventilacion";
            if(id==WorldGraph.Passage)return "lav-paso";
            if(id==WorldGraph.FoundryEntry)return "fun-entrada";
            if(id==WorldGraph.FoundryStore)return "fun-almacen";
            if(id==WorldGraph.FoundryPressure)return "fun-presion";
            if(id==WorldGraph.FoundryOvens)return "fun-hornos";
            if(id==WorldGraph.FoundryRegulation)return "fun-regulacion";
            if(id==WorldGraph.FoundryMain)return "fun-campana";
            if(id==WorldGraph.Delivery)return "viv-sobres";
            if(id==WorldGraph.Beds)return "viv-bancales";
            if(id==WorldGraph.Head)return "viv-cabecera";
            if(id==WorldGraph.Rim)return "emb-cornisa";
            if(id==WorldGraph.Gates)return "emb-compuertas";
            if(id==WorldGraph.Spillway)return "emb-aliviadero";
            if(id==WorldGraph.Gallery)return "emb-galeria";
            if(id==WorldGraph.Bridge)return "emb-pasarela";
            if(id==WorldGraph.Pump)return "emb-bomba";
            if(id==WorldGraph.Distributor)return "emb-distribuidor";
            return null;
        }
        public static string Kit(string resource)=>resource.StartsWith("lav-")?"lavadero":resource.StartsWith("fun-")?"fundicion":resource.StartsWith("viv-")?"vivero":"embalse";
    }
}
