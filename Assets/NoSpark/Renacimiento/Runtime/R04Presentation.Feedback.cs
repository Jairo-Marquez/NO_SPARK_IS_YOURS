using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        SpriteRenderer receiverMark,impactMark;float feedbackLeft,impactLeft;string feedback="";
        public string FeedbackText=>feedbackLeft>0?feedback:"";
        public int FeedbackCount {get;private set;}
        void BuildFeedback()
        {
            receiverMark=host.Session.FoundryExpedition ? null : Image("Receptor seleccionado · proyeccion",null,V.zero,new V(.95f,.045f),20);
            impactMark=Image("Impacto confirmado · proyeccion",null,V.zero,new V(.48f,.05f),21);
            if (receiverMark) receiverMark.enabled=false;
            impactMark.enabled=false;feedbackLeft=impactLeft=0;BuildSinergia();
        }
        void FeedbackFact(Fact f)
        {
            if(!host.Session.Despertar)return;SinergiaFact(f);string message=null;
            switch(f.Kind){
                case "needle.started":if(host.SinergiaSignals&&feedbackLeft>.6f)break;message=host.Session.Combat.Needle.Kind==NeedleKind.Close?"Corte preparado":"Disparo preparado";break;
                case "enemy.damage":message=host.SinergiaSignals&&redirected.Contains(f.Execution)?"Impacto por desvío · neutral":"Impacto confirmado";MarkEnemy(f.Detail,Warm);break;
                case "enemy.defeated":message="Enemigo derrotado";break;
                case "defense.victory":message=host.Session.Combat.SortingDefense ?
                    "Clasificador a salvo · 3 de 3" : "Distribuidor a salvo · 4 de 4";break;
                case "loom.choice.confirmed":message=host.Session.ExpeditionLoomRepaired ?
                    "Telar en marcha · "+host.Session.WorksProgress : "Aguja equipada";break;
                case "player.damage":message="Impacto recibido · busca espacio";break;
                case "enemy.interrupted":message="Ataque interrumpido · ventana abierta";MarkEnemy(f.Detail,Cyan);break;
                case "projectile.deflected":message="DESVIO · proyectil neutral";break;
                case "projectile.cover":message="Bloqueo de proyectil · cobertura";break;
                case "pulse.affected":message="Pulso · espacio recuperado";break;
                case "pulse.empty":message="Pulso sin contacto";break;
                case "pulse.rejected":case "order.rejected":case "transfer.rejected":message="No disponible: "+f.Detail;break;
                case "transfer.accepted":message="Latido hacia "+f.Detail+" · pulso suspendido";break;
                case "arrival":message=f.Detail=="bastidor"?"Latido contigo · consulta recarga":"Latido en "+f.Detail+(host.ContextualControls?" · Derecho / RB para ordenar":" · F / RB para ordenar");break;
                case "recover.accepted":message="Recuperando · trabajo cancelado";break;
                case "order.accepted":message=host.Session.EnvironmentalWork&&f.Detail=="Fuelle"?"El aire local mueve las telas; recuperar detiene el trabajo.":f.Detail=="Carro"?"Carro en marcha · recuperar lo detiene":"Fuelle · sal del corredor antes de soplar";break;
                case "cart.state":message=f.Detail=="Blocked"?"Carro bloqueado · despeja el rail":"Carro · "+f.Detail;break;
                case "bellows.interrupted":message="Fuelle · ataque interrumpido";break;
                case "encounter.complete":
                    message=FoundryExpeditionReview.RenacerR20Selected && f.Space==WorldGraph.DispatchDock
                        ? "Custodio vencido · lleva el saco al receptor"
                        : host.Session.FoundryExpedition ? "Encuentro despejado" : "Encuentro despejado · servicio disponible";
                    break;
                case "restoration.confirmed":
                    message=f.Detail switch
                    {
                        WorldGraph.ArchiveRepair => "Lector de Sira en marcha · " + host.Session.WorksProgress,
                        WorldGraph.Air => "EL AIRE VUELVE · atajos disponibles",
                        WorldGraph.Irrigation => "RIEGO ABIERTO · regreso sur al Patio de sobres",
                        _ => "LA LUZ VUELVE · ruta este disponible"
                    };
                    break;
            }
            if(message==null)return;feedback=message;feedbackLeft=f.Kind=="restoration.confirmed"?5:1.8f;FeedbackCount++;
        }
        void MarkEnemy(string id,Color color)
        {
            var e=host.Session.Combat.Enemies.Find(a=>a.Id==id);if(e==null||!impactMark)return;
            impactMark.transform.position=UnityPhysics.ToUnity(e.Position);impactMark.color=color;impactLeft=.2f;
        }
        void TickFeedback(float dt)
        {
            TickSinergia(dt);if(!impactMark)return;feedbackLeft=Mathf.Max(0,feedbackLeft-dt);impactLeft=Mathf.Max(0,impactLeft-dt);
            impactMark.enabled=host.Session.Despertar&&impactLeft>0;
            if (!receiverMark) return;
            var c=host.Session.Combat;var selected=c.Receiver(host.Selected);receiverMark.enabled=host.Session.Despertar&&selected!=null&&c.CanSelect(selected);
            if(receiverMark.enabled){receiverMark.transform.position=UnityPhysics.ToUnity(c.ReceiverPosition(selected)+new V(0,-.6f));receiverMark.color=ReferenceEquals(c.Heart.Host,selected)?Cyan:Warm;}
        }
        void DrawFeedback(float width)
        {
            if(!host.Session.Despertar)return;var c=host.Session.Combat;
            if(!host.Session.FoundryExpedition)
                GUI.Label(new Rect(20,112,650,30),host.Session.Orientation.NaturalText(host.Session),small);
            if(feedbackLeft>0)
            {
                float y=c.BrassIndex?.Alive==true ? 172 : 145;
                Panel(new Rect(width/2-300,y,600,48));
                GUI.Label(new Rect(width/2-285,y+8,570,36),feedback,text);
            }
            string machine=host.Selected;
            if(machine!="")GUI.Label(new Rect(20,147,315,70),machine=="Carro"?"Carro: cobertura movil\nR / LB detiene y recupera":"Fuelle: corredor de control\nEmpuja cuerpos y desvia tiros",small);
            if(!c.Heart.PulseAvailable)GUI.Label(new Rect(364,102,400,30),"Pulso suspendido · R / LB para recuperar",small);
        }
    }
}
