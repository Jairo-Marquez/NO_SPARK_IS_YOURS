using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        static readonly float[] AtlasMagnifications = { .64f, 1f, 1.35f, 1.8f, 2.4f };
        const int AtlasDefaultMagnification = 1;
        const float AtlasToolsWidth = 192;
        static readonly Color AtlasPaper = new Color(.115f,.167f,.151f);
        static readonly Color AtlasConnector = new Color(.64f,.72f,.65f);
        static readonly Color AtlasCopper = new Color(.67f,.49f,.33f);
        Texture2D atlasGrain, atlasMiga;
        Vector2 atlasCenter, atlasPress;
        RoomPlan atlasPlan;
        string atlasRoom;
        int atlasZoom;
        bool atlasDragging, atlasDragged;
        GUIStyle atlasName, atlasRow, atlasState, atlasTitle, atlasButton;

        void ResetZoneAtlas()
        {
            atlasPlan = null;
            atlasRoom = null;
            atlasZoom = AtlasDefaultMagnification;
            atlasDragging = atlasDragged = false;
        }

        void CenterZoneAtlas()
        {
            var s = host.Session;
            string current = s.State.Temporary.Space;
            var plan = AtlasPlanFor(s,current);
            if (plan == null) return;
            atlasPlan = plan;
            atlasZoom = AtlasDefaultMagnification;
            atlasDragging = false;
            FocusAtlasRoom(plan,current,false);
            if (plan.TrySlot(current,out var slot))
            {
                var room = AtlasRoomRect(Vector2.zero,Vector2.one,current,slot);
                var footprint=s.Combat.Footprint;
                if (footprint != null)
                    atlasCenter=FootprintPlanPoint(room,footprint,s.Combat.Player.Position);
                else
                {
                    var floor=RoomFootprints.Floor(WorldGraph.FoundryLayout(current)!=null);
                    atlasCenter=ExpeditionPlanPoint(room,s.Combat.Player.Position,floor.x*.5f,floor.y*.5f);
                }
            }
        }

        void FocusAtlasRoom(RoomPlan plan, string room, bool center)
        {
            atlasRoom = room;
            planDoor = null;
            if (center && plan.TrySlot(room,out var slot)) atlasCenter = DisplayPlanSlot(room,slot);
        }

        void HandleZoneAtlasInput(GameSession s, RoomPlan plan)
        {
            if (plan == null) return;
            InitializeAtlas(s,plan);
            var input = host.Input;
            atlasZoom = Mathf.Clamp(atlasZoom+input.AtlasZoom,0,AtlasMagnifications.Length-1);
            Vector2 pan = input.AtlasPan;
            atlasCenter += new Vector2(pan.x,-pan.y) * (2.8f*Time.unscaledDeltaTime/AtlasMagnifications[atlasZoom]);
            ClampAtlasCenter(plan);

            int roomDirection = input.UIAdjust;
            if (roomDirection != 0)
            {
                var visited = Array.FindAll(plan.Rooms, node => AtlasVisited(s,node.room));
                int index = Array.FindIndex(visited,node => node.room == atlasRoom);
                if (visited.Length > 0) FocusAtlasRoom(plan,visited[(index+roomDirection+visited.Length)%visited.Length].room,true);
                return;
            }
            int doorDirection = input.UINext ? 1 : input.UIPrevious ? -1 : 0;
            if (doorDirection != 0)
            {
                var doors = AtlasDoors(s,atlasRoom);
                int index = Array.IndexOf(doors,planDoor);
                if (doors.Length > 0)
                    planDoor = doors[index < 0 ? (doorDirection > 0 ? 0 : doors.Length-1)
                        : (index+doorDirection+doors.Length)%doors.Length];
                return;
            }
            if (input.UIConfirm && planDoor != null && AtlasVisited(s,planDoor.To) && plan.TrySlot(planDoor.To,out _))
                FocusAtlasRoom(plan,planDoor.To,true);
        }

        void ClampAtlasCenter(RoomPlan plan)
        {
            atlasCenter.x = Mathf.Clamp(atlasCenter.x,plan.Min.x-.55f,plan.Max.x+.55f);
            atlasCenter.y = Mathf.Clamp(atlasCenter.y,plan.Min.y-.55f,plan.Max.y+.55f);
        }

        Connection[] AtlasDoors(GameSession s, string room) =>
            Array.FindAll(s.Connections,edge => edge.From == room && AtlasDoorHint(s,edge));

        static Rect AtlasRoomRect(Vector2 origin, Vector2 cell, string room, Vector2 slot)
        {
            Vector2 size = Vector2.Scale(cell,new Vector2(.73f,.65f));
            return new Rect(origin+Vector2.Scale(DisplayPlanSlot(room,slot),cell)-size*.5f,size);
        }

        void InitializeAtlas(GameSession s, RoomPlan plan)
        {
            if (atlasPlan == plan) return;
            atlasPlan = plan;
            atlasRoom = s.State.Temporary.Space;
            Vector2 min = new Vector2(float.PositiveInfinity,float.PositiveInfinity), max = -min;
            foreach (var node in plan.Rooms)
            {
                if (!AtlasVisited(s,node.room)) continue;
                Vector2 slot = DisplayPlanSlot(node.room,node.slot);
                min = Vector2.Min(min,slot);
                max = Vector2.Max(max,slot);
            }
            atlasCenter = (min+max)*.5f;
        }

        // An access can be read at an explored room without exposing its far endpoint.
        bool AtlasDoorHint(GameSession s, Connection edge) =>
            AtlasVisited(s,edge.From) && !ExplorationMapView.Hidden(edge,s);

        string AtlasDoorLabel(GameSession s, Connection edge) =>
            PlanDirection(edge)+" · "+(AtlasVisited(s,edge.To) ? ChartName(edge.To) : "Acceso sin explorar");

        string AtlasDoorReading(GameSession s, Connection edge)
        {
            if (AtlasVisited(s,edge.To)) return PlanPassageReading(s,edge);
            switch (ExplorationMapView.Passage(s,edge))
            {
                case ExplorationMapView.PassageState.Conditioned: return "Cerrado · condición pendiente";
                case ExplorationMapView.PassageState.CombatBlocked:
                case ExplorationMapView.PassageState.TemporarilyBlocked: return ExpeditionDoorBlock(s,edge);
                case ExplorationMapView.PassageState.LocalOpen: return PassageAvailableReading(s.ArchiveDoorPrompt(edge));
                default: return "Permiso confirmado";
            }
        }

        void AtlasStyles()
        {
            if (atlasName != null) return;
            var serif = planHeading.font;
            atlasName = new GUIStyle(planNodeText) { fontStyle = FontStyle.Bold, font = serif };
            atlasRow = new GUIStyle(small) { fontSize = 15, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            atlasState = new GUIStyle(atlasRow) { fontSize = 13 };
            atlasTitle = new GUIStyle(title) { font = serif, fontSize = 22, wordWrap = true, alignment = TextAnchor.MiddleLeft };
            atlasButton = new GUIStyle(atlasRow) { alignment = TextAnchor.MiddleCenter };
            planZoneName.font = serif;
            const string resource = "NoSpark/Renacimiento/CartografiaP12/";
            atlasGrain = Resources.Load<Texture2D>(resource+"trama-papel");
            atlasMiga = Resources.Load<Texture2D>(resource+"miga-sello");
        }

        void DrawAtlasMiga(Vector2 point)
        {
            if (atlasMiga)
                GUI.DrawTexture(new Rect(point.x-15,point.y-15,30,30),atlasMiga);
            else
                PlanDiamond(point,9,3,ChartMint);
        }

        static void AtlasDashedStroke(Vector2 start, Vector2 end, Color color)
        {
            Vector2 delta = end-start;
            float length = delta.magnitude;
            Vector2 direction = delta.normalized;
            for (float d=0;d<length;d+=10)
                PlanStroke(start+direction*d,start+direction*Mathf.Min(d+5,length),color,2);
        }

        void PaintAtlasPage(Rect rect, bool overview)
        {
            PaintAtlasSurface(rect,overview ? new Color(.124f,.099f,.077f) : new Color(.071f,.119f,.111f));
            Color rim = overview ? AtlasCopper : new Color(.39f,.56f,.50f);
            ExpeditionMapFrame(rect,rim,1);
            ExpeditionMapFrame(new Rect(rect.x+7,rect.y+7,rect.width-14,rect.height-14),
                new Color(rim.r,rim.g,rim.b,.39f),1);
            DrawAtlasCorner(new Vector2(rect.x+13,rect.y+13),new Vector2(1,1),rim);
            DrawAtlasCorner(new Vector2(rect.xMax-13,rect.y+13),new Vector2(-1,1),rim);
            DrawAtlasCorner(new Vector2(rect.x+13,rect.yMax-13),new Vector2(1,-1),rim);
            DrawAtlasCorner(new Vector2(rect.xMax-13,rect.yMax-13),new Vector2(-1,-1),rim);
        }

        static void DrawAtlasCorner(Vector2 point, Vector2 direction, Color ink)
        {
            PlanStroke(point,point+new Vector2(direction.x*19,0),ink,1);
            PlanStroke(point,point+new Vector2(0,direction.y*19),ink,1);
            PlanDiamond(point+direction*5,3,1,ink);
        }

        void PaintAtlasSurface(Rect rect, Color tint)
        {
            ExpeditionMapFill(rect,tint);
            if (!atlasGrain || Event.current.type != EventType.Repaint) return;
            Color old = GUI.color;
            GUI.color = new Color(1,1,1,.43f);
            GUI.DrawTextureWithTexCoords(rect,atlasGrain,new Rect(0,0,rect.width/352,rect.height/352));
            GUI.color = old;
        }

        void DrawAtlasField(Rect field, bool overview)
        {
            var tint = overview ? new Color(.087f,.071f,.057f) : new Color(.045f,.079f,.077f);
            PaintAtlasSurface(field,tint);
            Color ink = overview ? new Color(.30f,.236f,.162f) : new Color(.19f,.29f,.26f);
            ExpeditionMapFrame(field,ink,1);
            if (Event.current.type != EventType.Repaint) return;
            for (float y=field.y+24;y<field.yMax-10;y+=37)
                for (float x=field.x+24;x<field.xMax-10;x+=37)
                    ExpeditionMapFill(new Rect(x,y,1,1),ink);
        }

        void DrawAtlasControls(Rect field, string controls)
        {
            atlasState.normal.textColor = ChartInk;
            GUI.Label(new Rect(field.x+5,field.yMax+40,field.width-10,28),controls,atlasState);
        }

        static Vector2 AtlasBaseCell(RoomPlan plan, float width, float height)
        {
            Vector2 span = plan.Max-plan.Min;
            return new Vector2(Mathf.Min(230,(width-76)/(span.x+1)),Mathf.Min(164,(height-65)/(span.y+1)));
        }

        void DrawZoneAtlas(GameSession s, RoomPlan plan, Rect field, Connection next, string destination,
            (V position, string label, bool active) action)
        {
            const float directoryWidth = 318;
            var atlas = new Rect(field.x,field.y,field.width-directoryWidth-12,field.height);
            var mapField = new Rect(atlas.x+1,atlas.y+1,atlas.width-2,atlas.height-2);
            var directory = new Rect(atlas.xMax+12,field.y,directoryWidth,field.height);
            string current = s.State.Temporary.Space;
            bool here = plan.TrySlot(current,out _);
            var baseCell = AtlasBaseCell(plan,atlas.width,atlas.height);
            InitializeAtlas(s,plan);

            DrawAtlasField(atlas,false);
            Vector2 cell = baseCell*AtlasMagnifications[atlasZoom];
            Vector2 origin = mapField.size*.5f-Vector2.Scale(atlasCenter,cell);
            var rooms = new Dictionary<string,Rect>();
            foreach (var node in plan.Rooms)
                if (AtlasVisited(s,node.room)) rooms.Add(node.room,AtlasRoomRect(origin,cell,node.room,node.slot));
            var guidance = AtlasGuidance(s,here,next,destination);
            GUI.BeginGroup(mapField);
            bool silhouettes = FoundryExpeditionReview.RenacerR05Selected;
            if (silhouettes)
                foreach (var node in plan.Rooms)
                    if (!rooms.ContainsKey(node.room) && !WorldGraph.ArrivalRoom(node.room) && !WorldGraph.RescueRoom(node.room) && !WorldGraph.RescueDepth(node.room))
                    {
                        Vector2 center = origin+Vector2.Scale(node.slot,cell);
                        Vector2 size = Vector2.Scale(cell,new Vector2(.66f,.58f));
                        DrawAtlasSilhouette(new Rect(center-size*.5f,size));
                    }
            DrawAtlasConnections(s,rooms,guidance);
            foreach (var entry in rooms)
                DrawAtlasRoom(s,plan,entry.Key,entry.Value,mapField.size,destination,action);
            DrawAtlasThresholds(s,rooms,guidance);
            if (s.RenacerExpansion)
                foreach (var node in plan.Rooms)
                    if (CombatWorld.RenacerNewRoom(node.room) && (!silhouettes || rooms.ContainsKey(node.room)))
                    {
                        Rect pin = AtlasRoomRect(origin,cell,node.room,node.slot);
                        DrawRenacerNew(new Rect(pin.x+4,pin.yMax-21,56,17));
                    }
            string currentRoom = s.State.Temporary.Space;
            if (rooms.TryGetValue(currentRoom,out var currentRect))
                DrawAtlasMiga(s.Combat.Footprint is RoomFootprint footprint
                    ? FootprintPlanPoint(currentRect,footprint,s.Combat.Player.Position)
                    : PlanPoint(currentRect,currentRoom,s.Combat.Player.Position));
            HandleAtlasPointer(plan,mapField.size,baseCell,rooms);
            GUI.EndGroup();

            DrawAtlasTools(atlas,false);
            DrawAtlasDirectory(s,directory,atlasRoom,current,guidance);
            string guide = AtlasObjective(s,next,action);
            atlasRow.normal.textColor = action.active || next != null || ExplorationMapView.DispatchChoices(s) ? ChartGold : ChartInk;
            GUI.Label(new Rect(field.x+5,field.yMax+8,field.width-10,27),guide,atlasRow);
            DrawAtlasControls(field,host.Input.Gamepad
                ? "LB / RB  Zoom   ·   Stick izquierdo  Mover   ·   Y  Centrar   ·   Cruceta  Sala / salida   ·   A  Ver acceso visitado"
                : "Rueda / + −  Zoom   ·   Arrastra / WASD  Mover   ·   C  Centrar   ·   ← →  Sala   ·   ↑ ↓  Salida   ·   Enter  Ver acceso visitado");
        }

        static void DrawAtlasSilhouette(Rect rect)
        {
            ExpeditionMapFill(rect,new Color(.047f,.064f,.061f));
            ExpeditionMapFrame(rect,new Color(.15f,.21f,.18f),1);
        }

        string AtlasObjective(GameSession s, Connection next, (V position, string label, bool active) action)
        {
            string prefix = s.ClosingEdition && s.State.ExpeditionCount>0 ? s.WorksProgress+" · " : "";
            if (action.active) return prefix+action.label;
            if (ExplorationMapView.DispatchChoices(s)) return "Rutas del reparto · accesos Este y Norte";
            if (next != null) return (prefix.Length>0 ? prefix : "Siguiente salida · ")+AtlasDoorLabel(s,next);
            if (!s.Calm && !s.Combat.Completed) return "Objetivo local · Despeja la sala";
            return action.label ?? (prefix.Length>0 ? s.WorksProgress : string.Empty);
        }

        void DrawAtlasTools(Rect atlas, bool overview)
        {
            var top = new Rect(atlas.x+8,atlas.y+8,AtlasToolsWidth,29);
            ExpeditionMapFill(top,ChartGround);
            ExpeditionMapFrame(top,PlanLine,1);
            atlasButton.normal.textColor = text.normal.textColor;
            int zoom = overview ? worldZoom : atlasZoom;
            if (GUI.Button(new Rect(top.x,top.y,29,29),"−",atlasButton)) zoom--;
            if (GUI.Button(new Rect(top.x+30,top.y,29,29),"+",atlasButton)) zoom++;
            zoom = Mathf.Clamp(zoom,0,AtlasMagnifications.Length-1);
            if (overview) SetWorldZoom(zoom);
            else atlasZoom = zoom;
            if (GUI.Button(new Rect(top.x+60,top.y,AtlasToolsWidth-60,29),"Centrar en Miga",atlasButton))
            {
                if (overview) CenterPlanWorld(AtlasPlanFor(host.Session,host.Session.State.Temporary.Space));
                else CenterZoneAtlas();
            }
            atlasState.normal.textColor = ChartInk;
            string scale = Mathf.RoundToInt(AtlasMagnifications[zoom]*100)+" %";
            var compass = new Rect(atlas.xMax-77,atlas.y+9,67,24);
            ExpeditionMapFill(compass,ChartGround);
            GUI.Label(compass,"↑ N   "+scale,atlasState);
        }

        void HandleAtlasPointer(RoomPlan plan, Vector2 size, Vector2 baseCell,
            Dictionary<string,Rect> rooms)
        {
            var evt = Event.current;
            Vector2 point = evt.mousePosition;
            var area = new Rect(Vector2.zero,size);
            if (evt.type == EventType.ScrollWheel && area.Contains(point))
            {
                int next = Mathf.Clamp(atlasZoom+(evt.delta.y<0 ? 1 : -1),0,AtlasMagnifications.Length-1);
                var delta = point-size*.5f;
                float move = 1f/AtlasMagnifications[atlasZoom]-1f/AtlasMagnifications[next];
                atlasCenter += new Vector2(delta.x/baseCell.x,delta.y/baseCell.y)*move;
                atlasZoom = next;
                ClampAtlasCenter(plan);
                evt.Use();
            }
            else if (evt.type == EventType.MouseDown && evt.button == 0 && area.Contains(point)
                && !new Rect(7,7,AtlasToolsWidth,29).Contains(point))
            {
                atlasPress = point;
                atlasDragging = true;
                atlasDragged = false;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && atlasDragging)
            {
                if ((point-atlasPress).sqrMagnitude>16) atlasDragged = true;
                if (atlasDragged)
                {
                    atlasCenter -= new Vector2(evt.delta.x/baseCell.x,evt.delta.y/baseCell.y)/AtlasMagnifications[atlasZoom];
                    ClampAtlasCenter(plan);
                }
                evt.Use();
            }
            else if (evt.rawType == EventType.MouseUp && atlasDragging)
            {
                atlasDragging = false;
                if (!atlasDragged && area.Contains(point))
                    foreach (var room in rooms)
                        if (room.Value.Contains(point)) { FocusAtlasRoom(plan,room.Key,false); break; }
                evt.Use();
            }
        }

        HashSet<Connection> AtlasGuidance(GameSession s, bool inActualZone, Connection next, string destination)
        {
            var guidance = new HashSet<Connection>();
            if (!inActualZone || destination == null) return guidance;
            string current = s.State.Temporary.Space;
            bool alternatives = ExplorationMapView.DispatchChoices(s);
            foreach (var edge in s.Connections)
            {
                if (edge.From != current || !PlanUsefulExit(s,edge,next) || !AtlasDoorHint(s,edge)) continue;
                guidance.Add(edge);
                if (edge.To == destination) continue;
                if (alternatives)
                {
                    var covered = Array.Find(s.Connections,e => e.Id == WorldGraph.DispatchCovered);
                    if (covered != null && covered.From == edge.To && AtlasPassageKnown(s,covered) && s.RouteOpen(covered))
                        guidance.Add(covered);
                }
                else if (AtlasVisited(s,destination))
                    AddAtlasContinuation(s,edge.To,destination,guidance);
            }
            return guidance;
        }

        void AddAtlasContinuation(GameSession s, string start, string destination, HashSet<Connection> guidance)
        {
            if (!AtlasVisited(s,start)) return;
            var previous = new Dictionary<string,Connection> { {start,null}, {s.State.Temporary.Space,null} };
            var pending = new Queue<string>();
            pending.Enqueue(start);
            while (pending.Count > 0 && !previous.ContainsKey(destination))
            {
                string room = pending.Dequeue();
                foreach (var edge in s.Connections)
                {
                    if (edge.From != room || previous.ContainsKey(edge.To) || !AtlasPassageKnown(s,edge) || !s.RouteOpen(edge))
                        continue;
                    previous.Add(edge.To,edge);
                    pending.Enqueue(edge.To);
                }
            }
            if (!previous.ContainsKey(destination)) return;
            for (string room=destination; previous[room]!=null; room=previous[room].From)
                guidance.Add(previous[room]);
        }

        void DrawAtlasConnections(GameSession s, Dictionary<string,Rect> rooms, HashSet<Connection> guidance)
        {
            var drawn = new HashSet<Connection>();
            foreach (var edge in s.Connections)
            {
                if (!AtlasDoorHint(s,edge) || !rooms.TryGetValue(edge.From,out var from)) continue;
                var reverse = PlanReverse(s,edge);
                if (drawn.Contains(edge)) continue;
                drawn.Add(edge);
                bool reverseKnown = reverse != null && AtlasPassageKnown(s,reverse);
                if (reverseKnown) drawn.Add(reverse);
                Vector2 normal = PlanNormal(edge);
                Vector2 a = PlanThreshold(from,edge,normal);
                Vector2 start = a+normal*10;
                if (FoundryExpeditionReview.RenacerR05Selected && !AtlasVisited(s,edge.To))
                {
                    PlanStroke(a,start,AtlasConnector,1);
                    continue;
                }
                Color tint = guidance.Contains(edge) || reverse!=null && guidance.Contains(reverse) ? ChartGold : AtlasConnector;
                PlanStroke(a,start,tint,2);
                if (!rooms.TryGetValue(edge.To,out var to)) continue;
                if (!reverseKnown)
                {
                    Vector2 target = to.center;
                    PlanStroke(start,target,tint,2);
                    continue;
                }

                Vector2 b = PlanThreshold(to,reverse,PlanNormal(reverse));
                Vector2 end = b+PlanNormal(reverse)*10;
                PlanStroke(end,b,tint,2);
                if ((start-end).sqrMagnitude<.1f) continue;
                if (TryDrawAtlasElbow(start,end,new Vector2(end.x,start.y),rooms,tint) ||
                    TryDrawAtlasElbow(start,end,new Vector2(start.x,end.y),rooms,tint)) continue;
                float middleX = (start.x+end.x)*.5f, middleY = (start.y+end.y)*.5f;
                if (TryDrawAtlasCorridor(start,end,middleX,true,rooms,tint) ||
                    TryDrawAtlasCorridor(start,end,middleY,false,rooms,tint)) continue;

                // A lateral access or a shortcut can face away from the other room.
                bool routed = false;
                foreach (var room in rooms.Values)
                    if (TryDrawAtlasCorridor(start,end,room.xMin-17,true,rooms,tint) ||
                        TryDrawAtlasCorridor(start,end,room.xMax+17,true,rooms,tint) ||
                        TryDrawAtlasCorridor(start,end,room.yMin-17,false,rooms,tint) ||
                        TryDrawAtlasCorridor(start,end,room.yMax+17,false,rooms,tint)) { routed = true; break; }
                if (!routed) AtlasDashedStroke(start,end,tint);
            }
        }

        static bool TryDrawAtlasElbow(Vector2 start, Vector2 end, Vector2 elbow,
            Dictionary<string,Rect> rooms, Color tint)
        {
            if (!AtlasSegmentClear(start,elbow,rooms) || !AtlasSegmentClear(elbow,end,rooms)) return false;
            PlanStroke(start,elbow,tint,2);
            PlanStroke(elbow,end,tint,2);
            return true;
        }

        static bool TryDrawAtlasCorridor(Vector2 start, Vector2 end, float lane, bool vertical,
            Dictionary<string,Rect> rooms, Color tint)
        {
            var first = vertical ? new Vector2(lane,start.y) : new Vector2(start.x,lane);
            var last = vertical ? new Vector2(lane,end.y) : new Vector2(end.x,lane);
            if (!AtlasSegmentClear(start,first,rooms) || !AtlasSegmentClear(first,last,rooms) ||
                !AtlasSegmentClear(last,end,rooms)) return false;
            PlanStroke(start,first,tint,2);
            PlanStroke(first,last,tint,2);
            PlanStroke(last,end,tint,2);
            return true;
        }

        static bool AtlasSegmentClear(Vector2 a, Vector2 b, Dictionary<string,Rect> rooms)
        {
            var segment = Rect.MinMaxRect(Mathf.Min(a.x,b.x)-1,Mathf.Min(a.y,b.y)-1,
                Mathf.Max(a.x,b.x)+1,Mathf.Max(a.y,b.y)+1);
            foreach (var room in rooms.Values)
                if (segment.Overlaps(room)) return false;
            return true;
        }

        void DrawAtlasRoom(GameSession s, RoomPlan plan, string id, Rect room, Vector2 fieldSize, string destination,
            (V position, string label, bool active) action)
        {
            bool current = id == s.State.Temporary.Space;
            bool goal = destination == id;
            Color outline = current ? ChartMint : goal ? ChartGold : plan.Accent;
            Color fill = current ? new Color(.12f,.27f,.26f) :
                Color.Lerp(AtlasPaper,plan.Accent,.16f);
            var footprint = (s.ExpandedRescue ? WorldGraph.ExpandedRescueFootprint(id) : s.RescueActive ? WorldGraph.RescueFootprint(id) : null) ?? WorldGraph.ArchiveFootprint(id) ?? WorldGraph.WindFootprint(id) ?? WorldGraph.CisternFootprint(id) ?? WorldGraph.PathsFootprint(id) ?? WorldGraph.VigiliaFootprint(id) ?? WorldGraph.AtrioFootprint(id) ?? WorldGraph.RefugeFootprint(id);
            if (footprint != null)
                DrawPlanFootprint(room,footprint,fill,outline,id == atlasRoom ? 3 : current||goal ? 2 : 1);
            else
            {
                if (id == atlasRoom)
                    ExpeditionMapFrame(new Rect(room.x-4,room.y-4,room.width+8,room.height+8),PlanQuiet,1);
                ExpeditionMapFill(room,fill);
                ExpeditionMapFrame(room,outline,current||goal ? 2 : 1);
                ExpeditionMapFrame(new Rect(room.x+4,room.y+4,room.width-8,room.height-8),
                    new Color(outline.r,outline.g,outline.b,.40f),1);
            }

            if (s.ArrivalActive && (WorldGraph.ArrivalRoom(id)||WorldGraph.RescueRoom(id)||WorldGraph.RescueDepth(id)) &&
                room.width >= (s.RescueActive?52:68) && room.height >= 28)
            {
                float top=s.RescueActive?room.y-17:room.y+2;
                GUI.Label(new Rect(room.x+5,top,57,19),"NUEVO",planEyebrow);
            }
            if (current)
            {
                if (atlasZoom >= 2 && s.Combat.Room != null)
                    DrawAtlasSolids(s,room);
                DrawPlanAction(room,id,action,false);
                return;
            }
            atlasName.fontSize = atlasZoom == 0 ? 12 : atlasZoom == 1 ? 15 : 18;
            atlasName.normal.textColor = goal ? ChartGold : text.normal.textColor;
            var label = new Rect(room.x+3,room.y+3,room.width-6,room.height-6);
            string name=s.RescueActive ? id switch {
                WorldGraph.ArrivalPassage => "Pasillo", WorldGraph.ArrivalGallery => "Galería",
                WorldGraph.ArrivalWater => "Aljibe", WorldGraph.RescueRefuge => "Refugio",
                WorldGraph.RescueDungeon => "Entrada", WorldGraph.RescueCrossing => "Cruce",
                WorldGraph.RescueCell => "Cámara", _ => ChartName(id)
            } : ChartName(id);
            if (label.xMin>=0 && label.xMax<=fieldSize.x && label.yMin>=0 && label.yMax<=fieldSize.y)
                GUI.Label(label,name,atlasName);
        }

        static void DrawAtlasSolids(GameSession s, Rect room)
        {
            var footprint = s.Combat.Footprint;
            Color solidTint = new Color(.18f,.32f,.28f);
            if (footprint != null)
            {
                foreach (var solid in s.Combat.Room.Solids)
                    ExpeditionMapFill(FootprintPlanBox(room,footprint,solid),solidTint);
                if (s.Combat.ExpeditionCover.kind != ExpeditionCoverKind.None)
                    ExpeditionMapFill(FootprintPlanBox(room,footprint,s.Combat.ExpeditionCover.footprint),solidTint);
                return;
            }
            V size = RoomFootprints.Floor(true);
            foreach (var solid in s.Combat.Room.Solids)
            {
                Vector2 top = ExpeditionPlanPoint(room,new V(solid.xMin,solid.yMax),size.x*.5f,size.y*.5f);
                Vector2 bottom = ExpeditionPlanPoint(room,new V(solid.xMax,solid.yMin),size.x*.5f,size.y*.5f);
                ExpeditionMapFill(Rect.MinMaxRect(top.x,top.y,bottom.x,bottom.y),solidTint);
            }
        }

        void DrawAtlasThresholds(GameSession s, Dictionary<string,Rect> rooms, HashSet<Connection> guidance)
        {
            foreach (var edge in s.Connections)
            {
                if (!AtlasDoorHint(s,edge) || !rooms.TryGetValue(edge.From,out var room)) continue;
                Vector2 normal = PlanNormal(edge);
                Vector2 point = PlanThreshold(room,edge,normal);
                bool links = rooms.ContainsKey(edge.To);
                if (FoundryExpeditionReview.RenacerR05Selected && !AtlasVisited(s,edge.To))
                {
                    var lip = Vector2.Perpendicular(normal)*4;
                    PlanStroke(point-lip,point+lip,AtlasConnector,2);
                    continue;
                }
                PaintPlanDoor(point,normal,PlanPassageType(edge,links),ExplorationMapView.Passage(s,edge),
                    guidance.Contains(edge),edge==planDoor,atlasZoom==0 && edge!=planDoor);
                if (!links && atlasZoom >= 2)
                {
                    Vector2 end = point+normal*19;
                    PlanStroke(point+normal*11,end,PlanLine,1);
                    PlanStroke(end+Vector2.Perpendicular(normal)*4,end-Vector2.Perpendicular(normal)*4,PlanLine,1);
                }
            }
        }

        void DrawAtlasDirectory(GameSession s, Rect panel, string room, string current, HashSet<Connection> guidance)
        {
            PaintAtlasSurface(panel,new Color(.096f,.141f,.126f));
            ExpeditionMapFrame(panel,new Color(.33f,.48f,.42f),1);
            atlasState.normal.textColor = ChartMint;
            GUI.Label(new Rect(panel.x+13,panel.y+9,panel.width-26,20),
                room==current ? "MIGA ESTÁ AQUÍ" : "SALA VISITADA",atlasState);
            atlasTitle.normal.textColor = text.normal.textColor;
            GUI.Label(new Rect(panel.x+13,panel.y+28,panel.width-26,42),ChartName(room),atlasTitle);
            if (room!=current)
                GUI.Label(new Rect(panel.x+13,panel.y+67,panel.width-26,16),"Miga · "+ChartName(current),atlasState);
            PlanStroke(new Vector2(panel.x+13,panel.y+85),new Vector2(panel.xMax-13,panel.y+85),PlanLine,1);
            var exits = AtlasDoors(s,room);
            if (exits.Length == 0)
            {
                atlasRow.normal.textColor = ChartInk;
                GUI.Label(new Rect(panel.x+13,panel.y+96,panel.width-26,37),"Umbrales por descubrir",atlasRow);
                return;
            }
            float y = panel.y+92;
            float height = Mathf.Min(43,(panel.yMax-y-8)/exits.Length);
            foreach (var edge in exits)
            {
                var rect = new Rect(panel.x+8,y,panel.width-16,height-2);
                bool recommended = guidance.Contains(edge);
                bool selected = planDoor==edge;
                var state = ExplorationMapView.Passage(s,edge);
                if (GUI.Button(rect,GUIContent.none,GUIStyle.none)) planDoor = edge;
                if (recommended || selected)
                {
                    ExpeditionMapFill(rect,selected ? new Color(.14f,.23f,.22f) : new Color(.27f,.20f,.11f));
                    ExpeditionMapFrame(rect,selected ? ChartMint : ChartGold,1);
                }
                atlasRow.normal.textColor = recommended ? ChartGold : text.normal.textColor;
                atlasState.normal.textColor = PlanPassageTint(state);
                GUI.Label(new Rect(rect.x+7,rect.y+1,rect.width-14,19),AtlasDoorLabel(s,edge),atlasRow);
                GUI.Label(new Rect(rect.x+7,rect.y+18,rect.width-14,16),AtlasDoorReading(s,edge),atlasState);
                y += height;
            }
        }
    }
}

