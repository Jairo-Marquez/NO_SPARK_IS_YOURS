using System;
using UnityEngine;

namespace NoSpark.H18Signals
{
    /// <summary>Canal PRESENTACIONAL: nunca cambia guardados ni reglas de campaña.</summary>
    public static class H18SignalBus
    {
        public static event Action<string> OnCue;
        public static void Emit(string cueId)
        {
            if (string.IsNullOrEmpty(cueId)) return;
            var listeners = OnCue;
            if (listeners == null) return;
            foreach (Delegate listener in listeners.GetInvocationList())
            {
                try { ((Action<string>)listener)(cueId); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
        }
    }
}
