using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        sealed class RoomPlan
        {
            public readonly string Name;
            public readonly Vector2 WorldSlot;
            public readonly Color Accent;
            public readonly (string room, Vector2 slot)[] Rooms;
            public readonly Vector2 Min, Max;

            public RoomPlan(int worldX, int worldY, Color accent, params (string room, int x, int y)[] rooms)
                : this(null,worldX,worldY,accent,rooms) { }

            public RoomPlan(string name, int worldX, int worldY, Color accent, params (string room, int x, int y)[] rooms)
            {
                Name = name ?? (WorldGraph.RefugeSpace(rooms[0].room) ? "Red de refugios" : WorldGraph.C08SectorName(WorldGraph.C08Sector(rooms[0].room)));
                Accent = accent;
                WorldSlot = new Vector2(worldX,worldY);
                Rooms = Array.ConvertAll(rooms, r => (r.room, new Vector2(r.x, r.y)));
                Min = Max = Rooms[0].slot;
                foreach (var r in Rooms)
                {
                    Min = Vector2.Min(Min, r.slot);
                    Max = Vector2.Max(Max, r.slot);
                }
            }

            public bool TrySlot(string room, out Vector2 slot)
            {
                foreach (var r in Rooms)
                    if (r.room == room) { slot = r.slot; return true; }
                slot = default;
                return false;
            }
        }

        static readonly RoomPlan[] RoomPlans =
        {
            new RoomPlan(0,1, new Color(.79f,.56f,.37f), (StableIds.Bank,0,1), (StableIds.Encounter,1,1),
                (StableIds.Beyond,2,1), (WorldGraph.Regulator,3,1), (WorldGraph.Passage,1,0)),
            new RoomPlan(0,0, new Color(.88f,.49f,.32f), (WorldGraph.FoundryEntry,0,0), (WorldGraph.FoundryStore,1,0),
                (WorldGraph.FoundryPressure,2,0), (WorldGraph.FoundryOvens,3,0),
                (WorldGraph.FoundryRegulation,4,0), (WorldGraph.FoundryMain,5,0)),
            new RoomPlan(1,1, new Color(.41f,.70f,.78f), (WorldGraph.Canal,0,0)),
            new RoomPlan(2,1, new Color(.66f,.76f,.44f), (WorldGraph.Delivery,0,1), (WorldGraph.Beds,1,1),
                (WorldGraph.Head,2,1), (WorldGraph.Grafts,1,0)),
            new RoomPlan(2,0, new Color(.80f,.73f,.54f), (WorldGraph.EchoTurns,0,0),
                (WorldGraph.EchoWorkshop,1,0), (WorldGraph.EchoDepot,2,0)),
            new RoomPlan(3,1, new Color(.76f,.57f,.64f), (WorldGraph.FirstDeliveryHall,0,2),
                (WorldGraph.FirstDeliveryAntechamber,1,2), (WorldGraph.DistributionRoom,1,1),
                (WorldGraph.DispatchWalk,1,0), (WorldGraph.DispatchDock,2,1),
                (WorldGraph.ReturnWorkshop,3,1), (WorldGraph.ReturnSluice,4,1)),
        };

        static readonly Color PlanLine = new Color(.34f,.51f,.55f);
        static readonly Color PlanClosed = new Color(.92f,.55f,.45f);
        static readonly Color PlanPermit = new Color(.59f,.70f,.73f);
        static readonly Color PlanQuiet = new Color(.65f,.73f,.71f);
        static readonly Color ChartGround = new Color(.058f,.095f,.099f);
        static readonly Color ChartInk = new Color(.68f,.76f,.74f);
        static readonly Color ChartGold = new Color(1f,.77f,.43f);
        static readonly Color ChartMint = new Color(.63f,.89f,.85f);

        RoomPlan focusedZone;
        bool observedLavaderoEntry, observedGallery;
        Vector2 worldOffset, worldPress, worldCell, worldMiddle;
        int worldZoom;
        bool worldDragging, worldDragged;
        bool planWorld;
        Connection planDoor;
        Connection hoveredDoor;
        Connection resolvedHoverDoor;
        GUIStyle planNodeText, planCurrentText, planHeading, planDetail, planBadgeText, planBadgeState, planMiniObjective,
            planRight, planZoneName, planEyebrow;

        static readonly RoomPlan ArrivalPlan = new RoomPlan(0,1,new Color(.79f,.56f,.37f),
            (StableIds.Bank,0,1),(StableIds.Encounter,1,1),(StableIds.Beyond,2,1),(WorldGraph.Regulator,3,1),
            (WorldGraph.Passage,1,0),(WorldGraph.ArrivalPassage,-3,1),(WorldGraph.ArrivalGallery,-2,1),
            (WorldGraph.ArrivalWater,-1,1));
        static readonly RoomPlan[] PlansWithArrival = Array.ConvertAll(RoomPlans,plan => plan==RoomPlans[0]?ArrivalPlan:plan);
        static readonly RoomPlan RescuePlan = new RoomPlan(0,1,new Color(.79f,.56f,.37f),
            (StableIds.Bank,0,1),(StableIds.Encounter,1,1),(StableIds.Beyond,2,1),(WorldGraph.Regulator,3,1),
            (WorldGraph.Passage,1,0),(WorldGraph.ArrivalPassage,-4,1),(WorldGraph.ArrivalGallery,-3,1),
            (WorldGraph.ArrivalWater,-2,1),(WorldGraph.RescueRefuge,-1,1),(WorldGraph.RescueDungeon,-1,2));
        static readonly RoomPlan[] PlansWithRescue = Array.ConvertAll(RoomPlans,plan => plan==RoomPlans[0]?RescuePlan:plan);
        static readonly RoomPlan ExpandedRescuePlan = new RoomPlan(0,1,new Color(.79f,.56f,.37f),
            (StableIds.Bank,0,1),(StableIds.Encounter,1,1),(StableIds.Beyond,2,1),(WorldGraph.Regulator,3,1),
            (WorldGraph.Passage,1,0),(WorldGraph.ArrivalPassage,-4,1),(WorldGraph.ArrivalGallery,-3,1),
            (WorldGraph.ArrivalWater,-2,1),(WorldGraph.RescueRefuge,-1,1),(WorldGraph.RescueDungeon,-1,2),
            (WorldGraph.RescueCrossing,-2,2),(WorldGraph.RescueCell,-3,2));
        static readonly RoomPlan GalleryEntryPlan = new RoomPlan(0,1,new Color(.79f,.56f,.37f),
            (StableIds.Bank,0,1),(StableIds.Encounter,1,1),(StableIds.Beyond,2,1),(WorldGraph.Regulator,3,1),
            (WorldGraph.Passage,1,0),(WorldGraph.ArrivalGallery,-3,1),
            (WorldGraph.ArrivalWater,-2,1),(WorldGraph.RescueRefuge,-1,1),(WorldGraph.RescueDungeon,-1,2),
            (WorldGraph.RescueCrossing,-2,2),(WorldGraph.RescueCell,-3,2));
        static readonly RoomPlan[] PlansExpandedRescue=Array.ConvertAll(RoomPlans,p=>p==RoomPlans[0]?ExpandedRescuePlan:p);
        static readonly RoomPlan WindPlan=new RoomPlan(4,1,new Color(.57f,.80f,.83f),
            (WorldGraph.WindEscarpment,0,1),(WorldGraph.WindCourt,1,1),(WorldGraph.WindLookout,1,0),
            (WorldGraph.WindPortal,2,1),(WorldGraph.WindGallery,3,1),(WorldGraph.WindSails,4,1),
            (WorldGraph.WindCounterweight,4,2));
        static readonly RoomPlan[] PlansWithWind=System.Linq.Enumerable.ToArray(
            System.Linq.Enumerable.Append(PlansExpandedRescue,WindPlan));
        static readonly RoomPlan CisternPlan=new RoomPlan(5,2,new Color(.53f,.79f,.66f),
            (WorldGraph.CisternTrail,0,1),(WorldGraph.CisternRefuge,1,1),(WorldGraph.CisternDrying,1,0),
            (WorldGraph.CisternArch,2,1),(WorldGraph.CisternVessels,3,1),(WorldGraph.CisternWell,4,1),
            (WorldGraph.CisternSpillway,5,1),(WorldGraph.CisternGallery,4,2));
        static readonly RoomPlan[] PlansWithCisterns=System.Linq.Enumerable.ToArray(
            System.Linq.Enumerable.Append(PlansWithWind,CisternPlan));
        static RoomPlan PlanFor(string room) => Array.Find(RoomPlans, plan => plan.TrySlot(room, out _));
        static readonly RoomPlan PathsPlan=new RoomPlan("Los caminos de Trama",6,3,new Color(.78f,.68f,.40f),
            (WorldGraph.PathsJunction,0,1),(WorldGraph.PathsMarks,1,0),(WorldGraph.PathsEntry,2,0),
            (WorldGraph.PathsRun,3,0),(WorldGraph.PathsBoss,4,0),(WorldGraph.PathsOverlook,5,0),
            (WorldGraph.PathsOrchard,1,2),(WorldGraph.PathsGlass,1,1),(WorldGraph.PathsSeedroom,2,2),
            (WorldGraph.PathsTerrace,3,2));
        static readonly RoomPlan[] PlansWithPaths=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Append(PlansWithCisterns,PathsPlan));

        static readonly RoomPlan VigiliaPlan=new RoomPlan("Los Dinteles de Vigilia",8,3,new Color(.69f,.83f,.73f),
            (WorldGraph.VigiliaEaves,0,0),(WorldGraph.VigiliaAsh,0,2),(WorldGraph.VigiliaAtrium,1,1),
            (WorldGraph.VigiliaBench,2,1),(WorldGraph.VigiliaPlatform,3,1),(WorldGraph.VigiliaMarkers,4,1),
            (WorldGraph.VigiliaRest,5,1),(WorldGraph.VigiliaSide,5,0),(WorldGraph.VigiliaBoss,6,1),
            (WorldGraph.VigiliaExit,7,1));
        static readonly RoomPlan[] PlansWithVigilia=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Append(PlansWithPaths,VigiliaPlan));

        static readonly RoomPlan AtrioPlan=new RoomPlan("Atrio de las Dos Torres",8,4,new Color(.87f,.76f,.56f),
            (WorldGraph.AtrioBridge,0,0),(WorldGraph.AtrioWalk,0,2),(WorldGraph.AtrioSquare,2,1),
            (WorldGraph.AtrioPorch,2,0),(WorldGraph.AtrioTable,3,0),(WorldGraph.AtrioTower,3,1),
            (WorldGraph.AtrioGuides,4,1),(WorldGraph.AtrioPit,5,1),(WorldGraph.AtrioBoss,6,1),
            (WorldGraph.AtrioUpper,7,0),(WorldGraph.AtrioWells,3,2),(WorldGraph.AtrioSeals,4,2));
        static readonly RoomPlan[] PlansWithAtrio=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Append(PlansWithVigilia,AtrioPlan));

        static readonly RoomPlan RefugePlan = new RoomPlan(7,5,new Color(.75f,.87f,.62f),
            (WorldGraph.RefugeSewing,0,0),(WorldGraph.RefugeLaundry,1,0),
            (WorldGraph.RefugeShade,0,1),(WorldGraph.RefugeGarden,1,1),
            (WorldGraph.RefugeKeys,0,2),(WorldGraph.RefugeSluice,1,2),
            (WorldGraph.RefugeSignal,0,3),(WorldGraph.RefugeBridge,1,3));
        static readonly RoomPlan[] PlansWithRefuges = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Append(PlansWithAtrio,RefugePlan));

        static readonly System.Collections.Generic.Dictionary<RoomPlan[],RoomPlan[]> GalleryPlans = new();
        static RoomPlan[] AtlasPlans(GameSession session)
        {
            var plans=EditionPlans(session);
            if(!session.State.StartsInGallery)return plans;
            if(!GalleryPlans.TryGetValue(plans,out var filtered))
            {
                filtered=Array.ConvertAll(plans,p=>p==ExpandedRescuePlan?GalleryEntryPlan:p);
                GalleryPlans.Add(plans,filtered);
            }
            return filtered;
        }
        static RoomPlan[] EditionPlans(GameSession session) => session.RefugeEdition?PlansWithRefuges:session.AtrioEdition?PlansWithAtrio:session.VigiliaEdition?PlansWithVigilia:session.PathsEdition?PlansWithPaths:session.CisternEdition?PlansWithCisterns:session.WindEdition?PlansWithWind:session.ExpandedRescue ? PlansExpandedRescue : session.RescueActive ? PlansWithRescue :
            session.ArrivalActive ? PlansWithArrival : RoomPlans;
        static RoomPlan AtlasPlanFor(GameSession session,string room) => Array.Find(AtlasPlans(session),plan=>plan.TrySlot(room,out _));

        void PlanStyles()
        {
            if (planNodeText != null) return;
            planNodeText = new GUIStyle(small) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            planCurrentText = new GUIStyle(planNodeText) { fontSize = 17, fontStyle = FontStyle.Bold };
            planHeading = new GUIStyle(title) { fontSize = 41, fontStyle = FontStyle.Normal };
            planHeading.font = Resources.Load<Font>("NoSpark/Renacimiento/MenuAtardecer/DejaVuSerif");
            planEyebrow = new GUIStyle(small) { fontSize = 13, fontStyle = FontStyle.Bold };
            planEyebrow.normal.textColor = ChartInk;
            planDetail = new GUIStyle(small) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            planBadgeText = new GUIStyle(small) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            planBadgeState = new GUIStyle(planBadgeText) { fontSize = 13 };
            planRight = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            planRight.normal.textColor = ChartInk;
            planZoneName = new GUIStyle(planNodeText) { alignment = TextAnchor.MiddleCenter, fontSize = 17, wordWrap = false };
            planMiniObjective = new GUIStyle(small) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            planMiniObjective.normal.textColor = Warm;
        }

        static string PlanName(string room)
        {
            switch (room)
            {
                case WorldGraph.ArrivalPassage:
                case WorldGraph.ArrivalGallery:
                case WorldGraph.ArrivalWater:
                case WorldGraph.RescueRefuge:
                case WorldGraph.RescueDungeon:
                case WorldGraph.RescueCrossing:
                case WorldGraph.RescueCell: return WorldGraph.Label(room);
                case StableIds.Bank: return "Patio del Nudo";
                case StableIds.Encounter: return "Entrada del Lavadero";
                case StableIds.Beyond: return "Galería";
                case WorldGraph.Delivery: return "Patio de sobres";
                case WorldGraph.Grafts: return "Taller de injertos";
                case WorldGraph.Beds: return "Bancales";
                case WorldGraph.Head: return "Cabecera";
                case WorldGraph.Passage: return "Paso de servicio";
                case WorldGraph.Canal: return "Canal";
                case WorldGraph.EchoTurns: return "Sala de turnos";
                case WorldGraph.EchoWorkshop: return "Taller de Sira";
                case WorldGraph.EchoDepot: return "Cámara de lectura";
                case WorldGraph.FirstDeliveryHall: return "Galería del reparto";
                case WorldGraph.FirstDeliveryAntechamber: return "Antesala del Telar";
                case WorldGraph.DistributionRoom: return "Mesa de distribución";
                case WorldGraph.ReturnWorkshop: return "Taller de la compuerta";
                case WorldGraph.ReturnSluice: return "Compuerta de retorno";
                case WorldGraph.FoundryMain: return "Campana";
                case WorldGraph.FoundryStore: return "Almacén";
                case WorldGraph.FoundryPressure: return "Presión";
                case WorldGraph.FoundryOvens: return "Hornos";
                case WorldGraph.FoundryRegulation: return "Regulación";
                case WorldGraph.RefugeSewing: return "Costurero";
                case WorldGraph.RefugeLaundry: return "Tendedero";
                case WorldGraph.RefugeShade: return "Umbráculo";
                case WorldGraph.RefugeGarden: return "Huerto";
                case WorldGraph.RefugeKeys: return "Llaves";
                case WorldGraph.RefugeSluice: return "Esclusa";
                case WorldGraph.RefugeSignal: return "Caseta";
                case WorldGraph.RefugeBridge: return "Pasarela";
                case WorldGraph.AtrioBridge: return "Arribo";
                case WorldGraph.AtrioWalk: return "Paseo";
                case WorldGraph.AtrioSquare: return "Plaza";
                case WorldGraph.AtrioPorch: return "Alojamientos";
                case WorldGraph.AtrioTable: return "Mesa";
                case WorldGraph.AtrioTower: return "Torre Baja";
                case WorldGraph.AtrioGuides: return "Guías";
                case WorldGraph.AtrioPit: return "Izado";
                case WorldGraph.AtrioBoss: return "Alzador";
                case WorldGraph.AtrioUpper: return "Paso Alto";
                case WorldGraph.AtrioWells: return "Pozos";
                case WorldGraph.AtrioSeals: return "Sellos";
                case WorldGraph.VigiliaEaves: return "Alar";
                case WorldGraph.VigiliaAsh: return "Ceniza";
                case WorldGraph.VigiliaAtrium: return "Dos puertas";
                case WorldGraph.VigiliaBench: return "Espejos";
                case WorldGraph.VigiliaPlatform: return "Carga";
                case WorldGraph.VigiliaMarkers: return "Marcadores";
                case WorldGraph.VigiliaRest: return "Llaves";
                case WorldGraph.VigiliaSide: return "Turnos";
                case WorldGraph.VigiliaBoss: return "Bisagra";
                case WorldGraph.VigiliaExit: return "Deriva";
                case WorldGraph.PathsJunction: return "Cruce";
                case WorldGraph.PathsMarks: return "Mojonera";
                case WorldGraph.PathsEntry: return "Cal";
                case WorldGraph.PathsRun: return "Cortes";
                case WorldGraph.PathsBoss: return "Deslinde";
                case WorldGraph.PathsOverlook: return "Cornisa";
                case WorldGraph.PathsOrchard: return "Huertos";
                case WorldGraph.PathsGlass: return "Lucernas";
                case WorldGraph.PathsSeedroom: return "Semillero";
                case WorldGraph.PathsTerrace: return "Plantones";
                case WorldGraph.CisternTrail: return "Acequia";
                case WorldGraph.CisternRefuge: return "Cálices";
                case WorldGraph.CisternDrying: return "Secadero";
                case WorldGraph.CisternArch: return "Aforos";
                case WorldGraph.CisternVessels: return "Vasos";
                case WorldGraph.CisternWell: return "Pozo";
                case WorldGraph.CisternSpillway: return "Rebosadero";
                case WorldGraph.CisternGallery: return "Retorno";
                case WorldGraph.WindEscarpment: return "Escarpa";
                case WorldGraph.WindCourt: return "Veletas";
                case WorldGraph.WindLookout: return "Mirador";
                case WorldGraph.WindPortal: return "Portal";
                case WorldGraph.WindGallery: return "Ojetes";
                case WorldGraph.WindSails: return "Velas";
                case WorldGraph.WindCounterweight: return "Contrapeso";
                default:
                    string name = WorldGraph.Label(room);
                    int district = name.LastIndexOf('·');
                    return district < 0 ? name : name.Substring(district+1).Trim();
            }
        }

        static string ChartName(string room) => room == WorldGraph.Regulator ? "Ventilación" : PlanName(room);

        static Vector2 PlanNormal(Connection edge)
        {
            V inward = WorldGraph.DoorInward(edge);
            return new Vector2(-inward.x,inward.y);
        }

        static string PlanDirection(Connection edge)
        {
            string patioDirection = GameSession.PatioDoorDirection(edge);
            if (patioDirection != null) return patioDirection;
            Vector2 normal = PlanNormal(edge);
            return normal.y < 0 ? "Norte" : normal.y > 0 ? "Sur" : normal.x < 0 ? "Oeste" : "Este";
        }

        internal static string RoomPlanDoorLabel(Connection edge) =>
            PlanDirection(edge) + " → " + (edge.Id == WorldGraph.ArchiveEntry ? WorldGraph.ArchiveName : ChartName(edge.To));

        internal static Connection RoomPlanObjective(GameSession s) => ExplorationMapView.UsefulExit(s);

        static bool PlanUsefulExit(GameSession s, Connection edge, Connection next) =>
            edge == next || ExplorationMapView.DispatchChoices(s) &&
            (edge.Id == WorldGraph.DispatchDirect || edge.Id == WorldGraph.DispatchDetour) && NavigationDoorOpen(s,edge);

        static bool PlanVisited(GameSession s, string room) =>
            room == s.State.Temporary.Space || ExplorationMapView.Visited(s,room);

        static bool PlanKnown(GameSession s, string room) =>
            PlanVisited(s,room) || ExplorationMapView.Known(s,room);

        static Vector2 DisplayPlanSlot(string room, Vector2 slot) =>
            room == WorldGraph.Passage ? new Vector2(.247f,0) : slot;

        static Vector2 VisiblePlanCenter(GameSession s, RoomPlan plan)
        {
            Vector2 min = new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            Vector2 max = -min;
            foreach (var node in plan.Rooms)
            {
                if (!PlanKnown(s,node.room)) continue;
                Vector2 slot = DisplayPlanSlot(node.room,node.slot);
                min = Vector2.Min(min,slot);
                max = Vector2.Max(max,slot);
            }
            return (min+max)*.5f;
        }

        static bool PlanDoorVisible(GameSession s, Connection edge) =>
            PlanVisited(s,edge.From) && !ExplorationMapView.Hidden(edge,s);

        static Rect DisplayPlanRect(Vector2 origin, Vector2 cell, string room, Vector2 slot, bool mini)
        {
            Vector2 size = new Vector2(cell.x*(mini ? .78f : .76f),cell.y*(mini ? .69f : .68f));
            return new Rect(origin+Vector2.Scale(DisplayPlanSlot(room,slot),cell)-size*.5f,size);
        }

        static Vector2 PlanPoint(Rect rect, string room, V position)
        {
            var footprint = WorldGraph.ArchiveFootprint(room) ?? WorldGraph.WindFootprint(room) ?? WorldGraph.CisternFootprint(room) ?? WorldGraph.PathsFootprint(room) ?? WorldGraph.VigiliaFootprint(room) ?? WorldGraph.AtrioFootprint(room) ?? WorldGraph.RefugeFootprint(room);
            if (footprint != null) return FootprintPlanPoint(rect,footprint,position);
            V floor = RoomFootprints.Floor(WorldGraph.FoundryLayout(room) != null);
            var point = ExpeditionPlanPoint(rect,position,floor.x*.5f,floor.y*.5f);
            return new Vector2(Mathf.Clamp(point.x,rect.xMin+4,rect.xMax-4),
                Mathf.Clamp(point.y,rect.yMin+4,rect.yMax-4));
        }

        static Vector2 PlanThreshold(Rect rect, Connection edge, Vector2 normal)
        {
            var footprint = (edge.Id.StartsWith("rescate-ampliado.",StringComparison.Ordinal) ? WorldGraph.ExpandedRescueFootprint(edge.From) :
                edge.Id.StartsWith("rescate.",StringComparison.Ordinal) ? WorldGraph.RescueFootprint(edge.From) : null)
                ?? WorldGraph.ArchiveFootprint(edge.From) ?? WorldGraph.WindFootprint(edge.From) ?? WorldGraph.CisternFootprint(edge.From) ?? WorldGraph.PathsFootprint(edge.From) ?? WorldGraph.VigiliaFootprint(edge.From) ?? WorldGraph.AtrioFootprint(edge.From) ?? WorldGraph.RefugeFootprint(edge.From);
            if (footprint != null) return FootprintPlanPoint(rect,footprint,edge.Threshold);
            Vector2 point = PlanPoint(rect,edge.From,edge.Door);
            return normal.y != 0 ? new Vector2(point.x,normal.y < 0 ? rect.yMin : rect.yMax)
                : new Vector2(normal.x < 0 ? rect.xMin : rect.xMax,point.y);
        }

        static Vector2 FootprintPlanPoint(Rect rect, RoomFootprint footprint, V position)
        {
            V half = RoomFootprints.Size(footprint.Bounds)*.5f;
            return ExpeditionPlanPoint(rect,position-RoomFootprints.Center(footprint.Bounds),half.x,half.y);
        }

        static Rect FootprintPlanBox(Rect rect, RoomFootprint footprint, Box box)
        {
            Vector2 top = FootprintPlanPoint(rect,footprint,new V(box.xMin,box.yMax));
            Vector2 bottom = FootprintPlanPoint(rect,footprint,new V(box.xMax,box.yMin));
            return Rect.MinMaxRect(top.x,top.y,bottom.x,bottom.y);
        }

        static void DrawPlanFootprint(Rect rect, RoomFootprint footprint, Color fill, Color outline, float weight)
        {
            foreach (var tile in footprint.Floors)
                ExpeditionMapFill(FootprintPlanBox(rect,footprint,tile),fill);
            foreach (var edge in footprint.Perimeter)
                PlanStroke(FootprintPlanPoint(rect,footprint,edge.Start),
                    FootprintPlanPoint(rect,footprint,edge.End),outline,weight);
        }

        static bool PlanStraight(Connection edge, Connection reverse, Vector2 a, Vector2 b) =>
            WorldGraph.TransitionKind(edge) == "puerta" && WorldGraph.TransitionKind(reverse) == "puerta" &&
            b-a == PlanNormal(edge) && PlanNormal(reverse) == -PlanNormal(edge);

        static Color PlanPassageTint(ExplorationMapView.PassageState state)
        {
            switch (state)
            {
                case ExplorationMapView.PassageState.LocalOpen: return ChartMint;
                case ExplorationMapView.PassageState.Permitted: return PlanPermit;
                default: return PlanClosed;
            }
        }

        static string PlanPassageType(Connection edge, bool straight)
        {
            if (PlanIrrigationShortcut(edge)) return "Atajo";
            if (edge.RequiredRoute == WorldGraph.GraftPass) return "Escalera";
            string kind = WorldGraph.TransitionKind(edge);
            return kind == "puerta" ? straight ? "Puerta" : "Paso" : char.ToUpperInvariant(kind[0])+kind.Substring(1);
        }

        static string PlanPassageReading(GameSession s, Connection edge)
        {
            switch (ExplorationMapView.Passage(s,edge))
            {
                case ExplorationMapView.PassageState.Conditioned: return "Cerrado · "+ExplorationMapView.Requirement(edge);
                case ExplorationMapView.PassageState.CombatBlocked:
                case ExplorationMapView.PassageState.TemporarilyBlocked:
                    return "Permiso confirmado · "+ExpeditionDoorBlock(s,edge);
                case ExplorationMapView.PassageState.Permitted: return "Permiso confirmado · comprueba al llegar";
                default: return PassageAvailableReading(s.ArchiveDoorPrompt(edge));
            }
        }

        static void PlanStroke(Vector2 a, Vector2 b, Color color, float thickness)
        {
            Vector2 delta = b-a;
            if (Mathf.Abs(delta.y)<.01f)
            {
                ExpeditionMapFill(new Rect(Mathf.Min(a.x,b.x),a.y-thickness*.5f,Mathf.Abs(delta.x),thickness),color);
                return;
            }
            if (Mathf.Abs(delta.x)<.01f)
            {
                ExpeditionMapFill(new Rect(a.x-thickness*.5f,Mathf.Min(a.y,b.y),thickness,Mathf.Abs(delta.y)),color);
                return;
            }
            int steps = Mathf.Max(1,Mathf.CeilToInt(delta.magnitude));
            for (int i=0;i<=steps;i++)
            {
                var point = Vector2.Lerp(a,b,(float)i/steps);
                ExpeditionMapFill(new Rect(point.x-thickness*.5f,point.y-thickness*.5f,thickness,thickness),color);
            }
        }

        static void PlanDiamond(Vector2 p, float size, float weight, Color tint)
        {
            var x = Vector2.right*size;
            var y = Vector2.up*size;
            PlanStroke(p-x,p+y,tint,weight);
            PlanStroke(p+y,p+x,tint,weight);
            PlanStroke(p+x,p-y,tint,weight);
            PlanStroke(p-y,p-x,tint,weight);
        }

        static void PlanArrow(Vector2 point, Vector2 direction, float size, Color tint, float weight)
        {
            Vector2 tail = point-direction*size;
            Vector2 side = new Vector2(-direction.y,direction.x)*size*.72f;
            PlanStroke(tail+side,point,tint,weight);
            PlanStroke(tail-side,point,tint,weight);
        }

        static void PaintPlanDoor(Vector2 point, Vector2 normal, string type,
            ExplorationMapView.PassageState state, bool next, bool focus, bool mini)
        {
            Color tint = next ? ChartGold : PlanPassageTint(state);
            float unit = mini ? 3.6f : 6;
            var tangent = new Vector2(-normal.y,normal.x);
            Vector2 mark = point+normal*unit;
            if (next || focus)
                ExpeditionMapFill(new Rect(point.x-unit*1.2f,point.y-unit*1.2f,unit*2.4f,unit*2.4f),
                    next ? new Color(.38f,.25f,.12f) : new Color(.21f,.34f,.36f));
            PlanStroke(point-tangent*unit*.71f,point+tangent*unit*.71f,tint,next?3:2);
            switch (state)
            {
                case ExplorationMapView.PassageState.Conditioned:
                    PlanStroke(mark+(normal+tangent)*unit*.54f,mark-(normal+tangent)*unit*.54f,tint,1.6f);
                    PlanStroke(mark+(normal-tangent)*unit*.54f,mark-(normal-tangent)*unit*.54f,tint,1.6f);
                    return;
                case ExplorationMapView.PassageState.CombatBlocked:
                case ExplorationMapView.PassageState.TemporarilyBlocked:
                    PlanStroke(mark-tangent*unit*.70f,mark+tangent*unit*.70f,tint,2);
                    return;
            }
            if (type == "Atajo") PlanDiamond(mark,unit*.60f,1.4f,tint);
            else if (type == "Escalera")
            {
                PlanStroke(mark-tangent*unit*.62f,mark+tangent*unit*.62f,tint,1);
                Vector2 end = mark+normal*unit*.55f;
                PlanStroke(end-tangent*unit*.52f,end+tangent*unit*.52f,tint,1);
            }
            else if (next || type != "Puerta" || state == ExplorationMapView.PassageState.LocalOpen)
                PlanArrow(mark+normal*unit*.50f,normal,unit,tint,state == ExplorationMapView.PassageState.LocalOpen ? 2.2f : 1.3f);
        }

        static Connection PlanReverse(GameSession s, Connection edge) =>
            Array.Find(s.Connections, e => e.From == edge.To && e.To == edge.From);

        static bool PlanLink(GameSession s, RoomPlan plan, Connection edge, Vector2 slot, out Vector2 targetSlot)
        {
            targetSlot = default;
            var reverse = PlanReverse(s,edge);
            return reverse != null && !ExplorationMapView.Hidden(reverse,s) &&
                plan.TrySlot(edge.To,out targetSlot) && PlanKnown(s,edge.To) && PlanStraight(edge,reverse,slot,targetSlot);
        }

        static bool PlanIrrigationShortcut(Connection edge) =>
            edge.Id == "vivero.retorno" || edge.Id == "vivero.retorno.vuelta";

        void DrawPlanMiga(Vector2 point, bool mini)
        {
            var sprite = cat[2,0];
            float size = mini ? 15 : 26;
            var box = new Rect(point.x-size*.5f,point.y-size*.76f,size,size);
            ExpeditionMapFill(new Rect(point.x-size*.34f,point.y-size*.34f,size*.68f,size*.68f),ChartGround);
            if (sprite)
            {
                Rect pixels = sprite.rect;
                var uv = new Rect(pixels.x/sprite.texture.width,pixels.y/sprite.texture.height,
                    pixels.width/sprite.texture.width,pixels.height/sprite.texture.height);
                GUI.DrawTextureWithTexCoords(box,sprite.texture,uv);
            }
            else PlanDiamond(point,size*.34f,2,ChartMint);
            PlanStroke(point+new Vector2(-size*.21f,size*.27f),point+new Vector2(size*.21f,size*.27f),ChartMint,mini ? 2 : 3);
        }

        static void DrawPlanAction(Rect rect, string room, (V position, string label, bool active) action, bool mini)
        {
            if (action.label == null) return;
            Vector2 point = PlanPoint(rect,room,action.position);
            float size = mini ? 4 : 7;
            if (room == WorldGraph.Delivery)
            {
                Vector2 table = PlanPoint(rect,room,ArchiveReturnTablePosition);
                float tableSize = mini ? 3 : 4;
                ExpeditionMapFill(new Rect(table.x-tableSize,table.y-tableSize*.5f,tableSize*2,tableSize),
                    new Color(.68f,.55f,.39f));
            }
            if (action.active) PlanDiamond(point,size,mini ? 1.8f : 2.5f,ChartGold);
            else ExpeditionMapFrame(new Rect(point.x-size*.5f,point.y-size*.5f,size,size),PlanQuiet,1.5f);
        }

        void DrawPlanServiceLink(GameSession s, RoomPlan plan, Vector2 origin, Vector2 cell)
        {
            if (!plan.TrySlot(StableIds.Bank,out var patio) || !plan.TrySlot(WorldGraph.Passage,out var passage) ||
                !PlanKnown(s,StableIds.Bank) || !PlanKnown(s,WorldGraph.Passage)) return;
            var edge = Array.Find(s.Connections,e => e.From == StableIds.Bank && e.To == WorldGraph.Passage);
            if (edge == null || ExplorationMapView.Hidden(edge,s)) return;
            var reverse = PlanReverse(s,edge);
            if (reverse == null || ExplorationMapView.Hidden(reverse,s)) return;
            Rect patioRoom = DisplayPlanRect(origin,cell,edge.From,patio,false);
            Rect passageRoom = DisplayPlanRect(origin,cell,edge.To,passage,false);
            Vector2 a = PlanThreshold(patioRoom,edge,PlanNormal(edge));
            Vector2 b = PlanThreshold(passageRoom,reverse,PlanNormal(reverse));
            Color tint = PlanLine;
            if ((b.y-a.y)*PlanNormal(edge).y <= 0 || PlanNormal(edge) != -PlanNormal(reverse)) return;
            var mid = new Vector2((a.x+b.x)*.5f,(a.y+b.y)*.5f);
            PlanStroke(a,mid,new Color(.15f,.24f,.25f),12);
            PlanStroke(mid,b,new Color(.15f,.24f,.25f),12);
            PlanStroke(a,mid,tint,3);
            PlanStroke(mid,b,tint,3);
        }

        void DrawRoomPlanGeometry(GameSession s, RoomPlan plan, Rect viewport, Vector2 cell, bool mini,
            Connection objective, string destination, (V position, string label, bool active) action)
        {
            string current = s.State.Temporary.Space;
            plan.TrySlot(current,out Vector2 migaSlot);
            Vector2 middle = mini ? DisplayPlanSlot(current,migaSlot) : VisiblePlanCenter(s,plan);
            Vector2 origin = viewport.size*.5f-Vector2.Scale(middle,cell);
            GUI.BeginGroup(viewport);
            Vector2 cursor = Event.current.mousePosition;
            float nearestDoor = 15*15;
            if (!mini) DrawPlanServiceLink(s,plan,origin,cell);
            foreach (var edge in s.Connections)
            {
                if (!PlanDoorVisible(s,edge) || !plan.TrySlot(edge.From,out var slot) ||
                    !PlanLink(s,plan,edge,slot,out var other)) continue;
                if (PlanVisited(s,edge.To) && StringComparer.Ordinal.Compare(edge.From,edge.To)>0) continue;
                var reverse = PlanReverse(s,edge);
                Vector2 normal = PlanNormal(edge);
                Rect from = DisplayPlanRect(origin,cell,edge.From,slot,mini);
                Rect to = DisplayPlanRect(origin,cell,edge.To,other,mini);
                Vector2 a = PlanThreshold(from,edge,normal);
                Vector2 b = PlanThreshold(to,reverse,-normal);
                PlanStroke(a,b,PlanLine,mini ? 1 : 2);
            }
            foreach (var node in plan.Rooms)
            {
                if (!PlanKnown(s,node.room)) continue;
                Rect room = DisplayPlanRect(origin,cell,node.room,node.slot,mini);
                bool here = node.room == current, visited = PlanVisited(s,node.room);
                bool goal = !here && node.room == destination;
                Color border = here ? ChartMint : goal ? ChartGold : visited ? plan.Accent : PlanLine;
                Color fill = here ? new Color(.10f,.20f,.21f) : visited ? Color.Lerp(ChartGround,plan.Accent,.12f) : ChartGround;
                var footprint = WorldGraph.ArchiveFootprint(node.room) ?? WorldGraph.WindFootprint(node.room) ?? WorldGraph.CisternFootprint(node.room) ?? WorldGraph.PathsFootprint(node.room) ?? WorldGraph.VigiliaFootprint(node.room) ?? WorldGraph.AtrioFootprint(node.room) ?? WorldGraph.RefugeFootprint(node.room);
                if (footprint != null)
                    DrawPlanFootprint(room,footprint,fill,border,here || goal ? 2 : 1);
                else
                {
                    ExpeditionMapFill(room,fill);
                    ExpeditionMapFrame(room,border,here || goal ? 2 : 1);
                    if (!mini && visited)
                        ExpeditionMapFrame(new Rect(room.x+4,room.y+4,room.width-8,room.height-8),
                            new Color(border.r,border.g,border.b,.23f),1);
                }
                if (goal) PlanDiamond(new Vector2(room.x+9,room.y+10),mini ? 2.5f : 4,1.4f,ChartGold);
                if (here)
                {
                    DrawPlanAction(room,current,action,mini);
                    DrawPlanMiga(PlanPoint(room,current,s.Combat.Player.Position),mini);
                }
                else if (!mini)
                {
                    var name = goal ? planCurrentText : planNodeText;
                    name.normal.textColor = goal ? ChartGold : visited ? text.normal.textColor : ChartInk;
                    var nameArea = new Rect(room.x+9,room.center.y-23,room.width-18,46);
                    GUI.Label(nameArea,ChartName(node.room),name);
                }
            }
            foreach (var edge in s.Connections)
            {
                if (!PlanDoorVisible(s,edge) || !plan.TrySlot(edge.From,out var slot)) continue;
                var normal = PlanNormal(edge);
                var point = PlanThreshold(DisplayPlanRect(origin,cell,edge.From,slot,mini),edge,normal);
                if (!mini && new Rect(Vector2.zero,viewport.size).Contains(cursor))
                {
                    float distance = (cursor-point-normal*3).sqrMagnitude;
                    if (distance < nearestDoor)
                    {
                        nearestDoor = distance;
                        hoveredDoor = edge;
                    }
                }
                string type = PlanPassageType(edge,PlanLink(s,plan,edge,slot,out _));
                bool next = PlanUsefulExit(s,edge,objective);
                bool focus = !mini && (edge==planDoor || edge==resolvedHoverDoor);
                PaintPlanDoor(point,normal,type,ExplorationMapView.Passage(s,edge),next,focus,mini);
            }
            if (!mini)
            {
                resolvedHoverDoor = hoveredDoor;
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                    new Rect(Vector2.zero,viewport.size).Contains(cursor))
                {
                    planDoor = hoveredDoor;
                    if (hoveredDoor != null) Event.current.Use();
                }
            }
            GUI.EndGroup();
        }

        void ObserveAtlasArrival(string room)
        {
            observedLavaderoEntry |= room == StableIds.Encounter;
            observedGallery |= room == StableIds.Beyond;
        }

        bool AtlasVisited(GameSession s, string room) =>
            ExplorationMapView.C08Visited(s,room) || room == StableIds.Encounter && observedLavaderoEntry ||
            room == StableIds.Beyond && observedGallery;

        bool AtlasPassageKnown(GameSession s, Connection edge) =>
            AtlasVisited(s,edge.From) && AtlasVisited(s,edge.To) && !ExplorationMapView.Hidden(edge,s);

        RoomPlan[] DiscoveredPlans(GameSession s) =>
            Array.FindAll(AtlasPlans(s),plan => Array.Exists(plan.Rooms,node => AtlasVisited(s,node.room)));

        void ResetRoomPlan()
        {
            planWorld = false;
            focusedZone = null;
            planDoor = null;
            hoveredDoor = resolvedHoverDoor = null;
            worldOffset = Vector2.zero;
            worldZoom = AtlasDefaultMagnification;
            worldDragging = worldDragged = false;
            ResetZoneAtlas();
        }

        void TogglePlanWorld(GameSession s)
        {
            planWorld = !planWorld;
            atlasDragging = worldDragging = false;
            if (planWorld && focusedZone == null) focusedZone = AtlasPlanFor(s,s.State.Temporary.Space);
        }

        void SetWorldZoom(int zoom)
        {
            worldOffset *= AtlasMagnifications[zoom]/AtlasMagnifications[worldZoom];
            worldZoom = zoom;
        }

        void CenterPlanWorld(RoomPlan zone)
        {
            if (zone == null) return;
            SetWorldZoom(AtlasDefaultMagnification);
            worldOffset = Vector2.Scale(zone.WorldSlot-worldMiddle,worldCell*AtlasMagnifications[worldZoom]);
            focusedZone = zone;
        }

        void HandleRoomPlanInput()
        {
            var input = host.Input;
            var s = host.Session;
            var actual = AtlasPlanFor(s,s.State.Temporary.Space);
            if (input.MapToggle || input.MapOverview)
            {
                TogglePlanWorld(s);
                return;
            }

            if (!planWorld)
            {
                if (input.AtlasCenter) CenterZoneAtlas();
                else HandleZoneAtlasInput(s,actual);
                return;
            }

            if (input.AtlasCenter)
            {
                CenterPlanWorld(actual);
                return;
            }

            SetWorldZoom(Mathf.Clamp(worldZoom+input.AtlasZoom,0,AtlasMagnifications.Length-1));
            Vector2 pan = input.AtlasPan;
            worldOffset += new Vector2(pan.x,-pan.y) * (360*Time.unscaledDeltaTime);
            int direction = input.UINext ? 1 : input.UIPrevious ? -1 : input.UIAdjust;
            if (input.UIConfirm && focusedZone != null)
            {
                worldOffset = Vector2.Scale(focusedZone.WorldSlot-worldMiddle,worldCell*AtlasMagnifications[worldZoom]);
                return;
            }
            if (direction == 0) return;
            var zones = DiscoveredPlans(s);
            if (zones.Length == 0) return;
            int index = Array.IndexOf(zones,focusedZone);
            focusedZone = zones[index < 0 ? 0 : (index+direction+zones.Length)%zones.Length];
        }

        void DrawRoomPlan(float width, float height)
        {
            var s = host.Session;
            var plan = AtlasPlanFor(s,s.State.Temporary.Space);
            if (plan == null) return;
            PlanStyles();
            AtlasStyles();
            hoveredDoor = null;

            ExpeditionMapFill(new Rect(0,0,width,height),new Color(.037f,.047f,.047f));
            var screen = new Rect(37,25,width-74,height-50);
            PaintAtlasPage(screen,planWorld);
            float inset = screen.x+30;
            bool pad = host.Input.Gamepad;
            if (DrawPlanControl(screen.xMax-275,screen.y+43,pad ? "View" : "M",planWorld ? "Sector" : "Trama"))
                TogglePlanWorld(s);
            if (DrawPlanControl(screen.xMax-131,screen.y+43,pad ? "B" : "Esc","Cerrar"))
            {
                SetMap(false);
                return;
            }
            planEyebrow.normal.textColor = planWorld ? ChartGold : ChartMint;
            GUI.Label(new Rect(inset+3,screen.y+14,390,21),planWorld ? "MAPA GENERAL" : "SECTOR ACTUAL",planEyebrow);
            GUI.Label(new Rect(inset,screen.y+33,screen.width-370,57),planWorld ? "Trama" : plan.Name,planHeading);
            Color rule = planWorld ? ChartGold : plan.Accent;
            PlanStroke(new Vector2(inset,122),new Vector2(width-inset,122),rule,1);
            PlanDiamond(new Vector2(inset,122),3,1,rule);
            PlanDiamond(new Vector2(width-inset,122),3,1,rule);
            var field = new Rect(inset,137,width-inset*2,height-239);
            if (planWorld)
            {
                DrawPlanWorld(s,plan,field);
                if (s.VigiliaEdition && s.State.VigiliaMapMarked)
                {
                    var note = new Rect(field.xMax-284,field.yMax-70,272,58);
                    Panel(note);
                    GUI.Label(new Rect(note.x+12,note.y+6,248,22),WorldGraph.VigiliaDestination,small);
                    GUI.Label(new Rect(note.x+12,note.y+30,248,20),"Ruta documentada por Sira",small);
                }
                DrawAtlasControls(field,pad ? "LB / RB  Zoom   ·   Stick izquierdo  Mover   ·   Y  Centrar   ·   Cruceta  Sector   ·   A  Centrar selección"
                    : "Rueda / + −  Zoom   ·   Arrastra / WASD  Mover   ·   C  Centrar   ·   Flechas  Sector   ·   Enter  Centrar selección");
                return;
            }

            var action = ExplorationMapView.InteriorAction(s);
            var objective = action.active ? null : s.ExpeditionNextDoor;
            string destination = ExplorationMapView.ObjectiveDestination(s,objective,action.active);
            DrawZoneAtlas(s,plan,field,objective,destination,action);
        }

        bool DrawPlanControl(float x, float y, string key, string action)
        {
            var box = new Rect(x,y,key.Length>1 ? 45 : 31,27);
            var target = new Rect(x,y,120,28);
            bool pressed = GUI.Button(target,GUIContent.none,GUIStyle.none);
            ExpeditionMapFill(box,new Color(.12f,.15f,.14f));
            ExpeditionMapFrame(box,planWorld ? AtlasCopper : PlanLine,1);
            planBadgeState.normal.textColor = text.normal.textColor;
            GUI.Label(box,key,planBadgeState);
            GUI.Label(new Rect(box.xMax+9,y+1,74,28),action,small);
            return pressed;
        }

        void DrawPlanWorld(GameSession s, RoomPlan actual, Rect field)
        {
            var zones = DiscoveredPlans(s);
            if (zones.Length == 0) return;
            DrawAtlasField(field,true);
            DrawWorldPointer(field);
            bool silhouettes = FoundryExpeditionReview.RenacerR05Selected;
            var layout = silhouettes ? AtlasPlans(s) : zones;
            var min = layout[0].WorldSlot;
            var max = min;
            foreach (var zone in layout)
            {
                min = Vector2.Min(min,zone.WorldSlot);
                max = Vector2.Max(max,zone.WorldSlot);
            }

            float zoom = AtlasMagnifications[worldZoom];
            worldCell = new Vector2(Mathf.Min(268,(field.width-84)/(max.x-min.x+1)),152);
            var cell = worldCell*zoom;
            worldMiddle = (min+max)*.5f;
            var limit = Vector2.Scale((max-min)*.5f+Vector2.one*.65f,cell);
            worldOffset = new Vector2(Mathf.Clamp(worldOffset.x,-limit.x,limit.x),Mathf.Clamp(worldOffset.y,-limit.y,limit.y));
            Vector2 origin = field.size*.5f-Vector2.Scale(worldMiddle,cell)-worldOffset;
            var cards = new Dictionary<RoomPlan,Rect>();
            foreach (var zone in layout)
            {
                Vector2 size = new Vector2(cell.x*.79f,91*zoom);
                cards.Add(zone,new Rect(origin+Vector2.Scale(zone.WorldSlot,cell)-size*.5f,size));
            }

            GUI.BeginGroup(field);
            if (silhouettes)
                foreach (var zone in layout)
                    if (Array.IndexOf(zones,zone)<0)
                        DrawAtlasSilhouette(cards[zone]);
            foreach (var link in AtlasSectorLinks(s))
            {
                Rect from = cards[link.Key.from], to = cards[link.Key.to];
                bool separated = Mathf.Abs(from.center.x-to.center.x)>cell.x*1.5f;
                Vector2 axis = (to.center-from.center).normalized;
                Vector2 lane = new Vector2(axis.y,-axis.x)*5;
                Vector2 a = from.center+lane, b = to.center+lane;
                Vector2 badge;
                if (separated)
                {
                    float y = Mathf.Max(from.yMax,to.yMax)+24-axis.x*5;
                    Vector2 left = new Vector2(a.x,y), right = new Vector2(b.x,y);
                    DrawWorldLeg(a,left,link.Value);
                    DrawWorldLeg(left,right,link.Value);
                    DrawWorldLeg(right,b,link.Value);
                    badge = (left+right)*.5f;
                }
                else
                {
                    DrawWorldLeg(a,b,link.Value);
                    badge = (a+b)*.5f;
                }
                DrawWorldStates(badge,axis,link.Value);
            }
            foreach (var zone in zones)
            {
                Rect card = cards[zone];
                bool isNew = s.RenacerExpansion && Array.Exists(zone.Rooms,node=>CombatWorld.RenacerNewRoom(node.room) &&
                    (!silhouettes || AtlasVisited(s,node.room)));
                DrawSectorCard(card,zone,zone == actual,zoom,isNew);
            }
            GUI.EndGroup();
            if (Event.current.rawType == EventType.MouseUp && worldDragging)
            {
                worldDragging = false;
                Event.current.Use();
            }

            DrawAtlasTools(field,true);
            planDetail.normal.textColor = ChartMint;
            GUI.Label(new Rect(field.x+field.width*.60f,field.yMax+8,field.width*.40f-5,27),"Miga · "+actual.Name,planDetail);
            atlasRow.normal.textColor = ChartInk;
            GUI.Label(new Rect(field.x+5,field.yMax+8,field.width*.60f-10,27),
                "→  Ruta habilitada en ese sentido   ·   ×  Condición pendiente   ·   ═  Bloqueo local",atlasRow);
        }

        Dictionary<(RoomPlan from, RoomPlan to),int> AtlasSectorLinks(GameSession s)
        {
            var links = new Dictionary<(RoomPlan from, RoomPlan to),int>();
            foreach (var edge in s.Connections)
            {
                if (!AtlasPassageKnown(s,edge)) continue;
                var from = AtlasPlanFor(s,edge.From);
                var to = AtlasPlanFor(s,edge.To);
                if (from == null || to == null || from == to) continue;
                var direction = (from,to);
                links.TryGetValue(direction,out int states);
                links[direction] = states | 1 << (int)ExplorationMapView.Passage(s,edge);
            }
            return links;
        }

        void DrawSectorCard(Rect card, RoomPlan zone, bool here, float zoom, bool isNew)
        {
            if (Event.current.type == EventType.MouseUp && worldDragging && !worldDragged &&
                card.Contains(Event.current.mousePosition)) focusedZone = zone;
            Color border = here ? ChartMint : zone == focusedZone ? ChartGold : Color.Lerp(AtlasCopper,zone.Accent,.5f);
            ExpeditionMapFill(new Rect(card.x+4,card.y+5,card.width,card.height),new Color(.054f,.048f,.041f));
            ExpeditionMapFill(card,Color.Lerp(new Color(.16f,.126f,.095f),zone.Accent,here ? .20f : .12f));
            ExpeditionMapFrame(card,border,here ? 2 : 1);
            var inner = new Rect(card.x+5,card.y+5,card.width-10,card.height-10);
            ExpeditionMapFrame(inner,new Color(border.r,border.g,border.b,.36f),1);
            float symbolY = card.y + Mathf.Clamp(card.height*.25f,17,28);
            float symbolX = isNew ? card.x+16 : card.center.x;
            if (here) DrawAtlasMiga(new Vector2(symbolX,symbolY));
            else PlanDiamond(new Vector2(symbolX,symbolY),4,1,border);
            if (isNew)
            {
                float width = Mathf.Min(49,card.width-31);
                DrawAtlasNewBadge(new Rect(card.xMax-width-3,symbolY-7,width,14));
            }

            planZoneName.normal.textColor = here ? ChartMint : text.normal.textColor;
            var label = Rect.MinMaxRect(card.x+4,symbolY+(here ? 14 : 9),card.xMax-4,card.yMax-4);
            DrawSectorTitle(label,zone.Name,zoom);
        }

        void DrawSectorTitle(Rect label, string title, float zoom)
        {
            // Explicit lines keep the same final wrap at measurement and draw time.
            var words = title.Split(' ');
            var lines = new List<string>(3);
            var content = new GUIContent();
            float lineHeight = 0;
            int maxSize = Mathf.RoundToInt(Mathf.Clamp(18*zoom,12,26));
            for (int size=maxSize; size>=5; size--)
            {
                planZoneName.fontSize = size;
                content.text = "Ág";
                lineHeight = Mathf.Ceil(planZoneName.CalcSize(content).y);
                lines.Clear();
                string line = "";
                bool fits = true;
                foreach (string word in words)
                {
                    content.text = word;
                    if (planZoneName.CalcSize(content).x > label.width-2)
                    {
                        fits = false;
                        break;
                    }
                    content.text = line.Length == 0 ? word : line+" "+word;
                    if (planZoneName.CalcSize(content).x <= label.width-2)
                    {
                        line = content.text;
                        continue;
                    }
                    lines.Add(line);
                    line = word;
                }
                if (!fits) continue;
                lines.Add(line);
                if (lineHeight*lines.Count <= label.height-1) break;
            }
            float y = label.center.y-lineHeight*lines.Count*.5f;
            foreach (string line in lines)
            {
                GUI.Label(new Rect(label.x,y,label.width,lineHeight),line,planZoneName);
                y += lineHeight;
            }
        }

        GUIStyle atlasNewBadge;
        void DrawAtlasNewBadge(Rect label)
        {
            atlasNewBadge ??= new GUIStyle(planBadgeState){fontStyle=FontStyle.Bold};
            atlasNewBadge.fontSize = label.width < 34 ? 7 : 10;
            atlasNewBadge.normal.textColor = ChartGold;
            Panel(label);
            GUI.Label(label,"NUEVO",atlasNewBadge);
        }

        void DrawWorldPointer(Rect field)
        {
            var evt = Event.current;
            Vector2 point = evt.mousePosition;
            if (evt.type == EventType.ScrollWheel && field.Contains(point))
            {
                int next = Mathf.Clamp(worldZoom+(evt.delta.y<0 ? 1 : -1),0,AtlasMagnifications.Length-1);
                float ratio = AtlasMagnifications[next]/AtlasMagnifications[worldZoom];
                worldOffset = (point-field.center+worldOffset)*ratio-(point-field.center);
                worldZoom = next;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDown && evt.button == 0 && field.Contains(point)
                && !new Rect(field.x+8,field.y+8,AtlasToolsWidth,29).Contains(point))
            {
                worldPress = point;
                worldDragging = true;
                worldDragged = false;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && worldDragging)
            {
                worldDragged |= (point-worldPress).sqrMagnitude>16;
                if (worldDragged) worldOffset -= evt.delta;
                evt.Use();
            }
        }

        static bool HasPassageState(int states, ExplorationMapView.PassageState state) => (states & 1 << (int)state) != 0;

        static void DrawWorldLeg(Vector2 from, Vector2 to, int states)
        {
            bool usable = HasPassageState(states,ExplorationMapView.PassageState.LocalOpen) ||
                HasPassageState(states,ExplorationMapView.PassageState.Permitted);
            if (usable) PlanStroke(from,to,PlanPermit,2);
            else AtlasDashedStroke(from,to,PlanClosed);
        }

        static void DrawWorldStates(Vector2 center, Vector2 direction, int states)
        {
            bool local = HasPassageState(states,ExplorationMapView.PassageState.LocalOpen);
            bool permitted = HasPassageState(states,ExplorationMapView.PassageState.Permitted);
            Vector2 side = new Vector2(-direction.y,direction.x);
            if (local || permitted) PlanArrow(center+direction*3,direction,5,local ? ChartMint : PlanPermit,1.6f);
            if (HasPassageState(states,ExplorationMapView.PassageState.Conditioned))
            {
                Vector2 p = center-direction*11;
                PlanStroke(p+(direction+side)*2,p-(direction+side)*2,PlanClosed,1.5f);
                PlanStroke(p+(direction-side)*2,p-(direction-side)*2,PlanClosed,1.5f);
            }
            if (HasPassageState(states,ExplorationMapView.PassageState.CombatBlocked) ||
                HasPassageState(states,ExplorationMapView.PassageState.TemporarilyBlocked))
            {
                Vector2 p = center+direction*10;
                PlanStroke(p+side*3,p-side*3,PlanClosed,1.5f);
                PlanStroke(p+direction*3+side*3,p+direction*3-side*3,PlanClosed,1.5f);
            }
        }

        const float RoomPlanMiniTop = 126;
        static Rect RoomPlanMiniRect(float width, float height) => new Rect(width-207,RoomPlanMiniTop,191,height);

        void DrawRoomPlanMini(GameSession s, float width, Rect? displayRect = null)
        {
            string room = s.State.Temporary.Space;
            // Arrival and rescue HUD policy remains distinct from the field atlas.
            var plan = s.CisternEdition && WorldGraph.CisternSpace(room) ? AtlasPlanFor(s,room) :
                s.InRefuge ? RefugePlan : s.InAtrio ? AtrioPlan : s.InVigilia ? VigiliaPlan :
                s.InPathsRegion ? PathsPlan : s.InWindRegion ? WindPlan : PlanFor(room);
            if (plan == null) return;
            PlanStyles();
            var action = ExplorationMapView.InteriorAction(s);
            var objective = action.active ? null : s.ExpeditionNextDoor;
            string destination = ExplorationMapView.ObjectiveDestination(s,objective,action.active);
            string actionCaption = !s.TramaOrientationEdition || action.active || objective == null ? action.label : null;
            string caption = actionCaption ?? (ExplorationMapView.DispatchChoices(s) ? "Este: muelle · Norte: Pasarela"
                : objective != null ? RoomPlanDoorLabel(objective) : null);
            var frame = displayRect ?? RoomPlanMiniRect(width,caption==null ? 117 : 147);
            if (displayRect.HasValue) DrawFieldPlate(frame,plan.Accent);
            else
            {
                ExpeditionMapFill(frame,new Color(.028f,.054f,.067f,.91f));
                ExpeditionMapFrame(frame,plan.Accent,1);
            }
            planBadgeState.normal.textColor = ChartMint;
            GUI.Label(new Rect(frame.x,frame.y+2,frame.width,22),ChartName(s.State.Temporary.Space),planBadgeState);
            DrawRoomPlanGeometry(s,plan,new Rect(frame.x+1,frame.y+24,frame.width-2,89),
                new Vector2(71,49),true,objective,destination,action);
            if (caption != null)
            {
                planMiniObjective.normal.textColor = actionCaption != null && !action.active ? PlanQuiet : ChartGold;
                GUI.Label(new Rect(frame.x+4,frame.yMax-34,frame.width-8,31),caption,planMiniObjective);
            }
        }

        static bool ProductionFieldHud(GameSession s) =>
            s.TramaOrientationEdition && FoundryExpeditionReview.RoomPlanSelected;

        bool FieldHudActive(GameSession s) =>
            !map && !bank && !s.Paused && !s.Defeated && !s.TesaReading &&
            !s.LoomChoicePending && s.PendingArchivePrompt == ArchivePrompt.None &&
            s.OpenPowerOffer == ExpeditionOfferSite.None;

        Vector2 HudWorldPoint(V world, float height, float scale)
        {
            var point = host.View.WorldToScreenPoint(UnityPhysics.ToUnity(world));
            return new Vector2(point.x / scale, height - point.y / scale);
        }

        Rect FieldMiniRect(float width, float height, Vector2 player)
        {
            var top = new Rect(width-207,46,191,147);
            var clearance = new Rect(player.x-32,player.y-45,64,82);
            if (PaintedDispatchWalk || PaintedDispatchDock)
            {
                var lower = new Rect(width-207,height-232,191,147);
                if (lower.Overlaps(clearance) || FieldMapButton(lower).Overlaps(clearance))
                    lower.x = 16;
                return lower;
            }
            if (top.Overlaps(clearance) || FieldMapButton(top).Overlaps(clearance))
                top.y = height-232;
            return top;
        }

        static Rect FieldMapButton(Rect mini) => new Rect(mini.xMax-146,mini.y-35,146,32);

        // Reuse the menu's brass and plum artwork. Don't stretch the corner inlays with the panel.
        Texture2D fieldBrass;
        GUIStyle fieldKey, fieldHeading, fieldHelp;
        static readonly Color FieldGold = new Color(.99f,.79f,.49f);
        static readonly Color FieldIvory = new Color(1f,.94f,.83f);
        static readonly Color FieldCopper = new Color(.71f,.47f,.28f);

        void FieldStyles()
        {
            if (fieldKey != null) return;
            PlanStyles();
            fieldBrass = Resources.Load<Texture2D>(TramaMenuScenery.Root+"LatonAcabado");
            fieldKey = new GUIStyle(small) { alignment=TextAnchor.MiddleCenter, wordWrap=false,
                clipping=TextClipping.Clip, fontStyle=FontStyle.Bold, padding=new RectOffset() };
            fieldHeading = new GUIStyle(planHeading) { alignment=TextAnchor.MiddleLeft, wordWrap=false, fontSize=21 };
            fieldHelp = new GUIStyle(small) { alignment=TextAnchor.MiddleLeft, fontSize=17 };
        }

        void DrawFieldPlate(Rect area, Color accent)
        {
            FieldStyles();
            if (Event.current.type != EventType.Repaint) return;
            if (ReviewProfiles.HighContrast)
            {
                ExpeditionMapFill(area,Color.black);
                ExpeditionMapFrame(area,Color.white,1);
                return;
            }
            ExpeditionMapFill(new Rect(area.x+1,area.y+3,area.width,area.height),new Color(0,0,0,.29f));
            ExpeditionMapFill(area,new Color(.064f,.043f,.088f,.94f));
            if (fieldBrass)
            {
                Color old=GUI.color;
                GUI.color=new Color(1,1,1,.62f);
                GUI.DrawTextureWithTexCoords(area,fieldBrass,new Rect(.025f,.026f,.95f,.214f));
                GUI.color=old;
            }
            ExpeditionMapFrame(area,new Color(accent.r,accent.g,accent.b,.75f),1);
            if (!fieldBrass) return;
            const float uv = 48f/512;
            float side=Mathf.Min(16,area.height*.38f);
            for(int i=0;i<4;i++)
            {
                float x=(i&1)==0?area.x:area.xMax-side;
                float y=i<2?area.y:area.yMax-side;
                GUI.DrawTextureWithTexCoords(new Rect(x,y,side,side),fieldBrass,new Rect(i*uv,.5f-uv,uv,uv));
            }
        }

        bool FieldButton(Rect area,string caption,bool selected=false)
        {
            FieldStyles();
            bool active=selected || (!host.Input.Gamepad && area.Contains(Event.current.mousePosition));
            bool pressed=GUI.Button(area,GUIContent.none,GUIStyle.none);
            if (fieldBrass && !ReviewProfiles.HighContrast)
                GUI.DrawTextureWithTexCoords(area,fieldBrass,new Rect(0,active?.5f:.75f,1,.25f));
            else DrawFieldPlate(area,FieldGold);
            fieldKey.fontSize=Mathf.RoundToInt((area.height<42 ? 15 : 17)*ReviewProfiles.TextScale);
            var content=new GUIContent(caption);
            var label=new Rect(area.x+16,area.y,area.width-32,area.height);
            while(fieldKey.fontSize>12 && fieldKey.CalcSize(content).x>label.width) fieldKey.fontSize--;
            fieldKey.normal.textColor=active||ReviewProfiles.HighContrast?Color.white:FieldGold;
            GUI.Label(label,content,fieldKey);
            if (active)
            {
                ExpeditionMapFrame(area,ReviewProfiles.HighContrast?Color.white:FieldGold,2);
                ExpeditionMapFrame(new Rect(area.x+4,area.y+4,area.width-8,area.height-8),FieldCopper,1);
            }
            return pressed;
        }

        void DrawFieldPause(float width,float height)
        {
            bool pad=host.Input.Gamepad;
            float left=(width-612)*.5f, top=(height-392)*.5f;
            DrawFieldPlate(new Rect(left,top,612,392),FieldCopper);
            fieldHeading.normal.textColor=ReviewProfiles.HighContrast?Color.white:FieldGold;
            GUI.Label(new Rect(left+32,top+18,520,36),"En pausa",fieldHeading);
            GUI.Label(new Rect(left+305,top+19,290,36),"Vida   "+host.Session.Combat.Integrity.Value.ToString("G7")+" / 100",text);
            if(FieldButton(new Rect(left+22,top+59,568,60),pad?"Continuar  ·  Start":"Continuar  ·  Esc",pauseChoice==0))
                host.ResumeFromUI();
            fieldHelp.normal.textColor=ReviewProfiles.HighContrast?Color.white:FieldIvory;
            GUI.Label(new Rect(left+36,top+133,202,32),"Volumen general",fieldHelp);
            ReviewProfiles.Master=GUI.HorizontalSlider(new Rect(left+241,top+144,328,22),ReviewProfiles.Master,0,1);
            ExpeditionMapFill(new Rect(left+36,top+181,540,1),FieldCopper);
            string move=ReviewProfiles.ArrowMovement?"Flechas":"WASD";
            GUI.Label(new Rect(left+36,top+199,256,32),pad?"Stick izquierdo  ·  Moverse":move+"  ·  Moverse",fieldHelp);
            GUI.Label(new Rect(left+310,top+199,277,32),pad?"X  ·  Hablar o cruzar":"E  ·  Hablar o cruzar",fieldHelp);
            GUI.Label(new Rect(left+36,top+232,256,32),pad?"Stick derecho  ·  Apuntar":"Ratón  ·  Apuntar",fieldHelp);
            GUI.Label(new Rect(left+310,top+232,277,32),pad?"RT  ·  Usar la aguja":"Clic izquierdo  ·  Usar la aguja",fieldHelp);
            GUI.Label(new Rect(left+36,top+265,256,32),pad?"View  ·  Mapa":"M  ·  Mapa",fieldHelp);
            GUI.Label(new Rect(left+310,top+265,277,32),pad?"A  ·  Confirmar":"Intro  ·  Confirmar",fieldHelp);
            if(FieldButton(new Rect(left+22,top+308,568,60),"Volver al menú  ·  Se conserva el progreso confirmado",pauseChoice==1))
                ChoosePauseMenuFromPointer();
        }

        bool FieldTextClear(Rect slot, Rect player, Rect mini, GameSession s, float height, float scale)
        {
            if (slot.Overlaps(player) || slot.Overlaps(mini) || slot.Overlaps(FieldMapButton(mini))) return false;
            foreach(var actor in s.Combat.Enemies)
            {
                if(!actor.Alive) continue;
                var point=HudWorldPoint(actor.Position,height,scale);
                if(slot.Overlaps(new Rect(point.x-58,point.y-58,116,116)))return false;
                if(actor.AttackState==1)
                {
                    point=HudWorldPoint(actor.AttackPoint,height,scale);
                    if(slot.Overlaps(new Rect(point.x-40,point.y-40,80,80)))return false;
                }
            }
            V? focus = s.State.Temporary.Space switch
            {
                StableIds.Bank => GameSession.TesaPosition,
                WorldGraph.Canal => GameSession.CanalWheelPosition,
                WorldGraph.Head => GameSession.IrrigationValve,
                WorldGraph.EchoWorkshop => GameSession.ArchiveReaderPosition,
                _ => null
            };
            if (focus.HasValue)
            {
                var anchored = HudWorldPoint(focus.Value,height,scale);
                if (slot.Overlaps(new Rect(anchored.x-42,anchored.y-35,84,70))) return false;
            }
            foreach (var edge in s.Connections)
            {
                if (edge.From != s.State.Temporary.Space || ExplorationMapView.Hidden(edge,s)) continue;
                var door = HudWorldPoint(edge.Door,height,scale);
                bool readingArch = edge.From == WorldGraph.EchoDepot && edge.To == WorldGraph.EchoWorkshop;
                var opening = readingArch
                    ? new Rect(door.x-48,door.y-84,105,124)
                    : new Rect(door.x-25,door.y-22,50,44);
                if (slot.Overlaps(opening)) return false;
            }
            return true;
        }

        GUIStyle fieldBody, fieldAction, fieldVitals;

        void DrawProductionFieldHud(GameSession s, float width, float height, float scale)
        {
            fieldBody ??= new GUIStyle(small);
            fieldAction ??= new GUIStyle(small){fontStyle=FontStyle.Bold};
            fieldVitals ??= new GUIStyle(text){fontStyle=FontStyle.Bold,wordWrap=false,clipping=TextClipping.Overflow};
            fieldBody.fontSize = fieldAction.fontSize = Mathf.RoundToInt(16*ReviewProfiles.TextScale);
            fieldVitals.fontSize = Mathf.RoundToInt(19*ReviewProfiles.TextScale);
            fieldBody.normal.textColor = fieldVitals.normal.textColor = ReviewProfiles.HighContrast ? Color.white : new Color(.93f,.88f,.77f);
            var c = s.Combat;
            var player = HudWorldPoint(c.Player.Position,height,scale);
            var clearance = new Rect(player.x-36,player.y-47,72,88);
            var mini = FieldMiniRect(width,height,player);
            var status = new Rect(16,14,312,81);
            string needle = !s.HasNeedle ? "Sin arma" :
                s.RescueLoanInUse ? "Aguja básica · prestada" : ExpeditionPowerLabel(s);
            if (s.State.Temporary.SplinterSpool) needle += " · Carrete";
            if (s.EchoNeedleEquipped) needle += " · Eco";
            var equipment = new GUIContent(needle);
            status.height = Mathf.Max(81,52+fieldBody.CalcHeight(equipment,280))+
                (c.Integrity.Value<=100f/9 || clock<lifeUntil || previousLife!=c.Integrity.Value ? 30 : 0);
            if (!FieldTextClear(status,clearance,mini,s,height,scale))
                status.y = height-status.height-14;
            if (!FieldTextClear(status,clearance,mini,s,height,scale))
                status.x = 318;
            DrawNine(status,c.Integrity.Value,needle);

            DrawRoomPlanMini(s,width,mini);
            if (FieldButton(FieldMapButton(mini),host.Input.Gamepad ? "Mapa · View" : "Mapa · M"))
                SetMap(true);

            string objective = s.Error!="" ? "No se confirmó el progreso. Reintenta cuando se resuelva el error." : s.Objective;
            if (s.Error == "" && HasExpeditionPaint(WorldGraph.ReturnWorkshop) && !c.Completed)
                objective = "Recupera el carrete. Sal de la cruz anunciada y alcanza la leva abierta.";
            string context = ExpeditionContext(s);
            string notice = FieldIndexNotice() ?? (downstreamMessageTime>0 ? downstreamMessage :
                archiveNotice!=null && clock<archiveNoticeUntil ? archiveNotice :
                expansionMessageLeft>0 ? expansionMessage : feedbackLeft>0 ? feedback : "");
            if (notice == objective || notice == context) notice = "";
            // Keep the boss cue in the panel that already avoids Miga and doorways.
            if (campanaMarkers && c.RedesignedCampana != null)
            {
                var bell = CampanaHud(c);
                notice = bell.title + " · " + bell.state;
            }

            float cardWidth = Mathf.Min(740,width-64);
            var goal = new GUIContent(objective);
            var action = new GUIContent(context);
            var message = new GUIContent(notice);
            float goalH = Mathf.Max(23,fieldBody.CalcHeight(goal,cardWidth-32));
            float actionH = string.IsNullOrEmpty(context) ? 0 : Mathf.Max(22,fieldAction.CalcHeight(action,cardWidth-32));
            float messageH = string.IsNullOrEmpty(notice) ? 0 : Mathf.Max(22,fieldBody.CalcHeight(message,cardWidth-32));
            float cardH = 17+goalH+actionH+messageH;
            var card = new Rect((width-cardWidth)*.5f,height-cardH-14,cardWidth,cardH);
            if (!FieldTextClear(card,clearance,mini,s,height,scale))
            {
                card.x = 16;
                if (!FieldTextClear(card,clearance,mini,s,height,scale))
                {
                    card.x = width-cardWidth-16;
                    if (!FieldTextClear(card,clearance,mini,s,height,scale))
                    {
                        card.x = (width-cardWidth)*.5f;
                        card.y = Mathf.Max(status.yMax+8,95);
                        if (!FieldTextClear(card,clearance,mini,s,height,scale))
                            card.y = player.y < height*.5f ? height-cardH-88 : status.yMax+24;
                    }
                }
            }
            if (card.Overlaps(status) || !FieldTextClear(card,clearance,mini,s,height,scale))
            {
                // The narrow center lane is a last resort when the perimeter is occupied.
                card.x = (width-cardWidth)*.5f;
                card.y = player.y<height*.5f ? height-cardH-108 : 111;
            }
            if(card.Overlaps(status)||!FieldTextClear(card,clearance,mini,s,height,scale))
            {
                var folded=new GUIContent(actionH>0?context:objective);
                float h=fieldBody.CalcHeight(folded,248)+18;
                var side=new Rect(mini.x<100?16:width-296,mini.y<height/2?mini.yMax+8:mini.y-h-46,280,h);
                if(!side.Overlaps(status)&&FieldTextClear(side,clearance,mini,s,height,scale))
                {
                    DrawFieldPlate(side,FieldCopper);
                    GUI.Label(new Rect(side.x+16,side.y+8,248,h-12),folded,fieldBody);
                }
                return;
            }
            DrawFieldPlate(card,FieldCopper);
            var row = new Rect(card.x+16,card.y+7,card.width-32,goalH);
            GUI.Label(row,goal,fieldBody);
            row.y += goalH;
            if (actionH>0)
            {
                row.height = actionH;
                PlanStyles();
                fieldAction.normal.textColor = ReviewProfiles.HighContrast ? Color.white : FieldGold;
                GUI.Label(row,action,fieldAction);
                row.y += actionH;
            }
            if (messageH>0)
            {
                row.height = messageH;
                GUI.Label(row,message,fieldBody);
            }
        }

        void DrawRoomPlanThreshold(GameSession s, float width, float height, float scale)
        {
            var target = RoomPlanObjective(s);
            if (target == null || V.Distance(s.Combat.Player.Position,target.Door)<2.1f) return;
            var door = host.View.WorldToScreenPoint(UnityPhysics.ToUnity(target.Door));
            Vector2 normal = PlanNormal(target);
            float x = door.x/scale-normal.x*95;
            float y = height-door.y/scale-normal.y*43;
            DrawRoomPlanCaption(RoomPlanDoorLabel(target),x,y,width,height,true);
        }

        void DrawRoomPlanCaption(string label, float x, float y, float width, float height, bool objective)
        {
            float size = Mathf.Clamp(small.CalcSize(new GUIContent(label)).x+22,120,width-44);
            var box = new Rect(Mathf.Clamp(x-size*.5f,10,width-size-10),Mathf.Clamp(y,145,height-136),size,28);
            var minimap = RoomPlanMiniRect(width,147);
            minimap.xMin -= 8;
            minimap.yMax += 8;
            if (box.Overlaps(minimap))
            {
                if (size <= minimap.xMin-10) box.x = minimap.xMin-size;
                else box.y = minimap.yMax;
            }
            Panel(box);
            ExpeditionMapFrame(box,objective ? Warm : PlanLine,1);
            GUI.Label(new Rect(box.x+8,box.y+2,box.width-16,25),label,small);
        }
    }
}
