using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> evolutionHidden=new List<SpriteRenderer>(),evolutionLights=new List<SpriteRenderer>();
        readonly List<Tuple<Combatant,SpriteRenderer,int>> evolutionWarnings=new List<Tuple<Combatant,SpriteRenderer,int>>();
        SpriteRenderer evolutionDesk,evolutionPerson;Sprite evolutionFloor;V evolutionFloorSize;string evolutionDistrict;float evolutionRead;
        public bool EvolutionArtActive=>host.Session.Evolution;
        public string EvolutionDistrict=>evolutionDistrict;
        string EvolutionDistrictFor(string id){string d=ExplorationMapView.District(id);return d=="La Costura"?"fundicion":d=="Corazon"?"corazon":d=="Fundicion"?"fundicion":d.ToLowerInvariant();}
        SpriteRenderer EvolutionImage(string id,V p,V size,int order)=>Image("EVOLUCIÓN · "+id,"NoSpark/Renacimiento/Evolution/"+id,p,size,order);
        void BuildEvolution(){
            evolutionHidden.Clear();evolutionLights.Clear();evolutionWarnings.Clear();evolutionDesk=evolutionPerson=null;evolutionRead=0;
            var s=host.Session;if(!s.Evolution)return;evolutionDistrict=EvolutionDistrictFor(s.State.Temporary.Space);
            foreach(var r in root.GetComponentsInChildren<SpriteRenderer>()){
                string n=r.name;if(n.StartsWith("Pieza de cobre ·",StringComparison.Ordinal)||n.StartsWith("LATIDO · trama vertical",StringComparison.Ordinal)||n=="Tela del Lavadero"||n=="Conducción de aire"||n=="Luminaria"||n=="Luz cálida")evolutionHidden.Add(r);
            }
            var room=s.Combat.Room;V area=room==null?new V(19,9):new V(26,14);
            evolutionFloor=Asset("NoSpark/Renacimiento/Evolution/floor-"+evolutionDistrict);evolutionFloorSize=area;floorSurface.sprite=evolutionFloor;Fit(floorSurface,area);floorSurface.color=Color.white;
            // Replace visual material only, using the collider's actual dimensions. No decorative collisions.
            foreach(var solid in host.transform.GetComponentsInChildren<SolidTag>()){
                if(solid.name.StartsWith("Costura ·",StringComparison.Ordinal)||solid.name=="Carro"||solid.name.StartsWith("V01 ·",StringComparison.Ordinal)||solid.name.StartsWith("TRAMA ·",StringComparison.Ordinal))continue;
                var b=solid.GetComponent<BoxCollider2D>();EvolutionImage("solid",UnityPhysics.ToDomain(solid.transform.position),new V(solid.transform.lossyScale.x*b.size.x,solid.transform.lossyScale.y*b.size.y),4);
            }
            string prop=evolutionDistrict=="lavadero"||evolutionDistrict=="patio"?"loom":evolutionDistrict=="fundicion"?"kiln":evolutionDistrict=="vivero"?"reeds":evolutionDistrict=="embalse"?"wheel":evolutionDistrict=="archivo"?"cabinet":"relay";
            float y=area.y*.5f-.85f;
            for(int i=0;i<3;i++){
                float x=-area.x*.32f+i*area.x*.32f;
                // Keep authored doors readable; border decoration never occupies a door neighborhood.
                if(Array.Exists(s.Connections,e=>e.From==s.State.Temporary.Space&&V.Distance(e.Door,new V(x,y))<2))continue;
                EvolutionImage("prop-"+prop,new V(x,y),new V(2.2f,1.9f),5);
                var l=Image("EVOLUCIÓN · foco local","NoSpark/Renacimiento/Art/Menu/spark_glow",new V(x,y),new V(2.6f,2.6f),6);evolutionLights.Add(l);
            }
            foreach(var edge in s.Connections)if(edge.From==s.State.Temporary.Space&&edge.Door.y==0)EvolutionImage("prop-arch",edge.Door,new V(1.1f,2.1f),6);
            // Wall-mounted work objects add environmental narrative without presenting false obstacles.
            for(int i=0;i<4;i++){
                V p=new V(-area.x*.5f+.42f,(i-1.5f)*area.y*.18f);
                if(Array.Exists(s.Connections,e=>e.From==s.State.Temporary.Space&&V.Distance(e.Door,p)<1.7f))continue;
                EvolutionImage("prop-"+prop,p,new V(.7f,1.05f),5);
            }
            if(WorldGraph.EvolutionSpace(s.State.Temporary.Space)){
                evolutionDesk=EvolutionImage("prop-relay",GameSession.EvolutionDesk,new V(1.15f,1.15f),8);
                int index=WorldGraph.EvolutionIndex(s.State.Temporary.Space);
                if(index==2||index==4){evolutionPerson=Image("EVOLUCIÓN · habitante",null,GameSession.EvolutionDesk+new V(1.2f,0),new V(1,1),10);evolutionPerson.sprite=index==2?ActorSprite("jun",0):EvolutionSira(0);Fit(evolutionPerson,new V(1.2f,1.2f));}
                if(index==0)for(int i=0;i<3;i++)EvolutionImage("prop-loom",new V(-6+i*5,4.8f),new V(2,1.8f),5);
            }
            foreach(var e in s.Combat.Enemies)if(e.Role==EnemyRole.CrossShuttle||e.Role==EnemyRole.RailKeeper){
                int count=e.Role==EnemyRole.CrossShuttle?4:1;for(int i=0;i<count;i++){var r=Image("EVOLUCIÓN · trayectoria fijada",null,e.Position,new V(12,.08f),9);evolutionWarnings.Add(Tuple.Create(e,r,i));}
            }
            TickEvolution(0);
        }
        void EvolutionFact(Fact f){if(!host.Session.Evolution)return;if(f.Kind=="evolution.message"){finalMessage=f.Detail;finalMessageLeft=14;evolutionRead=2;}if(f.Kind=="evolution.confirmed"){finalMessage="Hallazgo conservado · "+GameSession.EvolutionTexts[Math.Max(0,Array.IndexOf(WorldGraph.EvolutionDiscoveries,f.Detail))];finalMessageLeft=14;}}
        Sprite EvolutionSira(int frame){string key="evolution-sira-"+frame;if(assets.TryGetValue(key,out var s))return s;var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/Ecos/sira");s=Sprite.Create(t,new Rect(frame*724,0,724,724),new Vector2(.5f,.5f),32);transient.Add(s);assets[key]=s;return s;}
        void TickEvolution(float dt){
            var s=host.Session;if(!s.Evolution)return;evolutionRead=Mathf.Max(0,evolutionRead-dt);floorSurface.sprite=evolutionFloor;Fit(floorSurface,evolutionFloorSize);floorSurface.color=Color.white;
            foreach(var r in evolutionHidden)if(r)r.enabled=false;
            bool restored=evolutionDistrict=="patio"||evolutionDistrict=="lavadero"?s.State.AirRestored:evolutionDistrict=="fundicion"?s.State.HeatRestored:evolutionDistrict=="vivero"?s.State.Irrigated:evolutionDistrict=="embalse"?s.State.WaterRestored:evolutionDistrict=="archivo"?s.State.ArchiveRestored:s.State.FinalRestored;
            foreach(var l in evolutionLights)l.color=restored?new Color(1,.75f,.37f,.22f):new Color(.45f,.66f,.7f,.07f);
            if(evolutionDesk)evolutionDesk.color=WorldGraph.Has(s.State.Restorations,WorldGraph.EvolutionDiscoveries[WorldGraph.EvolutionIndex(s.State.Temporary.Space)])?new Color(.7f,1,.9f):Color.white;
            if(evolutionPerson&&s.State.Temporary.Space==WorldGraph.Grafts){int f=3+(ReviewProfiles.ReducedMotion?0:(int)(clock/.45f)%3);evolutionPerson.sprite=ActorSprite("jun",f);Fit(evolutionPerson,new V(1.2f,1.2f));}
            if(evolutionPerson&&s.State.Temporary.Space==WorldGraph.Letter){evolutionPerson.sprite=EvolutionSira(ReviewProfiles.ReducedMotion?0:(int)(clock/.8f)%3);Fit(evolutionPerson,new V(1.2f,1.2f));}
            foreach(var item in evolutionWarnings){var e=item.Item1;var r=item.Item2;r.enabled=e.Alive&&e.AttackState==1;if(!r.enabled)continue;V aim=V.Rotate(e.Aim,90*item.Item3);r.transform.position=UnityPhysics.ToUnity(e.Position+aim*6);r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);r.color=new Color(1,.65f,.24f,.35f);}
            if(body&&ActorFrame==0&&!ReviewProfiles.ReducedMotion){body.sprite=ActorSprite("miga",18+(int)(clock/.7f)%2,actorDirection);body.transform.localScale=Vector3.one;}
        }
    }
}
