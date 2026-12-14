using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        readonly List<SpriteRenderer> adventureRibbons=new List<SpriteRenderer>(),circuitPipes=new List<SpriteRenderer>();
        SpriteRenderer dryChannel;
        public string VisibleObjective=>host.Session.Objective;
        public string CompletionTitle=>host.Session.VinculoAdventure?"Tarea principal completada":"Recorrido disponible completado";
        public string CompletionText=>host.Session.VinculoAdventure?"Tesa puede continuar. El aire permanece al recuperar el latido.":"Puedes seguir explorando. Los servicios permanecen.";
        void BuildVinculoAdventure()
        {
            adventureRibbons.Clear();circuitPipes.Clear();dryChannel=null;
            var s=host.Session;if(!s.VinculoAdventure)return;
            string space=s.State.Temporary.Space;
            if(s.Safe){
                // An empty trough under a disconnected water outlet, without any new interaction or goal.
                dryChannel=Image("Canal de agua · seco","NoSpark/Renacimiento/Art/Environment/grate",new V(.5f,2.8f),new V(2,.38f),-15);dryChannel.color=new Color(.5f,.43f,.33f);
                var outlet=Image("Boca del canal detenido","NoSpark/Renacimiento/Art/Environment/pipe",new V(-.6f,3.1f),new V(.38f,.7f),4);outlet.transform.localRotation=Quaternion.Euler(0,0,90);outlet.color=Copper;
            }
            if(space==StableIds.Beyond||space==WorldGraph.Passage){
                for(int i=0;i<4;i++){
                    float x=-5.5f+i*3.5f;var pipe=Image("Retorno del aire · conducto","NoSpark/Renacimiento/Art/Environment/pipe",new V(x,2.2f),new V(3.5f,.24f),4);pipe.color=Copper;
                    var ribbon=VinculoTile("Retorno del aire · tejido",4,new V(x,1.9f),new V(.34f,.65f),6);adventureRibbons.Add(ribbon);
                }
                if(space==StableIds.Beyond){
                    var outlet=Image("Salida al paso de servicio","NoSpark/Renacimiento/Art/Environment/pipe",new V(0,-2.8f),new V(.28f,1.2f),4);outlet.transform.localRotation=Quaternion.Euler(0,0,90);outlet.color=Copper;
                }
            }
            if(s.EnvironmentalWork && !PaintedVentilation){
                // Visible branch from the closure to the local service; its state follows preparation/commit.
                for(int i=0;i<3;i++){
                    var pipe=Image("Rama del regulador · circuito local","NoSpark/Renacimiento/Art/Environment/pipe",new V(1.2f+i*.7f,3.95f),new V(.7f,.22f),6);circuitPipes.Add(pipe);
                }
                var link=Image("Rama vertical del regulador","NoSpark/Renacimiento/Art/Environment/pipe",new V(.95f,2.8f),new V(.2f,2.2f),4);circuitPipes.Add(link);
            }
        }
        void TickVinculoAdventure(float dt)
        {
            var s=host.Session;if(!s.VinculoAdventure)return;
            for(int i=0;i<adventureRibbons.Count;i++){
                var ribbon=adventureRibbons[i];ribbon.transform.localRotation=Quaternion.Euler(0,0,s.State.AirRestored&&!ReviewProfiles.ReducedMotion?Mathf.Sin(clock*2+i)*18:0);
                ribbon.color=s.State.AirRestored?Warm:new Color(.45f,.55f,.57f);
            }
            var m=s.RegulatorMechanism;
            foreach(var pipe in circuitPipes)pipe.color=s.State.AirRestored?Cyan:m!=null&&m.Prepared?Warm:Copper;
            if(closure&&m!=null){closure.transform.localRotation=Quaternion.Euler(0,0,m.Prepared?90:0);}
        }
        void DrawVinculoAdventure(float width,float height)
        {
            var s=host.Session;if(!s.VinculoAdventure)return;
            if(dryChannel&&s.State.AirRestored&&V.Distance(s.Combat.Player.Position,new V(.5f,2.8f))<2.2f){
                var screen=host.View.WorldToScreenPoint(dryChannel.transform.position);float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
                GUI.Label(new Rect(screen.x/scale-130,height-screen.y/scale+22,270,48),"El aire volvió. Aquí todavía no corre agua.",small);
            }
        }
    }
}
