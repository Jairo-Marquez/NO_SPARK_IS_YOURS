using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Presentation
    {
        string rhythmMessage="";float rhythmMessageLeft,rhythmPulse;
        public string RhythmMessage=>rhythmMessageLeft>0?rhythmMessage:"";
        public int RhythmBeatCount {get;private set;}

        void RhythmFact(Fact fact)
        {
            if(fact.Kind=="rhythm.arrival")
            {
                rhythmMessage=fact.Detail;rhythmMessageLeft=5.4f;rhythmPulse=1;RhythmBeatCount++;
                if(AlmaFinishActive)AlmaBurst(host.Session.Combat.Player.Position,Cyan,.42f);
            }
            else if(fact.Kind=="encounter.turning_point")
            {
                rhythmMessage=TurningPointText(fact.Detail);rhythmMessageLeft=3.4f;rhythmPulse=1;RhythmBeatCount++;
                if(AlmaFinishActive)AlmaBurst(host.Session.Combat.Player.Position,Warm,.24f);
            }
        }

        string TurningPointText(string defeated)
        {
            string space=host.Session.State.Temporary.Space;
            if(space==WorldGraph.FoundryRegulation||space==WorldGraph.EchoDepot)return "Una línea se ha abierto. Cambia de cobertura y lee el siguiente aviso antes de prestar el latido.";
            if(space==WorldGraph.CosturaScreens)return "La pantalla ha cambiado el ritmo. El Grapador queda expuesto cuando la lanzadera deja de fijar el borde.";
            if(space==WorldGraph.Spillway||space==WorldGraph.Gallery)return "El cruce respira. El Carro corta el siguiente tiro; conserva el lateral antes de avanzar.";
            if(space==WorldGraph.EchoAuthorization)return "La autorización queda a la vista. El Portero ya no puede cubrir el mismo corredor que el Cerrador.";
            return "Una amenaza ha cedido. Aprovecha la abertura antes de volver a ordenar.";
        }

        void TickRhythm(float dt)
        {
            rhythmMessageLeft=Mathf.Max(0,rhythmMessageLeft-dt);rhythmPulse=Mathf.Max(0,rhythmPulse-Mathf.Max(0,dt)*1.6f);
        }

        void DrawRhythm(float width)
        {
            if(rhythmMessageLeft<=0||map||bank||host.Session.Paused||host.Session.Defeated)return;
            float widthLimit=Mathf.Min(780,width-32);float x=(width-widthLimit)*.5f;Panel(new Rect(x,148,widthLimit,58));
            GUI.Label(new Rect(x+16,157,widthLimit-32,42),rhythmMessage,small);
        }
    }
}
