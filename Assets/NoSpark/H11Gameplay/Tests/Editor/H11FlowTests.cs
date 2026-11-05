using System;
using System.Collections;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.H08Expedition;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H11Gameplay.Tests
{
    public sealed class H11FlowTests
    {
        private const string H11="Assets/NoSpark/H11Gameplay/Scenes/NoSpark_H11_Devolver_El_Agua.unity";
        private const string H10="Assets/NoSpark/H10Gameplay/Scenes/NoSpark_H10_El_Precio_De_Encender_Trama.unity";

        [UnityTest]
        public IEnumerator FullExpeditionUsesActualDistrictTransitionThenCompletesOnce()
        {
            yield return new EnterPlayMode();
            yield return Load(H11);
            var s=Object.FindAnyObjectByType<StageASession>();
            var d=s.GetComponent<OperationDirector>();
            var link=s.GetComponent<H11ReservoirLink>();
            var refuge=s.GetComponent<TramaRefuge>();
            var directory=NewDirectory();
            var path=Path.Combine(directory,"save.json");
            var store=new OperationSaveStore(path);
            try
            {
                Assert.IsTrue(d.UseStore(store));
                Assert.IsFalse(refuge.RequestReservoir());
                var profile=new OperationSave();
                profile.profile.foundryRestored=true;
                store.Write(profile);
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(refuge.RequestReservoir());
                var id=d.Save.run.id;
                Assert.AreEqual(CampaignOperation.Reservoir,d.Save.run.operation);
                Assert.IsTrue(d.State.ResolveOffer(false));
                Assert.IsTrue(d.State.ChooseRoute(0,0));
                StartCombat(s,d);
                for(int i=0;i<8;i++)
                {
                    yield return ClearVivero(s,d,i);
                    Assert.IsTrue(d.Continue());
                    s.Player.Teleport(RoomLayout.Exit);
                    Assert.IsTrue(s.TryAdvanceAtExit());
                    if(i==3)StartCombat(s,d);
                }
                yield return null;
                yield return null;
                Assert.IsTrue(link.Walking);
                Assert.IsFalse(s.GetComponent<H08ExpeditionController>().Active);
                Assert.AreEqual(1,Object.FindObjectsByType<PlayerActor>(FindObjectsSortMode.None).Length);
                Assert.AreEqual(8,s.RoomIndex);
                Assert.AreEqual(id,store.Read(out _).run.id);
                Assert.IsFalse(d.Continue());

                // First pass uses the dry north bridge. The locked south alternative remains solid.
                At(s,Hydraulics.Stations[0]);
                Assert.IsTrue(link.TryInteract());
                Walk(s,new Vector2(-7.2f,2.35f),new Vector2(-3.15f,2.35f),new Vector2(-2.3f,0));
                Assert.IsTrue(d.ReturnToRefuge());
                yield return null;
                Assert.IsTrue(refuge.Active);
                Assert.IsFalse(store.Read(out _).profile.reservoirRestored);
                Assert.IsTrue(HasVisual(s,"Canaleta del Embalse · seca"));
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(refuge.RequestResume());
                yield return null;
                Assert.IsTrue(link.Walking);
                Assert.AreEqual(Hydraulics.Entry,s.Player.Position);
                Assert.AreEqual(WaterRoute.North,d.Water.intake);
                Assert.AreEqual(WaterRoute.None,d.Water.crossing);
                Assert.AreEqual(id,d.Save.run.id);
                Walk(s, new Vector2(-8.55f,2.35f),new Vector2(-3.15f,2.35f),Hydraulics.Stations[3]);
                Assert.IsTrue(link.TryInteract());
                Assert.AreEqual(WaterRoute.South,d.Water.crossing);
                Walk(s,new Vector2(.5f,-2.23f),new Vector2(4.95f,-2.23f),Hydraulics.Stations[4]);
                Assert.IsTrue(link.TryInteract());
                Assert.IsFalse(link.Walking);
                Assert.IsTrue(store.Read(out _).run.reservoir.access);
                Assert.IsFalse(d.CompleteReservoir());

                StartCombat(s,d);
                Assert.IsTrue(s.InCombat);
                var pump=s.Enemies.Single();
                Assert.IsNotNull(pump.GetComponent<MotherPump>());
                Assert.AreEqual(4000,pump.Health);
                Assert.IsFalse(d.SaveSafe());
                s.ResolveHit(pump,new HitInfo(s.NextExecution(),Team.Player,HitSource.Needle,20,origin:s.Player.Position));
                Assert.AreEqual(3980,pump.Health);
                pump.Damage(10000);
                yield return null;
                for(int i=0;i<30 && s.InCombat;i++)yield return null;
                Assert.AreEqual(TrialPhase.Cleared,s.Phase);
                Assert.IsTrue(d.State.OfferPending);
                Assert.AreEqual(130,d.State.Earned);
                Assert.IsFalse(d.State.PayAndOffer(7));
                Assert.IsFalse(d.CompleteReservoir());
                Assert.IsTrue(d.State.ResolveOffer(false));
                Assert.IsTrue(d.Continue());
                At(s,Hydraulics.Service[2]);
                Assert.IsTrue(link.TryInteract());
                Assert.IsFalse(d.Save.profile.reservoirRestored);
                At(s,Hydraulics.Service[0]);
                Assert.IsTrue(link.TryInteract());
                Assert.AreEqual(WaterRoute.North,d.Water.channel);
                Assert.IsTrue(HasVisual(s,"channel_flowing"));
                Assert.IsFalse(store.Read(out _).profile.reservoirRestored);
                Assert.IsTrue(d.ReturnToRefuge());
                yield return null;
                Assert.IsTrue(refuge.Active);
                Assert.IsTrue(HasVisual(s,"Canaleta del Embalse · seca"));
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(refuge.RequestResume());
                Assert.AreEqual(WaterRoute.North,d.Water.channel);
                Assert.AreEqual(TrialPhase.Cleared,s.Phase);
                Assert.IsEmpty(s.Enemies);
                Assert.IsFalse(d.State.PayAndOffer(7));
                Assert.IsTrue(d.Continue());
                At(s,Hydraulics.Service[2]);
                byte[] primary=File.ReadAllBytes(path);
                string backupPath=path+".bak";
                byte[] backup=File.Exists(backupPath)?File.ReadAllBytes(backupPath):null;
                File.Delete(backupPath);
                File.WriteAllText(path,"{invalido");
                Assert.IsTrue(link.TryInteract());
                Assert.IsFalse(d.Save.profile.reservoirRestored);
                Assert.IsFalse(d.InRefuge);
                Assert.AreEqual(id,d.Save.run.id);
                File.WriteAllBytes(path,primary);
                if(backup!=null)File.WriteAllBytes(backupPath,backup);
                Assert.IsTrue(link.TryInteract());
                Assert.IsTrue(d.Save.profile.reservoirRestored);
                Assert.IsFalse(d.CompleteReservoir());
                Assert.IsTrue(store.Read(out _).profile.CanUse(3));
                Assert.IsNull(store.Read(out _).run);

                yield return Load(H11);
                s=Object.FindAnyObjectByType<StageASession>();
                d=s.GetComponent<OperationDirector>();
                refuge=s.GetComponent<TramaRefuge>();
                Assert.IsTrue(d.UseStore(store));
                refuge.SuspendPresentation();
                refuge.RestorePresentation();
                yield return null;
                Assert.IsTrue(HasVisual(s,"Canaleta del Embalse · agua"));
                Assert.IsTrue(d.SelectWorldShell(3));
                Assert.IsTrue(refuge.RequestNewAttempt());
                Assert.AreEqual(CampaignOperation.Foundry,d.ActiveOperation);
                Assert.AreEqual(90,s.Player.Integrity.Maximum);
                Assert.AreEqual(.9f,s.Player.MovementScale);
                Assert.AreEqual(65,s.Channels[0].Capacity);
                Assert.AreEqual((int)EffectKind.Resina,d.CurrentPieceOffer()[2].Value);
                Assert.IsTrue(d.TakeCurrentPiece(2));
                Assert.IsFalse(d.TakeCurrentPiece(2));
                Assert.AreEqual((int)EffectKind.Resina,d.State.Reserve.Single().Value);
                Assert.IsTrue(d.SaveSafe());
            }
            finally
            {
                if(s)Object.DestroyImmediate(s.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OtherBridgesArePhysicalAndPlayerDefeatLeavesTheProfileDry()
        {
            yield return new EnterPlayMode();
            yield return Load(H11);
            var s=Object.FindAnyObjectByType<StageASession>();
            var d=s.GetComponent<OperationDirector>();
            var refuge=s.GetComponent<TramaRefuge>();
            var link=s.GetComponent<H11ReservoirLink>();
            string directory=NewDirectory();
            var store=new OperationSaveStore(Path.Combine(directory,"save.json"));
            try
            {
                store.Write(H11RulesTests.Save(default,false));
                Assert.IsTrue(d.UseStore(store));
                Assert.IsTrue(refuge.RequestResume());
                yield return null;
                Assert.IsTrue(link.Walking);
                Assert.IsTrue(Blocked(Hydraulics.FirstX,Hydraulics.NorthY,s.Player.Radius));
                Assert.IsTrue(Blocked(Hydraulics.FirstX,Hydraulics.SouthY,s.Player.Radius));
                At(s,Hydraulics.Stations[1]);
                Assert.IsTrue(link.TryInteract());
                Assert.IsTrue(Blocked(Hydraulics.FirstX,Hydraulics.NorthY,s.Player.Radius));
                Assert.IsFalse(Blocked(Hydraulics.FirstX,Hydraulics.SouthY,s.Player.Radius));
                Walk(s,new Vector2(-7.2f,-2.05f),new Vector2(-2.5f,-2.05f),Hydraulics.Stations[2]);
                Assert.IsTrue(link.TryInteract());
                Assert.IsFalse(Blocked(Hydraulics.SecondX,Hydraulics.NorthY,s.Player.Radius));
                Assert.IsTrue(Blocked(Hydraulics.SecondX,Hydraulics.SouthY,s.Player.Radius));
                Walk(s,new Vector2(.5f,2.05f),new Vector2(4.85f,2.05f),Hydraulics.Stations[4]);
                Assert.IsTrue(link.TryInteract());
                StartCombat(s,d);
                Assert.IsTrue(s.InCombat);
                s.Player.Integrity.RestoreValue(1,0);
                s.Player.Hit(new HitInfo(s.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,10));
                Assert.AreEqual(TrialPhase.Defeated,s.Phase);
                Assert.IsTrue(d.ReturnToRefuge());
                yield return null;
                var save=store.Read(out _);
                Assert.IsNull(save.run);
                Assert.IsFalse(save.profile.reservoirRestored);
                Assert.IsTrue(save.profile.foundryRestored);
                Assert.IsTrue(HasVisual(s,"Canaleta del Embalse · seca"));
            }
            finally
            {
                if(s)Object.DestroyImmediate(s.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator PreviousSceneRefusesReservoirCheckpointAndPreservesIt()
        {
            yield return new EnterPlayMode();
            yield return Load(H10);
            var s=Object.FindAnyObjectByType<StageASession>();
            var d=s.GetComponent<OperationDirector>();
            string directory=NewDirectory();
            var store=new OperationSaveStore(Path.Combine(directory,"save.json"));
            try
            {
                store.Write(H11RulesTests.Save(H11RulesTests.Access,false));
                Assert.IsTrue(d.UseStore(store));
                Assert.IsFalse(d.ReservoirAvailable);
                Assert.IsFalse(d.Resume());
                StringAssert.Contains("H11",d.Message);
                Assert.AreEqual(CampaignOperation.Reservoir,store.Read(out _).run.operation);
            }
            finally
            {
                if(s)Object.DestroyImmediate(s.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        private static IEnumerator Load(string path)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(path,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }
        private static string NewDirectory()=>Path.Combine(Path.GetTempPath(),"NoSpark-H11-"+Guid.NewGuid().ToString("N"));
        private static void StartCombat(StageASession s,OperationDirector d){Assert.IsTrue(d.Continue());s.ConfirmAndStart();}
        private static bool HasVisual(StageASession s,string name)=>s.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name==name);
        private static void At(StageASession s,Vector2 point){s.Player.Teleport(point);Physics2D.SyncTransforms();}
        private static bool Blocked(float x,float y,float radius)
        {
            var from=new Vector2(x-1.15f,y);var delta=Vector2.right*2.3f;
            return Vector2.Distance(StagePhysics.Move(from,radius,delta,new RaycastHit2D[64],false),from+delta)>.05f;
        }
        private static void Walk(StageASession s,params Vector2[] positions)
        {
            var hits=new RaycastHit2D[64];
            foreach(var to in positions)
            {
                for(int i=0;i<120 && Vector2.Distance(to,s.Player.Position)>.012f;i++)
                    s.Player.Teleport(StagePhysics.Move(s.Player.Position,s.Player.Radius,
                        Vector2.ClampMagnitude(to-s.Player.Position,.12f),hits));
                Assert.That(Vector2.Distance(to,s.Player.Position),Is.LessThan(.02f),"No se pudo caminar a "+to);
            }
        }

        private static IEnumerator ClearVivero(StageASession s,OperationDirector d,int room)
        {
            Assert.AreEqual(room,s.RoomIndex);
            Assert.IsTrue(s.InCombat);
            if(s.Objective.Kind==EncounterKind.Combat)
            {
                foreach(var enemy in s.Enemies.ToArray())enemy.Damage(10000);
                for(int frame=0;frame<120 && s.InCombat;frame++)yield return null;
            }
            else
            {
                foreach(var point in s.ObjectiveDefinition.interactions)
                {
                    At(s,point);
                    Assert.IsTrue(s.TryInteractObjective());
                }
                At(s,RoomLayout.Exit);
                s.TryAdvanceAtExit();
            }
            Assert.AreEqual(TrialPhase.Cleared,s.Phase);
            Assert.IsTrue(d.State.ResolveOffer(false));
            if(room<6)Assert.IsTrue(d.State.ChooseRoute(room+1,0));
        }
    }
}
