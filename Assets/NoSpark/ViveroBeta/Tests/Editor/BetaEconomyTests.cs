using NUnit.Framework;
using NoSpark.StageA;

namespace NoSpark.ViveroBeta.Tests
{
    public sealed class BetaEconomyTests
    {
        static BetaState Fresh(){var s=new BetaState();s.ResolveOffer(false);return s;}
        static BetaState Workshop()
        {
            var s=Fresh();for(int i=0;i<4;i++){Assert.IsTrue(s.PayAndOffer(i));Assert.IsTrue(s.ResolveOffer(false));}
            Assert.IsTrue(s.EnterWorkshop());return s;
        }
        [Test] public void EntryOffersBothRequiredEffectsAndCannotFarmMoney()
        {
            var s=new BetaState();var offer=s.PieceOffer();Assert.AreEqual(2,offer.Length);
            Assert.AreEqual((int)EffectKind.Chispa,offer[0].Value);Assert.AreEqual((int)EffectKind.Escarcha,offer[1].Value);
            Assert.IsTrue(s.ResolveOffer(false));Assert.IsFalse(s.ResolveOffer(false));Assert.AreEqual(0,s.Money);
        }
        [Test] public void PayoutAndRejectionAreIdempotent()
        {
            var s=Fresh();Assert.IsTrue(s.PayAndOffer(0));Assert.AreEqual(10,s.Money);
            Assert.IsFalse(s.PayAndOffer(0));Assert.AreEqual(10,s.Money);
            Assert.IsTrue(s.ResolveOffer(false));Assert.AreEqual(18,s.Money);Assert.IsFalse(s.ResolveOffer(false));
            Assert.IsFalse(s.PayAndOffer(0));Assert.AreEqual(18,s.Money);
        }
        [TestCase(0,false,10)] [TestCase(1,false,10)] [TestCase(2,true,10)] [TestCase(7,true,30)]
        public void ThirdAndGuardianOfferRelics(int room,bool relics,int coins)
        {var s=Fresh();Assert.IsTrue(s.PayAndOffer(room));Assert.AreEqual(relics,s.RelicOffer);Assert.AreEqual(coins,s.Money);if(relics)Assert.AreEqual(3,s.RelicChoices().Length);else Assert.AreEqual(3,s.PieceOffer().Length);}
        [TestCase(0)] [TestCase(1)]
        public void InitialOffersGuaranteeNonBasicShapeAndNonManualTrigger(int room)
        {
            var s=Fresh();s.PayAndOffer(room);var cards=s.PieceOffer();
            Assert.IsTrue(System.Array.Exists(cards,p=>p.Role==PieceRole.Shape && p.Value==(int)ShapeKind.Abanico));
            Assert.IsTrue(System.Array.Exists(cards,p=>p.Role==PieceRole.Trigger && p.Value!=(int)TriggerKind.Manual));
        }
        [Test] public void FullReserveRejectsTransactionUntilReplacementChosen()
        {
            var s=new BetaState();s.TakePiece(0);
            for(int i=0;i<5;i++){s.PayAndOffer(i==2?6:i);s.TakePiece(0);}
            // Construct a full reserve through actual piece offers, never by adding to the public list.
            Assert.AreEqual(6,s.Reserve.Count);
            s.PayAndOffer(5);int before=s.Money;Assert.IsFalse(s.TakePiece(0));Assert.IsTrue(s.OfferPending);Assert.AreEqual(before,s.Money);
            Assert.IsTrue(s.TakePiece(0,2));Assert.AreEqual(6,s.Reserve.Count);Assert.AreEqual(before+6,s.Money);
        }
        [Test] public void RecyclingNeutralSlotCannotGenerateUnlimitedCurrency()
        {
            var s=Fresh();Assert.IsTrue(s.RecycleEquipped(0,false));Assert.AreEqual(6,s.Money);
            Assert.IsFalse(s.RecycleEquipped(0,false));Assert.AreEqual(6,s.Money);Assert.IsFalse(s.Equipped[0].Real);
        }
        [Test] public void DonationReservesItsEffectSlot()
        {
            var s=new BetaState();s.TakePiece(1);Assert.IsFalse(s.Equip(0,0,true));Assert.AreEqual(1,s.Reserve.Count);
            Assert.IsFalse(s.RecycleEquipped(2,true));Assert.AreEqual((int)EffectKind.Chispa,s.Equipped[2].Value);
            Assert.IsTrue(s.Equip(0,0,false));Assert.AreEqual((int)EffectKind.Escarcha,s.Equipped[2].Value);
        }
        [Test] public void RecycleAndReplaceReturnOnlyTheStatedAmounts()
        {
            var s=new BetaState();s.TakePiece(0);Assert.IsTrue(s.RecycleReserve(0));Assert.AreEqual(6,s.Money);
            s.PayAndOffer(2);s.TakeRelic(0,0);int before=s.Money;
            s.PayAndOffer(7);int coins=s.Money;Assert.IsTrue(s.TakeRelic(1,0));Assert.AreEqual(coins+10,s.Money);
            Assert.IsTrue(s.RecycleRelic(0));Assert.AreEqual(coins+20,s.Money);Assert.IsFalse(s.RecycleRelic(0));
        }
        [Test] public void BatteryAndDynamoCannotCoexistAndFailedChoiceKeepsOffer()
        {
            var s=Fresh();s.PayAndOffer(2);s.TakeRelic(0,0);Assert.AreEqual(65,s.Capacity);Assert.AreEqual(6,s.Regen);
            s.PayAndOffer(7);int coins=s.Money;Assert.IsFalse(s.TakeRelic(1,1));Assert.IsTrue(s.OfferPending);Assert.AreEqual(coins,s.Money);
            Assert.IsTrue(s.TakeRelic(1,0));Assert.AreEqual(40,s.Capacity);Assert.AreEqual(9,s.Regen);
        }
        [Test] public void ShopDebitsExactlyOnceAndRenewalDoesNotRestoreHeal()
        {
            var s=Workshop();Assert.AreEqual(72,s.Money);Assert.IsTrue(s.BuyHeal());Assert.AreEqual(47,s.Money);
            Assert.IsTrue(s.Renew());Assert.AreEqual(32,s.Money);Assert.IsTrue(s.HealUsed);Assert.IsFalse(s.BuyHeal());
            Assert.IsTrue(s.BuyPiece(0));Assert.AreEqual(2,s.Money);Assert.IsFalse(s.BuyPiece(0));Assert.IsFalse(s.Renew());Assert.AreEqual(2,s.Money);
        }
        [Test] public void ShopCannotRunOutsideWorkshopOrChargeAnUnaffordableOrder()
        {
            var s=Fresh();Assert.IsFalse(s.BuyHeal());Assert.IsFalse(s.BuyPiece(0));Assert.IsFalse(s.BuyRelic(0));Assert.IsFalse(s.Renew());
            s=Workshop();s.BuyRelic(0);Assert.IsTrue(s.Has(SupportRelic.Stitch));int coins=s.Money;Assert.AreEqual(17,coins);Assert.IsFalse(s.BuyPiece(0));Assert.AreEqual(coins,s.Money);
            s.LeaveWorkshop();Assert.IsFalse(s.BuyHeal());
        }
        [Test] public void BranchChoiceClosesAlternativeAndCannotSkipAhead()
        {
            var s=Fresh();Assert.IsFalse(s.ChooseRoute(3,0));Assert.IsTrue(s.ChooseRoute(0,1));Assert.IsFalse(s.ChooseRoute(0,0));
            s.PayAndOffer(0);s.ResolveOffer(false);Assert.IsTrue(s.ChooseRoute(1,0));Assert.AreEqual(1,s.Route(0));Assert.AreEqual(0,s.Route(1));
        }
        [Test] public void EndAndNewExpeditionDoNotCarryMoneyOrRoutes()
        {
            var s=Workshop();s.ChooseRoute(0,1);s.End();Assert.AreEqual(0,s.Money);Assert.IsFalse(s.PayAndOffer(7));
            var fresh=new BetaState();Assert.AreEqual(0,fresh.Money);Assert.AreEqual(-1,fresh.Route(0));Assert.AreEqual(0,fresh.Reserve.Count);Assert.IsTrue(fresh.OfferPending);
        }
    }
}
