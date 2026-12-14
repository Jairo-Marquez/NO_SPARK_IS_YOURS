using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class P10AudioTests : ReviewTestScope
    {
        const string Atlas = "NoSpark.Fundicion.Expedition.C08Atlas";
        const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const string MenuAudio = "NoSpark/Renacimiento/Audio/Menu/";
        static bool Before => Environment.GetCommandLineArgs().Contains("-p10-baseline");

        [UnityTest]
        public IEnumerator MenuRecordsRealMusicControlsAndNavigation()
        {
            using var scope = new MixScope();
            EditorSceneManager.OpenScene(R04Menu.ScenePath, OpenSceneMode.Single);
            yield return new EnterPlayMode(false);
            var menu = Object.FindAnyObjectByType<R04Menu>();
            Assert.That(menu && menu.Audio != null, Is.True);
            menu.Input.Map.Disable();
            var audio = menu.Audio;
            var listener = menu.GetComponentInChildren<AudioListener>();
            Assert.That(listener, Is.Not.Null);
            var recorder = listener.gameObject.AddComponent<R04AudioCapture>();
            Action tick = () => audio.Tick(false);
            yield return WaitAudio(1.05, tick);
            Assert.That(audio.Music.isPlaying && audio.Ambient.isPlaying);
            ResetLoops(menu.transform);
            recorder.Begin();
            yield return WaitAudio(.5, tick);
            audio.Cue(MenuAudio + "ui_focus", .14f);
            yield return WaitAudio(.55, tick);
            audio.Cue(MenuAudio + "ui_accept", .23f);
            yield return WaitAudio(.7, tick);
            audio.Cue(MenuAudio + "ui_back");
            yield return WaitAudio(3.8, tick);
            Finish(recorder, "menu", menu.transform);

            ReviewProfiles.Master = 0;
            yield return WaitAudio(.22, tick);
            recorder.Begin();
            audio.Cue(MenuAudio + "ui_focus", .14f);
            yield return WaitAudio(.65, tick);
            Finish(recorder, "menu-silencio", menu.transform, silent: true);
            ReviewProfiles.Master = 1;
            ReviewProfiles.Ambience = 0;
            yield return WaitAudio(.18, tick);
            Assert.That(audio.Music.volume, Is.Zero);
            Assert.That(audio.Ambient.volume, Is.Zero);
            recorder.Begin();
            audio.Cue(MenuAudio + "ui_accept", .23f);
            yield return WaitAudio(.68, tick);
            Finish(recorder, "menu-solo-efecto", menu.transform);
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator CampaignRecordsSectorsAndFactMixThroughTheListener()
        {
            using var scope = new MixScope();
            (string label, SaveData seed, string music)[] setups =
            {
                ("patio", FoundryExpeditionReview.InitialSnapshot(trama: true), "mus_patio"),
                ("fundicion", SeedOf(typeof(CampaignEnemyExpansionTests), WorldGraph.FoundryPressure), "mus_fundicion"),
                ("vivero", MechanismDefenseTests.Seed(), "mus_vivero_riego"),
                ("embalse", CanalSeed(), "mus_embalse"),
                ("archivo", SeedOf(typeof(CampaignEnemyExpansionTests), WorldGraph.EchoTurns), "mus_archivo"),
                ("campana", SeedOf(typeof(RicochetSceneTests), WorldGraph.FoundryMain), "mus_campana")
            };
            foreach (var setup in setups) Assert.That(setup.seed.Valid(), Is.True, setup.label);
            R01Host host = null;
            try
            {
                for (int i = 0; i < setups.Length; i++)
                {
                    var setup = setups[i];
                    string profile = Path.Combine(FixtureRepository.AllowedRoot, "p10-" + setup.label);
                    using (var repo = new FixtureRepository(profile)) repo.Commit(setup.seed, 0);
                    R01Host.FixtureOverride = profile;
                    if (i == 0)
                    {
                        EditorSceneManager.OpenScene(R01Host.ScenePath, OpenSceneMode.Single);
                        yield return new EnterPlayMode(false);
                    }
                    else yield return SceneManager.LoadSceneAsync(R01Host.ScenePath, LoadSceneMode.Single);
                    double until = Time.realtimeSinceStartupAsDouble + 30;
                    while (((host = Object.FindAnyObjectByType<R01Host>()) == null || !host.Ready) &&
                           Time.realtimeSinceStartupAsDouble < until) yield return null;
                    Assert.That(host && host.Ready, Is.True, host ? host.Error : "R01Host");
                    host.enabled = false;
                    host.ResumeFromUI();
                    var s = host.Session;
                    var audio = host.Presentation.Audio;
                    var recorder = host.View.GetComponent<R04AudioCapture>();
                    Assert.That(recorder, Is.Not.Null);
                    Assert.That(s.State.Temporary.Space, Is.EqualTo(setup.seed.Temporary.Space));
                    Action tick = () => audio.Tick(false);
                    yield return WaitAudio(1.15, tick);
                    Assert.That(audio.AtmosphereMusicId, Is.EqualTo(setup.music), setup.label);
                    ResetLoops(host.transform);
                    recorder.Begin();
                    yield return WaitAudio(4.0, tick);
                    Finish(recorder, setup.label, host.transform);

                    if (setup.label == "patio") yield return TripAndLoop(host, recorder);
                    if (setup.label == "fundicion" || setup.label == "vivero" || setup.label == "campana")
                        yield return CueTake(host, recorder, setup.label);
                    host.ReleaseForReview();
                    host = null;
                    using var verify = new FixtureRepository(profile);
                    var persisted = verify.Load();
                    Assert.That(!verify.Recovered && persisted.Valid() && persisted.Schema == 2, Is.True);
                    TestContext.WriteLine($"P10_PROFILE {profile} {persisted.Revision}");
                }
            }
            finally
            {
                if (host) host.ReleaseForReview();
                R01Host.FixtureOverride = null;
            }
            yield return new ExitPlayMode();
        }

        [UnityTest] public IEnumerator RealCampanaKeepsBothWarningsAndThreeClosurePhases() => RealEncounter(true);
        [UnityTest] public IEnumerator RealDefenseSoundsItsWarningsAndConfirmedVictory() => RealEncounter(false);

        static IEnumerator RealEncounter(bool campana)
        {
            using var scope = new MixScope();
            string tag = campana ? "campana-real" : "defensa-real";
            var seed = campana ? SeedOf(typeof(RicochetSceneTests), WorldGraph.FoundryMain) : MechanismDefenseTests.Seed(78);
            if (campana) seed.Temporary.BounceNeedle = false;
            string profile = Path.Combine(FixtureRepository.AllowedRoot, "p10-" + tag);
            using (var repo = new FixtureRepository(profile)) repo.Commit(seed, 0);
            R01Host host = null;
            try
            {
                R01Host.FixtureOverride = profile;
                EditorSceneManager.OpenScene(R01Host.ScenePath, OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                // Restore the runner lock released at Play entry, as in NoriaMenuTests.
                // EditModeRunner.Dispose releases it after the result is recorded.
                EditorApplication.LockReloadAssemblies();
                double limit = Time.realtimeSinceStartupAsDouble+30;
                while (((host = Object.FindAnyObjectByType<R01Host>()) == null || !host.Ready) &&
                       Time.realtimeSinceStartupAsDouble < limit) yield return null;
                Assert.That(host && host.Ready, Is.True, host ? host.Error : "R01Host");
                host.enabled = false;
                host.ResumeFromUI();
                var s = host.Session;
                var combat = s.Combat;
                var audio = host.Presentation.Audio;
                var physics = (IWorldPhysics)typeof(R01Host).GetField("physics", Private).GetValue(host);
                var method = (campana ? typeof(CampanaSceneTests) : typeof(MechanismDefenseSceneTests))
                    .GetMethod(campana ? "CombatInput" : "DefenseInput", PrivateStatic);
                var args = campana ? new object[] {combat,physics,null} : new object[] {combat,physics};
                var facts = new List<Fact>();
                s.Changed += facts.Add;
                var recorder = host.View.GetComponent<R04AudioCapture>();
                Action tick = () => host.Presentation.Tick(0);
                yield return WaitAudio(1.03, tick);

                // Starting the encounter rebuilds the presentation. Inspect the currently visible gauge.
                SpriteRenderer CurrentGauge() => host.GetComponentsInChildren<SpriteRenderer>()
                    .Single(r => r.name == "Canal visible" && r.gameObject.activeInHierarchy);
                if (!campana)
                {
                    var gauge = CurrentGauge();
                    Assert.That(gauge.enabled && gauge.gameObject.activeInHierarchy, Is.True, tag);
                    Assert.That(Mathf.DeltaAngle(45f, gauge.transform.localEulerAngles.z), Is.EqualTo(0f).Within(.1f), tag);
                }
                recorder.Begin();
                if (!campana)
                {
                    var destination = new V(2.15f,.05f);
                    for (int i=0; i<350 && V.Distance(combat.Player.Position,destination)>.1f; i++)
                        s.Step(.02f,new FrameInput{Move=(destination-combat.Player.Position).normalized});
                    Assert.That(s.DefenseInteractionAvailable && s.Interact(), Is.True);
                }
                bool warningVisibleMuted = false;
                bool overlapping = false;
                int peakVoices = 0;
                float elapsedStart = combat.Elapsed;
                double next = AudioSettings.dspTime;
                limit = Time.realtimeSinceStartupAsDouble + 73;
                while ((campana ? !combat.Completed : combat.DefenseActive) &&
                       !s.Defeated && Time.realtimeSinceStartupAsDouble < limit)
                {
                    int catchup = 0;
                    while (AudioSettings.dspTime >= next && catchup++ < 4)
                    {
                        if (!campana && !combat.DefenseActive) break;
                        s.Step(.02f, (FrameInput)method.Invoke(null,args));
                        next += .02;
                    }
                    tick();
                    peakVoices = Math.Max(peakVoices, audio.ActiveVoices);

                    bool warning = campana
                        ? combat.CampanaPrimaryWarning && combat.CampanaSecondaryWarning
                        : combat.DefenseAttacker?.AttackState == 1;
                    if (warning && !warningVisibleMuted)
                    {
                        float volume = ReviewProfiles.Master;
                        ReviewProfiles.Master = 0;
                        tick();
                        if (campana)
                            warningVisibleMuted = host.GetComponentsInChildren<SpriteRenderer>()
                                .Any(r => r.enabled && r.gameObject.activeInHierarchy && r.name == "Campana · corredor 2 discontinuo");
                        else
                        {
                            // L09/L10 signal the attack on the distributor itself and in the HUD.
                            var gauge = CurrentGauge();
                            var size = Vector3.Scale(gauge.sprite.bounds.size, gauge.transform.localScale);
                            warningVisibleMuted = gauge.enabled && gauge.gameObject.activeInHierarchy && gauge.color.a > 0 &&
                                Mathf.Abs(Mathf.DeltaAngle(0, gauge.transform.localEulerAngles.z)) < .1f &&
                                size.x > 0 && size.y > 2 * size.x &&
                                R04Presentation.DefenseStatus(s) == "¡Ataque al distribuidor!";
                        }
                        ReviewProfiles.Master = volume;
                        tick();
                    }
                    if (warning)
                    {
                        var voices = audio.AtmosphereSnapshot().sources.Where(a=>a.playing && !a.loop).ToArray();
                        overlapping |= campana
                            ? voices.Count(a=>a.clip=="campana_warning"||a.clip=="campana_secondary")>=2
                            : voices.Any(a=>a.clip=="defense_warning")&&voices.Length>=2;
                    }
                    yield return null;
                }

                Assert.That(s.Defeated, Is.False, tag);
                Assert.That(peakVoices, Is.InRange(1,6));
                Assert.That(warningVisibleMuted, Is.True, tag);
                Assert.That(overlapping, Is.True, tag);
                if (campana)
                {
                    Assert.That(combat.Completed, Is.True);
                    Assert.That(facts.Count(f=>f.Kind=="enemy.damage" && f.Detail==combat.RedesignedCampana.Id), Is.EqualTo(3));
                    Assert.That(facts.Any(f=>f.Kind=="campana.steam.warning"), Is.True);
                    Assert.That(audio.AtmosphereEvents.Any(e=>e.kind=="music.transition"&&e.clip=="mus_campana_2"), Is.True);
                    Assert.That(audio.AtmosphereEvents.Any(e=>e.kind=="music.transition"&&e.clip=="mus_campana_3"), Is.True);
                }
                else
                {
                    Assert.That(s.State.DefenseVictory, Is.True);
                    Assert.That(facts.Where(f=>f.Kind=="defense.wave").Select(f=>(int)f.Amount), Is.EqualTo(new[]{1,2,3,4}));
                    Assert.That(facts.Any(f=>f.Kind=="defense.hit"), Is.True);
                    AssertPlayed(audio,"defense.victory");
                }
                yield return WaitAudio(.85,tick);
                Finish(recorder,tag,host.transform);
                string evidence = EvidenceFile($"p10-{tag}-hechos.json");
                File.WriteAllText(evidence, JsonUtility.ToJson(audio.AtmosphereSnapshot(), true));
                TestContext.WriteLine("P10_FACTS "+evidence);
                TestContext.WriteLine($"P10_REAL {tag} sim={combat.Elapsed-elapsedStart:F3} voices={peakVoices} overlap={overlapping} visualMute={warningVisibleMuted}");
                long revision = s.State.Revision;
                host.ReleaseForReview();
                host = null;
                using var verify = new FixtureRepository(profile);
                var saved = verify.Load();
                Assert.That(!verify.Recovered && saved.Schema==2 && saved.Revision==revision, Is.True);
                TestContext.WriteLine($"P10_PROFILE {profile} {revision}");
            }
            finally
            {
                if (host) host.ReleaseForReview();
                R01Host.FixtureOverride = null;
            }
            yield return new ExitPlayMode();
        }


        static SaveData SeedOf(Type fixture, string room) =>
            (SaveData)fixture.GetMethod("Seed", PrivateStatic).Invoke(null, new object[] {room});

        static SaveData CanalSeed()
        {
            var seed = MechanismDefenseTests.Seed();
            seed.Temporary.Space = seed.Checkpoint = WorldGraph.Canal;
            return seed;
        }

        static IEnumerator TripAndLoop(R01Host host, R04AudioCapture recorder)
        {
            var s = host.Session;
            var audio = host.Presentation.Audio;
            Action tick = () => audio.Tick(false);
            var edge = s.Connections.Single(e => e.From == StableIds.Bank && e.To == StableIds.Encounter);
            Assert.That(s.RouteOpen(edge), Is.True);
            recorder.Begin();
            yield return WaitAudio(.65, tick);
            var target = WorldGraph.DoorArrival(edge);
            for (int i = 0; i < 500 && V.Distance(s.Combat.Player.Position, target) > .09f; i++)
                s.Step(.02f, new FrameInput { Move = (target-s.Combat.Player.Position).normalized });
            Assert.That(s.Interact(), Is.True);
            typeof(R01Host).GetMethod("Rebuild", Private).Invoke(host, new object[] { true });
            yield return WaitAudio(5.2, tick);
            Assert.That(s.State.Temporary.Space, Is.EqualTo(StableIds.Encounter));
            Assert.That(audio.AtmosphereMusicId, Is.EqualTo("mus_lavadero"));
            Finish(recorder, "patio-a-lavadero", host.transform);

            var playing = host.GetComponentsInChildren<AudioSource>().Single(a => a.isPlaying && a.clip && a.clip.name == audio.AtmosphereMusicId);
            playing.timeSamples = playing.clip.samples - Mathf.RoundToInt(playing.clip.frequency*.45f);
            double dsp = AudioSettings.dspTime;
            recorder.Begin();
            yield return WaitAudio(1.4, tick);
            Assert.That(playing.time, Is.LessThan(1.5f));
            Finish(recorder, "lavadero-union", host.transform);
            TestContext.WriteLine($"P10_LOOP {playing.clip.name} {playing.clip.samples} {playing.clip.frequency} {AudioSettings.dspTime-dsp:F3}");

            recorder.Begin();
            yield return WaitAudio(.35, tick);
            s.SetPaused(true);
            int position = playing.timeSamples;
            int cues = audio.AcceptedCues;
            FactTo(audio, s, "player.damage", "", s.Tick+120);
            yield return WaitAudio(.9, tick);
            Assert.That(playing.timeSamples, Is.EqualTo(position).Within(1024));
            Assert.That(audio.AcceptedCues, Is.EqualTo(cues));
            s.SetPaused(false);
            yield return WaitAudio(.65, tick);
            Assert.That(playing.timeSamples, Is.GreaterThan(position+2048));
            Finish(recorder, "lavadero-pausa", host.transform);
            ReviewProfiles.Effects = 0;
            ReviewProfiles.Ambience = 0;
            yield return WaitAudio(.2, tick);
            recorder.Begin();
            FactTo(audio, s, "player.damage", "", s.Tick+121);
            yield return WaitAudio(.65, tick);
            Finish(recorder, "lavadero-silencio", host.transform, silent: true);
            ReviewProfiles.Effects = ReviewProfiles.Ambience = 1;
        }

        static IEnumerator CueTake(R01Host host, R04AudioCapture recorder, string sector)
        {
            var s = host.Session;
            var audio = host.Presentation.Audio;
            Action tick = () => audio.Tick(false);
            ResetLoops(host.transform);
            recorder.Begin();
            yield return WaitAudio(.45, tick);
            long ordinal = s.Tick+100;
            void Sample(string kind, string detail = "", float amount = 0, long execution = 0)
                => FactTo(audio, s, kind, detail, ordinal++, amount, execution);

            if (sector == "campana")
            {
                // Paired fixture of real Fact IDs at fixed timings. The game state stays fixed.
                string bell = s.Combat.RedesignedCampana.Id;
                for (int i = 0; i < 7; i++) Sample("enemy.damage", "fixture-impact", 20, i+1);
                Sample("enemy.warning", bell, 1);
                Sample("campana.corridor.warning", bell, 1);
                Sample("campana.steam.warning", bell, 1.2f);
                int voices = audio.ActiveVoices;
                Assert.That(voices, Is.InRange(1, 6));
                yield return WaitAudio(.60, tick);
                Sample("enemy.warning", bell, 2);
                Sample("campana.corridor.warning", bell, 2);
                yield return WaitAudio(.47, tick);
                Sample("campana.corridor.hit", bell, 1);
                Sample("campana.steam.active", bell, 1.5f);
                yield return WaitAudio(.60, tick);
                Sample("campana.corridor.hit", bell, 2);
                Sample("enemy.damage", bell, 1, 77);
                if (!Before)
                {
                    AssertPlayed(audio, "campana.corridor.warning");
                    AssertPlayed(audio, "campana.steam.warning");
                    Assert.That(audio.AtmosphereEvents.Count(e => e.kind == "campana.corridor.warning" && e.played), Is.EqualTo(2));
                    Assert.That(audio.AtmosphereEvents.Count(e => e.kind == "enemy.warning" && e.played), Is.Zero);
                    Assert.That(audio.AtmosphereEvents.Any(e => e.kind == "enemy.damage" && e.clip == "campana_cierre" && e.played), Is.True);
                }
            }
            else if (sector == "vivero")
            {
                for (int i = 0; i < 7; i++) Sample("enemy.damage", "fixture-impact", 14, i+1);
                Sample("defense.wave", "p06.fixture", 2);
                Sample("defense.warning", "p06.fixture", CombatWorld.DefenseWarningSeconds);
                Sample("enemy.warning", s.Combat.Enemies[0].Id);
                Assert.That(audio.ActiveVoices, Is.LessThanOrEqualTo(6));
                yield return WaitAudio(.9, tick);
                Sample("defense.hit", "p06.fixture", 1);
                yield return WaitAudio(.6, tick);
                Sample("defense.lost", "p06.fixture");
                yield return WaitAudio(.9, tick);
                Sample("defense.victory", "", 30);
                if (!Before)
                {
                    AssertPlayed(audio, "defense.wave");
                    AssertPlayed(audio, "defense.warning");
                    AssertPlayed(audio, "defense.hit");
                    AssertPlayed(audio, "defense.victory");
                    AssertPlayed(audio, "defense.lost");
                }
            }
            else
            {
                string soot = s.Combat.Enemies.Single(e => e.Role == EnemyRole.SootRondador).Id;
                Sample("soot.warning", soot, .65f);
                yield return WaitAudio(.48, tick);
                Sample("soot.strike", soot);
                Sample("projectile.emitted", "Player", 0, 61);
                yield return WaitAudio(.24, tick);
                Sample("projectile.bounce", "wall", 1, 61);
                yield return WaitAudio(.17, tick);
                Sample("projectile.bounce", "wall", 2, 61);
                Sample("enemy.damage", soot, 20, 61);
                yield return WaitAudio(.45, tick);
                Sample("nest.warning", "p05.nest", .9f);
                yield return WaitAudio(.35, tick);
                Sample("picket.spawned", "p05.picket", 1);
                yield return WaitAudio(.42, tick);
                Sample("picket.warning", "p05.picket", 1.1f);
                yield return WaitAudio(.8, tick);
                Sample("picket.detonated", "p05.picket");
                yield return WaitAudio(.56, tick);
                Sample("restoration.confirmed", WorldGraph.Heat);
                if (!Before)
                {
                    foreach(string kind in new[] {"soot.warning","soot.strike","projectile.emitted","projectile.bounce",
                        "nest.warning","picket.spawned","picket.warning","picket.detonated","restoration.confirmed"})
                        AssertPlayed(audio, kind);
                }
            }
            yield return WaitAudio(1.5, tick);
            Finish(recorder, sector+"-senales", host.transform);
            string file = EvidenceFile($"p10-{sector}-hechos.json");
            File.WriteAllText(file, JsonUtility.ToJson(audio.AtmosphereSnapshot(), true));
            TestContext.WriteLine("P10_FACTS " + file);
        }

        static void AssertPlayed(R04Audio audio, string kind) =>
            Assert.That(audio.AtmosphereEvents.Any(e => e.kind == kind && e.played), Is.True, kind);

        static void FactTo(R04Audio audio, GameSession s, string kind, string detail, long tick, float amount = 0, long execution = 0)
            => audio.Fact(new Fact(kind, detail, s.State.Temporary.Space, s.Id, s.Generation, tick, execution, amount));

        static void ResetLoops(Transform root)
        {
            foreach (var source in root.GetComponentsInChildren<AudioSource>())
                if (source.isPlaying)
                {
                    if (source.loop) source.timeSamples = 0;
                    else source.Stop();
                }
        }

        static IEnumerator WaitAudio(double seconds, Action tick)
        {
            double target = AudioSettings.dspTime + seconds;
            double timeout = Time.realtimeSinceStartupAsDouble + seconds + 8;
            while (AudioSettings.dspTime < target && Time.realtimeSinceStartupAsDouble < timeout)
            {
                tick();
                yield return null;
            }
            Assert.That(AudioSettings.dspTime, Is.GreaterThanOrEqualTo(target), "No Unity audio DSP clock");
        }

        static void Finish(R04AudioCapture recorder, string tag, Transform owner, bool silent = false)
        {
            string path = Path.Combine(ReviewRoot.Captures, $"p10-{tag}.wav");
            recorder.Finish(path);
            Assert.That(recorder.SampleCount, Is.GreaterThan(8192));
            if (!Before) Assert.That(recorder.Clipped, Is.Zero, tag);
            if (silent) Assert.That(recorder.Peak, Is.LessThan(.0001f), tag);
            else Assert.That(recorder.Peak, Is.GreaterThan(.005f), tag);
            var loops = owner.GetComponentsInChildren<AudioSource>().Where(a => a.isPlaying && a.loop)
                .Select(a => a.clip.name + "/" + a.volume.ToString("F3"));
            TestContext.WriteLine($"P10_PCM {path}");
            TestContext.WriteLine($"P10_SIGNAL {tag} samples={recorder.SampleCount} peak={recorder.Peak:F6} rms={recorder.Rms:F6} clipped={recorder.Clipped} loops={string.Join(",", loops)}");
        }

        sealed class MixScope : IDisposable
        {
            readonly bool atlas = SessionState.GetBool(Atlas, false);
            readonly float master = ReviewProfiles.Master, ambience = ReviewProfiles.Ambience, effects = ReviewProfiles.Effects;
            readonly float listener = AudioListener.volume;
            public MixScope()
            {
                SessionState.SetBool(Atlas, true);
                ReviewProfiles.Master = ReviewProfiles.Ambience = ReviewProfiles.Effects = 1;
                AudioListener.volume = 1;
            }
            public void Dispose()
            {
                SessionState.SetBool(Atlas, atlas);
                ReviewProfiles.Master = master;
                ReviewProfiles.Ambience = ambience;
                ReviewProfiles.Effects = effects;
                AudioListener.volume = listener;
            }
        }
    }
}

