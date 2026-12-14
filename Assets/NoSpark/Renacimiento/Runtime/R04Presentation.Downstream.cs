using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        const string ViveroArt = "NoSpark/Renacimiento/ViveroC04/";
        readonly List<SpriteRenderer> canalExtension=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> irrigationWater = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> irrigationSprouts = new List<SpriteRenderer>();
        readonly List<(SpriteRenderer left, SpriteRenderer right, Combatant enemy)> cableAnchors = new List<(SpriteRenderer,SpriteRenderer,Combatant)>();
        SpriteRenderer irrigationValve, paintedIrrigationWater, paintedIrrigationSupply;
        string downstreamMessage = "";
        float downstreamMessageTime;

        void BuildDownstreamArt()
        {
            canalExtension.Clear(); irrigationWater.Clear(); irrigationSprouts.Clear(); cableAnchors.Clear(); irrigationValve = null;
            paintedIrrigationWater = paintedIrrigationSupply = null;
            patioVariants.Clear();
            ClearViveroR19();
            viveroWorktable = null;
            viveroDryRibs.Clear();
            downstreamMessage = ""; downstreamMessageTime = 0;
            var s = host.Session;
            if (!s.Downstream) return;
            string room = s.State.Temporary.Space;
            if (room == WorldGraph.Canal)
            {
                if (!HasExpeditionPaint(WorldGraph.Canal))
                    Watercourse(new[] { new V(7.8f,4.1f),new V(10.1f,4.1f),new V(11.3f,2.85f),new V(11.3f,0) }, false, canalExtension);
                return;
            }
            if (!WorldGraph.DownstreamSpace(room)) return;
            foreach (var kiln in foundryKilns) kiln.enabled = false;
            if (foundryDuct) foundryDuct.enabled = false;
            bool paintedPatio = PatioP1cActive;
            bool paintedHead = HasExpeditionPaint(WorldGraph.Head);
            bool paintedBeds = HasExpeditionPaint(WorldGraph.Beds);
            if (paintedPatio)
                BuildPatioP1cArt(s.State.Irrigated);
            else if (paintedBeds)
            {
                foreach (var tag in host.GetComponentsInChildren<SolidTag>())
                {
                    if (tag.name is "Oeste" or "Este" or "Norte" or "Sur" or "Cobertura norte" or "Cobertura sur" ||
                        tag.name.StartsWith("V07 \u00B7 pieza ", System.StringComparison.Ordinal))
                        HideVentilationRenderer(tag.GetComponent<SpriteRenderer>());
                }
                Image("Pintura de Bancales · sala", ExpeditionArt+"bancales-sala",
                    V.zero, new V(16.4f * (1280f / 720f), 16.4f), -5);
                string[] beds = { "bancales-norte", "bancales-sur", "bancales-foco" };
                for (int i=0; i<beds.Length; i++)
                    PaintExpeditionSolid(beds[i],s.Combat.Room.Solids[i],5);
            }
            else if (paintedHead)
            {
                string[] furniture = { "cabecera-jardinera-n", "cabecera-jardinera-s", "cabecera-poste" };
                for (int i=0; i<s.Combat.Room.Solids.Length; i++)
                    PaintExpeditionSolid(furniture[i],s.Combat.Room.Solids[i],5);
            }
            else
                foreach (Box bed in s.Combat.Room.Solids)
                {
                    var position=new V((bed.xMin+bed.xMax)*.5f,(bed.yMin+bed.yMax)*.5f);
                    var size=new V(bed.xMax-bed.xMin,bed.yMax-bed.yMin);
                    Image("Bancal · borde de terracota",ViveroArt+"bancal",position,size,5);
                }
            if (room == WorldGraph.Grafts)
            {
                floorSurface.sprite = Asset("NoSpark/Renacimiento/Evolution/floor-vivero");
                Fit(floorSurface,new V(26,14));
                Image("Bandeja de injertos",ViveroArt+"bandeja",GameSession.SeedTray,new V(2.6f,1.3f),7);
                Image("Escalera de servicio",ViveroArt+"escalera",new V(0,s.ArchiveRun?-5.7f:5.7f),new V(1.6f,1.1f),8);
                if (FoundryExpeditionReview.RenacerR09Selected) BuildViveroGraftMark();
            }
            if (room == WorldGraph.Delivery)
            {
                expansionJun = Image("Jun",null,GameSession.JunPosition,new V(1.35f,1.35f),12);
                if (FoundryExpeditionReview.RenacerR09Selected) BuildViveroWorktable();
                else Image("Sobres de Tesa",ViveroArt+"sobres",new V(-3.3f,4),new V(2.7f,1.3f),6);
            }
            if (room == WorldGraph.Head)
                irrigationValve = Image("Válvula de riego",
                    (paintedHead ? ExpeditionArt+"cabecera-" : ViveroArt)+"valvula",
                    GameSession.IrrigationValve,new V(2.15f,1.65f),8);
            if (!paintedPatio)
            {
                if (paintedBeds && PaintedFloorGuides)
                {
                    FloorGuide("bancales-cauce", new RectInt(109,338,1061,123), -3);
                    irrigationWater.Add(FloorGuide("bancales-ramal", new RectInt(266,226,705,88), -3));
                }
                else
                {
                    if (room != WorldGraph.Grafts && !paintedHead)
                        Watercourse(new[] { new V(-11.7f,0),new V(-10.2f,-1.78f),new V(7.25f,-1.78f),
                            room==WorldGraph.Head?GameSession.IrrigationValve:new V(11.7f,0) }, false);
                    V[] branch = { new V(-8.2f,2.05f),new V(-6.9f,1.6f),new V(5.25f,1.6f),new V(7.2f,2.7f) };
                    if (viveroWorktable) BuildViveroChannelBed(branch);
                    if (!paintedHead) Watercourse(branch, true);
                }
                foreach (float x in new[] {-6.2f,-3.4f,.1f,3.2f,6.6f})
                    irrigationSprouts.Add(Image("Brotes regados",ViveroArt+"brotes",new V(x,1.96f),new V(1.27f,.62f),3));
            }
            foreach (var e in s.Combat.Enemies)
                if (e.Role == EnemyRole.CableWinch)
                {
                    var lane=CombatWorld.CableLane(e);
                    string west = paintedHead ? ExpeditionArt+"cabecera-riel" : ViveroArt+"riel";
                    string east = paintedHead ? ExpeditionArt+"cabecera-riel-este" : ViveroArt+"riel";
                    Image("Riel del anclaje oeste",west,new V(lane.Origin.x,0),new V(.52f,10.9f),4);
                    Image("Riel del anclaje este",east,new V(lane.Origin.x+lane.Length,0),new V(.52f,10.9f),4);
                    cableAnchors.Add((Image("Anclaje oeste",ViveroArt+"anclaje",V.zero,new V(.85f,.85f),8),
                        Image("Anclaje este",ViveroArt+"anclaje",V.zero,new V(.85f,.85f),8),e));
                }
            if (paintedHead)
            {
                paintedIrrigationSupply = Image("Pintura de Cabecera · suministro confirmado", ExpeditionArt+"cabecera-suministro",
                    V.zero,new V(26,14),-18);
                paintedIrrigationWater = Image("Pintura de Cabecera · riego confirmado", ExpeditionArt+"cabecera-restaurado",
                    V.zero,new V(26,14),-18);
            }
            BuildViveroR19(room,s);
            TickDownstreamArt(0);
        }

        void Watercourse(V[] path, bool branch, List<SpriteRenderer> supply = null)
        {
            bool paintedBeds = HasExpeditionPaint(WorldGraph.Beds);
            for (int i=1;i<path.Length;i++)
            {
                if (!paintedBeds)
                {
                    var bed=Image("Cauce de cerámica",null,V.zero,new V(1,1),-4);
                    PlaceSignalLine(bed,path[i-1],path[i],branch?.30f:.44f);
                    bed.color=new Color(.29f,.23f,.20f);
                }
                var water=Image("Agua en la conducción",null,V.zero,new V(1,1),-3);
                PlaceSignalLine(water,path[i-1],path[i],branch?.17f:.25f);
                water.color=paintedBeds ? new Color(.16f,.45f,.48f,.63f) : new Color(.21f,.66f,.66f);
                if (branch) irrigationWater.Add(water);
                supply?.Add(water);
                int ripples=Mathf.CeilToInt(V.Distance(path[i-1],path[i])/2.8f);
                for (int n=0;n<ripples;n++)
                {
                    var glint=Image("Reflejo del caudal",null,V.zero,new V(1,1),-2);
                    var a=V.Lerp(path[i-1],path[i],(n+.28f)/ripples);
                    var b=a+(path[i]-path[i-1]).normalized*.38f;
                    PlaceSignalLine(glint,a,b,.037f);
                    glint.color=paintedBeds ? new Color(.71f,.90f,.86f,.54f) : new Color(.77f,.94f,.85f,.8f);
                    if (branch) irrigationWater.Add(glint);
                    supply?.Add(glint);
                }
            }
        }

        void TickDownstreamArt(float dt)
        {
            var s=host.Session;
            if (!s.Downstream) return;
            if (PatioP1cActive)
                TickPatioP1cArt(s.State.Irrigated);
            else if (WorldGraph.DownstreamSpace(s.State.Temporary.Space))
            {
                floorSurface.sprite=HasExpeditionPaint(WorldGraph.Head) ? Asset(ExpeditionArt+"cabecera") : ViveroFloor(s.State.Temporary.Space);
                Fit(floorSurface,new V(26,14));
                floorSurface.color=Color.white;
            }
            if (!s.Paused) downstreamMessageTime=Mathf.Max(0,downstreamMessageTime-dt);
            if (paintedIrrigationSupply) paintedIrrigationSupply.enabled=s.CanalFlowRestored && !s.State.Irrigated;
            if (paintedIrrigationWater) paintedIrrigationWater.enabled=s.State.Irrigated;
            foreach (var water in irrigationWater) water.enabled=s.State.Irrigated;
            foreach (var water in canalExtension) water.enabled=s.CanalFlowRestored;
            foreach (var plant in irrigationSprouts) plant.enabled=s.State.Irrigated;
            foreach (var rib in viveroDryRibs) rib.enabled = !s.State.Irrigated;
            if (viveroWorktable) viveroWorktable.sprite = ViveroTableSprite(s.State.Irrigated);
            if (irrigationValve)
            {
                string art = paintedIrrigationWater ? ExpeditionArt+"cabecera-" : ViveroArt;
                irrigationValve.sprite=Asset(art+(s.State.Irrigated?"valvula-abierta":"valvula"));
                Fit(irrigationValve,new V(2.15f,1.65f));
            }
            TickViveroR19(s);
            foreach (var (left,right,winch) in cableAnchors)
            {
                var lane=CombatWorld.CableLane(winch);
                bool active=winch.Alive&&(winch.AttackState==1||winch.AttackState==2);
                left.enabled=right.enabled=active;
                if (!active) continue;
                left.transform.position=UnityPhysics.ToUnity(lane.Origin);
                right.transform.position=UnityPhysics.ToUnity(lane.Origin+lane.Direction*lane.Length);
            }
        }

        void DownstreamFact(Fact f)
        {
            if (!host.Session.Downstream || !WorldGraph.DownstreamSpace(f.Space)) return;
            if (f.Kind=="vivero.inspect" || f.Kind=="jun.attention" || f.Kind=="restoration.confirmed" && f.Detail==WorldGraph.Irrigation)
            {
                downstreamMessage=f.Kind=="jun.attention" || f.Kind=="vivero.inspect" ? f.Detail :
                    "Los bancales ya reciben agua. Regresa al Patio de sobres por el umbral sur.";
                if (FoundryExpeditionReview.RenacerR09Selected && f.Kind == "jun.attention" && f.Space == WorldGraph.Grafts)
                    downstreamMessage = "La bandeja conserva la misma marca que las de Jun";
                downstreamMessageTime=6;
            }
        }
    }
}
