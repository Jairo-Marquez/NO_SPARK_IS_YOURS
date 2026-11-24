using System;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        // Positions are presentation only; all connectivity, discovery and locks come from WorldGraph/Session.
        static Vector2 MapPosition(int index)=>index==4?new Vector2(535,405):new Vector2(150+index*255,265);
        static void MapLine(Vector2 from,Vector2 to,Color color,bool dashed)
        {
            var delta=to-from;var matrix=GUI.matrix;Color old=GUI.color;GUI.color=color;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg,from);
            for(float x=0;x<delta.magnitude;x+=dashed?16:delta.magnitude+1)GUI.DrawTexture(new Rect(from.x+x,from.y,dashed?Mathf.Min(8,delta.magnitude-x):delta.magnitude,3),Texture2D.whiteTexture);
            GUI.matrix=matrix;GUI.color=old;
        }
        void DrawWorldMap(float width,float height)
        {
            if(host.Session.Expansion){DrawExpansionMap(width,height);return;}
            if(host.Session.FoundryCampaign){DrawFoundryMap(width,height);return;}
            var s=host.Session;float left=(width-1180)/2;Panel(new Rect(left,155,1180,450));
            GUI.Label(new Rect(left+25,166,1000,42),"Trama del Lavadero · esquema de conexiones",title);
            Func<string,int> index=id=>Array.FindIndex(WorldGraph.Spaces,n=>n.Id==id);
            foreach(var edge in WorldGraph.Connections){
                int a=index(edge.From),b=index(edge.To);if(a>b)continue;
                bool knownA=WorldGraph.Has(s.State.DiscoveredSpaces,edge.From),knownB=WorldGraph.Has(s.State.DiscoveredSpaces,edge.To);
                if(!knownA&&!knownB)continue;
                var from=MapPosition(a)+new Vector2(left,0);var to=MapPosition(b)+new Vector2(left,0);
                MapLine(from,to,s.RouteOpen(edge)?Cyan:Warm,!knownA||!knownB||!s.RouteOpen(edge));
            }
            for(int i=0;i<WorldGraph.Spaces.Length;i++){
                var node=WorldGraph.Spaces[i];bool known=WorldGraph.Has(s.State.DiscoveredSpaces,node.Id);bool current=node.Id==s.State.Temporary.Space;
                Vector2 pos=MapPosition(i)+new Vector2(left,0);var box=new Rect(pos.x-105,pos.y-32,210,86);Panel(box);
                if(current){MapLine(new Vector2(box.x,box.y),new Vector2(box.xMax,box.y),Cyan,false);GUI.Label(new Rect(box.x+8,box.y+4,194,24),"◆ ESTÁS AQUÍ",small);}
                GUI.Label(new Rect(box.x+8,box.y+27,194,30),known?node.Label:"? Sin explorar",small);
                string state=!known?"":node.Id==StableIds.Bank?"Refugio":node.Id==StableIds.Encounter&&s.State.Restored?"Luz restaurada ✓":node.Id==WorldGraph.Regulator&&s.State.AirRestored?"Aire restaurado ✓":WorldGraph.Has(s.State.ClearedSpaces,node.Id)?"Sin amenazas ✓":s.VinculoAdventure&&node.Id==WorldGraph.Regulator?"Regulación · sin amenazas":node.Encounter?"Servicio pendiente":"Tránsito tranquilo";
                GUI.Label(new Rect(box.x+8,box.y+57,194,25),state,small);
            }
            int row=0;foreach(var edge in WorldGraph.Connections)if(edge.From==s.State.Temporary.Space){
                string direction=edge.Door.y<0?"SUR ↓":edge.Door.x<0?"OESTE ←":"ESTE →";
                GUI.Label(new Rect(left+25,480+row++*24,1050,26),direction+" · "+s.DiscoveryLabel(edge.To)+(s.RouteOpen(edge)?" · conexión abierta":" · servicio pendiente"),small);
            }
            GUI.Label(new Rect(left+25,574,920,24),"Línea continua: acceso abierto · discontinua: desconocido o servicio pendiente · M / Select / B: cerrar",small);
            if(GUI.Button(new Rect(left+1045,168,110,32),"Cerrar")){SetMap(false);}
        }
    }
}
