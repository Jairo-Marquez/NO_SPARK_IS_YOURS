using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class DungeonAccessTests
    {
        sealed class Store : ISnapshotRepository
        {
            SaveData current;
            public Store(SaveData data){current=data.Copy();}
            public SaveData Load()=>current.Copy();
            public bool Recovered=>false;
            public int Writes { get; private set; }
            public SaveData Commit(SaveData candidate,long expectedRevision)
            {
                Assert.That(expectedRevision,Is.EqualTo(current.Revision));
                Assert.That(candidate.Valid(),Is.True);
                current=candidate.Copy();
                current.Revision++;
                Writes++;
                return Load();
            }
            public void Dispose(){}
        }

        static void Find(SaveData data,params string[] rooms)
        {
            foreach(var room in rooms)data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,room);
        }

        internal static SaveData Seed(string id,bool open)
        {
            if(id=="rescate-ampliado.refugio.dependencia")
            {
                var rescue=GameSession.StartRescue(open?RescueReviewStart.Dungeon:RescueReviewStart.Refuge);
                rescue.Checkpoint=rescue.Temporary.Space=WorldGraph.RescueRefuge;
                rescue.DiscoveredSpaces=rescue.DiscoveredSpaces.Where(s=>s!=WorldGraph.RescueDungeon).ToArray();
                return rescue;
            }

            bool downstream=id=="vivero.bancales"||id==WorldGraph.ArchiveEntry;
            bool air=downstream||id=="patio.canal"&&open||id=="galeria.fundicion"&&open;
            var data=FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:air);
            if(downstream||id=="patio.canal"&&open)
            {
                data.ExpeditionCount=1;
                string[] rooms={StableIds.Encounter,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain};
                Find(data,rooms);
                foreach(var room in rooms)data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,room);
                foreach(var fact in new[]{StableIds.Lighting,WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.TesaRepair})
                    data.Restorations=WorldGraph.Add(data.Restorations,fact);
                foreach(var route in new[]{WorldGraph.East,WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut})
                    data.UnlockedRoutes=WorldGraph.Add(data.UnlockedRoutes,route);
            }
            if(downstream)
            {
                data.Content=WorldGraph.DownstreamContent;
                Find(data,WorldGraph.Canal,WorldGraph.Delivery);
                data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,WorldGraph.Canal);
                data.Restorations=WorldGraph.Add(data.Restorations,WorldGraph.CanalFlow);
                if(id==WorldGraph.ArchiveEntry&&open)
                {
                    Find(data,WorldGraph.Beds,WorldGraph.Head);
                    foreach(var room in new[]{WorldGraph.Beds,WorldGraph.Head})data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,room);
                    data.Restorations=WorldGraph.Add(data.Restorations,WorldGraph.Irrigation);
                }
                data.Checkpoint=data.Temporary.Space=WorldGraph.Delivery;
            }
            else if(id=="galeria.fundicion")
            {
                data.Checkpoint=data.Temporary.Space=StableIds.Beyond;
                Find(data,StableIds.Encounter,StableIds.Beyond);
                data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,StableIds.Encounter);
                data.Restorations=WorldGraph.Add(data.Restorations,StableIds.Lighting);
                data.UnlockedRoutes=WorldGraph.Add(data.UnlockedRoutes,WorldGraph.East);
            }
            return data;
        }

        static GameSession Open(Store store)=>new GameSession(new TestPhysics(),store,
            expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,dungeonAccessEdition:true,
            expandedRescueEdition:true,brassArchiveEdition:true,deliveryEdition:true);

        [TestCase("rescate-ampliado.refugio.dependencia")]
        [TestCase("patio.entrada")]
        [TestCase("galeria.fundicion")]
        [TestCase("patio.canal")]
        [TestCase("vivero.bancales")]
        [TestCase(WorldGraph.ArchiveEntry)]
        public void EntryUsesOneCommitAndCancellationKeepsExactSnapshot(string id)
        {
            using var store=new Store(Seed(id,true));
            var s=Open(store);
            var gate=s.Connections.Single(edge=>edge.Id==id);
            s.Combat.Player.Position=gate.Door;
            var start=s.Combat.Player.Position;
            var revision=s.State.Revision;
            int writes=store.Writes;
            int expeditions=s.State.ExpeditionCount;
            Assert.That(s.RouteOpen(gate),Is.True);
            Assert.That(s.Travel(gate.To),Is.False);
            Assert.That(R04Presentation.DoorContext(s),Does.Contain("abrir aviso"));
            Assert.That(s.Interact(),Is.True);
            Assert.That(s.Interact(),Is.False);
            Assert.That(s.PendingDungeonName,Is.Not.Empty);
            Assert.That(R04Presentation.DoorContext(s),Does.Contain("Mazmorra · "+s.PendingDungeonName)
                .And.Contain("Resuelve el aviso abierto"));
            s.Step(.2f,new FrameInput{Move=V.right});
            s.ResolveArchivePrompt(false);
            Assert.That(s.PendingArchivePrompt,Is.EqualTo(ArchivePrompt.None));
            Assert.That(s.Combat.Player.Position,Is.EqualTo(start));
            Assert.That(s.State.Revision,Is.EqualTo(revision));
            Assert.That(s.State.ExpeditionCount,Is.EqualTo(expeditions));
            Assert.That(store.Writes,Is.EqualTo(writes));
            Assert.That(s.Interact(),Is.True);
            s.ResolveArchivePrompt(true);
            s.ResolveArchivePrompt(true);
            Assert.That(store.Writes,Is.EqualTo(writes+1));
            Assert.That(s.State.ExpeditionCount,Is.EqualTo(expeditions+(id=="galeria.fundicion"?1:0)));
            Assert.That(s.State.Temporary.Space,Is.EqualTo(gate.To));
            var landed=s.State.Revision;
            s.Dispose();
            using var continued=Open(store);
            Assert.That(continued.State.Temporary.Space,Is.EqualTo(gate.To));
            Assert.That(continued.State.Revision,Is.EqualTo(landed));
            Assert.That(continued.PendingArchivePrompt,Is.EqualTo(ArchivePrompt.None));
        }

        [TestCase("rescate-ampliado.refugio.dependencia")]
        [TestCase("galeria.fundicion")]
        [TestCase("patio.canal")]
        [TestCase(WorldGraph.ArchiveEntry)]
        public void LockedAccessKeepsTheOriginalGate(string id)
        {
            using var store=new Store(Seed(id,false));
            using var s=Open(store);
            var gate=s.Connections.Single(edge=>edge.Id==id);
            s.Combat.Player.Position=gate.Door;
            long revision=s.State.Revision;
            Assert.That(s.RouteOpen(gate),Is.False);
            Assert.That(s.Interact(),Is.False);
            s.ResolveArchivePrompt(true);
            Assert.That(s.PendingArchivePrompt,Is.EqualTo(ArchivePrompt.None));
            Assert.That(s.State.Revision,Is.EqualTo(revision));
        }

        [TestCase("patio.fundicion")]
        [TestCase("vivero.retorno.vuelta")]
        [TestCase("fichas.reparto")]
        [TestCase("injertos.servicio.vuelta")]
        [TestCase("fundicion.entrada.almacen")]
        [TestCase("fichas.taller")]
        public void TransitAndShortcutsAreNotDungeonEntrances(string id)
        {
            using var s=Open(new Store(Seed(WorldGraph.ArchiveEntry,true)));
            var gate=s.Connections.Single(edge=>edge.Id==id);
            Assert.That(s.DungeonAccessName(gate),Is.Null);
        }

        static GameSession OpenCurrent(Store store, IWorldPhysics physics = null) =>
            new GameSession(physics ?? new TestPhysics(), store, expedition:true, tramaFoundry:true, downstream:true,
                archiveRun:true, expandedRescueEdition:true, brassArchiveEdition:true, deliveryEdition:true,
                dungeonAccessEdition:true, foundryIncursionR28:true, tramaOrientationEdition:true,
                windEdition:true, cisternEdition:true, pathsEdition:true, vigiliaEdition:true,
                atrioEdition:true, refugeEdition:true);

        static SaveData AtDoor(string id)
        {
            if (id is "rescate-ampliado.refugio.dependencia" or "patio.entrada" or "patio.canal" or "vivero.bancales")
                return Seed(id, true);
            var door = WorldGraph.RefugeCampaignConnections.Single(edge => edge.Id == id);
            var seed = RefugeR26Tests.Prior(WorldGraph.Delivery);
            Find(seed, door.From);
            seed.Checkpoint = seed.Temporary.Space = door.From;
            return seed;
        }

        [TestCase("rescate-ampliado.refugio.dependencia")]
        [TestCase("patio.entrada")]
        [TestCase("patio.canal")]
        [TestCase("vivero.bancales")]
        [TestCase(WorldGraph.WindDungeonEntry)]
        [TestCase(WorldGraph.CisternDungeonEntry)]
        [TestCase(WorldGraph.PathsQuarryDoor)]
        [TestCase(WorldGraph.PathsGardenDoor)]
        [TestCase(WorldGraph.VigiliaEntrance)]
        [TestCase(WorldGraph.AtrioDungeonDoor)]
        [TestCase("refugios.llaves.esclusa")]
        [TestCase("refugios.caseta.pasarela")]
        public void CurrentDoorPreservesPermissionThroughPendingConfirmationAndContinue(string id)
        {
            using var store = new Store(AtDoor(id));
            using (var s = OpenCurrent(store))
            {
                Assert.That(s.Connections.Count(edge => s.DungeonAccessName(edge) != null), Is.EqualTo(12));
                var gate = s.Connections.Single(edge => edge.Id == id);
                s.Combat.Player.Position = gate.Door;
                int writes = store.Writes;
                Assert.That(ExplorationMapView.Passage(s,gate), Is.EqualTo(ExplorationMapView.PassageState.LocalOpen));
                Assert.That(s.Interact(), Is.True);
                Assert.That(s.PendingArchivePrompt, Is.EqualTo(ArchivePrompt.Enter));
                Assert.That(s.DoorInteractionBlock(gate), Is.EqualTo(DoorAccessBlock.Confirmation));
                Assert.That(ExplorationMapView.Passage(s,gate), Is.EqualTo(ExplorationMapView.PassageState.TemporarilyBlocked));
                Assert.That(s.RouteOpen(gate), Is.True);
                Assert.That(s.Interact(), Is.False);
                s.ResolveArchivePrompt(false);
                Assert.That(store.Writes, Is.EqualTo(writes));
                Assert.That(s.DoorInteractionBlock(gate), Is.EqualTo(DoorAccessBlock.None));
                Assert.That(s.Interact(), Is.True);
                s.ResolveArchivePrompt(true);
                Assert.That(s.State.Temporary.Space, Is.EqualTo(gate.To));
                Assert.That(store.Writes, Is.EqualTo(writes + 1));
            }
            using var reopened = OpenCurrent(store);
            var visited = reopened.Connections.Single(edge => edge.Id == id);
            Assert.That(reopened.State.Schema, Is.EqualTo(2));
            Assert.That(reopened.State.Temporary.Space, Is.EqualTo(visited.To));
            Assert.That(ExplorationMapView.Passage(reopened,visited), Is.EqualTo(ExplorationMapView.PassageState.Permitted));
        }

        [Test]
        public void ActiveNeedleTemporarilyBlocksAnEntranceAndThePermitStaysVisible()
        {
            using var s = OpenCurrent(new Store(Seed("patio.entrada",true)));
            var gate = s.Connections.Single(edge => edge.Id == "patio.entrada");
            var locked = s.Connections.Single(edge => edge.Id == "patio.canal");
            s.Combat.Player.Position = gate.Door;
            s.Step(.01f, new FrameInput { Fire = true });
            Assert.That(s.Combat.ClocksReady, Is.False);
            Assert.That(s.DoorInteractionBlock(gate), Is.EqualTo(DoorAccessBlock.Action));
            Assert.That(s.RouteOpen(gate), Is.True);
            Assert.That(ExplorationMapView.Passage(s,gate), Is.EqualTo(ExplorationMapView.PassageState.TemporarilyBlocked));
            Assert.That(ExplorationMapView.Passage(s,locked), Is.EqualTo(ExplorationMapView.PassageState.Conditioned));
            Assert.That(R04Presentation.DoorContext(s), Does.Contain("Espera a terminar la acción"));
            Assert.That(s.Interact(), Is.False);
            for (int i = 0; i < 240 && !s.Combat.ClocksReady; i++) s.Step(.02f, default);
            Assert.That(s.DoorInteractionBlock(gate), Is.EqualTo(DoorAccessBlock.None));
            Assert.That(s.Interact(), Is.True);
            s.ResolveArchivePrompt(true);
            var back = s.Connections.Single(edge => edge.From == gate.To && edge.To == gate.From);
            Assert.That(ExplorationMapView.Passage(s,back), Is.EqualTo(ExplorationMapView.PassageState.CombatBlocked));
            Assert.That(s.Travel(back.To), Is.False);
            foreach (var enemy in s.Combat.Enemies) enemy.Health = 0;
            s.Step(.02f, default);
            Assert.That(s.Travel(back.To), Is.True);
            Assert.That(s.State.Temporary.Space, Is.EqualTo(gate.From));
        }

        [Test]
        public void MapPausePreservesTheReadingWithoutAllowingTravel()
        {
            using var s = OpenCurrent(new Store(Seed("patio.entrada",true)));
            var gate = s.Connections.Single(edge => edge.Id == "patio.entrada");
            s.Combat.Player.Position = gate.Door;
            s.SetPaused(true);
            Assert.That(ExplorationMapView.Passage(s,gate), Is.EqualTo(ExplorationMapView.PassageState.LocalOpen));
            Assert.That(s.Interact(), Is.False);
            s.SetPaused(false);
            s.Step(.01f, new FrameInput { Fire = true });
            s.SetPaused(true);
            Assert.That(s.DoorInteractionBlock(gate), Is.EqualTo(DoorAccessBlock.Action));
            Assert.That(ExplorationMapView.Passage(s,gate), Is.EqualTo(ExplorationMapView.PassageState.TemporarilyBlocked));
            Assert.That(s.Interact(), Is.False);
        }

        [Test]
        public void EscortTemporarilyBlocksTheReturnWithoutChangingItsPermission()
        {
            var seed = GameSession.StartRescue(RescueReviewStart.Dungeon);
            Find(seed, WorldGraph.RescueCrossing, WorldGraph.RescueCell);
            seed.ClearedSpaces = new[] { WorldGraph.RescueDungeon, WorldGraph.RescueCrossing };
            seed.Restorations = WorldGraph.Add(seed.Restorations, "trama.rescate.hallazgo");
            seed.Checkpoint = seed.Temporary.Space = WorldGraph.RescueCell;
            seed.Temporary.EncounterCleared = true;
            var physics = new TestPhysics();
            using var s = OpenCurrent(new Store(seed), physics);
            var gate = s.Connections.Single(edge => edge.Id == "rescate-ampliado.camara.cruce");
            s.Combat.Player.Position = gate.Door;
            physics.Walls.Add(new Influence(gate.Door - new V(1,0), V.right, 2, 2));
            Assert.That(s.RouteOpen(gate), Is.True);
            Assert.That(s.DaughterAccompanying, Is.True);
            Assert.That(s.DoorInteractionBlock(gate), Is.EqualTo(DoorAccessBlock.Escort));
            Assert.That(ExplorationMapView.Passage(s,gate), Is.EqualTo(ExplorationMapView.PassageState.TemporarilyBlocked));
            Assert.That(R04Presentation.DoorContext(s), Does.Contain("Espera a que llegue la niña"));
            Assert.That(s.Interact(), Is.False);
            physics.Walls.Clear();
            Assert.That(s.DoorInteractionBlock(gate), Is.EqualTo(DoorAccessBlock.None));
            Assert.That(s.Interact(), Is.True);
            Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.RescueCrossing));
        }

    }

    public sealed class DungeonAccessGamepadTests : ReviewTestScope
    {
        [UnityTest]
        public IEnumerator GamepadUsesWestToInteractSouthToConfirmAndEastToCancel()
        {
            const string expeditionPreview="NoSpark.Fundicion.Expedition.C01";
            bool previousPreview=SessionState.GetBool(expeditionPreview,false);
            string product=PlayerSettings.productName;
            string version=PlayerSettings.bundleVersion;
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"acceso-"+Guid.NewGuid().ToString("N"));
            using(var repo=new FixtureRepository(fixture))
                repo.Commit(DungeonAccessTests.Seed("patio.entrada",true),0);
            R01Host.FixtureOverride=fixture;
            SessionState.SetBool(expeditionPreview,true);
            PlayerSettings.productName=FoundryExpeditionReview.RenacerR08CProduct;
            PlayerSettings.bundleVersion=FoundryExpeditionReview.RenacerDungeonAccessVersion;
            try
            {
                EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                var prior=InputSystem.settings;
                var settings=Object.Instantiate(prior);
                settings.hideFlags=HideFlags.HideAndDontSave;
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings=settings;
                var pad=InputSystem.AddDevice<Gamepad>();
                GamepadState state=default;
                Action feed=()=>
                {
                    if(InputState.currentUpdateType==InputUpdateType.Dynamic)
                        InputSystem.QueueStateEvent(pad,state);
                };
                InputSystem.onBeforeUpdate+=feed;
                R01Host host=null;
                try
                {
                    double end=EditorApplication.timeSinceStartup+45;
                    while((!(host=Object.FindAnyObjectByType<R01Host>())||!host.Ready)&&EditorApplication.timeSinceStartup<end)
                        yield return null;
                    Assert.IsTrue(host&&host.Ready,host?host.Error:"Falta el host.");
                    host.Input.Map.devices=new InputDevice[]{pad};
                    var session=host.Session;
                    Assert.IsTrue(session.DungeonAccessEdition);
                    session.SetPaused(false);
                    for(int i=0;i<8;i++)yield return null;
                    Assert.That(host.Input.Released,Is.True,"El host espera el primer cuadro de mando neutro.");
                    var gate=session.Connections.Single(edge=>edge.Id=="patio.entrada");
                    session.Combat.Player.Position=gate.Door+WorldGraph.DoorInward(gate)*.29f;
                    var position=session.Combat.Player.Position;
                    long revision=session.State.Revision;

                    IEnumerator Hold(GamepadButton button)
                    {
                        state=new GamepadState().WithButton(button);
                        for(int i=0;i<9;i++)yield return null;
                        state=default;
                        for(int i=0;i<6;i++)yield return null;
                    }

                    yield return Hold(GamepadButton.West);
                    Assert.That(session.PendingArchivePrompt,Is.EqualTo(ArchivePrompt.Enter));
                    var needle=session.State.Equipment.Needle;
                    yield return Hold(GamepadButton.RightStick);
                    Assert.That(session.State.Equipment.Needle,Is.EqualTo(needle));
                    Assert.That(session.State.Revision,Is.EqualTo(revision));
                    yield return Hold(GamepadButton.East);
                    Assert.That(session.PendingArchivePrompt,Is.EqualTo(ArchivePrompt.None));
                    Assert.That(session.Combat.Player.Position,Is.EqualTo(position));
                    Assert.That(session.State.Revision,Is.EqualTo(revision));
                    yield return Hold(GamepadButton.West);
                    yield return Hold(GamepadButton.DpadUp);
                    yield return Hold(GamepadButton.South);
                    Assert.That(session.PendingArchivePrompt,Is.EqualTo(ArchivePrompt.None));
                    Assert.That(session.State.Temporary.Space,Is.EqualTo(gate.To));
                    Assert.That(session.State.Revision,Is.EqualTo(revision+1));
                }
                finally
                {
                    InputSystem.onBeforeUpdate-=feed;
                    if(host&&host.Input!=null)host.Input.Map.devices=null;
                    InputSystem.RemoveDevice(pad);
                    InputSystem.settings=prior;
                    Object.Destroy(settings);
                    if(host)host.ReleaseForReview();
                }
                yield return new ExitPlayMode();
            }
            finally
            {
                R01Host.FixtureOverride=null;
                SessionState.SetBool(expeditionPreview,previousPreview);
                PlayerSettings.productName=product;
                PlayerSettings.bundleVersion=version;
            }
        }
    }
}
