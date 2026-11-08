using NoSpark.H17Gameplay;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.H20Gameplay
{
    [DisallowMultipleComponent]
    public sealed class H20SceneDriver:MonoBehaviour
    {
        H20SessionObserver observer;
        void Update()
        {
            bool campaign=gameObject.scene.path==AlphaState.CampaignScene;
            if(observer && observer.Application && (!campaign || observer.Session))return;
            AlphaApplication app=null;StageASession session=null;
            foreach(var value in Object.FindObjectsByType<AlphaApplication>(FindObjectsSortMode.None))if(value.gameObject.scene==gameObject.scene && value.Ready){app=value;break;}
            if(!app)return;
            if(campaign)foreach(var value in Object.FindObjectsByType<StageASession>(FindObjectsSortMode.None))if(value.gameObject.scene==gameObject.scene && value.Player){session=value;break;}
            if(campaign && !session)return;
            if(!observer)observer=gameObject.AddComponent<H20SessionObserver>();observer.Bind(session,app);
            var view=GetComponent<H20Feedback>();if(!view)view=gameObject.AddComponent<H20Feedback>();view.Bind(observer);
        }
    }
}
