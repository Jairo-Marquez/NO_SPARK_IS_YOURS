using System;
using System.IO;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class EcosPresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator Umbral()=>Run(WorldGraph.EchoEntrance);
        [UnityTest] public IEnumerator Turnos()=>Run(WorldGraph.EchoTurns);
        [UnityTest] public IEnumerator Memorias()=>Run(WorldGraph.EchoMemories);
        [UnityTest] public IEnumerator Autorizaciones()=>Run(WorldGraph.EchoAuthorization);
        [UnityTest] public IEnumerator TallerSira()=>Run(WorldGraph.EchoWorkshop);
        [UnityTest] public IEnumerator Deposito()=>Run(WorldGraph.EchoDepot);
        [UnityTest] public IEnumerator Antesala()=>Run(WorldGraph.EchoAntechamber);
        [UnityTest] public IEnumerator SiraTrabajando()=>Run(WorldGraph.EchoWorkshop,true);
        [UnityTest] public IEnumerator ConfirmacionEntregada()=>Run(WorldGraph.EchoDepot,true);
        [UnityTest] public IEnumerator ArchivoEnServicio()=>Run(WorldGraph.EchoAntechamber,true);
        [UnityTest] public IEnumerator MapaInicial()=>Run(StableIds.Bank,false,true);
        [UnityTest] public IEnumerator MapaArchivoCompleto()=>Run(WorldGraph.EchoAntechamber,true,true);
        static IEnumerator Run(string space,bool confirmed=false,bool showMap=false){
            R01Host h=null;float time=Time.timeScale,volume=AudioListener.volume;bool mode=ReviewProfiles.ReducedMotion;
            string output="D:/Unity/OperacionEcos/E04/evidencias/presentacion-"+space+"-"+confirmed+"-map"+showMap+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"ecos-presentation-"+Guid.NewGuid().ToString("N"));
            var data=space==StableIds.Bank?new SaveData{Content=WorldGraph.EcosContent}:EcosContractTests.Prepared(space,confirmed);
            if(confirmed){string fact=space==WorldGraph.EchoWorkshop?WorldGraph.EchoSira:space==WorldGraph.EchoDepot?WorldGraph.EchoSent:WorldGraph.EchoService;ExpansionContractTests.Service(data,fact);}
            if(showMap&&confirmed)foreach(var n in WorldGraph.EcosSpaces)data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,n.Id);
            Assert.IsTrue(data.Valid());using(var r=new FixtureRepository(profile))r.Commit(data,0);
            try{
                SessionState.SetBool(EcosReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"");h.enabled=false;h.Input.Map.Disable();h.Session.SetPaused(false);
                var driver=new EcosDriver(h,output);driver.Move(new V(-6,-1));h.SendMessage("Paint");h.Presentation.Tick(0);
                Assert.AreEqual(18,h.GetComponentsInChildren<AudioSource>().Length);
                if(WorldGraph.EcosSpace(space)){Assert.IsTrue(h.Presentation.EcosArtActive);Assert.AreEqual(confirmed&&space==WorldGraph.EchoAntechamber?"mus_archivo_servicio":"mus_archivo",h.Presentation.Audio.AtmosphereMusicId);}
                long tick=h.Session.Tick;string state=JsonUtility.ToJson(h.Session.State);Time.timeScale=0;AudioListener.volume=0;
                if(showMap)typeof(R04Presentation).GetMethod("SetMap",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(h.Presentation,new object[]{true});h.Session.SetPaused(false);
                foreach(bool reduced in new[]{false,true}){ReviewProfiles.ReducedMotion=reduced;h.Presentation.Tick(0);yield return DistrictPresentationTests.Capture(h,output,reduced?"reducido":"normal");h.Session.SetPaused(false);Assert.AreEqual(state,JsonUtility.ToJson(h.Session.State));Assert.AreEqual(tick,h.Session.Tick);}
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Report{space=space,confirmed=confirmed,map=showMap,tick=tick,music=h.Presentation.Audio.AtmosphereMusicId},true));
                h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
            }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(EcosReview.Key,false);ReviewProfiles.ReducedMotion=mode;Time.timeScale=time;AudioListener.volume=volume;}
        }
        [Serializable] sealed class Report {public bool passed=true,preparedFixture=true,human=false,confirmed,map;public string space,music;public long tick;}
    }
}
