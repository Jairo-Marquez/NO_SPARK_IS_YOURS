using System;
using System.Collections.Generic;

namespace NoSpark.Renacimiento
{
    public enum OrientationKind { Main, Optional }

    public sealed class OrientationGoal
    {
        public readonly string Id,Title,Purpose,Destination,Requirement,ReturnToMain;
        public readonly OrientationKind Kind;
        public readonly bool Completed,RouteAvailable,KnownRouteAvailable;
        public readonly string[] Route,KnownRoute;
        public OrientationGoal(string id,OrientationKind kind,string title,string purpose,string destination,string requirement,string returnToMain,bool completed,string[] route,string[] knownRoute)
        {
            Id=id;Kind=kind;Title=title;Purpose=purpose;Destination=destination;Requirement=requirement;ReturnToMain=returnToMain;Completed=completed;Route=route??Array.Empty<string>();KnownRoute=knownRoute??Array.Empty<string>();RouteAvailable=Route.Length>0;KnownRouteAvailable=KnownRoute.Length>0;
        }
        public string DestinationLabel(GameSession session)=>WorldGraph.Has(session.State.DiscoveredSpaces,Destination)||Destination==session.State.Temporary.Space?WorldGraph.Label(Destination):String.Empty;
        public string RouteLabel(GameSession session){List<string> labels=new List<string>();foreach(string id in KnownRoute)labels.Add(WorldGraph.Label(id));return String.Join(Convert.ToChar(47).ToString(),labels.ToArray());}
    }

    public sealed class OrientationSnapshot
    {
        public readonly string CurrentSpace;public readonly OrientationGoal Main,Optional;
        public OrientationSnapshot(string currentSpace,OrientationGoal main,OrientationGoal optional){CurrentSpace=currentSpace;Main=main;Optional=optional;}
        public string NaturalText(GameSession session)=>Main==null?session.Objective:Main.Destination==CurrentSpace?Main.Purpose:Main.Purpose+Convert.ToChar(32)+Main.DestinationLabel(session);
        public string RequestedHelp(GameSession session)=>Main==null?session.Objective:Main.Purpose+Main.DestinationLabel(session);
        public string RouteHelp(GameSession session)=>Main==null?String.Empty:Main.RouteLabel(session);
    }

    public static class NarrativeOrientation
    {
        public static OrientationSnapshot Build(GameSession session)
        {
            if(session==null)throw new ArgumentNullException(nameof(session));
            OrientationGoal main=BuildMain(session);return new OrientationSnapshot(session.State.Temporary.Space,main,BuildOptional(session,main));
        }
        static OrientationGoal BuildMain(GameSession session)
        {
            string current=session.State.Temporary.Space,destination=ChooseDestination(session);if(String.IsNullOrEmpty(destination))destination=current;
            string purpose=session.Objective;if(!session.Calm)purpose=purpose+WorldGraph.Label(current);
            List<string> route=FindRoute(session,current,destination,false),knownRoute=FindRoute(session,current,destination,true);if(destination==current){route=new List<string>{current};knownRoute=new List<string>{current};}
            return new OrientationGoal(destination,OrientationKind.Main,destination==current||WorldGraph.Has(session.State.DiscoveredSpaces,destination)?WorldGraph.Label(destination):session.Objective,purpose,destination,BlockedRequirement(session,destination),String.Empty,session.RouteCompleted&&session.Safe,route.ToArray(),knownRoute.ToArray());
        }
        static string ChooseDestination(GameSession session)
        {
            string current=session.State.Temporary.Space;if(session.RouteCompleted&&session.Safe)return StableIds.Bank;if(!session.Calm)return current;
            if(session.Safe){if(!session.State.Restored)return StableIds.Encounter;if(!session.State.AirRestored)return WorldGraph.Regulator;if(session.FoundryCampaign&&!session.State.HeatRestored)return WorldGraph.FoundryEntry;if(session.Expansion&&!session.State.WaterRestored)return WorldGraph.Distributor;if(session.Expansion&&!session.State.Irrigated)return WorldGraph.Head;if(session.Ecos&&!session.State.ArchiveRestored)return WorldGraph.EchoWorkshop;if(session.FinalCampaign&&!session.State.FinalRestored)return WorldGraph.FinalThreshold;return StableIds.Bank;}
            if(session.State.Temporary.Space==StableIds.Beyond&&!session.State.AirRestored)return WorldGraph.Regulator;return current;
        }
        static OrientationGoal BuildOptional(GameSession session,OrientationGoal main)
        {
            string current=session.State.Temporary.Space;if(!session.Expansion||!WorldGraph.CosturaSpace(current)&&!WorldGraph.Has(session.State.DiscoveredSpaces,WorldGraph.CosturaEntrance))return null;
            List<string> route=FindRoute(session,current,WorldGraph.CosturaEntrance,false),knownRoute=FindRoute(session,current,WorldGraph.CosturaEntrance,true);if(WorldGraph.CosturaSpace(current)){route=new List<string>{current};knownRoute=new List<string>{current};}
            return new OrientationGoal(WorldGraph.CosturaEntrance,OrientationKind.Optional,WorldGraph.Label(WorldGraph.CosturaEntrance),"La Costura opcional: sigue sus usos y vuelve a la trama principal cuando quieras.",WorldGraph.CosturaEntrance,String.Empty,main==null?String.Empty:main.DestinationLabel(session),false,route.ToArray(),knownRoute.ToArray());
        }
        static List<string> FindRoute(GameSession session,string start,string destination,bool knownOnly)
        {
            var queue=new Queue<string>();var previous=new Dictionary<string,string>();queue.Enqueue(start);previous[start]=null;
            while(queue.Count>0){string from=queue.Dequeue();if(from==destination)break;foreach(var edge in session.Connections){if(edge.From!=from||!session.RouteOpen(edge))continue;if(knownOnly&&(!WorldGraph.Has(session.State.DiscoveredSpaces,edge.From)||!WorldGraph.Has(session.State.DiscoveredSpaces,edge.To)))continue;if(previous.ContainsKey(edge.To))continue;previous[edge.To]=from;queue.Enqueue(edge.To);}}
            var path=new List<string>();if(!previous.ContainsKey(destination))return path;for(string id=destination;id!=null;id=previous[id])path.Insert(0,id);return path;
        }
        static string BlockedRequirement(GameSession session,string destination)
        {
            if(destination==session.State.Temporary.Space)return String.Empty;foreach(var edge in session.Connections)if(edge.From==session.State.Temporary.Space&&!session.RouteOpen(edge))return edge.RequiredRoute;return String.Empty;
        }
    }
}
