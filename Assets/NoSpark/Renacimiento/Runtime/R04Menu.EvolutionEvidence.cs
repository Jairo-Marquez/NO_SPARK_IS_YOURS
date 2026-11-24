using System;
using System.IO;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Menu
    {
        R04AudioCapture evolutionMenuCapture;float evolutionMenuCaptureElapsed;int evolutionMenuChunk;string evolutionMenuRun;
        void StartEvolutionMenuCapture(Camera camera){
            if(Application.isEditor||!EvolutionReview.Selected)return;
            string prefix=PulsoReview.Selected?"pulso-qa-":"evolucion-qa-",flag=PulsoReview.Selected?"--pulso-qa-observe":"--evolucion-qa-observe";
            if(!Path.GetFileName(ReviewRoot.Root).StartsWith(prefix,StringComparison.Ordinal)||Array.IndexOf(Environment.GetCommandLineArgs(),flag)<0)return;
            evolutionMenuRun=Guid.NewGuid().ToString("N");evolutionMenuCapture=camera.gameObject.AddComponent<R04AudioCapture>();evolutionMenuCapture.Begin();
        }
        void TickEvolutionMenuCapture(){if(!evolutionMenuCapture)return;evolutionMenuCaptureElapsed+=Time.unscaledDeltaTime;if(evolutionMenuCaptureElapsed>=25){FinishEvolutionMenuCapture();evolutionMenuCapture.Begin();}}
        void FinishEvolutionMenuCapture(){
            if(!evolutionMenuCapture||!evolutionMenuCapture.Recording||evolutionMenuCaptureElapsed<.2f)return;
            string name="evolucion-menu-"+evolutionMenuRun+"-"+(evolutionMenuChunk++)+".wav";
            try{evolutionMenuCapture.Finish(Path.Combine(ReviewRoot.Captures,name));File.AppendAllText(Path.Combine(ReviewRoot.Evidence,"menu-pcm.jsonl"),JsonUtility.ToJson(new MenuPcm{file=name,seconds=evolutionMenuCaptureElapsed,samples=evolutionMenuCapture.SampleCount,peak=evolutionMenuCapture.Peak,rms=evolutionMenuCapture.Rms,clipped=evolutionMenuCapture.Clipped,master=ReviewProfiles.Master,ambience=ReviewProfiles.Ambience,sources=GetComponentsInChildren<AudioSource>().Length})+"\n");}
            catch(Exception e){File.AppendAllText(Path.Combine(ReviewRoot.Evidence,"menu-pcm-errors.txt"),e.GetType().Name+": "+e.Message+"\n");}
            evolutionMenuCaptureElapsed=0;
        }
        [Serializable] sealed class MenuPcm {public string file;public float seconds,peak,master,ambience;public double rms;public int samples,clipped,sources;}
    }
}
