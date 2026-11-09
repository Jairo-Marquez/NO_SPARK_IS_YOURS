using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using NoSpark.H19Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEngine;
namespace NoSpark.H21Gameplay.Tests
{
    public sealed class H21ContractTests
    {
        [Serializable] sealed class Envelope {public int schema;public string payload,sha256;}
        [Test] public void CatalogContainsTheExactEightTwelveFiveIds()
        {
            Assert.AreEqual(25,H21Catalog.Recipes.Count);Assert.AreEqual(25,H21Catalog.Recipes.Select(r=>r.Id).Distinct().Count());
            Assert.AreEqual(8,H21Catalog.Recipes.Count(r=>r.Research));Assert.AreEqual(12,H21Catalog.Recipes.Count(r=>r.Contract));Assert.AreEqual(5,H21Catalog.Recipes.Count(r=>H21Ids.Protocol(r.Id)));
            Assert.IsFalse(H21Catalog.Recipes.Any(r=>r.Blocked!=null));

        }
        [TestCase(H21Ids.Reserve)] [TestCase(H21Ids.Custodian)] [TestCase(H21Ids.Common)] [TestCase(H21Ids.Resonance)]
        public void SharedExpeditionIdsCannotUseTheLoanCheckpoint(string id)
        {Assert.IsFalse(new H21Attempt{id=id,key=Guid.NewGuid().ToString("N"),progress=0}.Valid());Assert.IsNotNull(H21Catalog.Find(id));}
        [TestCase(H21Ids.Furnace)] [TestCase(H21Ids.Winter)]
        public void FixedContractSeedsProduceRepeatableProfiles(string id)
        {
            var recipe=H21Catalog.Find(id);Assert.Greater(recipe.Seed,0);Assert.IsNotEmpty(recipe.Equipment);
            var a=ScriptableObject.CreateInstance<H21RoomProfile>();var b=ScriptableObject.CreateInstance<H21RoomProfile>();
            try{a.Bind(recipe,1);b.Bind(recipe,1);Assert.IsTrue(a.Validate(out _));CollectionAssert.AreEqual(a.Cover,b.Cover);CollectionAssert.AreEqual(a.Enemies,b.Enemies);CollectionAssert.AreEqual(a.Conductors(LayoutKind.Cruce),b.Conductors(LayoutKind.Cruce));}
            finally{UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);}
        }
        [Test] public void RealLegacyEnvelopeWithoutH21FieldsPreservesPilotFlags()
        {
            string payload="{\"modelSchema\":1,\"profileJson\":\"{\\\"id\\\":\\\"legacy-h20\\\",\\\"viveroClue\\\":true,\\\"viveroResearch\\\":true}\",\"runJson\":\"\",\"textScale\":1,\"damageHelp\":1,\"enemyTempo\":1,\"reduceFlashes\":true}";
            string sha;using(var hash=SHA256.Create())sha=BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-","").ToLowerInvariant();
            var save=OperationSaveStore.Decode(JsonUtility.ToJson(new Envelope{schema=2,payload=payload,sha256=sha}));
            Assert.IsTrue(save.profile.H21Completed(H21Ids.Vivero));Assert.IsFalse(save.profile.H21Completed(H21Ids.Foundry));Assert.AreEqual(0,save.profile.h21.version);
            Assert.AreEqual(2,JsonUtility.FromJson<Envelope>(OperationSaveStore.Encode(save)).schema);
        }
        [Test] public void NewReceiptUsesRecognizableEnvelopeAndCannotBeDuplicated()
        {
            var save=H19DemoFixtures.Profile(15);save.profile.h21.version=1;save.profile.h21.completed=new[]{H21Ids.Furnace};
            string encoded=OperationSaveStore.Encode(save);Assert.AreEqual(8,JsonUtility.FromJson<Envelope>(encoded).schema);
            Assert.IsTrue(OperationSaveStore.Decode(encoded).profile.H21Completed(H21Ids.Furnace));
            save.profile.h21.completed=new[]{H21Ids.Furnace,H21Ids.Furnace};Assert.Throws<InvalidDataException>(()=>OperationSaveStore.Encode(save));
        }
        [Test] public void FutureEnvelopeCannotBeOverwrittenEvenWithBackup()
        {
            using(var temp=new H19DemoFixtures())
            {
                const string future="{\"schema\":11}";File.WriteAllText(temp.Path,future);File.WriteAllText(temp.Path+".bak",OperationSaveStore.Encode(new OperationSave()));
                Assert.Throws<NotSupportedException>(()=>temp.Store.Read(out _));Assert.Throws<NotSupportedException>(()=>temp.Store.Write(new OperationSave()));Assert.AreEqual(future,File.ReadAllText(temp.Path));
            }
        }
        [Test] public void SnapshotCannotBeWrittenByPresentation()
        {
            Assert.IsTrue(typeof(H21PresentationSnapshot).GetProperties().All(p=>!p.CanWrite));
            Assert.AreEqual("none",H21PresentationSnapshot.Empty.contextId);Assert.IsEmpty(H21PresentationSnapshot.Empty.AudioCueId);
        }
        [Test] public void ReturnSegmentDoesNotCountAnUntravelledOrDistantSeal()
        {
            Assert.IsFalse(new ReturnSegmentFact(1,0,Vector2.zero,Vector2.zero).Crosses(Vector2.zero,.4f));
            var fact=new ReturnSegmentFact(1,0,Vector2.left,Vector2.right);
            Assert.IsTrue(fact.Crosses(Vector2.zero,.4f));Assert.IsFalse(fact.Crosses(Vector2.up,.4f));
        }
        [Test] public void ArcPayloadCopiesVictimsBeforeTheProducerCanReuseItsList()
        {
            var list=new System.Collections.Generic.List<int>{1,2};var fact=new ArcResolvedFact(9,3,1,true,list);list.Clear();
            CollectionAssert.AreEqual(new[]{1,2},fact.Victims);Assert.AreEqual(9,fact.Execution);
        }
        [Test] public void MacroReceiptsMigrateWithoutChangingLegacyReceipts()
        {
            var save=H19DemoFixtures.Profile(15);save.profile.h21.version=2;save.profile.h21.completed=new[]{H21Ids.Furnace,H21Ids.Foundry2,H21Ids.Seed};
            string bytes=OperationSaveStore.Encode(save);Assert.AreEqual(9,JsonUtility.FromJson<Envelope>(bytes).schema);
            var decoded=OperationSaveStore.Decode(bytes);CollectionAssert.AreEqual(save.profile.h21.completed,decoded.profile.h21.completed);
            Assert.AreEqual(save.profile.id,decoded.profile.id);Assert.IsNull(decoded.h21Attempt);
        }
        [Test] public void CorruptMacroPrimaryRecoversThePriorCommittedDocument()
        {
            using(var temp=new H19DemoFixtures())
            {
                var save=H19DemoFixtures.Profile(15);save.profile.h21.version=2;temp.Store.Write(save);
                save.profile.h21.completed=new[]{H21Ids.Seed};temp.Store.Write(save);File.WriteAllText(temp.Path,"{corrupt");
                var recovered=temp.Store.Read(out bool backup);Assert.IsTrue(backup);Assert.IsFalse(recovered.profile.H21Completed(H21Ids.Seed));
            }
        }
        [Test] public void TerminalEchoCannotChargeDevicesOrTriggerDirectEffects()
        {
            foreach(Team team in new[]{Team.Player,Team.Enemy})
            {var hit=new HitInfo(99,team,HitSource.EchoCopy,12);Assert.IsFalse(hit.CanCharge);Assert.IsFalse(hit.DirectPlayer);}
        }
        [Test] public void SecondInvestigationsHaveDistinctGeometryAndReceipts()
        {
            foreach(var pair in new[]{new[]{H21Ids.Vivero,H21Ids.Vivero2},new[]{H21Ids.Foundry,H21Ids.Foundry2},new[]{H21Ids.Reservoir,H21Ids.Reservoir2},new[]{H21Ids.Archive,H21Ids.Archive2}})
            {
                var a=ScriptableObject.CreateInstance<H21RoomProfile>();var b=ScriptableObject.CreateInstance<H21RoomProfile>();
                try{a.Bind(H21Catalog.Find(pair[0]),2);b.Bind(H21Catalog.Find(pair[1]),2);Assert.AreNotEqual(a.StableId,b.StableId);CollectionAssert.AreNotEqual(a.Cover,b.Cover);Assert.IsTrue(a.Validate(out _));Assert.IsTrue(b.Validate(out _));}
                finally{UnityEngine.Object.DestroyImmediate(a);UnityEngine.Object.DestroyImmediate(b);}
            }
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)]
        public void FullReservoirContainsSevenUniqueTemplatesAndKeepsLegacyGuardian(int plan)
        {
            var legacy = new LivingRoute { seed = 24001, plan = plan };
            var full = new LivingRoute { seed = 24001, plan = plan, version = 1 };
            Assert.IsTrue(legacy.Valid && full.Valid);
            Assert.AreEqual(12, legacy.GuardianRoom);
            Assert.AreEqual(15, full.GuardianRoom);
            CollectionAssert.AreEqual(Enumerable.Range(0, 4).Select(legacy.TemplateAt),
                Enumerable.Range(0, 4).Select(full.TemplateAt));
            CollectionAssert.AreEquivalent(Enumerable.Range(0, 7), Enumerable.Range(0, 7).Select(full.TemplateAt));
            Assert.IsTrue(full.PaidIsValid(15, TrialPhase.Cleared, Enumerable.Range(0, 8).ToArray()));
            Assert.IsFalse(full.PaidIsValid(15, TrialPhase.Cleared, new[] { 0, 1, 2, 3, 7 }));
        }

        [TestCase(H21Ids.Reserve)] [TestCase(H21Ids.Common)] [TestCase(H21Ids.City)]
        public void AdvancedReceiptRequiresNewEnvelopeAndPreservesEarlierReceipts(string id)
        {
            var save = H19DemoFixtures.Profile(15);
            save.profile.h21.version = 2;
            save.profile.h21.completed = new[] { H21Ids.Winter, id };
            string serialized = OperationSaveStore.Encode(save);
            Assert.AreEqual(10, JsonUtility.FromJson<Envelope>(serialized).schema);
            var restored = OperationSaveStore.Decode(serialized);
            CollectionAssert.AreEqual(save.profile.h21.completed, restored.profile.h21.completed);
        }

    }
}
