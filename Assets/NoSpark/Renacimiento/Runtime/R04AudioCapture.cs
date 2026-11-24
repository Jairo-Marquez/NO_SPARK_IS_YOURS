using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    // Disabled-by-default QA recorder of the real AudioListener filter, no alteration of samples.
    public sealed class R04AudioCapture:MonoBehaviour
    {
        readonly object gate=new object();readonly List<float> samples=new List<float>();bool recording;int channels,rate;public bool Recording=>recording;
        public float Peak {get;private set;}public int Clipped {get;private set;}public int SampleCount {get;private set;}public double Rms {get;private set;}
        public void Begin(){lock(gate){samples.Clear();channels=0;rate=AudioSettings.outputSampleRate;recording=true;}}
        void OnAudioFilterRead(float[] data,int channelCount){lock(gate){if(!recording)return;channels=channelCount;if(samples.Count<rate*channelCount*60)samples.AddRange(data);}}
        public void Finish(string path)
        {
            WriteWav(NoSpark.Renacimiento.Persistence.ReviewRoot.ValidateChild(path,NoSpark.Renacimiento.Persistence.ReviewRoot.Captures));
        }

        internal void FinishDistributionQa(string path)
        {
            bool sluice=Application.productName==FoundryExpeditionReview.ReturnProduct;
            bool dispatch=Application.productName==FoundryExpeditionReview.DispatchProduct;
            string captures = sluice ? "E:/NO_SPARK_SALIDAS/CapturasQA/Fundicion/C08" : dispatch ? "E:/NO_SPARK_SALIDAS/CapturasQA/Fundicion/C07" : "E:/NO_SPARK_SALIDAS/CapturasQA/Fundicion/C06";
            string profilePrefix = sluice ? "expedicion-fundicion-qa-fichas-c08-compuerta-" : dispatch ? "expedicion-fundicion-qa-fichas-c07-embarcadero-" : "expedicion-fundicion-qa-fichas-c06-distribucion-";
            var profile = NoSpark.Renacimiento.Persistence.ReviewRoot.Root;
            if (!FoundryExpeditionReview.PlayerCandidate || !FoundryExpeditionReview.ArchiveSelected ||
                Application.version != (sluice ? "0.8.8-compuerta" : dispatch ? "0.8.7-embarcadero" : "0.8.6-distribucion") ||
                !Path.GetFileName(profile).StartsWith(profilePrefix,StringComparison.Ordinal))
                throw new InvalidOperationException("La captura externa requiere la candidata y el perfil QA de la edición.");

            string file = Path.GetFullPath(path);
            var folder = new DirectoryInfo(Path.GetFullPath(captures));
            if (!string.Equals(Path.GetDirectoryName(file),folder.FullName,StringComparison.OrdinalIgnoreCase) ||
                !System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(file),@"\Aexpedition-audio-[0-9]{8}-[0-9]{6}-[0-9]{3}\.wav\z"))
                throw new ArgumentException("La captura debe ser un WAV nuevo en el destino de la edición.");
            for (var directory=folder;directory!=null;directory=directory.Parent)
                if (!directory.Exists || (directory.Attributes&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("La ruta de captura debe existir sin redirecciones.");
            WriteWav(file);
        }

        void WriteWav(string path)
        {
            float[] data;int count;lock(gate){recording=false;data=samples.ToArray();count=channels;samples.Clear();}if(count==0||data.Length==0)throw new InvalidOperationException("No real listener samples captured");
            Peak=0;Clipped=0;double sum=0;foreach(float f in data){Peak=Math.Max(Peak,Math.Abs(f));if(Math.Abs(f)>=1)Clipped++;sum+=f*f;}SampleCount=data.Length;Rms=Math.Sqrt(sum/data.Length);
            Directory.CreateDirectory(Path.GetDirectoryName(path));using(var w=new BinaryWriter(File.Open(path,FileMode.CreateNew))){w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+data.Length*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)count);w.Write(rate);w.Write(rate*count*2);w.Write((short)(count*2));w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(data.Length*2);foreach(float f in data)w.Write((short)(Math.Max(-1,Math.Min(1,f))*32767));}
        }
    }
}
