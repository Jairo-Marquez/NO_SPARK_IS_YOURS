using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool ExpansionContent=>Content==WorldGraph.ExpansionContent||EcosContent;
        public bool WaterRestored=>WorldGraph.Has(Restorations,WorldGraph.Water);
        public bool Irrigated=>WorldGraph.Has(Restorations,WorldGraph.Irrigation);
        bool ValidExpansion(){
            if(Restorations==null||UnlockedRoutes==null||DiscoveredSpaces==null||ClearedSpaces==null||Temporary==null||Equipment==null)return false;
            // Reuse V07's strict contract on the historical projection, then validate expansion dependencies.
            var core=Copy();core.Content=WorldGraph.FoundryContent;
            core.Restorations=Array.FindAll(core.Restorations??Array.Empty<string>(),x=>!WorldGraph.ExpansionService(x));
            core.UnlockedRoutes=Array.FindAll(core.UnlockedRoutes??Array.Empty<string>(),x=>!WorldGraph.ExpansionService(x));
            core.DiscoveredSpaces=Array.FindAll(core.DiscoveredSpaces??Array.Empty<string>(),x=>!WorldGraph.ExpansionSpace(x));
            core.ClearedSpaces=Array.FindAll(core.ClearedSpaces??Array.Empty<string>(),x=>!WorldGraph.ExpansionSpace(x));
            if(core.Temporary==null)return false;
            if(WorldGraph.ExpansionSpace(core.Temporary.Space))core.Temporary.Space=StableIds.Bank;
            if(WorldGraph.ExpansionSpace(core.Checkpoint))core.Checkpoint=StableIds.Bank;
            if(!core.Valid())return false;
            if(!WorldGraph.SetValid(Restorations,x=>WorldGraph.KnownRestoration(x,true)||WorldGraph.ExpansionService(x))||!WorldGraph.SetValid(UnlockedRoutes,x=>WorldGraph.KnownRoute(x,true)||WorldGraph.ExpansionService(x)))return false;
            if(!WorldGraph.SetValid(DiscoveredSpaces,x=>Array.Exists(WorldGraph.ExpandedSpaces,s=>s.Id==x))||!WorldGraph.SetValid(ClearedSpaces,x=>WorldGraph.Find(x)!=null&&WorldGraph.Find(x).Encounter))return false;
            if(!Array.Exists(WorldGraph.ExpandedSpaces,s=>s.Id==Temporary.Space)||!Array.Exists(WorldGraph.ExpandedSpaces,s=>s.Id==Checkpoint))return false;
            if((WorldGraph.ExpansionSpace(Temporary.Space)||WorldGraph.ExpansionSpace(Checkpoint))&&!TesaSupportRestored)return false;
            foreach(string id in new[]{WorldGraph.Conduit,WorldGraph.Gate,WorldGraph.Crossing,WorldGraph.Water,WorldGraph.Irrigation,WorldGraph.SecretPath,WorldGraph.Memory,WorldGraph.WaterPost})if(WorldGraph.Has(Restorations,id)!=WorldGraph.Has(UnlockedRoutes,id))return false;
            bool conduit=WorldGraph.Has(Restorations,WorldGraph.Conduit),gate=WorldGraph.Has(Restorations,WorldGraph.Gate),bridge=WorldGraph.Has(Restorations,WorldGraph.Crossing);
            if(conduit&&!HeatRestored||gate&&(!conduit||!WorldGraph.Has(ClearedSpaces,WorldGraph.Gates))||bridge&&(!gate||!WorldGraph.Has(ClearedSpaces,WorldGraph.Bridge))||WaterRestored&&(!bridge||!WorldGraph.Has(ClearedSpaces,WorldGraph.Pump))||Irrigated&&(!WaterRestored||!conduit))return false;
            if(WorldGraph.Has(Restorations,WorldGraph.WaterPost)&&!WaterRestored||WorldGraph.Has(Restorations,WorldGraph.SecretPath)&&!TesaSupportRestored||WorldGraph.Has(Restorations,WorldGraph.Memory)&&!gate)return false;
            return true;
        }
    }
    public sealed partial class GameSession
    {
        public bool Expansion {get;}
        public int Channel {get;private set;}
        float expansionWork;string expansionPending="";bool expansionCycle;
        public bool ExpansionBarrierClosed=>Expansion&&(State.Temporary.Space==WorldGraph.Gates&&!WorldGraph.Has(State.Restorations,WorldGraph.Gate)||State.Temporary.Space==WorldGraph.Bridge&&!WorldGraph.Has(State.Restorations,WorldGraph.Crossing));
        public static readonly V ExpansionControl=new V(-4,-1.2f),ExpansionLatch=new V(4,1.3f),JunPosition=new V(-5,2.5f);
        void ComposeExpansion(){Channel=0;expansionWork=0;expansionPending="";expansionCycle=false;SyncExpansion();}
        void SyncExpansion(){if(physics is IExpansionPhysics p)p.ExpansionBarrier(ExpansionBarrierClosed);}
        void ObserveExpansion(string kind,string detail){
            if(!Expansion||Combat==null)return;
            if(kind=="order.accepted"&&detail=="Fuelle")expansionCycle=Combat.Completed;
            if(kind=="recover.accepted"||kind=="transfer.accepted")expansionCycle=false;
        }
        bool ConfirmExpansion(string id){
            if(Defeated||Paused||!Combat.Completed)return false;
            if(WorldGraph.Has(State.Restorations,id))return true;
            var d=State.Copy();ConfirmRoom(d);d.Restorations=WorldGraph.Add(d.Restorations,id);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,id);
            if(!d.Valid()||!Commit(d))return false;
            Emit("restoration.confirmed",id);SyncExpansion();return true;
        }
        void StepExpansion(float dt,bool wasWorking){
            if(!Expansion)return;
            if(Defeated){expansionPending="";expansionWork=0;expansionCycle=false;return;}
            if(expansionWork>0){
                if(!Combat.Completed||V.Distance(Combat.Player.Position,ExpansionLatch)>1.4f){expansionWork=0;expansionPending="";Emit("infrastructure.cancelled");}
                else {expansionWork=N.Max(0,expansionWork-dt);if(expansionWork==0){string id=expansionPending;expansionPending="";ConfirmExpansion(id);}}
            }
            if(!wasWorking||Combat.Bellows.Busy||!expansionCycle||!ReferenceEquals(Combat.Heart.Host,Combat.Bellows))return;
            string space=State.Temporary.Space;
            string service=space==WorldGraph.Distributor?WorldGraph.Water:space==WorldGraph.Head&&State.WaterRestored?WorldGraph.Irrigation:null;
            if(service!=null&&ConfirmExpansion(service)){Combat.Request(CommandKind.Recover);expansionCycle=false;}
        }
        bool TryExpansionInteraction(out bool result){
            result=false;if(!Expansion)return false;var pos=Combat.Player.Position;string s=State.Temporary.Space;
            if(s==WorldGraph.Delivery&&V.Distance(pos,JunPosition)<1.2f){Emit("jun.attention",State.Irrigated?"Jun: El agua llega sola. Voy a repartir los brotes; ya no tengo que llevar cada cuenco.":"Jun: Tengo los sobres secos y la pieza del horno. Las semillas esperan agua del Embalse; mira la cabecera.");result=true;return true;}
            string secret=s==WorldGraph.Beds?WorldGraph.SecretPath:s==WorldGraph.Gallery?WorldGraph.Memory:s==WorldGraph.Distributor&&State.WaterRestored?WorldGraph.WaterPost:null;
            if(secret!=null&&V.Distance(pos,new V(-7,-4.5f))<1.1f){result=ConfirmExpansion(secret);if(result)Emit("discovery.confirmed",secret);return true;}
            if(s==WorldGraph.Head&&V.Distance(pos,ExpansionLatch)<1.1f&&!WorldGraph.Has(State.Restorations,WorldGraph.Conduit)){result=ConfirmExpansion(WorldGraph.Conduit);return true;}
            if(s!=WorldGraph.Gates&&s!=WorldGraph.Bridge)return false;
            string id=s==WorldGraph.Gates?WorldGraph.Gate:WorldGraph.Crossing;
            if(V.Distance(pos,ExpansionControl)<1.1f){
                if(Combat.Completed&&!WorldGraph.Has(State.Restorations,id)){Channel=1-Channel;Emit("infrastructure.channel",Channel==1?"Canal de mantenimiento seleccionado. Asegura el cierre del otro lado.":"Caudal principal seleccionado.");result=true;}return true;
            }
            if(V.Distance(pos,ExpansionLatch)<1.1f){
                if(Combat.Completed&&Channel==1&&(s!=WorldGraph.Bridge||Combat.Cart.Position>.8f)&&Combat.ClocksReady){expansionWork=.9f;expansionPending=id;Emit("infrastructure.working",id);result=true;}
                else Emit("infrastructure.rejected",s==WorldGraph.Bridge?"Canal de mantenimiento y Carro al extremo norte; recupera el latido antes de asegurar.":"Despeja y selecciona canal de mantenimiento en el mando oeste.");
                return true;
            }
            return false;
        }
        public bool ExpansionInteractionAvailable {
            get{if(!Expansion)return false;string s=State.Temporary.Space;V p=Combat.Player.Position;return s==WorldGraph.Delivery&&V.Distance(p,JunPosition)<1.2f||(s==WorldGraph.Gates||s==WorldGraph.Bridge||s==WorldGraph.Head)&&V.Distance(p,ExpansionLatch)<1.1f||(s==WorldGraph.Gates||s==WorldGraph.Bridge)&&V.Distance(p,ExpansionControl)<1.1f||(s==WorldGraph.Beds||s==WorldGraph.Gallery||s==WorldGraph.Distributor)&&V.Distance(p,new V(-7,-4.5f))<1.1f;}
        }
        public string ExpansionObjective {
            get{
                string s=State.Temporary.Space;
                if(!State.TesaSupportRestored)return FoundryObjective;
                if(State.Irrigated)return s==StableIds.Bank?"El agua sostiene el trabajo. Tesa conserva sus grietas; Jun ya puede repartir brotes. Explora los pasos que dejaste pendientes.":"El riego permanece. Vuelve al patio de sobres por el atajo sur; después regresa al Patio del Nudo.";
                if(s==WorldGraph.Delivery)return "Habla con Jun si quieres. Este: bancales secos. Hay que llevar agua, no más cuencos.";
                if(s==WorldGraph.Beds)return Combat.Completed?"Busca la cabecera al este. Una marca de cobre baja señala un paso de mantenimiento.":"Cruza entre bancales, busca el flanco y corta las líneas de tiro. Las jardineras son cobertura.";
                if(s==WorldGraph.Head)return !Combat.Completed?"Libera la cabecera: evita las marcas y usa los bancales para romper la línea.":!WorldGraph.Has(State.Restorations,WorldGraph.Conduit)?"Asegura la pieza cerámica en el cierre del este (E / X). Preparar no hace aparecer agua.":State.WaterRestored?"El agua ya llega. Ordena un ciclo completo del Fuelle para poner en servicio el riego.":"Conducción preparada, pero seca. Este: Embalse; vuelve después de recuperar su distribución.";
                if(s==WorldGraph.Gates||s==WorldGraph.Bridge)return !Combat.Completed?"Despeja el acceso y observa el suelo seguro antes de accionar la infraestructura.":ExpansionBarrierClosed?s==WorldGraph.Gates?"Mando oeste: elige canal de mantenimiento. Cierre este: asegura el paso sin alejarte.":"Elige mantenimiento en el mando oeste y lleva el Carro al norte. Recupera y asegura el cierre este.":"Paso asegurado permanentemente. La ruta este está abierta; los mandos ya no cierran sobre nadie.";
                if(s==WorldGraph.Pump)return Combat.Completed?"Bomba resuelta. Este: distribuidor; aquí todavía no se concede agua.":"Bomba madre alterna canal alto y bajo. Lee el corredor, usa cobertura y alcanza el cierre lateral expuesto.";
                if(s==WorldGraph.Distributor)return State.WaterRestored?"Distribución confirmada. Sur: cabecera del Vivero; norte: Patio. El riego local aún debe arrancar.":"Canales y Bomba liberados. Ordena un ciclo del Fuelle para que el circuito local mantenga el agua.";
                if(s==WorldGraph.Rim)return "Las marcas altas guardan el Desborde. Este: compuertas; observa la cuenca antes de cruzar.";
                if(s==WorldGraph.Gallery)return "Las marcas de altura conducen a una memoria al suroeste. Este: pasarela; oeste: regreso seguro.";
                if(s==WorldGraph.Spillway)return "El aliviadero divide las líneas: Carro cubre el cruce; Fuelle puede interrumpir y desviar. Este: pasarela.";
                return "El calor ya permanece. Entra al Vivero por el paso oeste de la entrada de Fundición.";
            }
        }
    }
}
