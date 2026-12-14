using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RepertoryContinuityTests : ReviewTestScope
    {
        const string Store = WorldGraph.FoundryStore;
        const string Pressure = WorldGraph.FoundryPressure;
        const string Entry = WorldGraph.FoundryEntry;
        const string Ovens = WorldGraph.FoundryOvens;

        sealed class CountedRepository : ISnapshotRepository
        {
            readonly FixtureRepository inner;
            public int Writes { get; private set; }
            public int Attempts { get; private set; }
            public string PathName => inner.PathName;
            public bool Recovered => inner.Recovered;

            public CountedRepository(string profile) => inner = new FixtureRepository(profile);
            public SaveData Load() => inner.Load();

            public SaveData Commit(SaveData data, long revision)
            {
                Attempts++;
                var saved = inner.Commit(data, revision);
                Writes++;
                return saved;
            }

            public void Dispose() => inner.Dispose();
        }

        static string Profile(int previous)
        {
            var ready = new SaveData {
                Content=WorldGraph.ExpeditionContent,
                ExpeditionCount=previous,
                SecondOvensCleared=previous>=2,
                Checkpoint=StableIds.Beyond,
                Temporary=new TemporaryData { Space=StableIds.Beyond, Integrity=100, EncounterCleared=true },
                Equipment=new EquipmentData { Needle=(int)NeedleKind.Thrown, Pulse=(int)PulseForm.Original },
                ClearedSpaces=new[] { StableIds.Encounter, Store, Pressure, Ovens, WorldGraph.FoundryRegulation, WorldGraph.FoundryMain },
                DiscoveredSpaces=new[] { StableIds.Encounter, StableIds.Beyond, StableIds.Bank, Entry, Store, Pressure, Ovens,
                    WorldGraph.FoundryRegulation, WorldGraph.FoundryMain, WorldGraph.Regulator },
                Restorations=new[] { StableIds.Lighting, WorldGraph.Air, WorldGraph.Draft, WorldGraph.Circuit, WorldGraph.Heat,
                    WorldGraph.ExpeditionCeramic },
                UnlockedRoutes=new[] { WorldGraph.East, WorldGraph.Shortcuts, WorldGraph.OvenRoute, WorldGraph.MainRoute,
                    WorldGraph.InternalShortcut, WorldGraph.FoundryShortcut }
            };
            Assert.That(ready.Valid(),Is.True);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"repertorio");
            using var repository=new FixtureRepository(profile);
            repository.Commit(ready,0);
            return profile;
        }

        static GameSession Open(string profile, out CountedRepository repo)
        {
            repo=new CountedRepository(profile);
            try
            {
                return new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,downstream:true,
                    archiveRun:true,renacerCombat:true,renacerExpansion:true,repertory:true,
                    foundryIncursionR28:true,tramaOrientationEdition:true,dungeonAccessEdition:true);
            }
            catch
            {
                repo.Dispose();
                throw;
            }
        }

        static void Cross(GameSession session, CountedRepository repo, string room)
        {
            int before=repo.Writes;
            long revision=session.State.Revision;
            Assert.That(session.Travel(room),Is.True,room);
            Assert.That(repo.Writes-before,Is.EqualTo(1),"escrituras del cruce a "+room);
            Assert.That(session.State.Revision,Is.EqualTo(revision+1));
        }

        static void Win(GameSession session, CountedRepository repo)
        {
            Assert.That(session.Combat.Completed,Is.False);
            Assert.That(session.Combat.Enemies.Exists(enemy=>enemy.Alive),Is.True);
            Assert.That(session.State.Temporary.EncounterCleared,Is.False);
            int writes=repo.Writes;
            string room=session.State.Temporary.Space;
            var facts=new List<Fact>();
            session.Changed+=facts.Add;
            foreach (var enemy in session.Combat.Enemies)
                if (enemy.Alive) session.Combat.DamageEnemy(enemy,100);
            session.Step(.01f,default);
            session.Changed-=facts.Add;
            Assert.That(session.Combat.Completed,Is.True);
            Assert.That(facts.Count(f=>f.Kind=="encounter.complete" && f.Space==room),Is.EqualTo(1));
            Assert.That(repo.Writes-writes,Is.EqualTo(1),"primera victoria");
            var saved=repo.Load();
            Assert.That(saved.Temporary.EncounterCleared,Is.True);
            Assert.That(saved.ClearedSpaces,Does.Contain(room));
        }

        static void Hold(GameSession session, CountedRepository repo, string action, List<string> issues, bool reopening=false)
        {
            Assert.That(session.Combat.Completed,Is.True,action);
            Assert.That(session.Combat.Enemies.Exists(enemy=>enemy.Alive),Is.False,action);
            string main=repo.PathName, backup=main+".bak";
            byte[] mainBefore=File.ReadAllBytes(main), backupBefore=File.ReadAllBytes(backup);
            long revision=session.State.Revision, tick=session.Tick;
            int writes=repo.Writes, attempts=repo.Attempts;
            DateTime mainTime=File.GetLastWriteTimeUtc(main), backupTime=File.GetLastWriteTimeUtc(backup);
            var facts=new List<Fact>();
            session.Changed+=facts.Add;
            for (int i=0;i<120;++i) session.Step(.01f,default);
            session.Changed-=facts.Add;
            int clears=facts.Count(f=>f.Kind=="encounter.complete");
            TestContext.WriteLine($"{session.State.Temporary.Space}|{session.State.ExpeditionCount}|{action}|{tick}->{session.Tick}|" +
                $"revision {revision}->{session.State.Revision}|writes {repo.Writes-writes}|events {clears}");
            if (repo.Writes!=writes || repo.Attempts!=attempts || (reopening && attempts!=0))
                issues.Add($"{action} | escrituras {repo.Writes-writes}, intentos {repo.Attempts-attempts}, constructor {attempts}");
            if (clears!=0 || session.State.Revision!=revision || session.Tick-tick!=120)
                issues.Add($"{action} | despejes {clears}, revisión {revision}->{session.State.Revision}, ticks {session.Tick-tick}");
            if (!File.ReadAllBytes(main).SequenceEqual(mainBefore) || !File.ReadAllBytes(backup).SequenceEqual(backupBefore) ||
                File.GetLastWriteTimeUtc(main)!=mainTime || File.GetLastWriteTimeUtc(backup)!=backupTime)
                issues.Add(action+" | guardado o respaldo cambiado");
        }

        static void Reopen(string profile, string room, List<string> issues)
        {
            for(int i=1;i<=2;++i)
            {
                using var session=Open(profile,out var repo);
                Assert.That(session.State.Temporary.Space,Is.EqualTo(room));
                Hold(session,repo,"Continuar "+i,issues,reopening:true);
            }
        }

        [TestCase(Store,3)]
        [TestCase(Pressure,3)]
        [TestCase(Pressure,4)]
        public void RepertoryVictorySurvivesReentryAndTwoContinues(string room, int visit)
        {
            string profile=Profile(visit-1);
            var issues=new List<string>();
            using (var session=Open(profile,out var repo))
                {
                    Cross(session,repo,Entry);
                    Assert.That(session.State.ExpeditionCount,Is.EqualTo(visit));
                    Cross(session,repo,Store);
                    if(room==Pressure)
                    {
                        if(visit==3) Win(session,repo);
                        Cross(session,repo,Pressure);
                    }
                    Assert.That(session.Combat.RepertoryEncounter,Is.True);
                    Win(session,repo);
                    Hold(session,repo,"tras victoria",issues);
                    Cross(session,repo,room==Store?Entry:Store);
                    Cross(session,repo,room);
                    Hold(session,repo,"reentrada",issues);
                }
            Reopen(profile,room,issues);
            Assert.That(issues,Is.Empty,string.Join(Environment.NewLine,issues));
        }

        [Test]
        public void FourthVisitKeepsThirdStoreClearWithOnlyTheTravelWrite()
        {
            string profile=Profile(2);
            var issues=new List<string>();
            using (var session=Open(profile,out var repo))
            {
                Cross(session,repo,Entry);
                Cross(session,repo,Store);
                Assert.That(session.Combat.RepertoryEncounter,Is.True);
                Win(session,repo);
                Cross(session,repo,Entry);
                Cross(session,repo,StableIds.Beyond);
                Cross(session,repo,Entry);
                Assert.That(session.State.ExpeditionCount,Is.EqualTo(4));
                Assert.That(session.State.ClearedSpaces,Does.Contain(Store));
                Assert.That(session.State.ClearedSpaces,Does.Not.Contain(Pressure));
                Cross(session,repo,Store);
                Hold(session,repo,"Almacén Cuarta tras cruce",issues);
            }
            Reopen(profile,Store,issues);
            Assert.That(issues,Is.Empty,string.Join(Environment.NewLine,issues));
        }
    }
}
