using System;
using System.IO;
using System.Linq;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.H12Gameplay.Tests
{
    public sealed class H12RulesTests
    {
        [TestCase(0,0,1,-1,3)]
        [TestCase(1,0,-1,-1,1)]
        [TestCase(2,0,2,-1,5)]
        [TestCase(2,1,2,-1,6)]
        [TestCase(3,0,1,2,7)]
        [TestCase(4,0,2,-1,5)]
        [TestCase(4,1,2,-1,6)]
        [TestCase(5,0,2,-1,5)]
        [TestCase(5,1,2,-1,6)]
        [TestCase(6,0,1,-1,3)]
        [TestCase(6,1,0,-1,3)]
        public void RoomRequiresItsOwnOrderedMechanisms(int id,int first,int second,int third,int expected)
        {
            var spec=RoomSpec.Get(id);
            Assert.IsFalse(spec.Complete(0));
            if(id==0 || id==1)Assert.IsFalse(spec.TryAct(0,first,false,out _));
            if(id==0 || id==2 || id==3 || id==4 || id==5)
                Assert.IsFalse(spec.TryAct(0,spec.Controls.Length-1,true,out _));
            if(id==3)Assert.IsFalse(spec.TryAct(0,1,true,out _));
            int mask=0;
            foreach(int index in new[]{first,second,third}.Where(n=>n>=0))
            {
                Assert.IsTrue(spec.TryAct(mask,index,true,out var next));
                Assert.IsFalse(spec.TryAct(next,index,true,out _));
                mask=next;
            }
            Assert.AreEqual(expected,mask);
            Assert.IsTrue(spec.Complete(mask));
            if(id==2 || id==5)
            {
                Assert.IsTrue(spec.GateOpen(first,mask));
                Assert.IsFalse(spec.GateOpen(1-first,mask));
            }
            if(id==0 || id==3)Assert.IsTrue(spec.GateOpen(0,mask));
        }

        [Test] public void ItinerariesAreDistinctAndCoverSevenWithoutRepeating()
        {
            var all=new System.Collections.Generic.HashSet<int>();
            var sequences=new System.Collections.Generic.HashSet<string>();
            for(int plan=0;plan<3;plan++)
            {
                var route=new LivingRoute{seed=611,plan=plan};
                var ids=Enumerable.Range(0,4).Select(route.TemplateAt).ToArray();
                Assert.AreEqual(4,ids.Distinct().Count());
                Assert.IsTrue(sequences.Add(string.Join(",",ids)));
                all.UnionWith(ids);
            }
            Assert.AreEqual(7,all.Count);
        }

        [TestCase(0,811)]
        [TestCase(1,97537)]
        [TestCase(2,int.MaxValue)]
        public void SameSeedAndPlanRoundTripToSamePhysicalVariant(int plan,int seed)
        {
            var before=Save(plan);
            before.run.livingRoute.seed=seed;
            var after=OperationSaveStore.Decode(OperationSaveStore.Encode(before));
            Assert.AreEqual(seed,after.run.livingRoute.seed);
            Assert.AreEqual(plan,after.run.livingRoute.plan);
            for(int i=0;i<4;i++)
            {
                int id=before.run.livingRoute.TemplateAt(i);
                Assert.AreEqual(id,after.run.livingRoute.TemplateAt(i));
                Assert.AreEqual(before.run.livingRoute.Mirrored(id),after.run.livingRoute.Mirrored(id));
            }
        }

        [TestCase(8,3)]
        [TestCase(9,5)]
        [TestCase(10,6)]
        [TestCase(11,5)]
        [TestCase(12,0)]
        public void ClearedCheckpointRestoresPaidSlotsWithoutRecreatingRewards(int room,int mask)
        {
            var save=Save(0);
            SetCleared(save,room,mask);
            var loaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.AreEqual(mask,loaded.run.livingRoute.roomMask);
            Assert.IsTrue(BetaState.TryRestore(loaded.run.economy,out var state));
            Assert.IsFalse(state.PayAndOffer(room==12?7:room-8));
            Assert.AreEqual(save.run.economy.earned,loaded.run.economy.earned);
            Assert.IsFalse(loaded.profile.reservoirRestored);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void RejectsImpossibleLivingCheckpoint(int variant)
        {
            var save=Save(0);
            SetCleared(save,9,5);
            switch(variant)
            {
                case 0:save.run.livingRoute.roomMask=4;break;
                case 1:save.run.economy.paid=new[]{0};break;
                case 2:save.run.reservoir.channel=WaterRoute.North;break;
                case 3:save.run.livingRoute.plan=3;break;
            }
            Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
        }

        [Test] public void H11CheckpointKeepsNineRoomCampaign()
        {
            var save=Save(0);save.run.livingRoute=default;
            var serialized=OperationSaveStore.Encode(save);
            StringAssert.Contains("\"schema\":3",serialized);
            Assert.IsFalse(OperationSaveStore.Decode(serialized).run.livingRoute.Active);
        }

        [TestCase(ShapeKind.Semilla,"shape.semilla",6f,22f,3f,240f,320f)]
        [TestCase(ShapeKind.Retorno,"shape.retorno",12f,18f,1.5f,180f,260f)]
        public void PublishedFormStatsAndStableIdentifiersMatchTheGdd(ShapeKind shape,string id,float damage,float cost,float cooldown,float range,float speed)
        {
            var spec=AbilityCatalog.Shape(shape);
            Assert.AreEqual(id,AbilityCatalog.ShapeId(shape));
            Assert.AreEqual(damage,spec.Damage);Assert.AreEqual(cost,spec.Cost);Assert.AreEqual(cooldown,spec.Cooldown);
            Assert.AreEqual(range,spec.Range);Assert.AreEqual(speed,spec.Speed);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FormsRequirePermanentReservoirAndKeepOriginalInventoryIds(bool restored)
        {
            var save=Save(0);
            save.profile.reservoirRestored=restored;
            save.run.economy.equipped[1].value=(int)ShapeKind.Semilla;
            save.run.session.channels[0].shape=(int)ShapeKind.Semilla;
            save.run.economy.reserve=new[]{new PieceSnapshot{real=true,role=(int)PieceRole.Shape,value=(int)ShapeKind.Retorno}};
            if(!restored){Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));return;}
            var loaded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.AreEqual((int)ShapeKind.Semilla,loaded.run.economy.equipped[1].value);
            Assert.AreEqual((int)ShapeKind.Semilla,loaded.run.session.channels[0].shape);
            Assert.AreEqual((int)ShapeKind.Retorno,loaded.run.economy.reserve.Single().value);
        }

        internal static OperationSave Save(int plan)
        {
            var economy=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true};
            economy.ResolveOffer(false);
            return new OperationSave
            {
                profile=new CampaignProfile{foundryRestored=true},
                run=new RunSave
                {
                    id="h12-test",operation=CampaignOperation.Reservoir,
                    livingRoute=new LivingRoute{plan=plan,seed=1921},
                    reservoir=new ReservoirProgress{access=true,intake=WaterRoute.North,crossing=WaterRoute.South},
                    economy=economy.Capture(),
                    session=new SessionCheckpoint{room=8,phase=(int)TrialPhase.Entry,integrity=100,maximum=100,
                        channels=new[]{new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},
                            new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}
                }
            };
        }

        private static void SetCleared(OperationSave save,int room,int mask)
        {
            save.run.session.room=room;
            save.run.session.phase=(int)TrialPhase.Cleared;
            save.run.livingRoute.roomMask=mask;
            var economy=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true};
            economy.ResolveOffer(false);
            for(int i=0;i<=Math.Min(3,room-8);i++){economy.PayAndOffer(i);economy.ResolveOffer(false);}
            if(room==12){economy.PayAndOffer(7);economy.ResolveOffer(false);}
            save.run.economy=economy.Capture();
        }
    }
}
