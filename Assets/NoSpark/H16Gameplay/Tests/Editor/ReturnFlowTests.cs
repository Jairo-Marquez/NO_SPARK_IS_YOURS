using System.Collections;
using System.IO;
using System.Reflection;
using NoSpark.H14Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H16Gameplay.Tests
{
    public sealed class ReturnFlowTests
    {
        [UnityTest]
        public IEnumerator PanelsRenderAtAllTextScalesWithoutChangingSaveMessageOrConsent()
        {
            yield return new EnterPlayMode();
            yield return Load();
            var refuge=Object.FindAnyObjectByType<TramaRefuge>();
            var owner=refuge.GetComponent<OperationDirector>();
            using(var temp=new ReturnTestData.Store())
            {
                temp.Value.Write(ReturnTestData.Checkpoint(CampaignOperation.Reservoir,true));
                Assert.IsTrue(owner.UseStore(temp.Value));
                refuge.SuspendPresentation();refuge.RestorePresentation();
                yield return null;
                var view=(CampaignView)typeof(TramaRefuge).GetField("campaignView",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(refuge);
                Assert.IsNotNull(view);
                var pending=owner.Save.run;
                string before=JsonUtility.ToJson(owner.Save);
                byte[] disk=File.ReadAllBytes(temp.Path);
                owner.Message="No se pudo guardar; conserva la sesión abierta. Diagnóstico H16.";
                string message=owner.Message;
                float previousScale=ReadableUI.TextScale;
                try
                {
                    foreach(float scale in new[]{1f,1.25f,1.5f})
                    {
                        ReadableUI.TextScale=scale;
                        foreach(string panel in new[]{"prepare","records","map"})
                        {
                            refuge.OpenCampaignPanel(panel);
                            yield return null; yield return null;
                            Assert.AreEqual(before,JsonUtility.ToJson(owner.Save));
                            Assert.AreEqual(message,owner.Message);
                            CollectionAssert.AreEqual(disk,File.ReadAllBytes(temp.Path));
                            LogAssert.NoUnexpectedReceived();
                        }
                    }
                    // Keep the live H14 replacement review in front of the summary.
                    var review=(ReplacementReview)typeof(CampaignView).GetField("review",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
                    typeof(CampaignView).GetField("selected",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(view,CampaignOperation.Archive);
                    review.Begin(pending);
                    refuge.OpenCampaignPanel("prepare");
                    yield return null; yield return null;
                    Assert.AreSame(pending,review.Pending);
                    Assert.AreEqual(message,owner.Message);
                    view.Close();
                    Assert.IsNull(review.Pending);
                    Assert.IsFalse(review.Confirm(owner,refuge.RequestArchive));
                    CollectionAssert.AreEqual(disk,File.ReadAllBytes(temp.Path));

                    // Controlled load-error injection: this public API has no error setter.
                    var loadError=typeof(OperationDirector).GetField("loadError",BindingFlags.Instance|BindingFlags.NonPublic);
                    loadError.SetValue(owner,true);
                    foreach(string panel in new[]{"prepare","records"})
                    {
                        refuge.OpenCampaignPanel(panel);
                        yield return null; yield return null;
                        Assert.IsFalse(CampaignReturnSnapshot.From(owner,true).Verified);
                        Assert.AreEqual(before,JsonUtility.ToJson(owner.Save));
                        Assert.AreEqual(message,owner.Message);
                        LogAssert.NoUnexpectedReceived();
                    }
                    loadError.SetValue(owner,false);
                }
                finally{ReadableUI.TextScale=previousScale;}
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ConfirmedRestorationIsPersistedAndCaptureDoesNotConsumeItsNotice()
        {
            yield return new EnterPlayMode();
            using(var temp=new ReturnTestData.Store())
            {
                foreach(var operation in new[]{CampaignOperation.Foundry,CampaignOperation.Reservoir,CampaignOperation.Archive})
                {
                    temp.Value.Write(ReturnTestData.Checkpoint(operation,true));
                    yield return Load();
                    var session=Object.FindAnyObjectByType<StageASession>();
                    var owner=session.GetComponent<OperationDirector>();
                    var refuge=session.GetComponent<TramaRefuge>();
                    Assert.IsTrue(owner.UseStore(temp.Value));
                    Assert.IsTrue(refuge.RequestResume(),owner.Message);
                    if(operation==CampaignOperation.Archive)
                    {
                        Assert.IsTrue(owner.Continue());
                        session.Player.Teleport(RoomLayout.Exit);Physics2D.SyncTransforms();
                    }
                    byte[] valid=File.ReadAllBytes(temp.Path);
                    File.Delete(temp.Path+".bak");File.WriteAllText(temp.Path,"{interrupted H16 test");
                    var pending=owner.Save.run;
                    Assert.IsFalse(Complete(owner,operation));
                    string error=owner.Message;
                    var failed=CampaignReturnSnapshot.From(owner,true);
                    Assert.AreNotEqual(ReturnServiceState.Restored,failed.Services[(int)operation].State);
                    Assert.AreSame(pending,owner.Save.run);
                    Assert.AreEqual(error,owner.Message);
                    Assert.IsNull(owner.TakeRestorationNotice());
                    File.WriteAllBytes(temp.Path,valid);

                    Assert.IsTrue(Complete(owner,operation),owner.Message);
                    for(int i=0;i<3;i++)
                        Assert.AreEqual(ReturnServiceState.Restored,CampaignReturnSnapshot.From(owner,true).Services[(int)operation].State);
                    var view=TramaRefuge.CampaignViewFactory(refuge,session,owner);
                    Assert.AreEqual("consequences",view.Arrive());
                    Assert.IsNull(view.Arrive());
                    var disk=temp.Value.Read(out _);
                    Assert.IsTrue(CampaignGuide.Restored(disk.profile,operation));
                    Assert.IsNull(disk.run);
                    yield return Load();
                    owner=Object.FindAnyObjectByType<OperationDirector>();
                    Assert.IsTrue(owner.UseStore(temp.Value));
                    Assert.AreEqual(ReturnServiceState.Restored,CampaignReturnSnapshot.From(owner,true).Services[(int)operation].State);
                    Assert.IsNull(owner.TakeRestorationNotice());
                }
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator SuspendedAndWithdrawnArchiveNeverAnnounceRestoration()
        {
            yield return new EnterPlayMode();
            yield return Load();
            var owner=Object.FindAnyObjectByType<OperationDirector>();
            var refuge=owner.GetComponent<TramaRefuge>();
            using(var temp=new ReturnTestData.Store())
            {
                temp.Value.Write(ReturnTestData.Checkpoint(CampaignOperation.Archive,false));
                Assert.IsTrue(owner.UseStore(temp.Value));
                string id=owner.Save.run.id;
                Assert.IsTrue(refuge.RequestResume(),owner.Message);
                Assert.IsTrue(owner.ReturnToRefuge(),owner.Message);
                yield return null;
                Assert.AreEqual(id,owner.Save.run.id);
                Assert.IsTrue(CampaignReturnSnapshot.From(owner,true).CanResume);
                Assert.IsFalse(owner.Save.profile.archiveRestored);
                Assert.IsNull(owner.TakeRestorationNotice());
                Assert.IsTrue(refuge.RequestResume(),owner.Message);
                Assert.IsTrue(owner.WithdrawArchive(),owner.Message);
                var summary=CampaignReturnSnapshot.From(owner,true);
                Assert.IsFalse(summary.HasAttempt);
                Assert.AreEqual(ReturnServiceState.Pending,summary.Services[2].State);
                Assert.IsFalse(temp.Value.Read(out _).profile.archiveRestored);
                Assert.IsNull(owner.TakeRestorationNotice());
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator CancelAndFailedReplacementPreserveTheExactCheckpoint()
        {
            yield return new EnterPlayMode();
            yield return Load();
            var owner=Object.FindAnyObjectByType<OperationDirector>();
            var refuge=owner.GetComponent<TramaRefuge>();
            using(var temp=new ReturnTestData.Store())
            {
                temp.Value.Write(ReturnTestData.Checkpoint(CampaignOperation.Reservoir,true));
                Assert.IsTrue(owner.UseStore(temp.Value));
                var pending=owner.Save.run;
                string before=JsonUtility.ToJson(owner.Save);
                byte[] valid=File.ReadAllBytes(temp.Path);
                var review=new ReplacementReview();review.Begin(pending);
                CampaignReturnSnapshot.From(owner,true);
                review.Cancel();
                Assert.IsFalse(review.Confirm(owner,refuge.RequestArchive));
                Assert.IsFalse(refuge.RequestArchive());
                Assert.AreEqual(before,JsonUtility.ToJson(owner.Save));
                CollectionAssert.AreEqual(valid,File.ReadAllBytes(temp.Path));

                review.Begin(pending);
                File.Delete(temp.Path+".bak");File.WriteAllText(temp.Path,"{interrupted H16 test");
                Assert.IsFalse(review.Confirm(owner,refuge.RequestArchive));
                string error=owner.Message;
                var after=CampaignReturnSnapshot.From(owner,true);
                Assert.AreEqual("Intento suspendido · "+CampaignGuide.Checkpoint(pending),after.Attempt);
                Assert.AreEqual(before,JsonUtility.ToJson(owner.Save));
                Assert.AreSame(pending,review.Pending);
                Assert.AreEqual(error,owner.Message);
                Assert.IsTrue(refuge.Active);
                File.WriteAllBytes(temp.Path,valid);
                Assert.IsTrue(refuge.RequestResume(),owner.Message);
                Assert.AreEqual(pending.id,owner.Save.run.id);
                Assert.AreEqual(pending.livingRoute.seed,owner.RoutePlan.seed);
                Assert.IsTrue(owner.ReturnToRefuge(),owner.Message);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator DefeatRemovesAttemptWithoutRestoringItsDestination()
        {
            yield return new EnterPlayMode();
            yield return Load();
            var owner=Object.FindAnyObjectByType<OperationDirector>();
            var refuge=owner.GetComponent<TramaRefuge>();
            var session=owner.GetComponent<StageASession>();
            using(var temp=new ReturnTestData.Store())
            {
                temp.Value.Write(ReturnTestData.Checkpoint(CampaignOperation.Archive,false));
                Assert.IsTrue(owner.UseStore(temp.Value));
                Assert.IsTrue(refuge.RequestResume(),owner.Message);
                if(owner.State.OfferPending)Assert.IsTrue(owner.State.ResolveOffer(false));
                Assert.IsTrue(owner.State.ChooseRoute(0,0));
                Assert.IsTrue(owner.Continue(),owner.Message);
                session.ConfirmAndStart();
                session.Defeat(); // Controlled defeat; no claim of a manual combat test.
                Assert.AreEqual(TrialPhase.Defeated,session.Phase);
                Assert.IsTrue(owner.ReturnToRefuge(),owner.Message);
                var summary=CampaignReturnSnapshot.From(owner,true);
                Assert.IsFalse(summary.HasAttempt);
                Assert.AreEqual(ReturnServiceState.Pending,summary.Services[2].State);
                Assert.IsFalse(temp.Value.Read(out _).profile.archiveRestored);
                Assert.IsNull(owner.TakeRestorationNotice());
            }
            yield return new ExitPlayMode();
        }

        static bool Complete(OperationDirector owner,CampaignOperation operation)=>
            operation==CampaignOperation.Foundry?owner.CompleteOperation():
            operation==CampaignOperation.Reservoir?owner.CompleteReservoir():owner.CompleteArchive();

        static IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ReturnTestData.Scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;yield return null;
        }
    }
}
