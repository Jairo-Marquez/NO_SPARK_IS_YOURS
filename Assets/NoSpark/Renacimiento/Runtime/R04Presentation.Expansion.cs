using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> expansionPlants=new List<SpriteRenderer>();
        SpriteRenderer expansionGate,expansionLever,expansionLatch,expansionWater,expansionJun,expansionSecret;
        Sprite[] expansionJunFrames;int expansionView=-1;
        string expansionMessage="";float expansionMessageLeft;
        void ExpansionFact(Fact f){if(!host.Session.Expansion)return;if(f.Kind=="jun.attention"||f.Kind=="infrastructure.channel"||f.Kind=="infrastructure.rejected"||f.Kind=="guardian.opening"){expansionMessage=f.Detail;expansionMessageLeft=7;}}
        void DrawExpansionUI(float width,float height){
            if(!host.Session.Expansion||map||bank||host.Session.Paused)return;
            if(expansionMessageLeft>0){Panel(new Rect(25,height-225,width-50,80));GUI.Label(new Rect(40,height-218,width-80,70),expansionMessage,text);}
        }
        void DrawExpansionMap(float width,float height){
            var s=host.Session;float left=(width-1160)/2;Panel(new Rect(left,150,1160,465));GUI.Label(new Rect(left+20,161,1080,35),"Trama · Vivero y Embalse",title);
            int i=0;foreach(var n in s.Spaces){int col=i/11,row=i%11;i++;GUI.Label(new Rect(left+20+col*370,210+row*29,360,29),(n.Id==s.State.Temporary.Space?"◆ ":"")+s.DiscoveryLabel(n.Id)+(WorldGraph.Has(s.State.ClearedSpaces,n.Id)?" · resuelto":""),small);}
            int r=0;foreach(var e in s.Connections)if(e.From==s.State.Temporary.Space)GUI.Label(new Rect(left+770,210+r++*54,360,50),WorldGraph.Direction(e)+" · "+s.DiscoveryLabel(e.To)+(s.RouteOpen(e)?" · abierta":" · pendiente"),small);
            GUI.Label(new Rect(left+20,560,1080,40),"Agua: "+(s.State.WaterRestored?"distribuida":"pendiente")+" · Vivero: "+(s.State.Irrigated?"riego confirmado":"sin riego")+" · Los encuentros resueltos permanecen.",small);
            if(GUI.Button(new Rect(left+1020,164,115,32),"Cerrar"))SetMap(false);
        }
        SpriteRenderer ExpansionImage(string label,string resource,V pos,V size,int order){return Image("TRAMA · "+label,"NoSpark/Renacimiento/Expansion/"+resource,pos,size,order);}
        void BuildExpansionArt(){
            expansionMessage="";expansionMessageLeft=0;
            expansionPlants.Clear();expansionGate=expansionLever=expansionLatch=expansionWater=expansionJun=expansionSecret=null;expansionView=-1;
            var s=host.Session;if(!s.Expansion)return;string id=s.State.Temporary.Space;
            if(s.Safe){
                if(WorldGraph.Has(s.State.Restorations,WorldGraph.Memory))ExpansionImage("memoria del Desborde","memoria",new V(-7,-2.5f),new V(.8f,1.2f),7);
                if(s.State.Irrigated)ExpansionImage("agua útil en Patio","canal",new V(-3,2.5f),new V(1.5f,.55f),6);
                return;
            }
            if(!WorldGraph.ExpansionSpace(id))return;
            foreach(var v in foundryKilns)v.enabled=false;
            // No identical kiln row in the new districts; machine footprints remain authoritative.
            bool vivero=WorldGraph.ViveroSpace(id);
            floorSurface.sprite=Asset("NoSpark/Renacimiento/Expansion/"+(vivero?"vivero-seco":"embalse-seco"));Fit(floorSurface,new V(26,14));
            bool paintedHead=HasExpeditionPaint(WorldGraph.Head);
            foreach(var tag in host.GetComponentsInChildren<SolidTag>()){
                if (paintedHead && (tag.name=="Cobertura norte" || tag.name=="Cobertura sur" ||
                    tag.name.StartsWith("V07 · pieza ",System.StringComparison.Ordinal) || tag.name==R01Host.ExpeditionCoverName))
                    continue;
                if(tag.name=="Carro"||tag.name.StartsWith("TRAMA · compuerta")||tag.name.StartsWith("V01 ·"))continue;
                var box=tag.GetComponent<BoxCollider2D>();if(!box||!box.enabled)continue;
                var size=new V(tag.transform.lossyScale.x*box.size.x,tag.transform.lossyScale.y*box.size.y);
                var pos=UnityPhysics.ToDomain(tag.transform.position);
                var v=ExpansionImage(vivero?"bancal de cobre":"pilar de cuenca",vivero?"bancal":"pilar",pos,size,5);if(vivero)expansionPlants.Add(v);
            }
            if (!paintedHead)
                expansionWater=ExpansionImage("canal de servicio","canal",new V(0,-5.1f),new V(21,.35f),-10);
            if(id==WorldGraph.Gates||id==WorldGraph.Bridge){
                expansionGate=ExpansionImage("paso de infraestructura","compuerta",new V(9.5f,0),new V(.65f,14),6);
                expansionLever=ExpansionImage("selector de canal","mando",GameSession.ExpansionControl,new V(.8f,.9f),8);
                expansionLatch=ExpansionImage("cierre seguro","mando",GameSession.ExpansionLatch,new V(.65f,.8f),8);
            }
            if(id==WorldGraph.Head)expansionLatch=ExpansionImage("acople cerámico","mando",GameSession.ExpansionLatch,new V(.75f,.85f),8);
            if(id==WorldGraph.Delivery){
                expansionJun=ExpansionImage("Jun, cuidador de semillas","jun",GameSession.JunPosition,new V(1,1),12);
                if(expansionJunFrames==null){var t=Resources.Load<Texture2D>("NoSpark/Renacimiento/Expansion/jun");expansionJunFrames=new Sprite[3];for(int i=0;i<3;i++){expansionJunFrames[i]=Sprite.Create(t,new Rect(i*64,0,64,64),new Vector2(.5f,.5f),32);transient.Add(expansionJunFrames[i]);}}
                expansionJun.sprite=expansionJunFrames[0];Fit(expansionJun,new V(1.25f,1.25f));
                ExpansionImage("sobres pendientes","memoria",new V(-4.3f,2.3f),new V(.8f,.7f),8);
            }
            if(id==WorldGraph.Beds||id==WorldGraph.Gallery||id==WorldGraph.Distributor)expansionSecret=ExpansionImage("pista de mantenimiento","memoria",new V(-7,-4.5f),new V(.65f,.7f),7);
        }
        void TickExpansionArt(){
            var s=host.Session;if(s.Expansion&&!s.Paused)expansionMessageLeft=Mathf.Max(0,expansionMessageLeft-Time.deltaTime);if(!s.Expansion||!WorldGraph.ExpansionSpace(s.State.Temporary.Space))return;
            bool vivero=WorldGraph.ViveroSpace(s.State.Temporary.Space);int state=(vivero?s.State.Irrigated:s.State.WaterRestored)?1:0;
            if(expansionView!=state){expansionView=state;floorSurface.sprite=Asset("NoSpark/Renacimiento/Expansion/"+(vivero?"vivero-":"embalse-")+(state==1?"agua":"seco"));Fit(floorSurface,new V(26,14));}
            floorSurface.color=Color.white;
            foreach(var v in expansionPlants)v.color=s.State.Irrigated?new Color(.75f,1,.78f):new Color(.85f,.72f,.56f);
            if(expansionGate)expansionGate.enabled=s.ExpansionBarrierClosed;
            if(expansionLever)expansionLever.color=s.Channel==1?Cyan:Warm;
            if(expansionLatch)expansionLatch.color=s.ExpansionBarrierClosed?Warm:Cyan;
            if(expansionWater)expansionWater.color=state==1?new Color(.32f,.8f,.82f):new Color(.25f,.3f,.31f);
            if(expansionJun){expansionJun.sprite=expansionJunFrames[s.State.Irrigated?ReviewProfiles.ReducedMotion?2:(int)(clock/.7f)%3:0];Fit(expansionJun,new V(1.25f,1.25f));}
            if(expansionSecret){string id=s.State.Temporary.Space==WorldGraph.Beds?WorldGraph.SecretPath:s.State.Temporary.Space==WorldGraph.Gallery?WorldGraph.Memory:WorldGraph.WaterPost;expansionSecret.color=WorldGraph.Has(s.State.Restorations,id)?Cyan:Warm;}
        }
    }
}
