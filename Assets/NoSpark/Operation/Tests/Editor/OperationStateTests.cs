using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Core;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using UnityEngine;
namespace NoSpark.Operation.Tests
{
    public sealed class OperationStateTests
    {
        static BetaState ResolvedDistrict()
        {
            var s=new BetaState{ExtendedCatalog=true};s.ResolveOffer(false);
            for(int room=0;room<8;room++)
            {if(room<7)Assert.That(s.ChooseRoute(room,room%2));Assert.That(s.PayAndOffer(room));Assert.That(s.ResolveOffer(false));}
            return s;
        }
        [Test] public void TwoDistrictsKeepBuildMoneyAndHaveTwoSafeWorkshops()
        {
            var p=new JourneyProgress(16,3,new[]{11},new[]{8});Assert.That(p.TryConfirm());
            int workshops=0,entries=1;
            for(int i=0;i<16;i++)
            {
                Assert.That(p.RoomIndex,Is.EqualTo(i));Assert.That(p.TryResolve());Assert.That(p.TryResolve(),Is.False);Assert.That(p.TryAdvance());
                if(p.Phase==TrialPhase.Workshop){workshops++;Assert.That(p.TryConfirm());}
                if(p.Phase==TrialPhase.Entry){entries++;Assert.That(p.TryConfirm());}
            }
            Assert.That(workshops,Is.EqualTo(2));Assert.That(entries,Is.EqualTo(2));Assert.That(p.ResolvedCount,Is.EqualTo(16));Assert.That(p.Phase,Is.EqualTo(TrialPhase.Finished));
            var s=ResolvedDistrict();int coins=s.Money;var piece=s.Equipped[2];s.BeginNextDistrict();
            Assert.That(s.Money,Is.EqualTo(coins));Assert.That(s.Equipped[2].Value,Is.EqualTo(piece.Value));Assert.That(s.Route(0),Is.EqualTo(-1));Assert.That(s.OfferPending,Is.False);Assert.That(s.PayAndOffer(0));Assert.That(s.Earned,Is.EqualTo(110));
        }
        [Test] public void UnresolvedGuardianCannotTransitionEconomy(){var s=new BetaState();Assert.Throws<InvalidOperationException>(()=>s.BeginNextDistrict());}
        [TestCase(0)] [TestCase(3)] [TestCase(8)] [TestCase(11)] [TestCase(15)]
        public void SafeProgressRestoreDoesNotRespawnResolvedRooms(int room)
        {
            var p=new JourneyProgress(16,3,new[]{11},new[]{8});var phase=room==0 || room==8?TrialPhase.Entry:room==3 || room==11?TrialPhase.Workshop:TrialPhase.Cleared;
            Assert.That(p.Restore(room,phase));for(int i=0;i<room;i++)Assert.That(p.IsResolved(i));
            if(phase==TrialPhase.Cleared)Assert.That(p.TryResolve(),Is.False);
        }
        [TestCase(TrialPhase.Combat)] [TestCase(TrialPhase.Defeated)] [TestCase(TrialPhase.Finished)]
        public void UnsafeCheckpointRejected(TrialPhase phase){var p=new JourneyProgress(16,3,new[]{11},new[]{8});Assert.That(p.Restore(1,phase),Is.False);}
        [Test] public void EconomySnapshotPreservesPaidRouteOfferAndPreventsDuplicatePayment()
        {
            var s=new BetaState{ExtendedCatalog=true};s.ResolveOffer(false);s.ChooseRoute(0,1);s.PayAndOffer(0);
            string json=JsonUtility.ToJson(s.Capture());Assert.That(BetaState.TryRestore(JsonUtility.FromJson<BetaSnapshot>(json),out var restored));
            Assert.That(restored.Route(0),Is.EqualTo(1));Assert.That(restored.ChooseRoute(0,0),Is.False);Assert.That(restored.PayAndOffer(0),Is.False);
            Assert.That(restored.OfferPending);Assert.That(restored.PieceOffer()[0].Value,Is.EqualTo(s.PieceOffer()[0].Value));Assert.That(restored.Money,Is.EqualTo(10));
        }
        [Test] public void CorruptInventoryRejectedWithoutMutatingOriginal()
        {var s=new BetaState();var d=s.Capture();d.equipped[0].role=2;Assert.That(BetaState.TryRestore(d,out _),Is.False);Assert.That(s.Equipped[0].Role,Is.EqualTo(PieceRole.Trigger));}
        [Test] public void FuseIsConsumedExactlyOnce()
        {var s=new BetaState();s.Relics[1]=SupportRelic.Fuse;Assert.That(s.ConsumeFuse());Assert.That(s.ConsumeFuse(),Is.False);Assert.That(s.Has(SupportRelic.Fuse),Is.False);s.Relics[0]=SupportRelic.Fuse;Assert.That(s.ConsumeFuse(),Is.False);Assert.That(BetaState.TryRestore(s.Capture(),out var restored));Assert.That(restored.FuseUsed);Assert.That(restored.ConsumeFuse(),Is.False);}
        [Test] public void TrialChamberReturnsIntactPurchaseAndCannotReturnAgain()
        {
            var s=ResolvedDistrict();s.BeginNextDistrict();
            for(int i=0;i<4;i++){s.ChooseRoute(i,0);s.PayAndOffer(i);s.ResolveOffer(false);}s.EnterWorkshop();s.Relics[0]=SupportRelic.TrialChamber;
            int before=s.Money;s.BeginPurchase();bool bought=s.BuyPiece(0);s.EndPurchase(bought);Assert.That(bought);
            Assert.That(s.TryRefund(out var previous));Assert.That(previous.Money,Is.EqualTo(before));Assert.That(previous.Sold[0],Is.False);Assert.That(previous.Reserve.Count,Is.EqualTo(0));Assert.That(previous.TryRefund(out _),Is.False);
        }
        [Test] public void TrialChamberCannotUndoConsumedPiece()
        {
            var s=ResolvedDistrict();s.BeginNextDistrict();for(int i=0;i<4;i++){s.ChooseRoute(i,0);s.PayAndOffer(i);s.ResolveOffer(false);}s.EnterWorkshop();s.Relics[0]=SupportRelic.TrialChamber;
            s.BeginPurchase();bool bought=s.BuyPiece(0);s.EndPurchase(bought);Assert.That(bought);s.RecycleReserve(0);Assert.That(s.TryRefund(out _),Is.False);
        }
        [Test] public void WorkshopAndHealResetAtDistrictBoundaryButMoneyDoesNot()
        {
            var s=new BetaState();s.ResolveOffer(false);for(int i=0;i<4;i++){s.ChooseRoute(i,0);s.PayAndOffer(i);s.ResolveOffer(false);}s.EnterWorkshop();Assert.That(s.BuyHeal());Assert.That(s.Renew());Assert.That(s.HealUsed);s.LeaveWorkshop();
            for(int i=4;i<8;i++){if(i<7)s.ChooseRoute(i,0);s.PayAndOffer(i);s.ResolveOffer(false);}int balance=s.Money;s.BeginNextDistrict();Assert.That(s.HealUsed,Is.False);Assert.That(s.Renewal,Is.Zero);Assert.That(s.Money,Is.EqualTo(balance));
        }
        [Test] public void HorizontalUnlocksSurviveLossOfRun()
        {var save=new OperationSave();Assert.That(save.profile.Select(1),Is.False);save.profile.firstRescue=true;Assert.That(save.profile.Select(1));Assert.That(save.profile.Maximum,Is.EqualTo(80));save.run=null;Assert.That(save.profile.firstRescue);save.profile.foundryRestored=true;Assert.That(save.profile.Select(2));Assert.That(save.profile.Maximum,Is.EqualTo(120));Assert.That(save.profile.Regen,Is.EqualTo(6));Assert.That(save.profile.CanUse(3),Is.False);}
        [Test] public void FoundryPiecesRequirePermanentRestoration()
        {var s=new BetaState{ExtendedCatalog=true};s.ResolveOffer(false);s.PayAndOffer(0);Assert.That(s.PieceOffer()[0].Value,Is.EqualTo((int)ShapeKind.Abanico));s.FoundryUnlocked=true;Assert.That(s.PieceOffer()[0].Value,Is.EqualTo((int)ShapeKind.Lanza));Assert.That(s.PieceOffer()[1].Value,Is.EqualTo((int)TriggerKind.Ritmo));Assert.That(s.PieceOffer()[2].Value,Is.EqualTo((int)EffectKind.Brasa));}
        [Test] public void SafeStoreRoundTripRecoveryAndVersionGuard()
        {
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-tests-"+Guid.NewGuid().ToString("N"));string path=Path.Combine(dir,"save.json");
            try
            {
                var store=new OperationSaveStore(path);var save=new OperationSave();store.Write(save);save.profile.firstRescue=true;store.Write(save);
                Assert.That(store.Read(out bool recovered).profile.firstRescue);Assert.That(recovered,Is.False);
                File.WriteAllText(path,"{broken");Assert.That(store.Read(out recovered).profile.firstRescue,Is.False);Assert.That(recovered);
                File.WriteAllText(path,"{\"schema\":99}");Assert.Throws<NotSupportedException>(()=>store.Read(out _));
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
        [Test] public void InvalidSaveDoesNotReplaceLastValidFile()
        {
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-tests-"+Guid.NewGuid().ToString("N"));string path=Path.Combine(dir,"save.json");
            try{var store=new OperationSaveStore(path);var save=new OperationSave();store.Write(save);string before=File.ReadAllText(path);save.schema=2;Assert.Throws<InvalidDataException>(()=>store.Write(save));Assert.That(File.ReadAllText(path),Is.EqualTo(before));}
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
    }
}
