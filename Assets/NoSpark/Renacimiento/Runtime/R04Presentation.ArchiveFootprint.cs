using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly Dictionary<RoomFootprint, Sprite[]> archiveFloorStrips = new Dictionary<RoomFootprint, Sprite[]>();
        readonly List<(Connection edge, SpriteRenderer marker)> irregularDoorArt = new List<(Connection, SpriteRenderer)>();

        void BuildIrregularArchiveArt(GameSession session)
        {
            var footprint= session.Combat.Footprint;
            bool reading = session.State.Temporary.Space == WorldGraph.EchoDepot;
            bool painted = reading && HasExpeditionPaint(WorldGraph.EchoDepot);
            bool distribution = PaintedDistribution;
            floorSurface.enabled = false;
            if (distribution)
                Image("Mesa · entablado y perímetro en T", DistributionArt+"fondo",
                    RoomFootprints.Center(footprint.Bounds), RoomFootprints.Size(footprint.Bounds), -19);
            else
                BuildArchiveFloorStrips(session, footprint, reading);

            if (painted)
            {
                const float frontHeight = 2.6f;
                var bounds = footprint.Bounds;
                Image("Cámara · frente norte", ExpeditionArt + "lectura-frente-norte",
                    new V(RoomFootprints.Center(bounds).x, bounds.yMax + frontHeight * .5f),
                    new V(RoomFootprints.Size(bounds).x, frontHeight), -18)
                    .color = new Color(.95f, .91f, .83f);
            }

            if (!painted && !distribution)
            foreach (var edge in footprint.Perimeter)
            {
                var wall = Image("Muro del Archivo","NoSpark/Renacimiento/Art/Environment/wall",
                    RoomFootprints.Center(edge.Wall),RoomFootprints.Size(edge.Wall),3);
                wall.color = reading ? new Color(.83f,.73f,.58f) : new Color(.68f,.79f,.79f);
                var band = Image("Zócalo del Archivo",null,V.zero,new V(1,1),2);
                PlaceSignalLine(band,edge.Start+edge.Inward*.12f,edge.End+edge.Inward*.12f,.24f);
                band.color = new Color(.21f,.20f,.17f,.70f);
            }

            foreach (var edge in session.Connections)
            {
                if (edge.From != session.State.Temporary.Space || ExplorationMapView.Hidden(edge,session)) continue;
                V tangent = V.Perpendicular(edge.Inward);
                var threshold = Image("Umbral · "+ WorldGraph.Label(edge.To),
                    distribution ? AntechamberArt+"umbral-cerrado" : FichasArt+"atajo",
                    edge.Door, distribution ? DistributionThresholdSize(edge) : new V(1.85f,.82f),8);
                if (edge.Inward.x != 0) threshold.transform.localRotation = Quaternion.Euler(0,0,90);
                irregularDoorArt.Add((edge,threshold));
                var inlay = Image("Guía del umbral",null,V.zero,new V(1,1),2);
                PlaceSignalLine(inlay,edge.Threshold+edge.Inward*.27f+tangent*.68f,
                    edge.Threshold+edge.Inward*.27f-tangent*.68f,.13f);
                inlay.color = reading ? Warm : Cyan;
            }

            if (reading)
            {
                if (!painted)
                {
                    ArchiveLamp(new V(-8,5.65f),Warm);
                    ArchiveLamp(new V(4.5f,5.65f),Warm);
                    ArchiveLamp(new V(10.6f,-5.55f),Warm);
                }
                var inlay = Image("Carril de fichas",null,V.zero,new V(1,1),2);
                PlaceSignalLine(inlay,new V(-.65f,-1.6f),new V(5.35f,-1.6f),.17f);
                inlay.color = new Color(.68f,.46f,.24f,.58f);
                for (int i=0;!painted && i<3;i++)
                    Image("Fichas en el estante",FichasArt+"rueda",new V(-6.9f+i,3),new V(.36f,.36f),7);
            }
            else if (!distribution)
            {
                ArchiveLamp(new V(-8.7f,5.6f),Cyan);
                ArchiveLamp(new V(-8.7f,-5.6f),Warm);
                ArchiveLamp(new V(10.7f,2.45f),Warm);
                Image("Rejilla del cruce","NoSpark/Renacimiento/Art/Environment/grate",
                    new V(-5.9f,.05f),new V(1.8f,1.65f),-17);
                for (int i=0;i<4;i++)
                    FirstDeliverySign(session,new V(-.65f+i*.75f,2.95f));
            }
        }

        void BuildArchiveFloorStrips(GameSession session, RoomFootprint footprint, bool reading)
        {
            if (!archiveFloorStrips.TryGetValue(footprint,out var strips))
            {
                Sprite floor = Asset(ExpeditionPaint(WorldGraph.EchoDepot, "lectura",
                    reading && FoundryExpeditionReview.RenacerR10Selected ? CasaArtPath+"pavimento" :
                    session.DeliveryEdition && !reading ? RepartoArtPath+"suelo_mesa" : ArchiveArt+"floor"));
                Rect pixels = floor.rect;
                V size = RoomFootprints.Size(footprint.Bounds);
                strips = new Sprite[footprint.Floors.Count];
                for (int i=0;i<strips.Length;i++)
                {
                    Box tile = footprint.Floors[i];
                    var crop = Rect.MinMaxRect(
                        pixels.x+pixels.width*(tile.xMin-footprint.Bounds.xMin)/size.x,
                        pixels.y+pixels.height*(tile.yMin-footprint.Bounds.yMin)/size.y,
                        pixels.x+pixels.width*(tile.xMax-footprint.Bounds.xMin)/size.x,
                        pixels.y+pixels.height*(tile.yMax-footprint.Bounds.yMin)/size.y);
                    strips[i] = Sprite.Create(floor.texture,crop,new Vector2(.5f,.5f),32,0,SpriteMeshType.FullRect);
                    transient.Add(strips[i]);
                }
                archiveFloorStrips.Add(footprint,strips);
            }
            for (int i=0;i<strips.Length;i++)
            {
                Box tile = footprint.Floors[i];
                var surface = Image("Pavimento del Archivo",null,RoomFootprints.Center(tile),new V(1,1),-19);
                surface.sprite = strips[i];
                Fit(surface,RoomFootprints.Size(tile));
                surface.color = reading ? new Color(.95f,.91f,.83f) : new Color(.84f,.94f,.92f);
            }

        }

        void ArchiveLamp(V position, Color color)
        {
            const string environment = "NoSpark/Renacimiento/Art/Environment/";
            var light = Image("Luz del Archivo","NoSpark/Renacimiento/Art/Menu/spark_glow",position,new V(2.3f,1.75f),4);
            light.color = new Color(color.r,color.g,color.b,.27f);
            Image("Aplique del Archivo",environment+"relay",position,new V(.43f,.55f),6).color = color;
        }
    }
}
