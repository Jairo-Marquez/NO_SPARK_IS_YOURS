using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        public bool NavigationArtActive {get;private set;}
        void BuildNavigationArt()
        {
            NavigationArtActive=navigation&&!EcosReview.Selected&&host.Session.Safe;if(!NavigationArtActive)return;
            foreach(var r in root.GetComponentsInChildren<SpriteRenderer>())if(r.name=="T06.1 · galeria")r.enabled=false;
            // Wall faces above the walkable plane. Old workshop, services, bodies and every collider remain.
            Image("T06.6 · galeria ceramica, muestra raster","NoSpark/Renacimiento/NavigationT066/galeria",new V(-.28125f,5.53f),new V(20,6.6666665f),4);
        }
    }
}
