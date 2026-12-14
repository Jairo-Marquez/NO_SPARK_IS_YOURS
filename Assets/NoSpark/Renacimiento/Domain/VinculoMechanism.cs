using System;

namespace NoSpark.Renacimiento
{
    // Optional physics projection of session-owned state. No heart, save or independent tick.
    public interface IVinculoPhysics
    {
        void ConfigureVinculo(bool active);
        void SyncVinculo(VinculoMechanism mechanism);
    }

    public sealed class VinculoMechanism
    {
        public static readonly V PanelPosition=new V(-1,1.25f),PanelSize=new V(.18f,1.6f);
        public static readonly V ReturnPosition=new V(-1,2.85f),ReturnSize=new V(.18f,1.1f);
        public static readonly V LatchPosition=new V(-.35f,2.85f),ClosurePosition=new V(.95f,1.25f);
        public bool Prepared {get;private set;}
        public bool ReturnOpen {get;private set;}
        public bool Restored {get;private set;}
        public float Lift {get;private set;}
        public bool Open=>Lift>=1-1e-5f;
        public bool Solid=>!Open;
        public bool Occupied {get;private set;}
        public bool WindDriving {get;private set;}
        public VinculoMechanism(bool restored=false){if(restored)Confirm();}
        public bool ReleaseLatch(V player)
        {
            if(player.x<-.65f||V.Distance(player,LatchPosition)>.8f)return false;
            ReturnOpen=true;return true;
        }
        public bool Prepare(V player,bool safe)
        {
            if(!safe||player.x<-.4f||V.Distance(player,ClosurePosition)>.65f||!ReturnOpen)return false;
            Prepared=true;return true;
        }
        public void Confirm(){Restored=Prepared=ReturnOpen=true;Lift=1;}
        public void Step(float dt,CombatWorld world,bool windReachesPanel)
        {
            Occupied=CartWork.Overlaps(CartWork.Swept(PanelPosition,PanelPosition,PanelSize),world.Player.Position,world.Player.Radius+.12f);
            foreach(var e in world.Enemies)if(e.Alive&&CartWork.Overlaps(CartWork.Swept(PanelPosition,PanelPosition,PanelSize),e.Position,e.Radius+.12f))Occupied=true;
            WindDriving=world.Bellows.Phase==WorkPhase.Working&&ReferenceEquals(world.Heart.Host,world.Bellows)&&windReachesPanel;
            if(Restored){Lift=1;return;}
            // Closing never materializes a collider on an occupant, including enemies.
            if(Occupied&&Open)return;
            Lift=N.MoveTowards(Lift,WindDriving?1:0,dt/(WindDriving?.12f:.35f));
        }
    }

    public enum TesaPose {Stopped,Attention,Mending}

    public sealed partial class GameSession
    {
        public bool Vinculo {get;}
        public bool VinculoNarrative {get;}
        public VinculoMechanism RegulatorMechanism {get;private set;}
        public static readonly V TesaPosition=new V(-3,1.6f);
        float tesaAttention,tesaBeatClock;int tesaBeat;bool tesaCall,vinculoCycleEligible;
        public bool TesaPresent=>Vinculo&&Safe;
        public bool TesaReading=>TesaPresent&&tesaAttention>0;
        public bool NearTesa=>TesaPresent&&V.Distance(Combat.Player.Position,TesaPosition)<1.05f;
        public TesaPose TesaState=>tesaAttention>0&&!VinculoNarrative?TesaPose.Attention:State.AirRestored?TesaPose.Mending:TesaPose.Stopped;
        public bool TesaResponding=>TesaPresent&&tesaAttention>0&&State.AirRestored;
        public string TesaText=>FoundryCampaign?FoundryTesaText:VinculoNarrative?(State.AirRestored?"Ya llega aire. Puedo seguir con el remiendo. Déjame esta esquina.":"Quiero terminar este remiendo. La tela sigue húmeda; sin aire no puedo trabajar. El conducto llega del Lavadero."):State.AirRestored?"Ahora puedo seguir. Déjame esta esquina.":"La tela sigue húmeda. Sin aire no puedo terminarla. El conducto viene del Lavadero.";
        public bool VinculoInteractionAvailable=>Vinculo&&(
            TesaPresent&&V.Distance(Combat.Player.Position,TesaPosition)<1.05f||
            !FoundryExpedition&&State.Temporary.Space==WorldGraph.Regulator&&(
                NearLatch||NearClosure));
        const string VentilationRepairLabel="Restaurar ventilación";
        bool ExpeditionVentilationReady => FoundryExpedition && RegulatorMechanism!=null &&
            State.Restored && !State.AirRestored && Combat.Completed;
        public (V position, string label) ExpeditionVentilationAction =>
            ExpeditionVentilationReady ? (ServicePosition,VentilationRepairLabel) : default;
        public bool NearExpeditionVentilation => ExpeditionVentilationReady &&
            V.Distance(Combat.Player.Position,ServicePosition)<DoorUseRadius;

        bool NearLatch=>Combat.Player.Position.x>=-.65f&&V.Distance(Combat.Player.Position,VinculoMechanism.LatchPosition)<.8f;
        bool NearClosure=>Combat.Player.Position.x>=-.4f&&V.Distance(Combat.Player.Position,VinculoMechanism.ClosurePosition)<.65f;
        public string VinculoInteractionLabel=>TesaPresent?"E / X · Tesa":NearLatch?"E / X · Pestillo de retorno":"E / X · Cierre del regulador";
        void ComposeVinculo()
        {
            RegulatorMechanism=Vinculo&&State.Temporary.Space==WorldGraph.Regulator?new VinculoMechanism(State.AirRestored):null;
            tesaAttention=tesaBeatClock=0;tesaBeat=0;tesaCall=TesaPresent;vinculoCycleEligible=false;
            (physics as IVinculoPhysics)?.ConfigureVinculo(RegulatorMechanism!=null);
            SyncVinculoPhysics();
        }
        void SyncVinculoPhysics(){if(RegulatorMechanism!=null)(physics as IVinculoPhysics)?.SyncVinculo(RegulatorMechanism);}
        void StepVinculoBefore()
        {
            if(RegulatorMechanism==null)return;
            RegulatorMechanism.Step(0,Combat,WindReachesPanel());SyncVinculoPhysics();
        }
        bool WindReachesPanel()=>physics.Visible(Combat.BellowsPosition+V.right*.04f,new V(-1.12f,1.25f));
        void StepVinculo(float dt,FrameInput input)
        {
            if(!Vinculo)return;
            if(RegulatorMechanism!=null)
            {
                bool open=RegulatorMechanism.Open;
                RegulatorMechanism.Step(dt,Combat,WindReachesPanel());
                SyncVinculoPhysics();
                if(open!=RegulatorMechanism.Open)Emit("vinculo.panel",RegulatorMechanism.Open?"open":"closed");
            }
            if(!TesaPresent)return;
            if(VinculoNarrative){if(!NearTesa)tesaAttention=0;}
            else if(input.Move.sqrMagnitude>.001f||V.Distance(Combat.Player.Position,TesaPosition)>1.6f)tesaAttention=0;
            else tesaAttention=N.Max(0,tesaAttention-dt);
            if(tesaCall){tesaBeatClock+=dt;if(tesaBeat==0&&tesaBeatClock>=.2f){tesaBeat=1;Emit("tesa.bowl","first");}
                if(tesaBeat==1&&tesaBeatClock>=1.05f){tesaBeat=2;if(State.AirRestored)Emit("tesa.bowl","imperfect-answer");tesaCall=false;}}
        }
        bool TryVinculoInteraction(out bool accepted)
        {
            accepted=false;if(!VinculoInteractionAvailable)return false;
            if(TesaPresent){tesaAttention=4;tesaBeat=0;tesaBeatClock=0;tesaCall=true;Emit("tesa.attention",TesaText);if(State.AirRestored)Emit("tesa.response","Miga toca el cuenco");accepted=true;return true;}
            if(NearLatch){accepted=RegulatorMechanism.ReleaseLatch(Combat.Player.Position);if(accepted){SyncVinculoPhysics();Emit("vinculo.latch","return open");}return true;}
            accepted=RegulatorMechanism.Prepare(Combat.Player.Position,Combat.Completed&&State.Restored);
            if(accepted)Emit("vinculo.prepared","local circuit ready");else Emit("vinculo.rejected","Abre el pestillo de retorno y despeja las amenazas antes de preparar el circuito.");
            return true;
        }
    }
}
