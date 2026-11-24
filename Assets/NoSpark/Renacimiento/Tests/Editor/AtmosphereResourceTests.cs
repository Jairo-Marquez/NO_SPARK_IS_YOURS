using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class AtmosphereResourceTests:ReviewTestScope
    {
        [Test] public void LoadSourcesAndExplicitSelection()
        {
            var paths=AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/NoSpark/Renacimiento/Resources/NoSpark/Renacimiento/AtmosphereT064"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();Assert.AreEqual(66,paths.Length);
            foreach(string p in paths){var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(p);Assert.IsNotNull(clip);Assert.AreEqual(24000,clip.frequency);Assert.AreEqual(1,clip.channels);Assert.Greater(clip.samples,0);}
            foreach(string id in new[]{"patio","lavadero","fundicion","vivero_seco","vivero_riego","embalse","campana","bomba"})Assert.IsNotNull(Resources.Load<AudioClip>("NoSpark/Renacimiento/AtmosphereT064/mus_"+id));
            var texture=Resources.Load<Texture2D>("NoSpark/Renacimiento/AtmosphereT064/vfx");Assert.IsNotNull(texture);Assert.AreEqual(320,texture.width);Assert.AreEqual(32,texture.height);Assert.AreEqual(FilterMode.Point,texture.filterMode);
            var launcher=Type.GetType("NoSpark.Renacimiento.Editor.AtmosphereLauncher, NoSpark.Renacimiento.Editor");Assert.IsNotNull(launcher);launcher.GetMethod("Open").Invoke(null,null);Assert.IsTrue(AtmosphereReview.Selected&&ActorReview.Selected&&DistrictReview.Selected&&PatioReview.Selected&&ExpansionReview.Selected);
            Assert.IsTrue(SessionState.GetString(ReviewStorageBootstrap.RootKey,"").Contains("trama-expansion-editor-atmosphere-"));var old=Type.GetType("NoSpark.Renacimiento.Editor.R04Launcher, NoSpark.Renacimiento.Editor");old.GetMethod("PrepareNew").Invoke(null,null);Assert.IsFalse(AtmosphereReview.Selected||ActorReview.Selected||DistrictReview.Selected||ExpansionReview.Selected);
        }
    }
}
