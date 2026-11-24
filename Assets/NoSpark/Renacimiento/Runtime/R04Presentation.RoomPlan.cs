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
            public readonly (string room, Vector2 slot)[] Rooms;
            public readonly Vector2 Min, Max;

            public RoomPlan(string name, int worldX, int worldY, params (string room, int x, int y)[] rooms)
            {
                Name = name;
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
            new RoomPlan("Patio y Lavadero", 0,1, (StableIds.Bank,0,1), (StableIds.Encounter,1,1),
                (StableIds.Beyond,2,1), (WorldGraph.Regulator,3,1), (WorldGraph.Passage,1,0)),
            new RoomPlan("Fundición", 0,0, (WorldGraph.FoundryEntry,0,0), (WorldGraph.FoundryStore,1,0),
                (WorldGraph.FoundryPressure,2,0), (WorldGraph.FoundryOvens,3,0),
                (WorldGraph.FoundryRegulation,4,0), (WorldGraph.FoundryMain,5,0)),
            new RoomPlan("Canal", 1,1, (WorldGraph.Canal,0,0)),
            new RoomPlan("Vivero", 2,1, (WorldGraph.Delivery,0,1), (WorldGraph.Beds,1,1),
                (WorldGraph.Head,2,1), (WorldGraph.Grafts,1,0)),
            new RoomPlan("Casa de las Fichas", 2,0, (WorldGraph.EchoTurns,0,0),
                (WorldGraph.EchoWorkshop,1,0), (WorldGraph.EchoDepot,2,0)),
            new RoomPlan("Reparto y retorno", 3,1, (WorldGraph.FirstDeliveryHall,0,2),
                (WorldGraph.FirstDeliveryAntechamber,1,2), (WorldGraph.DistributionRoom,1,1),
                (WorldGraph.DispatchWalk,1,0), (WorldGraph.DispatchDock,2,1),
                (WorldGraph.ReturnWorkshop,3,1), (WorldGraph.ReturnSluice,4,1)),
        };

        static readonly Color PlanLine = new Color(.34f,.51f,.55f);
        static readonly Color PlanClosed = new Color(.92f,.55f,.45f);
        static readonly Color PlanQuiet = new Color(.65f,.73f,.71f);
        static readonly Color ChartGround = new Color(.058f,.095f,.099f);
        static readonly Color ChartInk = new Color(.68f,.76f,.74f);
        static readonly Color ChartGold = new Color(1f,.77f,.43f);
        static readonly Color ChartMint = new Color(.63f,.89f,.85f);

        RoomPlan viewedPlan, focusedZone;
        bool planWorld;
        Font planHeadingFont;
        Connection planDoor;
        Connection hoveredDoor;
        GUIStyle planNodeText, planCurrentText, planHeading, planDetail, planBadgeText, planBadgeState, planMiniObjective,
            planRight, planZoneName, planEyebrow;

        static RoomPlan PlanFor(string room) => Array.Find(RoomPlans, plan => plan.TrySlot(room, out _));

        void PlanStyles()
        {
            if (planNodeText != null) return;
            planNodeText = new GUIStyle(small) { fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            planCurrentText = new GUIStyle(planNodeText) { fontSize = 22, fontStyle = FontStyle.Bold };
            planHeading = new GUIStyle(title) { fontSize = 41, fontStyle = FontStyle.Normal };
            planHeadingFont = Font.CreateDynamicFontFromOSFont("Georgia",41);
            if (planHeadingFont) planHeading.font = planHeadingFont;
            planEyebrow = new GUIStyle(small) { fontSize = 13, fontStyle = FontStyle.Bold };
            planEyebrow.normal.textColor = ChartInk;
            planDetail = new GUIStyle(small) { fontSize = 17, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            planBadgeText = new GUIStyle(small) { fontSize = 16, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            planBadgeState = new GUIStyle(planBadgeText) { fontSize = 13 };
            planRight = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            planRight.normal.textColor = ChartInk;
            planZoneName = new GUIStyle(planNodeText) { alignment = TextAnchor.MiddleCenter, fontSize = 20 };
            planMiniObjective = new GUIStyle(small) { fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            planMiniObjective.normal.textColor = Warm;
        }

        static string PlanName(string room)
        {
            switch (room)
            {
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
            if (edge.Id == WorldGraph.ArchiveEntry) return "Noroeste";
            Vector2 normal = PlanNormal(edge);
            return normal.y < 0 ? "Norte" : normal.y > 0 ? "Sur" : normal.x < 0 ? "Oeste" : "Este";
        }

        internal static string RoomPlanDoorLabel(Connection edge) =>
            PlanDirection(edge) + " → " + (edge.Id == WorldGraph.ArchiveEntry ? WorldGraph.ArchiveName : PlanName(edge.To));

        internal static Connection RoomPlanObjective(GameSession s)
        {
            if (s.State.Temporary.Space == WorldGraph.DistributionRoom && s.DistributionReady && !s.DispatchComplete)
            {
                var direct = Array.Find(s.Connections, e => e.Id == WorldGraph.DispatchDirect);
                return direct != null && NavigationDoorOpen(s,direct) ? direct : null;
            }
            return s.ExpeditionNextDoor;
        }

        static bool PlanVisited(GameSession s, string room) =>
            room == s.State.Temporary.Space || ExplorationMapView.Visited(s,room);

        static bool PlanKnown(GameSession s, string room) =>
            PlanVisited(s,room) || ExplorationMapView.Known(s,room);

        static Vector2 DisplayPlanSlot(string room, Vector2 slot, bool mini) =>
            !mini && room == WorldGraph.Passage ? new Vector2(.247f,0) : slot;

        static Vector2 VisiblePlanCenter(GameSession s, RoomPlan plan)
        {
            Vector2 min = new Vector2(float.PositiveInfinity,float.PositiveInfinity);
            Vector2 max = -min;
            foreach (var node in plan.Rooms)
            {
                if (!PlanKnown(s,node.room)) continue;
                Vector2 slot = DisplayPlanSlot(node.room,node.slot,false);
                min = Vector2.Min(min,slot);
                max = Vector2.Max(max,slot);
            }
            return (min+max)*.5f;
        }

        static bool PlanDoorVisible(GameSession s, Connection edge) =>
            PlanVisited(s,edge.From) && !ExplorationMapView.Hidden(edge,s);

        static Rect PlanRoomRect(Vector2 origin, Vector2 cell, Vector2 slot)
        {
            Vector2 size = new Vector2(cell.x*.84f,cell.y*.70f);
            return new Rect(origin+Vector2.Scale(slot,cell)-size*.5f,size);
        }

        static Rect DisplayPlanRect(Vector2 origin, Vector2 cell, string room, Vector2 slot, bool mini)
        {
            if (mini) return PlanRoomRect(origin,cell,slot);
            Vector2 size = new Vector2(cell.x*.78f,cell.y*.71f);
            return new Rect(origin+Vector2.Scale(DisplayPlanSlot(room,slot,false),cell)-size*.5f,size);
        }

        static Vector2 PlanThreshold(Rect rect, Connection edge, Vector2 normal)
        {
            bool large = WorldGraph.FoundryLayout(edge.From) != null;
            return normal.y != 0
                ? new Vector2(rect.center.x+rect.width*.45f*edge.Door.x/(large ? 11.7f : 8.1f), normal.y<0 ? rect.yMin : rect.yMax)
                : new Vector2(normal.x<0 ? rect.xMin : rect.xMax,rect.center.y-rect.height*.43f*edge.Door.y/(large ? 5.7f : 3.6f));
        }

        static bool PlanStraight(Connection edge, Connection reverse, Vector2 a, Vector2 b) =>
            WorldGraph.TransitionKind(edge) == "puerta" && WorldGraph.TransitionKind(reverse) == "puerta" &&
            b-a == PlanNormal(edge) && PlanNormal(reverse) == -PlanNormal(edge);

        static Color PlanDoorTint(GameSession s, Connection edge, Connection objective) =>
            edge == objective ? Warm : NavigationDoorOpen(s,edge) ? PlanLine : PlanClosed;

        static string PlanPassageType(Connection edge, bool straight)
        {
            if (edge.RequiredRoute == WorldGraph.GraftPass) return "Escalera";
            switch (WorldGraph.TransitionKind(edge))
            {
                case "escalera": return "Escalera";
                case "atajo": return "Atajo";
                case "giro": return "Giro";
                default: return straight ? "Puerta" : "Paso";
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

        static void PaintPlanDoor(Vector2 point, Vector2 normal, string type, Color tint, bool open, bool next, bool focus, bool mini)
        {
            float unit = mini ? 4 : 7;
            var tangent = new Vector2(-normal.y,normal.x);
            Vector2 mark = point+normal*unit;
            if (next || focus)
                ExpeditionMapFill(new Rect(point.x-unit*1.4f,point.y-unit*1.4f,unit*2.8f,unit*2.8f),
                    next ? new Color(.38f,.25f,.12f) : new Color(.17f,.32f,.37f));
            PlanStroke(point-tangent*unit*.65f,point+tangent*unit*.65f,tint,next?4:2);
            if (!open)
            {
                Vector2 a = normal*unit*.52f, b = tangent*unit*.52f;
                PlanStroke(mark-a-b,mark+a+b,tint,2);
                PlanStroke(mark-a+b,mark+a-b,tint,2);
            }
            else if (next || type == "Giro" || type == "Paso")
            {
                Vector2 tip = mark+normal*unit*.55f;
                PlanStroke(point,tip,tint,2);
                PlanStroke(tip,mark+tangent*unit*.55f,tint,2);
                PlanStroke(tip,mark-tangent*unit*.55f,tint,2);
            }
            else if (type == "Escalera")
            {
                for (int i=1;i<=3;i++)
                {
                    Vector2 step = point+normal*(unit*.47f*i);
                    PlanStroke(step-tangent*unit*.55f,step+tangent*unit*.55f,tint,1.5f);
                }
            }
            else if (type == "Atajo")
            {
                Vector2 a = normal*unit*.75f, b = tangent*unit*.61f;
                PlanStroke(mark-a,mark+b,tint,1.5f);
                PlanStroke(mark+b,mark+a,tint,1.5f);
                PlanStroke(mark+a,mark-b,tint,1.5f);
                PlanStroke(mark-b,mark-a,tint,1.5f);
            }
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

        static bool PlanValvePending(GameSession s) => s.State.Temporary.Space == WorldGraph.Head &&
            s.Combat.Completed && !s.State.Irrigated;

        static bool PlanIrrigationShortcut(Connection edge) =>
            edge.Id == "vivero.retorno" || edge.Id == "vivero.retorno.vuelta";

        static bool PlanServiceLink(Connection edge) =>
            edge.Id == "patio.paso" || edge.Id == "paso.patio";

        void DrawPlanValve(Rect room)
        {
            Vector2 point = ExpeditionPlanPoint(room,GameSession.IrrigationValve,11.7f,5.7f);
            Vector2 north = point+new Vector2(0,-9), east = point+new Vector2(9,0);
            Vector2 south = point+new Vector2(0,9), west = point+new Vector2(-9,0);
            PlanStroke(north,east,Warm,3);
            PlanStroke(east,south,Warm,3);
            PlanStroke(south,west,Warm,3);
            PlanStroke(west,north,Warm,3);
            planDetail.normal.textColor = Warm;
            GUI.Label(new Rect(room.x+4,room.yMax-34,room.width-8,30),"Válvula de riego",planDetail);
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
            bool open = NavigationDoorOpen(s,edge) && NavigationDoorOpen(s,reverse);
            Color tint = open ? PlanLine : PlanClosed;
            if ((b.y-a.y)*PlanNormal(edge).y <= 0 || PlanNormal(edge) != -PlanNormal(reverse)) return;
            var mid = new Vector2((a.x+b.x)*.5f,(a.y+b.y)*.5f);
            PlanStroke(a,mid,new Color(.15f,.24f,.25f),12);
            PlanStroke(mid,b,new Color(.15f,.24f,.25f),12);
            PlanStroke(a,mid,tint,3);
            PlanStroke(mid,b,tint,3);
        }

        void DrawRoomPlanGeometry(GameSession s, RoomPlan plan, Rect viewport, Vector2 cell, bool mini, Connection objective)
        {
            string current = s.State.Temporary.Space;
            plan.TrySlot(current,out Vector2 migaSlot);
            Vector2 middle = mini ? migaSlot : VisiblePlanCenter(s,plan);
            Vector2 origin = viewport.size*.5f-Vector2.Scale(middle,cell)+(mini ? Vector2.zero : new Vector2(0,-23));
            GUI.BeginGroup(viewport);
            bool interactive = !mini && Event.current != null;
            Vector2 cursor = interactive ? Event.current.mousePosition : default;
            bool inPlan = interactive && new Rect(Vector2.zero,viewport.size).Contains(cursor);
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
                bool next = edge == objective || reverse == objective;
                Color tint = next ? (mini ? Warm : ChartGold)
                    : NavigationDoorOpen(s,edge) && NavigationDoorOpen(s,reverse) ? PlanLine : PlanClosed;
                if (!mini) PlanStroke(a,b,new Color(.15f,.24f,.25f),12);
                PlanStroke(a,b,tint,mini ? 1.5f : 3);
                if (!mini && next)
                {
                    Vector2 direction = (edge==objective ? b-a : a-b).normalized;
                    Vector2 tip = (a+b)*.5f+direction*5;
                    Vector2 side = new Vector2(-direction.y,direction.x)*7;
                    PlanStroke(tip-direction*7+side,tip,tint,2);
                    PlanStroke(tip-direction*7-side,tip,tint,2);
                }
            }
            foreach (var node in plan.Rooms)
            {
                if (!PlanKnown(s,node.room)) continue;
                Rect room = DisplayPlanRect(origin,cell,node.room,node.slot,mini);
                bool here = node.room == current, visited = PlanVisited(s,node.room);
                bool destination = !mini && objective?.To == node.room;
                Color border = here ? (mini ? Cyan : ChartMint) : destination ? ChartGold : visited ? PlanLine : new Color(.22f,.32f,.35f);
                Color fill = here ? new Color(.11f,.23f,.26f) : visited ? new Color(.105f,.17f,.20f) : ChartGround;
                if (mini && !visited) fill = new Color(.055f,.09f,.11f);
                ExpeditionMapFill(room,fill);
                ExpeditionMapFrame(room,border,here || destination ? (mini ? 1.7f : 2) : 1);
                if (!mini)
                {
                    ExpeditionMapFrame(new Rect(room.x+5,room.y+5,room.width-10,room.height-10),
                        new Color(border.r,border.g,border.b,.28f),1);
                    DrawChartRoomName(s,node.room,room,here,visited,destination);
                }
                if (here)
                {
                    bool large = WorldGraph.FoundryLayout(current) != null;
                    V p = s.Combat.Player.Position;
                    Vector2 dot = room.center+new Vector2(
                        Mathf.Clamp(p.x/(large?11.7f:8.1f),-.95f,.95f)*room.width*.38f,
                        Mathf.Clamp(-p.y/(large?5.7f:3.6f),-.95f,.95f)*room.height*.27f);
                    float size = mini ? 7 : 11;
                    if (mini) ExpeditionMapFill(new Rect(dot.x-size*.5f,dot.y-size*.5f,size,size),Cyan);
                    else if (PlanValvePending(s)) DrawPlanValve(room);
                }
            }
            foreach (var edge in s.Connections)
            {
                if (!PlanDoorVisible(s,edge) || !plan.TrySlot(edge.From,out var slot)) continue;
                var normal = PlanNormal(edge);
                var point = PlanThreshold(DisplayPlanRect(origin,cell,edge.From,slot,mini),edge,normal);
                string type = PlanPassageType(edge,PlanLink(s,plan,edge,slot,out _));
                if (!mini && PlanIrrigationShortcut(edge)) type = "Atajo";
                var target = new Rect(point.x-9+normal.x*8,point.y-9+normal.y*8,18,18);
                if (inPlan && target.Contains(cursor))
                {
                    hoveredDoor = edge;
                    if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
                    {
                        planDoor = edge;
                        Event.current.Use();
                    }
                }
                PaintPlanDoor(point,normal,type,PlanDoorTint(s,edge,objective),
                    NavigationDoorOpen(s,edge),edge==objective,!mini && (edge==planDoor || edge==hoveredDoor),mini);
                if (!mini) DrawChartThreshold(s,plan,edge,point,normal,type,edge == objective);
            }
            if (!mini) DrawPlanPassages(s,plan,viewport.size,origin,cell,objective);
            GUI.EndGroup();
        }

        void DrawChartRoomName(GameSession s, string id, Rect room, bool here, bool visited, bool destination)
        {
            string icon = here ? "⊙" : id == WorldGraph.Passage ? "⌁" : id == StableIds.Bank ? "⁙" :
                id == StableIds.Encounter ? "⌂" : id == StableIds.Beyond ? "≡" : "▫";
            planDetail.normal.textColor = here ? ChartMint : ChartInk;
            GUI.Label(new Rect(room.x,room.y+7,room.width,28),icon,planDetail);
            bool valve = here && PlanValvePending(s);
            var name = here || destination ? planCurrentText : planNodeText;
            name.normal.textColor = here ? new Color(.91f,.97f,.92f) : visited ? text.normal.textColor : ChartInk;
            string label = ChartName(id);
            Rect nameBox = new Rect(room.x+5,room.y+28,room.width-10,here ? 46 : 58);
            if (valve) nameBox = new Rect(room.x+5,room.y+42,room.width-10,34);
            GUI.Label(nameBox,label,name);
            if (here && !valve)
            {
                planDetail.normal.textColor = ChartMint;
                GUI.Label(new Rect(room.x+5,room.yMax-33,room.width-10,25),"Miga está aquí",planDetail);
            }
        }

        void DrawChartThreshold(GameSession s, RoomPlan plan, Connection edge, Vector2 point, Vector2 normal,
            string type, bool next)
        {
            bool open = NavigationDoorOpen(s,edge);
            Color tint = next ? ChartGold : open ? PlanLine : PlanClosed;
            if (type == "Puerta" || PlanServiceLink(edge) && open)
            {
                Vector2 size = normal.x == 0 ? new Vector2(22,7) : new Vector2(7,22);
                Rect door = new Rect(point-size*.5f,size);
                ExpeditionMapFill(door,ChartGround);
                ExpeditionMapFrame(door,tint,1);
            }
            if (next || plan.TrySlot(edge.To,out _) || (edge.Id != "patio.canal" && edge.To != WorldGraph.Grafts)) return;
            string label = normal.x < 0 ? "← "+PlanName(edge.To) : "↑ "+PlanName(edge.To);
            Vector2 end = point+normal*(normal.x < 0 ? 34 : 24);
            if (normal.x < 0) PlanStroke(point+normal*4,end,tint,3);
            planBadgeText.normal.textColor = ChartInk;
            Rect caption = normal.x < 0 ? new Rect(end.x-67,end.y-13,65,26) : new Rect(end.x-97,end.y-23,194,24);
            GUI.Label(caption,label,planBadgeText);
        }

        void DrawPlanPassages(GameSession s, RoomPlan plan, Vector2 area, Vector2 origin, Vector2 cell, Connection objective)
        {
            var focused = hoveredDoor ?? planDoor;
            var occupied = new List<Rect>();
            foreach (var node in plan.Rooms)
                if (PlanKnown(s,node.room)) occupied.Add(DisplayPlanRect(origin,cell,node.room,node.slot,false));
            if (objective != null && plan.TrySlot(objective.From,out var next))
                DrawPlanPassage(s,objective,next,area,origin,cell,PlanLink(s,plan,objective,next,out _),true,
                    focused==objective,occupied);
            foreach (var edge in s.Connections)
            {
                if (edge == objective || edge == focused || edge.From != s.State.Temporary.Space || !PlanDoorVisible(s,edge)) continue;
                if (!plan.TrySlot(edge.From,out var slot)) continue;
                bool straight = PlanLink(s,plan,edge,slot,out _);
                bool important = edge.Id == "regulador.galeria" || PlanValvePending(s) && edge.To == WorldGraph.Beds;
                if (!important && (straight || !plan.TrySlot(edge.To,out _) || !PlanKnown(s,edge.To))) continue;
                DrawPlanPassage(s,edge,slot,area,origin,cell,straight,false,false,occupied);
            }
            if (focused != null && focused != objective && plan.TrySlot(focused.From,out var from))
                DrawPlanPassage(s,focused,from,area,origin,cell,PlanLink(s,plan,focused,from,out _),
                    focused==objective,true,occupied);
        }

        void DrawPlanPassage(GameSession s, Connection edge, Vector2 slot, Vector2 area, Vector2 origin, Vector2 cell,
            bool straight, bool objective, bool focused, List<Rect> occupied)
        {
            Rect room = DisplayPlanRect(origin,cell,edge.From,slot,false);
            Vector2 normal = PlanNormal(edge);
            Vector2 point = PlanThreshold(room,edge,normal);
            bool open = NavigationDoorOpen(s,edge);
            string type = PlanIrrigationShortcut(edge) ? "Atajo" : PlanPassageType(edge,straight);
            string label = "Salida "+PlanDirection(edge).ToLowerInvariant()+" · "+ChartName(edge.To);
            bool feminine = type == "Escalera" || type == "Puerta";
            string state = open ? (feminine ? "Abierta" : "Abierto") : (feminine ? "Cerrada" : "Cerrado");
            string detail = type+" · "+state;
            if (!open && edge.RequiredRoute==WorldGraph.Irrigation) detail += " · falta riego";
            float width = Mathf.Max(planBadgeText.CalcSize(new GUIContent(label)).x,
                planBadgeState.CalcSize(new GUIContent(detail)).x)+18;
            const float height = 47;
            Vector2 center = point+normal*(20+(normal.x!=0 ? width : height)*.5f);
            // A focused ordinary link uses the clear space above the short connector.
            if (straight && normal.x!=0) center = new Vector2(point.x+normal.x*cell.x*.08f,room.yMin-30);
            Rect card = new Rect(Mathf.Clamp(center.x-width*.5f,8,area.x-width-8),
                Mathf.Clamp(center.y-height*.5f,8,area.y-height-8),width,height);
            card = PlacePlanBadge(card,area,occupied);
            occupied.Add(card);
            Color tint = objective ? ChartGold : open ? PlanLine : PlanClosed;
            if (straight && normal.x!=0)
            {
                // Anchor the label to the connector instead of a nearby room outline.
                Vector2 start = point+normal*15;
                var elbow = new Vector2(start.x,card.yMax+5);
                PlanStroke(start,elbow,tint,1);
                float x = Mathf.Clamp(start.x,card.xMin+5,card.xMax-5);
                PlanStroke(elbow,new Vector2(x,elbow.y),tint,1);
                PlanStroke(new Vector2(x,elbow.y),new Vector2(x,card.yMax),tint,1);
            }
            else if (normal.x==0)
            {
                Vector2 start = point+normal*13;
                float end = normal.y<0 ? card.yMax : card.yMin;
                float x = Mathf.Clamp(start.x,card.xMin+5,card.xMax-5);
                var bend = new Vector2(x,start.y);
                if (Mathf.Abs(x-start.x)>.5f) PlanStroke(start,bend,tint,1);
                if ((end-start.y)*normal.y>0) PlanStroke(bend,new Vector2(x,end),tint,1);
            }
            ExpeditionMapFill(card,objective ? new Color(.25f,.17f,.10f) : ChartGround);
            ExpeditionMapFrame(card,tint,focused ? 2 : 1);
            planBadgeText.normal.textColor = objective ? ChartGold : text.normal.textColor;
            planBadgeState.normal.textColor = open ? PlanQuiet : PlanClosed;
            GUI.Label(new Rect(card.x+3,card.y+2,card.width-6,24),label,planBadgeText);
            GUI.Label(new Rect(card.x+3,card.y+25,card.width-6,19),detail,planBadgeState);
        }

        static Rect PlacePlanBadge(Rect preferred, Vector2 area, List<Rect> occupied)
        {
            if (!occupied.Exists(r => r.Overlaps(preferred))) return preferred;
            Rect best = preferred;
            float distance = float.PositiveInfinity;
            foreach (var room in occupied)
            {
                Rect left = preferred, right = preferred;
                left.x = room.xMin-preferred.width-6;
                right.x = room.xMax+6;
                foreach (var candidate in new[]{left,right})
                {
                    float dx = Mathf.Abs(candidate.x-preferred.x);
                    if (dx>=distance || candidate.xMin<8 || candidate.xMax>area.x-8 || occupied.Exists(r => r.Overlaps(candidate))) continue;
                    best = candidate;
                    distance = dx;
                }
            }
            return best;
        }

        void ResetRoomPlan()
        {
            planWorld = false;
            viewedPlan = focusedZone = null;
            planDoor = null;
            hoveredDoor = null;
        }

        static RoomPlan[] DiscoveredPlans(GameSession s) =>
            Array.FindAll(RoomPlans,plan => Array.Exists(plan.Rooms,node => PlanVisited(s,node.room)));

        void TogglePlanWorld(GameSession s)
        {
            planWorld = !planWorld;
            if (planWorld) focusedZone = viewedPlan ?? PlanFor(s.State.Temporary.Space);
        }

        void OpenPlanZone(RoomPlan plan)
        {
            if (plan == null) return;
            viewedPlan = plan;
            planDoor = hoveredDoor = null;
            planWorld = false;
        }

        void HandleRoomPlanInput()
        {
            var input = host.Input;
            var s = host.Session;
            if (input.MapOverview)
            {
                TogglePlanWorld(s);
                return;
            }
            if (input.UIConfirm)
            {
                if (planWorld) OpenPlanZone(focusedZone);
                else SetMap(false);
                return;
            }
            int direction = input.UINext ? 1 : input.UIPrevious ? -1 : 0;
            if (direction == 0) return;
            if (!planWorld)
            {
                if (viewedPlan == null || viewedPlan == PlanFor(s.State.Temporary.Space)) CycleRoomPlan(s,direction);
                return;
            }
            var zones = DiscoveredPlans(s);
            if (zones.Length == 0) return;
            int index = Array.IndexOf(zones,focusedZone);
            focusedZone = zones[index < 0 ? 0 : (index+direction+zones.Length)%zones.Length];
        }

        void CycleRoomPlan(GameSession s, int direction)
        {
            var doors = Array.FindAll(s.Connections, edge => edge.From == s.State.Temporary.Space && PlanDoorVisible(s,edge));
            if (doors.Length == 0) return;
            int index = Array.IndexOf(doors,planDoor);
            planDoor = doors[index<0 ? 0 : (index+direction+doors.Length)%doors.Length];
        }

        void DrawRoomPlan(float width, float height)
        {
            var s = host.Session;
            string current = s.State.Temporary.Space;
            var realPlan = PlanFor(current);
            var plan = viewedPlan ?? realPlan;
            if (plan == null) return;
            PlanStyles();
            var objective = plan == realPlan ? RoomPlanObjective(s) : null;
            hoveredDoor = null;
            ExpeditionMapFill(new Rect(0,0,width,height),new Color(.042f,.068f,.074f));
            var screen = new Rect(50,29,width-100,height-66);
            ExpeditionMapFill(screen,ChartGround);
            ExpeditionMapFrame(screen,new Color(.45f,.41f,.32f),1);
            ExpeditionMapFrame(new Rect(screen.x+8,screen.y+8,screen.width-16,screen.height-16),new Color(.19f,.26f,.26f),1);
            var inset = screen.x+43;
            GUI.Label(new Rect(inset+4,screen.y+27,340,22),planWorld ? "MAPA DEL MUNDO" : "MAPA DE ZONA",planEyebrow);
            GUI.Label(new Rect(inset+3,screen.y+43,screen.width-340,56),planWorld ? "Zonas descubiertas" : plan.Name,planHeading);
            if (DrawPlanControl(screen.xMax-290,screen.y+52,"Tab",planWorld ? "Zona" : "Mundo")) TogglePlanWorld(s);
            if (DrawPlanControl(screen.xMax-140,screen.y+52,"M","Cerrar"))
            {
                SetMap(false);
                return;
            }
            if (!planWorld) plan = viewedPlan ?? realPlan;
            PlanStroke(new Vector2(inset,139),new Vector2(width-inset,139),new Color(.25f,.33f,.32f),1);
            var field = new Rect(inset,157,width-inset*2,height-279);
            DrawChartField(field);
            if (planWorld)
            {
                DrawPlanWorld(s,realPlan,field);
                GUI.Label(new Rect(inset+3,field.yMax+18,440,33),"↑ ↓  Seleccionar    ·    Enter  Acercar",small);
            }
            else
            {
                var span = plan.Max-plan.Min;
                Vector2 cell = new Vector2(Mathf.Min(235,(field.width-140)/(span.x+1)),
                    Mathf.Min(148,(field.height-138)/(span.y+1)));
                DrawRoomPlanGeometry(s,plan,field,cell,false,objective);
                DrawPlanLegend(inset,field.yMax+32);
                if (plan == realPlan && objective == null && !PlanValvePending(s))
                {
                    planDetail.normal.textColor = ChartInk;
                    GUI.Label(new Rect(field.x+15,field.yMax-45,field.width-30,35),s.Objective,planDetail);
                }
            }
            GUI.Label(new Rect(width-inset-400,field.yMax+17,394,33),
                planWorld || plan != realPlan ? "Miga · "+ChartName(current) : PlanValvePending(s) ? "Objetivo · Abrir la válvula" : "",
                planRight);
        }

        bool DrawPlanControl(float x, float y, string key, string action)
        {
            var box = new Rect(x,y,key.Length>1 ? 40 : 31,27);
            var target = new Rect(x,y,116,27);
            bool pressed = GUI.Button(target,GUIContent.none,GUIStyle.none);
            ExpeditionMapFill(box,new Color(.10f,.15f,.16f));
            ExpeditionMapFrame(box,PlanLine,1);
            planBadgeState.normal.textColor = text.normal.textColor;
            GUI.Label(box,key,planBadgeState);
            GUI.Label(new Rect(box.xMax+8,y+1,74,28),action,small);
            return pressed;
        }

        void DrawChartField(Rect field)
        {
            ExpeditionMapFill(field,new Color(.050f,.085f,.091f));
            ExpeditionMapFrame(field,new Color(.22f,.29f,.29f),1);
            if (Event.current.type == EventType.Repaint)
            {
                var dot = new Color(.16f,.22f,.22f);
                for (float x=field.x+25;x<field.xMax-12;x+=26)
                    for (float y=field.y+23;y<field.yMax-8;y+=26)
                        ExpeditionMapFill(new Rect(x,y,1,1),dot);
            }
            planDetail.normal.textColor = ChartInk;
            GUI.Label(new Rect(field.xMax-58,field.y+19,41,30),"N",planDetail);
            GUI.Label(new Rect(field.xMax-58,field.y+42,41,29),"↑",planDetail);
        }

        void DrawPlanLegend(float x, float y)
        {
            ExpeditionMapFill(new Rect(x+5,y-2,16,13),new Color(.11f,.23f,.26f));
            ExpeditionMapFrame(new Rect(x+5,y-2,16,13),ChartMint,2);
            GUI.Label(new Rect(x+29,y-7,125,28),"Sala actual",small);
            ExpeditionMapFrame(new Rect(x+157,y-2,16,13),PlanLine,1);
            GUI.Label(new Rect(x+182,y-7,170,28),"Conocida sin visitar",small);
            PlanStroke(new Vector2(x+354,y+4),new Vector2(x+372,y+4),ChartGold,3);
            GUI.Label(new Rect(x+380,y-7,148,28),"Siguiente paso",small);
        }

        void DrawPlanWorld(GameSession s, RoomPlan actual, Rect field)
        {
            var zones = DiscoveredPlans(s);
            if (zones.Length == 0) return;
            var min = zones[0].WorldSlot;
            var max = min;
            foreach (var zone in zones)
            {
                min = Vector2.Min(min,zone.WorldSlot);
                max = Vector2.Max(max,zone.WorldSlot);
            }
            var cell = new Vector2(Mathf.Min(226,(field.width-100)/(max.x-min.x+1)),132);
            Vector2 origin = field.center-Vector2.Scale((min+max)*.5f,cell)-new Vector2(0,16);
            var cards = new Dictionary<RoomPlan,Rect>();
            foreach (var zone in zones)
            {
                Vector2 size = new Vector2(cell.x*.82f,78);
                cards.Add(zone,new Rect(origin+Vector2.Scale(zone.WorldSlot,cell)-size*.5f,size));
            }
            // A pair of zones may share several doors. One open discovered door keeps its line open.
            var links = new Dictionary<(RoomPlan from, RoomPlan to),bool>();
            foreach (var edge in s.Connections)
            {
                if (!PlanDoorVisible(s,edge)) continue;
                var from = PlanFor(edge.From);
                var to = PlanFor(edge.To);
                if (from == null || to == null || from == to || !cards.ContainsKey(from) || !cards.ContainsKey(to)) continue;
                var pair = Array.IndexOf(RoomPlans,from)<Array.IndexOf(RoomPlans,to) ? (from,to) : (to,from);
                links.TryGetValue(pair,out bool open);
                links[pair] = open || NavigationDoorOpen(s,edge);
            }
            foreach (var link in links)
            {
                Rect from = cards[link.Key.from];
                Rect to = cards[link.Key.to];
                Color color = link.Value ? PlanLine : PlanClosed;
                if (Mathf.Abs(from.center.x-to.center.x)>cell.x*1.5f)
                {
                    float lane = Mathf.Max(from.yMax,to.yMax)+34;
                    Vector2 a = new Vector2(from.center.x,from.yMax);
                    Vector2 b = new Vector2(to.center.x,to.yMax);
                    NavigationLine(a,new Vector2(a.x,lane),color,!link.Value);
                    NavigationLine(new Vector2(a.x,lane),new Vector2(b.x,lane),color,!link.Value);
                    NavigationLine(new Vector2(b.x,lane),b,color,!link.Value);
                }
                else NavigationLine(from.center,to.center,color,!link.Value);
            }
            foreach (var zone in zones)
            {
                var card = cards[zone];
                bool here = zone == actual;
                if (GUI.Button(card,GUIContent.none,GUIStyle.none)) OpenPlanZone(zone);
                ExpeditionMapFill(card,here ? new Color(.11f,.23f,.26f) : new Color(.095f,.15f,.17f));
                ExpeditionMapFrame(card,zone == focusedZone ? ChartGold : here ? ChartMint : PlanLine,zone == focusedZone || here ? 2 : 1);
                planZoneName.normal.textColor = here ? ChartMint : text.normal.textColor;
                GUI.Label(new Rect(card.x+6,card.y+8,card.width-12,here ? 36 : 62),zone.Name,planZoneName);
                if (!here) continue;
                planDetail.normal.textColor = ChartMint;
                GUI.Label(new Rect(card.x+6,card.y+46,card.width-12,26),"⊙  Miga está aquí",planDetail);
            }
        }

        void DrawRoomPlanMini(GameSession s, float width, float top)
        {
            var plan = PlanFor(s.State.Temporary.Space);
            if (plan == null) return;
            PlanStyles();
            var objective = RoomPlanObjective(s);
            var frame = new Rect(width-196,top,180,objective==null ? 108 : 141);
            ExpeditionMapFill(frame,new Color(.028f,.054f,.067f,.85f));
            ExpeditionMapFrame(frame,PlanLine,1);
            DrawRoomPlanGeometry(s,plan,new Rect(frame.x+1,frame.y+1,frame.width-2,106),
                new Vector2(64,50),true,objective);
            if (objective != null)
                GUI.Label(new Rect(frame.x+4,frame.yMax-34,frame.width-8,33),RoomPlanDoorLabel(objective),planMiniObjective);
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
            Panel(box);
            ExpeditionMapFrame(box,objective ? Warm : PlanLine,1);
            GUI.Label(new Rect(box.x+8,box.y+2,box.width-16,25),label,small);
        }
    }
}
