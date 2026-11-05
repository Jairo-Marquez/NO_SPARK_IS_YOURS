using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using NUnit.Framework;
using UnityEngine;

namespace NoSpark.H10Gameplay.Tests
{
    public sealed class H10CheckpointTests
    {
        [Serializable] public sealed class Envelope { public int schema; public string payload, sha256; }
        [Serializable] public sealed class Document
        {
            public int modelSchema;
            public string profileJson, runJson;
            public float textScale, damageHelp, enemyTempo;
            public bool reduceFlashes;
        }

        private static OperationSave Save(FoundryApproach approach, bool exploring)
        {
            bool cede = approach == FoundryApproach.Ceded;
            var economy = new BetaState { ExtendedCatalog = true };
            Assert.IsTrue(economy.ResolveOffer(false));
            Assert.IsTrue(economy.ChooseRoute(0, 1));
            var save = new OperationSave
            {
                run = new RunSave
                {
                    id = "h10-run", foundryApproach = approach, h08Exploration = exploring, h08Version = exploring ? 1 : 0,
                    economy = economy.Capture(),
                    session = new SessionCheckpoint
                    {
                        room = 8, phase = (int)TrialPhase.Entry, law = cede ? 1 : 0, source = cede ? 0 : -1,
                        integrity = 67, maximum = 100, elapsed = 55, dodge = .25f, layout = (int)LayoutKind.Borde,
                        channels = new[]
                        {
                            new ChannelCheckpoint { effect = 1, capacity = 60, regen = 8, charge = 43, remaining = .3f },
                            new ChannelCheckpoint { effect = 2, trigger = 1, shape = 1, capacity = 60, regen = 8, charge = 57 }
                        }
                    }
                }
            };
            Assert.IsTrue(save.Validate());
            return save;
        }

        [TestCase(FoundryApproach.Unset, true)]
        [TestCase(FoundryApproach.Personal, true)]
        [TestCase(FoundryApproach.Ceded, true)]
        [TestCase(FoundryApproach.Personal, false)]
        [TestCase(FoundryApproach.Ceded, false)]
        public void RoundTripKeepsAttemptDecisionAndExistingState(FoundryApproach approach, bool exploring)
        {
            var before = Save(approach, exploring);
            var after = OperationSaveStore.Decode(OperationSaveStore.Encode(before));
            Assert.AreEqual(approach, after.run.foundryApproach);
            Assert.AreEqual(before.run.id, after.run.id);
            Assert.AreEqual(exploring, after.run.h08Exploration);
            Assert.AreEqual(JsonUtility.ToJson(before.run.session), JsonUtility.ToJson(after.run.session));
            Assert.AreEqual(JsonUtility.ToJson(before.run.economy), JsonUtility.ToJson(after.run.economy));
            Assert.IsFalse(after.profile.foundryRestored);
        }

        [TestCase(FoundryApproach.Personal)]
        [TestCase(FoundryApproach.Ceded)]
        public void RestoredProfileAndCurrentChoiceAreIndependent(FoundryApproach approach)
        {
            var source = Save(approach, true);
            source.profile.foundryRestored = true;
            var after = OperationSaveStore.Decode(OperationSaveStore.Encode(source));
            Assert.IsTrue(after.profile.foundryRestored);
            Assert.AreEqual(approach, after.run.foundryApproach);
        }

        [TestCase(0, FoundryApproach.Personal)]
        [TestCase(0, FoundryApproach.Ceded)]
        [TestCase(7, FoundryApproach.Personal)]
        [TestCase(8, (FoundryApproach)(-1))]
        [TestCase(8, (FoundryApproach)42)]
        public void RejectsImpossibleOrUnknownAttemptDecision(int room, FoundryApproach approach)
        {
            var save = Save(FoundryApproach.Unset, false);
            save.run.session.room = room;
            save.run.foundryApproach = approach;
            Assert.IsFalse(save.Validate());
            Assert.Throws<InvalidDataException>(() => OperationSaveStore.Encode(save));
        }

        [TestCase(FoundryApproach.Ceded, EffectKind.Neutro, -1)]
        [TestCase(FoundryApproach.Personal, EffectKind.Chispa, 0)]
        [TestCase(FoundryApproach.Ceded, EffectKind.Escarcha, 1)]
        public void EntryLawMustMatchChosenApproach(FoundryApproach approach, EffectKind law, int source)
        {
            var save = Save(approach, true);
            save.run.session.law = (int)law;
            save.run.session.source = source;
            Assert.IsTrue(save.run.session.Validate(16));
            Assert.IsFalse(save.Validate());
        }

        [TestCase(FoundryApproach.Personal, EffectKind.Chispa, 0)]
        [TestCase(FoundryApproach.Ceded, EffectKind.Neutro, -1)]
        public void CombatWorkshopCanReviseLawWithoutChangingApproach(FoundryApproach approach, EffectKind law, int source)
        {
            var save = Save(approach, false);
            save.run.session.room = 12;
            save.run.session.phase = (int)TrialPhase.Cleared;
            save.run.session.law = (int)law;
            save.run.session.source = source;
            save.run.session.revision = true;
            var state = new BetaState { ExtendedCatalog = true };
            Assert.IsTrue(state.ResolveOffer(false));
            for (int i = 0; i <= 4; i++)
            {
                Assert.IsTrue(state.ChooseRoute(i, 0));
                Assert.IsTrue(state.PayAndOffer(i));
                Assert.IsTrue(state.ResolveOffer(false));
            }
            save.run.economy = state.Capture();
            var decoded = OperationSaveStore.Decode(OperationSaveStore.Encode(save));
            Assert.AreEqual(approach, decoded.run.foundryApproach);
            Assert.AreEqual((int)law, decoded.run.session.law);
            Assert.IsTrue(decoded.run.session.revision);
        }

        [TestCase(1, 0, false)]
        [TestCase(1, 8, true)]
        [TestCase(2, 0, true)]
        [TestCase(2, 8, false)]
        [TestCase(2, 8, true)]
        public void LegacyDocumentWithoutNewMemberRetainsSafeEntry(int schema, int room, bool exploring)
        {
            var save = Save(FoundryApproach.Unset, exploring);
            save.run.session.room = room;
            string payload;
            if (schema == 1)
                payload = RemoveApproach(JsonUtility.ToJson(save));
            else
            {
                var e = JsonUtility.FromJson<Envelope>(OperationSaveStore.Encode(save));
                var d = JsonUtility.FromJson<Document>(e.payload);
                d.runJson = RemoveApproach(d.runJson);
                payload = JsonUtility.ToJson(d);
            }
            var decoded = OperationSaveStore.Decode(WithChecksum(schema, payload));
            Assert.AreEqual(FoundryApproach.Unset, decoded.run.foundryApproach);
            Assert.AreEqual(room, decoded.run.session.room);
            Assert.AreEqual(exploring, decoded.run.h08Exploration);
        }

        [Test]
        public void FutureChoiceValueIsNotMistakenForLegacyUnset()
        {
            var e = JsonUtility.FromJson<Envelope>(OperationSaveStore.Encode(Save(FoundryApproach.Ceded, true)));
            var d = JsonUtility.FromJson<Document>(e.payload);
            d.runJson = d.runJson.Replace("\"foundryApproach\":2", "\"foundryApproach\":10");
            Assert.Throws<NotSupportedException>(() => OperationSaveStore.Decode(WithChecksum(2, JsonUtility.ToJson(d))));
        }

        private static string RemoveApproach(string json)
        {
            StringAssert.Contains("\"foundryApproach\":0,", json);
            return json.Replace( "\"foundryApproach\":0,", "");
        }

        private static string WithChecksum(int schema, string payload)
        {
            using (var sha = SHA256.Create())
                return JsonUtility.ToJson(new Envelope
                {
                    schema = schema, payload = payload,
                    sha256 = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(payload))).Replace("-", "").ToLowerInvariant()
                });
        }
    }
}
