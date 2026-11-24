using System.Threading;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Read-only DSP observer. Samples pass through untouched; not an audibility rating.
    public sealed class RenderedVoiceProbe:MonoBehaviour
    {
        long samples;public long ProcessedSamples=>Interlocked.Read(ref samples);
        void OnAudioFilterRead(float[] data,int channels){Interlocked.Add(ref samples,data.Length);}
    }
}
