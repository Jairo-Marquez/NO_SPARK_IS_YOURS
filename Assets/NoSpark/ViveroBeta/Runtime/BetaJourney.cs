using NoSpark.Core;
using NoSpark.StageA;
using NoSpark.ViveroAlpha;
using NoSpark.ViveroVS1;
using UnityEngine;

namespace NoSpark.ViveroBeta
{
    [CreateAssetMenu(menuName="NO SPARK IS YOURS/Vivero/Beta integrada")]
    public sealed class BetaJourney : JourneyDefinition
    {
        public ComparisonScenario[] direct, flank;
        public EncounterDefinition[] objectives, flankObjectives;
        public ViveroPilotKit kit;
        public BetaDirector Director {get;private set;}
        bool runtime;
        public override JourneyDefinition CreateRuntime() { var clone=Instantiate(this);clone.runtime=true;return clone; }
        public override void ReleaseRuntime() {if(runtime)Destroy(this);}
        public override void BeginTrial(){if(Director)Director.ResetState();}
        public override int RoomCount=>8;
        public override int WorkshopAfterRoom=>3;
        public override bool ExternalLoadout=>true;
        public override string Introduction=>"VIVERO BETA · Recompensas, reserva, tres reliquias y rutas excluyentes. Taller tras el cuarto encuentro; siete principales y Jardinero.";
        public override string Completion=>"Vivero despejado. Build y decisiones de expedición registradas en el resultado. R comienza otra expedición sin conservar remaches.";
        public ComparisonScenario Preview(int room,int choice)=>room>=0 && room<8 ? (choice==1?flank:direct)[room] : null;
        public EncounterDefinition PreviewObjective(int room,int choice)=>room>=0 && room<8 ? (choice==1?flankObjectives:objectives)[room] : null;
        int Choice(int i)=>Director && Director.State!=null ? Director.State.Route(i) : 0;
        public override ComparisonScenario GetRoom(int i)=>Preview(i,Choice(i));
        public override EncounterDefinition GetEncounter(int i)=>PreviewObjective(i,Choice(i));
        public override bool BlocksSimulation(StageASession s)=>Director && Director.Overlay;
        public override float PlayerDamageScale(HitInfo hit)=>Director && Director.State.Has(SupportRelic.Insulator) && hit.Source==HitSource.Arc && hit.DonatedDevice ? .6f : 1;
        public override void ConfigureEnemy(EnemyActor actor)
        {if(actor.kind==EnemyKind.Brote)actor.kind=EnemyKind.Podador;else if((int)actor.kind>=(int)EnemyKind.Sembrador)actor.gameObject.AddComponent<AlphaEnemy>();}
        public override void DressRoom(StageASession s)
        {
            kit.Dress(s);
            var brood=s.GetComponent<AlphaDirector>();if(!brood)brood=s.gameObject.AddComponent<AlphaDirector>();
            brood.Built(s);brood.enabled=false;
            if(!Director)Director=s.gameObject.AddComponent<BetaDirector>();
            Director.Built(s,this);
        }
        public override void RoomResolved(StageASession s)
        {
            if(Director.State.PayAndOffer(s.RoomIndex))
            {
                if(s.RoomIndex==7 && Director.State.Has(SupportRelic.Stitch))s.Player.Integrity.Heal(10);
                Director.OpenDecisions();
            }
        }
        public override bool Validate(out string error)
        {
            error=null;
            if(direct==null || flank==null || objectives==null || flankObjectives==null || direct.Length!=8 || flank.Length!=8 || objectives.Length!=8 || flankObjectives.Length!=8 || !kit || !kit.Valid)
            {error="Beta necesita dos rutas por encuentro, sus objetivos y el kit.";return false;}
            for(int i=0;i<8;i++)for(int r=0;r<2;r++)
                if(!Preview(i,r) || !PreviewObjective(i,r) || !PreviewObjective(i,r).Validate(Preview(i,r),out error))return false;
            return true;
        }
    }
}
