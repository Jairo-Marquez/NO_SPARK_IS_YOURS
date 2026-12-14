using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerPowerOfferTests : ReviewTestScope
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
                downstream:true,archiveRun:true,surfaceRicochet:true,renacerCombat:true,randomPowerOffers:true);

        static void Open(GameSession session, V at)
        {
            session.Combat.Player.Position = at;
            Assert.IsTrue(session.Interact());
            Assert.IsNotNull(session.CurrentPowerOffer);
        }

        static ExpeditionPowerOffer Chosen(ExpeditionOfferSite site, ExpeditionPower power) =>
            new ExpeditionPowerOffer { Site = site, Options = new[] {power}, Selected = power };

        [Test]
        public void FirstExpeditionKeepsGuidedLocationsAndDeliberatePickup()
        {
            using var repo = new FixtureRepository(Folder());
            repo.Commit(Seed(WorldGraph.FoundryStore,1),0);
            using var s = Start(repo);
            Assert.IsFalse(s.RandomPowerOffers);
            Assert.IsTrue(s.GuidedTwinOfferAvailable);
            s.Combat.Player.Position = GameSession.TwinPosition;
            s.Step(.02f,default);
            Assert.IsFalse(s.Combat.TwinNeedle);
            Assert.IsTrue(s.Interact());
            Assert.IsTrue(s.Combat.TwinNeedle);
            Assert.IsTrue(s.Travel(WorldGraph.FoundryPressure));
            Assert.IsTrue(s.PressureBounceOfferAvailable);
            s.Combat.Player.Position = GameSession.BouncePosition;
            Assert.IsTrue(s.Interact());
            Assert.IsTrue(s.Combat.BounceNeedle);
            Assert.IsTrue(s.Travel(WorldGraph.FoundryOvens));
            s.Combat.Player.Position = GameSession.LastEmberPosition;
            Assert.IsTrue(s.LastEmberOfferInRange);
            Assert.AreEqual(100,s.Combat.Integrity.Value);
            Assert.IsTrue(s.Interact());
            Assert.AreEqual(20,s.Combat.Integrity.Value);
            Assert.IsNull(s.State.Temporary.PowerOffers);
        }

        [Test]
        public void GenerationAndSelectionCommitOnceAndSurviveRepositoryReopen()
        {
            string path = Folder();
            string snapshot = Path.Combine(path,"r04-synthetic.json");
            ExpeditionPower[] options;
            string pending, chosen;
            using (var repo = new FixtureRepository(path))
            {
                var seed = Seed(WorldGraph.FoundryEntry);
                seed.Temporary.ExpeditionNumber = 0;
                repo.Commit(seed,0);
                using var s = Start(repo);
                long initial = s.State.Revision;
                Assert.IsFalse(s.AcceptPowerOffer(ExpeditionPower.Twin));
                s.Combat.Player.Position = GameSession.SecondBouncePosition;
                repo.Fault = StorageFault.BeforeReplace;
                Assert.IsFalse(s.Interact());
                Assert.AreEqual(initial,s.State.Revision);
                Assert.IsNull(s.CurrentPowerOffer);
                repo.Fault = StorageFault.None;
                Open(s,GameSession.SecondBouncePosition);
                Assert.AreEqual(initial+1,s.State.Revision);
                options = s.CurrentPowerOffer.Options;
                Assert.AreEqual(3,options.Distinct().Count());
                Assert.AreEqual(ExpeditionPower.None,s.CurrentPowerOffer.Selected);
                long tick = s.Tick;
                s.Step(.2f,new FrameInput{Fire=true});
                Assert.AreEqual(tick,s.Tick);
                Assert.IsFalse(s.Interact());
                pending = File.ReadAllText(snapshot);
            }
            using (var repo = new FixtureRepository(path))
            using (var s = Start(repo,"different-key-after-reopen"))
            {
                Assert.AreEqual(pending,File.ReadAllText(snapshot));
                Open(s,GameSession.PiercingPosition);
                CollectionAssert.AreEqual(options,s.CurrentPowerOffer.Options);
                Assert.AreEqual(pending,File.ReadAllText(snapshot));
                s.ClosePowerOffer();
                Open(s,GameSession.SecondBouncePosition);
                var others = options.Skip(1).ToArray();
                repo.Fault = StorageFault.BeforeReplace;
                Assert.IsFalse(s.AcceptPowerOffer(options[0]));
                Assert.AreEqual(pending,File.ReadAllText(snapshot));
                Assert.IsFalse(s.PowerAcquired(options[0]));
                repo.Fault = StorageFault.None;
                Assert.IsTrue(s.AcceptPowerOffer(options[0]));
                Assert.IsFalse(s.AcceptPowerOffer(others[0]));
                Assert.IsFalse(s.PowerOfferAvailable);
                Assert.IsTrue(s.PowerAcquired(options[0]));
                Assert.IsFalse(s.PowerAcquired(others[0])||s.PowerAcquired(others[1]));
                chosen = File.ReadAllText(snapshot);
            }
            using (var repo = new FixtureRepository(path))
            using (var s = Start(repo))
            {
                Assert.AreEqual(chosen,File.ReadAllText(snapshot));
                Assert.AreEqual(2,s.State.Schema);
                var offer = s.State.Temporary.PowerOffers.Single();
                CollectionAssert.AreEqual(options,offer.Options);
                Assert.AreEqual(options[0],offer.Selected);
            }
        }

        [Test]
        public void VentilationBeforeEntryAndGalleryBacktrackBelongToOneExpedition()
        {
            using var repo = new FixtureRepository(Folder());
            var seed = Seed(WorldGraph.Regulator);
            seed.ExpeditionCount = 1;
            seed.Temporary.ExpeditionNumber = 0;
            repo.Commit(seed,0);
            using var s = Start(repo);
            Open(s,GameSession.SpoolPosition);
            Assert.AreEqual(2,s.State.Temporary.ExpeditionNumber);
            var options = s.CurrentPowerOffer.Options;
            s.ClosePowerOffer();
            Assert.IsTrue(s.Travel(StableIds.Beyond));
            Assert.IsTrue(s.Travel(WorldGraph.FoundryEntry));
            Assert.AreEqual(2,s.State.ExpeditionCount);
            Assert.IsTrue(s.Travel(StableIds.Beyond));
            Assert.IsTrue(s.Travel(WorldGraph.Regulator));
            Open(s,GameSession.SpoolPosition);
            CollectionAssert.AreEqual(options,s.CurrentPowerOffer.Options);
            s.ClosePowerOffer();
            Assert.IsTrue(s.Travel(StableIds.Beyond));
            Assert.IsTrue(s.Travel(WorldGraph.FoundryEntry));
            Assert.AreEqual(2,s.State.ExpeditionCount);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LoomDecisionAndShortPoolKeepConsumedTwinExcluded(bool install)
        {
            using var repo = new FixtureRepository(Folder());
            var seed = Seed(WorldGraph.FoundryRegulation,4);
            seed.Temporary.TwinNeedle = seed.Temporary.TwinNeedleUsed = true;
            seed.Temporary.PowerOffers = new[]
            {
                Chosen(ExpeditionOfferSite.Ventilation,ExpeditionPower.Twin),
                Chosen(ExpeditionOfferSite.Entry,ExpeditionPower.Bounce),
                Chosen(ExpeditionOfferSite.Store,ExpeditionPower.Piercing),
                Chosen(ExpeditionOfferSite.Pressure,ExpeditionPower.Spool)
            };
            seed.Temporary.BounceNeedle = seed.Temporary.PiercingNeedle = seed.Temporary.SplinterSpool = true;
            repo.Commit(seed,0);
            using var s = Start(repo);
            s.Combat.Player.Position = GameSession.LoomPosition;
            Assert.IsTrue(s.Interact());
            Assert.IsTrue(s.LoomChoicePending);
            s.ResolveLoomChoice(install);
            Assert.AreEqual(install,s.ExpeditionLoomRepaired);
            Assert.AreEqual(!install,s.Combat.TwinNeedle);
            Assert.IsTrue(s.PowerAcquired(ExpeditionPower.Twin));
            Open(s,GameSession.LastEmberPosition);
            CollectionAssert.AreEquivalent(new[] {ExpeditionPower.Ember,ExpeditionPower.Echo},s.CurrentPowerOffer.Options);
            Assert.IsTrue(s.AcceptPowerOffer(ExpeditionPower.Echo));
            Assert.IsTrue(s.Combat.EchoNeedle&&s.Combat.SplinterSpool);
            Assert.IsTrue(s.Travel(WorldGraph.FoundryMain));
            Assert.IsTrue(s.Travel(StableIds.Bank));
            Assert.IsNull(s.State.Temporary.PowerOffers);
            Assert.AreEqual(0,s.State.Temporary.ExpeditionNumber);
            Assert.IsFalse(s.Combat.EchoNeedle||s.Combat.SplinterSpool||s.Combat.TwinNeedle||s.Combat.BounceNeedle||s.Combat.PiercingNeedle);
            Assert.IsTrue(s.State.TesaSupportRestored&&s.State.AirRestored&&s.State.HeatRestored);
            Assert.AreEqual(install,s.ExpeditionLoomRepaired);
        }

        [TestCase(ExpeditionPower.Twin)]
        [TestCase(ExpeditionPower.Bounce)]
        [TestCase(ExpeditionPower.Piercing)]
        [TestCase(ExpeditionPower.Ember)]
        [TestCase(ExpeditionPower.Spool)]
        [TestCase(ExpeditionPower.Echo)]
        public void PowerSelectionUsesExistingLoadoutAndRetryClearsActiveEffects(ExpeditionPower power)
        {
            using var repo = new FixtureRepository(Folder());
            var seed = Seed(WorldGraph.FoundryEntry);
            seed.Temporary.PowerOffers = new[]
            {
                new ExpeditionPowerOffer { Site=ExpeditionOfferSite.Entry, Options=new[] {power} }
            };
            repo.Commit(seed,0);
            using var s = Start(repo);
            Open(s,GameSession.SecondBouncePosition);
            var combat = s.Combat;
            Assert.IsFalse(combat.TwinNeedle||combat.BounceNeedle||combat.PiercingNeedle||combat.CursedEmber||combat.SplinterSpool||combat.EchoNeedle);
            Assert.AreEqual(100,combat.Integrity.Value);
            Assert.IsTrue(s.AcceptPowerOffer(power));
            CollectionAssert.AreEqual(new[]{power==ExpeditionPower.Twin,power==ExpeditionPower.Bounce,
                power==ExpeditionPower.Piercing,power==ExpeditionPower.Ember,power==ExpeditionPower.Spool,power==ExpeditionPower.Echo},
                new[]{combat.TwinNeedle,combat.BounceNeedle,combat.PiercingNeedle,combat.CursedEmber,combat.SplinterSpool,combat.EchoNeedle});
            Assert.AreEqual(power==ExpeditionPower.Ember?20:100,combat.Integrity.Value);
            if (power == ExpeditionPower.Ember)
            {
                combat.DamagePlayer(1);
                Assert.IsTrue(s.Defeated);
            }
            else combat.Integrity.Restore(0);
            Assert.IsTrue(s.Retry());
            Assert.AreEqual(WorldGraph.FoundryEntry,s.State.Temporary.Space);
            Assert.AreEqual(100,s.Combat.Integrity.Value);
            Assert.IsFalse(s.Combat.TwinNeedle||s.Combat.BounceNeedle||s.Combat.PiercingNeedle||
                s.Combat.CursedEmber||s.Combat.SplinterSpool||s.Combat.EchoNeedle);
            Assert.IsTrue(s.PowerAcquired(power));
            Assert.AreEqual(power,s.State.Temporary.PowerOffers.Single().Selected);
            Assert.IsFalse(s.PowerOfferAvailable);
            Assert.IsTrue(s.State.TesaSupportRestored&&s.State.AirRestored);
        }

        [Test]
        public void GenerationFiltersAcquiredPowersAndKeepsPreviouslyShownOrder()
        {
            using var repo = new FixtureRepository(Folder());
            var seed = Seed(WorldGraph.FoundryEntry);
            seed.Temporary.PowerOffers = new[]
            {
                new ExpeditionPowerOffer { Site=ExpeditionOfferSite.Entry,
                    Options=new[] {ExpeditionPower.Twin,ExpeditionPower.Echo,ExpeditionPower.Ember} },
                Chosen(ExpeditionOfferSite.Ventilation,ExpeditionPower.Twin)
            };
            seed.Temporary.TwinNeedle = true;
            repo.Commit(seed,0);
            using var s = Start(repo);
            Open(s,GameSession.SecondBouncePosition);
            CollectionAssert.AreEqual(seed.Temporary.PowerOffers[0].Options,s.CurrentPowerOffer.Options);
            Assert.IsFalse(s.AcceptPowerOffer(ExpeditionPower.Twin));
            Assert.IsTrue(s.AcceptPowerOffer(ExpeditionPower.Echo));
            Assert.IsTrue(s.Travel(WorldGraph.FoundryStore));
            Open(s,GameSession.TwinPosition);
            Assert.AreEqual(3,s.CurrentPowerOffer.Options.Length);
            CollectionAssert.DoesNotContain(s.CurrentPowerOffer.Options,ExpeditionPower.Twin);
            CollectionAssert.DoesNotContain(s.CurrentPowerOffer.Options,ExpeditionPower.Echo);
        }
    }
}
