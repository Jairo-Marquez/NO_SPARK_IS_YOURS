using System;
namespace NoSpark.Renacimiento
{
    public sealed class SpaceDefinition
    {
        public readonly string Id,Label;public readonly bool Encounter;
        public SpaceDefinition(string id,string label,bool encounter=false){Id=id;Label=label;Encounter=encounter;}
    }
    public sealed class Connection
    {
        public readonly string Id,From,To,RequiredRoute;public readonly V Door;
        public readonly V Threshold, Inward;
        public Connection(string id,string from,string to,V door,string route="",RoomFootprint footprint=null)
        {
            Id=id;From=from;To=to;Door=door;RequiredRoute=route;
            (Threshold,Inward)=footprint==null ? (door,V.zero) : footprint.ThresholdAt(door);
        }
    }
    // Authored data only. GameSession owns all decisions and the single simulation.
    public static partial class WorldGraph
    {
        public const string Regulator="world.lavadero.regulator",Passage="world.lavadero.service_passage",Air="world.service.ventilation",East="world.route.east",Shortcuts="world.route.service";
        public static readonly SpaceDefinition[] Spaces={new SpaceDefinition(StableIds.Bank,"Patio del Nudo"),new SpaceDefinition(StableIds.Encounter,"Lavadero · entrada",true),new SpaceDefinition(StableIds.Beyond,"Lavadero · galería"),new SpaceDefinition(Regulator,"Lavadero · ventilación",true),new SpaceDefinition(Passage,"Lavadero · paso de servicio")};
        public static readonly Connection[] Connections={
            new Connection("patio.entrada",StableIds.Bank,StableIds.Encounter,new V(8.1f,0)),new Connection("entrada.patio",StableIds.Encounter,StableIds.Bank,new V(-8.1f,0)),
            new Connection("entrada.galeria",StableIds.Encounter,StableIds.Beyond,new V(8.1f,0),East),new Connection("galeria.entrada",StableIds.Beyond,StableIds.Encounter,new V(-8.1f,0),East),
            new Connection("galeria.regulador",StableIds.Beyond,Regulator,new V(8.1f,0)),new Connection("regulador.galeria",Regulator,StableIds.Beyond,new V(-8.1f,0)),
            new Connection("galeria.paso",StableIds.Beyond,Passage,new V(0,-3.6f),Shortcuts),new Connection("paso.galeria",Passage,StableIds.Beyond,new V(8.1f,0),Shortcuts),
            new Connection("paso.entrada",Passage,StableIds.Encounter,new V(-8.1f,0),Shortcuts),new Connection("entrada.paso",StableIds.Encounter,Passage,new V(0,-3.6f),Shortcuts),
            new Connection("paso.patio",Passage,StableIds.Bank,new V(0,-3.6f),Shortcuts),new Connection("patio.paso",StableIds.Bank,Passage,new V(0,-3.6f),Shortcuts)};
        public static SpaceDefinition Find(string id){foreach(var s in Spaces)if(s.Id==id)return s;foreach(var s in foundrySpaces)if(s.Id==id)return s;foreach(var s in canalSpaces)if(s.Id==id)return s;foreach(var s in expansionSpaces)if(s.Id==id)return s;return ArrivalDefinition(id)??RescueDefinition(id)??RescueDepthDefinition(id)??EcosDefinition(id)??ArchiveDefinition(id)??FinalDefinition(id)??EvolutionDefinition(id)??CosturaDefinition(id)??TesituraDefinition(id)??WindDefinition(id)??CisternDefinition(id)??PathsDefinition(id)??VigiliaDefinition(id)??AtrioDefinition(id)??RefugeDefinition(id);}
        public static Connection Edge(string from,string to){foreach(var c in Connections)if(c.From==from&&c.To==to)return c;return null;}
        public static bool Has(string[] values,string id)=>values!=null&&Array.IndexOf(values,id)>=0;
        public static string[] Add(string[] values,string id){if(Has(values,id))return values;var copy=new string[values.Length+1];Array.Copy(values,copy,values.Length);copy[values.Length]=id;Array.Sort(copy,StringComparer.Ordinal);return copy;}
        public static bool SetValid(string[] values,Func<string,bool> valid){if(values==null)return false;for(int i=0;i<values.Length;i++){if(!valid(values[i]))return false;for(int j=0;j<i;j++)if(values[i]==values[j])return false;}return true;}
        public static string Label(string id)=>Find(id)?.Label??id;
        public static bool Validate()
        {
            if(!SetValid(Array.ConvertAll(Spaces,s=>s.Id),id=>!string.IsNullOrEmpty(id)))return false;
            var ids=Array.ConvertAll(Connections,c=>c.Id);if(!SetValid(ids,id=>!string.IsNullOrEmpty(id)))return false;
            foreach(var c in Connections)if(Find(c.From)==null||Find(c.To)==null||Edge(c.To,c.From)==null||c.RequiredRoute!=""&&c.RequiredRoute!=East&&c.RequiredRoute!=Shortcuts)return false;
            var reached=new[]{StableIds.Bank};for(int i=0;i<Spaces.Length;i++)foreach(var c in Connections)if(Has(reached,c.From))reached=Add(reached,c.To);return reached.Length==Spaces.Length;
        }
    }
}
