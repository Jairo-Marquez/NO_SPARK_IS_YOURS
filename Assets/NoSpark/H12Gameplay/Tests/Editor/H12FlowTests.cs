using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.H11Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H12Gameplay.Tests
{
    public sealed class H12FlowTests
    {
        const string Scene="Assets/NoSpark/H12Gameplay/Scenes/NoSpark_H12_La_Expedicion_Viva.unity";
        [UnityTest] public IEnumerator MaintenanceReturnReloadAndRestore()=>Traverse(0,false);
        [UnityTest] public IEnumerator ButtressesReturnReloadAndRestore()=>Traverse(1,false);
        [UnityTest] public IEnumerator SpillwayDefeatPreservesTheProfile()=>Traverse(2,true);

        static IEnumerator Traverse(int plan,bool lose)
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();
            var d=s.GetComponent<OperationDirector>();
            var refuge=s.GetComponent<TramaRefuge>();
            var hydraulics=s.GetComponent<H11ReservoirLink>();
            var link=s.GetComponent<LivingReservoirLink>();
            string directory=Path.Combine(Path.GetTempPath(),"nospark-h12-"+Guid.NewGuid().ToString("N"));
            var store=new OperationSaveStore(Path.Combine(directory,"save.json"));
            try
            {
                Assert.IsTrue(d.UseStore(store));
                Assert.IsFalse(d.TryStartReservoir(plan));
                store.Write(H12RulesTests.Save(plan));
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(refuge.RequestResume());
                Assert.IsTrue(d.Continue());
                s.ConfirmAndStart();
                for(int room=8;room<12;room++)
                {
                    Assert.AreEqual(room,s.RoomIndex);
                    var scenario=(LivingScenario)s.Scenario(room);
                    Assert.AreEqual(d.RoutePlan.TemplateAt(room-8),scenario.Spec.Id);
                    var encounter=s.RoomRoot.GetComponent<LivingEncounter>();
                    Assert.IsNotNull(encounter);
                    foreach(var enemy in s.Enemies.ToArray())enemy.Damage(9999);
                    Assert.IsFalse(encounter.Ready);
                    // Drive the hydraulic clock on the dry spawn, then exercise the actual proximity handler.
                    for(int i=0;i<48;i++)encounter.Step(.1f);
                    foreach(int control in Order(scenario.Spec.Id))
                    {
                        At(s,scenario.Point(scenario.Spec.Controls[control]));
                        Assert.IsTrue(link.Interact(s));
                    }
                    Assert.IsTrue(encounter.Ready);
                    for(int frame=0;frame<120 && s.InCombat;frame++)yield return null;
                    Assert.AreEqual(TrialPhase.Cleared,s.Phase);
                    Assert.IsTrue(d.State.OfferPending);
                    Assert.IsTrue(d.State.ResolveOffer(false));
                    if(room==9)
                    {
                        int mask=encounter.Mask;
                        Assert.IsTrue(d.ReturnToRefuge());
                        yield return null;
                        Assert.IsFalse(d.Save.profile.reservoirRestored);
                        Assert.IsTrue(d.UseStore(store));
                        Assert.IsTrue(refuge.RequestResume());
                        Assert.AreEqual(mask,s.RoomRoot.GetComponent<LivingEncounter>().Mask);
                        Assert.IsFalse(d.State.PayAndOffer(1));
                    }
                    Assert.IsTrue(d.Continue());
                    At(s,RoomLayout.Exit);
                    Assert.IsTrue(s.TryAdvanceAtExit());
                }
                Assert.AreEqual(12,s.RoomIndex);
                var boss=s.Enemies.Single();
                Assert.AreEqual(EnemyKind.BombaMadre,boss.kind);
                if(lose)
                {
                    s.Player.ConfigureIntegrity(100,1);
                    s.Player.Hit(new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,10));
                    Assert.AreEqual(TrialPhase.Defeated,s.Phase);
                    Assert.IsTrue(d.ReturnToRefuge());
                    Assert.IsNull(store.Read(out _).run);
                    Assert.IsFalse(store.Read(out _).profile.reservoirRestored);
                }
                else
                {
                    boss.Damage(5000);
                    for(int frame=0;frame<120 && s.InCombat;frame++)yield return null;
                    Assert.AreEqual(70,d.State.Earned);
                    Assert.IsFalse(d.CompleteReservoir());
                    Assert.IsTrue(d.State.ResolveOffer(false));
                    Assert.IsTrue(d.Continue());
                    At(s,Hydraulics.Service[0]);
                    Assert.IsTrue(hydraulics.TryInteract());
                    Assert.IsFalse(store.Read(out _).profile.reservoirRestored);
                    At(s,Hydraulics.Service[2]);
                    Assert.IsTrue(hydraulics.TryInteract());
                    Assert.IsFalse(d.CompleteReservoir());
                    var profile=new OperationSaveStore(Path.Combine(directory,"save.json")).Read(out _);
                    Assert.IsNull(profile.run);
                    Assert.IsTrue(profile.profile.reservoirRestored);
                    Assert.IsTrue(profile.profile.CanUse(3));
                    yield return null;
                    Assert.IsTrue(s.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name=="Canaleta del Embalse · agua"));
                }
            }
            finally
            {
                if(s)Object.DestroyImmediate(s.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator EquippedFormsRunThroughTheSessionAndUseTheirOwnContactRules()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
            var s=Object.FindAnyObjectByType<StageASession>();
            var d=s.GetComponent<OperationDirector>();
            string directory=Path.Combine(Path.GetTempPath(),"nospark-h12-forms-"+Guid.NewGuid().ToString("N"));
            var store=new OperationSaveStore(Path.Combine(directory,"save.json"));
            try
            {
                var save=H12RulesTests.Save(0);
                save.profile.reservoirRestored=true;
                save.run.economy.equipped[1].value=save.run.session.channels[0].shape=(int)ShapeKind.Semilla;
                save.run.economy.equipped[4].value=save.run.session.channels[1].shape=(int)ShapeKind.Retorno;
                store.Write(save);
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(d.Resume());
                Assert.IsTrue(d.Continue());
                s.ConfirmAndStart();
                var target=s.Enemies[0];
                s.Enemies[1].Damage(9999);
                var body=target.GetComponent<Rigidbody2D>();
                At(s,new Vector2(-7,0));
                Vector2 aim=s.Player.Aim;
                float start=target.Health;
                body.position=s.Player.Position+aim*.98f;
                Physics2D.SyncTransforms();
                Assert.IsTrue(AbilityCaster.Cast(s,1));
                SpriteRenderer returning=null;
                for(int frame=0;frame<12 && !returning;frame++)
                {
                    body.position=s.Player.Position+aim*.98f;
                    Physics2D.SyncTransforms();
                    yield return new WaitForFixedUpdate();
                    returning=s.RoomRoot.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r=>r.name=="Retorno · vuelta");
                }
                Assert.IsNotNull(returning);
                Assert.That(target.Health, Is.EqualTo(start-12).Or.EqualTo(start-24), "Retorno debe haber producido uno o dos contactos de 12 al observar su regreso.");
                body.position=Vector2.Lerp(s.Player.Position,returning.transform.position,.55f);
                Physics2D.SyncTransforms();
                for(int frame=0;frame<12 && returning;frame++)yield return new WaitForFixedUpdate();
                Assert.AreEqual(start-24,target.Health);
                Assert.IsFalse(s.RoomRoot.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name.StartsWith("Retorno ·")));
                body.position=s.Player.Position+s.Player.Aim*.48f;
                Physics2D.SyncTransforms();
                Assert.IsTrue(AbilityCaster.Cast(s,0));
                SpriteRenderer area=null;
                for(int frame=0;frame<12 && !area;frame++)
                {
                    yield return new WaitForFixedUpdate();
                    area=s.RoomRoot.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r=>r.name=="Semilla · área");
                }
                Assert.IsNotNull(area);
                Assert.AreEqual(start-24,target.Health,"El proyectil planta el área sin infligir daño adicional.");
                Vector2 center=area.transform.position;
                At(s,new Vector2(-8.2f,2.55f));
                for(int frame=0;frame<220 && area;frame++)
                {
                    body.position=center;
                    Physics2D.SyncTransforms();
                    yield return new WaitForFixedUpdate();
                }
                Assert.AreEqual(start-42,target.Health);
            }
            finally
            {
                if(s)Object.DestroyImmediate(s.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        static int[] Order(int id)
        {
            switch(id)
            {
                case 0:case 6:return new[]{0,1};
                case 1:return new[]{0};
                case 3:return new[]{0,1,2};
                default:return new[]{0,2};
            }
        }
        static void At(StageASession s,Vector2 p){s.Player.Teleport(p);Physics2D.SyncTransforms();}
    }
}
