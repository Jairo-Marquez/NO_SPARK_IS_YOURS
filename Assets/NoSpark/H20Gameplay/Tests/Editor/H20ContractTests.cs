using System;
using System.IO;
using System.Linq;
using NoSpark.H19Gameplay;
using NoSpark.Operation;
using NUnit.Framework;
using UnityEngine;
namespace NoSpark.H20Gameplay.Tests
{
    public sealed class H20ContractTests
    {
        [Serializable] sealed class Item {public string id,resource,binding;}
        [Serializable] sealed class Catalogue {public Item[] sprites;}
        H19DemoFixtures data;
        [SetUp] public void SetUp(){data=new H19DemoFixtures();}
        [TearDown] public void TearDown(){data.Dispose();}
        [TestCase("podador_alert")] [TestCase("sembrador_alert")] [TestCase("corredor_alert")]
        [TestCase("nido_alert")] [TestCase("brote_alert")] [TestCase("depot_frame")]
        [TestCase("service_glow")] [TestCase("ui_focus")] [TestCase("ui_disabled")]
        [TestCase("ui_continue")] [TestCase("ui_save_ok")] [TestCase("ui_save_error")]
        [TestCase("ui_mission_locked")] [TestCase("ui_workshop")]
        public void EveryRequestedHookMatchesTheOriginalCatalogue(string id)
        {
            var asset=Resources.Load<TextAsset>("NoSpark/H19Presentation/Catalog");Assert.IsNotNull(asset);
            var entry=JsonUtility.FromJson<Catalogue>(asset.text).sprites.Single(x=>x.id==id);
            Assert.AreEqual("EXPLICIT_HOOK_DEPENDENT",entry.binding);Assert.AreEqual("NoSpark/H19Presentation/"+id,entry.resource);
            Assert.Contains(id,H20HookCatalog.Ids);Assert.IsNotNull(Resources.Load<Sprite>(entry.resource));
        }
        [Test] public void SuccessNotificationOccursAfterDurableRepresentationCanBeRead()
        {
            var model=H19DemoFixtures.Profile();int calls=0;
            Action<OperationSave,bool> listener=(save,ok)=>{Assert.AreSame(model,save);Assert.IsTrue(ok);Assert.AreEqual(model.profile.id,data.Store.Read(out _).profile.id);calls++;};
            OperationSaveStore.WriteObserved+=listener;
            try{data.Store.Write(model);Assert.AreEqual(1,calls);Assert.AreEqual(OperationSaveStore.Encode(model),File.ReadAllText(data.Path));}
            finally{OperationSaveStore.WriteObserved-=listener;}
        }
        [Test] public void CorruptUnrecoverablePrimaryEmitsFailureAndKeepsItsBytes()
        {
            File.WriteAllText(data.Path,"{interrupted");bool? success=null;int calls=0;
            Action<OperationSave,bool> listener=(save,ok)=>{success=ok;calls++;};OperationSaveStore.WriteObserved+=listener;
            try{Assert.Throws<InvalidDataException>(()=>data.Store.Write(H19DemoFixtures.Profile()));Assert.AreEqual(false,success);Assert.AreEqual(1,calls);Assert.AreEqual("{interrupted",File.ReadAllText(data.Path));}
            finally{OperationSaveStore.WriteObserved-=listener;}
        }
        [Test] public void OptionalListenerFailureCannotBreakWriterOrSuppressLaterListeners()
        {
            int calls=0;Action<OperationSave,bool> bad=(save,ok)=>throw new InvalidOperationException("presentation fixture");Action<OperationSave,bool> good=(save,ok)=>calls++;
            OperationSaveStore.WriteObserved+=bad;OperationSaveStore.WriteObserved+=good;
            try{Assert.DoesNotThrow(()=>data.Store.Write(H19DemoFixtures.Profile()));Assert.AreEqual(1,calls);Assert.IsTrue(data.Store.Read(out _).Validate());}
            finally{OperationSaveStore.WriteObserved-=bad;OperationSaveStore.WriteObserved-=good;}
        }
        [Test] public void UnsupportedWarningsAreExplicitAndNeverPromotedToProgressCues()
        {
            Assert.IsNotEmpty(H20HookCatalog.UnavailableReason("nido_alert"));Assert.IsNotEmpty(H20HookCatalog.UnavailableReason("brote_alert"));
            Assert.IsNull(H20HookCatalog.UnavailableReason("podador_alert"));Assert.IsNull(H20Snapshot.ActorWarning(null));
            Assert.AreEqual(14,H20HookCatalog.Ids.Distinct().Count());
        }
        [Test] public void ResourceLoaderFailurePreservesNativeFallbackAndNeverWrites()
        {
            data.Store.Write(H19DemoFixtures.Profile());byte[] before=File.ReadAllBytes(data.Path);var go=new GameObject("H20 resource fixture");
            try{var view=go.AddComponent<H20Feedback>();view.Loader=_=>throw new UnityException("missing optional resource");Assert.IsNull(view.Sprite("ui_focus"));CollectionAssert.AreEqual(before,File.ReadAllBytes(data.Path));}
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
    }
}
