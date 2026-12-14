using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string TurnosArtPath="NoSpark/Renacimiento/RenacerR15/";

        void BuildCasaTurnosArt(FoundryRoom room)
        {
            floorSurface.sprite=Asset(ExpeditionPaint(WorldGraph.EchoTurns, "turnos", TurnosArtPath+"pavimento"));
            Fit(floorSurface,new V(26,14));
            bool painted = HasExpeditionPaint(WorldGraph.EchoTurns);
            if (painted)
                Image("Turnos: alzado exterior del registro", ExpeditionArt + "turnos-alzado-exterior",
                    V.zero, new V(16.4f * (1280f / 720f), 16.4f), 4);
            bool polished=FoundryExpeditionReview.RenacerR20Selected && !painted;
            if (polished)
            {
                AddTurnosLight(new V(-8f,2.1f),new V(9.2f,5.4f),new Color(.89f,.58f,.30f,.22f),-12);
                AddTurnosLight(new V(7.4f,-2.9f),new V(8.5f,5.3f),new Color(.44f,.65f,.69f,.16f),-12);
            }
            for (int i=0;i<room.Solids.Length;i++)
            {
                Box box=room.Solids[i];
                if (painted)
                {
                    PaintExpeditionSolid("turnos-mueble-"+i,box,6);
                    continue;
                }
                var size=new V(box.xMax-box.xMin,box.yMax-box.yMin);
                var center=new V(box.xMin,box.yMin)+size*.5f;
                if (polished)
                    AddTurnosLight(center+new V(.14f,-.24f),size+new V(.67f,.73f),new Color(.055f,.039f,.035f,.82f),2);
                var furniture=Image("Mobiliario de turnos",TurnosArtPath+"mueble_"+i,center,size,6);
                if (polished)
                    furniture.color=i==0 ? new Color(.90f,.96f,1f) : i==1 ? new Color(1f,.94f,.78f) : new Color(.93f,1f,.91f);
            }
            Image("Registro de entradas",painted ? ExpeditionArt+"turnos-registro" : CasaArtPath+"clasificador",new V(-6.82f,2.83f),new V(2.65f,1.15f),7);
            Image("Bandeja de fichas pendientes",TurnosArtPath+"lote",new V(-6.26f,2.62f),new V(.62f,.42f),8);
        }

        void AddTurnosLight(V position,V size,Color color,int order)
        {
            var layer=Image("Luz y sombra de turnos","NoSpark/Renacimiento/Art/Menu/spark_glow",position,size,order);
            layer.color=color;
        }
    }
}
