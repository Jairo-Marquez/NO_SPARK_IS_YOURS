using System;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NUnit.Framework;
namespace NoSpark.H18Gameplay.Tests
{
    public sealed class HeartRulesTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(3)] [TestCase(5)] [TestCase(7)]
        [TestCase(8)] [TestCase(9)] [TestCase(11)] [TestCase(13)] [TestCase(15)]
        public void FinalOperationRequiresAllFourPersistedServices(int mask)
        {
            var save=HeartTestData.Checkpoint(0,TrialPhase.Entry);save.profile=GardenTestData.Profile(mask).profile;
            Assert.AreEqual(mask==15,save.Validate());
            if(mask!=15)Assert.Throws<System.IO.InvalidDataException>(()=>OperationSaveStore.Encode(save));
        }
        [TestCase(0,TrialPhase.Entry)] [TestCase(3,TrialPhase.Workshop)] [TestCase(7,TrialPhase.Cleared)]
        [TestCase(8,TrialPhase.Entry)] [TestCase(11,TrialPhase.Workshop)] [TestCase(15,TrialPhase.Cleared)]
        [TestCase(16,TrialPhase.Entry)] [TestCase(16,TrialPhase.Cleared)] [TestCase(17,TrialPhase.Cleared)]
        [TestCase(18,TrialPhase.Cleared)] [TestCase(19,TrialPhase.Cleared)]
        public void FinalCheckpointSurvivesEncodingWithoutChangingPayments(int room,TrialPhase phase)
        {
            var save=HeartTestData.Checkpoint(room,phase);Assert.IsTrue(save.Validate());
            var loaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.AreEqual(CampaignOperation.Heart,loaded.run.operation);Assert.AreEqual(room,loaded.run.session.room);
            Assert.AreEqual((int)phase,loaded.run.session.phase);CollectionAssert.AreEquivalent(save.run.economy.paid,loaded.run.economy.paid);
            Assert.AreEqual(save.profile.quietudDefeated,loaded.profile.quietudDefeated);Assert.AreEqual(EndingChoice.None,loaded.profile.ending);
        }
        [TestCase(16,7)] [TestCase(17,7)] [TestCase(18,7)] [TestCase(19,3)]
        public void GuardianPaymentCannotBeSubstitutedForEarlierChamber(int room,int wrong)
        {
            var save=HeartTestData.Checkpoint(room,TrialPhase.Cleared);
            save.run.economy.paid[save.run.economy.paid.Length-1]=wrong;Assert.IsFalse(save.Validate());
        }
        [TestCase(6000f,0)] [TestCase(4000f,1)] [TestCase(2000f,2)]
        public void QuietudChangesPairsAtTheDeclaredIntegrityBoundaries(float health,int phase)
        {Assert.AreEqual(phase,QuietudGuardian.PhaseFor(health));}
        [TestCase(EndingChoice.Circulation)] [TestCase(EndingChoice.Conservation)]
        public void EndingPersistsWithoutRemovingAnyService(EndingChoice ending)
        {
            var save=GardenTestData.Profile(15);save.profile.quietudDefeated=true;save.profile.ending=ending;
            var loaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.IsTrue(loaded.profile.HeartReady);Assert.IsTrue(loaded.profile.quietudDefeated);Assert.AreEqual(ending,loaded.profile.ending);Assert.IsNull(loaded.run);
        }
        [Test] public void EpilogueCannotExistWithoutVictoryAndFourServices()
        {
            var save=GardenTestData.Profile(15);save.profile.ending=EndingChoice.Circulation;Assert.IsFalse(save.Validate());
            save.profile.quietudDefeated=true;save.profile.viveroRestored=false;Assert.IsFalse(save.Validate());
            save.profile.viveroRestored=true;save.profile.ending=(EndingChoice)3;Assert.IsFalse(save.Validate());
        }
        [Test] public void LastCheckpointRequiresTheVictoryCommit()
        {
            var save=HeartTestData.Checkpoint(19,TrialPhase.Cleared);save.profile.quietudDefeated=false;Assert.IsFalse(save.Validate());
        }
    }
    public static class HeartTestData
    {
        public static OperationSave Checkpoint(int room,TrialPhase phase)
        {
            var save=GardenTestData.Profile(15);var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true,ViveroUnlocked=true};
            state.ResolveOffer(false);
            // Entrada 8/16: reproducir el cierre de los distritos anteriores mediante la API real.
            // BeginNextDistrict elimina los pagos y la oferta anterior y desactiva entryOffer.
            if(phase==TrialPhase.Entry && room>0)
            {
                for(int district=0;district<(room>=16?2:1);district++)
                {
                    for(int previous=0;previous<8;previous++)
                    {
                        if(!state.PayAndOffer(previous) || !state.ResolveOffer(false))
                            throw new InvalidOperationException("No se pudo simular el distrito anterior del checkpoint H18.");
                    }
                    state.BeginNextDistrict();
                }
            }
            int count=phase==TrialPhase.Entry?0:room%8+1;
            for(int i=0;i<count;i++){state.PayAndOffer(room>=16 && i==3?7:i);state.ResolveOffer(false);}
            for(int i=0;i<Math.Min(7,count+1);i++)state.ChooseRoute(i,0);
            if(phase==TrialPhase.Workshop)state.EnterWorkshop();
            save.profile.quietudDefeated=room==19 && phase==TrialPhase.Cleared;
            save.run=new RunSave{id="heart-"+room,operation=CampaignOperation.Heart,economy=state.Capture(),session=new SessionCheckpoint{
                room=room,phase=(int)phase,integrity=100,maximum=100,channels=new[]{
                    new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}};
            return save;
        }
    }
}
