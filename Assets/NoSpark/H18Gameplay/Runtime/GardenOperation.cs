using System;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NoSpark.H14Gameplay;
using NoSpark.H18Signals;
using UnityEngine;

namespace NoSpark.H18Gameplay
{
    public sealed class GardenOperation:MonoBehaviour,IViveroGameplay
    {
        public static readonly Vector2 Depot=ImpulseBellows.DepotClearance;
        StageASession s;OperationDirector owner;OperationJourney journey;
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        readonly GardenArt art=new GardenArt();int buds;Transform refugeRoot;SpriteRenderer depot;
        // H18: presentation signals only; never modifies combat or progression state.
        bool wasViveroCombat, heartLockedNotified;
        public void Bind(StageASession session,OperationJourney definition,OperationDirector director)
        {
            s=session;journey=definition;owner=director;
            owner.RestorationCommitted+=Restored;owner.DepotCommitted+=DepotCommitted;owner.EncounterCommitted+=EncounterCommitted;
            owner.DistrictCommitted+=DistrictCommitted;
            TramaRefuge.H18Summary=DrawSummary;TramaRefuge.H18Header=DrawHeader;
        }
        void OnDestroy()
        {
            if(owner){owner.RestorationCommitted-=Restored;owner.DepotCommitted-=DepotCommitted;owner.EncounterCommitted-=EncounterCommitted;owner.DistrictCommitted-=DistrictCommitted;}
            TramaRefuge.H18Summary=null;TramaRefuge.H18Header=null;
        }
        void Restored(CampaignOperation operation)
        {
            if(operation==CampaignOperation.Vivero)H18SignalBus.Emit("vivero_restored");
            if(owner.Save.profile.HeartReady)H18SignalBus.Emit("heart_ready");
        }
        void DepotCommitted(){H18SignalBus.Emit("vivero_depot_unlock");}
        void EncounterCommitted(CampaignOperation operation,int room)
        {if(operation==CampaignOperation.Vivero && room==15)H18SignalBus.Emit("jardinero_defeated");}
        void DistrictCommitted(CampaignOperation operation,int room)
        {if(operation==CampaignOperation.Vivero && room==8){H18SignalBus.Emit("vivero_arrival");H18SignalBus.Emit("amb_vivero");}}
        public void ConfigureEnemy(EnemyActor actor)
        {
            // Preserve the source type for display: Brote uses Podador logic, not its silhouette.
            EnemyKind originalKind=actor.kind;
            if(actor.kind==EnemyKind.Brote)actor.kind=EnemyKind.Podador;
            else if(actor.kind==EnemyKind.Sembrador || actor.kind==EnemyKind.Nido || actor.kind==EnemyKind.Jardinero)
                actor.gameObject.AddComponent<GardenEnemy>();
            art.AttachActor(actor,GardenArt.ActorId(originalKind),
                originalKind==EnemyKind.Jardinero?new Vector2(1.65f,1.65f):new Vector2(.9f,.9f));
        }
        public void Dress(StageASession session)
        {
            buds=0;
            if(session.Phase==TrialPhase.Workshop)return;
            if(session.RoomIndex==15)
            {
                depot=session.Visuals.MakeSprite("Depósito · E tras el Jardinero",session.RoomRoot,Depot,new Vector2(.7f,.9f),StageVisuals.Copper,8);
                session.Visuals.Ring("Depósito · liberación independiente",session.RoomRoot,Depot,.8f,.08f,StageVisuals.Amber,5,6);
                art.Apply(depot,"vivero_depot_locked",new Vector2(.9f,.9f));
            }
            session.Notify(owner.IsHeart?"Salida final · Vivero. Conserva tu equipo hacia Fundición y Corazón.":session.RoomIndex<8?"Primer distrito: Fundición. Superar Campana aquí no restaura el horno.":
                "Destino: Vivero. Siete encuentros y Jardinero; después libera el depósito y confirma el retorno.");
        }
        public bool TryBud(Vector2 nest)
        {
            if(buds>=4)return false;
            foreach(var offset in new[]{Vector2.down,Vector2.up,Vector2.left,Vector2.right})
            {
                Vector2 p=nest+offset*1.2f;
                if(Mathf.Abs(p.x)>8.5f || Mathf.Abs(p.y)>3)continue;
                bool clear=true;
                foreach(var rect in s.Covers(s.RoomIndex))if(p.x>rect.xMin-.35f && p.x<rect.xMax+.35f && p.y>rect.yMin-.35f && p.y<rect.yMax+.35f){clear=false;break;}
                foreach(var e in s.Enemies)if(e.Alive && Vector2.Distance(e.Position,p)<.8f){clear=false;break;}
                if(clear && s.TrySpawnEnemy(EnemyKind.Brote,p)){buds++;return true;}
            }
            return false;
        }
        public bool Interact(StageASession session)
        {
            if(owner.Overlay || session.Paused || session.PanelOpen || session.RoomIndex!=15 || session.Phase!=TrialPhase.Cleared)return false;
            if(AtDepot(session))
            {if(!owner.Garden.depotReleased)owner.ReleaseViveroDepot();return true;}
            if(AtExit(session))
            {if(!owner.Garden.depotReleased){H18SignalBus.Emit("vivero_depot_denied");session.Notify("Primero libera el depósito al noroeste.");}else owner.CompleteVivero();return true;}
            return false;
        }
        public bool AtDepot(StageASession session)=>Vector2.Distance(session.Player.Position,Depot)<=1.15f && StagePhysics.Visible(session.Player.Position,Depot,hits);
        public bool AtExit(StageASession session)=>Vector2.Distance(session.Player.Position,RoomLayout.Exit)<=1.15f && StagePhysics.Visible(session.Player.Position,RoomLayout.Exit,hits);
        void Update()
        {
            // Transition-based: one alert/layer cue on entering combat, one stop on exit.
            bool inCombat=owner && owner.IsVivero && !owner.InRefuge && s && s.InCombat;
            if(inCombat!=wasViveroCombat)
            {
                wasViveroCombat=inCombat;
                if(inCombat)
                {
                    H18SignalBus.Emit("vivero_enemies_alert");
                    H18SignalBus.Emit("combat_vivero_layer");
                }
                else H18SignalBus.Emit("combat_layer_stop");
            }
            if(!owner || !owner.IsVivero || owner.InRefuge || owner.Overlay || s.Paused || s.PanelOpen || s.RoomIndex!=15 || s.Phase!=TrialPhase.Cleared)return;
            if(owner.Message.StartsWith("No se pudo guardar",StringComparison.Ordinal)){s.Notify(owner.Message);return;}
            if(depot){depot.color=owner.Garden.depotReleased?StageVisuals.Cyan:StageVisuals.Copper;art.Apply(depot,owner.Garden.depotReleased?"vivero_depot_open":"vivero_depot_locked",new Vector2(.9f,.9f));}
            s.Notify(owner.Garden.depotReleased?"Depósito liberado · E en la salida confirma la restauración y el regreso.":"Jardinero vencido · resuelve la oferta, después E junto al depósito al noroeste.");
        }
        void LateUpdate()
        {
            if(!owner || !owner.InRefuge)return;
            var root=transform.Find("Refugio físico · sin combate");if(!root || root==refugeRoot)return;
            refugeRoot=root;
            var marker=s.Visuals.MakeSprite(owner.Save.profile.viveroRestored?"Jardín del Vivero · abierto":"Jardín del Vivero · pendiente",root,new Vector2(-7,2.8f),new Vector2(1.2f,.6f),
                owner.Save.profile.viveroRestored?new Color(.4f,.7f,.3f):StageVisuals.Copper,5);
            art.Apply(marker,owner.Save.profile.viveroRestored?"refuge_garden_restored":"refuge_garden_dormant",new Vector2(1.2f,.6f));
        }
        public void DrawSummary(OperationDirector director)
        {
            ReadableUI.Title("Estado al regresar · cuatro estaciones");
            if(!director.CanUseCampaign){GUILayout.Label("Guardado no verificable. Recupera la partida antes de continuar.");return;}
            foreach(CampaignOperation operation in new[]{CampaignOperation.Foundry,CampaignOperation.Reservoir,CampaignOperation.Archive,CampaignOperation.Vivero})
            {
                bool restored=CampaignGuide.Restored(director.Save.profile,operation);
                bool available=operation==CampaignOperation.Vivero?director.ViveroAvailable:operation==CampaignOperation.Foundry?director.H08Enabled:
                    operation==CampaignOperation.Reservoir?director.ReservoirAvailable:director.ArchiveAvailable;
                GUILayout.Label(CampaignGuide.Mission(operation)+" · "+(restored?"RESTAURADO":available?"PENDIENTE":"BLOQUEADO"));
            }
            GUILayout.Label(CampaignGuide.Checkpoint(director.Save.run));
            GUILayout.Label(CampaignGuide.Next(director.Save.profile,director.ReservoirAvailable,director.ArchiveAvailable,director.ViveroAvailable));
            GUILayout.Label(director.Save.profile.HeartReady?"Corazón: cuatro servicios confirmados. Interrumpir Quietud disponible en Expediciones.":"Corazón: bloqueado; requiere cuatro servicios restaurados y guardados.");
        }
        void DrawHeader(string panel)
        {
            if(panel=="prepare")art.Banner("vivero_mission_card");
            if(panel=="records" || panel=="map")
            {
                art.Banner("mission_progress_four_services");
                bool ready=owner.Save.profile.HeartReady;
                art.Banner(ready?"heart_ready_card":"heart_locked_card");
                if(!ready && !heartLockedNotified)
                {
                    heartLockedNotified=true;
                    H18SignalBus.Emit("heart_locked");
                }
                if(ready)heartLockedNotified=false;
            }
            if(panel=="consequences" && owner.Save.profile.viveroRestored)art.Banner("vivero_return_success");
        }
    }
}
