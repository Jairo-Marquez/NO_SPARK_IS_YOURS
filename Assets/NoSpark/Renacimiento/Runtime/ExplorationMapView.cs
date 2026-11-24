using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Stateless projection of the existing session. Positions are schematic, never world coordinates.
    public static class ExplorationMapView
    {
        public static bool Visited(GameSession s,string id)=>WorldGraph.Has(s.State.DiscoveredSpaces,id);
        public static bool Hidden(Connection e,GameSession s)=>
            e.Id==WorldGraph.ReturnShortcut+".vuelta"&&!s.RouteOpen(e) ||s.ArchiveRun&&((e.RequiredRoute==WorldGraph.FirstDeliveryRoute&&!s.FirstDeliveryStarted)||(e.RequiredRoute==WorldGraph.FirstDeliveryReturn&&e.From==WorldGraph.Delivery&&!s.FirstDeliveryClosed))||e.RequiredRoute==WorldGraph.CanalAccess&&!s.RouteOpen(e)||(e.Id.StartsWith("final.retorno",StringComparison.Ordinal)||e.Id.StartsWith("final.patio",StringComparison.Ordinal))&&!WorldGraph.Has(s.State.Restorations,e.RequiredRoute)||(WorldGraph.EvolutionFact(e.RequiredRoute)||e.RequiredRoute==WorldGraph.SecretPath||e.RequiredRoute==WorldGraph.WaterPost||e.RequiredRoute==WorldGraph.EchoSira||e.RequiredRoute==WorldGraph.EchoService)&&!WorldGraph.Has(s.State.Restorations,e.RequiredRoute);
        public static bool Known(GameSession s,string id)
        {
            if(Visited(s,id))return true;
            foreach(var e in s.Connections)if(e.To==id&&Visited(s,e.From)&&!Hidden(e,s))return true;
            return false;
        }
        public static string District(string id)=>(WorldGraph.CosturaSpace(id)||WorldGraph.TesituraSpace(id))?"La Costura":WorldGraph.EvolutionSpace(id)?WorldGraph.Label(id).Split('·')[0].Trim().Replace("ó","o"):WorldGraph.FinalSpace(id)?"Corazon":WorldGraph.EcosSpace(id)?"Archivo":id==WorldGraph.Canal?"Canal":id==StableIds.Bank?"Patio":id.StartsWith("world.foundry",StringComparison.Ordinal)?"Fundicion":WorldGraph.ViveroSpace(id)?"Vivero":WorldGraph.ExpansionSpace(id)?"Embalse":"Lavadero";
        public static Vector2 Slot(int i)=>i<5?new Vector2(i,0):i<11?new Vector2(i-5,1):i<14?new Vector2(i-11,2):new Vector2(i-14,3);
        public static string Label(GameSession s,string id)=>Visited(s,id)?WorldGraph.Label(id):Known(s,id)?"Sala conocida\nsin visitar":"";
        static string HistoricalRequirement(Connection e)=>e.RequiredRoute==WorldGraph.East?"alumbrado":e.RequiredRoute==WorldGraph.Shortcuts?"aire":e.RequiredRoute==WorldGraph.OvenRoute?"corriente del horno":e.RequiredRoute==WorldGraph.MainRoute?"circuito":e.RequiredRoute==WorldGraph.FoundryShortcut||e.RequiredRoute==WorldGraph.InternalShortcut?"calor y retorno":e.RequiredRoute==WorldGraph.Conduit?"acople":e.RequiredRoute==WorldGraph.Gate?"compuerta":e.RequiredRoute==WorldGraph.Crossing?"pasarela":e.RequiredRoute==WorldGraph.Water?"agua":e.RequiredRoute==WorldGraph.Irrigation?"riego":"servicio pendiente";
        public static string Requirement(Connection e){
            if(e.Id.StartsWith("costura.guardian",StringComparison.Ordinal))return "acuerdo local y confirmación enviada";
            if(e.Id.StartsWith("costura.lavadero",StringComparison.Ordinal))return "marcas cotejadas y aire";
            if(e.Id.StartsWith("costura.acuerdo",StringComparison.Ordinal))return "pantallas despejadas";
            if(e.Id.StartsWith("costura.continua",StringComparison.Ordinal))return "dos entregas fijadas";
            if(e.RequiredRoute==WorldGraph.CosturaH1)return "usos del remiendo relacionados";
            if(e.RequiredRoute==WorldGraph.CosturaH3)return "huellas de apoyo cotejadas y acuerdo";
            if(e.RequiredRoute==WorldGraph.CosturaClue)return "marcas cotejadas";
            if(e.RequiredRoute==WorldGraph.CosturaRelay)return "taller en servicio";
            if(e.RequiredRoute==WorldGraph.CosturaDistribution)return "reparto local confirmado";
            if(e.RequiredRoute==WorldGraph.CosturaAccord)return "acuerdo de Nara y Sira";
            if(e.RequiredRoute==WorldGraph.ArchiveDone)return "completar la incursión";
            if(e.RequiredRoute==WorldGraph.FirstDeliveryRoute)return "Sira ha entregado el primer sobre";
            if(e.RequiredRoute==WorldGraph.DispatchDelivered)return "envío entregado y baliza encendida";
            if(e.RequiredRoute==WorldGraph.ReturnChosen)return "decidir en el banco del Taller";
            if(e.RequiredRoute==WorldGraph.ReturnInstalled)return "instalar el carrete en la compuerta";
            if(e.RequiredRoute==WorldGraph.DistributionRestored)return "mesa de distribución en marcha";
            if(e.RequiredRoute==WorldGraph.FirstDeliveryReturn)return "precinto del primer reparto";
            if(e.RequiredRoute==WorldGraph.EchoTurn)return "turno verificado";
            if(e.RequiredRoute==WorldGraph.EchoRecord)return "registro recuperado";
            if(e.RequiredRoute==WorldGraph.EchoPermit)return "autorización local";
            if(e.RequiredRoute==WorldGraph.EchoSira)return "cotejo de Sira";
            if(e.RequiredRoute==WorldGraph.EchoSent)return "confirmación enviada";
            if(e.RequiredRoute==WorldGraph.EchoService)return "Archivo en servicio";
            return HistoricalRequirement(e);
        }
        public static List<string> ReturnPath(GameSession s)
        {
            var queue=new Queue<string>();var previous=new Dictionary<string,string>();string start=s.State.Temporary.Space;queue.Enqueue(start);previous[start]=null;
            while(queue.Count>0){string from=queue.Dequeue();if(from==StableIds.Bank)break;foreach(var e in s.Connections)if(e.From==from&&Visited(s,e.To)&&s.RouteOpen(e)&&!Hidden(e,s)&&!previous.ContainsKey(e.To)){previous[e.To]=from;queue.Enqueue(e.To);}}
            var path=new List<string>();if(!previous.ContainsKey(StableIds.Bank))return path;for(string id=StableIds.Bank;id!=null;id=previous[id])path.Insert(0,id);return path;
        }
        public static string ReturnHint(GameSession s)
        {
            var path=ReturnPath(s);if(path.Count==1)return "Patio \u00B7 est\u00E1s en el refugio";
            if(path.Count==0)return "Patio \u00B7 a\u00FAn no hay un regreso conocido y abierto";
            foreach(var e in s.Connections)if(e.From==path[0]&&e.To==path[1])return "Regreso al Patio: "+WorldGraph.Direction(e)+" a "+WorldGraph.Label(path[1])+" \u00B7 "+(path.Count-1)+" pasos conocidos"+(s.Calm||s.Combat.Completed?"":" \u00B7 despeja el encuentro antes de cruzar");
            return "";
        }
    }
}
