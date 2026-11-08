using System;
using System.IO;
using System.Linq;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NoSpark.World;
using NoSpark.H14Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.H18Gameplay.Tests
{
    public sealed class GardenRulesTests
    {
        [TestCase(0,false)] [TestCase(1,false)] [TestCase(3,false)] [TestCase(5,false)]
        [TestCase(7,false)] [TestCase(8,false)] [TestCase(9,false)] [TestCase(11,false)]
        [TestCase(13,false)] [TestCase(15,true)]
        public void HeartGateRequiresFourIndependentPersistedServices(int mask,bool ready)
        {
            var save=GardenTestData.Profile(mask);
            string encoded=OperationSaveStore.Encode(save);
            var reloaded=OperationSaveStore.Decode(encoded);
            Assert.AreEqual(ready,reloaded.profile.HeartReady);
            Assert.AreEqual(ready?SectorState.Available:SectorState.Blocked,WorldFacts.Sector(reloaded.profile,4,true,true));
            Assert.AreEqual((mask&8)!=0?SectorState.Restored:SectorState.PendingRestoration,WorldFacts.Sector(reloaded.profile,0,true,true));
            Assert.AreEqual(encoded,OperationSaveStore.Encode(reloaded));
        }
        [TestCase(0)] [TestCase(3)] [TestCase(7)] [TestCase(8)] [TestCase(11)] [TestCase(15)]
        public void ViveroAttemptKeepsCheckpointRouteAndEconomyAcrossReload(int room)
        {
            var save=GardenTestData.Checkpoint(room);
            string before=OperationSaveStore.Encode(save);
            StringAssert.Contains("\"schema\":6",before);
            var reloaded=OperationSaveStore.Decode(before);
            Assert.AreEqual(save.run.id,reloaded.run.id);
            Assert.AreEqual(save.run.session.room,reloaded.run.session.room);
            CollectionAssert.AreEqual(save.run.economy.routes,reloaded.run.economy.routes);
            CollectionAssert.AreEqual(save.run.economy.paid,reloaded.run.economy.paid);
            Assert.AreEqual(save.run.economy.money,reloaded.run.economy.money);
            Assert.IsFalse(reloaded.profile.viveroRestored);
            Assert.AreEqual(before,OperationSaveStore.Encode(reloaded));
        }
        [TestCase(0)] [TestCase(7)] [TestCase(8)] [TestCase(14)]
        public void DepotCannotBePersistedBeforeLastGuardian(int room)
        {
            var save=GardenTestData.Checkpoint(room);save.run.vivero=new ViveroProgress{depotReleased=true};
            Assert.IsFalse(save.Validate());Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
        }
        [Test] public void DepotAndPermanentRestorationAreSeparate()
        {
            var save=GardenTestData.Checkpoint(15);save.run.vivero=new ViveroProgress{depotReleased=true};
            Assert.IsTrue(save.Validate());
            var reloaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.IsTrue(reloaded.run.vivero.depotReleased);Assert.IsFalse(reloaded.profile.viveroRestored);
            StringAssert.Contains("retorno pendiente",CampaignGuide.Checkpoint(reloaded.run));
            save.run.economy.offerPending=true;Assert.IsFalse(save.Validate());
        }
        [TestCase(false)] [TestCase(true)]
        public void NewPiecesAreAcceptedOnlyWithTheViveroMilestone(bool restored)
        {
            var save=GardenTestData.Checkpoint(8);save.profile.viveroRestored=restored;
            save.run.economy.viveroUnlocked=true;
            save.run.economy.equipped[0].value=4;save.run.economy.equipped[1].value=6;save.run.economy.equipped[2].value=5;
            save.run.session.channels[0].trigger=4;save.run.session.channels[0].shape=6;save.run.session.channels[0].effect=5;
            Assert.AreEqual(restored,save.Validate());
            if(restored)Assert.IsTrue(OperationSaveStore.Decode(OperationSaveStore.Encode(save)).profile.viveroRestored);
        }
        [Test] public void OldSaveVersionRemainsOldUntilH18DataExists()
        {
            var save=GardenTestData.Profile(0);
            StringAssert.Contains("\"schema\":2",OperationSaveStore.Encode(save));
            save.profile.foundryRestored=true;save.profile.archiveRestored=true;
            StringAssert.Contains("\"schema\":5",OperationSaveStore.Encode(save));
            save.profile.viveroRestored=true;
            StringAssert.Contains("\"schema\":6",OperationSaveStore.Encode(save));
        }
        [Test] public void RouteChoiceAndGuardianPaymentRemainIdempotent()
        {
            var state=new BetaState{ExtendedCatalog=true};state.ResolveOffer(false);
            Assert.IsTrue(state.ChooseRoute(0,0));Assert.IsFalse(state.ChooseRoute(0,1));
            Assert.IsTrue(state.PayAndOffer(0));int money=state.Money;
            Assert.IsFalse(state.PayAndOffer(0));Assert.AreEqual(money,state.Money);
            state.ResolveOffer(false);
            for(int room=1;room<8;room++){Assert.IsTrue(state.PayAndOffer(room));state.ResolveOffer(false);}
            int earned=state.Earned;Assert.IsFalse(state.PayAndOffer(7));Assert.AreEqual(earned,state.Earned);
            state.BeginNextDistrict();Assert.AreEqual(-1,state.Route(0));Assert.AreEqual(earned,state.Earned);
        }
        [Test] public void ViveroOffersDoNotReplaceTheOlderPoolPermanently()
        {
            var locked=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true};locked.ResolveOffer(false);locked.PayAndOffer(0);
            Assert.IsFalse(locked.PieceOffer().Any(p=>p.Role==PieceRole.Shape && p.Value==6));
            var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true,ViveroUnlocked=true};state.ResolveOffer(false);state.PayAndOffer(0);
            CollectionAssert.AreEqual(new[]{4,6,5},state.PieceOffer().Select(p=>p.Value));
            state.ResolveOffer(false);state.PayAndOffer(1);
            Assert.AreEqual((int)ShapeKind.Lanza,state.PieceOffer()[0].Value);
        }
        [Test] public void CostsCooldownAndIdsMatchTheApprovedNumbers()
        {
            Assert.AreEqual(0,(int)TriggerKind.Manual);Assert.AreEqual(5,(int)ShapeKind.Retorno);Assert.AreEqual(4,(int)EffectKind.Brasa);
            var c=new ChannelState(TriggerKind.Cercania,ShapeKind.Satelites,EffectKind.Impulso);
            Assert.AreEqual(28,c.Cost);Assert.AreEqual(3,c.Cooldown);
            Assert.AreEqual(2.5f,AbilityCatalog.TriggerCooldown(TriggerKind.Cercania));
            Assert.IsTrue(c.TrySpend());Assert.AreEqual(22,c.Charge);
            Assert.IsFalse(c.TrySpend());Assert.AreEqual(22,c.Charge);
            var donation=new DonationState();var channels=new[]{c,new ChannelState(TriggerKind.Manual,ShapeKind.Dardo,EffectKind.Chispa)};
            Assert.IsTrue(donation.TryConfirm(EffectKind.Impulso,LayoutKind.Borde,channels,false,out _));
            Assert.AreEqual(24,c.Cost);Assert.IsTrue(c.Sealed);
        }
        [Test] public void PostureRequiresSixAndProtectsAgainstImmediateRepeat()
        {
            var p=new PostureClock();for(int i=0;i<5;i++)Assert.IsFalse(p.Add(1));
            Assert.IsTrue(p.Add(1));Assert.AreEqual(.7f,p.Stun);Assert.AreEqual(5,p.Protected);
            Assert.IsFalse(p.Add(6));Assert.IsTrue(p.Tick(.7f));Assert.AreEqual(0,p.Stun);
            p.Tick(4.3f);Assert.IsTrue(p.Add(6));
        }
        [TestCase(false)] [TestCase(true)]
        public void All48OptionalSpritesHaveCachedFailureFallback(bool fail)
        {
            int calls=0;var art=new GardenArt(path=>{calls++;if(fail)throw new UnityException("missing");return null;});
            Assert.AreEqual(48,GardenArt.Ids.Length);
            foreach(var id in GardenArt.Ids){Assert.IsNull(art.Get(id));Assert.IsNull(art.Get(id));}
            Assert.AreEqual(48,calls);Assert.IsNull(art.Get("../unknown"));Assert.AreEqual(48,calls);
        }
        [Test] public void SnapshotAndMilestoneReadsNeverWrite()
        {
            using(var t=new GardenTestData.Temp())
            {
                t.Store.Write(GardenTestData.Checkpoint(15));byte[] before=File.ReadAllBytes(t.Path);
                var save=t.Store.Read(out _);
                for(int i=0;i<5;i++){CampaignGuide.Checkpoint(save.run);CampaignGuide.Next(save.profile,true,true,true);CampaignGuide.Restored(save.profile,CampaignOperation.Vivero);}
                CollectionAssert.AreEqual(before,File.ReadAllBytes(t.Path));Assert.IsFalse(save.profile.viveroRestored);
            }
        }
    }
    public static class GardenTestData
    {
        public static OperationSave Profile(int mask)=>new OperationSave{profile=new CampaignProfile{
            foundryRestored=(mask&1)!=0,reservoirRestored=(mask&2)!=0,archiveRestored=(mask&4)!=0,viveroRestored=(mask&8)!=0,
            worldSeen=new[]{"world.intro.skip"}}};
        public static OperationSave Checkpoint(int room)
        {
            var state=new BetaState{ExtendedCatalog=true};state.ResolveOffer(false);
            bool clear=room!=0 && room!=8;
            int paid=clear?room%8+1:0;
            for(int i=0;i<paid;i++){state.PayAndOffer(i);state.ResolveOffer(false);}
            for(int i=0;i<Math.Min(7,paid+1);i++)state.ChooseRoute(i,0);
            if(room==8){state=new BetaState{ExtendedCatalog=true};state.ResolveOffer(false);state.ChooseRoute(0,0);}
            var save=Profile(0);
            save.run=new RunSave{id="h18-vivero-"+room,operation=CampaignOperation.Vivero,economy=state.Capture(),
                session=new SessionCheckpoint{room=room,phase=(int)(clear?TrialPhase.Cleared:TrialPhase.Entry),maximum=100,integrity=100,
                    channels=new[]{new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},
                        new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}};
            return save;
        }
        public sealed class Temp:IDisposable
        {
            readonly string root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"nospark-h18-"+Guid.NewGuid().ToString("N"));
            public string Path=>System.IO.Path.Combine(root,"campaign.json");
            public OperationSaveStore Store=>new OperationSaveStore(Path);
            public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
        }
    }
}
