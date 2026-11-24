using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    // Harness only: each NUnit test gets a new explicit F04 environment. No old profiles.
    public abstract class ReviewTestScope
    {
        string previousRoot; bool previousReopen,previousTesitura;
        [SetUp] public void ConfigureReviewEnvironment()
        {
            Assert.IsFalse(EditorApplication.isPlaying,"Test requires stopped Editor");
            previousRoot=SessionState.GetString(ReviewStorageBootstrap.RootKey,"");
            previousTesitura=SessionState.GetBool(TesituraReview.Key,false);
            previousReopen=SessionState.GetBool(ReviewStorageBootstrap.ReopenKey,false);
            ReviewStorageBootstrap.Release();
            string root=Path.Combine(ReviewRoot.AuthorizedParent,"f04-test-"+Guid.NewGuid().ToString("N"));
            ReviewRoot.Configure(root,false);
            SessionState.SetString(ReviewStorageBootstrap.RootKey,root);
            SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,true);
        }
        [UnityTearDown] public IEnumerator ReleaseReviewEnvironment()
        {
            if(EditorApplication.isPlaying)yield return new ExitPlayMode();
            SessionState.SetBool(TesituraReview.Key,previousTesitura);
            ReviewStorageBootstrap.Release();
            SessionState.SetString(ReviewStorageBootstrap.RootKey,previousRoot??"");
            SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,previousReopen);
        }
        public static string EvidenceFile(string name)=>ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Evidence,name),ReviewRoot.Evidence);
        public static void ReopenEnvironmentAfterPlay()
        {
            Assert.IsFalse(EditorApplication.isPlaying);
            string root=SessionState.GetString(ReviewStorageBootstrap.RootKey,"");
            Assert.IsTrue(Path.GetFileName(root).StartsWith("f04-test-",StringComparison.Ordinal),"Only this test run's explicit root may reopen");
            if(!ReviewRoot.IsConfigured)ReviewRoot.Configure(root,true);
        }
    }
}
