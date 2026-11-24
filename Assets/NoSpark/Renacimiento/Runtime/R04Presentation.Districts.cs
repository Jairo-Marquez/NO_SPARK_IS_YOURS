using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> districtHidden=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> districtGrowth=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> districtThermal=new List<SpriteRenderer>();
        readonly List<Tuple<SpriteRenderer,string>> districtDoors=new List<Tuple<SpriteRenderer,string>>();
        SpriteRenderer districtService;string districtResource,districtKit;
        public bool DistrictActive {get;private set;}
        public bool DistrictServiceVisible=>districtService&&districtService.enabled;
        SpriteRenderer DistrictLayer(string id,V p,V size,int order)=>Image("T06.2 · "+id,"NoSpark/Renacimiento/DistrictsT062/"+id,p,size,order);
        void BuildDistricts()
        {
            districtHidden.Clear();districtGrowth.Clear();districtThermal.Clear();districtDoors.Clear();districtService=null;
            districtResource=DistrictReview.Resource(host.Session.State.Temporary.Space);
            DistrictActive=DistrictReview.Selected&&(host.Session.Expansion||host.Session.FoundryExpedition)&&districtResource!=null;
            if(!DistrictActive)return;districtKit=DistrictReview.Kit(districtResource);
            // Retain actors, machines, exact attack geometry and all critical interaction projections.
            foreach(var v in root.GetComponentsInChildren<SpriteRenderer>()){
                string n=v.name;
                if(n.StartsWith("Pieza de cobre ·",StringComparison.Ordinal)||n.StartsWith("Umbral ·",StringComparison.Ordinal)||n=="Conducción de aire"||n=="Luminaria"||n=="Luz cálida"||n=="Tela del Lavadero"||n=="V07 · cerámica sin cocer"||n=="V07 · conducción térmica"||n=="TRAMA · bancal de cobre"||n=="TRAMA · pilar de cuenca"||n=="TRAMA · canal de servicio")districtHidden.Add(v);
            }
            districtHidden.AddRange(foundryKilns);
            foreach(var v in tramaDecor)if(v!=tramaFactMark&&v!=tramaNeedleMark)districtHidden.Add(v);
            floorSurface.sprite=Asset("NoSpark/Renacimiento/DistrictsT062/"+districtResource+"-suelo");Fit(floorSurface,new V(26,14));
            DistrictLayer(districtResource+"-arquitectura",V.zero,new V(36,20),-12);
            districtService=DistrictLayer(districtResource+"-servicio",V.zero,new V(26,14),-11);
            foreach(var tag in host.GetComponentsInChildren<SolidTag>()){
                if(tag.name=="Carro"||tag.name.StartsWith("V01 ·",StringComparison.Ordinal)||tag.name.StartsWith("TRAMA ·",StringComparison.Ordinal))continue;
                var b=tag.GetComponent<BoxCollider2D>();if(!b||!b.enabled)continue;
                V p=UnityPhysics.ToDomain(tag.transform.position),size=new V(b.size.x*tag.transform.lossyScale.x,b.size.y*tag.transform.lossyScale.y);
                DistrictLayer(districtKit+"-huella",p,size,3);
                // Growth is contained by actual beds, not by new fictitious blocking vegetation.
                if(districtKit=="vivero"&&size.x<15&&size.y<8)districtGrowth.Add(DistrictLayer("vivero-brotes",p,size,3));
                if(districtKit=="fundicion"&&size.x<15&&size.y<8)districtThermal.Add(DistrictLayer("fundicion-brasa",p,size,3));
            }
            foreach(var edge in host.Session.Connections)if(edge.From==host.Session.State.Temporary.Space){
                var v=Image("Umbral del distrito", TramaThreshold(districtKit,"NoSpark/Renacimiento/DistrictsT062/"+districtKit+"-umbral"), edge.Door,new V(1.5f,.4f),host.Session.FoundryExpedition?9:3);
                if(edge.Door.y==0)v.transform.localRotation=Quaternion.Euler(0,0,90);
                districtDoors.Add(Tuple.Create(v,edge.Id));
            }
            TickDistricts();
        }
        void TickDistricts()
        {
            if(!DistrictActive)return;var s=host.Session;
            foreach(var v in districtHidden)if(v)v.enabled=false;
            // Earlier presentation stages can select their own floor each tick; this last projection wins only opt-in.
            floorSurface.sprite=Asset("NoSpark/Renacimiento/DistrictsT062/"+districtResource+"-suelo");Fit(floorSurface,new V(26,14));floorSurface.color=Color.white;
            bool restored=districtKit=="lavadero"?s.State.AirRestored:districtKit=="fundicion"?s.State.HeatRestored:districtKit=="vivero"?s.State.Irrigated:s.State.WaterRestored;
            districtService.enabled=restored;
            // Only an anchored piece of cloth moves. Reduced motion preserves the complete static service cue.
            districtService.transform.localPosition=new Vector3(restored&&districtKit=="lavadero"&&!ReviewProfiles.ReducedMotion?Mathf.Round(Mathf.Sin(clock*1.6f)*2)/32f:0,0,0);
            foreach(var v in districtGrowth)v.enabled=s.State.Irrigated;
            foreach(var v in districtThermal)v.enabled=s.State.HeatRestored;
            foreach(var pair in districtDoors){var e=Array.Find(s.Connections,x=>x.Id==pair.Item2);pair.Item1.color=(s.TramaFoundry?NavigationDoorOpen(s,e):s.RouteOpen(e))?Color.white:new Color(.65f,.47f,.44f);}
        }
    }
}
