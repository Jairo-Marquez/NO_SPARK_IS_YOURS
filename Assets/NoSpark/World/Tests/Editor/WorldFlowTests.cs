using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace NoSpark.World.Tests
{
    public sealed class WorldFlowTests
    {
        [UnityTest] public IEnumerator RefugeUsesOneProfileAndResumePreservesSameAttempt()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/NoSpark/World/Scenes/NoSpark_Trama_Refugio.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var owner=s.GetComponent<OperationDirector>();var world=s.GetComponent<TramaRefuge>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-world-flow-"+Guid.NewGuid().ToString("N"));
            Assert.IsTrue(owner.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json"))));
            Assert.IsTrue(world.Active);Assert.IsTrue(owner.InRefuge);Assert.AreEqual(1,Object.FindObjectsByType<StageASession>(FindObjectsSortMode.None).Length);
            string profile=owner.Save.profile.id;
            Assert.IsTrue(owner.MarkWorldSeen("world.intro"));Assert.IsTrue(owner.MarkWorldSeen("world.intro"));Assert.AreEqual(1,owner.Save.profile.worldSeen.Length);
            Assert.IsTrue(owner.SelectWorldShell(0));Assert.IsFalse(owner.SelectWorldShell(2));
            Assert.IsTrue(world.RequestNewAttempt());Assert.IsFalse(world.Active);Assert.IsFalse(owner.InRefuge);Assert.AreEqual(profile,owner.Save.profile.id);Assert.IsNotNull(owner.Save.run);
            string run=owner.Save.run.id;var snapshot=JsonUtility.ToJson(owner.Save.run);
            // Save is an entry checkpoint. Resume does not generate an offer or pay a reward.
            Assert.IsTrue(owner.ReturnToRefuge());yield return null;Assert.IsTrue(world.Active);Assert.IsTrue(world.RequestResume());Assert.AreEqual(run,owner.Save.run.id);Assert.AreEqual(snapshot,JsonUtility.ToJson(owner.Save.run));Assert.AreEqual(profile,owner.Save.profile.id);
            owner.State.ResolveOffer(false);owner.State.ChooseRoute(0,0);Assert.IsTrue(owner.Continue());s.ConfirmAndStart();s.Defeat();yield return null;
            Assert.IsNull(owner.Save.run);Assert.IsTrue(owner.ReturnToRefuge());yield return null;Assert.IsTrue(world.Active);Assert.IsTrue(WorldFacts.Seen(owner.Save.profile,"world.intro"));
            // Avoid touching the user's real profile; this fixture uses only its isolated store.
            Object.Destroy(s.gameObject);yield return null;if(Directory.Exists(dir))Directory.Delete(dir,true);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
    }
}
