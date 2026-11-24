using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool FinalContent=>Content==WorldGraph.FinalContent||EvolutionContent;
        public bool FinalRestored=>WorldGraph.Has(Restorations,WorldGraph.FinalService);
        bool ValidFinal(){
            if(Schema!=2||Restorations==null||UnlockedRoutes==null||DiscoveredSpaces==null||ClearedSpaces==null||Temporary==null||Equipment==null)return false;
            var core=Copy();core.Content=WorldGraph.EcosContent;
            core.Restorations=Array.FindAll(core.Restorations,x=>!WorldGraph.FinalFact(x));core.UnlockedRoutes=Array.FindAll(core.UnlockedRoutes,x=>!WorldGraph.FinalFact(x));
            core.DiscoveredSpaces=Array.FindAll(core.DiscoveredSpaces,x=>!WorldGraph.FinalSpace(x));core.ClearedSpaces=Array.FindAll(core.ClearedSpaces,x=>!WorldGraph.FinalSpace(x));
            if(WorldGraph.FinalSpace(core.Temporary.Space))core.Temporary.Space=StableIds.Bank;if(WorldGraph.FinalSpace(core.Checkpoint))core.Checkpoint=StableIds.Bank;
            if(!core.Valid())return false;
            if(!WorldGraph.SetValid(Restorations,x=>WorldGraph.KnownRestoration(x,true)||WorldGraph.ExpansionService(x)||WorldGraph.EcosFact(x)||WorldGraph.FinalFact(x))||!WorldGraph.SetValid(UnlockedRoutes,x=>WorldGraph.KnownRoute(x,true)||WorldGraph.ExpansionService(x)||WorldGraph.EcosFact(x)||WorldGraph.FinalFact(x)))return false;
            if(!WorldGraph.SetValid(DiscoveredSpaces,x=>Array.Exists(WorldGraph.FinalSpaces,s=>s.Id==x))||!WorldGraph.SetValid(ClearedSpaces,x=>Array.Exists(WorldGraph.FinalSpaces,s=>s.Id==x&&s.Encounter)))return false;
            if(!Array.Exists(WorldGraph.FinalSpaces,s=>s.Id==Temporary.Space)||!Array.Exists(WorldGraph.FinalSpaces,s=>s.Id==Checkpoint))return false;
            foreach(string id in WorldGraph.FinalFacts)if(WorldGraph.Has(Restorations,id)!=WorldGraph.Has(UnlockedRoutes,id))return false;
            bool local=WorldGraph.Has(Restorations,WorldGraph.FinalLocal),certificate=WorldGraph.Has(Restorations,WorldGraph.FinalCertificate),released=WorldGraph.Has(Restorations,WorldGraph.FinalReleased);
            if((Array.Exists(DiscoveredSpaces,WorldGraph.FinalSpace)||Array.Exists(ClearedSpaces,WorldGraph.FinalSpace)||Array.Exists(Restorations,WorldGraph.FinalFact)||WorldGraph.FinalSpace(Temporary.Space)||WorldGraph.FinalSpace(Checkpoint))&&!ArchiveRestored)return false;
            if(local&&(!WorldGraph.Has(DiscoveredSpaces,WorldGraph.FinalRegulators)||!AirRestored||!HeatRestored||!WaterRestored||!Irrigated))return false;
            if(certificate&&(!local||!WorldGraph.Has(DiscoveredSpaces,WorldGraph.FinalLoom)))return false;
            if((WorldGraph.Has(DiscoveredSpaces,WorldGraph.FinalLoom)||Temporary.Space==WorldGraph.FinalLoom||Checkpoint==WorldGraph.FinalLoom)&&!local)return false;
            if((WorldGraph.Has(DiscoveredSpaces,WorldGraph.FinalQuiet)||Temporary.Space==WorldGraph.FinalQuiet||Checkpoint==WorldGraph.FinalQuiet||WorldGraph.Has(ClearedSpaces,WorldGraph.FinalQuiet))&&!certificate)return false;
            if(released&&(!certificate||!WorldGraph.Has(ClearedSpaces,WorldGraph.FinalQuiet)))return false;
            return !FinalRestored||released;
        }
    }
    public sealed partial class GameSession
    {
        public bool FinalCampaign {get;}
        public static readonly V FinalConsole=new V(-5,-1.7f),FinalRegulatorPosition=new V(3,0);
        bool finalCycle;float finalBowl;
        public bool FinalSitting=>FinalCampaign&&Safe&&State.FinalRestored&&finalBowl>0;
        void ResetFinal(){finalCycle=false;finalBowl=0;}
        void ObserveFinal(string kind,string detail){
            if(!FinalCampaign||Combat==null)return;
            if(kind=="order.accepted"&&detail=="Fuelle")finalCycle=State.Temporary.Space==WorldGraph.FinalQuiet&&Combat.Completed&&WorldGraph.Has(State.Restorations,WorldGraph.FinalReleased);
            if(kind=="recover.accepted"||kind=="transfer.accepted")finalCycle=false;
        }
        bool ConfirmFinal(string id){
            if(!FinalCampaign||Paused||Defeated||!Combat.Completed)return false;
            if(WorldGraph.Has(State.Restorations,id))return true;
            var d=State.Copy();ConfirmRoom(d);d.Restorations=WorldGraph.Add(d.Restorations,id);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,id);
            if(!d.Valid()||!Commit(d))return false;Emit("final.confirmed",id);return true;
        }
        void StepFinal(float dt,bool wasWorking,FrameInput input){
            if(!FinalCampaign)return;
            if(input.Move.sqrMagnitude>.001f||!NearTesa)finalBowl=0;else finalBowl=N.Max(0,finalBowl-dt);
            if(Defeated){finalCycle=false;return;}
            if(wasWorking&&!Combat.Bellows.Busy&&finalCycle&&ReferenceEquals(Combat.Heart.Host,Combat.Bellows)){
                finalCycle=false;
                if(ConfirmFinal(WorldGraph.FinalService)){Combat.Request(CommandKind.Recover);Emit("final.message","Regulación local confirmada. Los frenos de sobrecarga permanecen; el latido vuelve a Miga. Regresa al Patio por el umbral sur.");}
            }
        }
        public bool FinalInteractionAvailable {get{
            if(!FinalCampaign)return false;string s=State.Temporary.Space;V p=Combat.Player.Position;
            return Safe&&State.FinalRestored&&NearTesa||(s==WorldGraph.FinalThreshold||s==WorldGraph.FinalRegulators||s==WorldGraph.FinalLoom)&&V.Distance(p,FinalConsole)<1.1f||s==WorldGraph.FinalQuiet&&(V.Distance(p,FinalRegulatorPosition)<1.1f||V.Distance(p,Combat.BellowsPosition)<1.1f);
        }}
        bool TryFinalInteraction(out bool result){
            result=false;if(!FinalInteractionAvailable)return false;string s=State.Temporary.Space;
            if(Safe){finalBowl=2.4f;tesaAttention=4;Emit("tesa.attention","La esquina sigue abierta. Mi mano aún se detiene; siéntate un momento.");Emit("final.bowl","Miga se sienta y responde al ritmo imperfecto de Tesa.");Emit("final.message","Primera campaña completada. Trama conserva aire, calor, agua, riego y registros. Tesa sigue remendando. Puedes explorar y volver a compartir este momento cuando quieras.");result=true;return true;}
            if(s==WorldGraph.FinalThreshold){result=true;Emit("final.message","Protección de sobrecarga: activa. Certificaciones: retenidas en el enlace central. Las estaciones locales responden; sus frenos deben permanecer.");}
            else if(s==WorldGraph.FinalRegulators){result=ConfirmFinal(WorldGraph.FinalLocal);Emit("final.message",result?"Jun: «El agua mueve la rueda; el aire y el calor tienen regulación propia. No necesitan que te quedes aquí». Cotejo local confirmado. El Telar está al este; el atajo sur vuelve al Patio.":"Las estaciones aún no confirman todos sus servicios.");}
            else if(s==WorldGraph.FinalLoom){result=ConfirmFinal(WorldGraph.FinalCertificate);Emit("final.message",result?"Sira: «Cada estación certificará su trabajo. El freno de sobrecarga queda separado». El Telar devuelve las confirmaciones locales; Quietud aún retiene el regulador al este.":"Falta cotejar las estaciones en la Cámara de reguladores.");}
            else if(V.Distance(Combat.Player.Position,FinalRegulatorPosition)<1.1f){result=ConfirmFinal(WorldGraph.FinalReleased);Emit("final.message",result?State.FinalRestored?"La regulación local continúa. Quietud conserva los frenos; las confirmaciones ya no dependen de su aislamiento.":"Regulador liberado. Presta al Fuelle de arranque y ordena un ciclo completo; recuperar antes lo cancela.":"Quietud aún contiene el regulador. Lee sus barridos y alcanza los cierres laterales cuando se abren.");}
            else if(State.FinalRestored){result=true;Emit("final.message","El arrancador ya volvió a Miga. La red mantiene su regulación local.");}
            else if(!WorldGraph.Has(State.Restorations,WorldGraph.FinalReleased)){Emit("final.message","Libera primero el regulador central después del combate.");}
            else if(Combat.Heart.Location==HeartLocation.Frame)result=Combat.Request(CommandKind.Transfer,"Fuelle");
            else if(ReferenceEquals(Combat.Heart.Host,Combat.Bellows))result=Combat.Request(CommandKind.Order);
            return true;
        }
        public string FinalObjective {get{
            string s=State.Temporary.Space;
            if(!State.ArchiveRestored)return EcosObjective;
            if(State.FinalRestored)return Safe?"PRIMERA CAMPAÑA COMPLETADA · Tesa llama al cuenco. E junto a ella: sentarse y responder; puedes seguir explorando.":"Regulación final confirmada y latido recuperado. Regresa al Patio; los servicios y hallazgos pendientes permanecen.";
            if(s==WorldGraph.FinalThreshold)return "Comprueba la señal del cierre junto a la placa suroeste. Este: Cámara de reguladores; oeste: Archivo.";
            if(s==WorldGraph.FinalRegulators)return WorldGraph.Has(State.Restorations,WorldGraph.FinalLocal)?"Estaciones cotejadas. Este: Telar Central; sur: retorno al Patio.":"Jun espera en la estación suroeste. E / X: cotejar aire, calor, agua y riego reales.";
            if(s==WorldGraph.FinalLoom)return WorldGraph.Has(State.Restorations,WorldGraph.FinalCertificate)?"Certificación local preparada. Este: Quietud; los frenos protectores permanecerán.":"Consulta a Sira en la placa suroeste. E / X: devolver autonomía a los reguladores locales.";
            if(s==WorldGraph.FinalQuiet)return !Combat.Completed?"Quietud · evita el corredor fijado y las marcas. Tras el barrido, alcanza un cierre lateral expuesto; ambas agujas sirven.":!WorldGraph.Has(State.Restorations,WorldGraph.FinalReleased)?"Quietud se detuvo. E / X junto al regulador central: liberar el cierre.":"Regulador libre. Fuelle al noroeste: prestar y ordenar un ciclo completo. Recuperar antes cancela; el relevo local devolverá el latido.";
            return "Archivo confirmado. Desde la Antesala, el umbral este conduce al Corazón de Trama.";
        }}
    }
}
