using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        string ecosMapDistrict="";
        void DrawEcosMap(float width,float height){
            var s=host.Session;float left=(width-1250)/2;Panel(new Rect(left,108,1250,height-126));
            if(ecosMapDistrict=="")ecosMapDistrict=ExplorationMapView.District(s.State.Temporary.Space);
            FinalLabel(new Rect(left+20,115,1100,32),(s.FinalCampaign?"Trama y Corazón · ":"Trama y Archivo · ")+WorldGraph.Label(s.State.Temporary.Space),true);
            FinalLabel(new Rect(left+20,150,1200,30),(s.FinalCampaign?"Esquema por distritos · sin escala · ◆ M actual · ● visitada · □ pendiente · línea rayada: bloqueada":"Diagrama por distritos · sin escala ni norte · [M] aquí · [V] visitada · [?] frontera · continua abierta / rayada pendiente"));
            int tab=0;foreach(string district in new[]{"Patio","Lavadero","Fundicion","Vivero","Embalse","Archivo","Corazon"}){
                bool known=Array.Exists(s.Spaces,n=>ExplorationMapView.District(n.Id)==district&&ExplorationMapView.Known(s,n.Id));
                if(!known)continue;if(GUI.Button(new Rect(left+20+tab++*171,188,165,30),(district==ecosMapDistrict?"● ":"")+district))ecosMapDistrict=district;
            }
            var nodes=new Dictionary<string,Rect>();int index=0;
            foreach(var node in s.Spaces)if(ExplorationMapView.District(node.Id)==ecosMapDistrict&&ExplorationMapView.Known(s,node.Id)){nodes[node.Id]=new Rect(left+24+(index%4)*300,244+(index/4)*86,278,68);index++;}
            var foreign=new List<string>();
            foreach(var e in s.Connections)if(!ExplorationMapView.Hidden(e,s)&&nodes.ContainsKey(e.From)&&!nodes.ContainsKey(e.To)&&ExplorationMapView.Known(s,e.To)&&!foreign.Contains(e.To)&&(ExplorationMapView.Visited(s,e.From)||ExplorationMapView.Visited(s,e.To)))foreign.Add(e.To);
            float fw=foreign.Count==0?200:Mathf.Min(278,1200f/foreign.Count-8);
            for(int i=0;i<foreign.Count;i++)nodes[foreign[i]]=new Rect(left+24+i*(fw+8),440,fw,68);
            var seen=new HashSet<string>();var path=ExplorationMapView.ReturnPath(s);
            foreach(var e in s.Connections){
                if(!nodes.ContainsKey(e.From)||!nodes.ContainsKey(e.To)||ExplorationMapView.Hidden(e,s)||!ExplorationMapView.Visited(s,e.From)&&!ExplorationMapView.Visited(s,e.To))continue;
                string key=string.CompareOrdinal(e.From,e.To)<0?e.From+e.To:e.To+e.From;if(!seen.Add(key))continue;
                bool returning=false;for(int j=0;j+1<path.Count;j++)if(path[j]==e.From&&path[j+1]==e.To||path[j]==e.To&&path[j+1]==e.From)returning=true;
                NavigationLine(nodes[e.From].center,nodes[e.To].center,returning?Warm:s.RouteOpen(e)?Cyan:new Color(.65f,.46f,.35f),!s.RouteOpen(e));
            }
            foreach(var pair in nodes){string id=pair.Key;var r=pair.Value;Panel(r);if(s.FinalCampaign){var old=GUI.color;GUI.color=ExplorationMapView.Visited(s,id)?new Color(.36f,.43f,.43f):new Color(.09f,.13f,.16f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}bool here=id==s.State.Temporary.Space;
                if(here){NavigationLine(new Vector2(r.x,r.y),new Vector2(r.xMax,r.y),Cyan,false);NavigationLine(new Vector2(r.x,r.yMax),new Vector2(r.xMax,r.yMax),Cyan,false);}
                FinalLabel(new Rect(r.x+7,r.y+3,r.width-14,26),(s.FinalCampaign?here?"◆ M ":ExplorationMapView.Visited(s,id)?"● ":"□ ":here?"[M] ":ExplorationMapView.Visited(s,id)?"[V] ":"[?] ")+ExplorationMapView.District(id)+(foreign.Contains(id)?" · enlace exterior":""));
                string label=ExplorationMapView.Label(s,id);int dot=label.IndexOf(" · ",StringComparison.Ordinal);if(dot>=0)label=label.Substring(dot+3);FinalLabel(new Rect(r.x+7,r.y+29,r.width-14,38),label);
            }
            FinalLabel(new Rect(left+20,519,1200,33),NavigationReturnHint);
            int row=0;foreach(var e in s.Connections)if(e.From==s.State.Temporary.Space&&!ExplorationMapView.Hidden(e,s)){
                string label=ExplorationMapView.Visited(s,e.To)?WorldGraph.Label(e.To):"Sala conocida sin visitar";
                FinalLabel(new Rect(left+20+(row%3)*405,555+(row/3)*38,397,38),WorldGraph.Direction(e)+" · "+label+" · "+(s.RouteOpen(e)?"ABIERTA":"CERRADA: "+ExplorationMapView.Requirement(e)));row++;
            }
            FinalLabel(new Rect(left+20,height-60,1200,40),"Objetivo actual: "+s.Objective);
            if(GUI.Button(new Rect(left+1115,117,115,31),"Cerrar · M"))SetMap(false);
        }
    }
}
