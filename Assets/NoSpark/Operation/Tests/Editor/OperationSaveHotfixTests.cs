using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NUnit.Framework;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using UnityEngine;
namespace NoSpark.Operation.Tests
{
    public sealed class OperationSaveHotfixTests
    {
        [Serializable] public class Envelope {public int schema;public string payload,sha256;}
        [Serializable] public class Disk {public int modelSchema;public string profileJson,runJson;public float textScale,damageHelp,enemyTempo;public bool reduceFlashes;}
        // Schema 1 predates H21: serializing today's OperationSave would add an
        // inline empty h21Attempt through JsonUtility rather than historical data.
        [Serializable] public class Legacy {public int schema=1;public CampaignProfile profile;public RunSave run;public float textScale,damageHelp,enemyTempo;public bool reduceFlashes;}
        static string LegacyPayload(OperationSave source)=>JsonUtility.ToJson(new Legacy{profile=source.profile,run=source.run,
            textScale=source.textScale,damageHelp=source.damageHelp,enemyTempo=source.enemyTempo,reduceFlashes=source.reduceFlashes});
        string directory,path;
        [SetUp] public void Setup(){directory=Path.Combine(Path.GetTempPath(),"NoSpark-hotfix-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);path=Path.Combine(directory,"save.json");}
        [TearDown] public void Cleanup(){if(Directory.Exists(directory))Directory.Delete(directory,true);}
        static string EnvelopeFor(string payload,int schema)
        {using(var sha=SHA256.Create())return JsonUtility.ToJson(new Envelope{schema=schema,payload=payload,sha256=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-","").ToLowerInvariant()});}
        static OperationSave Active()
        {
            var economy=new BetaState{ExtendedCatalog=true};economy.TakePiece(1);economy.ChooseRoute(0,1);economy.PayAndOffer(0);economy.ChooseRoute(1,0);
            economy.Relics[0]=SupportRelic.Battery;economy.Equipped[5]=new BuildPiece(PieceRole.Effect,(int)EffectKind.Chispa);
            return new OperationSave{profile=new CampaignProfile{id="profile-fixed",firstRescue=true,shell=1},run=new RunSave{id="run-fixed",shell=1,economy=economy.Capture(),
                session=new SessionCheckpoint{room=0,phase=(int)TrialPhase.Cleared,source=1,law=(int)EffectKind.Chispa,layout=(int)LayoutKind.Borde,revision=true,integrity=69,maximum=80,elapsed=30,protection=.2f,dodge=.4f,
                    channels=new[]{new ChannelCheckpoint{trigger=0,shape=0,effect=1,capacity=65,regen=6,charge=24,remaining=.3f},new ChannelCheckpoint{trigger=1,shape=1,effect=1,capacity=65,regen=6,charge=40,remaining=.5f}}}}};
        }
        [Test] public void JsonUtilityProbeAndProfileOnlyCodecKeepAbsence()
        {
            var save=new OperationSave();string raw=JsonUtility.ToJson(save);
            TestContext.WriteLine("JsonUtility profile-only payload: "+raw);
            TestContext.WriteLine("Raw round-trip run is null: "+(JsonUtility.FromJson<OperationSave>(raw).run==null));
            var loaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));Assert.IsNull(loaded.run);Assert.AreEqual(save.profile.id,loaded.profile.id);
        }
        [Test] public void TwoConsecutiveProfileWritesAndBackupRemainReadable()
        {
            var store=new OperationSaveStore(path);var save=new OperationSave();store.Write(save);string first=File.ReadAllText(path);save.profile.firstRescue=true;store.Write(save);
            Assert.AreEqual(first,File.ReadAllText(path+".bak"));Assert.IsTrue(store.Read(out var recovered).profile.firstRescue);Assert.IsFalse(recovered);Assert.IsNull(store.Read(out _).run);
        }
        [Test] public void ActiveExpeditionRoundTripKeepsIdentityRewardsRouteAndOriginalDonationChannel()
        {
            var save=Active();Assert.IsTrue(save.Validate());var store=new OperationSaveStore(path);store.Write(save);store.Write(save);var loaded=store.Read(out _);
            Assert.AreEqual("run-fixed",loaded.run.id);Assert.AreEqual("profile-fixed",loaded.profile.id);Assert.AreEqual(1,loaded.run.session.source);Assert.IsTrue(loaded.run.session.revision);
            Assert.AreEqual(JsonUtility.ToJson(save.run.session),JsonUtility.ToJson(loaded.run.session));Assert.AreEqual(JsonUtility.ToJson(save.run.economy),JsonUtility.ToJson(loaded.run.economy));
            Assert.IsNull(loaded.run.refundBefore);Assert.IsNull(loaded.run.refundAfter);Assert.IsTrue(BetaState.TryRestore(loaded.run.economy,out var state));Assert.IsFalse(state.PayAndOffer(0));Assert.IsFalse(state.ChooseRoute(0,0));Assert.IsTrue(state.OfferPending);
        }
        [Test] public void CorruptPrimaryRecoversBackupAndNextWritePreservesThatBackup()
        {
            var store=new OperationSaveStore(path);var save=Active();store.Write(save);store.Write(save);string backup=File.ReadAllText(path+".bak");File.WriteAllText(path,"{broken");
            var recovered=store.Read(out bool didRecover);Assert.IsTrue(didRecover);Assert.AreEqual("run-fixed",recovered.run.id);store.Write(recovered);
            Assert.AreEqual(backup,File.ReadAllText(path+".bak"));Assert.AreEqual("run-fixed",store.Read(out didRecover).run.id);Assert.IsFalse(didRecover);
        }
        [Test] public void InvalidActiveExpeditionWithValidChecksumIsNotTreatedAsNoRun()
        {
            var envelope=JsonUtility.FromJson<Envelope>(OperationSaveStore.Encode(Active()));var disk=JsonUtility.FromJson<Disk>(envelope.payload);disk.runJson="{}";
            string corrupt=EnvelopeFor(JsonUtility.ToJson(disk),2);File.WriteAllText(path,corrupt);var store=new OperationSaveStore(path);
            Assert.Throws<InvalidDataException>(()=>store.Read(out _));Assert.Throws<InvalidDataException>(()=>store.Write(new OperationSave()));Assert.AreEqual(corrupt,File.ReadAllText(path));Assert.IsFalse(File.Exists(path+".bak"));
        }
        [TestCase(false)] [TestCase(true)] public void FutureOuterOrInnerVersionBlocksReadAndWrite(bool inner)
        {
            string future;
            if(inner){var e=JsonUtility.FromJson<Envelope>(OperationSaveStore.Encode(new OperationSave()));var d=JsonUtility.FromJson<Disk>(e.payload);d.modelSchema=99;future=EnvelopeFor(JsonUtility.ToJson(d),2);}
            else future="{\"schema\":99}";
            File.WriteAllText(path,future);string backup=OperationSaveStore.Encode(new OperationSave());File.WriteAllText(path+".bak",backup);var store=new OperationSaveStore(path);
            Assert.Throws<NotSupportedException>(()=>store.Read(out _));Assert.Throws<NotSupportedException>(()=>store.Write(new OperationSave()));Assert.AreEqual(future,File.ReadAllText(path));Assert.AreEqual(backup,File.ReadAllText(path+".bak"));
        }
        [Test] public void BothCorruptFilesStayIntactAndDoNotCreateNewAttempt()
        {
            File.WriteAllText(path,"{bad-primary");File.WriteAllText(path+".bak","{bad-backup");var store=new OperationSaveStore(path);
            Assert.Throws<InvalidDataException>(()=>store.Read(out _));Assert.Throws<InvalidDataException>(()=>store.Write(Active()));Assert.AreEqual("{bad-primary",File.ReadAllText(path));Assert.AreEqual("{bad-backup",File.ReadAllText(path+".bak"));
        }
        [Test] public void LegacyExplicitNullIsMigratedAndAmbiguousEmptyExpeditionIsRejected()
        {
            string payload="{\"schema\":1,\"profile\":"+JsonUtility.ToJson(new CampaignProfile{id="legacy-profile"})+",\"run\":null,\"textScale\":1,\"damageHelp\":1,\"enemyTempo\":1,\"reduceFlashes\":true}";
            var save=OperationSaveStore.Decode(EnvelopeFor(payload,1));Assert.IsNull(save.run);Assert.AreEqual("legacy-profile",save.profile.id);
            var store=new OperationSaveStore(path);string old=EnvelopeFor(payload,1);File.WriteAllText(path,old);store.Write(save);Assert.AreEqual(old,File.ReadAllText(path+".bak"));Assert.IsNull(store.Read(out _).run);
            var invalid=new OperationSave{run=new RunSave()};Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Decode(EnvelopeFor(LegacyPayload(invalid),1)));
        }
        [Test] public void LegacyValidActiveExpeditionIsPreserved()
        {var source=Active();var decoded=OperationSaveStore.Decode(EnvelopeFor(LegacyPayload(source),1));Assert.AreEqual(source.run.id,decoded.run.id);Assert.AreEqual(source.run.economy.money,decoded.run.economy.money);Assert.IsNull(decoded.run.refundBefore);Assert.IsNull(decoded.h21Attempt);}
        [TestCase("")] [TestCase(",\"h21Attempt\":null")]
        public void LegacyAbsentOrNullActivityDoesNotCreateALoan(string activity)
        {
            string payload="{\"schema\":1,\"profile\":"+JsonUtility.ToJson(new CampaignProfile{id="legacy-no-loan"})+
                ",\"run\":null,\"textScale\":1,\"damageHelp\":1,\"enemyTempo\":1,\"reduceFlashes\":true"+activity+"}";
            var loaded=OperationSaveStore.Decode(EnvelopeFor(payload,1));Assert.IsNull(loaded.h21Attempt);Assert.IsNull(loaded.run);
            var store=new OperationSaveStore(path);store.Write(loaded);Assert.IsNull(store.Read(out _).h21Attempt);
        }
        [TestCase("{}")] [TestCase("{\"id\":\"activity.future\"}")]
        public void LegacyPresentUnknownActivityCannotBeDiscarded(string activity)
        {
            string payload="{\"schema\":1,\"profile\":"+JsonUtility.ToJson(new CampaignProfile{id="legacy-unknown-loan"})+
                ",\"run\":null,\"h21Attempt\":"+activity+",\"textScale\":1,\"damageHelp\":1,\"enemyTempo\":1,\"reduceFlashes\":true}";
            string encoded=EnvelopeFor(payload,1);File.WriteAllText(path,encoded);var store=new OperationSaveStore(path);
            Assert.Throws<NotSupportedException>(()=>store.Read(out _));Assert.Throws<NotSupportedException>(()=>store.Write(new OperationSave()));
            Assert.AreEqual(encoded,File.ReadAllText(path));Assert.IsFalse(File.Exists(path+".bak"));
        }
        [Test] public void ActiveToProfileTransitionDoesNotResurrectAnExpedition()
        {var store=new OperationSaveStore(path);var save=Active();store.Write(save);save.profile.foundryRestored=true;save.run=null;store.Write(save);var loaded=store.Read(out _);Assert.IsNull(loaded.run);Assert.IsTrue(loaded.profile.foundryRestored);Assert.IsNotNull(OperationSaveStore.Decode(File.ReadAllText(path+".bak")).run);}
        [Test] public void CorruptIncomingRunDoesNotReplaceEitherExistingDocument()
        {var store=new OperationSaveStore(path);store.Write(Active());store.Write(Active());string main=File.ReadAllText(path),bak=File.ReadAllText(path+".bak");var invalid=Active();invalid.run.id="";Assert.Throws<InvalidDataException>(()=>store.Write(invalid));Assert.AreEqual(main,File.ReadAllText(path));Assert.AreEqual(bak,File.ReadAllText(path+".bak"));}
    }
}
