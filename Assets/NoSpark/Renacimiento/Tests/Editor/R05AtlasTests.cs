using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class R05AtlasTests : ReviewTestScope
    {
        static GameSession Open(FixtureRepository repo) =>
            new GameSession(new TestPhysics(),repo,expedition:true,tramaFoundry:true,
                downstream:true,archiveRun:true,sectorDiscovery:true);

        [Test]
        public void GalleryEvidenceIsAtomicAndReopensWithoutWriting()
        {
            string path = Path.Combine(FixtureRepository.AllowedRoot,"r05-gallery");
            byte[] after;
            long revision;
            using (var repo = new FixtureRepository(path))
            {
                var seed = FoundryExpeditionReview.InitialSnapshot(trama:true);
                seed.ClearedSpaces = new[]{StableIds.Encounter};
                repo.Commit(seed,0);
                using var s = Open(repo);
                Assert.That(s.Travel(StableIds.Beyond),Is.False);
                Assert.That(s.State.GalleryVisitConfirmed,Is.False);
                Assert.That(s.Travel(StableIds.Encounter),Is.True);
                byte[] before = File.ReadAllBytes(repo.PathName);
                long lastRevision = s.State.Revision;
                repo.Fault = StorageFault.BeforeReplace;
                Assert.That(s.Travel(StableIds.Beyond),Is.False);
                Assert.That(s.State.Revision,Is.EqualTo(lastRevision));
                Assert.That(s.State.GalleryVisitConfirmed,Is.False);
                Assert.That(File.ReadAllBytes(repo.PathName),Is.EqualTo(before));
                repo.Fault = StorageFault.None;
                Assert.That(s.Travel(StableIds.Beyond),Is.True);
                Assert.That(s.State.Revision,Is.EqualTo(lastRevision+1));
                Assert.That(s.State.GalleryVisitConfirmed,Is.True);
                Assert.That(s.Travel(StableIds.Encounter),Is.True);
                Assert.That(s.Travel(StableIds.Bank),Is.True);
                revision=s.State.Revision;
                after=File.ReadAllBytes(repo.PathName);
            }
            using var reopened = new FixtureRepository(path);
            using var continued = Open(reopened);
            Assert.That(continued.State.Schema,Is.EqualTo(2));
            Assert.That(continued.State.Revision,Is.EqualTo(revision));
            Assert.That(continued.State.GalleryVisitConfirmed,Is.True);
            bool visible=(bool)typeof(ExplorationMapView).GetMethod("C08Visited",BindingFlags.Static|BindingFlags.NonPublic)
                .Invoke(null,new object[]{continued,StableIds.Beyond});
            Assert.That(visible,Is.True);
            Assert.That(File.ReadAllBytes(reopened.PathName),Is.EqualTo(after));
        }

        [Test]
        public void EarlierEnvelopeAndRecoveryDoNotInventGalleryProof()
        {
            string path=Path.Combine(FixtureRepository.AllowedRoot,"r05-legacy");
            using var repo=new FixtureRepository(path);
            var seed=FoundryExpeditionReview.InitialSnapshot(trama:true);
            seed.Revision=1;
            var serializer=new DataContractJsonSerializer(typeof(Envelope));
            using var body=new MemoryStream(Encoding.UTF8.GetBytes(FixtureRepository.Encode(seed)));
            var envelope=(Envelope)serializer.ReadObject(body);
            Assert.That(envelope.Payload,Does.Contain("\"GalleryVisitConfirmed\":false,"));
            envelope.Payload=envelope.Payload.Replace("\"GalleryVisitConfirmed\":false,","");
            using var hash=SHA256.Create();
            envelope.Sha256=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(envelope.Payload)))
                .Replace("-","").ToLowerInvariant();
            using var bytes=new MemoryStream();
            serializer.WriteObject(bytes,envelope);
            File.WriteAllBytes(repo.PathName,bytes.ToArray());
            Assert.That(repo.Load().GalleryVisitConfirmed,Is.False);
            File.WriteAllBytes(repo.PathName+".bak",bytes.ToArray());
            File.WriteAllText(repo.PathName,"{");
            Assert.That(repo.Load().Schema,Is.EqualTo(2));
            Assert.That(repo.Recovered,Is.True);
            Assert.That(repo.Load().GalleryVisitConfirmed,Is.False);
            Assert.That(File.ReadAllText(repo.PathName),Is.EqualTo("{"));
        }

        [Test]
        public void OrnamentalCatalogHasResourcesForAllActiveSectors()
        {
            const string root="NoSpark/Renacimiento/SectorDiscoveryR05/";
            foreach (var group in WorldGraph.ArchiveRunSpaces.Select(s=>WorldGraph.C08Sector(s.Id)).Distinct())
            {
                var texture=Resources.Load<Texture2D>(root+group);
                var cue=Resources.Load<AudioClip>(root+"r05_discovery_"+group);
                Assert.That(texture && cue,Is.True,group.ToString());
                Assert.That((texture.width,texture.height,cue.channels,cue.frequency),Is.EqualTo((960,242,2,48000)));
            }
            Assert.That(Resources.Load<AudioClip>(root+"r05_discovery_PatioIntro"),Is.Not.Null);
        }
    }
}
