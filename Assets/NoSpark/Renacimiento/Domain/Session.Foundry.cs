using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool ExpeditionContent=>Content==WorldGraph.ExpeditionContent||DownstreamSnapshot;
        public bool FoundryContent=>Content==WorldGraph.FoundryContent||ExpeditionContent||ExpansionContent;
        public bool HeatRestored=>WorldGraph.Has(Restorations,WorldGraph.Heat);
        public bool TesaSupportRestored=>WorldGraph.Has(Restorations,WorldGraph.TesaRepair);
        bool ValidForContent()
        {
            if(TesituraContent)return ValidTesitura();
            if(CosturaContent)return ValidCostura();
            if(EvolutionContent)return ValidEvolution();
            if(FinalContent)return ValidFinal();
            if(EcosContent)return ValidEcos();
            if(ExpansionContent)return ValidExpansion();
            bool f=FoundryContent;
            if(SecondOvensCleared&&(!ExpeditionContent||ExpeditionCount<2))return false;
            if(!Enum.IsDefined(typeof(VentilationFind),VentilationReward))return false;
            if(VentilationReward!=VentilationFind.None&&(!ExpeditionContent||ExpeditionCount<1||!TesaSupportRestored))return false;
            if(Schema!=2||(Content!=StableIds.Content&&!f)||Revision<0)return false;
            if(!WorldGraph.SetValid(Restorations,id=>ExpeditionContent&&WorldGraph.ArrivalFact(id)||WorldGraph.KnownRestoration(id,f)||ExpeditionContent&&id==WorldGraph.CanalFlow||DownstreamSnapshot&&(id==WorldGraph.Irrigation||KnownDefenseFact(id))||ArchiveSnapshot&&(id==WorldGraph.ArchiveDone||id==WorldGraph.ArchiveRepair||id==WorldGraph.DistributionRestored||id==WorldGraph.DispatchDelivered||id==WorldGraph.ReturnPiece||id==WorldGraph.ReturnKept||id==WorldGraph.ReturnInstalled||id==ArchiveCampaignCompletion||id==ReturnInTransit||id==SealedTowers||(WorldGraph.WindFact(id)||WorldGraph.CisternFact(id)||WorldGraph.PathsFact(id)||WorldGraph.VigiliaFact(id)||WorldGraph.AtrioFact(id)||WorldGraph.RefugeFact(id))))||!WorldGraph.SetValid(UnlockedRoutes,id=>WorldGraph.KnownRoute(id,f)))return false;
            if(WorldGraph.Has(UnlockedRoutes,WorldGraph.East)!=Restored||WorldGraph.Has(UnlockedRoutes,WorldGraph.Shortcuts)!=AirRestored||AirRestored&&!Restored)return false;
            bool ValidSpace(string id)=>ArrivalStarted&&WorldGraph.ArrivalRoom(id)||RescueStarted&&(WorldGraph.RescueRoom(id)||WorldGraph.RescueDepth(id))||(ArchiveSnapshot?WorldGraph.ArchiveRunValidSpace(id)||WorldGraph.WindSpace(id)||WorldGraph.CisternSpace(id)||WorldGraph.PathsSpace(id)||WorldGraph.VigiliaSpace(id)||WorldGraph.AtrioSpace(id)||WorldGraph.RefugeSpace(id):DownstreamSnapshot?WorldGraph.DownstreamValidSpace(id):ExpeditionContent?WorldGraph.ExpeditionValidSpace(id):WorldGraph.ValidSpace(id,f));
            if(!WorldGraph.SetValid(DiscoveredSpaces,ValidSpace)||!ArrivalStarted&&!WorldGraph.Has(DiscoveredSpaces,StableIds.Bank))return false;
            if(!WorldGraph.SetValid(ClearedSpaces,id=>ValidSpace(id)&&WorldGraph.Find(id).Encounter))return false;
            if(Equipment==null||Equipment.Needle<0||Equipment.Needle>1||Equipment.Pulse<0||Equipment.Pulse>2||f&&Equipment.Pulse!=0)return false;
            if(Temporary==null||!ValidSpace(Temporary.Space)||float.IsNaN(Temporary.Integrity)||float.IsInfinity(Temporary.Integrity)||Temporary.Integrity<0||Temporary.Integrity>100||!ValidSpace(Checkpoint))return false;
            if(!ValidArrival()||!ValidPowerOffers()||!ValidWorks())return false;
            if(VentilationReward!=VentilationFind.None&&Temporary.SplinterSpool!=(VentilationReward==VentilationFind.SpoolTaken)&&
                !(Temporary.SplinterSpool && Temporary.PowerOffers!=null &&
                    Array.Exists(Temporary.PowerOffers, offer=>offer.Selected==ExpeditionPower.Spool)))return false;
            if((Temporary.Space==StableIds.Beyond||Checkpoint==StableIds.Beyond||Temporary.Space==WorldGraph.Regulator||Checkpoint==WorldGraph.Regulator)&&!Restored)return false;
            if((Temporary.Space==WorldGraph.Passage||Checkpoint==WorldGraph.Passage)&&!AirRestored)return false;
            if(f){
                if((WorldGraph.FoundryLayout(Temporary.Space)!=null||WorldGraph.FoundryLayout(Checkpoint)!=null)&&!AirRestored)return false;
                bool draft=WorldGraph.Has(Restorations,WorldGraph.Draft),circuit=WorldGraph.Has(Restorations,WorldGraph.Circuit);
                if(SecondOvensCleared&&!draft)return false;
                if(WorldGraph.Has(UnlockedRoutes,WorldGraph.OvenRoute)!=draft||WorldGraph.Has(UnlockedRoutes,WorldGraph.MainRoute)!=circuit||WorldGraph.Has(UnlockedRoutes,WorldGraph.InternalShortcut)!=circuit||WorldGraph.Has(UnlockedRoutes,WorldGraph.FoundryShortcut)!=HeatRestored)return false;
                if(draft&&!AirRestored||circuit&&!draft||HeatRestored&&!circuit||TesaSupportRestored&&!HeatRestored)return false;
                // Expedition clears may be replayed. The repair chain and its confirmed routes remain durable.
                if(!ExpeditionContent && (draft&&!WorldGraph.Has(ClearedSpaces,WorldGraph.FoundryOvens) ||
                    circuit&&!WorldGraph.Has(ClearedSpaces,WorldGraph.FoundryRegulation) ||
                    HeatRestored&&!WorldGraph.Has(ClearedSpaces,WorldGraph.FoundryMain)))return false;
                if((Temporary.Space==WorldGraph.FoundryRegulation||Checkpoint==WorldGraph.FoundryRegulation)&&!draft||(Temporary.Space==WorldGraph.FoundryMain||Checkpoint==WorldGraph.FoundryMain)&&!circuit)return false;
                if(ExpeditionContent){
                    bool visited=WorldGraph.Has(DiscoveredSpaces,WorldGraph.Canal),cleared=WorldGraph.Has(ClearedSpaces,WorldGraph.Canal);
                    if(visited&&!TesaSupportRestored||(Temporary.Space==WorldGraph.Canal||Checkpoint==WorldGraph.Canal||cleared)&&!visited||
                       WorldGraph.Has(Restorations,WorldGraph.CanalFlow)&&!cleared)return false;
                }
            }
            return (DownstreamSnapshot?ValidDownstreamProgress():!ArchiveSpool)&&(ArchiveSnapshot?ValidArchiveProgress():!FirstDeliveryStarted&&!FirstDeliveryClosed)&&ValidWindProgress()&&ValidCisternProgress()&&ValidPathsProgress()&&ValidVigiliaProgress()&&ValidAtrioProgress()&&ValidRefugeProgress();
        }
    }
    public sealed partial class GameSession
    {
        public bool FoundryCampaign {get;}
        SpaceDefinition[] gallerySpaces;
        Connection[] galleryConnections;
        public SpaceDefinition[] Spaces => State != null && State.StartsInGallery
            ? (gallerySpaces ??= Array.FindAll(EditionSpaces,room=>room.Id!=WorldGraph.ArrivalPassage)) : EditionSpaces;
        public Connection[] Connections => State != null && State.StartsInGallery
            ? (galleryConnections ??= Array.FindAll(EditionConnections,edge=>edge.From!=WorldGraph.ArrivalPassage && edge.To!=WorldGraph.ArrivalPassage)) : EditionConnections;
        SpaceDefinition[] EditionSpaces=>RefugeEdition?WorldGraph.RefugeCampaignSpaces:AtrioEdition?WorldGraph.AtrioCampaignSpaces:VigiliaEdition?WorldGraph.VigiliaCampaignSpaces:PathsEdition?WorldGraph.PathsCampaignSpaces:CisternEdition?WorldGraph.CisternCampaignSpaces:WindEdition?WorldGraph.WindCampaignSpaces:ExpandedRescue?WorldGraph.ExpandedRescueSpaces:RescueActive?WorldGraph.CampaignWithRescue:ArrivalActive?WorldGraph.CampaignWithArrival:Tesitura?WorldGraph.TesituraSpaces:Costura?WorldGraph.CosturaSpaces:Evolution?WorldGraph.EvolutionSpaces:FinalCampaign?WorldGraph.FinalSpaces:Ecos?WorldGraph.EcosSpaces:Expansion?WorldGraph.ExpandedSpaces:ArchiveRun?WorldGraph.ArchiveRunSpaces:Downstream?WorldGraph.DownstreamSpaces:FoundryExpedition?WorldGraph.ExpeditionSpaces:WorldGraph.SpacesFor(FoundryCampaign);
        Connection[] EditionConnections=>RefugeEdition?WorldGraph.RefugeCampaignConnections:AtrioEdition?WorldGraph.AtrioCampaignConnections:VigiliaEdition?WorldGraph.VigiliaCampaignConnections:PathsEdition?WorldGraph.PathsCampaignConnections:CisternEdition?WorldGraph.CisternCampaignConnections:WindEdition?WorldGraph.WindCampaignConnections:ExpandedRescue?WorldGraph.ExpandedRescueConnections:RescueActive?WorldGraph.ConnectionsWithRescue:ArrivalActive?WorldGraph.ConnectionsWithArrival:Tesitura?WorldGraph.TesituraConnections:Costura?WorldGraph.CosturaConnections:Evolution?WorldGraph.EvolutionConnections:FinalCampaign?WorldGraph.FinalConnections:Ecos?WorldGraph.EcosConnections:Expansion?WorldGraph.ExpandedConnections:ArchiveRun?WorldGraph.ArchiveRunConnections:Downstream?WorldGraph.DownstreamConnections:FoundryExpedition?WorldGraph.ExpeditionConnections:WorldGraph.ConnectionsFor(FoundryCampaign);
        bool foundryCycleEligible;
        public string FoundryTesaText
        {
            get
            {
                if (ClosingEdition && State.TowersClosed)
                    return "Mira lo que han traído. Dos cuencos. El de las flores es tuyo, si te gusta.";
                if (ClosingEdition && State.AtrioReunited)
                    return ExpeditionLoomRepaired
                        ? "Ese tirón en el hilo… Las dos torres se apagan. Tú ve. Hoy me toca a mí sujetar este cabo."
                        : "El hilo se afloja. Quedó una Gemela en el telar de Regulación. Si la encajas, yo podré tensarlo desde aquí.";
                if (ClosingEdition && State.TesaSupportRestored && ExpeditionLoomRepaired)
                    return "¿Ves cómo se mueve el hilo? Son las dos lanzaderas. Hasta aquí llega tu remiendo. Gracias, Miga.";
                if (State.TesaSupportRestored)
                    return "El apoyo sostiene mi mano. Mira: puedo acercarte el cuenco sin que se vuelque. Aún tiemblo al remendar, pero este calor ya no se apaga. Quedan sobres para Vivero; cuando quieras, los miramos.";
                string request = State.AirRestored
                    ? "El aire secó la tela. Mi apoyo está roto y el frío me detiene la mano. En la Fundición cocían estas piezas: necesito un apoyo cerámico y calor que permanezca. Me gustaría volver a acercarte el cuenco."
                    : "Quiero terminar este remiendo. La tela sigue húmeda; sin aire no puedo trabajar. El conducto llega del Lavadero. ¿Puedes mirar dónde se detuvo?";
                return RefugeEdition && State.ExpeditionCount == 0
                    ? request + " Jun recibe mis sobres en el Vivero. Sira los marca en la Casa de las Fichas."
                    : request;
            }
        }
        void ObserveFoundryFact(string kind,string detail)
        {
            if(!FoundryCampaign||Combat==null)return;
            if(kind=="order.accepted"&&detail=="Fuelle")foundryCycleEligible=Combat.Completed&&(State.Temporary.Space!=WorldGraph.FoundryRegulation||Combat.Cart.Position>.8f);
            if(kind=="recover.accepted"||kind=="transfer.accepted")foundryCycleEligible=false;
        }
        void StepFoundry(bool wasWorking)
        {
            if(!FoundryCampaign||Defeated||!wasWorking||Combat.Bellows.Busy||!foundryCycleEligible||!ReferenceEquals(Combat.Heart.Host,Combat.Bellows)||!Combat.Completed)return;
            string id=State.Temporary.Space==WorldGraph.FoundryOvens?WorldGraph.Draft:State.Temporary.Space==WorldGraph.FoundryRegulation?WorldGraph.Circuit:State.Temporary.Space==WorldGraph.FoundryMain?WorldGraph.Heat:null;
            if(id==null||WorldGraph.Has(State.Restorations,id))return;
            var d=State.Copy();ConfirmRoom(d);d.Restorations=WorldGraph.Add(d.Restorations,id);
            d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,id==WorldGraph.Draft?WorldGraph.OvenRoute:id==WorldGraph.Circuit?WorldGraph.MainRoute:WorldGraph.FoundryShortcut);
            if(id==WorldGraph.Circuit)d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,WorldGraph.InternalShortcut);
            if(!Commit(d))return;
            foundryCycleEligible=false;Combat.Request(CommandKind.Recover);Emit("restoration.confirmed",id);
        }
        public string FoundryObjective {
            get {
                if(FoundryExpedition)return ExpeditionObjective;
                if(!State.AirRestored)return VinculoObjective;
                if(State.HeatRestored)return State.TesaSupportRestored?"El calor permanece. Tesa sostiene el cuenco y vuelve a trabajar. Los sobres hacia Vivero esperan su próximo viaje.":"El horno sostiene el calor. Lleva el apoyo cerámico al Patio por el atajo sur.";
                string s=State.Temporary.Space;
                if(s==StableIds.Bank)return "El aire deja remendar a Tesa. Aún necesita calor estable y un apoyo cerámico: busca la Fundición al norte de la galería.";
                if(s==StableIds.Beyond)return "El conducto norte llega a la Fundición. Allí se cuecen las piezas que Tesa necesita.";
                if(s==WorldGraph.FoundryEntry)return "El horno está detenido. Sigue el paso este entre las piezas sin cocer; conserva la vuelta al Lavadero.";
                if(s==WorldGraph.FoundryStore)return Combat.Completed?"El almacén queda seguro. Continúa al este hacia los corredores de presión.":"Abre paso entre estanterías. El Carro corta la línea y deja un lateral para tu aguja.";
                if(s==WorldGraph.FoundryPressure)return Combat.Completed?"La presión ya no corta el paso. Los hornos están al este.":"Cambia de corredor ante el aviso. Carro para cubrirte; Fuelle para separar al perseguidor.";
                if(s==WorldGraph.FoundryOvens)return !Combat.Completed?"El Portero protege el frente: rodea su golpe anunciado para alcanzar un lateral.":WorldGraph.Has(State.Restorations,WorldGraph.Draft)?"El tiro del horno permanece abierto. Continúa al este hacia regulación.":"Sin amenazas. Presta al Fuelle y ordena un ciclo completo para abrir el tiro del horno.";
                if(s==WorldGraph.FoundryRegulation)return !Combat.Completed?"Sal de las marcas y rompe la línea de la Lanzadera. Después prepara el circuito.":WorldGraph.Has(State.Restorations,WorldGraph.Circuit)?"Circuito habilitado. Este: cámara principal; sur: atajo interno de regreso.":"Lleva el Carro al extremo norte. Después ordena un ciclo completo del Fuelle: la regulación abrirá el paso.";
                if(s==WorldGraph.FoundryMain)return Combat.Completed?"Campana detenida. Ordena un ciclo completo del Fuelle: el horno tomará el relevo sin tu latido.":"Campana ancla su golpe al corredor. Usa cobertura y alcanza el cierre lateral cuando quede expuesto.";
                return "Con el aire confirmado, la galería del Lavadero conecta al norte con la Fundición.";
            }
        }
    }
}
