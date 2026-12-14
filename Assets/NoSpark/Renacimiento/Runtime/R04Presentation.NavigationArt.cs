using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        public bool NavigationArtActive {get;private set;}
        void BuildNavigationArt()
        {
            RegistrarPavimentoLocal();
            NavigationArtActive=navigation&&!EcosReview.Selected&&host.Session.Safe;if(!NavigationArtActive)return;
            foreach(var r in root.GetComponentsInChildren<SpriteRenderer>())if(r.name=="T06.1 · galeria")r.enabled=false;
            // Wall faces above the walkable plane. Old workshop, services, bodies and every collider remain.
            Image("T06.6 · galeria ceramica, muestra raster","NoSpark/Renacimiento/NavigationT066/galeria",new V(-.28125f,HasExpeditionPaint(StableIds.Bank) ? 5.63f : 5.53f),new V(20,6.6666665f),4);
            if (HasExpeditionPaint(StableIds.Bank))
            {
                // Pequeña tarima en el vano de Campana, a la misma escala que las tablas.
                var patio = Asset(ExpeditionArt+"patio");
                CorteDeCanto(patio,"Campana · descanso del umbral",342,125,76,26,
                    -.94f,3.31f,1.88f,.65f,5,Color.white);
                CorteDeCanto(patio,"Campana · perfil del descanso",337,346,76,5,
                    -.94f,3.30f,1.88f,.11f,6,Color.white);
            }
        }
    }
}
