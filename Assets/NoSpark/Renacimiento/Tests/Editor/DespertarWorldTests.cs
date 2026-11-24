using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class DespertarWorldTests : ReviewTestScope
    {
        // Progress fixtures only. Combat and machine travel are tested independently by integrated sequences.
        static void Clear(GameSession s){foreach(var e in s.Combat.Enemies)s.Combat.DamageEnemy(e,1000);s.Step(.02f,default);}
        [Test] public void ObjectivesFollowConfirmedProgressAndCompletionResumesWithoutNewSchema()
        {
            string path=Path.Combine(FixtureRepository.AllowedRoot,"despertar-world");
            using(var s=new GameSession(new TestPhysics(),new FixtureRepository(path),despertar:true)){
                StringAssert.Contains("Prepara",s.Objective);Assert.AreEqual("Sin explorar",s.DiscoveryLabel(WorldGraph.Regulator));Assert.IsFalse(s.RouteCompleted);
                Assert.IsTrue(s.Travel(StableIds.Encounter));StringAssert.Contains("Amenazas",s.Objective);Clear(s);StringAssert.Contains("Restaura",s.Objective);Assert.IsTrue(s.RestoreService());
                StringAssert.Contains("galería",s.Objective);Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Regulator));Clear(s);StringAssert.Contains("Fuelle",s.Objective);
                s.Combat.Player.Position=s.Combat.BellowsPosition-new V(1,0);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));s.Step(1.8f,default);s.Step(.26f,default);
                Assert.IsTrue(s.State.AirRestored);StringAssert.Contains("aire vuelve",s.Objective);Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Passage));
                Assert.IsTrue(s.AvailableRouteRestored);Assert.IsFalse(s.RouteCompleted);StringAssert.Contains("Regresa al Patio",s.Objective);Assert.IsTrue(s.Travel(StableIds.Bank));Assert.IsTrue(s.RouteCompleted);StringAssert.Contains("completado",s.Objective);
                Assert.AreEqual(2,s.State.Schema);Assert.AreEqual(5,s.State.DiscoveredSpaces.Length);Assert.AreEqual(2,s.State.Restorations.Length);
            }
            using(var s=new GameSession(new TestPhysics(),new FixtureRepository(path),despertar:true)){Assert.IsTrue(s.RouteCompleted);StringAssert.Contains("completado",s.Objective);Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.IsTrue(s.Combat.Completed,"Resolved rooms remain clear");}
        }
        [Test] public void DiscoveryLabelsNeverRevealUndiscoveredNamesAndGraphRemainsAuthority()
        {
            using(var s=new GameSession(new TestPhysics(),new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"map")),despertar:true)){
                Assert.AreEqual(5,WorldGraph.Spaces.Length);Assert.AreEqual(12,WorldGraph.Connections.Length);Assert.IsTrue(WorldGraph.Validate());
                foreach(var n in WorldGraph.Spaces)Assert.AreEqual(n.Id==StableIds.Bank?n.Label:"Sin explorar",s.DiscoveryLabel(n.Id));
                Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.AreEqual(WorldGraph.Label(StableIds.Encounter),s.DiscoveryLabel(StableIds.Encounter));Assert.AreEqual("Sin explorar",s.DiscoveryLabel(WorldGraph.Regulator));
                Assert.IsFalse(s.RouteOpen(WorldGraph.Edge(StableIds.Encounter,StableIds.Beyond)));
            }
        }
    }
}
