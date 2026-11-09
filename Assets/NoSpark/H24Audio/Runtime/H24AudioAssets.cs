using UnityEngine;
namespace NoSpark.H24Audio
{
    public static class H24AudioAssets
    {
        public static string AmbienceResource(string context)
        {
            switch(context){case "refuge":case "foundry":case "reservoir":case "archive":return "NoSpark/H17Presentation/Audio/amb_"+context;
                case "vivero":case "heart":return "NoSpark/H18Audio/amb_"+context;default:return null;}
        }
        public static AudioClip ResolveAmbience(string context)
        {string resource=AmbienceResource(context);return resource==null?null:Resources.Load<AudioClip>(resource);}
    }
}
