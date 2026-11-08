using NoSpark.Core;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.ViveroAlpha;
using UnityEngine;
namespace NoSpark.Operation
{
    // Implemented only by the H11 scene. Operation never references the gameplay assembly.
    public interface IReservoirGameplay
    {
        void ConfigureGuardian(EnemyActor actor);
        void DressArena(StageASession session);
    }

    public interface ILivingReservoir
    {
        ComparisonScenario Scenario(LivingRoute route,int slot);
        void Dress(StageASession session,LivingRoute route,int slot);
        void Tick(StageASession session,float dt);
        bool Interact(StageASession session);
        bool Ready(StageASession session);
        int CompletedMask {get;}
    }

    // Scene-owned Archive implementation. Operation does not depend on the H13 assembly.
    public interface IArchiveGameplay
    {
        ComparisonScenario Scenario(ArchiveProgress progress,int slot);
        void Dress(StageASession session,ArchiveProgress progress,int slot);
        void ConfigureEnemy(EnemyActor actor);
        void Tick(StageASession session,float dt);
        bool Interact(StageASession session);
        bool Ready(StageASession session);
        int CompletedMask {get;}
        bool AtRecordStation(StageASession session,bool returning);
    }

    public interface IViveroGameplay
    {
        void Dress(StageASession session);
        void ConfigureEnemy(EnemyActor actor);
        bool Interact(StageASession session);
        bool AtDepot(StageASession session);
        bool AtExit(StageASession session);
    }

    public interface IHeartGameplay
    {
        bool Ready {get;}
        bool Selecting {get;}
        ComparisonScenario Scenario(int slot);
        EncounterDefinition Objective(int slot);
        void Dress(StageASession session);
        void ConfigureEnemy(EnemyActor actor);
        void Tick(StageASession session,float dt);
        bool Interact(StageASession session);
        bool AtExit(StageASession session);
    }

    [CreateAssetMenu(menuName="NO SPARK IS YOURS/Operación/Encender la Fundición")]
    public sealed class OperationJourney : JourneyDefinition,IDistrictDonationContinuity
    {
        public static System.Action<StageASession,OperationJourney,OperationDirector> InstallExtension;
        public BetaJourney vivero;
        internal IViveroGameplay Vivero=>Director?Director.GetComponent(typeof(IViveroGameplay)) as IViveroGameplay:null;
        internal IHeartGameplay Heart=>Director?Director.GetComponent(typeof(IHeartGameplay)) as IHeartGameplay:null;
        bool IsHeart=>Operation==CampaignOperation.Heart;
        bool InHeart(int room)=>IsHeart && room>=16;
        bool IDistrictDonationContinuity.CarryDonationAcrossDistrict=>IsVivero || IsHeart;
        bool IsVivero=>Operation==CampaignOperation.Vivero;
        public ComparisonScenario reservoirArena;
        public CampaignOperation Operation {get;internal set;}
        internal ILivingReservoir Living => Director?Director.GetComponent(typeof(ILivingReservoir)) as ILivingReservoir:null;
        internal LivingRoute RoutePlan {get;set;}
        internal IArchiveGameplay Archive => Director?Director.GetComponent(typeof(IArchiveGameplay)) as IArchiveGameplay:null;
        bool IsArchive=>Operation==CampaignOperation.Archive;
        bool InArchive(int room)=>IsArchive && room>=ArchiveProgress.FirstRoom;
        bool Standard(int room)=>Reservoir && RoutePlan.Active && room>=8 && room<LivingRoute.BossRoom;
        public override bool CanResolveCombat(StageASession s)=>InArchive(s.RoomIndex)?Archive.Ready(s):!Standard(s.RoomIndex) || Living.Ready(s);
        public override void TickRoom(StageASession s,float dt){if(InHeart(s.RoomIndex)){Heart.Tick(s,dt);return;}if(InArchive(s.RoomIndex))Archive.Tick(s,dt);else if(Standard(s.RoomIndex))Living.Tick(s,dt);}
        public override bool TryRoomInteraction(StageASession s)=>InHeart(s.RoomIndex)?Heart.Interact(s):IsVivero?Vivero.Interact(s):InArchive(s.RoomIndex)?Archive.Interact(s):Standard(s.RoomIndex) && Living.Interact(s);
        bool Reservoir => Operation==CampaignOperation.Reservoir;
        public ComparisonScenario[] foundryDirect,foundryFlank;
        public EncounterDefinition[] foundryObjectives,foundryFlankObjectives;
        public OperationDirector Director {get;private set;}
        bool runtime;
        public override JourneyDefinition CreateRuntime(){var clone=Instantiate(this);clone.runtime=true;return clone;}
        public override void ReleaseRuntime(){if(runtime)Destroy(this);}
        public override int RoomCount=>IsHeart?20:Reservoir?(RoutePlan.Active?13:9):16;
        public override int WorkshopAfterRoom=>3;
        public override int[] ExtraWorkshops=>Reservoir?System.Array.Empty<int>():new[]{11};
        public override int[] DistrictEntries=>IsHeart?new[]{8,16}:new[]{8};
        public override bool ExternalLoadout=>true;
        public override bool ExtendedLaws=>true;
        public override string CombatNotice(StageASession session) =>
            InArchive(session.RoomIndex)?session.RoomName+" · busca los controles señalados.":
            Reservoir && session.RoomIndex==RoomCount-1
                ?"Bomba madre · usa los contrafuertes. Busca la abertura del anillo."
                :Standard(session.RoomIndex)?session.RoomName+" · acércate a los controles marcados.":base.CombatNotice(session);
        public override bool AllowsResinLaw=>Director && Director.Save.profile.reservoirRestored;
        public override string WorkshopName=>IsVivero?(Director.District==0?"Fundición · Taller seguro":"Vivero · Taller seguro"):Director!=null && Director.District==1?(IsArchive?"Archivo · Taller seguro":"Fundición · Taller seguro"):"Vivero · Taller seguro";
        public override bool ControlsRestart=>true;
        public override bool CanAdvance(StageASession session)=>IsHeart?session.RoomIndex!=19:Reservoir?session.RoomIndex!=RoomCount-1:session.RoomIndex!=15;
        public override string Introduction=>IsHeart?"Interrumpir Quietud · Vivero → Fundición → cuatro salas del Corazón. Conserva tu bastidor y confirma el epílogo después de vencer.":IsVivero?"Abrir el Vivero · Fundición → Vivero. Siete encuentros, taller y guardián en cada distrito. El depósito se libera después del Jardinero.":IsArchive?"Recuperar el Archivo · Vivero → Archivo de Ecos.":Reservoir?"Devolver el agua · Vivero → Embalse suspendido.":"Encender la Fundición · Vivero de cobre → Fundición de barro. Siete encuentros y guardián en cada distrito. Taller después de cada cuarto principal.";
        public override string Completion=>IsHeart?"Quietud vencida. Confirma circulación o conservación en la salida segura.":IsVivero?"Jardinero vencido. Libera el depósito y confirma el regreso.":IsArchive?"Archivista vencido. Abre el registro y confirma el retorno.":Reservoir?"Bomba madre vencida. Selecciona el primer canal de servicio.":"Campana vencida. Abre las tres válvulas seguras para restaurar Fundición y regresar al refugio.";
        int Route(int room)=>Director!=null && Director.State!=null?Mathf.Max(0,Director.State.Route(room%8)):0;
        public ComparisonScenario Preview(int room,int choice)=>InHeart(room)?Heart.Scenario(room-16):IsVivero?(room<8?(choice==1?foundryFlank:foundryDirect)[room]:vivero.Preview(room-8,choice)):room<8?vivero.Preview(room,choice):IsArchive?Archive.Scenario(Director.ArchiveState,room-8):Reservoir?(Standard(room)?Living.Scenario(RoutePlan,room-8):reservoirArena):(choice==1?foundryFlank:foundryDirect)[room-8];
        public EncounterDefinition PreviewObjective(int room,int choice)=>InHeart(room)?Heart.Objective(room-16):IsVivero?(room<8?(choice==1?foundryFlankObjectives:foundryObjectives)[room]:vivero.PreviewObjective(room-8,choice)):room<8?vivero.PreviewObjective(room,choice):Reservoir || IsArchive?null:(choice==1?foundryFlankObjectives:foundryObjectives)[room-8];
        public override ComparisonScenario GetRoom(int index)=>Preview(index,Route(index));
        public override EncounterDefinition GetEncounter(int index)=>PreviewObjective(index,Route(index));
        public override Color FloorTint=>Director!=null && InHeart(Director.Session.RoomIndex)?new Color(.08f,.095f,.13f):Director!=null && Director.District==1?(IsArchive?new Color(.09f,.08f,.14f):Reservoir?new Color(.075f,.145f,.19f):new Color(.19f,.115f,.08f)):base.FloorTint;
        public override bool BlocksSimulation(StageASession s)=>Director!=null && (Director.Overlay || IsHeart && Heart!=null && Heart.Selecting);
        public override float EnemyTempo=>Director!=null?Director.Save.enemyTempo:1;
        public override float PlayerDamageScale(HitInfo hit)=>(Director!=null?Director.Save.damageHelp:1)*(Director!=null && Director.State.Has(SupportRelic.Insulator) && hit.DonatedDevice?.6f:1);
        public override bool TryPreventDeath(PlayerActor player)
        {
            if(Director==null || !Director.State.ConsumeFuse())return false;
            player.Integrity.RestoreValue(1,.65f);Director.Message="Fusible consumido: queda 1 de integridad.";return true;
        }
        public override void BeginTrial(){if(Director!=null)Director.ResetRun();}
        public override void DistrictEntered(StageASession s){Director.EnterSecondDistrict();}
        public override void ConfigureEnemy(EnemyActor actor)
        {
            if(InHeart(Director.Session.RoomIndex)){Heart.ConfigureEnemy(actor);return;}
            if(IsHeart && Director.District==0){Vivero.ConfigureEnemy(actor);return;}
            if(IsVivero && Director.District==1){Vivero.ConfigureEnemy(actor);return;}
            if(IsArchive && (actor.kind==EnemyKind.Centinela || actor.kind==EnemyKind.Registrador || actor.kind==EnemyKind.Archivista))
                Archive.ConfigureEnemy(actor);
            else if(actor.kind==EnemyKind.BombaMadre && Reservoir)
                (Director.GetComponent(typeof(IReservoirGameplay)) as IReservoirGameplay).ConfigureGuardian(actor);
            else if(actor.kind==EnemyKind.Brote)actor.kind=EnemyKind.Podador;
            else if(actor.kind==EnemyKind.Remachador || actor.kind==EnemyKind.Escudero || actor.kind==EnemyKind.Prensa || actor.kind==EnemyKind.Campana || actor.kind==EnemyKind.Artillero && Director!=null && (IsVivero?Director.District==0:Director.District==1))actor.gameObject.AddComponent<FoundryEnemy>();
            else if((int)actor.kind>=(int)EnemyKind.Sembrador)actor.gameObject.AddComponent<AlphaEnemy>();
        }
        public override void DressRoom(StageASession s)
        {
            if(!Director)Director=s.gameObject.AddComponent<OperationDirector>();
            InstallExtension?.Invoke(s,this,Director);
            Director.Built(s,this);
            if(InHeart(s.RoomIndex)){Heart.Dress(s);return;}
            if(IsHeart && s.RoomIndex<8){vivero.kit.Dress(s);Vivero.Dress(s);return;}
            if(IsVivero)
            {
                if(s.RoomIndex>=8)vivero.kit.Dress(s);
                Vivero.Dress(s);return;
            }
            if(s.RoomIndex<8)
            {
                vivero.kit.Dress(s);var brood=s.GetComponent<AlphaDirector>();if(!brood)brood=s.gameObject.AddComponent<AlphaDirector>();brood.Built(s);brood.enabled=false;
            }
            else if(InArchive(s.RoomIndex))
            {
                if(s.Phase!=TrialPhase.Workshop)Archive.Dress(s,Director.ArchiveState,s.RoomIndex-8);
            }
            else if(Standard(s.RoomIndex))Living.Dress(s,RoutePlan,s.RoomIndex-8);
            else if(Reservoir)
                (Director.GetComponent(typeof(IReservoirGameplay)) as IReservoirGameplay).DressArena(s);
            else
            {
                // Matte ceramics, separate decoration; only the existing room covers collide.
                for(int i=0;i<s.CoverObjects.Count;i++)
                {
                    var cover=s.CoverObjects[i];var renderer=cover.GetComponent<SpriteRenderer>();if(renderer)renderer.color=new Color(.45f,.25f,.16f);
                    s.Visuals.Ring("Horno mate · decoración",cover.transform,Vector2.zero,.35f,.06f,new Color(.95f,.55f,.22f),2,6);
                }
                for(int x=-8;x<9;x+=4)s.Visuals.Line("Tubería de presión · sin colisión",s.RoomRoot,new Vector2(x,-3.55f),new Vector2(x,3.55f),.055f,StageVisuals.Copper,-20);
            }
        }
        public override void RoomResolved(StageASession s){Director.Resolved();}
        public override bool Validate(out string error)
        {
            error=null;
            if(!vivero || !vivero.Validate(out error) || foundryDirect==null || foundryFlank==null || foundryObjectives==null || foundryFlankObjectives==null || foundryDirect.Length!=8 || foundryFlank.Length!=8 || foundryObjectives.Length!=8 || foundryFlankObjectives.Length!=8){error=error??"Faltan los dos itinerarios completos de Fundición.";return false;}
            for(int i=0;i<8;i++)
                if(!foundryObjectives[i] || !foundryObjectives[i].Validate(foundryDirect[i],out error) ||
                    !foundryFlankObjectives[i] || !foundryFlankObjectives[i].Validate(foundryFlank[i],out error))return false;
            if(reservoirArena && !reservoirArena.Validate(out error))return false;
            return true;
        }
    }
}
