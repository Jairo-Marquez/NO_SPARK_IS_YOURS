using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using UnityEngine;
using UnityEditor;
namespace NoSpark.H08Expedition.Tests
{
    public sealed class H08ContractTests
    {
        public static H08Catalog Valid()=>new H08Catalog{version=1,hotspots=new[]{new H08Hotspot{id="h08.vivero.test",x=-5,y=-3,title="Ensayo de conector",requires="always",lines=new[]{"Solo fixture de tests LAPTOP."}}}};
        static OperationSave Save()
        {
            var beta=new BetaState{ExtendedCatalog=true};
            return new OperationSave{run=new RunSave{id="same-run",shell=0,economy=beta.Capture(),h08Exploration=true,h08Version=1,
                session=new SessionCheckpoint{room=0,phase=(int)TrialPhase.Entry,source=-1,integrity=100,maximum=100,channels=new[]{new ChannelCheckpoint{capacity=50,regen=8,charge=50,effect=1},new ChannelCheckpoint{capacity=50,regen=8,charge=50,trigger=1,shape=1,effect=2}}}}};
        }
        [Serializable] class Envelope {public int schema;public string payload,sha256;}
        [Serializable] class Document {public int modelSchema;public string profileJson,runJson;public float textScale,damageHelp,enemyTempo;public bool reduceFlashes;}
        static string ChangeRunDocument(OperationSave save,Func<string,string> change)
        {
            var envelope=JsonUtility.FromJson<Envelope>(OperationSaveStore.Encode(save));
            var document=JsonUtility.FromJson<Document>(envelope.payload);document.runJson=change(document.runJson);envelope.payload=JsonUtility.ToJson(document);
            using(var sha=SHA256.Create())envelope.sha256=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(envelope.payload))).Replace("-","").ToLowerInvariant();
            return JsonUtility.ToJson(envelope);
        }
        [Test] public void MinimumCellContractParsesWithoutRewritingKeys(){var json=JsonUtility.ToJson(Valid());Assert.IsTrue(H08Catalog.Parse(json).Validate(out _));}
        [Test] public void EntrySceneReferencesResolveIncludingInheritedUrpMaterial()
        {
            string scene=File.ReadAllText("Assets/NoSpark/H08Expedition/Scenes/NoSpark_H08_Expedicion.unity");
            foreach(Match match in Regex.Matches(scene,"guid: ([0-9a-f]{32})"))
            {
                string guid=match.Groups[1].Value;if(guid.StartsWith("0000000000000000",StringComparison.Ordinal))continue;
                string path=AssetDatabase.GUIDToAssetPath(guid);Assert.IsNotEmpty(path,"Unresolved scene GUID: "+guid);Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path),path);
            }
        }
        [TestCase("always")] [TestCase("firstRescue")] [TestCase("foundryRestored")] [TestCase("clue")] [TestCase("research")]
        public void OnlyDocumentedConditionsAreAccepted(string condition){var data=Valid();data.hotspots[0].requires=condition;Assert.IsTrue(data.Validate(out _));}
        [Test] public void UnknownConditionsAndDuplicateIdsAreRejected(){var data=Valid();data.hotspots[0].requires="restoreVivero";Assert.IsFalse(data.Validate(out _));data=Valid();data.hotspots=new[]{data.hotspots[0],data.hotspots[0]};Assert.IsFalse(data.Validate(out _));}
        [Test] public void MissingTextAndNonFinitePositionAreRejected(){var data=Valid();data.hotspots[0].lines=new string[0];Assert.IsFalse(data.Validate(out _));data=Valid();data.hotspots[0].x=float.NaN;Assert.IsFalse(data.Validate(out _));}
        [Test] public void FutureContentVersionIsNotInterpretedAsCurrent(){var data=Valid();data.version=2;Assert.Throws<InvalidOperationException>(()=>H08Catalog.Parse(JsonUtility.ToJson(data)));}
        [Test] public void HotspotConditionsReadRealProfileWithoutAwardingAnything()
        {var data=Valid();var h=data.hotspots[0];var profile=new CampaignProfile();h.requires="foundryRestored";Assert.IsFalse(h.Available(profile));profile.foundryRestored=true;string before=JsonUtility.ToJson(profile);Assert.IsTrue(h.Available(profile));Assert.AreEqual(before,JsonUtility.ToJson(profile));}
        [Test] public void StableStoryProjectionFitsExistingWorldIds(){string a=H08Story.SeenId("h08.vivero.a");Assert.AreEqual(a,H08Story.SeenId("h08.vivero.a"));Assert.AreNotEqual(a,H08Story.SeenId("h08.vivero.b"));Assert.IsTrue(a.StartsWith("world."));Assert.LessOrEqual(a.Length,96);}
        [Test] public void ExplorationCheckpointRoundTripDoesNotRegenerateOfferOrRun()
        {var save=Save();Assert.IsTrue(save.Validate());var decoded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));Assert.IsTrue(decoded.run.h08Exploration);Assert.AreEqual(1,decoded.run.h08Version);Assert.AreEqual("same-run",decoded.run.id);Assert.AreEqual(JsonUtility.ToJson(save.run.economy),JsonUtility.ToJson(decoded.run.economy));Assert.IsFalse(decoded.profile.foundryRestored);}
        [Test] public void OldFormatTwoProfileAndAttemptRemainUsable()
        {var old=Save();old.run.h08Exploration=false;old.run.h08Version=0;string legacy=ChangeRunDocument(old,json=>json.Replace(",\"h08Exploration\":false","").Replace(",\"h08Version\":0",""));Assert.IsFalse(legacy.Contains("h08Version"));var loaded=OperationSaveStore.Decode(legacy);Assert.IsFalse(loaded.run.h08Exploration);Assert.AreEqual(0,loaded.run.h08Version);Assert.AreEqual("same-run",loaded.run.id);}
        [Test] public void ProfileOnlyStillRoundTripsWithoutManufacturingAnAttempt()
        {var old=new OperationSave();var loaded=OperationSaveStore.Decode(OperationSaveStore.Encode(old));Assert.IsNull(loaded.run);Assert.AreEqual(old.profile.id,loaded.profile.id);}
        [Test] public void ExplorationRecoveryUsesActualBackupAndPreservesTheSameAttempt()
        {
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-backup-"+Guid.NewGuid().ToString("N")),path=Path.Combine(dir,"save.json");
            try
            {
                var store=new OperationSaveStore(path);var save=Save();store.Write(save);store.Write(save);Assert.IsTrue(File.Exists(path+".bak"));byte[] previous=File.ReadAllBytes(path+".bak");
                File.WriteAllText(path,"broken");var recovered=store.Read(out bool usedBackup);Assert.IsTrue(usedBackup);Assert.AreEqual("same-run",recovered.run.id);Assert.IsTrue(recovered.run.h08Exploration);
                store.Write(recovered);Assert.IsFalse(store.Read(out usedBackup).run.economy.ended);Assert.IsFalse(usedBackup);CollectionAssert.AreEqual(previous,File.ReadAllBytes(path+".bak"));
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
        [Test] public void FutureExplorationVersionCannotFallBackOrOverwriteARecoverableFile()
        {
            string dir=Path.Combine(Path.GetTempPath(),"NoSpark-H08-future-"+Guid.NewGuid().ToString("N")),path=Path.Combine(dir,"save.json");
            try
            {
                var store=new OperationSaveStore(path);var save=Save();store.Write(save);store.Write(save);byte[] backup=File.ReadAllBytes(path+".bak");
                string future=ChangeRunDocument(save,json=>json.Replace("\"h08Version\":1","\"h08Version\":2"));Assert.IsTrue(future.Contains("h08Version"));File.WriteAllText(path,future);
                Assert.Throws<NotSupportedException>(()=>store.Read(out _));Assert.Throws<NotSupportedException>(()=>store.Write(save));Assert.AreEqual(future,File.ReadAllText(path));CollectionAssert.AreEqual(backup,File.ReadAllBytes(path+".bak"));
            }
            finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
        }
        [TestCase(TrialPhase.Combat)] [TestCase(TrialPhase.Cleared)] [TestCase(TrialPhase.Workshop)]
        public void ExplorationCannotMasqueradeAsCombatSnapshot(TrialPhase phase){var save=Save();save.run.session.phase=(int)phase;Assert.IsFalse(save.Validate());Assert.IsFalse(H08Story.CanContinue(0,phase));}
        [Test] public void TraversalDoesNotMakeViveroRestored(){var p=new CampaignProfile{foundryRestored=true};Assert.AreEqual(NoSpark.World.SectorState.PendingRestoration,NoSpark.World.WorldFacts.Sector(p,0));}
        [Test] public void AbiResolutionIsExplicitAndNeverCreatesAReplacementBuilder()
        {var type=Type.GetType(H08ContentSource.TypeName,false);if(type==null)Assert.Throws<InvalidOperationException>(()=>H08ContentSource.ResolveBuilder());else Assert.AreEqual(typeof(GameObject),H08ContentSource.ResolveBuilder().ReturnType);}
        [Test] public void InvalidRootCannotContainAnotherPlayerOrCamera()
        {var holder=new GameObject("fixture-holder");try{var root=new GameObject("fixture-root");root.transform.SetParent(holder.transform,false);root.AddComponent<Camera>();Assert.Throws<InvalidOperationException>(()=>H08Navigation.AdaptAndCheckRoot(root,holder.transform));}finally{UnityEngine.Object.DestroyImmediate(holder);}}
        [Test] public void RealCollidersBlockAnUnreachableExit()
        {var holder=new GameObject("fixture-holder");try{var root=new GameObject("fixture-root");root.transform.SetParent(holder.transform,false);var wall=new GameObject("barrier");wall.transform.SetParent(root.transform,false);wall.AddComponent<BoxCollider2D>().size=new Vector2(1,12);H08Navigation.AdaptAndCheckRoot(root,holder.transform);Physics2D.SyncTransforms();Assert.Throws<InvalidOperationException>(()=>H08Navigation.ValidatePath(root.transform,Valid(),.32f));}finally{UnityEngine.Object.DestroyImmediate(holder);Physics2D.SyncTransforms();}}
    }
}
