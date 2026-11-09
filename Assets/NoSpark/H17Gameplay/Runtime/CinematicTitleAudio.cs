using UnityEngine;

namespace NoSpark.H17Gameplay
{
    // Scene-local sources; no global mixer, no DontDestroyOnLoad, no duplicated gameplay cues.
    public sealed class CinematicTitleAudio : MonoBehaviour
    {
        AudioSource ambience,effects;
        AudioClip focus,accept,back;
        float lastFocus=-10;
        void Awake()
        {
            ambience=gameObject.AddComponent<AudioSource>();
            effects=gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake=false;ambience.loop=true;ambience.spatialBlend=0;ambience.volume=.35f;
            effects.playOnAwake=false;effects.spatialBlend=0;effects.volume=.5f;
            ambience.clip=Resources.Load<AudioClip>("NoSpark/CinematicMenu/amb_city_dormant");
            if(!ambience.clip)ambience.clip=Resources.Load<AudioClip>("NoSpark/H17Presentation/Audio/amb_menu");
            focus=Resources.Load<AudioClip>("NoSpark/CinematicMenu/ui_focus");
            accept=Resources.Load<AudioClip>("NoSpark/CinematicMenu/ui_accept");
            back=Resources.Load<AudioClip>("NoSpark/CinematicMenu/ui_back");
            if(ambience.clip)ambience.Play();
        }
        public void Focus()
        {
            if(Time.unscaledTime-lastFocus<.08f)return;
            lastFocus=Time.unscaledTime;
            if(focus && effects)effects.PlayOneShot(focus,.45f);
        }
        public void Accept(){if(accept && effects)effects.PlayOneShot(accept,.65f);}
        public void Back(){if(back && effects)effects.PlayOneShot(back,.55f);}
        void OnDisable(){if(ambience)ambience.Stop();if(effects)effects.Stop();}
    }
}
