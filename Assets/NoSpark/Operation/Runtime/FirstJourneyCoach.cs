using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.Operation
{
    public sealed class FirstJourneyCoach:MonoBehaviour
    {
        StageASession s;OperationDirector d;Vector2 origin;int step;
        public void Bind(StageASession session,OperationDirector director){s=session;d=director;origin=s.Player.Position;}
        void Update()
        {
            if(!s || !s.Player || d.Save.profile.tutorialSeen || d.Overlay || !s.InCombat || s.Paused || s.PanelOpen)return;
            string[] tips={"Muévete con WASD: busca un lateral libre.","Apunta con el ratón y dispara con clic izquierdo.","Espacio: esquiva hacia donde te mueves. Sal de los avisos antes del golpe.","Clic derecho: habilidad A. Q: habilidad B. Paso se activa al terminar la esquiva.","Tab abre tus habilidades y detiene el combate. Consulta qué conserva tu canal y qué reciben las máquinas."};
            if(step>=tips.Length)return;
            s.Notify(tips[step]);
            if(step==0 && Vector2.Distance(origin,s.Player.Position)>1 || step==1 && s.Input.Fire || step==2 && s.Player.DodgeRemaining>0 || step==3 && (s.Channels[0].Charge<s.Channels[0].Capacity || s.Channels[1].Charge<s.Channels[1].Capacity))step++;
        }
        void LateUpdate(){if(s && d!=null && step==4 && s.PanelOpen){d.Save.profile.tutorialSeen=true;step++;}}
    }
}
