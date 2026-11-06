using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.H14Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H15Gameplay.Tests
{
    public sealed class RefugeConsequencesTests
    {
        const string Narrative="Assets/NoSpark/World/Data/Trama_Piloto.json";
        const string Scene="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";
        const string RecoveredRecord="world.record.archive.quietud";

        static WorldContent Content()=>JsonUtility.FromJson<WorldContent>(
            AssetDatabase.LoadAssetAtPath<TextAsset>(Narrative).text);

        [TestCase("always",true)]
        [TestCase("firstRescue",false)]
        [TestCase("foundryRestored",false)]
        [TestCase("reservoirRestored",false)]
        [TestCase("archiveRestored",false)]
        [TestCase("clue",false)]
        [TestCase("research",false)]
        public void KnownConditionsMatchFreshAndProgressedProfiles(string condition,bool initiallyMatches)
        {
            Assert.IsTrue(WorldFacts.Known(condition));
            Assert.AreEqual(initiallyMatches,WorldFacts.Matches(new CampaignProfile{worldSeen=null},condition));
            var profile=new CampaignProfile{firstRescue=true,foundryRestored=true,reservoirRestored=true,
                archiveRestored=true,viveroClue=true,foundryResearch=true};
            Assert.IsTrue(WorldFacts.Matches(profile,condition));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("viveroRestored")]
        [TestCase("heartRestored")]
        public void UnknownConditionsNeverMatch(string condition)
        {
            Assert.IsFalse(WorldFacts.Known(condition));
            Assert.IsFalse(WorldFacts.Matches(new CampaignProfile(),condition));
        }

        [TestCase(true,false)]
        [TestCase(false,true)]
        public void CluesAndResearchStillAcceptEitherDistrict(bool vivero,bool foundry)
        {
            var profile=new CampaignProfile{viveroClue=vivero,foundryClue=foundry};
            Assert.IsTrue(WorldFacts.Matches(profile,"clue"));
            Assert.IsFalse(WorldFacts.Matches(profile,"research"));
            profile.viveroResearch=vivero;
            profile.foundryResearch=foundry;
            Assert.IsTrue(WorldFacts.Matches(profile,"research"));
        }

        [TestCase(false,false,false)]
        [TestCase(true,false,false)]
        [TestCase(true,true,false)]
        [TestCase(true,false,true)]
        [TestCase(true,true,true)]
        public void ValidProgressSurvivesReloadWithTheCorrectResidentsAndJournal(bool foundry,bool reservoir,bool archive)
        {
            var save=new OperationSave{profile=new CampaignProfile{foundryRestored=foundry,
                reservoirRestored=reservoir,archiveRestored=archive,worldSeen=null}};
            Assert.IsTrue(save.Validate());
            var content=Content();
            Assert.AreEqual(1,content.version);
            Assert.IsTrue(content.Validate());
            CheckProgress(save.profile,content,foundry,reservoir,archive);
            var reloaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save)).profile;
            CheckProgress(reloaded,content,foundry,reservoir,archive);
            CollectionAssert.AreEqual(CampaignGuide.Journal(save.profile),CampaignGuide.Journal(reloaded));
            foreach(var resident in content.residents)
            {
                var before=WorldFacts.Dialogue(save.profile,resident);
                var after=WorldFacts.Dialogue(reloaded,resident);
                Assert.AreEqual(before.when,after.when);
                CollectionAssert.AreEqual(before.lines,after.lines);
            }
        }

        static void CheckProgress(CampaignProfile profile,WorldContent content,bool foundry,bool reservoir,bool archive)
        {
            var statuses=new[]{foundry,reservoir,archive};
            var markers=new[]{"El horno del refugio vuelve a dar calor","El Embalse vuelve a dar agua","El Archivo está restaurado"};
            var conditions=new[]{"foundryRestored","reservoirRestored","archiveRestored"};
            var journal=CampaignGuide.Journal(profile).ToArray();
            Assert.AreEqual(statuses.Count(x=>x),journal.Length);
            for(int i=0;i<statuses.Length;i++)
            {
                var dialogue=WorldFacts.Dialogue(profile,content.residents[i]);
                Assert.AreEqual(statuses[i],dialogue.lines.Any(line=>line.Contains(markers[i])));
                StringAssert.StartsWith(statuses[i]?conditions[i]+"-":foundry?"foundryRestored-":"always-",dialogue.when);
                Assert.IsFalse(dialogue.lines.Any(line=>line.Contains("sectores aislados")));
                Assert.IsFalse(dialogue.lines.Any(line=>line.Contains("Vivero está restaurado") || line.Contains("Corazón disponible")));
                var service=RefugeConsequences.Services[i];
                Assert.AreEqual(statuses[i]?JournalStatus.New:JournalStatus.Locked,service.Status(profile));
                Assert.AreEqual(statuses[i],journal.Any(entry=>entry.StartsWith(service.Title,StringComparison.Ordinal)));
            }
            Assert.AreEqual(archive?JournalStatus.New:JournalStatus.Locked,RefugeConsequences.ArchiveRecordStatus(profile));
            Assert.IsFalse(journal.Any(line=>line.Contains("Quietud")));
            Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(profile,0,true,true));
            Assert.AreEqual(SectorState.Blocked,WorldFacts.Sector(profile,4,true,true));
        }

        [TestCase(true,false)]
        [TestCase(false,true)]
        [TestCase(true,true)]
        public void ImpossibleProgressDoesNotExposeReadEntriesOrEncode(bool reservoir,bool archive)
        {
            var save=new OperationSave{profile=new CampaignProfile{reservoirRestored=reservoir,archiveRestored=archive,
                worldSeen=new[]{RecoveredRecord,"world.record.service.reservoir","world.record.service.archive"}}};
            Assert.IsFalse(save.Validate());
            Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
            Assert.IsFalse(WorldFacts.Matches(save.profile,"reservoirRestored"));
            Assert.IsFalse(WorldFacts.Matches(save.profile,"archiveRestored"));
            Assert.AreEqual(JournalStatus.Locked,RefugeConsequences.ArchiveRecordStatus(save.profile));
            Assert.IsEmpty(CampaignGuide.Journal(save.profile));
        }

        [Test]
        public void RestorationDialogueKeepsOlderCluesAndChangesOnlyItsResidentsNewVariantKey()
        {
            var profile=new CampaignProfile{firstRescue=true,foundryRestored=true,foundryClue=true,foundryResearch=true};
            var residents=Content().residents;
            var keys=residents.Select(resident=>WorldFacts.Dialogue(profile,resident).when).ToArray();
            Assert.AreEqual("research-RFvCiJ",keys[0]);
            profile.reservoirRestored=true;
            Assert.AreEqual(keys[0],WorldFacts.Dialogue(profile,residents[0]).when);
            Assert.AreNotEqual(keys[1],WorldFacts.Dialogue(profile,residents[1]).when);
            Assert.AreEqual(keys[2],WorldFacts.Dialogue(profile,residents[2]).when);
            string surveyKey=WorldFacts.Dialogue(profile,residents[1]).when;
            profile.archiveRestored=true;
            Assert.AreEqual(surveyKey,WorldFacts.Dialogue(profile,residents[1]).when);
            Assert.AreNotEqual(keys[2],WorldFacts.Dialogue(profile,residents[2]).when);
            foreach(var resident in residents)
            {
                var lines=WorldFacts.Dialogue(profile,resident).lines;
                Assert.IsTrue(lines.Any(line=>line.Contains("Traes una pista del distrito")));
                Assert.IsTrue(lines.Any(line=>line.Contains("Has ensayado una investigación")));
                Assert.IsTrue(lines.Any(line=>line.Contains("El primer rescate ya figura")));
            }
        }

        [Test]
        public void QuietudRequiresArchiveAndItsOwnReadKey()
        {
            var profile=new CampaignProfile{foundryRestored=true,worldSeen=new[]{RecoveredRecord}};
            Assert.AreEqual(JournalStatus.Locked,RefugeConsequences.ArchiveRecordStatus(profile));
            Assert.IsFalse(CampaignGuide.Journal(profile).Any(line=>line.Contains("Quietud")));
            profile.archiveRestored=true;
            profile.worldSeen=new[]{"world.record.service.archive"};
            Assert.AreEqual(JournalStatus.New,RefugeConsequences.ArchiveRecordStatus(profile));
            Assert.AreEqual(JournalStatus.Read,RefugeConsequences.Services[2].Status(profile));
            Assert.IsFalse(CampaignGuide.Journal(profile).Any(line=>line.Contains("Quietud")));
            profile.worldSeen=new[]{RecoveredRecord};
            var reloaded=OperationSaveStore.Decode(OperationSaveStore.Encode(new OperationSave{profile=profile})).profile;
            Assert.AreEqual(JournalStatus.Read,RefugeConsequences.ArchiveRecordStatus(reloaded));
            Assert.AreEqual(JournalStatus.New,RefugeConsequences.Services[2].Status(reloaded));
            var record=CampaignGuide.Journal(reloaded).Single(line=>line.Contains("Quietud"));
            StringAssert.Contains("motivo concreto sigue abierto",record);
        }

        [Test]
        public void PublishedFoundryReadKeyIsRespected()
        {
            var profile=new CampaignProfile{foundryRestored=true,worldSeen=new[]{"world.record.kiln"},worldVersion=1};
            Assert.AreEqual(JournalStatus.Read,RefugeConsequences.Services[0].Status(profile));
            Assert.AreEqual(JournalStatus.Locked,RefugeConsequences.Services[1].Status(profile));
        }

        [Test]
        public void JournalUsesDistinctContractSprites()
        {
            Assert.AreEqual("journal_new",RefugeConsequences.JournalSpriteId(JournalStatus.New));
            Assert.AreEqual("journal_read",RefugeConsequences.JournalSpriteId(JournalStatus.Read));
            Assert.AreEqual("journal_locked",RefugeConsequences.JournalSpriteId(JournalStatus.Locked));
        }

        [Test]
        public void ConfirmedReadingIsIdempotentAndPreservesTheSuspendedAttempt()
        {
            var host=new GameObject("H15 · lectura aislada");
            try
            {
                using(var temp=new TestStore())
                {
                    var save=SuspendedSave();
                    temp.Store.Write(save);
                    var owner=host.AddComponent<OperationDirector>();
                    Assert.IsTrue(owner.UseStore(temp.Store));
                    var service=RefugeConsequences.Services[1];
                    var pending=owner.Save.run;
                    string checkpoint=JsonUtility.ToJson(pending);
                    byte[] before=File.ReadAllBytes(temp.Path);

                    Assert.AreEqual(JournalStatus.New,service.Status(owner.Save.profile));
                    Assert.IsFalse(RefugeConsequences.Services[2].MarkRead(owner));
                    CollectionAssert.AreEqual(before,File.ReadAllBytes(temp.Path));
                    Assert.IsTrue(service.MarkRead(owner));
                    Assert.AreSame(pending,owner.Save.run);
                    byte[] marked=File.ReadAllBytes(temp.Path);
                    CollectionAssert.AreEqual(before,File.ReadAllBytes(temp.Path+".bak"));
                    Assert.IsTrue(owner.UseStore(temp.Store));
                    Assert.AreEqual(checkpoint,JsonUtility.ToJson(owner.Save.run));
                    Assert.AreEqual(save.profile.id,owner.Save.profile.id);
                    Assert.IsTrue(owner.Save.profile.foundryRestored);
                    Assert.IsTrue(owner.Save.profile.reservoirRestored);
                    Assert.IsFalse(owner.Save.profile.archiveRestored);
                    CollectionAssert.AreEqual(new[]{service.ReadKey},owner.Save.profile.worldSeen);
                    Assert.AreEqual(JournalStatus.Read,service.Status(owner.Save.profile));
                    Assert.IsTrue(service.MarkRead(owner));
                    CollectionAssert.AreEqual(marked,File.ReadAllBytes(temp.Path));
                    CollectionAssert.AreEqual(before,File.ReadAllBytes(temp.Path+".bak"));
                }
            }
            finally{Object.DestroyImmediate(host);}
        }

        [Test]
        public void FailedReadWriteRollsBackAndCanBeRetried()
        {
            var host=new GameObject("H15 · fallo de guardado");
            try
            {
                using(var temp=new TestStore())
                {
                    temp.Store.Write(SuspendedSave());
                    var owner=host.AddComponent<OperationDirector>();
                    Assert.IsTrue(owner.UseStore(temp.Store));
                    owner.Save.profile.worldSeen=null;
                    var service=RefugeConsequences.Services[1];
                    var pending=owner.Save.run;
                    byte[] before=File.ReadAllBytes(temp.Path);
                    const string damaged="{escritura interrumpida";
                    File.WriteAllText(temp.Path,damaged);

                    Assert.IsFalse(service.MarkRead(owner));
                    Assert.IsNull(owner.Save.profile.worldSeen);
                    Assert.AreEqual(0,owner.Save.profile.worldVersion);
                    Assert.AreEqual(JournalStatus.New,service.Status(owner.Save.profile));
                    Assert.AreSame(pending,owner.Save.run);
                    Assert.IsTrue(owner.Save.profile.foundryRestored);
                    Assert.IsTrue(owner.Save.profile.reservoirRestored);
                    Assert.IsFalse(owner.Save.profile.archiveRestored);
                    Assert.AreEqual(damaged,File.ReadAllText(temp.Path));
                    StringAssert.Contains("No se pudo guardar",owner.Message);

                    File.WriteAllBytes(temp.Path,before);
                    Assert.IsTrue(service.MarkRead(owner));
                    Assert.AreEqual(JournalStatus.Read,service.Status(temp.Store.Read(out _).profile));
                }
            }
            finally{Object.DestroyImmediate(host);}
        }

        static OperationSave SuspendedSave()
        {
            var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true};
            return new OperationSave
            {
                profile=new CampaignProfile{foundryRestored=true,reservoirRestored=true},
                run=new RunSave
                {
                    id="h15-checkpoint",operation=CampaignOperation.Foundry,economy=state.Capture(),
                    session=new SessionCheckpoint{room=0,phase=(int)TrialPhase.Entry,maximum=100,integrity=100,
                        channels=new[]{new ChannelCheckpoint{capacity=50,regen=8,charge=50},
                            new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}
                }
            };
        }

        [UnityTest]
        public IEnumerator RefugeRebuildsEachRestorationWithOrWithoutOptionalArt()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var refuge=Object.FindAnyObjectByType<TramaRefuge>();
            Assert.IsNotNull(refuge);
            var owner=refuge.GetComponent<OperationDirector>();
            using(var temp=new TestStore())
            {
                foreach(int mask in new[]{0,1,3,5,7})
                {
                    var profile=new CampaignProfile{foundryRestored=(mask&1)!=0,reservoirRestored=(mask&2)!=0,
                        archiveRestored=(mask&4)!=0,worldSeen=new[]{"world.intro.skip"}};
                    temp.Store.Write(new OperationSave{profile=profile});
                    Assert.IsTrue(owner.UseStore(temp.Store));
                    refuge.SuspendPresentation();
                    refuge.RestorePresentation();
                    yield return null;
                    Assert.IsTrue(refuge.Active);
                    Assert.IsTrue(owner.RequireReplacementConfirmation);
                    var root=refuge.GetComponentsInChildren<Transform>().Single(t=>t.name=="Refugio físico · sin combate");
                    Assert.IsNotNull(root.Cast<Transform>().SingleOrDefault(t=>t.name=="Horno: encendido / apagado"));
                    Assert.IsNotNull(root.Find(profile.reservoirRestored?"Canaleta del Embalse · agua":"Canaleta del Embalse · seca"));
                    Assert.IsNotNull(root.Find(profile.archiveRestored?"Proyector del Archivo · activo":"Proyector del Archivo · apagado"));
                    var residents=new[]{"Mantenedora del bastidor","Observador de compuertas","Conservadora de registros"};
                    var details=new[]{"refuge_foundry_afterglow","refuge_reservoir_ripple","refuge_archive_projection"};
                    for(int i=0;i<residents.Length;i++)
                    {
                        var service=RefugeConsequences.Services[i];
                        bool restored=CampaignGuide.Restored(profile,service.Operation);
                        var resident=root.Find(residents[i]);
                        Assert.IsNotNull(resident);
                        Assert.AreEqual(TramaRefuge.Points[i],(Vector2)resident.localPosition);
                        CheckOptionalSprite(root,service.ResidentSpritePrefix+"_idle",!restored);
                        CheckOptionalSprite(root,service.ResidentSpritePrefix+"_confirmed",restored);
                        CheckOptionalSprite(root,details[i],restored);
                    }
                }
            }
            yield return new ExitPlayMode();
        }

        static void CheckOptionalSprite(Transform root,string id,bool active)
        {
            var expected=Resources.Load<Sprite>("NoSpark/H15Presentation/"+id);
            var child=root.Find(id);
            if(!active || !expected){Assert.IsNull(child,id);return;}
            Assert.IsNotNull(child,id);
            Assert.AreSame(expected,child.GetComponent<SpriteRenderer>().sprite);
            Assert.IsNull(child.GetComponent<Collider2D>());
        }

        sealed class TestStore : IDisposable
        {
            readonly string folder=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"nospark-h15-"+Guid.NewGuid().ToString("N"));
            internal string Path=>System.IO.Path.Combine(folder,"campaign.json");
            internal OperationSaveStore Store=>new OperationSaveStore(Path);
            public void Dispose(){if(Directory.Exists(folder))Directory.Delete(folder,true);}
        }
    }
}
