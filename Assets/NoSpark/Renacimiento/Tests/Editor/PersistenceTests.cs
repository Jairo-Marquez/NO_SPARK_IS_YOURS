using System;
using System.IO;
using System.Text;
using System.Runtime.Serialization.Json;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class PersistenceTests : ReviewTestScope
    {
        static string Folder()=>Path.Combine(FixtureRepository.AllowedRoot,"tests",Guid.NewGuid().ToString("N"));
        static string Json<T>(T o){using(var m=new MemoryStream()){new DataContractJsonSerializer(typeof(T)).WriteObject(m,o);return Encoding.UTF8.GetString(m.ToArray());}}
        [Test] public void NormalWriteAndRecoveryAcrossRepositorySessions()
        {var folder=Folder();using(var r=new FixtureRepository(folder)){var d=r.Load();Assert.AreEqual(0,d.Revision);d.Restorations=new[]{StableIds.Lighting};d.UnlockedRoutes=new[]{WorldGraph.East};d.Equipment.Needle=0;d.Equipment.Pulse=2;d.Temporary.Space=StableIds.Beyond;d.Checkpoint=StableIds.Beyond;var saved=r.Commit(d,0);Assert.AreEqual(1,saved.Revision);}using(var r=new FixtureRepository(folder)){var d=r.Load();Assert.IsTrue(d.Restored);Assert.AreEqual(StableIds.Beyond,d.Checkpoint);Assert.AreEqual(0,d.Equipment.Needle);Assert.AreEqual(2,d.Equipment.Pulse);}}
        [TestCase(StorageFault.BeforeReplace)][TestCase(StorageFault.AccessDenied)][TestCase(StorageFault.NoSpace)][TestCase(StorageFault.IncompleteTemporary)]
        public void WriteFailureNeverAcknowledgesOrChangesCommittedBytes(StorageFault fault)
        {using(var r=new FixtureRepository(Folder())){var d=r.Commit(new SaveData(),0);string before=File.ReadAllText(r.PathName);r.Fault=fault;d.Restorations=new[]{StableIds.Lighting};d.UnlockedRoutes=new[]{WorldGraph.East};Assert.Catch(()=>r.Commit(d,1));Assert.AreEqual(before,File.ReadAllText(r.PathName));Assert.IsFalse(r.Load().Restored);Assert.AreEqual(0,Directory.GetFiles(Path.GetDirectoryName(r.PathName),"*.tmp-*").Length);r.Fault=StorageFault.None;Assert.IsTrue(r.Commit(d,1).Restored);}}
        [Test] public void IncompleteStrayTemporaryIsNotCommitted()
        {var f=Folder();using(var r=new FixtureRepository(f)){File.WriteAllText(r.PathName+".tmp-orphan","{partial");Assert.AreEqual(0,r.Load().Revision);Assert.IsFalse(r.Load().Restored);r.Commit(new SaveData(),0);Assert.IsTrue(File.Exists(r.PathName+".tmp-orphan"));}}
        [Test] public void CorruptPrincipalRecoversBackupAndDoesNotPoisonIt()
        {var f=Folder();using(var r=new FixtureRepository(f)){var a=r.Commit(new SaveData(),0);a.Equipment.Pulse=1;r.Commit(a,1);string backup=File.ReadAllText(r.PathName+".bak");File.WriteAllText(r.PathName,"{bad");var recovered=r.Load();Assert.IsTrue(r.Recovered);Assert.AreEqual(1,recovered.Revision);r.Commit(recovered,1);Assert.AreEqual(backup,File.ReadAllText(r.PathName+".bak"));}using(var r=new FixtureRepository(f))Assert.AreEqual(2,r.Load().Revision);}
        [Test] public void BothInvalidRefusesNewProfileAndPreservesBytes()
        {using(var r=new FixtureRepository(Folder())){r.Commit(new SaveData(),0);File.WriteAllText(r.PathName,"bad-primary");File.WriteAllText(r.PathName+".bak","bad-backup");Assert.Throws<InvalidDataException>(()=>r.Load());Assert.AreEqual("bad-primary",File.ReadAllText(r.PathName));}}
        [Test] public void FutureSchemaNeverFallsBackToOlderBackup()
        {using(var r=new FixtureRepository(Folder())){var d=r.Commit(new SaveData(),0);r.Commit(d,1);File.WriteAllText(r.PathName,Json(new Envelope{Version=99,Payload="future",Sha256="preserve"}));Assert.Throws<UnsupportedSnapshotException>(()=>r.Load());Assert.IsTrue(File.ReadAllText(r.PathName).Contains("future"));}}
        [Test] public void UnknownIdsAndMalformedModelsRejectedWithoutWriting()
        {var d=new SaveData{Restorations=new[]{"unknown.service"}};Assert.Throws<InvalidDataException>(()=>FixtureRepository.Encode(d));d=new SaveData();d.Temporary.Space="unknown.space";Assert.IsFalse(d.Valid());d=new SaveData{Checkpoint="unknown.checkpoint"};Assert.IsFalse(d.Valid());d=new SaveData{Schema=99};Assert.IsFalse(d.Valid());}
        [Test] public void StaleRevisionAndSingleWriterAndRelease()
        {var f=Folder();using(var a=new FixtureRepository(f)){var old=new SaveData();a.Commit(old,0);Assert.Throws<InvalidOperationException>(()=>a.Commit(old,0));Assert.Throws<IOException>(()=>{using(var second=new FixtureRepository(f)){};});}using(var b=new FixtureRepository(f)){Assert.AreEqual(1,b.Load().Revision);b.Dispose();Assert.Throws<ObjectDisposedException>(()=>b.Load());}}
        [TestCase("C:/Users/NotARealProfile")][TestCase("D:/Unity/OperacionRenacimiento/R04/Fixtures")][TestCase("D:/Unity/OperacionRenacimiento/R04/Fixtures/../outside")]
        public void StorageRejectsNonFixtureRootsBeforeAnyAccess(string root)
        {Assert.Throws<ArgumentException>(()=>new FixtureRepository(root));}
        [Test] public void RestorationAcknowledgedOnceRetryAndResumeSyntheticOnly()
        {
            var f=Folder();using(var repo=new FixtureRepository(f))using(var s=new GameSession(new TestPhysics(),repo)){
                Assert.IsTrue(s.Travel(StableIds.Encounter));foreach(var e in s.Combat.Enemies)s.Combat.DamageEnemy(e,1000);
                Assert.IsTrue(s.RestoreService());long revision=s.State.Revision;Assert.IsTrue(s.RestoreService());Assert.AreEqual(revision,s.State.Revision);
                Assert.IsTrue(s.Travel(StableIds.Beyond));s.Combat.Integrity.Restore(0);Assert.IsTrue(s.Retry());Assert.IsTrue(s.State.Restored);Assert.AreEqual(StableIds.Beyond,s.State.Temporary.Space);
            }
            using(var r=new FixtureRepository(f))using(var s=new GameSession(new TestPhysics(),r)){Assert.AreEqual(StableIds.Beyond,s.State.Temporary.Space);Assert.IsTrue(s.State.Restored);Assert.AreEqual(1,s.State.Restorations.Length);}
        }
        [Test] public void FailedRestorationHasNoPermanentConsequenceUntilRetry()
        {using(var repo=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),repo)){s.Travel(StableIds.Encounter);foreach(var e in s.Combat.Enemies)s.Combat.DamageEnemy(e,1000);repo.Fault=StorageFault.BeforeReplace;Assert.IsFalse(s.RestoreService());Assert.IsFalse(s.State.Restored);Assert.IsFalse(s.Travel(StableIds.Beyond));repo.Fault=StorageFault.None;Assert.IsTrue(s.RestoreService());Assert.IsTrue(s.Travel(StableIds.Beyond));}}
        [Test] public void SessionRejectsStaleCommandAndPauseAndUnsafeSelection()
        {using(var r=new FixtureRepository(Folder()))using(var s=new GameSession(new TestPhysics(),r)){int g=s.Generation;s.Travel(StableIds.Encounter);Assert.AreEqual(Rejection.StaleGeneration,s.Execute(new Command(CommandKind.Pulse,s.Id,g,1)));Assert.AreEqual(Rejection.None,s.Execute(new Command(CommandKind.Pulse,s.Id,s.Generation,2)));Assert.AreEqual(Rejection.StaleGeneration,s.Execute(new Command(CommandKind.Pulse,s.Id,s.Generation,2)));Assert.IsFalse(s.Select(NeedleKind.Close,PulseForm.Fan));s.SetPaused(true);float clock=s.Combat.Elapsed;s.Step(2,new FrameInput{Fire=true});Assert.AreEqual(clock,s.Combat.Elapsed);Assert.AreEqual(Rejection.Paused,s.Execute(new Command(CommandKind.Recover,s.Id,s.Generation,3)));}}
    }
}
