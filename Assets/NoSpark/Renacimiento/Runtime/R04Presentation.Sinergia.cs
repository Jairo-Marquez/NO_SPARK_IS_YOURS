using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> windSamples=new List<SpriteRenderer>(),windArrows=new List<SpriteRenderer>();
        readonly List<SpriteRenderer> trails=new List<SpriteRenderer>();
        readonly Dictionary<long,V> previousShots=new Dictionary<long,V>(),bends=new Dictionary<long,V>();
        readonly HashSet<long> redirected=new HashSet<long>();
        SpriteRenderer hostMark,invalidMark,rail,stationA,stationB,cartDirection,cartArrowA,cartArrowB;
        readonly float[] trailLife=new float[64];int nextTrail;UnityPhysics signalPhysics;
        public int RedirectedImpacts {get;private set;}
        public int VisibleWindSamples {get;private set;}
        public string MachineStatus {get;private set;}="";
        void BuildSinergia()
        {
            windSamples.Clear();windArrows.Clear();trails.Clear();previousShots.Clear();bends.Clear();redirected.Clear();nextTrail=0;RedirectedImpacts=0;
            if(!host.SinergiaSignals)return;
            hostMark=invalidMark=rail=stationA=stationB=cartDirection=cartArrowA=cartArrowB=null;
            MachineStatus="";
            VisibleWindSamples=0;
            if (!host.Session.FoundryExpedition)
            {
                Transform cart=null;foreach(var s in host.GetComponentsInChildren<SolidTag>(true))if(s.name=="Carro")cart=s.transform;
                signalPhysics=new UnityPhysics(cart);
                hostMark=Image("Anfitrion · doble marca",null,V.zero,new V(.075f,.65f),22);hostMark.color=Cyan;
                invalidMark=Image("Receptor no elegible · raya",null,V.zero,new V(.7f,.06f),22);invalidMark.color=new Color(1,.35f,.3f);
                var c=host.Session.Combat;
                rail=Image("Rail real del Carro",null,(c.RailA+c.RailB)*.5f,new V(.035f,V.Distance(c.RailA,c.RailB)),4);rail.color=new Color(.7f,.7f,.6f,.5f);
                stationA=Image("Estacion inferior",null,c.RailA,new V(.8f,.045f),5);stationB=Image("Estacion superior",null,c.RailB,new V(.8f,.045f),5);
                cartDirection=Image("Destino del Carro",null,V.zero,new V(.1f,.4f),18);
                cartArrowA=Image("Sentido del Carro A",null,V.zero,new V(.2f,.03f),18);cartArrowB=Image("Sentido del Carro B",null,V.zero,new V(.2f,.03f),18);
                for(int row=0;row<5;row++)for(int x=0;x<22;x++){
                    var dot=Image("Corriente efectiva · muestra",null,c.BellowsPosition+new V(.08f+x*.26f,-.78f+row*.39f),new V(.10f,.025f),6);dot.enabled=false;windSamples.Add(dot);
                }
                for(int i=0;i<12;i++){var line=Image("Direccion real +X",null,V.zero,new V(.2f,.025f),8);line.enabled=false;windArrows.Add(line);}
            }
            for(int i=0;i<64;i++){var line=Image("Estela observada · no prediccion",null,V.zero,new V(.1f,.03f),16);line.enabled=false;trails.Add(line);trailLife[i]=0;}
        }
        void Trace(V from,V to,Color color,float width=.035f,float life=.32f)
        {
            if(V.Distance(from,to)<.005f||trails.Count==0)return;int i=nextTrail++%trails.Count;PlaceSignalLine(trails[i],from,to,width);trails[i].color=color;trailLife[i]=life;trails[i].enabled=true;
        }
        static void PlaceSignalLine(SpriteRenderer line,V a,V b,float width)
        {V d=b-a;line.transform.position=UnityPhysics.ToUnity((a+b)*.5f);line.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);Fit(line,new V(d.magnitude,width));}
        void SinergiaFact(Fact f)
        {
            if(!host.SinergiaSignals)return;
            if(f.Kind=="projectile.emitted"||f.Kind=="carrete.fragment"){
                var emitted=host.Session.Combat.Projectiles.Find(p=>p.Execution==f.Execution);if(emitted!=null)previousShots[f.Execution]=emitted.Position;
            }
            if(f.Kind=="projectile.deflected"){
                redirected.Add(f.Execution);var shot=host.Session.Combat.Projectiles.Find(p=>p.Execution==f.Execution);
                if(shot!=null)bends[f.Execution]=shot.Position;
            }
            if(f.Kind=="enemy.damage"&&redirected.Contains(f.Execution))RedirectedImpacts++;
            if(f.Kind=="projectile.cover"||f.Kind=="projectile.contact"){
                var shot=host.Session.Combat.Projectiles.Find(p=>p.Execution==f.Execution);
                if(shot!=null)TraceShot(shot);
                previousShots.Remove(f.Execution);bends.Remove(f.Execution);redirected.Remove(f.Execution);
            }
        }
        void TraceShot(Projectile shot)
        {
            if(!previousShots.TryGetValue(shot.Execution,out var previous))previous=shot.Position;
            if(shot.IsSplinter)
            {
                Trace(previous,shot.Position,new Color(SpoolGold.r,SpoolGold.g,SpoolGold.b,.76f),.026f,.28f);
                previousShots[shot.Execution]=shot.Position;
                return;
            }
            Color normal=shot.Own?Cyan:new Color(1,.3f,.3f);
            if(bends.TryGetValue(shot.Execution,out var bend)){Trace(previous,bend,normal);Trace(bend,shot.Position,Warm);bends.Remove(shot.Execution);}
            else Trace(previous,shot.Position,shot.Deflected?Warm:normal);
            previousShots[shot.Execution]=shot.Position;
        }
        void TickSinergia(float dt)
        {
            if(!host.SinergiaSignals)return;var c=host.Session.Combat;bool active=!host.Session.Calm||host.Session.EnvironmentalWork;
            if (hostMark)
            {
                hostMark.enabled=active&&c.Heart.Host!=null;
                if(hostMark.enabled)hostMark.transform.position=UnityPhysics.ToUnity(c.ReceiverPosition(c.Heart.Host)+new V(-.6f,0));
                var intent=host.ReceiverIntent;invalidMark.enabled=active&&intent.Candidate!=""&&intent.Selected=="";
                if(invalidMark.enabled)invalidMark.transform.position=UnityPhysics.ToUnity(c.ReceiverPosition(c.Receiver(intent.Candidate)));
                rail.enabled=stationA.enabled=stationB.enabled=cartDirection.enabled=cartArrowA.enabled=cartArrowB.enabled=active&&c.HasCart;
                if(c.CosturaRoom)cartDirection.enabled=cartArrowA.enabled=cartArrowB.enabled=false;
                stationA.color=c.Cart.Position<.001f?Cyan:Warm;stationB.color=c.Cart.Position>.999f?Cyan:Warm;
                V destination=c.Cart.Destination>0?c.RailB:c.RailA;V direction=(destination-c.CartPosition).normalized;
                PlaceSignalLine(cartDirection,c.CartPosition+new V(.5f,0),c.CartPosition+new V(.5f,0)+direction*.6f,.08f);
                cartDirection.color=c.Cart.Phase==WorkPhase.Blocked?new Color(1,.3f,.3f):c.Cart.Busy?Cyan:Warm;
                V tip=c.CartPosition+new V(.5f,0)+direction*.6f;
                PlaceSignalLine(cartArrowA,tip,tip-direction*.20f+V.Perpendicular(direction)*.14f,.04f);PlaceSignalLine(cartArrowB,tip,tip-direction*.20f-V.Perpendicular(direction)*.14f,.04f);cartArrowA.color=cartArrowB.color=cartDirection.color;
                MachineStatus=c.Cart.Phase==WorkPhase.Blocked?"Carro bloqueado · despeja el rail":c.Cart.Busy?"Carro en movimiento":c.Cart.Position<.001f?"Carro aparcado · estación inferior":c.Cart.Position>.999f?"Carro aparcado · estación superior":"Carro detenido entre estaciones";
                MachineStatus+=" · hacia "+(c.Cart.Destination>0?"arriba":"abajo");
                VisibleWindSamples=0;bool working=c.Bellows.Phase==WorkPhase.Working&&ReferenceEquals(c.Heart.Host,c.Bellows),warning=c.Bellows.Phase==WorkPhase.Warning;
                var zone=new Influence(c.BellowsPosition,V.right,5.8f,1.65f);
                for(int i=0;i<windSamples.Count;i++){
                    var dot=windSamples[i];V p=UnityPhysics.ToDomain(dot.transform.position);
                    dot.enabled=active&&(working||warning)&&zone.Contains(p)&&signalPhysics.Visible(zone.Origin+zone.Direction*.02f,p);
                    dot.color=warning?new Color(1,.72f,.35f,.35f):new Color(.3f,.9f,.85f,.65f);if(dot.enabled)VisibleWindSamples++;
                }
                for(int i=0;i<6;i++){
                    V p=c.BellowsPosition+new V(.5f+i*.85f,0);bool visible=active&&(working||warning)&&signalPhysics.Visible(zone.Origin+zone.Direction*.02f,p);
                    for(int j=0;j<2;j++){var l=windArrows[i*2+j];l.enabled=visible;PlaceSignalLine(l,p+new V(-.17f,j==0?.14f:-.14f),p,.035f);l.color=warning?Warm:Cyan;}
                }
            }
            for(int i=0;i<trails.Count;i++){trailLife[i]=Mathf.Max(0,trailLife[i]-dt);trails[i].enabled=active&&trailLife[i]>0;}
            foreach(var shot in c.Projectiles)if(shot.Active)TraceShot(shot);
            var gone=new List<long>();foreach(var id in previousShots.Keys)if(!c.Projectiles.Exists(p=>p.Active&&p.Execution==id))gone.Add(id);
            foreach(long id in gone){previousShots.Remove(id);bends.Remove(id);redirected.Remove(id);}
        }
        void DrawSinergia(float width)
        {
            if(!host.SinergiaSignals||host.Session.Calm)return;var c=host.Session.Combat;
            Panel(new Rect(width-350,205,334,136));
            string action=c.Heart.Location==HeartLocation.Frame?(host.Selected!=""?"Prestar a "+host.Selected:host.ReceiverIntent.Reason):c.Heart.Location==HeartLocation.Receiver?(c.Heart.Host.Busy?"Trabajo activo":c.Heart.Cooldown>0?"Recarga pendiente":"Ordenar a "+c.Heart.Host.Id):"Tránsito · sin cola";
            GUI.Label(new Rect(width-338,213,310,120),host.ControlLabel+"\n"+action+"\nFuelle: "+(c.Bellows.Phase==WorkPhase.Warning?"preparando":c.Bellows.Phase==WorkPhase.Working?"corriente +X":"reposo")+"\n"+MachineStatus+"\nAmarillo + estela: tiro neutral",small);
        }
    }
}
