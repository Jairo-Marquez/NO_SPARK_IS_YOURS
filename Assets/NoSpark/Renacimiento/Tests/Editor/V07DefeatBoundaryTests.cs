using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V07DefeatBoundaryTests:ReviewTestScope
    {
        [Test] public void LastProjectileDefeatAtCycleBoundaryCannotConfirmService(){
            var d=new SaveData{Content=WorldGraph.FoundryContent};d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air,WorldGraph.Draft};d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts,WorldGraph.OvenRoute};d.Temporary.Space=d.Checkpoint=WorldGraph.FoundryRegulation;d.DiscoveredSpaces=new[]{StableIds.Bank,WorldGraph.FoundryRegulation};d.ClearedSpaces=new[]{WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation};
            using(var r=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"v07-last-shot-"+Guid.NewGuid().ToString("N")))){r.Commit(d,0);using(var s=new GameSession(new TestPhysics(),r,foundryCampaign:true)){
                // Isolated arranged last-projectile fixture, never a route claim.
                Assert.IsTrue(s.Combat.Cart.Begin());s.Combat.Cart.Step(2.5f,(a,b)=>true);s.Combat.Player.Position=s.Combat.BellowsPosition+new V(-.5f,0);Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));s.Step(.26f,default);Assert.IsTrue(s.Combat.Request(CommandKind.Order));s.Combat.Bellows.Step(1.745f);
                s.Combat.Integrity.Restore(10);s.Combat.Spawn(s.Combat.Player.Position,V.right,1,1,10,Team.Enemy,false);s.Step(.02f,default);Assert.IsTrue(s.Defeated);
                Assert.IsFalse(WorldGraph.Has(s.State.Restorations,WorldGraph.Circuit),"Defeat cannot grant a service at the cycle boundary");Assert.IsFalse(WorldGraph.Has(r.Load().UnlockedRoutes,WorldGraph.MainRoute));
            }}
        }
    }
}
