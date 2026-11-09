using System;
using NoSpark.H21Gameplay;
using UnityEngine;
using NoSpark.StageA;
namespace NoSpark.H21Presentation
{
    [DisallowMultipleComponent]
    public sealed class H21PresentationAdapter : MonoBehaviour
    {
        readonly H21SnapshotBinding binding=new H21SnapshotBinding();
        H21Experience target;
        public H21PresentationSnapshot Current=>binding.Current;
        public event Action<string> TransientCue;
        public bool Connected=>binding.Source && binding.Source.isActiveAndEnabled;
        public void Bind(H21Experience source)
        {
            target=source;
            if(isActiveAndEnabled)binding.Bind(source);
        }
        void OnEnable()
        {
            binding.TransientCue-=Cue;binding.TransientCue+=Cue;
            if(!target)target=GetComponent<H21Experience>();
            binding.Bind(target);
        }
        void Update()
        {
            if(!target || !target.isActiveAndEnabled){binding.Dispose();return;}
            binding.Bind(target);
        }
        void Cue(string id)=>TransientCue?.Invoke(id);
        void OnDisable(){binding.TransientCue-=Cue;binding.Dispose();}
        void OnDestroy(){binding.TransientCue-=Cue;binding.Dispose();}
        static string Title(string id)
        {
            switch(id){case "research.vivero.01":return "Vivero · investigación";case "research.fundicion.01":return "Fundición · investigación";
                case "research.embalse.01":return "Embalse · investigación";case "research.archivo.01":return "Archivo · investigación";
                case "contract.circuito_publico":return "Circuito público";case "contract.horno_abierto":return "Horno abierto";
                case "contract.paso_invierno":return "Paso de invierno";case "contract.mensaje_retorno":return "Mensaje de retorno";
                case "protocol.guardia":return "Guardia";case "protocol.precision":return "Precisión";default:return "Actividad";}
        }
        public bool DrawReserved(Rect area,ref Vector2 scroll)
        {
            if(!Connected || !H21CardView.KnownActivity(Current.activityId))return false;
            var s=Current;
            // hintState is NOT the solution text. The authority still owns reveal actions/text.
            string hint=s.hintState=="solution"?"Solución solicitada · consulta el panel de actividad.":
                s.hintState=="principle"?"Principio solicitado · consulta el panel de actividad.":"";
            if(area.width<560 || area.height<220 || ReadableUI.TextScale>1.25f)
            {
                H21ReadableCard.Draw(area,ref scroll,Title(s.activityId),"NoSpark/H21Presentation/"+H21CardView.Key(s.activityId),s.phaseId,
                    s.currentObjective,s.progress,s.required,s.loanActive,s.firstRewardConfirmed,hint,null,
                    "NoSpark/H21Presentation/"+H21CardView.Key(s.activityId)+"_panel");return true;
            }
            H21CardView.Draw(area,ref scroll,s.activityId,s.phaseId,s.currentObjective,s.progress,s.required,
                s.loanActive,s.firstRewardConfirmed,s.reduceFlashes,"Ayuda",hint);
            return true;
        }
    }
}
