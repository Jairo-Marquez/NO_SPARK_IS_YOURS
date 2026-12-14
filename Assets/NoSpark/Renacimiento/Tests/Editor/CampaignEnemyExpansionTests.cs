using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class CampaignEnemyExpansionTests : ReviewTestScope
    {
        const string Atlas = "NoSpark.Fundicion.Expedition.C08Atlas";
        const float Step = .02f;
        static readonly V North = new V(0, 1);
        const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest] public IEnumerator PressureClearsAndTransitionsToOvens() =>
            Room(WorldGraph.FoundryPressure, PreparedEnemyComposition.Pincer, Pressure,
                new V(-1.6f, -.45f), new V(-3.8f, 1.6f));

        [UnityTest] public IEnumerator OvensClearsAndOpensTheEarnedRoute() =>
            Room(WorldGraph.FoundryOvens, PreparedEnemyComposition.LivingOven, Ovens,
                new V(1.1f, -.30f), new V(-4.3f, 1.25f), new V(4, 1));

        [UnityTest] public IEnumerator TurnsEscapesChargeWithPicketActiveAndPreservesRetreat() =>
            Room(WorldGraph.EchoTurns, PreparedEnemyComposition.CreatureFactory, Turns,
                new V(4.1f, 0), new V(2.9f, 2));

        [UnityTest] public IEnumerator WorkshopShowsCrossAndBlastAndEnablesTheReturnChoice() =>
            Room(WorldGraph.ReturnWorkshop, PreparedEnemyComposition.LastMechanism, Workshop,
                new V(-5.65f, 1.4f), new V(5.3f, 1.7f));

        [UnityTest]
        public IEnumerator ZPressureProjectsPinzaAndFanWithoutAttackLines() =>
            ObserveRenacerCombat(WorldGraph.FoundryPressure, reduced:false, rays:5);

        [UnityTest]
        public IEnumerator ZOvensProjectsPinzaAndRingWithoutAttackLinesInReducedMotion() =>
            ObserveRenacerCombat(WorldGraph.FoundryOvens, reduced:true, rays:11);

        static IEnumerator ObserveRenacerCombat(string room,bool reduced,int rays)
        {
            string originalProduct=PlayerSettings.productName;
            string originalVersion=PlayerSettings.bundleVersion;
            bool originalAtlas=SessionState.GetBool(Atlas,false);
            bool originalMotion=ReviewProfiles.ReducedMotion;
            float originalVolume=ReviewProfiles.Master;
            R01Host host=null;
            using (NewFixture(Seed(room))) { }
            try
            {
                PlayerSettings.productName=FoundryExpeditionReview.RenacerR08CProduct;
                PlayerSettings.bundleVersion=FoundryExpeditionReview.RenacerOrientationVersion;
                SessionState.SetBool(Atlas,true);
                R01Host.FixtureOverride=Path.Combine(FixtureRepository.AllowedRoot,"integracion");
                EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                double deadline=EditorApplication.timeSinceStartup+40;
                while (((host=Object.FindAnyObjectByType<R01Host>())==null || !host.Ready)
                    && EditorApplication.timeSinceStartup<deadline) yield return null;
                Assert.That(host && host.Ready,Is.True,host ? host.Error : room);
                host.enabled=false;
                host.ResumeFromUI();
                ReviewProfiles.Master=0;
                ReviewProfiles.ReducedMotion=reduced;
                var session=host.Session;
                var world=session.Combat;
                Assert.That(world.RenacerEncounter,Is.True);
                long revision=session.State.Revision;

                var root=host.GetComponentsInChildren<Transform>().First(t=>t.name=="Mundo audiovisual · proyección");
                var bodies=(System.Collections.Generic.Dictionary<string,SpriteRenderer>)
                    typeof(R04Presentation).GetField("enemies",InstancePrivate).GetValue(host.Presentation);
                var soot=world.Enemies.First(e=>e.Alive && e.Role==EnemyRole.SootRondador);
                var claws=root.Find(soot.Id).GetComponentsInChildren<Transform>().Where(t=>t.name=="Pinza").ToArray();
                Assert.That(claws.Length,Is.EqualTo(2));
                Assert.That(claws.All(t=>Quaternion.Angle(t.localRotation,Quaternion.identity)<.02f),Is.True);
                Capture(host,"gesto-reposo");

                bool pinza=false,restored=false,aiming=false,volley=false;
                session.Changed+=fact=>
                {
                    if(fact.Kind=="renacer.volley")
                    {
                        Assert.That(fact.Amount,Is.EqualTo(rays));
                        volley=true;
                    }
                };
                for (int i=0;i<560 && !session.Defeated && !(restored&&volley);i++)
                {
                    V move=pinza && restored && !aiming && i%120<65
                        ? (world.Player.Position.y>.9f ? new V(.35f,-1) : new V(.35f,1)).normalized : V.zero;
                    session.Step(Step,new FrameInput{Move=move});
                    // Advance the same presentation even when the test groups logical steps in one Editor frame.
                    host.Presentation.Tick(0);
                    if (!pinza && soot.AttackState==1)
                    {
                        Assert.That(claws.All(t=>Mathf.Abs(Quaternion.Angle(t.localRotation,Quaternion.identity)-32)<.02f),Is.True);
                        Assert.That(root.Find("Aviso · "+soot.Id),Is.Null);
                        Assert.That(soot.AttackRemaining,Is.EqualTo(.67f).Within(.021f));
                        Capture(host,"gesto-rondador");
                        pinza=true;
                    }
                    if (pinza && !restored && soot.AttackState==3)
                    {
                        Assert.That(claws.All(t=>Quaternion.Angle(t.localRotation,Quaternion.identity)<.02f),Is.True);
                        Capture(host,"gesto-recuperacion");
                        restored=true;
                    }
                    var cross=world.Enemies.FirstOrDefault(e=>e.Alive && e.Role==EnemyRole.CrossShuttle && e.AttackState==1);
                    if (!aiming && cross!=null)
                    {
                        Assert.That(bodies[cross.Id].sprite.name,Does.EndWith("/2"));
                        Assert.That(host.GetComponentsInChildren<SpriteRenderer>(true)
                            .Any(r=>r.name=="Aviso · "+cross.Id),Is.False);
                        Capture(host,"gesto-cruceta");
                        aiming=true;
                    }
                }
                Assert.That(pinza&&restored&&aiming&&volley,Is.True,room);
                Capture(host,"salva-cruceta");
                Assert.That(session.State.Revision,Is.EqualTo(revision));
            }
            finally
            {
                if (host) host.ReleaseForReview();
                R01Host.FixtureOverride=null;
                ReviewProfiles.ReducedMotion=originalMotion;
                ReviewProfiles.Master=originalVolume;
                PlayerSettings.productName=originalProduct;
                PlayerSettings.bundleVersion=originalVersion;
                SessionState.SetBool(Atlas,originalAtlas);
            }
            yield return new ExitPlayMode();
        }

        [TestCase(WorldGraph.FoundryPressure, EnemyRole.Porter, EnemyRole.Marker, EnemyRole.Shuttle)]
        [TestCase(WorldGraph.FoundryOvens, EnemyRole.SlagBellows, EnemyRole.Shuttle)]
        public void SecondExpeditionRetainsTheOriginalRevisit(string room, params EnemyRole[] roles)
        {
            var seed = Seed(room);
            seed.ExpeditionCount = 2;
            seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, WorldGraph.FoundryOvens);
            seed.Restorations = WorldGraph.Add(seed.Restorations, WorldGraph.Draft);
            seed.UnlockedRoutes = WorldGraph.Add(seed.UnlockedRoutes, WorldGraph.OvenRoute);
            using var repo = NewFixture(seed);
            using var s = new GameSession(new TestPhysics(), repo, expedition: true, tramaFoundry: true,
                downstream: true, archiveRun: true);
            var initial = s.Combat;
            Assert.That(initial.PreparedComposition, Is.Null);
            Assert.That(initial.Enemies.Select(e => e.Role), Is.EqualTo(roles));
            Assert.That(initial.Completed, Is.False);
            if (room == WorldGraph.FoundryPressure)
            {
                Assert.That(s.RepeatPressure, Is.True);
                Assert.That(initial.Enemies[1].Position, Is.EqualTo(new V(4.65f, 1)));
            }
            else
            {
                Assert.That(s.State.SecondOvensCleared, Is.False);
                Assert.That(initial.Enemies[1].Position, Is.EqualTo(new V(6.85f, .65f)));
            }
        }

        static FixtureRepository NewFixture(SaveData seed)
        {
            Assert.That(seed.Valid(), Is.True, seed.Temporary.Space);
            var repo = new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot, "integracion"));
            try { repo.Commit(seed, 0); return repo; }
            catch { repo.Dispose(); throw; }
        }

        static SaveData Seed(string room)
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama: true, airRestored: true);
            seed.ExpeditionCount = 1;
            Staged(seed, StableIds.Encounter, WorldGraph.FoundryStore);
            if (room != WorldGraph.FoundryPressure) Staged(seed, WorldGraph.FoundryPressure);
            if (WorldGraph.ArchiveRoom(room))
            {
                seed.Content = WorldGraph.ArchiveRunContent;
                Staged(seed, WorldGraph.FoundryOvens, WorldGraph.FoundryRegulation, WorldGraph.FoundryMain,
                    WorldGraph.Canal, WorldGraph.Beds, WorldGraph.Head);
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, WorldGraph.Delivery);
                foreach (var fact in new[] { WorldGraph.Draft, WorldGraph.Circuit, WorldGraph.Heat,
                    WorldGraph.TesaRepair, WorldGraph.CanalFlow, WorldGraph.Irrigation })
                    seed.Restorations = WorldGraph.Add(seed.Restorations, fact);
                foreach (var route in new[] { WorldGraph.OvenRoute, WorldGraph.MainRoute,
                    WorldGraph.InternalShortcut, WorldGraph.FoundryShortcut })
                    seed.UnlockedRoutes = WorldGraph.Add(seed.UnlockedRoutes, route);
                if (room == WorldGraph.ReturnWorkshop)
                {
                    Staged(seed, WorldGraph.EchoTurns, WorldGraph.EchoWorkshop, WorldGraph.EchoDepot,
                        WorldGraph.FirstDeliveryHall, WorldGraph.FirstDeliveryAntechamber,
                        WorldGraph.DistributionRoom, WorldGraph.DispatchDock);
                    seed.FirstDeliveryStarted = seed.FirstDeliveryClosed = true;
                    foreach (var fact in new[] { WorldGraph.ArchiveDone, WorldGraph.DistributionRestored, WorldGraph.DispatchDelivered })
                        seed.Restorations = WorldGraph.Add(seed.Restorations, fact);
                }
            }
            seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, room);
            seed.Temporary.Space = seed.Checkpoint = room;
            seed.Temporary.EncounterCleared = false;
            return seed;
        }

        static void Staged(SaveData seed, params string[] rooms)
        {
            foreach (string id in rooms)
            {
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces, id);
                if (WorldGraph.Find(id).Encounter) seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces, id);
            }
        }

        static IEnumerator Room(string room, PreparedEnemyComposition composition,
            Action<R01Host, IWorldPhysics> exercise, params V[] positions)
        {
            bool atlas = SessionState.GetBool(Atlas, false), reduced = ReviewProfiles.ReducedMotion;
            using (NewFixture(Seed(room))) { }
            R01Host host = null;
            try
            {
                SessionState.SetBool(Atlas, true);
                R01Host.FixtureOverride = Path.Combine(FixtureRepository.AllowedRoot, "integracion");
                EditorSceneManager.OpenScene(R01Host.ScenePath, OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                double end = EditorApplication.timeSinceStartup + 40;
                while (((host = Object.FindAnyObjectByType<R01Host>()) == null || !host.Ready) &&
                    EditorApplication.timeSinceStartup < end) yield return null;
                Assert.That(host && host.Ready, Is.True, host ? host.Error : "No se creó R01Host");
                host.enabled = false;
                host.ResumeFromUI();
                var s = host.Session;
                var combat = s.Combat;
                var physics = (IWorldPhysics)typeof(R01Host).GetField("physics", InstancePrivate).GetValue(host);
                Assert.That(s.ArchiveRun && s.FoundryExpedition, Is.True);
                Assert.That(combat.PreparedComposition, Is.EqualTo(composition));
                var living = combat.Enemies.Where(e => e.Alive).ToArray();
                Assert.That(living.Select(e => e.Position), Is.EqualTo(positions));
                Assert.That(combat.Needle.Kind, Is.EqualTo(NeedleKind.Thrown));
                Assert.That(!combat.TwinNeedle && !combat.PiercingNeedle && !combat.BounceNeedle, Is.True);
                foreach (var e in living)
                    Assert.That(physics.SolidEntry(e.Position, e.Position + V.right * .02f, e.Radius),
                        Is.Null, e.Id + " intersecta un sólido inicial");
                TestContext.WriteLine(room + " | " +
                    string.Join(" | ", living.Select(e => e.Id + " " + e.Position.x + "," + e.Position.y)));
                ReviewProfiles.ReducedMotion = false;
                Capture(host, "aparicion");
                exercise(host, physics);
                Assert.That(s.State.Schema, Is.EqualTo(2));
                Assert.That(WorldGraph.Has(s.State.ClearedSpaces, room), Is.True);
                Assert.That(s.State.Valid(), Is.True);
                TestContext.WriteLine(room + " | despeje confirmado | revisión " + s.State.Revision +
                    " | integridad " + s.Combat.Integrity.Value + " | destino " + s.State.Temporary.Space);
            }
            finally
            {
                if (host) host.ReleaseForReview();
                ReviewProfiles.ReducedMotion = reduced;
                R01Host.FixtureOverride = null;
                SessionState.SetBool(Atlas, atlas);
            }
            yield return new ExitPlayMode();
            ReopenEnvironmentAfterPlay();
            using var reopened = new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot, "integracion"));
            Assert.That(WorldGraph.Has(reopened.Load().ClearedSpaces, room), Is.True);
        }

        static void Pressure(R01Host host, IWorldPhysics physics)
        {
            var s = host.Session;
            Assert.That(s.Travel(WorldGraph.FoundryOvens), Is.False);
            Walk(s, new V(-5, 0), new V(-4, 1.7f));
            Fight(s, physics);
            ExitEast(s, WorldGraph.FoundryOvens);
            Assert.That(s.Combat.PreparedComposition, Is.EqualTo(PreparedEnemyComposition.LivingOven));
        }

        static void Ovens(R01Host host, IWorldPhysics physics)
        {
            var s = host.Session;
            var route = DoorTo(s, WorldGraph.FoundryRegulation);
            Assert.That(s.RouteOpen(route), Is.False);
            Walk(s, new V(-5, 0), new V(-3, 0), new V(-3, 2.65f));
            Fight(s, physics, () => Live(s.Combat, EnemyRole.SootRondador) == null);
            // Go around the west end of the upper cover before engaging the stationary Fuelle.
            // A straight shot from the north recess intersects this cover.
            V player = s.Combat.Player.Position;
            if (player.x > -.85f && player.y > 2.1f)
                Walk(s, new V(player.x, player.y > 3.5f ? 5.2f : 1.7f));
            Walk(s, new V(-3.2f, s.Combat.Player.Position.y), new V(-3.2f, 0), new V(-2.25f, .35f));
            Fight(s, physics);
            Assert.That(s.RouteOpen(route), Is.True);
            ExitEast(s, WorldGraph.FoundryRegulation);
        }

        static void Turns(R01Host host, IWorldPhysics physics)
        {
            var s = host.Session;
            var west = DoorTo(s, WorldGraph.Delivery);
            Assert.That(s.ArchiveRetreat(west), Is.True);
            Walk(s, WorldGraph.DoorArrival(west));
            Assert.That(s.Interact(), Is.True);
            Assert.That(s.PendingArchivePrompt, Is.EqualTo(ArchivePrompt.Leave));
            s.ResolveArchivePrompt(true);
            Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.Delivery));
            var entry = DoorTo(s, WorldGraph.EchoTurns);
            Assert.That(s.Interact(), Is.True);
            Assert.That(s.PendingArchivePrompt, Is.EqualTo(ArchivePrompt.Enter));
            s.ResolveArchivePrompt(true);
            Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.EchoTurns));
            typeof(R01Host).GetMethod("Rebuild", InstancePrivate).Invoke(host, new object[] { true });
            Assert.That(V.Distance(s.Combat.Player.Position, WorldGraph.DoorArrival(west)), Is.LessThan(.03f), entry.Id);

            Walk(s, new V(-6.7f, 0), new V(-4.1f, 0));
            var c = s.Combat;
            var keeper = c.Enemies.Single(CombatWorld.IsArchiveKeeper);
            var nest = c.Enemies.Single(e => e.Role == EnemyRole.NestBuilder);
            bool overlapped = false, evaded = false;
            float before = c.Integrity.Value;
            for (int i = 0; i < 375 && !evaded && !c.Defeated; i++)
            {
                var picket = Live(c, EnemyRole.Picket);
                if (picket != null && keeper.AttackState is 1 or 2 && !overlapped)
                {
                    Assert.That(V.Distance(picket.Position, nest.Position), Is.GreaterThan(picket.Radius + nest.Radius));
                    Capture(host, "guardavia-piquete");
                    overlapped = true;
                }
                bool charging = keeper.AttackState == 2;
                s.Step(Step, new FrameInput { Move = Escape(c, physics) });
                evaded = overlapped && charging && keeper.AttackState == 3;
            }
            Assert.That(evaded, Is.True, "No se completó una carga con Piquete activo al comenzar la evasión");
            Assert.That(c.Integrity.Value, Is.EqualTo(before));
            TestContext.WriteLine("Sala de turnos | carga y Piquete coinciden | pérdida de integridad al evadir: 0");
            Fight(s, physics);
            ExitEast(s, WorldGraph.EchoWorkshop);
        }

        static void Workshop(R01Host host, IWorldPhysics physics)
        {
            var s = host.Session;
            var east = DoorTo(s, WorldGraph.ReturnSluice);
            Assert.That(s.ReturnPickupAvailable || s.ReturnBenchAvailable || s.RouteOpen(east), Is.False);
            var cross = Live(s.Combat, EnemyRole.CrossShuttle);
            var nest = Live(s.Combat, EnemyRole.NestBuilder);
            Combatant picket = null;
            bool coincident = false;
            for (int i = 0; i < 700 && !coincident && !s.Defeated; i++)
            {
                s.Step(Step, new FrameInput { Move = Escape(s.Combat, physics) });
                picket = Live(s.Combat, EnemyRole.Picket);
                coincident = cross.AttackState == 1 && picket?.AttackState == 1;
            }
            Assert.That(coincident, Is.True, "Faltó un solapamiento natural de los avisos");
            Assert.That(V.Distance(nest.Position, picket.Position), Is.GreaterThan(nest.Radius + picket.Radius));
            string snapshot = FixtureRepository.Encode(s.State);
            long tick = s.Tick;
            foreach (bool reduced in new[] { false, true })
            {
                ReviewProfiles.ReducedMotion = reduced;
                Capture(host, reduced ? "cruceta-piquete-reducido" : "cruceta-piquete-normal");
                var sprites = host.GetComponentsInChildren<SpriteRenderer>(true);
                Assert.That(sprites.Any(r=>r.name=="Aviso · "+cross.Id ||
                    r.transform.parent.name=="Aviso · "+picket.Id),Is.False);
                var bodies=(System.Collections.Generic.Dictionary<string,SpriteRenderer>)
                    typeof(R04Presentation).GetField("enemies",InstancePrivate).GetValue(host.Presentation);
                Assert.That(bodies[cross.Id].sprite.name,Does.EndWith("/2"));
                var core=sprites.Single(r=>r.name=="Núcleo" && r.transform.parent.name==picket.Id);
                Assert.That(core.enabled,Is.True);
                Assert.That(core.transform.localScale.x,Is.GreaterThan(2*core.transform.localScale.y));
                Assert.That(s.Tick, Is.EqualTo(tick));
                Assert.That(FixtureRepository.Encode(s.State), Is.EqualTo(snapshot));
            }
            Fight(s, physics);
            Assert.That(s.ReturnPickupAvailable, Is.True);
            Assert.That(s.RouteOpen(east), Is.False);
            Walk(s, GameSession.ReturnPickup);
            Assert.That(s.Interact(), Is.True);
            Assert.That(s.ReturnPieceFound, Is.True);
            Walk(s, GameSession.ReturnBench);
            Assert.That(s.Interact(), Is.True);
            Assert.That(s.PendingArchivePrompt, Is.EqualTo(ArchivePrompt.ReturnPiece));
            s.ResolveArchivePrompt(accept: false, cancel: true);
            Assert.That(s.RouteOpen(east), Is.False);
            Assert.That(s.Interact(), Is.True);
            s.ResolveArchivePrompt(accept: true);
            Assert.That(s.ReturnGateInstalled && s.RouteOpen(east), Is.True);
            ExitEast(s, WorldGraph.ReturnSluice);
        }

        static Connection DoorTo(GameSession s, string destination) =>
            s.Connections.Single(e => e.From == s.State.Temporary.Space && e.To == destination);

        static void ExitEast(GameSession s, string destination)
        {
            var door = DoorTo(s, destination);
            Walk(s, new V(s.Combat.Player.Position.x, 0), new V(8.7f, 0), WorldGraph.DoorArrival(door));
            for (int i = 0; i < 75 && !s.Combat.ClocksReady; i++) s.Step(Step, default);
            Assert.That(s.Interact(), Is.True, door.Id);
            Assert.That(s.State.Temporary.Space, Is.EqualTo(destination));
        }

        static void Walk(GameSession s, params V[] points)
        {
            foreach (var target in points)
            {
                var c = s.Combat;
                for (int i = 0; i < 250 && !s.Defeated && V.Distance(c.Player.Position, target) > .13f; i++)
                    s.Step(Step, new FrameInput { Move = (target - c.Player.Position).normalized });
                Assert.That(V.Distance(c.Player.Position, target), Is.LessThan(.14f),
                    "Ruta a " + target.x + "," + target.y + " desde " + c.Player.Position.x + "," + c.Player.Position.y);
            }
        }

        static Combatant Live(CombatWorld c, EnemyRole role) => c.Enemies.Find(e => e.Alive && e.Role == role);

        static V Escape(CombatWorld c, IWorldPhysics physics)
        {
            var player = c.Player.Position;
            var picket = Live(c, EnemyRole.Picket);
            if (picket?.AttackState == 1 && V.Distance(player, picket.Position) < 1.65f &&
                physics.Visible(picket.Position, player))
                return Away(player - picket.Position);
            var keeper = Live(c, EnemyRole.RailKeeper);
            if (keeper?.AttackState is 1 or 2)
            {
                V side = V.Perpendicular(keeper.Aim);
                float offset = V.Dot(player - keeper.Position, side);
                if (N.Abs(offset) < 1.20f) return side * (offset <= 0 ? -1 : 1);
            }
            var bellows = Live(c, EnemyRole.SlagBellows);
            if (bellows?.AttackState is 1 or 2)
            {
                if (bellows.LiveFollowUp && V.Distance(player, bellows.AttackPoint) < 2.65f)
                    return Away(player - bellows.AttackPoint);
                var lane = c.SlagLane(bellows);
                if (!bellows.LiveFollowUp && lane.Contains(player, c.Player.Radius + .12f) &&
                    physics.Visible(lane.Origin, player))
                {
                    V side = V.Perpendicular(lane.Direction);
                    return side * (V.Dot(player - bellows.Position, side) < 0 ? -1 : 1);
                }
            }
            return V.zero;
        }

        static V Away(V direction) => direction.sqrMagnitude < .0001f ? North : direction.normalized;

        static void Fight(GameSession s, IWorldPhysics physics, Func<bool> reached = null)
        {
            var c = s.Combat;
            reached ??= () => c.Completed;
            for (int i = 0; i < 4000 && !reached() && !c.Defeated; i++)
            {
                var live = c.Enemies.Where(e => e.Alive);
                V p = c.Player.Position;
                var target = live.OrderBy(e => V.Distance(p, e.Position) +
                    (e.Role is EnemyRole.SlagBellows or EnemyRole.RailKeeper ? 1.5f : 0) +
                    (physics.Visible(p, e.Position) ? 0 : 6)).First();
                V delta = target.Position - p;
                V escape = Escape(c, physics);
                bool fire = delta.magnitude < 4.2f && physics.Visible(p, target.Position);
                V goal = target.Position - delta.normalized * 2.7f;
                if (target.Role == EnemyRole.RailKeeper)
                {
                    V side = V.Perpendicular(target.Aim);
                    float offset = V.Dot(p - target.Position, side);
                    goal = target.Position + side * (offset < 0 ? -1.75f : 1.75f);
                    fire &= target.AttackState == 3 && N.Abs(V.Dot(delta.normalized, target.Aim)) < .52f;
                }
                if (target.Role == EnemyRole.SlagBellows) fire &= target.AttackState == 3;
                if (target.Role == EnemyRole.Porter)
                    fire &= target.AttackState == 3 || V.Dot(-delta.normalized, target.Aim) < .18f;
                V move = escape;
                if (move.sqrMagnitude < .01f && !fire &&
                    (delta.magnitude > 4.0f || target.Role == EnemyRole.RailKeeper && target.AttackState == 3))
                    move = (goal - p).normalized;
                if (move.sqrMagnitude > .01f)
                {
                    V next = physics.Move(p, c.Player.Radius, move * .10f);
                    if (V.Distance(p, next) < .035f)
                        move = V.Perpendicular(move) * (p.y > 0 ? -1 : 1);
                }
                s.Step(Step, new FrameInput { Move = move, Aim = delta.normalized, Fire = fire });
            }
            Assert.That(reached() && !c.Defeated, Is.True,
                s.State.Temporary.Space + " | Miga " + c.Player.Position.x + "," + c.Player.Position.y + " " +
                c.Integrity.Value + " | " + string.Join(", ", c.Enemies.Where(e => e.Alive).Select(e => e.Id +
                    " " + e.Health + " en " + e.Position.x + "," + e.Position.y + " fase " + e.AttackState)));
            if (c.Completed) Assert.That(s.State.Temporary.EncounterCleared, Is.True, s.Error);
        }

        static void Capture(R01Host host, string detail)
        {
            typeof(R01Host).GetMethod("Paint", InstancePrivate).Invoke(host, null);
            host.Presentation.Tick(0);
            const int width = 1280, height = 720;
            var view = host.View;
            var target = RenderTexture.GetTemporary(width, height, 24);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            var previousTarget = view.targetTexture;
            float aspect = view.aspect;
            try
            {
                view.aspect = (float)width / height;
                view.targetTexture = target;
                view.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                var colors = texture.GetPixels32();
                Assert.That(colors.Where((_, i) => i % 997 == 0).Distinct().Count(), Is.GreaterThan(20), detail);
                string filename = EvidenceFile(host.Session.State.Temporary.Space + "-" + detail + ".png");
                File.WriteAllBytes(filename, texture.EncodeToPNG());
                TestContext.WriteLine("P04P05_CAPTURE " + filename);
            }
            finally
            {
                view.targetTexture = previousTarget;
                view.aspect = aspect;
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(texture);
            }
        }
    }
}
