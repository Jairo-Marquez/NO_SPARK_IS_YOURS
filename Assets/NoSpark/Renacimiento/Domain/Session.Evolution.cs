using System;
namespace NoSpark.Renacimiento
{
    public sealed partial class SaveData
    {
        public bool EvolutionContent=>Content==WorldGraph.EvolutionContent||CosturaContent;
        bool ValidEvolution(){
            if(Schema!=2||Restorations==null||UnlockedRoutes==null||DiscoveredSpaces==null||ClearedSpaces==null||Temporary==null||Equipment==null)return false;
            var core=Copy();core.Content=WorldGraph.FinalContent;
            core.Restorations=Array.FindAll(core.Restorations,x=>!WorldGraph.EvolutionFact(x));core.UnlockedRoutes=Array.FindAll(core.UnlockedRoutes,x=>!WorldGraph.EvolutionFact(x));
            core.DiscoveredSpaces=Array.FindAll(core.DiscoveredSpaces,x=>!WorldGraph.EvolutionSpace(x));core.ClearedSpaces=Array.FindAll(core.ClearedSpaces,x=>!WorldGraph.EvolutionSpace(x));
            if(WorldGraph.EvolutionSpace(core.Temporary.Space))core.Temporary.Space=StableIds.Bank;if(WorldGraph.EvolutionSpace(core.Checkpoint))core.Checkpoint=StableIds.Bank;
            if(!core.Valid())return false;
            if(!WorldGraph.SetValid(Restorations,x=>WorldGraph.EvolutionFact(x)||WorldGraph.Has(core.Restorations,x))||!WorldGraph.SetValid(UnlockedRoutes,x=>WorldGraph.EvolutionFact(x)||WorldGraph.Has(core.UnlockedRoutes,x)))return false;
            if(!WorldGraph.SetValid(DiscoveredSpaces,x=>Array.Exists(WorldGraph.EvolutionSpaces,s=>s.Id==x))||!WorldGraph.SetValid(ClearedSpaces,x=>Array.Exists(WorldGraph.EvolutionSpaces,s=>s.Id==x&&s.Encounter)))return false;
            if(!Array.Exists(WorldGraph.EvolutionSpaces,s=>s.Id==Temporary.Space)||!Array.Exists(WorldGraph.EvolutionSpaces,s=>s.Id==Checkpoint))return false;
            for(int i=0;i<WorldGraph.EvolutionDiscoveries.Length;i++){
                string space=WorldGraph.EvolutionSpaces[32+i].Id,fact=WorldGraph.EvolutionDiscoveries[i];
                bool found=WorldGraph.Has(Restorations,fact),visited=WorldGraph.Has(DiscoveredSpaces,space);
                if(found!=WorldGraph.Has(UnlockedRoutes,fact)||found&&!visited)return false;
                if((visited||WorldGraph.Has(ClearedSpaces,space)||Temporary.Space==space||Checkpoint==space)&&!WorldGraph.Has(UnlockedRoutes,WorldGraph.EvolutionGate(i)))return false;
                if(found&&WorldGraph.Find(space).Encounter&&!WorldGraph.Has(ClearedSpaces,space))return false;
            }
            return true;
        }
    }
    public sealed partial class GameSession
    {
        public bool Evolution {get;}
        public static readonly V EvolutionDesk=new V(-5,-1.7f);
        public bool EvolutionInteractionAvailable=>Evolution&&WorldGraph.EvolutionSpace(State.Temporary.Space)&&V.Distance(Combat.Player.Position,EvolutionDesk)<1.1f;
        bool evolutionGraftCycle;
        void ObserveEvolution(string kind,string detail){if(!Evolution||State.Temporary.Space!=WorldGraph.Grafts)return;if(kind=="order.accepted"&&detail=="Fuelle")evolutionGraftCycle=ReferenceEquals(Combat.Heart.Host,Combat.Bellows);if(kind=="recover.accepted"||kind=="transfer.accepted")evolutionGraftCycle=false;}
        void StepEvolution(bool wasWorking){if(!Evolution||!evolutionGraftCycle||!wasWorking||Combat.Bellows.Busy)return;evolutionGraftCycle=false;if(ConfirmEvolution(2)){Combat.Request(CommandKind.Recover);Emit("evolution.message","Jun: «Esta etiqueta se queda. El injerto puede crecer sin borrar lo que había». El Fuelle terminó su trabajo; el latido vuelve a Miga.");}}
        bool ConfirmEvolution(int i){
            if(!Evolution||Paused||Defeated||!Combat.Completed||WorldGraph.EvolutionIndex(State.Temporary.Space)!=i)return false;
            string id=WorldGraph.EvolutionDiscoveries[i];if(WorldGraph.Has(State.Restorations,id))return true;
            var d=State.Copy();ConfirmRoom(d);d.Restorations=WorldGraph.Add(d.Restorations,id);d.UnlockedRoutes=WorldGraph.Add(d.UnlockedRoutes,id);if(!d.Valid()||!Commit(d))return false;Emit("evolution.confirmed",id);return true;
        }
        bool TryEvolutionInteraction(out bool result){
            result=false;if(!EvolutionInteractionAvailable)return false;int i=WorldGraph.EvolutionIndex(State.Temporary.Space);
            if(!Combat.Completed){Emit("evolution.message","El puesto queda al otro lado de las líneas anunciadas. Despeja el encuentro para leerlo.");return true;}
            if(i==2&&!WorldGraph.Has(State.Restorations,WorldGraph.EvolutionDiscoveries[2])){Emit("evolution.message","Jun: «El injerto necesita aire una sola vez. Presta al Fuelle y deja terminar la orden; después nos quedamos nosotros». El Fuelle está al noroeste.");result=true;return true;}
            result=ConfirmEvolution(i);Emit("evolution.message",EvolutionTexts[i]);return true;
        }
        public static readonly string[] EvolutionTexts={"El sobre de tela conserva tres remiendos distintos. «Si el destinatario cambia de casa, el camino también puede cambiar». Nadie tachó el primer nombre.","El molde partido conserva una costura de cobre. Su dueña eligió repararlo; la galería del sur comunica con el Tendal cuando este hallazgo queda confirmado.","Jun deja la etiqueta anterior junto al brote nuevo. Dos escrituras comparten el mismo bancal.","Una barra gastada conserva marcas de manos. La máquina no trabajaba sola: alguien sujetaba aquí el contrapeso mientras otra persona abría el agua.","Sira: «No la envié. Decía que todo estaba bien y todavía no lo sabía». La carta conserva el hueco. Después del relevo, el paso este vuelve al Corazón.","La galería no celebra una ciudad terminada. Un cuenco espera bajo una tela por remendar; los reguladores locales siguen trabajando y Miga puede marcharse."};
        public string EvolutionObjective {get{int i=WorldGraph.EvolutionIndex(State.Temporary.Space);return i<0?FinalObjective:!Combat.Completed?i==0?"Tendal · la cruceta fija sus cuatro líneas antes de disparar. Cobertura y flancos dejan acercarte con ambas agujas.":i==1?"Moldes · el Guardavía fija una recta antes de cargar. Sal de esa línea y aprovecha su recuperación.":"Contrapesos · separa la carga del Guardavía y las líneas de cruceta. El Carro puede cortar proyectiles.":WorldGraph.Has(State.Restorations,WorldGraph.EvolutionDiscoveries[i])?"Hallazgo conservado. Puedes volver por el umbral oeste o seguir un retorno ya abierto.":i==2?"Jun espera en el puesto suroeste. Consulta su trabajo; después presta al Fuelle y ordena un ciclo completo.":"Puesto suroeste · E / X: leer y conservar este hallazgo opcional.";}}
    }
}
