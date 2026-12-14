using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class HistoriaTests : ReviewTestScope
    {
        static SaveData Seed(string room, int number = 3)
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(airRestored:true);
            seed.ExpeditionCount = number;
            seed.Temporary.ExpeditionNumber = number;
            seed.Temporary.Space = seed.Checkpoint = room;
            seed.Temporary.EncounterCleared = true;
            foreach (var id in new[] {StableIds.Encounter,WorldGraph.Regulator,WorldGraph.FoundryStore,
                WorldGraph.FoundryPressure,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain})
            {
                seed.DiscoveredSpaces = WorldGraph.Add(seed.DiscoveredSpaces,id);
                seed.ClearedSpaces = WorldGraph.Add(seed.ClearedSpaces,id);
            }
            foreach (var id in new[] {WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.ExpeditionCeramic})
                seed.Restorations = WorldGraph.Add(seed.Restorations,id);
            if (number > 1) seed.Restorations = WorldGraph.Add(seed.Restorations,WorldGraph.TesaRepair);
            foreach (var id in new[] {WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut})
                seed.UnlockedRoutes = WorldGraph.Add(seed.UnlockedRoutes,id);
            return seed;
        }

        static string Folder() => Path.Combine(FixtureRepository.AllowedRoot,"r02-"+Guid.NewGuid().ToString("N"));

        static GameSession Start(FixtureRepository repo, string key = "renacer-r02") =>
            new GameSession(new TestPhysics(),repo,expedition:true,expeditionKey:key,tramaFoundry:true,
                downstream:true,archiveRun:true,surfaceRicochet:true,renacerCombat:true,randomPowerOffers:true,dungeonAccessEdition:true,tramaOrientationEdition:true);


        [Test]
        public void OfferReopenAndFailedWrite()
        {
            var path=Folder();
            int[] trio;
            using(var repo=new FixtureRepository(path))
            {
                var seed=Seed(WorldGraph.FoundryEntry);
                seed.Temporary.Integrity=60;
                repo.Commit(seed,0);
                using var s=Start(repo);
                s.Combat.Player.Position=GameSession.SecondBouncePosition;
                Assert.True(s.Interact());
                trio=s.CurrentRelicOffer.Trio;
                Assert.Contains(35,trio);
                s.ClosePowerOffer();
                Assert.True(s.Interact());
                CollectionAssert.AreEqual(trio,s.CurrentRelicOffer.Trio);
                Assert.True(s.SwitchOffer());
                var before=s.State.Revision;
                repo.Fault=StorageFault.BeforeReplace;
                Assert.False(s.AcceptRelic(35));
                Assert.AreEqual(60,s.Combat.Integrity.Value);
                Assert.AreEqual(before,s.State.Revision);
                repo.Fault=StorageFault.None;
                Assert.True(s.AcceptRelic(35));
                Assert.False(s.AcceptRelic(35));
                Assert.AreEqual(65,s.Combat.Integrity.Value);
                Assert.AreEqual(before+1,s.State.Revision);
                Assert.True(s.PowerOfferAvailable);
            }
            using(var repo=new FixtureRepository(path))
            {
                using var s=Start(repo);
                var offer=s.State.Temporary.Relics.Find(ExpeditionOfferSite.Entry);
                CollectionAssert.AreEqual(trio,offer.Trio);
                Assert.AreEqual(35,offer.Choice);
                Assert.AreEqual(65,s.Combat.Integrity.Value);
                s.Combat.Player.Position=GameSession.SecondBouncePosition;
                Assert.True(s.Interact());
                Assert.False(s.SwitchOffer());
                Assert.True(s.AcceptPowerOffer(s.CurrentPowerOffer.Options.First()));
                Assert.False(s.PowerOfferAvailable);
            }
        }

        [Test]
        public void ThirteenSitesAndThirtySevenItems()
        {
            var all=new System.Collections.Generic.HashSet<int>();
            var r=new StoryRelics();
            for(int i=1;i<=13;i++)
            {
                var t=r.Options((ExpeditionOfferSite)i);
                Assert.AreEqual(3,t.Distinct().Count());
                foreach(int id in t){all.Add(id);Assert.IsNotEmpty(StoryRelics.Description(id));}
            }
            Assert.AreEqual(37,all.Count);
            r.Offers=new[]{new StoryOffer{Site=ExpeditionOfferSite.Entry,Trio=r.Options(ExpeditionOfferSite.Entry),Choice=35}};
            Assert.False(r.Options(ExpeditionOfferSite.CisternArch).Contains(35));
        }

        [Test]
        public void PreparedEncounters()
        {
            var r=new StoryRelics();
            var ids=Enumerable.Range(1,13).SelectMany(i=>r.Options((ExpeditionOfferSite)i)).Distinct().ToArray();
            foreach(int id in new[]{-1}.Concat(ids).Concat(new[]{-2}))
            {
                using var repo=new FixtureRepository(Folder());
                var seed=Seed(WorldGraph.FoundryEntry);
                seed.Temporary.Integrity=70;
                if(id!=-1)
                {
                    var loadout=new StoryRelics();
                    foreach(var site in Enumerable.Range(1,13).Select(i=>(ExpeditionOfferSite)i))
                    {
                        var trio=loadout.Options(site);
                        if(id!=-2&&!trio.Contains(id))continue;
                        loadout.Offers=loadout.Offers.Append(new StoryOffer{Site=site,Trio=trio,Choice=id==-2?trio[0]:id}).ToArray();
                        if(id!=-2)break;
                    }
                    seed.Temporary.Relics=loadout;
                }
                repo.Commit(seed,0);
                using var session=Start(repo);
                var c=session.Combat;
                c.Enemies.Clear();
                c.Player.Position=V.zero;
                c.Enemies.Add(new Combatant("a",new V(3,0)){Health=180});
                c.Enemies.Add(new Combatant("b",new V(3,.9f)){Health=70});
                float damage=0;
                for(int k=0;k<1250&&!c.Defeated&&!c.Completed;k++)
                {
                    var target=c.Enemies.First(e=>e.Alive);
                    float before=c.Integrity.Value;
                    c.Step(.02f,new FrameInput{Fire=true,Aim=(target.Position-c.Player.Position).normalized},false);
                    damage+=Math.Max(0,before-c.Integrity.Value);
                }
                Assert.That(c.Integrity.Value,Is.InRange(0f,100f));
                TestContext.Out.WriteLine(FormattableString.Invariant($"HISTORIA|{id}|{c.Elapsed}|{c.Integrity.Value}|{damage}|{c.Completed}|{c.Defeated}"));
            }
        }
    }
}
