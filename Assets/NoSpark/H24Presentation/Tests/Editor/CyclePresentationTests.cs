using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using NoSpark.StageA;
using NoSpark.Operation;
using NoSpark.H21Gameplay;
using NoSpark.H21Presentation;
using NoSpark.H21Audio;
using NoSpark.H18Audio;
using NoSpark.H22Presentation;
using NoSpark.H23Presentation;
namespace NoSpark.H24Presentation.Tests
{
    public sealed class CyclePresentationTests
    {
        static H21PresentationSnapshot Sample(string id="contract.reserva_minima",string cue="",bool reward=false)=>
            new H21PresentationSnapshot("contract",id,"fundicion","combat","Objetivo real",2,2,"none",reward,false,true,false,cue);
        static void Raise(H21Experience source,H21PresentationSnapshot state)
        {
            // Reflection only in tests to drive the REAL public event. Never shipping a mirror DTO.
            var field=typeof(H21Experience).GetField("SnapshotChanged",BindingFlags.Instance|BindingFlags.NonPublic);
            Assert.That(field,Is.Not.Null,"Update fixture if authoritative event implementation changes.");
            ((Action<H21PresentationSnapshot>)field.GetValue(source))?.Invoke(state);
        }
        static H21Experience Source(out GameObject go)
        {go=new GameObject("H21 actual API fixture");return go.AddComponent<H21Experience>();}
        // EditMode does not guarantee normal MonoBehaviour lifecycle dispatch on these
        // runtime-only components. Invoke the real callbacks to test their logic.
        // PlayMode still has to verify automatic runtime dispatch separately.
        static void InvokeLifecycle(MonoBehaviour component,string callback)
        {
            var method=component.GetType().GetMethod(callback,BindingFlags.Instance|BindingFlags.NonPublic);
            Assert.That(method,Is.Not.Null,"Expected real lifecycle callback: "+callback);
            method.Invoke(component,null);
        }
        [Test] public void InitialReadNeverReplaysTransientCue()
        {
            var source=Source(out var go);var binding=new H21SnapshotBinding();int cues=0;
            try
            {
                typeof(H21Experience).GetField("current",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(source,Sample(cue:"h21.contract.complete"));
                binding.TransientCue+=_=>cues++;binding.Bind(source);
                Assert.That(binding.Current.progress,Is.EqualTo(2));Assert.That(cues,Is.Zero);
            }finally{binding.Dispose();UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void DoubleBindIsOneListenerAndDisposeRemovesIt()
        {
            var source=Source(out var go);var binding=new H21SnapshotBinding();int cues=0;
            try
            {binding.TransientCue+=_=>cues++;binding.Bind(source);binding.Bind(source);Raise(source,Sample(cue:"h21.contract.progress"));
             Assert.That(cues,Is.EqualTo(1));binding.Dispose();Raise(source,Sample(cue:"h21.contract.progress"));Assert.That(cues,Is.EqualTo(1));}
            finally{binding.Dispose();UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void SwitchingSourceUnsubscribesPrevious()
        {
            var a=Source(out var ga);var b=Source(out var gb);var binding=new H21SnapshotBinding();int cues=0;
            try{binding.TransientCue+=_=>cues++;binding.Bind(a);binding.Bind(b);Raise(a,Sample(cue:"h21.contract.progress"));
                Assert.That(cues,Is.Zero);Raise(b,Sample(cue:"h21.contract.progress"));Assert.That(cues,Is.EqualTo(1));}
            finally{binding.Dispose();UnityEngine.Object.DestroyImmediate(ga);UnityEngine.Object.DestroyImmediate(gb);}
        }
        [Test] public void AdapterDisableAndReenableDoNotDuplicate()
        {
            var source=Source(out var go);var adapter=go.AddComponent<H21PresentationAdapter>();int cues=0;
            try{adapter.TransientCue+=_=>cues++;adapter.Bind(source);
                InvokeLifecycle(adapter,"OnEnable");
                adapter.enabled=false;InvokeLifecycle(adapter,"OnDisable");Raise(source,Sample(cue:"h21.contract.progress"));
                Assert.That(cues,Is.Zero);
                adapter.enabled=true;InvokeLifecycle(adapter,"OnEnable");Raise(source,Sample(cue:"h21.contract.progress"));
                Assert.That(cues,Is.EqualTo(1));}
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void FullCounterDoesNotConfirmReward()
        {
            var source=Source(out var go);var binding=new H21SnapshotBinding();
            try{binding.Bind(source);Raise(source,Sample());Assert.That(binding.Current.firstRewardConfirmed,Is.False);
                Assert.That(binding.Current.phaseId,Is.EqualTo("combat"));}
            finally{binding.Dispose();UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void DestroyedSourceCanBeDisposed()
        {var source=Source(out var go);var binding=new H21SnapshotBinding();binding.Bind(source);UnityEngine.Object.DestroyImmediate(go);Assert.DoesNotThrow(()=>binding.Dispose());}
        [Test] public void CoordinatorSubscribesToRealReservedSlotAndUnsubscribes()
        {
            var source=Source(out var go);
            var coordinator=go.AddComponent<H24PresentationCoordinator>();
            InvokeLifecycle(coordinator,"OnEnable");
            var eventField=typeof(H21Experience).GetField("DrawPresentationCard",BindingFlags.Instance|BindingFlags.NonPublic);
            Assert.That(eventField,Is.Not.Null);
            try
            {
                var listeners=(Action<Rect,H21PresentationSnapshot>)eventField.GetValue(source);
                Assert.That(listeners,Is.Not.Null);
                Assert.That(listeners.GetInvocationList().Length,Is.EqualTo(1));
                coordinator.enabled=false;InvokeLifecycle(coordinator,"OnDisable");
                Assert.That(eventField.GetValue(source),Is.Null);
                coordinator.enabled=true;InvokeLifecycle(coordinator,"OnEnable");
                listeners=(Action<Rect,H21PresentationSnapshot>)eventField.GetValue(source);
                Assert.That(listeners.GetInvocationList().Length,Is.EqualTo(1));
            }
            finally{UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void RealH18HostRegistersExactlyKnownOptionalCues()
        {
            var go=new GameObject("H18 existing host fixture");
            var host=go.AddComponent<H18AudioPresenter>();
            var bridge=new H21OptionalAudioBridge();
            try
            {
                if(!host.isActiveAndEnabled)Assert.Ignore("Another H18AudioPresenter singleton is already active in the test scene.");
                bridge.BindHost(host);
                Assert.That(bridge.RegisteredCount,Is.EqualTo(6));
                Assert.That(bridge.TryDeliver("h24.fake"),Is.False);
                host.SetMuted(true);
                Assert.That(bridge.TryDeliver("h21.research.clue"),Is.False);
                bridge.Clear();
                Assert.That(bridge.RegisteredCount,Is.Zero);
            }
            finally{bridge.Clear();UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void MissingAudioHostOrUnknownCueFailsClosed()
        {var bridge=new H21OptionalAudioBridge();Assert.That(bridge.TryDeliver("h21.contract.complete"),Is.False);
         Assert.That(H21CueAssets.Resolve("h24.invented.reward"),Is.Null);bridge.Clear();Assert.That(bridge.Configured,Is.False);}
        [Test] public void MutedHostDoesNotInvokeOptionalDelegate()
        {
            var go=new GameObject("Host bridge fixture");var host=go.AddComponent<H18AudioPresenter>();var bridge=new H21OptionalAudioBridge();int requests=0;
            try{host.SetMuted(true);bridge.Configure(host,(id,clip)=>{requests++;return true;});
                Assert.That(bridge.TryDeliver("h21.contract.progress"),Is.False);Assert.That(requests,Is.Zero);
                bridge.Clear();Assert.That(bridge.Configured,Is.False);}
            finally{bridge.Clear();UnityEngine.Object.DestroyImmediate(go);}
        }
        [Test] public void UnknownResourcesHaveTextFallback()
        {Assert.That(H21ReadableCard.Sprite("NoSpark/does_not_exist"),Is.Null);Assert.That(H22PresentationAdapter.Find("contract.fake"),Is.Null);Assert.That(H23PresentationAdapter.Find("protocol.fake"),Is.Null);}
        [Test] public void CampaignSummaryShowsOnlyConfirmedRestorations()
        {
            var profile=new CampaignProfile{foundryRestored=true,archiveRestored=true,quietudDefeated=true};
            var text=H24CampaignSummary.Build(profile);
            Assert.That(text,Does.Contain("Fundición: restaurado"));
            Assert.That(text,Does.Contain("Embalse: pendiente"));
            Assert.That(text,Does.Contain("Elección final aún sin confirmar"));
            profile.ending=EndingChoice.Conservation;
            text=H24CampaignSummary.Build(profile);
            Assert.That(text,Does.Contain("Corazón: restaurado"));
            Assert.That(text,Does.Contain("Final registrado: Conservación"));
        }
        [Test] public void UnconfirmedFinalNeverChoosesAnEpilogue()
        {
            var p=new CampaignProfile{ending=EndingChoice.Circulation,quietudDefeated=false};
            Assert.That(H24CampaignView.EndingResource(p),Is.Null);
            p.quietudDefeated=true;p.ending=EndingChoice.None;Assert.That(H24CampaignView.EndingResource(p),Is.Null);
        }
        [Test] public void TwoFinalsAreDistinctAndReadOnly()
        {
            var p=new CampaignProfile{quietudDefeated=true,ending=EndingChoice.Circulation};
            string a=H24CampaignView.EndingResource(p);Assert.That(p.ending,Is.EqualTo(EndingChoice.Circulation));
            p.ending=EndingChoice.Conservation;string b=H24CampaignView.EndingResource(p);
            Assert.That(a,Is.Not.EqualTo(b));Assert.That(Resources.Load<Sprite>(a),Is.Not.Null);Assert.That(Resources.Load<Sprite>(b),Is.Not.Null);
        }
        [Test] public void ServicesDoNotCrossRestore()
        {
            var p=new CampaignProfile{foundryRestored=true};Assert.That(H24CampaignView.Restored(p,CampaignOperation.Foundry),Is.True);
            Assert.That(H24CampaignView.Restored(p,CampaignOperation.Vivero),Is.False);Assert.That(H24CampaignView.Restored(p,CampaignOperation.Heart),Is.False);
        }
        [Test] public void InvalidSlotIsRejected()
        {Assert.That(H21ReadableCard.ValidRect(new Rect(float.NaN,0,400,200)),Is.False);
         Assert.That(H21ReadableCard.ValidRect(new Rect(0,0,-1,200)),Is.False);Assert.That(H21ReadableCard.ValidRect(new Rect(0,0,300,200)),Is.True);}
        [TestCase("research.vivero.02")][TestCase("research.fundicion.02")][TestCase("research.embalse.02")][TestCase("research.archivo.02")]
        [TestCase("contract.reserva_minima")][TestCase("contract.dos_ritmos")][TestCase("contract.guardiana_taller")][TestCase("contract.rutas_cruzadas")][TestCase("protocol.cruce")]
        public void H22AssetsResolve(string id)
        {var e=H22PresentationAdapter.Find(id);Assert.That(e,Is.Not.Null);Assert.That(Resources.Load<Sprite>(e.icon),Is.Not.Null);Assert.That(Resources.Load<Sprite>(e.panel),Is.Not.Null);}
        [TestCase("contract.semilla_viajera")][TestCase("contract.eco_prestado")][TestCase("contract.piezas_comunes")][TestCase("contract.ciudad_responde")]
        [TestCase("protocol.reparacion")][TestCase("protocol.resonancia")]
        public void H23AssetsResolve(string id)
        {var e=H23PresentationAdapter.Find(id);Assert.That(e,Is.Not.Null);Assert.That(Resources.Load<Sprite>(e.icon),Is.Not.Null);Assert.That(Resources.Load<Sprite>(e.panel),Is.Not.Null);}
    }
}
