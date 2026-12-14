using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly Dictionary<string,Sprite[]> actorAtlas=new Dictionary<string,Sprite[]>();
        readonly Dictionary<string,V> actorLastPositions=new Dictionary<string,V>();
        readonly Dictionary<string,float> actorImpacts=new Dictionary<string,float>(),actorInterrupts=new Dictionary<string,float>();
        readonly HashSet<string> actorDefeated=new HashSet<string>();
        readonly Dictionary<string,V> actorEnemySizes=new Dictionary<string,V>();
        readonly Dictionary<SpriteRenderer,V> actorMechanismSizes=new Dictionary<SpriteRenderer,V>();
        WorkPhase actorLastBellows;float actorFinish;SpriteRenderer actorFuelleSocket,actorCartSocket;
        V actorPrevious;int actorDirection;float actorInteraction,actorJunAttention;bool actorEnabled;
        public bool ActorsActive=>actorEnabled;
        public int ActorDirection=>actorDirection;
        public int ActorFrame {get;private set;}
        public int ActorTesaFrame {get;private set;}
        public int ActorJunFrame {get;private set;}
        public int ActorBellowsFrame {get;private set;}
        public int ActorCartFrame {get;private set;}
        public static string ActorRole(Combatant e)=>e.Role==EnemyRole.CableWinch?"tensor":e.Role==EnemyRole.SlagBellows?"fuelle-escoria":e.Role==EnemyRole.CrossShuttle?"cruceta":e.Role==EnemyRole.RailKeeper?"guardavia":e.Role==EnemyRole.WaterPump?"bomba":e.Role==EnemyRole.FurnaceBell?"campana":e.Role==EnemyRole.Porter?"portero":e.Role==EnemyRole.Marker?"marcador":e.Role==EnemyRole.Shuttle||e.Role==EnemyRole.Standard&&e.Shooter?"lanzadera":"cerrador";
        bool RedesignedWorkshopTesa => IllustratedWorkshop && FoundryExpeditionReview.RoomPlanSelected;

        Sprite ActorSprite(string id,int column,int row=0,bool supportedTesa=false)
        {
            bool workshopTesa=id=="tesa"&&IllustratedWorkshop;
            string workshopAtlas = workshopTesa ? (RedesignedWorkshopTesa ? "tesa-p09" : "tesa") : null;
            string key = workshopTesa ? PatioWorkshopArt + workshopAtlas : id;
            if (supportedTesa) key += "-supported";
            if(!actorAtlas.TryGetValue(key,out var frames)){
                bool useViveroAtlas=host.Session.Downstream&&WorldGraph.DownstreamSpace(host.Session.State.Temporary.Space)||
                    host.Session.InsideArchive&&(id=="tensor"||id=="cruceta");
                var texture = workshopTesa ? TravesiaProfile.Load<Texture2D>(PatioWorkshopArt + workshopAtlas) : null;
                if(!texture&&useViveroAtlas)texture=TravesiaProfile.Load<Texture2D>(ViveroArt+id);
                if(!texture)texture=host.Session.TramaFoundry?TravesiaProfile.Load<Texture2D>(TramaArt+id):null;
                if(!texture)texture=(PulsoReview.Selected||FoundryExpeditionReview.Selected)?TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Pulso/Actors/"+id):null;
                if(!texture&&(EvolutionReview.Selected||host.Session.Downstream))texture=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/Evolution/Actors/"+id);
                if(!texture)texture=TravesiaProfile.Load<Texture2D>("NoSpark/Renacimiento/ActorsT063/"+id);
                if(!texture)throw new InvalidOperationException("Missing T06.3 atlas "+id);
                int size=id=="campana"||id=="bomba"?96:64,columns=texture.width/size,rows=texture.height/size;
                Vector2 pivot=id=="miga"?new Vector2(.5f,.22f):id=="tesa"&&!supportedTesa?new Vector2(.375f,.35f):new Vector2(.5f,.5f);
                frames=new Sprite[columns*rows];for(int y=0;y<rows;y++)for(int x=0;x<columns;x++){
                    var sprite=Sprite.Create(texture,new Rect(x*size,texture.height-(y+1)*size,size,size),pivot,id=="miga"?48:32);sprite.name=id+"/"+y+"/"+x;frames[y*columns+x]=sprite;transient.Add(sprite);
                }actorAtlas.Add(key,frames);
            }
            var tex=frames[0].texture;int cell=id=="campana"||id=="bomba"?96:64;
            return frames[row*(tex.width/cell)+column];
        }
        void BuildActors()
        {
            actorEnabled=ActorReview.Selected&&(host.Session.Expansion||host.Session.FoundryExpedition);actorPrevious=host.Session.Combat.Player.Position;actorDirection=0;actorInteraction=actorJunAttention=0;actorLastPositions.Clear();actorImpacts.Clear();actorInterrupts.Clear();actorDefeated.Clear();
            actorEnemySizes.Clear();actorMechanismSizes.Clear();actorFuelleSocket=actorCartSocket=null;actorFinish=0;actorLastBellows=host.Session.Combat.Bellows.Phase;if(!actorEnabled)return;ActorSprite("miga",0);
            foreach(var e in host.Session.Combat.Enemies){if((CombatWorld.IsExpansionEnemy(e.Role)||CombatWorld.IsPilotEnemy(e.Role)||CombatWorld.IsRenacerExpansionRole(e.Role)||CombatWorld.IsRepertoryEnemy(e.Role)||e.Role==EnemyRole.Custodio||e.Role==EnemyRole.Sembradora||e.Role==EnemyRole.BrassIndex||e.Role==EnemyRole.Compas||CombatWorld.HasRegionalProjection(e.Role)))continue;actorLastPositions[e.Id]=e.Position;var v=enemies[e.Id];var size=v.sprite.bounds.size;actorEnemySizes[e.Id]=new V(Mathf.Abs(size.x*v.transform.lossyScale.x),Mathf.Abs(size.y*v.transform.lossyScale.y));}
            var serviceActor = PaintedLaundryEntry || PaintedVentilation || (host.Session.FoundryExpedition && host.Session.RegulatorMechanism != null)
                ? null : serviceMarker;
            foreach(var v in new[]{serviceActor,latch,closure,expansionLever,expansionLatch})if(v){var size=v.sprite.bounds.size;actorMechanismSizes[v]=new V(Mathf.Abs(size.x*v.transform.lossyScale.x),Mathf.Abs(size.y*v.transform.lossyScale.y));}
            if(fan && !PaintedVentilation)actorFuelleSocket=Image("T06.3 · alojamiento Fuelle",null,host.Session.Combat.BellowsPosition,new V(.20f,.24f),8);
            if(cartGear)actorCartSocket=Image("T06.3 · alojamiento Carro",null,host.Session.Combat.CartPosition,new V(.20f,.24f),8);
        }
        void ActorFact(Fact f)
        {
            if(!actorEnabled)return;
            if(f.Kind=="enemy.damage")actorImpacts[f.Detail]=.14f;
            if(f.Kind=="enemy.interrupted")actorInterrupts[f.Detail]=.18f;
            if(f.Kind=="enemy.defeated")actorDefeated.Add(f.Detail);
            if(f.Kind=="jun.attention")actorJunAttention=1;
            if(f.Kind=="tesa.bowl"||f.Kind=="tesa.attention"||f.Kind=="jun.attention"||f.Kind=="infrastructure.channel")actorInteraction=.22f;
        }
        void TickActors(float dt)
        {
            if(!actorEnabled)return;var s=host.Session;var c=s.Combat;
            V delta=c.Player.Position-actorPrevious;if(delta.sqrMagnitude>.000001f)actorDirection=ActorReview.Direction8(delta);
            actorPrevious=c.Player.Position;actorInteraction=Mathf.Max(0,actorInteraction-dt);actorJunAttention=Mathf.Max(0,actorJunAttention-dt);
            if(navigation&&(c.Needle.Phase==NeedlePhase.Preparation||c.Needle.Phase==NeedlePhase.Impact))actorDirection=ActorReview.Direction8(s.TramaFoundry?c.NeedleDirection:c.Player.Aim);
            ActorFrame=ActorReview.MigaFrame(c,Moving,stride,hurt>0,actorInteraction>0);
            body.sprite=ActorSprite("miga",ActorFrame,actorDirection);body.transform.localScale=Vector3.one;body.transform.localRotation=Quaternion.identity;body.transform.position=UnityPhysics.ToUnity(c.Player.Position);body.color=navigation&&hurt>0?new Color(1,.67f,.51f):Color.white;
            if(tesa){
                bool reduced = ReviewProfiles.ReducedMotion;
                bool redesigned = RedesignedWorkshopTesa;
                int phase = reduced ? 0 : (int)(clock/.45f)%3;
                if (PatioActive && s.FoundryExpedition && s.State.TesaSupportRestored)
                {
                    float elapsed = PatioSupportElapsed;
                    phase = reduced || elapsed >= .8f ? 2 : elapsed >= .36f ? 1 : 0;
                    if (redesigned && !reduced && elapsed >= .8f)
                    {
                        // Keep the return pose and briefly lower the gaze during the settled idle.
                        float idle = float.IsPositiveInfinity(elapsed) ? clock : elapsed;
                        if (idle % 3.6f >= 3.44f) phase = 1;
                    }
                }
                else if (redesigned && !reduced)
                {
                    float beat = clock % 2f;
                    float settleAt = s.State.AirRestored ? 1.8f : 1.48f;
                    phase = beat < .9f || beat >= settleAt ? 0 : beat < 1.32f ? 1 : 2;
                }
                if(s.TramaFoundry&&bowl)bowl.enabled=false;ActorTesaFrame=(s.State.TesaSupportRestored?6:s.State.AirRestored?3:0)+phase;
                tesa.sprite=ActorSprite("tesa",ActorTesaFrame,0,s.State.TesaSupportRestored);tesa.transform.localScale=Vector3.one;tesa.transform.position=UnityPhysics.ToUnity(GameSession.TesaPosition);tesa.color=Color.white;
            }
            if (expansionJun)
            {
                if (viveroWorktable) TickViveroJun(s.State.Irrigated);
                else
                {
                    ActorJunFrame=s.State.Irrigated?3+(ReviewProfiles.ReducedMotion?0:(int)(clock/.45f)%3):actorJunAttention>0?1+(ReviewProfiles.ReducedMotion?0:(int)(clock/.35f)%2):0;
                    expansionJun.sprite=ActorSprite("jun",ActorJunFrame);
                }
                Fit(expansionJun,new V(1.25f,1.25f));
                expansionJun.color=Color.white;
            }
            bool workshopCruceta = HasExpeditionPaint(WorldGraph.ReturnWorkshop);
            foreach(var e in c.Enemies){
                if((CombatWorld.IsExpansionEnemy(e.Role)||CombatWorld.IsPilotEnemy(e.Role)||CombatWorld.IsRenacerExpansionRole(e.Role)||CombatWorld.IsRepertoryEnemy(e.Role)||e.Role==EnemyRole.Custodio||e.Role==EnemyRole.Sembradora||e.Role==EnemyRole.BrassIndex||e.Role==EnemyRole.Compas||CombatWorld.HasRegionalProjection(e.Role)))continue;
                var renderer=enemies[e.Id];float impact=actorImpacts.TryGetValue(e.Id,out var damage)?damage:0,interrupt=actorInterrupts.TryGetValue(e.Id,out var left)?left:0;
                V last=actorLastPositions.TryGetValue(e.Id,out var previousPosition)?previousPosition:e.Position;bool moved=V.Distance(last,e.Position)>.00001f;
                int state=ActorReview.EnemyFrame(e,impact>0,interrupt>0,moved,actorDefeated.Contains(e.Id));
                if(e==c.RedesignedCampana && (c.CampanaSteamWarning || c.CampanaSteamActive))
                    state=c.CampanaSteamWarning?2:3;
                if(e.Role==EnemyRole.WaterPump&&e.AttackState==1)state=e.PatternStep%2==0?9:10;
                if(e.Role==EnemyRole.DispatchProwler && e.AttackState==3 && e.Recovery>0) state=ActorReview.EnemyFrame(e,false,true,false,false);
                renderer.sprite = workshopCruceta && e.Alive && e.Id == "retorno.cruceta" ? e.AttackState switch
                {
                    1 => Asset(ExpeditionArt + "taller-cruceta-aviso"),
                    3 => Asset(ExpeditionArt + "taller-cruceta-leva"),
                    _ => ActorSprite(ActorRole(e),state,ActorReview.Direction4(e.Aim))
                } : ActorSprite(ActorRole(e),state,ActorReview.Direction4(e.Aim));
                renderer.enabled=e.Alive||actorDefeated.Contains(e.Id);renderer.flipX=false;renderer.color=navigation&&interrupt>0?new Color(.63f,1,.93f):navigation&&impact>0?new Color(1,.78f,.58f):Color.white;Fit(renderer,actorEnemySizes[e.Id]);renderer.transform.position=UnityPhysics.ToUnity(e.Position);
                if (e.Alive && !c.Defeated && e.AttackState==1)
                {
                    // The directional frame supplies the weapon silhouette. A held stance also reads in reduced motion.
                    V pullback=e.Role switch
                    {
                        EnemyRole.Rusher or EnemyRole.Closer or EnemyRole.DispatchProwler or EnemyRole.RailKeeper => -e.Aim*.14f,
                        EnemyRole.Porter => -e.Aim*.08f,
                        _ => V.zero
                    };
                    renderer.transform.position=UnityPhysics.ToUnity(e.Position+pullback);
                    if (e.Role==EnemyRole.CrossShuttle && c.RenacerOvens)
                        Fit(renderer,new V(actorEnemySizes[e.Id].x*1.16f,actorEnemySizes[e.Id].y*.86f));
                }
                if(e.Role==EnemyRole.DispatchProwler && interrupt<=0 && impact<=0)
                    renderer.color=e.AttackState==1 ? new Color(1,.56f,.28f) : new Color(.72f,.82f,.98f);
                actorLastPositions[e.Id]=e.Position;actorImpacts[e.Id]=Mathf.Max(0,impact-dt);actorInterrupts[e.Id]=Mathf.Max(0,interrupt-dt);
            }
            if(actorLastBellows!=WorkPhase.Ready&&c.Bellows.Phase==WorkPhase.Ready)actorFinish=.18f;actorLastBellows=c.Bellows.Phase;actorFinish=Mathf.Max(0,actorFinish-dt);
            bool bellowsHost=ReferenceEquals(c.Heart.Host,c.Bellows),cartHost=ReferenceEquals(c.Heart.Host,c.Cart);
            bool returning=c.Heart.Location==HeartLocation.ToFrame;
            ActorBellowsFrame=c.Bellows.Phase==WorkPhase.Warning?2:c.Bellows.Phase==WorkPhase.Working?3:returning&&V.Distance(lastHeartSource,c.BellowsPosition)<.7f?5:actorFinish>0?4:bellowsHost?1:0;
            ActorCartFrame=c.Cart.Phase==WorkPhase.Blocked?3:c.Cart.Phase==WorkPhase.Working?2:returning&&V.Distance(lastHeartSource,c.CartPosition)<.7f?4:cartHost?1:0;
            if(fan){fan.sprite=ActorSprite("fuelle",ActorBellowsFrame);fan.color=Color.white;Fit(fan,new V(.8f,1.05f));fan.transform.position=UnityPhysics.ToUnity(c.BellowsPosition);}
            if(cartGear){cartGear.sprite=ActorSprite("carro",ActorCartFrame);cartGear.color=Color.white;Fit(cartGear,new V(.65f,1.6f));cartGear.transform.position=UnityPhysics.ToUnity(c.CartPosition);}
            if(actorFuelleSocket){actorFuelleSocket.sprite=ActorSprite("receptor",bellowsHost?1:0);Fit(actorFuelleSocket,new V(.20f,.24f));actorFuelleSocket.color=Color.white;actorFuelleSocket.transform.position=UnityPhysics.ToUnity(c.BellowsPosition+new V(0,.22f));}
            if(actorCartSocket){actorCartSocket.sprite=ActorSprite("receptor",cartHost?1:0);Fit(actorCartSocket,new V(.20f,.24f));actorCartSocket.color=Color.white;actorCartSocket.transform.position=UnityPhysics.ToUnity(c.CartPosition+new V(0,.22f));}
            foreach(var pair in actorMechanismSizes){var v=pair.Key;string id=v==expansionLever?"canal":v==expansionLatch&&s.State.Temporary.Space==WorldGraph.Head?"acople":v==latch||v==closure||v==expansionLatch?"cierre":"receptor";int active=v==expansionLever?s.Channel:v==expansionLatch?s.ExpansionBarrierClosed?0:1:v==latch||v==closure?s.State.AirRestored?1:0:s.State.Restored?1:0;v.sprite=ActorSprite(id,active==0?0:1);Fit(v,pair.Value);v.color=Color.white;}
            heart.sprite=ActorSprite("latido",0);Fit(heart,new V(.36f,.36f));heart.color=Color.white;
            // The one existing HeartAuthority projection remains the only active cyan heart.
        }
    }
}
