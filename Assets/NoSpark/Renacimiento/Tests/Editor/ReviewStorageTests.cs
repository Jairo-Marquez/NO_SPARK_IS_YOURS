using System;
using System.IO;
using System.Collections;
using System.Linq;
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
    // F03.1 only. Every positive case creates an exclusive, identified synthetic environment.
    public sealed class ReviewStorageTests
    {
        static string Fresh()=>Path.Combine(ReviewRoot.AuthorizedParent,"test-"+Guid.NewGuid().ToString("N"));
        [SetUp] public void Before(){Assert.IsFalse(EditorApplication.isPlaying);ReviewStorageBootstrap.Release();}
        [TearDown] public void After(){if(!EditorApplication.isPlaying)ReviewStorageBootstrap.Release();}
        [TestCase(null)]
        [TestCase("D:/Unity/OperacionRenacimiento/R04/Fixtures/Profiles")]
        [TestCase("D:/Unity/OtherReview")]
        [TestCase("relative/path")]
        [TestCase("D:/Unity/OperacionForja/F03.1/ReviewRuns/../escape")]
        [TestCase("D:/Unity/OperacionForja/F03.1/ReviewRuns-bad/id")]
        public void RejectedRootBeforeFilesystemProbe(string path)
        {
            int count=ReviewRoot.Accesses.Length;Assert.Throws<ArgumentException>(()=>ReviewRoot.Configure(path,false));Assert.AreEqual(count,ReviewRoot.Accesses.Length);Assert.IsFalse(ReviewRoot.IsConfigured);
        }
        [Test] public void MissingOrDuplicateArgumentsFailClosed()
        {
            Assert.Throws<ArgumentException>(()=>ReviewStorageBootstrap.ConfigureArguments(new string[0]));
            Assert.Throws<ArgumentException>(()=>ReviewStorageBootstrap.ConfigureArguments(new[]{"--review-root",Fresh(),"--review-root",Fresh()}));
            Assert.Throws<ArgumentException>(()=>ReviewStorageBootstrap.ConfigureArguments(new[]{"--review-root"}));
            Assert.Throws<ArgumentException>(()=>ReviewStorageBootstrap.ConfigureArguments(new[]{"--review-root",Fresh(),"--review-reopen","--review-reopen"}));
            Assert.Throws<InvalidOperationException>(()=>ReviewProfiles.FindLatest());Assert.IsNull(ReviewProfiles.Active);
        }
        [Test] public void UnknownExistingDirectoryPreservedWithoutWriter()
        {
            string root=Fresh();Directory.CreateDirectory(root);File.WriteAllText(Path.Combine(root,"foreign.txt"),"foreign");
            Assert.Throws<ArgumentException>(()=>ReviewRoot.Configure(root,false));Assert.Throws<FileNotFoundException>(()=>ReviewRoot.Configure(root,true));
            CollectionAssert.AreEqual(new[]{"foreign.txt"},Directory.GetFiles(root).Select(Path.GetFileName).ToArray());
        }
        [Test] public void JunctionIsRejectedWithoutFollowingTarget()
        {
            string path=Path.Combine(ReviewRoot.AuthorizedParent,"negative-reparse-F031");Assert.IsTrue((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0,"External fixture must be a real junction");
            int start=ReviewRoot.Accesses.Length;Assert.Throws<ArgumentException>(()=>ReviewRoot.Configure(path,true));
            Assert.IsFalse(ReviewRoot.Accesses.Skip(start).Any(x=>x.EndsWith("review-environment.json",StringComparison.Ordinal)));
        }
        [Test] public void ExclusiveLeaseImmutableRootReleaseAndExplicitReopen()
        {
            string root=Fresh();ReviewRoot.Configure(root,false);string canonical=ReviewRoot.Root;
            Assert.Throws<InvalidOperationException>(()=>ReviewRoot.Configure(root,true));Assert.Throws<InvalidOperationException>(()=>ReviewRoot.Configure(Fresh(),false));
            Assert.Throws<IOException>(()=>{using(var f=new FileStream(Path.Combine(root,".review-writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){};});
            ReviewRoot.Release();
            using(var occupied=new FileStream(Path.Combine(root,".review-writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))Assert.Throws<IOException>(()=>ReviewRoot.Configure(root,true));
            Assert.IsFalse(ReviewRoot.IsConfigured);ReviewRoot.Configure(root,true);Assert.AreEqual(canonical,ReviewRoot.Root);
            using(var repo=new FixtureRepository(Path.Combine(ReviewRoot.Fixtures,"repo")))Assert.Throws<InvalidOperationException>(()=>ReviewRoot.Release());
            ReviewRoot.Release();Assert.Throws<ArgumentException>(()=>ReviewRoot.Configure(root,false));
        }
        [Test] public void IdentityMismatchDoesNotOpenWriter()
        {
            string root=Fresh();ReviewRoot.Configure(root,false);ReviewRoot.Release();string marker=Path.Combine(root,"review-environment.json");string body=File.ReadAllText(marker);File.WriteAllText(marker,body.Replace("NoSpark.Forja.Review","Unknown.Foreign"));
            Assert.Throws<InvalidDataException>(()=>ReviewRoot.Configure(root,true));Assert.AreEqual(body.Replace("NoSpark.Forja.Review","Unknown.Foreign"),File.ReadAllText(marker));
        }
        [Test] public void ProfilesSaveAndContinueStayInsideConfiguredRoot()
        {
            // The reused R04 contract creates a base snapshot, which Fundicion correctly rejects.
            string previousProduct = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = "NoSpark.Renacimiento.R04.StorageTests";
                Assert.IsFalse(FoundryExpeditionReview.TramaSelected);
                string root=Fresh();ReviewRoot.Configure(root,false);Assert.IsNull(ReviewProfiles.FindLatest());
                var previous=new R04Tests();previous.NewExperienceNeverOverwritesPriorProgressAndReadReleasesWriter();
                string latest=ReviewProfiles.FindLatest();Assert.IsTrue(latest.StartsWith(ReviewRoot.Fixtures+Path.DirectorySeparatorChar));
                string telemetry=Path.Combine(ReviewRoot.Telemetry,"probe.json"),capture=Path.Combine(ReviewRoot.Captures,"probe.wav");
                Assert.AreEqual(Path.GetFullPath(capture),ReviewRoot.ValidateChild(capture,ReviewRoot.Captures));
                Assert.Throws<ArgumentException>(()=>ReviewRoot.ValidateChild("D:/Unity/OperacionRenacimiento/R04/audio.wav",ReviewRoot.Captures));
                File.WriteAllText(telemetry,"synthetic evidence");ReviewRoot.Release();ReviewProfiles.Direct();ReviewRoot.Configure(root,true);Assert.IsNotNull(ReviewProfiles.FindLatest());
            }
            finally
            {
                ReviewProfiles.Direct();
                PlayerSettings.productName = previousProduct;
            }
        }
        [Test] public void PersistenceAndRestorationInvariantsUnchanged()
        {
            ReviewRoot.Configure(Fresh(),false);var p=new PersistenceTests();
            p.NormalWriteAndRecoveryAcrossRepositorySessions();p.StaleRevisionAndSingleWriterAndRelease();p.CorruptPrincipalRecoversBackupAndDoesNotPoisonIt();p.BothInvalidRefusesNewProfileAndPreservesBytes();p.FutureSchemaNeverFallsBackToOlderBackup();p.RestorationAcknowledgedOnceRetryAndResumeSyntheticOnly();p.FailedRestorationHasNoPermanentConsequenceUntilRetry();
            foreach(var fault in new[]{StorageFault.BeforeReplace,StorageFault.AccessDenied,StorageFault.NoSpace,StorageFault.IncompleteTemporary})p.WriteFailureNeverAcknowledgesOrChangesCommittedBytes(fault);
            foreach(string mutation in new[]{"model","restoration","space","content"})new PersistenceValidationTests().ValidChecksumUnknownDataIsPreservedAndNeverFallsBack(mutation);
            new WorldTests().EquipmentDiscoveriesRoutesAndRestorationsResumeAcrossSessions();
        }
        [Test] public void SyntheticCaptureWritesOnlyInsideCaptures()
        {
            ReviewRoot.Configure(Fresh(),false);var go=new GameObject("F03.1 synthetic audio path check");
            try {
                var capture=go.AddComponent<R04AudioCapture>();capture.Begin();
                typeof(R04AudioCapture).GetMethod("OnAudioFilterRead",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(capture,new object[]{new float[480],1});
                Assert.Throws<ArgumentException>(()=>capture.Finish("D:/Unity/OperacionRenacimiento/R04/not-accessed.wav"));
                string path=Path.Combine(ReviewRoot.Captures,"synthetic.wav");capture.Finish(path);Assert.AreEqual(1004,new FileInfo(path).Length);Assert.AreEqual(480,capture.SampleCount);
            }finally{Object.DestroyImmediate(go);}
        }
        [UnityTest] public IEnumerator EditorPlayReleaseAndReopenContinue()
        {
            string root=Fresh();SessionState.SetString(ReviewStorageBootstrap.RootKey,root);SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,false);
            for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)Assert.IsFalse(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty,"Do not discard a dirty scene");
            EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode();
            var menu=Object.FindAnyObjectByType<R04Menu>();Assert.IsNotNull(menu);Assert.IsTrue(ReviewRoot.IsConfigured);Assert.IsNull(menu.Available);Assert.IsTrue(menu.StartNew());yield return null;
            var host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host&&host.Ready,host?host.Error:"No host");string profile=host.FixturePath;string evidence=host.EvidencePath;
            Assert.IsTrue(profile.StartsWith(ReviewRoot.Fixtures+Path.DirectorySeparatorChar));Assert.IsTrue(evidence.StartsWith(ReviewRoot.Telemetry+Path.DirectorySeparatorChar));
            host.enabled=false;host.Session.Combat.Player.Position=new V(-7.3f,0);host.Session.Step(.02f,new FrameInput{Move=V.right});
            host.Session.Travel(StableIds.Encounter);WorldTests.Clear(host.Session);Assert.IsTrue(host.Session.RestoreService());
            host.ReturnToMenu();yield return null;menu=Object.FindAnyObjectByType<R04Menu>();Assert.IsNotNull(menu.Available);Assert.IsTrue(menu.Continue());yield return null;host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host.Ready);Assert.IsTrue(host.Session.State.Restored);
            yield return new ExitPlayMode();Assert.IsFalse(ReviewRoot.IsConfigured);
            using(var file=new FileStream(Path.Combine(root,".review-writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None))Assert.Greater(file.Length,-1);
            Assert.Greater(new FileInfo(evidence).Length,0);
            SessionState.SetString(ReviewStorageBootstrap.RootKey,root);SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,true);
            EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode();
            menu=Object.FindAnyObjectByType<R04Menu>();Assert.IsNotNull(menu.Available);Assert.IsTrue(menu.Continue());yield return null;host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host.Ready);Assert.IsTrue(host.Session.State.Restored);
            yield return new ExitPlayMode();Assert.IsFalse(ReviewRoot.IsConfigured);
        }
    }
}
