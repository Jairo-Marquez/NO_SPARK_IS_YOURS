using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NoSpark.Operation;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEngine;
namespace NoSpark.H19Gameplay.Tests
{
    public sealed class H19PersistenceTests
    {
        [Serializable] sealed class Envelope {public int schema;public string payload,sha256;}
        H19DemoFixtures data;
        [SetUp] public void SetUp(){data=new H19DemoFixtures();}
        [TearDown] public void TearDown(){data.Dispose();}
        [TestCase(0,TrialPhase.Entry)] [TestCase(3,TrialPhase.Workshop)]
        [TestCase(8,TrialPhase.Entry)] [TestCase(11,TrialPhase.Workshop)]
        [TestCase(16,TrialPhase.Entry)] [TestCase(18,TrialPhase.Cleared)] [TestCase(19,TrialPhase.Cleared)]
        public void LateFixturesRoundTripThroughCanonicalWriter(int room,TrialPhase phase)
        {
            var save=H19DemoFixtures.HeartCheckpoint(room,phase);data.Store.Write(save);
            var actual=data.Store.Read(out bool recovered);Assert.IsFalse(recovered);
            Assert.AreEqual(JsonUtility.ToJson(save),JsonUtility.ToJson(actual));
        }
        [Test] public void InterruptedTemporaryFileDoesNotReplaceCommittedPrimary()
        {
            var save=H19DemoFixtures.Profile(1);data.Store.Write(save);byte[] original=File.ReadAllBytes(data.Path);
            File.WriteAllText(data.Path+".interrupted.tmp","{partial");
            Assert.AreEqual(save.profile.id,data.Store.Read(out _).profile.id);CollectionAssert.AreEqual(original,File.ReadAllBytes(data.Path));
        }
        [Test] public void LegacyVersionOneWithExplicitNullAttemptStillLoads()
        {
            var profile=H19DemoFixtures.Profile(1).profile;
            string payload="{\"schema\":1,\"profile\":"+JsonUtility.ToJson(profile)+",\"run\":null,\"textScale\":1,\"damageHelp\":1,\"enemyTempo\":1,\"reduceFlashes\":true}";
            string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-","").ToLowerInvariant();
            File.WriteAllText(data.Path,JsonUtility.ToJson(new Envelope{schema=1,payload=payload,sha256=hash}));
            var read=data.Store.Read(out bool recovered);Assert.IsFalse(recovered);Assert.IsNull(read.run);Assert.AreEqual(profile.id,read.profile.id);
            data.Store.Write(read);Assert.AreEqual(profile.id,data.Store.Read(out _).profile.id);
        }
        [Test] public void BackupRecoversCorruptPrimaryWithoutErasingItsBytes()
        {
            data.Store.Write(H19DemoFixtures.Profile(1));data.Store.Write(H19DemoFixtures.Profile(15));File.WriteAllText(data.Path,"{partial");
            Assert.IsFalse(data.Store.Read(out bool recovered).profile.viveroRestored);Assert.IsTrue(recovered);
            Assert.AreEqual("{partial",File.ReadAllText(data.Path));
        }
        [Test] public void FutureEnvelopeIsNotOverwritten()
        {
            File.WriteAllText(data.Path,"{\"schema\":999}");
            Assert.Throws<NotSupportedException>(()=>data.Store.Read(out _));
            Assert.Throws<NotSupportedException>(()=>data.Store.Write(H19DemoFixtures.Profile()));
            Assert.AreEqual("{\"schema\":999}",File.ReadAllText(data.Path));
        }
        [Test] public void InvalidModelCannotReplaceValidCheckpoint()
        {
            data.Store.Write(H19DemoFixtures.HeartCheckpoint(16,TrialPhase.Entry));byte[] before=File.ReadAllBytes(data.Path);
            var invalid=H19DemoFixtures.Profile();invalid.profile.quietudDefeated=true;
            Assert.Throws<InvalidDataException>(()=>data.Store.Write(invalid));CollectionAssert.AreEqual(before,File.ReadAllBytes(data.Path));
        }
        [Test] public void FailedCreationUnderFilePathPreservesParent()
        {
            string file=Path.Combine(data.Root,"not-a-directory");File.WriteAllText(file,"keep");
            Assert.Throws<IOException>(()=>new OperationSaveStore(Path.Combine(file,"campaign.json")).Write(H19DemoFixtures.Profile()));
            Assert.AreEqual("keep",File.ReadAllText(file));
        }
        [TestCase(EndingChoice.Circulation)] [TestCase(EndingChoice.Conservation)]
        public void BothExistingEpiloguesRoundTripWithoutRemovingPieces(EndingChoice ending)
        {
            var save=H19DemoFixtures.Profile(15);save.profile.quietudDefeated=true;save.profile.ending=ending;data.Store.Write(save);
            var actual=data.Store.Read(out _);Assert.IsTrue(actual.profile.HeartReady);Assert.AreEqual(ending,actual.profile.ending);
        }
        [TestCase(640,360)] [TestCase(1280,720)] [TestCase(1920,1080)]
        public void LogicalViewportFitsSixteenByNineWithoutClippingOuterFrame(int width,int height)
        {
            var logical=ReadableUI.LogicalSize(width,height);Assert.AreEqual(16f/9,logical.x/logical.y,.0001f);
            Assert.GreaterOrEqual(logical.x,640);Assert.LessOrEqual(logical.x,1280);
            Assert.AreEqual(height,logical.y*(width/logical.x),.001f);
        }
        [Test] public void InvalidViewportHasExplicitFailure(){Assert.Throws<ArgumentOutOfRangeException>(()=>ReadableUI.LogicalSize(0,720));}
        [Test] public void IsolatedScopeRestoresBothStoreOverrides()
        {
            var current=OperationDirector.StoreOverride;
            Assert.Throws<InvalidOperationException>(()=>new H19DemoFixtures());Assert.AreSame(current,OperationDirector.StoreOverride);
            Assert.IsTrue(data.Path.StartsWith(Path.GetTempPath(),StringComparison.Ordinal));
        }
    }
}
