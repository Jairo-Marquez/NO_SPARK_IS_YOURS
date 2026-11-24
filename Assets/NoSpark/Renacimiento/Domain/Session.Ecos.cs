using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool EcosContent=>Content==WorldGraph.EcosContent||FinalContent;
        public bool ArchiveRestored=>WorldGraph.Has(Restorations,WorldGraph.EchoService);
        bool ValidEcos(){
            if(Restorations==null||UnlockedRoutes==null||DiscoveredSpaces==null||ClearedSpaces==null||Temporary==null||Equipment==null)return false;
            var core=Copy();core.Content=WorldGraph.ExpansionContent;
            core.Restorations=Array.FindAll(core.Restorations,x=>!WorldGraph.EcosFact(x));core.UnlockedRoutes=Array.FindAll(core.UnlockedRoutes,x=>!WorldGraph.EcosFact(x));
            core.DiscoveredSpaces=Array.FindAll(core.DiscoveredSpaces,x=>!WorldGraph.EcosSpace(x));core.ClearedSpaces=Array.FindAll(core.ClearedSpaces,x=>!WorldGraph.EcosSpace(x));
            if(WorldGraph.EcosSpace(core.Temporary.Space))core.Temporary.Space=StableIds.Bank;if(WorldGraph.EcosSpace(core.Checkpoint))core.Checkpoint=StableIds.Bank;
            if(!core.Valid())return false;
            if(!WorldGraph.SetValid(Restorations,x=>WorldGraph.KnownRestoration(x,true)||WorldGraph.ExpansionService(x)||WorldGraph.EcosFact(x))||!WorldGraph.SetValid(UnlockedRoutes,x=>WorldGraph.KnownRoute(x,true)||WorldGraph.ExpansionService(x)||WorldGraph.EcosFact(x)))return false;
            if(!WorldGraph.SetValid(DiscoveredSpaces,x=>Array.Exists(WorldGraph.EcosSpaces,s=>s.Id==x))||!WorldGraph.SetValid(ClearedSpaces,x=>Array.Exists(WorldGraph.EcosSpaces,s=>s.Id==x&&s.Encounter)))return false;
            if(!Array.Exists(WorldGraph.EcosSpaces,s=>s.Id==Temporary.Space)||!Array.Exists(WorldGraph.EcosSpaces,s=>s.Id==Checkpoint))return false;
            foreach(string id in WorldGraph.EcosFacts)if(WorldGraph.Has(Restorations,id)!=WorldGraph.Has(UnlockedRoutes,id))return false;
            if((Array.Exists(DiscoveredSpaces,WorldGraph.EcosSpace)||Array.Exists(ClearedSpaces,WorldGraph.EcosSpace)||WorldGraph.EcosSpace(Temporary.Space)||WorldGraph.EcosSpace(Checkpoint)||Array.Exists(Restorations,WorldGraph.EcosFact))&&!Irrigated)return false;
            string[] chain={WorldGraph.EchoTurn,WorldGraph.EchoRecord,WorldGraph.EchoPermit,WorldGraph.EchoSira,WorldGraph.EchoSent,WorldGraph.EchoService};
            string[] rooms={WorldGraph.EchoTurns,WorldGraph.EchoMemories,WorldGraph.EchoAuthorization,WorldGraph.EchoWorkshop,WorldGraph.EchoDepot,WorldGraph.EchoAntechamber};
            for(int i=0;i<chain.Length;i++)if(WorldGraph.Has(Restorations,chain[i])&&(!WorldGraph.Has(DiscoveredSpaces,rooms[i])||i>0&&!WorldGraph.Has(Restorations,chain[i-1])||WorldGraph.Find(rooms[i]).Encounter&&!WorldGraph.Has(ClearedSpaces,rooms[i])))return false;
            for(int i=1;i<rooms.Length;i++)if((WorldGraph.Has(DiscoveredSpaces,rooms[i])||Temporary.Space==rooms[i]||Checkpoint==rooms[i])&&!WorldGraph.Has(Restorations,chain[i-1]))return false;
            return !WorldGraph.Has(Restorations,WorldGraph.EchoFiche)||WorldGraph.Has(DiscoveredSpaces,WorldGraph.EchoEntrance);
        }
    }
    public sealed partial class GameSession
    {
        public bool Ecos {get;}
        public bool EcosArmed {get;private set;}
        public float EcosVerification {get;private set;}
        public static readonly V EcosConsoleA=new V(-4,-1.5f),EcosConsoleB=new V(4,-1.5f),SiraPosition=new V(0,1.5f),EcosRecordPosition=new V(-5,2);
        public bool EcosConfirmed(string id)=>WorldGraph.Has(State.Restorations,id);
        void ResetEcos(){EcosArmed=false;EcosVerification=0;}
        void ObserveEcos(string kind){if(Ecos&&EcosArmed&&State.Temporary.Space==WorldGraph.EchoAuthorization&&(kind=="recover.accepted"||kind=="transfer.accepted"&&EcosVerification>0)){ResetEcos();EmitEcosCancelled=true;}}
        bool EmitEcosCancelled;
        bool ConfirmEcos(string id){
            if(!Ecos||Paused||Defeated||!Combat.Completed)return false;
            if(EcosConfirmed(id))return true;
            var d=State.Copy();ConfirmRoom(d);d.Restorations=WorldGraph.Add(d.Restorations,id);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,id);
            if(!d.Valid()||!Commit(d))return false;
            Emit("ecos.confirmed",id);return true;
        }
        void StepEcos(float dt,bool wasActive){
            if(!Ecos)return;
            if(EmitEcosCancelled){EmitEcosCancelled=false;Emit("ecos.cancelled","Verificación detenida; los registros confirmados permanecen.");}
            if(Defeated){ResetEcos();return;}
            if(State.Temporary.Space!=WorldGraph.EchoAuthorization||!EcosArmed||EcosConfirmed(WorldGraph.EchoPermit))return;
            bool work=Combat.Bellows.Phase==WorkPhase.Working&&ReferenceEquals(Combat.Heart.Host,Combat.Bellows);
            if(work&&wasActive&&V.Distance(Combat.Player.Position,EcosConsoleB)<1.1f&&Combat.Completed){
                EcosVerification+=dt;
                if(EcosVerification>=.4f&&ConfirmEcos(WorldGraph.EchoPermit)){ResetEcos();Combat.Request(CommandKind.Recover);Emit("ecos.message","Estación verificada aquí. La orden ya distingue reparación de intrusión.");}
            }else if(EcosVerification>0){ResetEcos();Emit("ecos.cancelled","La comprobación perdió continuidad. Arma otra vez la placa oeste.");}
        }
        public bool EcosInteractionAvailable {get {
            if(!Ecos||!WorldGraph.EcosSpace(State.Temporary.Space))return false;string id=State.Temporary.Space;V p=Combat.Player.Position;
            if(id==WorldGraph.EchoWorkshop)return V.Distance(p,SiraPosition)<1.2f;
            if(id==WorldGraph.EchoEntrance||id==WorldGraph.EchoMemories||id==WorldGraph.EchoAntechamber)return V.Distance(p,EcosRecordPosition)<1.1f;
            return id!=WorldGraph.EchoTurns&&V.Distance(p,EcosConsoleA)<1.1f||V.Distance(p,EcosConsoleB)<1.1f;
        }}
        bool TryEcosInteraction(out bool result){
            result=false;if(!EcosInteractionAvailable)return false;string s=State.Temporary.Space;
            bool nearA=V.Distance(Combat.Player.Position,EcosConsoleA)<1.1f;
            if(s==WorldGraph.EchoEntrance){result=ConfirmEcos(WorldGraph.EchoFiche);Emit("ecos.message","Ficha de Sira: «Una confirmación necesita un destino. Si una orden se repite, busca qué respuesta quedó sin enviar». La ficha señala la Sala de turnos.");}
            else if(s==WorldGraph.EchoTurns){result=Combat.Cart.Position>.8f&&Combat.ClocksReady&&ConfirmEcos(WorldGraph.EchoTurn);Emit("ecos.message",result?"Turno verificado. El Carro ha llevado la bandeja al extremo de recepción; el registro tiene destinatario.":"Despeja y lleva la bandeja con el Carro al extremo norte. Recupera antes de verificar en la placa este.");}
            else if(s==WorldGraph.EchoMemories){result=ConfirmEcos(WorldGraph.EchoRecord);Emit("ecos.message",result?"Registro: «Desborde. Cierre protector activado». Debajo: «Estación aislada; confirmación sin salida». Quietud esperaba una respuesta que su cierre impedía enviar.":"El registro sigue bajo amenaza. Interrumpe la marca o retírate tras las estanterías.");}
            else if(s==WorldGraph.EchoAuthorization){
                if(EcosConfirmed(WorldGraph.EchoPermit)){result=true;Emit("ecos.message","La autorización local permanece. El taller está al este.");}
                else if(nearA){EcosArmed=true;EcosVerification=0;result=true;Emit("ecos.message","Placa armada. Ordena al Fuelle y verifica junto al terminal este mientras trabaja. Recuperar cancela; puedes reintentar.");}
                else {result=true;Emit("ecos.message",EcosArmed?"Mantén un trabajo real del Fuelle mientras lees este terminal. La comprobación exige una sala segura.":"Arma la placa oeste antes de ordenar la comprobación.");}
            }
            else if(s==WorldGraph.EchoWorkshop){result=ConfirmEcos(WorldGraph.EchoSira);Emit("ecos.message",result?"Sira: «Esto sí responde a una estación real. No voy a repetir la orden; voy a devolverle su confirmación. El depósito conserva lo que no pudo salir». La ficha vuelve a su bandeja.":"Sira: «Trae el registro y una autorización comprobada aquí; no otra copia de la misma orden». ");}
            else if(s==WorldGraph.EchoDepot){
                if(nearA){EcosArmed=true;result=true;Emit("ecos.message","Origen cotejado. Mueve el Carro hasta el extremo norte, recupera y verifica el destino en la placa este.");}
                else {result=EcosArmed&&Combat.Cart.Position>.8f&&Combat.ClocksReady&&ConfirmEcos(WorldGraph.EchoSent);Emit("ecos.message",result?"Confirmación entregada. El destino acepta el trabajo local; el circuito deja de pedir la misma orden.":"Falta cotejar el origen oeste, despejar o situar la bandeja al norte. Recupera antes de confirmar el destino.");}
            }
            else if(s==WorldGraph.EchoAntechamber){result=Combat.ClocksReady&&ConfirmEcos(WorldGraph.EchoService);Emit("ecos.message",result?FinalCampaign?"Placa: «Arrancador público de mantenimiento. Préstamo al taller del Nudo». El Archivo confirma su servicio. El umbral este conduce al Corazón; el arrancador sigue siendo único y recuperable.":"Placa: «Arrancador público de mantenimiento. Préstamo al taller del Nudo». Miga conserva una responsabilidad, no el alma de Trama. El Archivo verifica su servicio; el Telar Central sigue cerrado.":"Recupera el arrancador y deja terminar su recarga antes de cerrar la comprobación local.");}
            return true;
        }
        public string EcosObjective {get {
            string s=State.Temporary.Space;
            if(!State.Irrigated)return ExpansionObjective;
            if(!WorldGraph.EcosSpace(s))return State.ArchiveRestored?"El Archivo confirma su trabajo. Vuelve a Tesa por el Patio; el Telar Central pertenece a una etapa posterior.":"Jun ya reparte brotes. Busca en el distribuidor del Embalse el umbral norte situado a la izquierda del regreso al Patio: conduce al Archivo y a la ficha de Sira.";
            if(s==WorldGraph.EchoEntrance)return "Lee la ficha de Sira junto a las placas del noroeste (E / X). Este: Sala de turnos; oeste: distribuidor y regreso.";
            if(s==WorldGraph.EchoTurns)return EcosConfirmed(WorldGraph.EchoTurn)?"Turno confirmado. Este: Galería de memorias; oeste: regreso al Umbral.":"Usa las estanterías para romper el tiro. Mueve el Carro al extremo norte y verifica desde la placa este con el latido recuperado.";
            if(s==WorldGraph.EchoMemories)return EcosConfirmed(WorldGraph.EchoRecord)?"La respuesta quedó aislada. Este: Cámara de autorizaciones.":"Las marcas amenazan el acceso al registro. Despeja y lee las placas del noroeste; la cobertura permanece disponible.";
            if(s==WorldGraph.EchoAuthorization)return EcosConfirmed(WorldGraph.EchoPermit)?"Autorización real confirmada. El taller de Sira está al este.":"Placa oeste: armar. Fuelle: ordenar. Terminal este: sostener lectura durante el trabajo en seguridad. Recuperar cancela sin perder registros.";
            if(s==WorldGraph.EchoWorkshop)return EcosConfirmed(WorldGraph.EchoSira)?"Sira cotejó el registro. Este: depósito; sur: regreso abierto al Patio.":"Habla con Sira junto a su mesa central. La ficha de entrada era suya; muéstrale la autorización local.";
            if(s==WorldGraph.EchoDepot){
                if(EcosConfirmed(WorldGraph.EchoSent))return FinalCampaign?"El mensaje llegó. Este: Antesala del Telar; allí podrás confirmar el relevo del Archivo.":"El mensaje llegó. Este: Antesala del Telar; el destino final aún permanece cerrado.";
                if(!Tesitura)return "Interrumpe las marcas y corta el tiro con el Carro. Coteja origen oeste y destino este, con la bandeja al norte y el latido recuperado.";
                if(!Combat.Completed)return "Depósito · interrumpe al Marcador. El Carro puede cortar el tiro.";
                if(!EcosArmed)return "Depósito · acércate a la placa oeste y pulsa E / X para cotejar el origen.";
                if(Combat.Cart.Position<=.8f)return "Origen cotejado · presta el latido al Carro y ordena que lleve la bandeja al norte.";
                if(Combat.Heart.Location!=HeartLocation.Frame)return "Bandeja al norte · R / LB para recuperar el latido.";
                if(!Combat.ClocksReady)return "Bandeja al norte · espera a que el latido termine de recuperarse.";
                return "Origen y bandeja listos · acércate a la placa este y pulsa E / X para entregar.";
            }
            if(FinalCampaign)return State.ArchiveRestored?"Archivo en servicio local. El paso este conduce al Corazón; al sur queda el atajo de regreso.":"Lee la placa del préstamo público al noroeste y confirma el relevo local. Después podrás entrar al Corazón por el este.";
            return State.ArchiveRestored?"Archivo en servicio local. Sur: atajo al Umbral; el Telar Central sigue cerrado. Regresa al Patio por el Taller de Sira.":"Lee la placa del préstamo público al noroeste y confirma el relevo local. No hay acceso jugable al Telar Central.";
        }}
    }
}
