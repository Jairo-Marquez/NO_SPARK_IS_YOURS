using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class V07PresentationTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator ConfirmedHeatAndReducedTaskAreStateProjections(){
            bool old=SessionState.GetBool("NoSpark.Vinculo.V07",false),reduced=ReviewProfiles.ReducedMotion;R01Host h=null;
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"v07-art-fixture-"+Guid.NewGuid().ToString("N"));
            var d=new SaveData{Content=WorldGraph.FoundryContent};d.Restorations=new[]{StableIds.Lighting,WorldGraph.Air,WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.TesaRepair};d.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts,WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut};d.ClearedSpaces=new[]{WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain};Assert.IsTrue(d.Valid());
            using(var r=new FixtureRepository(profile))r.Commit(d,0);
            try{
                SessionState.SetBool("NoSpark.Vinculo.V07",true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Session.SetPaused(false);
                ReviewProfiles.ReducedMotion=true;h.Presentation.Tick(0);Assert.AreEqual(8,h.Presentation.NarrativeTaskFrame);
                for(int i=0;i<12;i++){yield return null;h.Presentation.Tick(.1f);Assert.AreEqual(8,h.Presentation.NarrativeTaskFrame);}
                ReviewProfiles.ReducedMotion=false;var frames=new System.Collections.Generic.HashSet<int>();for(int i=0;i<24;i++){yield return null;h.Presentation.Tick(.1f);frames.Add(h.Presentation.NarrativeTaskFrame);}Assert.Greater(frames.Count,1);
                Assert.IsTrue(h.Session.State.TesaSupportRestored&&h.Session.State.HeatRestored);Assert.AreEqual(1,h.Presentation.TesaCount);Assert.IsTrue(h.Session.TesaText.Contains("Aún"));
                Assert.IsTrue(h.Session.Travel(WorldGraph.FoundryMain));h.SendMessage("Rebuild");h.Presentation.Tick(0);Assert.IsTrue(h.Session.Combat.Completed);Assert.AreEqual(8.2f,h.View.orthographicSize,.01f);
                foreach(var v in h.GetComponentsInChildren<SpriteRenderer>())if(v.name=="V07 · campana")Assert.IsFalse(v.enabled,"A defeated guardian cannot remain visible after projection");
                h.ReleaseForReview();yield return new ExitPlayMode();
            }finally{if(h)h.ReleaseForReview();ReviewProfiles.ReducedMotion=reduced;SessionState.SetBool("NoSpark.Vinculo.V07",old);R01Host.FixtureOverride=null;}
        }
    }
}
