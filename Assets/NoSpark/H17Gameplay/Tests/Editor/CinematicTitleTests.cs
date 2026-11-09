using NUnit.Framework;
using UnityEngine;
using UnityEditor;

namespace NoSpark.H17Gameplay.Tests
{
    public sealed class CinematicTitleTests
    {
        [Test] public void TitleArtAndAudioAreRuntimeResources()
        {
            foreach(var id in new[]{"city_background","cinematic_logo","mist","spark_glow","button_normal","button_selected","button_hover","button_pressed","button_disabled"})
                Assert.IsNotNull(Resources.Load<Texture2D>("NoSpark/CinematicMenu/"+id),id);
            foreach(var id in new[]{"amb_city_dormant","ui_focus","ui_accept","ui_back"})
                Assert.IsNotNull(Resources.Load<AudioClip>("NoSpark/CinematicMenu/"+id),id);
        }
        [Test] public void MenuUsesExistingH17EntryScene()
        {
            Assert.AreEqual("Assets/NoSpark/H17Gameplay/Scenes/NoSpark_H17_Inicio.unity",AlphaState.StartScene);
            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<SceneAsset>(AlphaState.StartScene));
            Assert.IsTrue(AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/NoSpark/H17Gameplay/Runtime/CinematicTitleView.cs"));
        }
    }
}
