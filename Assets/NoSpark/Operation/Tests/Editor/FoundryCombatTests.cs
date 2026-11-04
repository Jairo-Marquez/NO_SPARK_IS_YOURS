using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.StageA;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;
namespace NoSpark.Operation.Tests
{
    public sealed class FoundryCombatTests
    {
        [UnityTest] public IEnumerator ShieldOpensDuringAnnouncementAndPressWaitsForItsWarning()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/NoSpark/Operation/Scenes/NoSpark_Operacion_Fundicion.unity",new LoadSceneParameters(LoadSceneMode.Single));yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();var d=s.GetComponent<OperationDirector>();
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-combat-"+Guid.NewGuid().ToString("N"));
            d.UseStore(new OperationSaveStore(Path.Combine(dir,"save.json")));d.StartOperation();d.State.ResolveOffer(false);d.State.ChooseRoute(0,0);
            var cp=s.CaptureSafeCheckpoint();cp.room=8;Assert.IsTrue(s.RestoreSafeCheckpoint(cp));Assert.IsTrue(d.Continue());s.ConfirmAndStart();s.TogglePause();
            s.Player.Teleport(new Vector2(-6,0));Assert.IsTrue(s.TrySpawnEnemy(EnemyKind.Escudero,new Vector2(5.5f,0)));
            var shield=s.Enemies.Last();var behaviour=shield.GetComponent<FoundryEnemy>();float health=shield.Health;
            s.Player.Teleport(shield.Position+Vector2.left);behaviour.Tick(0,1);
            s.ResolveHit(shield,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,10));Assert.AreEqual(health,shield.Health);
            s.Player.Teleport(shield.Position+Vector2.right);s.ResolveHit(shield,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,10));Assert.AreEqual(health-10,shield.Health);
            s.Player.Teleport(shield.Position+Vector2.left);behaviour.Tick(1.3f,1);s.ResolveHit(shield,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,10));Assert.AreEqual(health-20,shield.Health);
            s.Player.Teleport(new Vector2(-6,0));Assert.IsTrue(s.TrySpawnEnemy(EnemyKind.Prensa,new Vector2(6,0)));var press=s.Enemies.Last().GetComponent<FoundryEnemy>();
            s.Player.Teleport(new Vector2(5,0));s.Player.Integrity.Tick(2);float before=s.Player.Integrity.Value;
            press.Tick(1.3f,1);press.Tick(.99f,1);Assert.AreEqual(before,s.Player.Integrity.Value);press.Tick(.02f,1);Assert.AreEqual(before-s.Config.enemyDamage,s.Player.Integrity.Value);
            // The same attack cannot pay/damage twice on the next recovery tick.
            s.Player.Integrity.Tick(1);press.Tick(.01f,1);Assert.AreEqual(before-s.Config.enemyDamage,s.Player.Integrity.Value);
            d.State.End();if(Directory.Exists(dir))Directory.Delete(dir,true);
            LogAssert.NoUnexpectedReceived();yield return new ExitPlayMode();
        }
        [Test] public void CampanaUsesGuardianIntegrityAndRadius()
        {
            var go=new GameObject("Campana test");var config=ScriptableObject.CreateInstance<StageAConfig>();
            try{var actor=go.AddComponent<EnemyActor>();actor.kind=EnemyKind.Campana;var pattern=go.AddComponent<FoundryEnemy>();Assert.IsTrue(pattern.IsGuardian);Assert.AreEqual(3500,pattern.MaximumHealth(config));Assert.Greater(pattern.Radius,StageRules.U(11));}
            finally{Object.DestroyImmediate(go);Object.DestroyImmediate(config);}
        }
        [Test] public void DonationRestoresTheOriginalChannelEvenWithDuplicateEffects()
        {
            var channels=new[]{new ChannelState(TriggerKind.Manual,ShapeKind.Dardo,EffectKind.Chispa),new ChannelState(TriggerKind.Paso,ShapeKind.Halo,EffectKind.Chispa)};
            var donation=new DonationState();Assert.IsTrue(donation.Restore(EffectKind.Chispa,LayoutKind.Borde,true,channels,1));Assert.AreEqual(1,donation.SourceChannel);Assert.IsFalse(channels[0].Sealed);Assert.IsTrue(channels[1].Sealed);Assert.IsTrue(donation.RevisionUsed);
        }
    }
}
