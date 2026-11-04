using System;
using System.IO;
using NUnit.Framework;
using NoSpark.Operation;
using UnityEditor;
using UnityEngine;
namespace NoSpark.World.Tests
{
    public sealed class WorldStateTests
    {
        static WorldContent Content()=>JsonUtility.FromJson<WorldContent>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/NoSpark/World/Data/Trama_Piloto.json").text);
        [Test] public void ContentHasThreeRolesAndNoBrokenConditionOrDuplicateRecord(){Assert.IsTrue(Content().Validate());Assert.AreEqual(4,Content().records.Length);}
        [Test] public void FreshProfileHasOnlyExistingOperationAvailable()
        {var p=new CampaignProfile();Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(p,0));Assert.AreEqual(SectorState.Available,WorldFacts.Sector(p,1));for(int i=2;i<=4;i++)Assert.AreEqual(SectorState.Blocked,WorldFacts.Sector(p,i));}
        [Test] public void RestoringFoundryChangesItsMapButNotUnimplementedDistricts()
        {var p=new CampaignProfile{foundryRestored=true};Assert.AreEqual(SectorState.Restored,WorldFacts.Sector(p,1));Assert.AreEqual(SectorState.PendingRestoration,WorldFacts.Sector(p,0));Assert.AreEqual(SectorState.Blocked,WorldFacts.Sector(p,2));}
        [Test] public void DialoguesReactToRealProgressEvenWhenResearchWasAlreadyCompleted()
        {var p=new CampaignProfile{viveroResearch=true};var r=Content().residents[0];var before=WorldFacts.Dialogue(p,r);p.foundryRestored=true;var after=WorldFacts.Dialogue(p,r);Assert.AreNotEqual(before.when,after.when);Assert.Greater(after.lines.Length,before.lines.Length);}
        [Test] public void RescueClueAndResearchEachAffectDialogue()
        {var p=new CampaignProfile();var r=Content().residents[2];string key=WorldFacts.Dialogue(p,r).when;p.firstRescue=true;Assert.AreNotEqual(key,WorldFacts.Dialogue(p,r).when);key=WorldFacts.Dialogue(p,r).when;p.viveroClue=true;Assert.AreNotEqual(key,WorldFacts.Dialogue(p,r).when);key=WorldFacts.Dialogue(p,r).when;p.viveroResearch=true;Assert.AreNotEqual(key,WorldFacts.Dialogue(p,r).when);}
        [Test] public void NarrativeFlagsRoundTripWithoutCreatingAnExpeditionOrAwardingProgress()
        {var save=new OperationSave();save.profile.worldVersion=1;save.profile.worldSeen=new[]{"world.intro","world.record.quiet"};var decoded=OperationSaveStore.Decode(OperationSaveStore.Encode(save));Assert.IsTrue(WorldFacts.Seen(decoded.profile,"world.intro"));Assert.IsNull(decoded.run);Assert.IsFalse(decoded.profile.firstRescue);Assert.IsFalse(decoded.profile.foundryRestored);}
        [Test] public void LegacyProfileWithoutWorldFieldsRemainsReadable()
        {var save=new OperationSave{profile=new CampaignProfile{foundryRestored=true}};var d=OperationSaveStore.Decode(OperationSaveStore.Encode(save));Assert.AreEqual(0,d.profile.worldVersion);Assert.IsFalse(WorldFacts.Seen(d.profile,"world.intro"));Assert.AreEqual(SectorState.Restored,WorldFacts.Sector(d.profile,1));}
        [Test] public void FutureNarrativeSchemaIsRejectedWithoutOverwritingFiles()
        {string dir=Path.Combine(Path.GetTempPath(),"NoSpark-world-"+Guid.NewGuid().ToString("N"));string path=Path.Combine(dir,"save.json");try{var store=new OperationSaveStore(path);store.Write(new OperationSave());string before=File.ReadAllText(path);var future=new OperationSave();future.profile.worldVersion=2;Assert.Throws<NotSupportedException>(()=>store.Write(future));Assert.AreEqual(before,File.ReadAllText(path));}finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}}
        [TestCase(.5f,true)] [TestCase(1.1f,true)] [TestCase(2f,false)] public void InteractionRequiresPhysicalProximity(float distance,bool expected){Assert.AreEqual(expected,WorldFacts.Near(Vector2.zero,new Vector2(distance,0)));}
        [Test] public void ReadingStatusDoesNotMutateOrDuplicateCampaignFlags()
        {var p=new CampaignProfile{firstRescue=true,foundryRestored=true};string before=JsonUtility.ToJson(p);for(int i=0;i<100;i++){WorldFacts.Sector(p,1);WorldFacts.Dialogue(p,Content().residents[0]);}Assert.AreEqual(before,JsonUtility.ToJson(p));}
        [Test] public void SceneCarriesOriginalOperationAndNarrativeReferences()
        {string text=File.ReadAllText("Assets/NoSpark/World/Scenes/NoSpark_Trama_Refugio.unity");Assert.IsTrue(text.Contains("journey:"));Assert.IsTrue(text.Contains("narrative:"));Assert.IsTrue(Content().Validate());}
    }
}
