using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Core;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H13Gameplay.Tests
{
    public sealed class ArchiveFlowTests
    {
        const string H13="Assets/NoSpark/H13Gameplay/Scenes/NoSpark_H13_El_Archivo_Recuerda.unity";
        const string H12="Assets/NoSpark/H12Gameplay/Scenes/NoSpark_H12_La_Expedicion_Viva.unity";

        [UnityTest] public IEnumerator ReadingFromRefugeReturnsWithRecordAndProjector()=>Run(ArchiveWing.Reading);
        [UnityTest] public IEnumerator CustodyPlaysExclusiveRoomsAndPaysDifferentOffer()=>Run(ArchiveWing.Custody);

        static IEnumerator Run(ArchiveWing wing)
        {
            yield return new EnterPlayMode();
            yield return Load(H13);
            var stage=Object.FindAnyObjectByType<StageASession>();
            var director=stage.GetComponent<OperationDirector>();
            var refuge=stage.GetComponent<TramaRefuge>();
            var archive=stage.GetComponent<ArchiveLink>();
            string directory=Temporary();
            string path=Path.Combine(directory,"save.json");
            var store=new OperationSaveStore(path);
            try
            {
                Assert.IsTrue(director.UseStore(store));
                Assert.IsTrue(refuge.Active);
                Assert.IsFalse(refuge.RequestArchive());
                store.Write(new OperationSave{profile=new CampaignProfile{foundryRestored=true}});
                Assert.IsTrue(director.UseStore(store));
                Assert.IsTrue(refuge.RequestArchive());
                Assert.AreEqual(CampaignOperation.Archive,director.ActiveOperation);
                Assert.IsTrue(director.State.ResolveOffer(false));
                Assert.IsTrue(director.State.ChooseRoute(0,0));
                BeginCombat(stage,director);
                for(int index=0;index<8;index++)
                {
                    yield return ResolveVivero(stage,director,index);
                    Assert.IsTrue(director.Continue());
                    At(stage,RoomLayout.Exit);
                    Assert.IsTrue(stage.TryAdvanceAtExit());
                    if(index==3)BeginCombat(stage,director);
                }
                Assert.AreEqual(8,stage.RoomIndex);
                Assert.AreEqual(TrialPhase.Entry,stage.Phase);
                Assert.IsFalse(director.Save.profile.reservoirRestored);
                Assert.IsFalse(director.Save.profile.archiveRestored);
                BeginCombat(stage,director);

                for(int room=8;room<15;room++)
                {
                    Assert.AreEqual(room,stage.RoomIndex);
                    var instance=stage.RoomRoot.GetComponent<ArchiveEncounter>();
                    Assert.IsNotNull(instance);
                    var id=director.ArchiveState.TemplateAt(room-8);
                    Assert.AreEqual(id,instance.Id);
                    var spec=ArchiveRoomSpec.Get(id);
                    Assert.IsFalse(archive.Ready(stage));
                    Assert.IsFalse(director.SaveSafe());
                    if(id==ArchiveRoom.Stacks)
                    {
                        Assert.IsTrue(stage.Enemies.Any(e=>e.GetComponent<ArchiveSentinel>()));
                        Assert.IsTrue(stage.Enemies.Any(e=>e.GetComponent<ArchiveRecorder>()));
                        var hits=new RaycastHit2D[64];
                        Vector2 from=new Vector2(-2.2f,-1.65f);
                        Vector2 clipped=ArchiveBeam.End(from,Vector2.right,3.8f,hits);
                        Assert.Less(clipped.x,0);
                        // A line initially blocked by the physical box opens after a completed shift.
                        Walk(stage,spec.Controls[0].Position);
                        Assert.IsTrue(archive.Interact(stage));
                        At(stage,spec.Rails[0].B);
                        SimulateHydraulics(archive,stage,36);
                        Assert.Less(ArchiveBeam.End(from,Vector2.right,3.8f,hits).x,0,
                            "El anaquel regresa si el jugador ocupa el carril.");
                        Walk(stage,spec.Controls[0].Position);
                        Assert.IsTrue(archive.Interact(stage));
                        SimulateHydraulics(archive,stage);
                        Assert.Greater(ArchiveBeam.End(from,Vector2.right,3.8f,hits).x,1f);
                    }
                    foreach(var enemy in stage.Enemies.ToArray())enemy.Damage(9000);
                    foreach(int control in Order(id,wing))
                    {
                        Walk(stage,spec.Controls[control].Position);
                        Assert.IsTrue(archive.Interact(stage));
                        if(id==ArchiveRoom.Counterweights && control==0)SimulateHydraulics(archive,stage);
                    }
                    Assert.IsTrue(archive.Ready(stage));
                    for(int frame=0;frame<120 && stage.InCombat;frame++)yield return null;
                    Assert.AreEqual(TrialPhase.Cleared,stage.Phase);
                    Assert.IsTrue(director.State.OfferPending);
                    Assert.IsFalse(director.State.PayAndOffer(room-8));
                    if(room==13)
                    {
                        var choices=director.CurrentPieceOffer();
                        Assert.AreEqual((int)(wing==ArchiveWing.Reading?ShapeKind.Halo:ShapeKind.Lanza),choices[0].Value);
                        int money=director.State.Money;
                        int mask=director.ArchiveState.roomMask;
                        Assert.IsTrue(director.ReturnToRefuge());
                        yield return null;
                        Assert.IsTrue(refuge.Active);
                        Assert.IsTrue(HasSprite(stage,"Proyector del Archivo · apagado"));
                        Assert.IsFalse(store.Read(out _).profile.archiveRestored);
                        Assert.IsTrue(director.UseStore(store));
                        Assert.IsTrue(refuge.RequestResume());
                        Assert.AreEqual(mask,stage.RoomRoot.GetComponent<ArchiveEncounter>().Mask);
                        Assert.AreEqual(wing,director.ArchiveState.wing);
                        Assert.AreEqual(money,director.State.Money);
                        Assert.IsFalse(director.State.PayAndOffer(5));
                        Assert.IsTrue(director.TakeCurrentPiece(0));
                        Assert.AreEqual(choices[0].Value,director.State.Reserve.Single().Value);
                    }
                    else Assert.IsTrue(director.State.ResolveOffer(false));
                    Assert.IsTrue(director.Continue());
                    Walk(stage,RoomLayout.Exit);
                    Assert.IsTrue(stage.TryAdvanceAtExit());
                    if(room==ArchiveProgress.CrossingRoom)
                    {
                        Assert.AreEqual(wing,director.ArchiveState.wing);
                        Assert.AreEqual(TrialPhase.Workshop,stage.Phase);
                        BeginCombat(stage,director);
                    }
                }
                Assert.AreEqual(ArchiveProgress.BossRoom,stage.RoomIndex);
                Assert.AreEqual(ArchiveProgress.AllFragments,director.ArchiveState.fragments);
                Assert.IsFalse(archive.TryFinishInteraction());
                var boss=stage.Enemies.Single();
                var guardian=boss.GetComponent<ArchivistGuardian>();
                Assert.IsNotNull(guardian);
                Assert.AreEqual(ArchivistGuardian.Integrity,boss.Health);
                if(wing==ArchiveWing.Reading)
                {
                    At(stage,new Vector2(-8.4f,2.75f));
                    for(int i=0;i<240 && guardian.Beat!=ArchivistBeat.ReplayWarning;i++)
                        yield return new WaitForFixedUpdate();
                    Assert.AreEqual(ArchivistBeat.ReplayWarning,guardian.Beat);
                    boss.Damage(2200);
                    Assert.IsTrue(guardian.SecondPhase);
                    At(stage,new Vector2(-8.4f,-2.8f));
                    for(int i=0;i<180 && guardian.Beat!=ArchivistBeat.SweepWarning;i++)
                        yield return new WaitForFixedUpdate();
                    Assert.AreEqual(ArchivistBeat.SweepWarning,guardian.Beat);
                    for(int i=0;i<180 && guardian.Beat!=ArchivistBeat.Recovery;i++)
                        yield return new WaitForFixedUpdate();
                    Assert.AreEqual(ArchivistBeat.Recovery,guardian.Beat);
                }
                boss.Damage(5000);
                for(int i=0;i<120 && stage.InCombat;i++)yield return null;
                Assert.AreEqual(TrialPhase.Cleared,stage.Phase);
                Assert.AreEqual(200,director.State.Earned);
                Assert.IsFalse(director.OpenArchiveRecord());
                Assert.IsFalse(director.CompleteArchive());
                Assert.IsTrue(director.State.ResolveOffer(false));
                Assert.IsTrue(director.Continue());
                Assert.IsFalse(director.CompleteArchive());
                Walk(stage,ArchiveRoomSpec.RecordTerminal);
                Assert.IsTrue(archive.TryFinishInteraction());
                Assert.IsTrue(store.Read(out _).run.archive.recordOpened);
                Assert.IsFalse(store.Read(out _).profile.archiveRestored);
                if(wing==ArchiveWing.Reading)
                {
                    Assert.IsTrue(director.ReturnToRefuge());
                    yield return null;
                    Assert.IsTrue(HasSprite(stage,"Proyector del Archivo · apagado"));
                    Assert.IsTrue(director.UseStore(store));
                    Assert.IsTrue(refuge.RequestResume());
                    Assert.IsTrue(director.ArchiveState.recordOpened);
                    Assert.IsTrue(director.Continue());
                }
                Walk(stage,ArchiveRoomSpec.ReturnGate);
                if(wing==ArchiveWing.Reading)
                {
                    byte[] primary=File.ReadAllBytes(path);
                    string backupPath=path+".bak";
                    byte[] backup=File.Exists(backupPath)?File.ReadAllBytes(backupPath):null;
                    File.Delete(backupPath);
                    File.WriteAllText(path,"{prueba de escritura interrumpida");
                    Assert.IsFalse(archive.TryFinishInteraction());
                    Assert.IsFalse(director.Save.profile.archiveRestored);
                    Assert.IsTrue(director.Save.run.archive.recordOpened);
                    Assert.IsFalse(director.InRefuge);
                    File.WriteAllBytes(path,primary);
                    if(backup!=null)File.WriteAllBytes(backupPath,backup);
                }
                Assert.IsTrue(archive.TryFinishInteraction());
                Assert.IsFalse(director.CompleteArchive());
                Assert.IsNull(store.Read(out _).run);
                Assert.IsTrue(store.Read(out _).profile.archiveRestored);
                Assert.IsFalse(store.Read(out _).profile.reservoirRestored);
                yield return null;
                Assert.IsTrue(refuge.Active);
                Assert.IsTrue(HasSprite(stage,"Proyector del Archivo · activo"));
                Assert.IsTrue(HasSprite(stage,"Proyección del registro recuperado"));
                if(wing==ArchiveWing.Reading)
                {
                    yield return Load(H13);
                    stage=Object.FindAnyObjectByType<StageASession>();
                    director=stage.GetComponent<OperationDirector>();
                    refuge=stage.GetComponent<TramaRefuge>();
                    Assert.IsTrue(director.UseStore(new OperationSaveStore(path)));
                    refuge.SuspendPresentation();refuge.RestorePresentation();
                    yield return null;
                    Assert.IsTrue(HasSprite(stage,"Proyector del Archivo · activo"));
                }
            }
            finally
            {
                if(stage)Object.DestroyImmediate(stage.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator DefeatAndDeliberateWithdrawalDoNotRestoreTheService()
        {
            yield return new EnterPlayMode();
            yield return Load(H13);
            var stage=Object.FindAnyObjectByType<StageASession>();
            var director=stage.GetComponent<OperationDirector>();
            string directory=Temporary();
            var store=new OperationSaveStore(Path.Combine(directory,"save.json"));
            try
            {
                store.Write(ArchiveTestSaves.Make(6,ArchiveWing.Custody));
                Assert.IsTrue(director.UseStore(store));
                Assert.IsTrue(director.Resume());
                Assert.IsTrue(director.Continue());
                Walk(stage,RoomLayout.Exit);
                Assert.IsTrue(stage.TryAdvanceAtExit());
                Assert.AreEqual(ArchiveProgress.BossRoom,stage.RoomIndex);
                Assert.IsFalse(director.WithdrawArchive());
                stage.Player.ConfigureIntegrity(100,1);
                stage.Player.Hit(new HitInfo(stage.NextExecution(),Team.Enemy,HitSource.EnemyProjectile,10));
                Assert.AreEqual(TrialPhase.Defeated,stage.Phase);
                Assert.IsTrue(director.ReturnToRefuge());
                Assert.IsNull(store.Read(out _).run);
                Assert.IsFalse(store.Read(out _).profile.archiveRestored);
                store.Write(ArchiveTestSaves.Make(3,ArchiveWing.Reading));
                Assert.IsTrue(director.UseStore(store));
                Assert.IsTrue(director.Resume());
                Assert.IsTrue(director.WithdrawArchive());
                Assert.IsNull(store.Read(out _).run);
                Assert.IsFalse(store.Read(out _).profile.archiveRestored);
            }
            finally
            {
                if(stage)Object.DestroyImmediate(stage.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator ArchiveSceneLoadsReservoirAndOldSceneSafelyRejectsAnArchiveAttempt()
        {
            yield return new EnterPlayMode();
            yield return Load(H13);
            var stage=Object.FindAnyObjectByType<StageASession>();
            var director=stage.GetComponent<OperationDirector>();
            string directory=Temporary();
            var store=new OperationSaveStore(Path.Combine(directory,"save.json"));
            try
            {
                var save=ArchiveTestSaves.Make(-1,ArchiveWing.Reading);
                save.run.operation=CampaignOperation.Reservoir;
                save.run.livingRoute=new LivingRoute{seed=31,plan=1};
                save.run.reservoir=new ReservoirProgress{access=true,intake=WaterRoute.North,crossing=WaterRoute.South};
                store.Write(save);
                Assert.IsTrue(director.UseStore(store));
                Assert.IsTrue(director.Resume());
                Assert.AreEqual(CampaignOperation.Reservoir,director.ActiveOperation);
                Assert.AreEqual(31,director.RoutePlan.seed);
                Assert.AreEqual(13,stage.Progress.RoomCount);
                Assert.IsTrue(director.ReturnToRefuge());
                yield return Load(H12);
                stage=Object.FindAnyObjectByType<StageASession>();
                director=stage.GetComponent<OperationDirector>();
                store.Write(ArchiveTestSaves.Make(3,ArchiveWing.Reading));
                Assert.IsTrue(director.UseStore(store));
                Assert.IsFalse(director.Resume());
                StringAssert.Contains("H13",director.Message);
                Assert.AreEqual(ArchiveWing.Reading,store.Read(out _).run.archive.wing);
            }
            finally
            {
                if(stage)Object.DestroyImmediate(stage.gameObject);
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            yield return new ExitPlayMode();
        }

        static IEnumerator Load(string scene)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return null;
        }

        static string Temporary()=>Path.Combine(Path.GetTempPath(),"nospark-h13-"+Guid.NewGuid().ToString("N"));
        static void BeginCombat(StageASession stage,OperationDirector director)
        {
            Assert.IsTrue(director.Continue());
            stage.ConfirmAndStart();
            Assert.IsTrue(stage.InCombat);
        }

        static IEnumerator ResolveVivero(StageASession stage,OperationDirector director,int index)
        {
            Assert.AreEqual(index,stage.RoomIndex);
            Assert.IsTrue(stage.InCombat);
            if(stage.Objective.Kind==EncounterKind.Combat)
            {
                foreach(var enemy in stage.Enemies.ToArray())enemy.Damage(9000);
                for(int frame=0;frame<120 && stage.InCombat;frame++)yield return null;
            }
            else
            {
                foreach(var point in stage.ObjectiveDefinition.interactions)
                {
                    At(stage,point);
                    Assert.IsTrue(stage.TryInteractObjective());
                }
                At(stage,RoomLayout.Exit);
                stage.TryAdvanceAtExit();
            }
            Assert.AreEqual(TrialPhase.Cleared,stage.Phase);
            Assert.IsTrue(director.State.ResolveOffer(false));
            if(index<6)Assert.IsTrue(director.State.ChooseRoute(index+1,0));
        }

        static int[] Order(ArchiveRoom id,ArchiveWing wing)
        {
            switch(id)
            {
                case ArchiveRoom.Stacks:return new[]{1};
                case ArchiveRoom.Labels:return new[]{0,1,3,2,4};
                case ArchiveRoom.Crossing:return new[]{wing==ArchiveWing.Reading?0:1,2};
                case ArchiveRoom.Loom:return new[]{0,2,1,3};
                case ArchiveRoom.Collation:return new[]{0,1,3,4};
                case ArchiveRoom.Gallery:return new[]{0,1};
                default:return new[]{0,1,2};
            }
        }

        static bool HasSprite(StageASession stage,string name)=>stage.GetComponentsInChildren<SpriteRenderer>().Any(r=>r.name==name);
        static void At(StageASession stage,Vector2 point){stage.Player.Teleport(point);Physics2D.SyncTransforms();}
        static void SimulateHydraulics(ArchiveLink archive,StageASession stage,int steps=22)
        {for(int i=0;i<steps;i++)archive.Tick(stage,.1f);}

        // Controlled player steps still use the game's circle sweep and sight checks.
        static void Walk(StageASession stage,Vector2 target)
        {
            const float cell=.25f;
            var hits=new RaycastHit2D[64];
            Vector2 start=stage.Player.Position;
            bool CanStep(Vector2 from,Vector2 to)=>
                (StagePhysics.Move(from,stage.Player.Radius,to-from,hits,false)-to).sqrMagnitude<.000009f;
            bool InRange(Vector2 p)=>(p-target).sqrMagnitude<.74f*.74f &&
                ((p-target).sqrMagnitude<.0001f || StagePhysics.Visible(p,target,hits));
            if(InRange(start))return;
            var root=new Vector2Int(Mathf.RoundToInt(start.x/cell),Mathf.RoundToInt(start.y/cell));
            var parents=new Dictionary<Vector2Int,Vector2Int>();
            var open=new Queue<Vector2Int>();
            var offsets=new[]{Vector2Int.left,Vector2Int.right,Vector2Int.up,Vector2Int.down};
            Vector2 Point(Vector2Int key)=>new Vector2(key.x*cell,key.y*cell);
            var seeds=new[]{root,root+Vector2Int.left,root+Vector2Int.right,root+Vector2Int.up,root+Vector2Int.down};
            foreach(var seed in seeds)
                if(CanStep(start,Point(seed))){parents.Add(seed,seed);open.Enqueue(seed);}
            while(open.Count>0)
            {
                var key=open.Dequeue();
                var point=Point(key);
                if(InRange(point))
                {
                    var path=new Stack<Vector2>();
                    for(;;)
                    {
                        path.Push(Point(key));
                        var parent=parents[key];
                        if(parent==key)break;
                        key=parent;
                    }
                    while(path.Count>0)
                    {
                        var to=path.Pop();
                        Assert.IsTrue(CanStep(stage.Player.Position,to));
                        At(stage,to);
                    }
                    return;
                }
                foreach(var offset in offsets)
                {
                    var next=key+offset;
                    if(Mathf.Abs(next.x)>37 || Mathf.Abs(next.y)>14 || parents.ContainsKey(next))continue;
                    if(!CanStep(point,Point(next)))continue;
                    parents.Add(next,key);open.Enqueue(next);
                }
            }
            Assert.Fail(stage.RoomName+" · sin camino físico a "+target);
        }
    }
}
