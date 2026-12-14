using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> patioHidden=new List<SpriteRenderer>();
        readonly List<Tuple<SpriteRenderer,string>> patioDoors=new List<Tuple<SpriteRenderer,string>>();
        const string PatioWorkshopArt = "NoSpark/Renacimiento/PatioTesaC05/";
        SpriteRenderer patioAir,patioHeat,patioWater,patioVent,patioVentGlow;
        bool IllustratedWorkshop => host.Session.ArchiveRun && host.Session.Safe;
        bool patioSupportPending,patioVentSoundPlayed;
        float patioSupportAt=-1;
        const float PatioVentStart=.65f,PatioVentOpen=1.15f,PatioVentSettled=1.9f;
        float PatioSupportElapsed=>patioSupportAt<0?float.PositiveInfinity:clock-patioSupportAt;
        public bool PatioActive {get;private set;}
        public bool PatioAirVisible=>patioAir&&patioAir.enabled;
        public bool PatioHeatVisible=>patioHeat&&patioHeat.enabled;
        public bool PatioWaterVisible=>patioWater&&patioWater.enabled;
        SpriteRenderer PatioLayer(string id,V position,V size,int order)=>Image("T06.1 · "+id,"NoSpark/Renacimiento/PatioT061/"+id,position,size,order);
        void PatioSupportFact(Fact fact)
        {
            if(host.Session.FoundryExpedition&&fact.Kind=="expedition.support.delivered"&&fact.Detail==WorldGraph.TesaRepair)
                patioSupportPending=true;
        }

        void BuildPatio()
        {
            patioHidden.Clear();patioDoors.Clear();patioAir=patioHeat=patioWater=null;
            patioVent=patioVentGlow=null;
            PatioActive=(PatioReview.Selected||FoundryExpeditionReview.Selected)&&(host.Session.Expansion||host.Session.FoundryExpedition)&&host.Session.Safe;
            if(!PatioActive){patioSupportAt=-1;return;}
            // Preserve all original assets and character transforms. Only replace this projection's surfaces.
            foreach(var v in root.GetComponentsInChildren<SpriteRenderer>()){
                string n=v.name;
                bool hide=n.StartsWith("Pieza de cobre",StringComparison.Ordinal)||n=="Conducción de aire"||n=="Luminaria"||n=="Luz cálida"||n=="Banco de reparación"||n=="Cerámica del Patio"||n=="Cuenco de agua"||n.StartsWith("Umbral ·",StringComparison.Ordinal)||n.StartsWith("V05 · conducto",StringComparison.Ordinal)||n.StartsWith("V05 · salida",StringComparison.Ordinal)||n=="Canal de agua · seco"||n=="Boca del canal detenido"||n=="TRAMA · agua útil en Patio";
                if(hide)patioHidden.Add(v);
            }
            foreach(var v in tramaDecor)if(v!=tramaFactMark&&v!=tramaNeedleMark)patioHidden.Add(v);
            if(foundryDuct)patioHidden.Add(foundryDuct);
            floorSurface.sprite=Asset("NoSpark/Renacimiento/PatioT061/suelo");Fit(floorSurface,new V(19,9));
            PatioLayer("galeria",new V(-.28125f,4.0703125f),new V(20,3.984375f),4);
            PatioLayer("bordes",new V(0,-.0625f),new V(22.125f,9.6875f),5);
            var benchPosition = new V(-4.8515625f,1.265625f);
            var benchSize = new V(7.734375f,3.71875f);
            if(IllustratedWorkshop)
            {
                Image("Taller de Tesa · banco y tejidos",PatioWorkshopArt+"taller-detalle",benchPosition,benchSize,6);
                Image("Taller de Tesa · luz de trabajo",PatioWorkshopArt+"luz-banco",new V(-4.421875f,1.65625f),new V(7.96875f,5),8);
            }
            else
            {
                PatioLayer("taller",benchPosition,benchSize,6);
                PatioLayer("luz",new V(-4.421875f,1.65625f),new V(7.96875f,5),7);
            }
            patioAir=IllustratedWorkshop?PatioLayer("aire",new V(-7.58f,1.03f),new V(1.35f,1.20f),7):
                PatioLayer("aire",new V(-4.96875f,1.9453125f),new V(4.6875f,2.734375f),7);
            patioHeat=PatioLayer("calor",new V(-4.34375f,1.6953125f),new V(6.71875f,4.453125f),7);
            patioWater=PatioLayer("agua",new V(1.8125f,2.6875f),new V(6.5625f,1.5625f),7);
            foreach(var solid in host.GetComponentsInChildren<SolidTag>())if(solid.name=="Cobertura norte"||solid.name=="Cobertura sur"){
                var box=solid.GetComponent<BoxCollider2D>();
                PatioLayer("pieza",UnityPhysics.ToDomain(solid.transform.position),new V(box.size.x*solid.transform.lossyScale.x,box.size.y*solid.transform.lossyScale.y),6);
            }
            foreach(var edge in host.Session.Connections)if(edge.From==host.Session.State.Temporary.Space&&!ExplorationMapView.Hidden(edge,host.Session)){
                var v=Image("Umbral del Patio", TramaThreshold("patio","NoSpark/Renacimiento/PatioT061/umbral"), edge.Door,new V(1.5f,.4f),9);
                if(edge.Door.y==0||WorldGraph.ArrivalRoom(edge.To))v.transform.localRotation=Quaternion.Euler(0,0,90);
                patioDoors.Add(Tuple.Create(v,edge.Id));
            }
            if(host.Session.FoundryExpedition)
            {
                var ventPosition=new V(3.9f,3.15f);
                patioVentGlow=Image("Calor de la rejilla","NoSpark/Renacimiento/Art/Menu/spark_glow",ventPosition,new V(1.9f,1.5f),8);
                patioVent=Image("Rejilla de calor del Patio",null,ventPosition,new V(1.15f,1.15f),9);
                // All three frames use the same size and pivot.
                patioVent.sprite=PulsoDetail("vent",0);
                Fit(patioVent,new V(1.15f,1.15f));
                PulsoDetail("vent",1);
                PulsoDetail("vent",2);
                if(patioSupportPending)
                {
                    patioSupportAt=clock+transition;
                    patioVentSoundPlayed=false;
                    patioSupportPending=false;
                }
            }
            TickPatio();
        }
        void TickPatio()
        {
            if(!PatioActive)return;var s=host.Session;
            foreach(var v in patioHidden)if(v)v.enabled=false;
            floorSurface.color=IllustratedWorkshop ? new Color(.78f,.85f,.87f) : Color.white;
            patioAir.enabled=s.State.AirRestored;patioHeat.enabled=s.State.HeatRestored;patioWater.enabled=s.State.WaterRestored;
            if(IllustratedWorkshop)
            {
                patioAir.color=new Color(.79f,.83f,.77f,.56f);
                patioHeat.color=new Color(1f,.88f,.75f,.34f);
            }
            foreach(var pair in patioDoors){var edge=Array.Find(s.Connections,x=>x.Id==pair.Item2);pair.Item1.color=s.RouteOpen(edge)?Color.white:new Color(.70f,.66f,.52f);}
            if(patioVent)TickPatioVent(s.State.TesaSupportRestored,s.Paused);
        }

        void TickPatioVent(bool supportRestored,bool paused)
        {
            float elapsed=PatioSupportElapsed;
            bool warm=supportRestored&&elapsed>=PatioVentStart;
            bool open=warm&&(ReviewProfiles.ReducedMotion||elapsed>=PatioVentOpen);
            int frame=open?2:warm?1:0;
            patioVent.sprite=PulsoDetail("vent",frame);
            patioVent.color=warm?new Color(1,.86f,.65f):new Color(.67f,.73f,.75f);
            patioVentGlow.enabled=warm;
            float glow=warm&&!ReviewProfiles.ReducedMotion&&elapsed<PatioVentSettled
                ?Mathf.Lerp(.53f,.29f,(elapsed-PatioVentStart)/(PatioVentSettled-PatioVentStart)):.29f;
            patioVentGlow.color=new Color(1,.59f,.28f,glow);
            if(warm&&patioSupportAt>=0&&!patioVentSoundPlayed&&!paused)
            {
                patioVentSoundPlayed=true;
                Audio.PatioVentCue();
            }
        }
    }
}
