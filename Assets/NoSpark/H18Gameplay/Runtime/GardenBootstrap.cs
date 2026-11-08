using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.H18Signals;
using UnityEngine;

namespace NoSpark.H18Gameplay
{
    public static class GardenBootstrap
    {
        public const string CampaignScene="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            OperationJourney.InstallExtension=Install;
            ImpulseBellows.SupportCue=warning=>H18SignalBus.Emit(warning?"vivero_support_warn":"vivero_support_activate");
        }
        public static void Install(StageASession s,OperationJourney journey,OperationDirector owner)
        {
            if(s.gameObject.scene.path!=CampaignScene)return;
            if(!s.GetComponent<GardenOperation>())s.gameObject.AddComponent<GardenOperation>().Bind(s,journey,owner);
            if(!s.GetComponent<GardenPlan>())s.gameObject.AddComponent<GardenPlan>().Bind(s,owner);
            if(!s.GetComponent<HeartOperation>())s.gameObject.AddComponent<HeartOperation>().Bind(s,journey,owner);
            // Optional LAPTOP assembly: no compile dependency or duplicate presenter.
            var type=System.Type.GetType("NoSpark.H18Audio.H18AudioPresenter, NoSpark.H18Audio");
            if(type!=null && typeof(MonoBehaviour).IsAssignableFrom(type) && !s.GetComponent(type))s.gameObject.AddComponent(type);
        }
    }
}
