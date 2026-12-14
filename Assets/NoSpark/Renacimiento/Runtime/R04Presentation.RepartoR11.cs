using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        internal const string RepartoArtPath="NoSpark/Renacimiento/RenacerR11/";
        const string DistributionArt = ExpeditionArt + "mesa-distribucion-";
        bool PaintedDistribution => HasExpeditionPaint(WorldGraph.DistributionRoom);
        const string AntechamberArt = ExpeditionArt + "antesala-telar-";
        bool PaintedAntechamber => HasExpeditionPaint(WorldGraph.FirstDeliveryAntechamber);
        bool PaintedDispatchWalk => HasExpeditionPaint(WorldGraph.DispatchWalk);
        bool PaintedDispatchDock => HasExpeditionPaint(WorldGraph.DispatchDock);
        bool PaintedReturnWorkshop => HasExpeditionPaint(WorldGraph.ReturnWorkshop);
        bool PaintedReturnSluice => HasExpeditionPaint(WorldGraph.ReturnSluice);
        Sprite antechamberGateOpen, antechamberGateClosed;
        SpriteRenderer antechamberReceiptRegister;

        readonly List<SpriteRenderer> repartoFlow=new List<SpriteRenderer>();
        SpriteRenderer repartoReader, repartoFlag, repartoRoster, repartoIndicator;
        bool repartoFlowReady;
        V repartoFlagRest;
        GUIStyle repartoRoomTitle;

        void DrawRepartoRoomTitle(float width,string label)
        {
            if(repartoRoomTitle==null) repartoRoomTitle=new GUIStyle(text);
            repartoRoomTitle.fontSize=Mathf.RoundToInt(20*ReviewProfiles.TextScale);
            GUI.Label(new Rect(width-380,21,350,57),label,repartoRoomTitle);
        }

        static string RepartoFloor(string room) => room switch
        {
            WorldGraph.FirstDeliveryHall => "suelo_galeria",
            WorldGraph.FirstDeliveryAntechamber => "suelo_telar",
            WorldGraph.DistributionRoom => "suelo_mesa",
            WorldGraph.DispatchWalk => "suelo_pasarela",
            WorldGraph.DispatchDock => "suelo_muelle",
            WorldGraph.ReturnWorkshop => "suelo_taller",
            WorldGraph.ReturnSluice => "suelo_compuerta",
            _ => null
        };

        static string RepartoFurniture(string room,int index) => room switch
        {
            WorldGraph.FirstDeliveryHall => index==0 ? "armario" : "bastidor",
            WorldGraph.FirstDeliveryAntechamber => "bastidor",
            WorldGraph.DistributionRoom => "armario",
            WorldGraph.DispatchWalk => "mamparo",
            WorldGraph.DispatchDock => index==0 ? "mamparo" : "cajones",
            WorldGraph.ReturnWorkshop => index==0 ? "cajones" : "banco",
            WorldGraph.ReturnSluice => "mamparo",
            _ => null
        };

        SpriteRenderer RepartoProp(string label,string asset,V point,V size,int order=7) =>
            Image(label,RepartoArtPath+asset,point,size,order);

        void RepartoLine(string label,V first,V last,float stroke,Color color,int order=1)
        {
            var line=Image(label,null,V.zero,new V(1,1),order);
            PlaceSignalLine(line,first,last,stroke);
            line.color=color;
        }

        bool PaintedFloorGuides => FoundryExpeditionReview.RenacerOrientationSelected;

        SpriteRenderer FloorGuide(string name, RectInt bounds, int order)
        {
            const float pixelsPerUnit = 720f / 16.4f;
            var center = new V((bounds.center.x - 640f) / pixelsPerUnit,
                (360f - bounds.center.y) / pixelsPerUnit);
            var size = new V(bounds.width / pixelsPerUnit, bounds.height / pixelsPerUnit);
            return Image("Guía pintada · " + name, ExpeditionArt + "Guias/" + name, center, size, order);
        }

        void BuildRepartoR11Art()
        {
            repartoFlow.Clear();
            antechamberReceiptRegister=null;
            repartoReader=repartoFlag=repartoRoster=repartoIndicator=null;
            repartoFlowReady=false;
            var session=host.Session;
            if(!session.DeliveryEdition) return;
            string room=session.State.Temporary.Space;
            if(room==WorldGraph.Delivery && session.ArchiveReturnVisible && session.ArchiveReturnResolved)
            {
                RepartoProp("Registro de salidas de Jun","registro",new V(-6.17f,4.0f),new V(1.4f,.82f),10);
                RepartoProp("Lote recibido en destino",session.ArchiveRestoredReader?"placa":"nota",
                    new V(-6.19f,3.68f),new V(.54f,.43f),12);
                if(session.ReturnGateInstalled)
                    BuildRepartoFlow(new V(4.65f,-5.2f),new V(2.8f,-4.35f),true);
                else
                {
                    RepartoProp("Sobre para la próxima salida por la Pasarela","bandera",
                        new V(-6.03f,-4.96f),new V(.91f,1.46f),8);
                    RepartoProp("Paño de próximo reparto","textil",new V(-5.8f,4.18f),new V(1.5f,.58f),9);
                }
                return;
            }

            string floor=RepartoFloor(room);
            if(floor==null) return;
            if (PaintedDispatchWalk)
            {
                floorSurface.sprite = Asset(ExpeditionArt + "pasarela-servicio-fondo");
                var plateSize = new V(16.4f * (1280f / 720f), 16.4f);
                Fit(floorSurface, plateSize);
                Image("Pasarela · herrajes de los mamparos", ExpeditionArt + "pasarela-servicio-apoyos",
                    V.zero, plateSize, 6);
                foreach (var tag in host.GetComponentsInChildren<SolidTag>())
                {
                    if (tag.name is "Oeste" or "Este" or "Norte" or "Sur")
                        HideVentilationRenderer(tag.GetComponent<SpriteRenderer>());
                }
            }
            else if (PaintedReturnSluice)
            {
                floorSurface.sprite = Asset(ExpeditionArt + "compuerta-fondo");
                Fit(floorSurface, new V(16.4f * (1280f / 720f), 16.4f));
                foreach (var tag in host.GetComponentsInChildren<SolidTag>())
                    HideVentilationRenderer(tag.GetComponent<SpriteRenderer>());
            }
            else if (PaintedDispatchDock || PaintedReturnWorkshop)
            {
                floorSurface.sprite = Asset(ExpeditionArt + (PaintedReturnWorkshop ? "taller-fondo" : "embarcadero-fondo"));
                Fit(floorSurface, new V(16.4f * (1280f / 720f), 16.4f));
                foreach (var tag in host.GetComponentsInChildren<SolidTag>())
                {
                    if (tag.name is "Oeste" or "Este" or "Norte" or "Sur")
                        HideVentilationRenderer(tag.GetComponent<SpriteRenderer>());
                }
            }
            else if(session.Combat.Footprint==null && !PaintedFirstDeliveryHall && !PaintedAntechamber)
            {
                floorSurface.sprite=Asset(RepartoArtPath+floor);
                Fit(floorSurface,new V(26,14));
            }

            var point=session.RepartoInspectionPosition;
            string reading=room==WorldGraph.FirstDeliveryHall && !session.ArchiveRestoredReader ? "nota" : "registro";
            if (PaintedDistribution)
                PaintDistributionProp("registro", point+new V(0,.17f), new V(1.33f,1.15f), 10);
            else
                RepartoProp(session.RepartoInspectionLabel,reading,point+new V(0,.17f),new V(.96f,.67f),11);
            switch(room)
            {
                case WorldGraph.FirstDeliveryHall:
                    BuildDeliveryThread(session.ArchiveRestoredReader);
                    if(!PaintedFirstDeliveryHall) RepartoProp("Casillero de destino común","armario",new V(9.87f,3.5f),new V(2.9f,1.22f));
                    break;
                case WorldGraph.FirstDeliveryAntechamber:
                    if (PaintedAntechamber)
                    {
                        BuildPaintedAntechamberReceipt(session);
                        break;
                    }
                    RepartoProp("Paño de recepción","textil",new V(6.22f,3.40f),new V(3.85f,1.36f),8);
                    repartoReader=RepartoProp("Acuse en el banco",session.ArchiveRestoredReader?"placa":"nota",
                        GameSession.FirstDeliveryDesk+new V(.65f,.55f),new V(.58f,.42f),13);
                    break;
                case WorldGraph.DistributionRoom:
                    if (!PaintedDistribution)
                        RepartoProp("Bandejas junto a la mesa","bandejas",new V(9.0f,-.31f),new V(2.65f,1.2f),9);
                    repartoRoster=RepartoProp("Bandejas clasificadas","bandejas",new V(4.72f,1.49f),new V(1.68f,.84f),9);
                    RepartoProp("Indicador de acceso directo","placa",new V(10.75f,.95f),new V(.93f,.64f),8);
                    RepartoProp("Indicador de Pasarela","bandera",new V(-6.82f,4.8f),new V(.78f,1.42f),8);
                    break;
                case WorldGraph.DispatchWalk:
                    RepartoProp("Tensores de la baranda","cuerda",new V(-7.7f,1.18f),new V(3.36f,.65f));
                    RepartoProp("Marcas de nivel en el mamparo","registro",new V(8.46f,3.49f),new V(.9f,.66f));
                    BuildRepartoFlow(new V(-10,-4.7f),new V(10,-4.7f),true);
                    break;
                case WorldGraph.DispatchDock:
                    RepartoProp("Plataforma de carga","cajones",new V(8.15f,-3.76f),new V(2.8f,1.33f));
                    repartoFlagRest=GameSession.DispatchReceiver+new V(.88f,1.16f);
                    repartoFlag=RepartoProp("Bandera para el Taller","bandera",repartoFlagRest,new V(1.24f,2.25f),10);
                    BuildRepartoFlow(new V(-10,-5.9f),new V(10,-5.9f),true);
                    break;
                case WorldGraph.ReturnWorkshop:
                    if (!PaintedReturnWorkshop)
                    {
                        RepartoProp("Banco de calado","banco",GameSession.ReturnBench+new V(.30f,.62f),new V(2.32f,.98f),7);
                        repartoIndicator=RepartoProp("Portapieza de la compuerta","flotador",
                            GameSession.ReturnPickup+new V(-.27f,.50f),new V(.96f,.84f),8);
                    }
                    break;
                case WorldGraph.ReturnSluice:
                    if (PaintedReturnSluice) break;
                    RepartoProp("Marco de la esclusa","mamparo",new V(8.75f,-3.02f),new V(3.4f,.72f),5);
                    repartoIndicator=RepartoProp("Flotador de lectura mecánica","flotador",
                        new V(10.55f,1.77f),new V(1.09f,1.52f),11);
                    BuildRepartoFlow(new V(2.5f,-4.8f),new V(11,-4.8f),false);
                    break;
            }
            TickRepartoR11Art();
        }

        static V DistributionThresholdSize(Connection edge) => edge.Id switch
        {
            WorldGraph.DispatchDirect => new V(1.88f,.78f),
            WorldGraph.DispatchDetour => new V(2.40f,1.02f),
            _ => new V(1.92f,.80f)
        };

        void BuildPaintedDistribution(GameSession session)
        {
            var solids = session.Combat.Room.Solids;
            PaintDistributionProp("armario", RoomFootprints.Center(solids[0]), new V(2.84f,1.34f), 6);
            PaintDistributionProp("arcon", RoomFootprints.Center(solids[1]), new V(2.93f,1.24f), 7);
            PaintDistributionProp("bastidor", RoomFootprints.Center(solids[3]), new V(.81f,2.12f), 7);

            V desk = RoomFootprints.Center(WorldGraph.DistributionDesk);
            PaintDistributionProp("clasificador", desk+new V(0,.14f), new V(3.42f,1.73f), 8);
            PaintDistributionProp("bandejas", desk+new V(-.76f,1.10f), new V(1.64f,.75f), 7);
            for (int i=0;i<3;i++)
                FirstDeliverySign(session, desk+new V(-.96f+i*.59f,.54f));
            distributionWheel=Image("Manivela de distribución",FichasArt+"rueda",
                desk+new V(1.20f,.33f),new V(.66f,.66f),12);
            distributionDirectStripe=DispatchStripe(new V(10.64f,-.2f),new V(11.45f,-.2f),Warm);
            distributionDetourStripe=DispatchStripe(new V(-6,3.7f),new V(-6,5.45f),Cyan);
            distributionDirectStripe.enabled=distributionDetourStripe.enabled=session.DistributionReady;
        }

        void PaintDistributionProp(string resource, V point, V size, int order)
        {
            var shadow = Image("Mesa · apoyo de " + resource, AntechamberArt + "sombra",
                point + new V(.10f,-size.y*.34f), new V(size.x*1.13f,size.y*.57f), 2);
            shadow.color = new Color(.075f,.060f,.048f,.82f);
            Image("Mesa · " + resource, DistributionArt + resource, point, size, order);
        }

        void BuildPaintedAntechamber(GameSession session)
        {
            floorSurface.sprite = Asset(AntechamberArt + "fondo");
            Fit(floorSurface, new V(16.4f * (1280f / 720f), 16.4f));
            foreach (var tag in host.GetComponentsInChildren<SolidTag>())
            {
                if (tag.name is "Oeste" or "Este" or "Norte" or "Sur" or "Cobertura norte" or "Cobertura sur" ||
                    tag.name.StartsWith("V07 · pieza ", System.StringComparison.Ordinal))
                    HideVentilationRenderer(tag.GetComponent<SpriteRenderer>());
            }

            var solids = session.Combat.Room.Solids;
            var loom = solids[0];
            var chest = solids[1];
            var frame = solids[2];
            PaintAntechamberProp("telar", RoomFootprints.Center(loom), RoomFootprints.Size(loom) + new V(.12f,.25f), 5);
            PaintAntechamberProp("arcon", RoomFootprints.Center(chest), RoomFootprints.Size(chest) + new V(.22f,.24f), 6);
            PaintAntechamberProp("bastidor", RoomFootprints.Center(frame), RoomFootprints.Size(frame) + new V(.06f,.18f), 5);

            V desk = RoomFootprints.Center(solids[3]);
            PaintAntechamberProp("pano", desk + new V(.62f,.56f), new V(3.38f,2.32f), 5);
            PaintAntechamberProp("banco", desk + new V(-.03f,-.45f), new V(2.95f,1.43f), 8);
            Image("Paño de consulta", AntechamberArt + "soporte", session.RepartoInspectionPosition + new V(0,.31f),
                new V(1.12f,1.47f), 5);

            antechamberGateClosed = Asset(AntechamberArt + "umbral-cerrado");
            antechamberGateOpen = Asset(AntechamberArt + "umbral-abierto");
            foreach (var edge in session.Connections)
            {
                if (edge.From != WorldGraph.FirstDeliveryAntechamber) continue;
                switch (edge.Id)
                {
                    case "fichas.regreso":
                        archiveDeliveryDoor = Image("Antesala · umbral sur", AntechamberArt + "umbral-cerrado",
                            edge.Door, new V(2.58f,1.04f), 9);
                        break;
                    case WorldGraph.DistributionDoor:
                        distributionDoor = Image("Antesala · umbral norte", AntechamberArt + "umbral-cerrado",
                            edge.Door, new V(2.38f,.97f), 9);
                        break;
                    default:
                        Image("Antesala · retorno oeste", AntechamberArt + "umbral-abierto",
                            edge.Door, new V(2.10f,.83f), 9).transform.rotation = Quaternion.Euler(0,0,90);
                        break;
                }
            }

            TickPaintedAntechamber(session.FirstDeliveryClosed);
        }

        void PaintAntechamberProp(string resource, V point, V size, int order)
        {
            var shadow = Image("Antesala · apoyo de " + resource, AntechamberArt + "sombra",
                point + new V(.08f,-size.y*.35f), new V(size.x*1.11f,size.y*.53f), 2);
            shadow.color = new Color(.10f,.075f,.055f,.77f);
            Image("Antesala · " + resource, AntechamberArt + resource, point, size, order);
        }

        void TickPaintedAntechamber(bool closed)
        {
            Sprite gate = closed ? antechamberGateOpen : antechamberGateClosed;
            if (archiveDeliveryDoor) archiveDeliveryDoor.sprite = gate;
            if (distributionDoor) distributionDoor.sprite = gate;
        }

        void BuildPaintedAntechamberReceipt(GameSession session)
        {
            V desk = GameSession.FirstDeliveryDesk;
            if (session.ArchiveRestoredReader)
                repartoReader = RepartoProp("Precinto con placa azul", "placa",
                    desk + new V(.50f,1.02f), new V(.91f,.60f), 13);
            else
            {
                antechamberReceiptRegister = RepartoProp("Registro del banco", "registro",
                    desk + new V(-.63f,1.03f), new V(1.10f,.69f), 12);
                repartoReader = RepartoProp("Nota en el registro", "nota",
                    desk + new V(-.61f,1.01f), new V(.66f,.40f), 13);
            }
        }

        void BuildDeliveryThread(bool sealedBatch)
        {
            V[] route=sealedBatch ?
                new[]{new V(-9.4f,1.91f),new V(4.90f,1.91f),new V(5.55f,.85f),new V(7.73f,.85f),new V(9.9f,.18f)} :
                new[]{new V(-9.4f,-3.25f),new V(-.71f,-3.25f),new V(.61f,-2.38f),new V(5.29f,-2.38f),new V(9.9f,-.19f)};
            if (PaintedFloorGuides)
            {
                if (sealedBatch)
                    FloorGuide("galeria-lector", new RectInt(198,252,902,133), 1);
                else
                    FloorGuide("galeria-nota", new RectInt(198,349,902,176), 1);
            }
            var ink=sealedBatch ? new Color(.46f,.73f,.78f,.72f) : new Color(.87f,.57f,.35f,.69f);
            for(int i=1;i<route.Length;i++)
            {
                if (!PaintedFloorGuides)
                    RepartoLine("Ruta de trabajo",route[i-1],route[i],.075f,ink);
                var midpoint=V.Lerp(route[i-1],route[i],.50f);
                RepartoProp("Marca de la ruta",sealedBatch?"placa":"nota",midpoint,new V(.46f,.32f),3);
                if(!sealedBatch && !PaintedFloorGuides)
                    RepartoLine("Nudo visible",midpoint+new V(-.19f,-.16f),midpoint+new V(.22f,.18f),.08f,ink,2);
            }
        }

        void BuildRepartoFlow(V first,V last,bool ready)
        {
            repartoFlowReady=ready;
            for(int i=0;i<8;i++)
            {
                V p=V.Lerp(first,last,i/7f)+new V(0,(i%3-1)*.16f);
                var current=RepartoProp("Reflejo de corriente","reflejo",p,new V(1.16f,.28f),3);
                repartoFlow.Add(current);
            }
        }

        void TickRepartoR11Art()
        {
            var session=host.Session;
            if(!session.DeliveryEdition) return;
            bool reduced=ReviewProfiles.ReducedMotion;
            if(repartoReader) repartoReader.enabled=session.FirstDeliveryClosed;
            if(antechamberReceiptRegister) antechamberReceiptRegister.enabled=session.FirstDeliveryClosed;
            if(repartoRoster) repartoRoster.enabled=session.State.SortingDefenseVictory;
            if(repartoFlag)
            {
                repartoFlag.enabled=session.DispatchComplete;
                repartoFlag.transform.position=UnityPhysics.ToUnity(repartoFlagRest+
                    new V(reduced?0:Mathf.Sin(clock*2.2f)*.075f,0));
            }
            if(repartoIndicator)
            {
                if(session.State.Temporary.Space==WorldGraph.ReturnWorkshop) repartoIndicator.enabled=!session.ReturnPieceFound;
                else
                {
                    bool wet=session.ReturnGateInstalled&&session.ArchiveReturnResolved;
                    float bob=wet&&!reduced ? Mathf.Sin(clock*2.1f)*.10f : 0;
                    repartoIndicator.transform.position=UnityPhysics.ToUnity(new V(10.55f,wet?2.15f+bob:1.45f));
                }
            }
            for(int i=0;i<repartoFlow.Count;i++)
            {
                var flow=repartoFlow[i];
                flow.enabled=repartoFlowReady || session.ReturnGateInstalled&&session.ArchiveReturnResolved;
                float alpha=reduced ? .67f : .71f+.25f*Mathf.Sin(clock*2.6f+i*1.18f);
                flow.color=new Color(1,1,1,alpha);
            }
        }
    }
}
