using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using Object=UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class AlbaAudioTests : ReviewTestScope
    {
        const string PathRoot="NoSpark/Renacimiento/Audio/Alba/";
        static readonly string[] Stems={"noria","respuesta","pulso","tormenta","guardian"};
        const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;

        [Test]
        public void ScoresShareTheClockAndAllSurfacesHaveThreeTakes()
        {
            var sources=Stems.Select(id=>Resources.Load<AudioClip>(PathRoot+id)).ToArray();
            foreach(var clip in sources)
            {
                Assert.IsNotNull(clip);
                Assert.AreEqual(24000,clip.frequency,clip.name);
                Assert.AreEqual(1440000,clip.samples,clip.name);
                Assert.AreEqual(2,clip.channels,clip.name);
            }
            var takes=new System.Collections.Generic.HashSet<AudioClip>();
            for(int surface=0;surface<5;surface++)
                for(int variant=0;variant<3;variant++)
                {
                    var take=Resources.Load<AudioClip>(PathRoot+"paso"+surface+variant);
                    Assert.IsNotNull(take);
                    Assert.IsTrue(takes.Add(take));
                    Assert.That(take.length,Is.InRange(.12f,.30f));
                }
            foreach(var cue in new[]{"galeria","abrigo","taller","rueda","umbral","guardian_aviso",
                "escudo","quiebre","tesoro","opcion","destello","alerta","atlas","victoria","perdida",
                "relevo","reloj","segundo","tela","troquel","paso_hoja","dardo","rebote","cambio","brasa"})
                Assert.IsNotNull(Resources.Load<AudioClip>(PathRoot+cue),cue);
            foreach(var group in new[]{
                new[]{"Audio/P10/mus_campana","Audio/P10/mus_campana_2","Audio/P10/mus_campana_3"},
                new[]{"RenacerR18/r18_amarre","RenacerR18/r18_arrastre"},
                new[]{"RenacerR08C/audio/chase-body","RenacerR08C/audio/chase-rhythm"}})
            {
                var clips=group.Select(s=>Resources.Load<AudioClip>("NoSpark/Renacimiento/"+s)).ToArray();
                foreach(var clip in clips)
                {
                    Assert.IsNotNull(clip);
                    Assert.AreEqual(clips[0].frequency,clip.frequency);
                    Assert.AreEqual(clips[0].samples,clip.samples);
                }
            }
        }

        [Test]
        public void EntryAreasDoNotFallBackToGenericExploration()
        {
            var choose=typeof(R04Audio).GetMethod("ArrivalMusic",BindingFlags.Static|BindingFlags.NonPublic);
            Assert.IsNotNull(choose);
            foreach(var (room,expected) in new[]{
                (WorldGraph.ArrivalGallery,"primera_luz"),(WorldGraph.ArrivalWater,"primera_luz"),
                (WorldGraph.RescueRefuge,"primer_hogar"),(WorldGraph.RescueDungeon,"subsuelo"),
                (WorldGraph.RescueCrossing,"subsuelo"),(WorldGraph.RescueCell,"subsuelo"),
                (WorldGraph.FirstDeliveryHall,"hallazgo")})
            {
                var id=(string)choose.Invoke(null,new object[]{room,"fallback"});
                Assert.AreEqual(expected,id,room);
                Assert.IsNotNull(Resources.Load<AudioClip>(PathRoot+id),room);
            }
            Assert.AreEqual("mus_campana_3",choose.Invoke(null,new object[]{WorldGraph.FoundryMain,"mus_campana_3"}));
        }

        [Test]
        public void EachTerritoryHasDistinctMusicAndFoleyFollowsTheRoom()
        {
            var themes=new System.Collections.Generic.HashSet<AudioClip>();
            foreach(string pair in new[]{
                "Audio/P10/mus_patio Audio/P10/amb_patio",
                "Audio/P10/mus_fundicion Audio/P10/amb_fundicion",
                "AtmosphereT064/mus_embalse Audio/P10/amb_embalse",
                "RenacerR19/r19_regado Audio/P10/amb_vivero",
                "Ecos/mus_archivo RenacerR10/r10_archivo",
                "RenacerR11/r11_tema RenacerR11/r11_cauce",
                "RenacerR21/r21_ladera RenacerR21/r21_ambiente",
                "RenacerR22/r22_calices RenacerR22/r22_ambiente",
                "RenacerR23/r23_mojones RenacerR23/r23_ambiente",
                "RenacerR24/r24_llaves RenacerR24/r24_ambiente",
                "RenacerR25/r25_plaza RenacerR25/r25_ambiente",
                "RenacerR26/r26_casas RenacerR26/r26_ambiente"})
            {
                var paths=pair.Split(' ');
                var music=Resources.Load<AudioClip>("NoSpark/Renacimiento/"+paths[0]);
                var bed=Resources.Load<AudioClip>("NoSpark/Renacimiento/"+paths[1]);
                Assert.IsNotNull(music,paths[0]);
                Assert.IsTrue(themes.Add(music),paths[0]);
                Assert.IsNotNull(bed,paths[1]);
                Assert.AreNotSame(music,bed);
            }
            var material=typeof(R04Audio).GetMethod("FloorAt",BindingFlags.Static|BindingFlags.NonPublic);
            Assert.IsNotNull(material);
            foreach(var (room,expected) in new[]{
                (StableIds.Bank,0),(WorldGraph.RescueRefuge,1),(WorldGraph.EchoTurns,1),
                (WorldGraph.ArrivalWater,2),(WorldGraph.Canal,2),(WorldGraph.ReturnSluice,2),
                (WorldGraph.Beds,3),(WorldGraph.RescueDungeon,3),
                (WorldGraph.FoundryEntry,4),(WorldGraph.FoundryPressure,4)})
                Assert.AreEqual(expected,material.Invoke(null,new object[]{room}),room);
        }

        static IEnumerator Pump(R04Audio audio,double seconds,Action frame=null)
        {
            double end=AudioSettings.dspTime+seconds;
            double limit=Time.realtimeSinceStartupAsDouble+seconds+18;
            while(AudioSettings.dspTime<end&&Time.realtimeSinceStartupAsDouble<limit)
            {
                frame?.Invoke();audio.Tick(false);
                yield return null;
            }
            Assert.GreaterOrEqual(AudioSettings.dspTime,end,"Reloj DSP detenido.");
        }
        static void Save(R04AudioCapture rec,string label,bool silence=false)
        {
            string path=Path.Combine(ReviewRoot.Captures,"alba-"+label+".wav");
            rec.Finish(path);
            Debug.Log($"ALBA {label} peak={rec.Peak:F6} rms={rec.Rms:F6} samples={rec.SampleCount} clipped={rec.Clipped} file={path}");
            Assert.Greater(rec.SampleCount,0);
            Assert.AreEqual(0,rec.Clipped);
            if(silence)Assert.Less(rec.Peak,.0001f);
            else Assert.Greater(rec.Peak,.001f);
        }

        [UnityTest]
        public IEnumerator ListenerArenaCombatPauseCardsMuteAndReturn()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            yield return new EnterPlayMode(false);
            EditorApplication.LockReloadAssemblies();
            var root=new GameObject("Prueba auditiva de la Noria");
            root.AddComponent<AudioListener>();
            var recorder=root.AddComponent<R04AudioCapture>();
            float master=ReviewProfiles.Master,amb=ReviewProfiles.Ambience,effects=ReviewProfiles.Effects;
            R04Audio audio=null;
            try
            {
                ReviewProfiles.Master=ReviewProfiles.Ambience=ReviewProfiles.Effects=1;
                audio=new R04Audio(root.transform,true);
                Assert.IsNotNull(audio.Music.clip);
                var menuTrack=audio.Music.clip;
                var observe=typeof(R04Audio).GetMethod("ObserveArena",Hidden);
                var layers=typeof(R04Audio).GetField("layers",Hidden);
                Assert.IsNotNull(observe);Assert.IsNotNull(layers);
                audio.SetPaused(true);
                audio.Context(NoriaRun.Id);
                yield return Pump(audio,.2);
                Assert.IsFalse(audio.Music.isPlaying);
                Assert.IsFalse(audio.Ambient.isPlaying);
                audio.SetPaused(false);
                using var run=new NoriaRun(519,(k,detail,id,amount)=>
                    audio.Fact(new Fact(k,detail,NoriaRun.Id,"noria",0,0,id,amount)));
                void Observe(bool book=false)=>observe.Invoke(audio,new object[]{run,book});
                var sources=(AudioSource[])layers.GetValue(audio);
                Assert.AreEqual(5,sources.Length);
                yield return Pump(audio,1.23,()=>Observe());
                Assert.IsTrue(sources.All(s=>s.isPlaying&&s.loop));
                int drift=sources.Max(s=>s.timeSamples)-sources.Min(s=>s.timeSamples);
                Debug.Log("ALBA stems drift="+drift);
                Assert.LessOrEqual(drift,2048);
                Assert.Greater(sources[0].volume,0);
                Assert.IsTrue(sources.Skip(1).All(s=>s.volume==0));
                recorder.Begin();
                for(int n=0;n<400&&run.State!=NoriaState.Combat;n++){run.Step(.02f,default);Observe();}
                Assert.AreEqual(NoriaState.Combat,run.State);
                yield return Pump(audio,1.05,()=>Observe());
                Assert.Greater(sources[2].volume,0);
                for(int n=0;n<6;n++)
                {
                    for(int i=0;i<40;i++)
                    {
                        audio.Fact(new Fact("projectile.emitted","Player",NoriaRun.Id,"noria",0,0,i,1));
                        audio.Fact(new Fact("enemy.damage","target",NoriaRun.Id,"noria",0,0,i,1));
                    }
                    if(n%2==0)audio.Fact(new Fact("enemy.warning","target",NoriaRun.Id,"noria",0,0,n,1));
                    if(n==3)audio.Fact(new Fact("player.damage","Miga",NoriaRun.Id,"noria",0,0,n,1));
                    Assert.That(audio.ActiveVoices,Is.InRange(1,6));
                    yield return Pump(audio,.155,()=>Observe());
                }
                Assert.Greater(audio.SuppressedCues,100);
                Observe(true);
                yield return Pump(audio,.9,()=>Observe(true));
                Assert.AreEqual(0,sources[2].volume);
                Save(recorder,"combate");
                audio.SetPaused(true);
                yield return Pump(audio,.32);
                Assert.IsFalse(sources.Any(s=>s.isPlaying));
                recorder.Begin();
                yield return Pump(audio,.42);
                Save(recorder,"pausa",true);
                audio.SetPaused(false);
                yield return Pump(audio,.72,()=>Observe());
                Assert.IsTrue(sources.All(s=>s.isPlaying));
                for(int n=0;n<10&&!run.Choosing;n++)
                {
                    foreach(var e in run.Entries)if(e.Actor!=null&&e.Actor.Alive)run.World.DamageEnemy(e.Actor,10000);
                    run.Step(.02f,default);Observe();
                }
                Assert.IsTrue(run.Choosing);
                yield return Pump(audio,.81,()=>Observe());
                Assert.IsTrue(sources.Skip(2).All(s=>s.volume==0));
                ReviewProfiles.Master=0;
                yield return Pump(audio,.32);
                recorder.Begin();
                audio.Fact(new Fact("enemy.warning","target",NoriaRun.Id,"noria",0,0,22,1));
                yield return Pump(audio,.47,()=>Observe());
                Save(recorder,"silencio",true);
                ReviewProfiles.Master=1;
                audio.Context("menu");
                yield return Pump(audio,.5);
                Assert.AreSame(menuTrack,audio.Music.clip);
                Assert.IsTrue(audio.Music.isPlaying);
                Assert.IsTrue(sources.Skip(1).All(s=>s.clip==null&&!s.isPlaying));
                Assert.IsNull(ReviewProfiles.FindLatest());
            }
            finally
            {
                audio?.Dispose();Object.Destroy(root);
                ReviewProfiles.Master=master;ReviewProfiles.Ambience=amb;ReviewProfiles.Effects=effects;
            }
            yield return new ExitPlayMode();
            ReopenEnvironmentAfterPlay();
        }
    }
}

