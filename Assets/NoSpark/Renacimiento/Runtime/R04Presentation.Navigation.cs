using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        bool navigation => NavigationReview.Selected || FaroReview.Selected || FoundryExpeditionReview.Selected;
        bool expeditionOverview;
        public bool NavigationActive => navigation;
        public string NavigationReturnHint => ExplorationMapView.ReturnHint(host.Session);

        public static string DoorContext(GameSession session)
        {
            Connection nearest = null; float distance = 2.1f;
            foreach (var edge in session.Connections)
            {
                if (edge.From != session.State.Temporary.Space || ExplorationMapView.Hidden(edge, session)) continue;
                float d = V.Distance(session.Combat.Player.Position, edge.Door);
                if (d > distance) continue;
                nearest = edge; distance = d;
            }
            if (nearest == null) return string.Empty;
            string destination = session.FoundryExpedition || ExplorationMapView.Visited(session, nearest.To)
                ? session.DoorDestination(nearest) : ExplorationMapView.District(nearest.To);
            string block = session.FoundryExpedition ? ExpeditionDoorBlock(session, nearest)
                : !session.RouteOpen(nearest) ? "Cerrado: " + ExplorationMapView.Requirement(nearest) : string.Empty;
            string dungeon = session.DungeonAccessName(nearest);
            bool prompt = session.ArchiveDoorPrompt(nearest) != ArchivePrompt.None;
            string action = block != "" ? block
                : session.FoundryExpedition && distance >= GameSession.DoorUseRadius ? "Acércate"
                : prompt ? "E / X · abrir aviso"
                : "E / X · cruzar";
            string label = dungeon != null ? WorldGraph.Direction(nearest) + " → Mazmorra · " + dungeon
                : FoundryExpeditionReview.RoomPlanSelected ? RoomPlanDoorLabel(nearest)
                : session.ArchiveRun ? session.ExpeditionDoorLabel(nearest) : WorldGraph.Direction(nearest) + " · " + destination;
            return label + " · " + action;
        }

        static string ExpeditionDoorBlock(GameSession session, Connection edge)
        {
            var block = session.DoorInteractionBlock(edge);
            if (block == DoorAccessBlock.Condition)
            {
                string prerequisite = session.ExpeditionDoorPrerequisite(edge);
                if (prerequisite != null) return "Falta riego. " + prerequisite;
                return "Cerrado: " + (edge.RequiredRoute == WorldGraph.InternalShortcut
                    ? "circuito" : ExplorationMapView.Requirement(edge));
            }
            return block switch
            {
                DoorAccessBlock.Combat => "Despeja la sala",
                DoorAccessBlock.Action => "Espera a terminar la acción",
                DoorAccessBlock.Escort => "Espera a que llegue la niña",
                DoorAccessBlock.Confirmation => "Resuelve el aviso abierto",
                DoorAccessBlock.Inactive => "Paso temporalmente no disponible",
                _ => string.Empty
            };
        }

        // Only the world tint holds its last settled reading during a short action.
        // Never feed this visual state back to interaction, map or prompts.
        readonly HashSet<Connection> litDoors = new HashSet<Connection>();
        int tintGeneration = -1;
        bool tintInCombat;

        internal bool WorldDoorLit(GameSession session, Connection edge)
        {
            if (!session.FoundryExpedition) return session.RouteOpen(edge);
            bool fighting = session.Ending==StoryEnding.Fight || !session.Calm && !session.Combat.Completed;
            if (tintGeneration != session.Generation || (fighting && !tintInCombat))
            {
                litDoors.Clear();
                tintGeneration = session.Generation;
            }
            tintInCombat = fighting;
            var reason = session.DoorInteractionBlock(edge);
            if (reason == DoorAccessBlock.Action)
                return litDoors.Contains(edge) && session.RescueEscortReady(edge);
            if (reason == DoorAccessBlock.None) litDoors.Add(edge);
            else litDoors.Remove(edge);
            return reason == DoorAccessBlock.None;
        }

        internal static bool NavigationDoorOpen(GameSession session, Connection edge) =>
            session.FoundryExpedition ? session.DoorInteractionBlock(edge) == DoorAccessBlock.None : session.RouteOpen(edge);

        static string ExpeditionMapDoorStatus(GameSession session, Connection edge)
        {
            string block = ExpeditionDoorBlock(session, edge);
            if (block != "") return block;
            if (edge.From != session.State.Temporary.Space) return "Permiso confirmado · comprueba al llegar";
            return PassageAvailableReading(session.ArchiveDoorPrompt(edge));
        }

        static string PassageAvailableReading(ArchivePrompt prompt) => prompt switch
        {
            ArchivePrompt.Enter => "Disponible · entrada con confirmación",
            ArchivePrompt.Leave => "Disponible · retirada con confirmación",
            _ => "Disponible"
        };

        static void NavigationLine(Vector2 from, Vector2 to, Color color, bool dashed)
        {
            var delta = to - from; var matrix = GUI.matrix; var previous = GUI.color;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(from.x, from.y, 0), Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg), Vector3.one);
            GUI.color = color;
            for (float x = 0; x < delta.magnitude; x += dashed ? 14 : delta.magnitude + 1)
                GUI.DrawTexture(new Rect(x, 0, dashed ? Mathf.Min(7, delta.magnitude - x) : delta.magnitude, 2), Texture2D.whiteTexture);
            GUI.matrix = matrix; GUI.color = previous;
        }

        Rect NavigationNode(int index, float left) { var p = ExplorationMapView.Slot(index); return new Rect(left + 26 + p.x * 174, 191 + p.y * 85, 158, 64); }

        static string ExpeditionMapLabel(string id)
        {
            if (id == StableIds.Bank) return "Patio del Nudo";
            if (id == StableIds.Encounter) return "Lavadero \u00B7 entrada";
            if (id == StableIds.Beyond) return "Lavadero \u00B7 galer\u00EDa";
            if (id == WorldGraph.Regulator) return "Lavadero \u00B7 ventilaci\u00F3n";
            if (id == WorldGraph.Passage) return "Lavadero \u00B7 paso de servicio";
            if (id == WorldGraph.FoundryEntry) return "Fundici\u00F3n \u00B7 entrada";
            if (id == WorldGraph.FoundryStore) return "Fundici\u00F3n \u00B7 almac\u00E9n";
            if (id == WorldGraph.FoundryPressure) return "Fundici\u00F3n \u00B7 presi\u00F3n";
            if (id == WorldGraph.FoundryOvens) return "Fundici\u00F3n \u00B7 hornos";
            if (id == WorldGraph.FoundryRegulation) return "Fundici\u00F3n \u00B7 regulaci\u00F3n";
            if (id == WorldGraph.FoundryMain) return "Fundici\u00F3n \u00B7 campana";
            return WorldGraph.ArchiveRoom(id)?WorldGraph.ArchiveLabel(id):WorldGraph.Label(id);
        }

        static Vector2 ExpeditionMapSlot(string id)
        {
            switch (id)
            {
                case WorldGraph.EchoTurns: return new Vector2(-6,3);
                case WorldGraph.EchoWorkshop: return new Vector2(-5,3);
                case WorldGraph.EchoDepot: return new Vector2(-4,3);
                case WorldGraph.Canal: return new Vector2(-1, 2);
                case WorldGraph.Delivery: return new Vector2(-3,5);
                case WorldGraph.Beds: return new Vector2(-2,5);
                case WorldGraph.Head: return new Vector2(-1,5);
                case WorldGraph.Grafts: return new Vector2(-3,4);
                case StableIds.Bank: return new Vector2(0, 2);
                case StableIds.Encounter: return new Vector2(1, 2);
                case StableIds.Beyond: return new Vector2(2, 2);
                case WorldGraph.Regulator: return new Vector2(3, 2);
                case WorldGraph.Passage: return new Vector2(1, 3);
                case WorldGraph.FoundryEntry: return new Vector2(2, 1);
                case WorldGraph.FoundryStore: return new Vector2(3, 1);
                case WorldGraph.FoundryPressure: return new Vector2(4, 1);
                case WorldGraph.FoundryOvens: return new Vector2(5, 1);
                case WorldGraph.FoundryRegulation: return new Vector2(6, 1);
                case WorldGraph.FoundryMain: return new Vector2(7, 1);
                case WorldGraph.FirstDeliveryHall: return new Vector2(-3, 7);
                case WorldGraph.FirstDeliveryAntechamber: return new Vector2(-2, 7);
                case WorldGraph.DistributionRoom: return new Vector2(-2, 6);
                case WorldGraph.DispatchWalk: return new Vector2(-4, 5);
                case WorldGraph.DispatchDock: return new Vector2(-1, 6);
                case WorldGraph.ReturnWorkshop: return new Vector2(0,6);
                case WorldGraph.ReturnSluice: return new Vector2(1,6);
                default: throw new ArgumentException("Missing expedition map slot", nameof(id));
            }
        }
        static void ExpeditionMapFill(Rect rect,Color color){Color previous=GUI.color;GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=previous;}
        static void ExpeditionMapFrame(Rect rect,Color color,float size=2){ExpeditionMapFill(new Rect(rect.x,rect.y,rect.width,size),color);ExpeditionMapFill(new Rect(rect.x,rect.yMax-size,rect.width,size),color);ExpeditionMapFill(new Rect(rect.x,rect.y,size,rect.height),color);ExpeditionMapFill(new Rect(rect.xMax-size,rect.y,size,rect.height),color);}
        static void ExpeditionMapBox(Rect rect,bool visited,bool known){ExpeditionMapFill(rect,visited?new Color(.24f,.33f,.34f,.96f):known?new Color(.12f,.18f,.20f,.96f):new Color(.045f,.065f,.075f,.94f));}
        static Vector2 ExpeditionDoorDirection(Connection edge)
        {
            switch (WorldGraph.Direction(edge))
            {
                case "Norte": return Vector2.up * -1;
                case "Sur": return Vector2.up;
                case "Oeste": return Vector2.left;
                default: return Vector2.right;
            }
        }

        internal static bool ExpeditionDoorsAlign(Connection edge, Connection reverse)
        {
            Vector2 direction = ExpeditionDoorDirection(edge);
            return ExpeditionMapSlot(edge.To) - ExpeditionMapSlot(edge.From) == direction &&
                reverse != null && ExpeditionDoorDirection(reverse) == -direction;
        }

        static void DrawExpeditionMapLine(Vector2 from, Vector2 to, Color color, bool dashed = false)
        {
            bool horizontal = from.y == to.y;
            float start = horizontal ? Mathf.Min(from.x, to.x) : Mathf.Min(from.y, to.y);
            float end = horizontal ? Mathf.Max(from.x, to.x) : Mathf.Max(from.y, to.y);
            for (float position = start; position < end; position += dashed ? 14 : end - start)
            {
                float length = dashed ? Mathf.Min(7, end - position) : end - position;
                ExpeditionMapFill(horizontal ? new Rect(position, from.y - 1, length, 2)
                    : new Rect(from.x - 1, position, 2, length), color);
            }
        }

        static void DrawExpeditionElbow(Vector2 from, Vector2 to, Color color, bool dashed)
        {
            Vector2 corner=new Vector2(to.x,from.y);
            DrawExpeditionMapLine(from,corner,color,dashed);
            DrawExpeditionMapLine(corner,to,color,dashed);
        }

        static void DrawExpeditionTurn(Vector2 patio,Vector2 canal,Color color,bool dashed)
        {
            var gap=new Vector2(patio.x-2,patio.y);
            var lowerGap=new Vector2(gap.x,canal.y+5);
            var lowerCanal=new Vector2(canal.x,lowerGap.y);
            DrawExpeditionMapLine(patio,gap,color,dashed);
            DrawExpeditionMapLine(gap,lowerGap,color,dashed);
            DrawExpeditionMapLine(lowerGap,lowerCanal,color,dashed);
            DrawExpeditionMapLine(lowerCanal,canal,color,dashed);
        }

        static string FixedExpeditionDoorCode(string id)
        {
            switch(id)
            {
                case "entrada.paso":case "paso.entrada":return "A2";
                case "patio.canal":case "canal.patio":return "A6";
                case "injertos.servicio":case "injertos.servicio.vuelta":return "A9";
                default:return null;
            }
        }

        static Rect ExpeditionRoomRect(Vector2 center,float size)=>new Rect(center.x-size*.5f,center.y-size*.5f,size,size);
        static readonly float[] ExpeditionMarkerOffsets={0,22,-22,44,-44,66,-66};
        static readonly float[] ExpeditionMarkerDepths={0,-24,20,-44,40};
        static void DrawExpeditionDoorMarker(Vector2 border, Vector2 direction, string label, Color color, GUIStyle style,List<Rect> occupied,Vector2 size)
        {
            Vector2 tip = border + direction * 6;
            DrawExpeditionMapLine(border, tip, color);
            Vector2 tangent=new Vector2(-direction.y,direction.x);
            foreach(float depth in ExpeditionMarkerDepths)
            foreach(float offset in ExpeditionMarkerOffsets)
            {
                Vector2 center=tip+direction*((direction.x==0?8:15)+depth)+tangent*offset;
                var bounds=new Rect(center.x-14,center.y-9,28,18);
                var clearance=new Rect(bounds.x-2,bounds.y-2,bounds.width+4,bounds.height+4);
                if(bounds.x<0||bounds.y<0||bounds.xMax>size.x||bounds.yMax>size.y||
                    occupied.Exists(rect=>rect.Overlaps(clearance)))continue;
                occupied.Add(bounds);
                Vector2 elbow=tip+tangent*offset;
                DrawExpeditionMapLine(tip,elbow,color);
                DrawExpeditionMapLine(elbow,center,color);
                ExpeditionMapFill(bounds,new Color(.047f,.076f,.079f));
                ExpeditionMapFrame(bounds,new Color(color.r,color.g,color.b,.65f),1);
                GUI.Label(bounds,label,style);
                return;
            }
        }

        internal static string ExpeditionMapTitle(GameSession session)
        {
            string room=session.State.Temporary.Space;
            if(session.InsideArchive)return "Casa de las Fichas · salas y salidas";
            if(session.Downstream&&(WorldGraph.ViveroSpace(room)||room==WorldGraph.Grafts))return "Vivero · patios y pasos";
            return session.State.TesaSupportRestored?"Patio · Fundición y Canal":"Fundición · habitaciones y pasos";
        }

        static string ExpeditionLocalZone(string room)
        {
            if (WorldGraph.ReturnSpace(room)) return "La compuerta de retorno";
            if (WorldGraph.DispatchSpace(room)) return "Envío al Embarcadero";
            if (room == WorldGraph.DistributionRoom) return "La mesa de distribución";
            if (WorldGraph.FirstDeliverySpace(room)) return "El primer reparto";
            if (WorldGraph.ArchiveRoom(room)) return WorldGraph.ArchiveName;
            if (WorldGraph.DownstreamSpace(room)) return "Vivero";
            if (room == StableIds.Bank) return "Patio";
            if (room == WorldGraph.Canal) return "Canal";
            return room.StartsWith("world.foundry.", StringComparison.Ordinal) ? "Fundición" : "Lavadero";
        }

        static Vector2 ExpeditionPlanPoint(Rect plan, V position, float halfWidth, float halfHeight) =>
            plan.center + new Vector2(position.x / halfWidth * plan.width * .5f,
                -position.y / halfHeight * plan.height * .5f);

        static void DrawLocalThreshold(Vector2 point, Vector2 normal, Color color, bool open, bool objective)
        {
            Vector2 tangent = new Vector2(-normal.y, normal.x);
            float half = objective ? 15 : 10;
            NavigationLine(point - tangent * half, point + tangent * half, color, false);
            Vector2 tip = point + normal * (objective ? 22 : 12);
            NavigationLine(point, tip, color, !open);
            if (objective)
            {
                NavigationLine(tip, tip - normal * 8 + tangent * 6, color, false);
                NavigationLine(tip, tip - normal * 8 - tangent * 6, color, false);
            }
            else if (!open)
            {
                NavigationLine(tip + new Vector2(-4,-4), tip + new Vector2(4,4), color, false);
                NavigationLine(tip + new Vector2(-4,4), tip + new Vector2(4,-4), color, false);
            }
        }

        Vector2 expeditionExitScroll;

        void DrawExpeditionLocalMap(float width, float height)
        {
            var s = host.Session;
            string room = s.State.Temporary.Space;
            var next = s.ExpeditionNextDoor;
            ExpeditionMapFill(new Rect(12,96,width-24,height-108),new Color(.035f,.052f,.062f,.99f));
            FinalLabel(new Rect(30,105,width-445,36),ExpeditionLocalZone(room)+"  /  mapa local",true);
            if (GUI.Button(new Rect(width-395,106,218,38),"Mapa general  ·  →")) expeditionOverview = true;
            if (GUI.Button(new Rect(width-165,106,135,38),"Cerrar · M")) SetMap(false);

            float split = width * .56f;
            var left = new Rect(30,160,split-45,height-190);
            var right = new Rect(split,160,width-split-30,height-190);
            Panel(left);
            Panel(right);
            var heading = new GUIStyle(title) { fontSize=24 };
            GUI.Label(new Rect(left.x+18,left.y+11,left.width-36,58),s.SpaceLabel(room),heading);
            var plan = new Rect(left.x+52,left.y+101,left.width-104,240);
            bool large = s.Combat.Room != null;
            float halfWidth = large ? 11.7f : 8.1f;
            float halfHeight = large ? 5.7f : 3.6f;
            ExpeditionMapFill(plan,new Color(.098f,.153f,.17f));
            ExpeditionMapFrame(plan,new Color(.31f,.43f,.43f));
            if (large)
            {
                foreach (var solid in s.Combat.Room.Solids)
                {
                    Vector2 corner = ExpeditionPlanPoint(plan,new V(solid.xMin,solid.yMax),halfWidth,halfHeight);
                    Vector2 far = ExpeditionPlanPoint(plan,new V(solid.xMax,solid.yMin),halfWidth,halfHeight);
                    ExpeditionMapFill(new Rect(corner,far-corner),new Color(.219f,.27f,.27f));
                }
            }
            GUI.Label(new Rect(plan.x-29,plan.y-30,28,26),"N ↑",small);
            Vector2 miga = ExpeditionPlanPoint(plan,s.Combat.Player.Position,halfWidth,halfHeight);
            ExpeditionMapFill(new Rect(miga.x-13,miga.y-13,26,26),new Color(.06f,.13f,.16f));
            ExpeditionMapFrame(new Rect(miga.x-13,miga.y-13,26,26),Cyan);
            var center = new GUIStyle(small) { alignment=TextAnchor.MiddleCenter, fontStyle=FontStyle.Bold };
            GUI.Label(new Rect(miga.x-13,miga.y-13,26,26),"M",center);
            GUI.Label(new Rect(plan.x,left.y+371,plan.width,26),next != null ? "M  Miga     →  Siguiente paso     ×  Cerrada" : "M  Miga     ×  Cerrada",small);
            var objectiveStyle = new GUIStyle(text) { fontSize=17, wordWrap=true };
            GUI.Label(new Rect(left.x+18,left.y+410,left.width-36,left.height-412),s.Objective,objectiveStyle);

            GUI.Label(new Rect(right.x+17,right.y+11,right.width-34,32),"Salidas de esta sala",heading);
            var edges = new List<Connection>();
            foreach (var edge in s.Connections)
                if (edge.From == room && !ExplorationMapView.Hidden(edge,s)) edges.Add(edge);
            edges.Sort((a,b) => ReferenceEquals(a,next) ? (ReferenceEquals(b,next) ? 0 : -1)
                : ReferenceEquals(b,next) ? 1 : StringComparer.Ordinal.Compare(a.Id,b.Id));
            var routeStyle = new GUIStyle(text) { fontSize=17, wordWrap=true };
            var statusStyle = new GUIStyle(small) { fontSize=15, wordWrap=true };
            const float rowPadding = 6, gap = 3;
            float rowWidth = right.width-42;
            var rows = new List<(string route,string status,float routeHeight,float statusHeight,Color tint,bool objective)>();
            float rowsHeight = 0;
            foreach (var edge in edges)
            {
                bool objective = ReferenceEquals(edge,next), open = NavigationDoorOpen(s,edge);
                string dispatchHint = GameSession.DispatchRouteHint(edge.Id);
                Color tint = objective || open && edge.Id==WorldGraph.DispatchDirect ? Warm : open ? Cyan : new Color(.69f,.62f,.53f);
                Vector2 normal = ExpeditionDoorDirection(edge);
                DrawLocalThreshold(ExpeditionPlanPoint(plan,edge.Door,halfWidth,halfHeight),normal,tint,open,objective);

                string route = (objective ? "→  " : open ? "    " : "×  ")+s.ExpeditionDoorLabel(edge);
                string status = open && dispatchHint!=null ? dispatchHint : objective ? "Siguiente paso"
                    : !open ? ExpeditionMapDoorStatus(s,edge)
                    : WorldGraph.TransitionKind(edge)+" · "+(ExplorationMapView.Visited(s,edge.To) ? "visitada" : "sin visitar");
                float routeHeight = routeStyle.CalcHeight(new GUIContent(route),rowWidth);
                float statusHeight = statusStyle.CalcHeight(new GUIContent(status),rowWidth);
                rows.Add((route,status,routeHeight,statusHeight,tint,objective));
                rowsHeight += routeHeight+statusHeight+rowPadding+gap;
            }

            var list = new Rect(right.x+12,right.y+52,right.width-24,right.height-62);
            bool scroll = rowsHeight > list.height;
            if (scroll)
                expeditionExitScroll = GUI.BeginScrollView(list,expeditionExitScroll,new Rect(0,0,list.width-19,rowsHeight));
            else expeditionExitScroll = Vector2.zero;
            float top = scroll ? 0 : list.y;
            foreach (var item in rows)
            {
                var row = new Rect(scroll?0:list.x,top,list.width-(scroll?19:0),item.routeHeight+item.statusHeight+rowPadding);
                ExpeditionMapFill(row,item.objective?new Color(.20f,.163f,.103f):new Color(.063f,.101f,.116f));
                ExpeditionMapFill(new Rect(row.x,row.y,3,row.height),item.tint);
                routeStyle.normal.textColor = item.objective ? Warm : text.normal.textColor;
                statusStyle.normal.textColor = item.tint;
                GUI.Label(new Rect(row.x+9,row.y+2,row.width-18,item.routeHeight),item.route,routeStyle);
                GUI.Label(new Rect(row.x+9,row.y+2+item.routeHeight,row.width-18,item.statusHeight),item.status,statusStyle);
                top += row.height+gap;
            }
            if (scroll) GUI.EndScrollView();
        }

        void DrawExpeditionDoorPlates(GameSession s, float width, float height, float scale)
        {
            string room = s.State.Temporary.Space;
            if (room != WorldGraph.Delivery && room != WorldGraph.FoundryMain && !WorldGraph.FirstDeliverySpace(room) && !WorldGraph.DispatchSpace(room) && !WorldGraph.ReturnSpace(room)) return;
            var next = s.ExpeditionNextDoor;
            var plateStyle = new GUIStyle(small) { alignment=TextAnchor.MiddleCenter, fontSize=15, wordWrap=true };
            foreach (var edge in s.Connections)
            {
                if (edge.From != room) continue;
                bool delivery = room == WorldGraph.Delivery;
                if (ExplorationMapView.Hidden(edge,s)) continue;
                string dispatchHint=GameSession.DispatchRouteHint(edge.Id);
                bool dispatchPlate=dispatchHint!=null&&s.RouteOpen(edge)&&
                    (room!=WorldGraph.DispatchDock||s.DispatchComplete);
                if (!dispatchPlate&&(delivery ? edge.Door.y < 5.65f && edge.Id!="fichas.reparto" && edge.Id!=WorldGraph.ReturnShortcut+".vuelta" : !ReferenceEquals(edge,next))) continue;
                string label;
                switch (edge.Id)
                {
                    case WorldGraph.ArchiveEntry: label = s.DoorDestination(edge); break;
                    case WorldGraph.ArchiveShortcutBack:
                        label = s.RouteOpen(edge) ? "Atajo · Cámara de lectura" : "×  Atajo cerrado";
                        break;
                    case "vivero.retorno.vuelta":
                        label = s.RouteOpen(edge) ? "Cabecera" : "×  Cabecera";
                        break;
                    case "vivero.injertos": label = "Taller de injertos"; break;
                    case "fichas.regreso.vuelta":
                        label = s.DistributionReady&&!s.DispatchComplete ? "Al Embarcadero por la Antesala" : s.ExpeditionDoorLabel(edge);
                        break;
                    default: label = dispatchPlate ? dispatchHint : s.ExpeditionDoorLabel(edge); break;
                }
                Vector3 p = host.View.WorldToScreenPoint(UnityPhysics.ToUnity(edge.Door));
                bool highlighted = ReferenceEquals(edge,next);
                float plateWidth = dispatchPlate||edge.Id=="fichas.regreso.vuelta" ? 190 : edge.Id == WorldGraph.ArchiveEntry ? 176 : 160;
                float offset = edge.Id == WorldGraph.ArchiveShortcutBack ? 71 : edge.Id=="fichas.regreso.vuelta" ? 112 : 35;
                bool repartoSouth=edge.Id=="fichas.regreso"||edge.Id=="fichas.reparto";
                float x=p.x/scale+(repartoSouth?112:0);
                float y = height-p.y/scale+(delivery&&edge.Door.y>0 ? offset : -55);
                if(dispatchPlate) y=Mathf.Max(109,y);
                var plate = new Rect(Mathf.Clamp(x-plateWidth*.5f,8,width-plateWidth-8),y,plateWidth,37);
                Panel(plate);
                if (highlighted) ExpeditionMapFrame(plate,Warm);
                plateStyle.normal.textColor = highlighted ? Warm : small.normal.textColor;
                GUI.Label(plate,highlighted ? "→  "+label : label,plateStyle);
            }
        }

        void DrawExpeditionDoorCard(GameSession session,Rect card,string focus,Dictionary<Connection,string> codes)
        {
            Panel(card);
            float x=card.x+12,width=card.width-24;
            var heading=new GUIStyle(title){fontSize=25,wordWrap=true};
            string room=ExpeditionMapLabel(focus);
            float titleHeight=heading.CalcHeight(new GUIContent(room),width)+6;
            GUI.Label(new Rect(x,card.y+8,width,titleHeight),room,heading);
            float top=card.y+8+titleHeight;
            GUI.Label(new Rect(x,top,width,25),"Miga está aquí",small);
            float y=top+29;
            var labelStyle=new GUIStyle(small){fontSize=15,wordWrap=true};
            var statusStyle=new GUIStyle(labelStyle){fontSize=14};
            foreach(var edge in session.Connections)
            {
                if(edge.From!=focus||ExplorationMapView.Hidden(edge,session))continue;
                string destination=ExplorationMapView.Known(session,edge.To)
                    ?(edge.Id==WorldGraph.ArchiveEntry?session.DoorDestination(edge):ExpeditionMapLabel(edge.To))
                    :"Sala conocida sin visitar";
                string code=codes.TryGetValue(edge,out string value)?$" [{value}]":"";
                string route=(GameSession.PatioDoorDirection(edge)??WorldGraph.Direction(edge))+" · "+WorldGraph.TransitionKind(edge)+code+" · "+destination;
                string status=ExpeditionMapDoorStatus(session,edge);
                float routeHeight=labelStyle.CalcHeight(new GUIContent(route),width);
                float statusHeight=statusStyle.CalcHeight(new GUIContent(status),width);
                statusStyle.normal.textColor=NavigationDoorOpen(session,edge)?new Color(.68f,.85f,.80f):Warm;
                GUI.Label(new Rect(x,y,width,routeHeight),route,labelStyle);
                y+=routeHeight;
                GUI.Label(new Rect(x,y,width,statusHeight),status,statusStyle);
                y+=statusHeight+4;
                ExpeditionMapFill(new Rect(x,y,width,1),new Color(.16f,.21f,.21f));
                y+=4;
            }
        }

        void DrawExpeditionMap(float width,float height)
        {
            var s=host.Session;ExpeditionMapFill(new Rect(12,96,width-24,height-96),new Color(.015f,.025f,.03f,.98f));Panel(new Rect(12,96,width-24,height-108));
            string mapTitle=ExpeditionMapTitle(s);
            FinalLabel(new Rect(30,105,width-455,38),mapTitle,true);
            FinalLabel(new Rect(30,149,width-60,30),"Claro: visitada · oscuro: conocida · × puerta cerrada · puerta / giro / escalera / atajo");
            if(s.ArchiveRun&&GUI.Button(new Rect(width-395,106,218,38),"‹  Mapa local  ·  ←"))expeditionOverview=false;
            if(GUI.Button(new Rect(width-165,106,135,38),"Cerrar · M"))SetMap(false);
            float sidebar=Mathf.Min(356,width*.29f);Rect area=new Rect(30,190,width-sidebar-72,height-288),card=new Rect(width-sidebar-24,190,sidebar-6,height-211);ExpeditionMapFill(area,new Color(.025f,.035f,.039f));ExpeditionMapFrame(area,new Color(.16f,.21f,.21f),1);
            var ids=new List<string>();foreach(var space in s.Spaces)if((space.Id!=WorldGraph.Canal||s.State.TesaSupportRestored)&&(!WorldGraph.DownstreamSpace(space.Id)||s.CanalFlowRestored)&&(!WorldGraph.ArchiveRoom(space.Id)||s.State.Irrigated))ids.Add(space.Id);Vector2 min=new Vector2(99,99),max=new Vector2(-99,-99);foreach(string id in ids){Vector2 p=ExpeditionMapSlot(id);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}Vector2 span=max-min+new Vector2(2,2);float cell=Mathf.Min(100,Mathf.Min(area.width/span.x,area.height/span.y)),roomSize=cell*.72f;Vector2 middle=(min+max)*.5f;var positions=new Dictionary<string,Vector2>();foreach(string id in ids)positions[id]=area.size*.5f+(ExpeditionMapSlot(id)-middle)*cell;
            var doorLabels = new Dictionary<Connection, string>();
            var markerSpace=new List<Rect>();
            foreach(var center in positions.Values)markerSpace.Add(ExpeditionRoomRect(center,roomSize));
            var markers=new List<(Vector2 Border,Vector2 Direction,string Label,Color Tint)>();
            GUI.BeginGroup(area);
            var returnPath = ExplorationMapView.ReturnPath(s);
            var seen = new HashSet<Connection>();
            var markerStyle = new GUIStyle(small) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            int nextDoorLabel = 1;
            foreach (var edge in s.Connections)
            {
                if (!positions.TryGetValue(edge.From, out Vector2 from) || !positions.TryGetValue(edge.To, out Vector2 to) ||
                    ExplorationMapView.Hidden(edge, s) || !ExplorationMapView.Known(s, edge.From) || !ExplorationMapView.Known(s, edge.To) ||
                    (!ExplorationMapView.Visited(s, edge.From) && !ExplorationMapView.Visited(s, edge.To)) || !seen.Add(edge)) continue;

                var reverse = Array.Find(s.Connections, e => e.From == edge.To && e.To == edge.From && !ExplorationMapView.Hidden(e, s));
                if (reverse != null) seen.Add(reverse);
                bool returning = false;
                for (int i = 0; i + 1 < returnPath.Count; i++)
                    if ((returnPath[i] == edge.From && returnPath[i + 1] == edge.To) || (returnPath[i] == edge.To && returnPath[i + 1] == edge.From)) returning = true;

                var localEdge = edge.To == s.State.Temporary.Space ? reverse ?? edge : edge;
                bool open = NavigationDoorOpen(s, localEdge);
                Color color = open ? (returning ? Warm : Cyan) : new Color(.57f, .50f, .44f);
                Vector2 direction = ExpeditionDoorDirection(edge);
                Vector2 border = from + direction * (roomSize * .5f);
                if (ExpeditionDoorsAlign(edge, reverse))
                {
                    DrawExpeditionMapLine(border, to - direction * (roomSize * .5f), color, !open);
                    if (!open) GUI.Label(new Rect((from.x + to.x) * .5f - 8, (from.y + to.y) * .5f - 10, 18, 20), "\u00D7", small);
                    continue;
                }

                string kind = WorldGraph.TransitionKind(edge);
                string label=s.ArchiveRun?FixedExpeditionDoorCode(edge.Id):null;
                if(label==null)
                {
                    if(s.ArchiveRun)while(nextDoorLabel==2||nextDoorLabel==6||nextDoorLabel==9)nextDoorLabel++;
                    label=kind.Substring(0,1).ToUpperInvariant()+nextDoorLabel++;
                }
                doorLabels.Add(edge, label);
                markers.Add((border,direction,label,color));
                if (reverse != null)
                {
                    doorLabels.Add(reverse, label);
                    Vector2 exit = ExpeditionDoorDirection(reverse);
                    Vector2 otherBorder=to+exit*(roomSize*.5f);
                    Vector2 first=border+direction*6,second=otherBorder+exit*6;
                    if(edge.Id=="patio.canal"||edge.Id=="canal.patio")
                        DrawExpeditionTurn(edge.From==StableIds.Bank?first:second,edge.From==StableIds.Bank?second:first,color,!open);
                    else DrawExpeditionElbow(first,second,color,!open);
                    markers.Add((otherBorder,exit,label,color));
                }
            }
            foreach(string id in ids){bool visited=ExplorationMapView.Visited(s,id),known=ExplorationMapView.Known(s,id),here=id==s.State.Temporary.Space;Vector2 p=positions[id];Rect rect=new Rect(p.x-roomSize*.5f,p.y-roomSize*.5f,roomSize,roomSize);ExpeditionMapBox(rect,visited,known);ExpeditionMapFrame(rect,here?Cyan:visited?new Color(.8f,.77f,.62f):new Color(.23f,.27f,.27f),here?3:1);string symbol=here?"M":id==WorldGraph.Canal?"C":visited?(id==StableIds.Bank?"B":id==WorldGraph.FoundryMain?"G":id==WorldGraph.Regulator?"S":"\u00B7"):"";var style=new GUIStyle(small){fontSize=Mathf.RoundToInt(Mathf.Clamp(roomSize*.42f,14,28)),alignment=TextAnchor.MiddleCenter};style.normal.textColor=id==WorldGraph.Canal&&!here&&!visited?new Color(.75f,.94f,.91f):here||visited?new Color(.03f,.05f,.05f):Color.gray;GUI.Label(rect,symbol,style);}
            for(int pass=0;pass<2;pass++)
            foreach(var marker in markers)
            {
                if((marker.Label=="A9")!=(pass==0))continue;
                markerStyle.normal.textColor=marker.Tint;
                DrawExpeditionDoorMarker(marker.Border,marker.Direction,marker.Label,marker.Tint,markerStyle,markerSpace,area.size);
            }
            GUI.EndGroup();
            DrawExpeditionDoorCard(s,card,s.State.Temporary.Space,doorLabels);
            if (doorLabels.Count > 0) FinalLabel(new Rect(30,height-88,width-sidebar-60,28),"Cada código identifica los dos bordes del mismo enlace.");
            FinalLabel(new Rect(30,height-62,width-sidebar-60,44),"Objetivo actual: "+s.Objective);
        }
        public void DrawNavigationMap(float width, float height)
        {
            if (FoundryExpeditionReview.Selected)
            {
                if(FoundryExpeditionReview.RoomPlanSelected && host.Session.ArchiveRun)DrawRoomPlan(width,height);
                else if(host.Session.ArchiveRun&&!expeditionOverview)DrawExpeditionLocalMap(width,height);
                else DrawExpeditionMap(width,height);
                return;
            }
            if (FaroReview.Selected && host.Session.Spaces.Length > 21) { DrawOrientationMap(width, height); return; }
            if (host.Session.Ecos) { DrawEcosMap(width, height); return; }
            if (host.Session.Spaces.Length > 21) { DrawOrientationMap(width, height); return; }
            var s = host.Session; float left = (width - 1250) / 2; Panel(new Rect(left, 108, 1250, height - 126));
            FinalLabel(new Rect(left + 20, 115, 1090, 35), "La trama \u00B7 " + ExplorationMapView.District(s.State.Temporary.Space) + " \u00B7 " + WorldGraph.Label(s.State.Temporary.Space), true);
            FinalLabel(new Rect(left + 20, 152, 1200, 30), "Esquema sin escala ni norte \u00B7 [M] aqu\u00ED \u00B7 [V] visitada \u00B7 [?] conocida \u00B7 l\u00EDnea continua abierta / rayada pendiente");
            var route = ExplorationMapView.ReturnPath(s); var seen = new HashSet<string>();
            foreach (var e in s.Connections)
            {
                if (!ExplorationMapView.Known(s, e.From) || !ExplorationMapView.Known(s, e.To) || ExplorationMapView.Hidden(e, s)) continue;
                if (!ExplorationMapView.Visited(s, e.From) && !ExplorationMapView.Visited(s, e.To)) continue;
                string pair = String.CompareOrdinal(e.From, e.To) < 0 ? e.From + "|" + e.To : e.To + "|" + e.From; if (!seen.Add(pair)) continue;
                int a = Array.FindIndex(s.Spaces, x => x.Id == e.From), b = Array.FindIndex(s.Spaces, x => x.Id == e.To); if (a < 0 || b < 0) continue;
                var ar = NavigationNode(a, left); var br = NavigationNode(b, left); bool path = false; for (int j = 0; j + 1 < route.Count; j++) if (route[j] == e.From && route[j + 1] == e.To || route[j] == e.To && route[j + 1] == e.From) path = true;
                var color = path ? new Color(.85f, .73f, .43f) : s.RouteOpen(e) ? new Color(.40f, .64f, .64f) : new Color(.63f, .47f, .39f);
                NavigationLine(ar.center, br.center, color, !s.RouteOpen(e));
            }
            for (int i = 0; i < s.Spaces.Length; i++)
            {
                string id = s.Spaces[i].Id; if (!ExplorationMapView.Known(s, id)) continue; var r = NavigationNode(i, left); bool here = id == s.State.Temporary.Space, visited = ExplorationMapView.Visited(s, id); Panel(r);
                if (here) { NavigationLine(new Vector2(r.x, r.y), new Vector2(r.xMax, r.y), Cyan, false); NavigationLine(new Vector2(r.x, r.yMax), new Vector2(r.xMax, r.yMax), Cyan, false); }
                FinalLabel(new Rect(r.x + 7, r.y + 3, r.width - 14, 23), (here ? "[M] " : visited ? "[V] " : "[?] ") + ExplorationMapView.District(id)); FinalLabel(new Rect(r.x + 7, r.y + 25, r.width - 14, 38), ExplorationMapView.Label(s, id));
            }
            FinalLabel(new Rect(left + 20, 535, 1200, 29), NavigationReturnHint); int k = 0;
            foreach (var e in s.Connections) if (e.From == s.State.Temporary.Space && !ExplorationMapView.Hidden(e, s)) { bool open = s.RouteOpen(e); string label = ExplorationMapView.Visited(s, e.To) ? WorldGraph.Label(e.To) : "Sala conocida sin visitar"; FinalLabel(new Rect(left + 20 + (k % 3) * 405, 568 + (k / 3) * 38, 397, 38), WorldGraph.Direction(e) + " \u00B7 " + label + " \u00B7 " + (open ? "ABIERTA" : "BLOQUEADA: " + ExplorationMapView.Requirement(e))); k++; }
            FinalLabel(new Rect(left + 20, height - 60, 1200, 40), "Objetivo actual: " + s.Objective); if (GUI.Button(new Rect(left + 1115, 117, 115, 31), "Cerrar \u00B7 M")) SetMap(false);
        }

        void DrawOrientationMap(float width, float height)
        {
            var s = host.Session; var orientation = s.Orientation; float left = (width - 1250) / 2; Panel(new Rect(left, 108, 1250, height - 126));
            FinalLabel(new Rect(left + 20, 116, 1200, 34), orientation.Main.Title, true); FinalLabel(new Rect(left + 20, 156, 1200, 56), orientation.RequestedHelp(s)); FinalLabel(new Rect(left + 20, 222, 1200, 34), orientation.Main.KnownRouteAvailable ? orientation.Main.RouteLabel(s) : String.Empty);
            if (orientation.Optional != null) FinalLabel(new Rect(left + 20, 264, 1200, 50), orientation.Optional.Purpose);
            int row = 0; foreach (var edge in s.Connections) if (edge.From == s.State.Temporary.Space && !ExplorationMapView.Hidden(edge, s)) { string status = s.RouteOpen(edge) ? "ABIERTA" : "BLOQUEADA: " + ExplorationMapView.Requirement(edge); FinalLabel(new Rect(left + 20, 330 + row * 36, 1200, 32), s.DiscoveryLabel(edge.To) + " \u00B7 " + status); row++; if (row >= 6) break; }
        }

        void DrawNavigationDoors(float width, float height, float scale)
        {
            var s = host.Session; if (s.Evolution || !navigation || map || bank || s.Paused || s.Defeated || s.FoundryExpedition) return;
            foreach (var e in s.Connections) if (e.From == s.State.Temporary.Space && !ExplorationMapView.Hidden(e, s))
            {
                var point = host.View.WorldToScreenPoint(UnityPhysics.ToUnity(e.Door)); float x = point.x / scale, y = (Screen.height - point.y) / scale; var r = new Rect(Mathf.Clamp(x - 102, 12, width - 216), Mathf.Clamp(y - 31, 122, height - 126), 204, 49); Panel(r);
                string label = ExplorationMapView.Visited(s, e.To) ? WorldGraph.Label(e.To) : ExplorationMapView.District(e.To) + " \u00B7 sin visitar";
                FinalLabel(r, WorldGraph.Direction(e) + " \u00B7 " + label + "\n" + (s.RouteOpen(e) ? "UMBRAL \u00B7 E / X" : "CERRADO \u00B7 " + ExplorationMapView.Requirement(e)));
            }
        }
    }
}
