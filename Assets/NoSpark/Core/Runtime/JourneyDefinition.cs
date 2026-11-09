using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.Core
{
    // Optional data contract. A/B1 leave StageASession.journey null.
    // Concrete districts depend on Core; Core never depends on their assemblies.
    public abstract class JourneyDefinition : ScriptableObject
    {
        public abstract int RoomCount { get; }
        // Zero based last combat room before the one safe workshop.
        public abstract int WorkshopAfterRoom { get; }
        public abstract ComparisonScenario GetRoom(int index);
        public abstract string Introduction { get; }
        public abstract string Completion { get; }
        public virtual Color FloorTint => new Color(.075f, .14f, .105f);
        public virtual EncounterDefinition GetEncounter(int index) => null;
        public virtual void DressRoom(StageASession session) { }
        public virtual void RoomResolved(StageASession session) { }
        public virtual void ConfigureEnemy(EnemyActor actor) { }
        public virtual void BeginTrial() { }
        public virtual JourneyDefinition CreateRuntime() => this;
        public virtual void ReleaseRuntime() { }
        public virtual bool BlocksSimulation(StageASession session) => false;
        public virtual bool ExternalLoadout => false;
        public virtual void TickRoom(StageASession session,float dt) { }
        public virtual bool TryRoomInteraction(StageASession session)=>false;
        public virtual bool CanResolveCombat(StageASession session)=>true;
        public virtual string CombatNotice(StageASession session) =>
            "VIVERO · " + session.RoomName + ". Despeja el encuentro; E en la salida continúa.";
        public virtual bool AllowsArcCheckpoint => false;
        public virtual bool AllowsResinLaw => false;
        public virtual bool ExtendedLaws => false;
        public virtual string WorkshopName => "Vivero · Taller seguro";
        public virtual bool CanAdvance(StageASession session) => true;
        public virtual bool ControlsRestart => false;
        public virtual int[] ExtraWorkshops => new int[0];
        public virtual int[] DistrictEntries => new int[0];
        public virtual bool TryPreventDeath(PlayerActor player) => false;
        public virtual void DistrictEntered(StageASession session) { }
        public virtual float EnemyTempo => 1;
        public virtual float PlayerDamageScale(HitInfo hit) => 1;
        public abstract bool Validate(out string error);
    }
}
