using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerCinematicIntegrationTests : ReviewTestScope
    {
        const string ResourcePath = "NoSpark/Renacimiento/RenacerR08C/cinematica";
        const string EnhancedPath = "NoSpark/Renacimiento/RenacerR08C/cinematica-hd";
        static readonly Type Presenter = typeof(ExclusiveInput).Assembly.GetType("NoSpark.Renacimiento.Unity.RenacerPrologue", true);
        static readonly string[] Approved = {
            "01-mundo-original", "02-fractura-civilizacion", "03-manifestacion-criatura",
            "04-nacimiento-espiritu", "05-luz-insuficiente", "06-destruccion-mundo",
            "07-miga-superviviente", "08-encuentro-refugio", "09-espiritu-guia",
            "10-huida-portal", "11-revelacion-trama"
        };

        [Test]
        public void ApprovedCutHasElevenOrderedTexturesAndCaptions()
        {
            var cut = ((string Key, string Caption, float Duration)[])Presenter
                .GetField("Cut", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            CollectionAssert.AreEqual(Approved, cut.Select(plate => plate.Key));
            CollectionAssert.AreEquivalent(Approved, Resources.LoadAll<Texture2D>(ResourcePath).Select(texture => texture.name));
            CollectionAssert.AreEquivalent(Approved, Resources.LoadAll<Texture2D>(EnhancedPath).Select(texture => texture.name));
            Assert.AreEqual(Approved.Length, cut.Select(plate => plate.Caption).Distinct().Count());
            CollectionAssert.AreEqual(new[] {4.5f,5.2f,4.7f,4.8f,4.4f,4.4f,4.5f,4.7f,4.3f,4.7f,5.7f},
                cut.Select(plate => plate.Duration));
            foreach (var plate in cut)
            {
                Assert.That(plate.Caption, Is.Not.Empty);
                Assert.That(plate.Duration, Is.GreaterThan(1.15f));
                var original = Resources.Load<Texture2D>(ResourcePath + "/" + plate.Key);
                var texture = Resources.Load<Texture2D>(EnhancedPath + "/" + plate.Key);
                Assert.IsTrue(texture, plate.Key);
                Assert.AreNotSame(original, texture);
                int width = plate.Key == Approved[2] || plate.Key == Approved[8] ? 1671 : 1672;
                Assert.That((texture.width, texture.height, texture.mipmapCount), Is.EqualTo((width, 941, 1)), plate.Key);
                var path = AssetDatabase.GetAssetPath(texture);
                Assert.That(AssetImporter.GetAtPath(path), Is.InstanceOf<TextureImporter>());
                Assert.That(((TextureImporter)AssetImporter.GetAtPath(path)).textureCompression,
                    Is.EqualTo(TextureImporterCompression.Uncompressed), plate.Key);
            }
        }

        [Test]
        public void CinematicUsesItsOwnStereoScoreForTheFullAutomaticCut()
        {
            var score = Resources.Load<AudioClip>("NoSpark/Renacimiento/RenacerR08C/audio/cinematic-hd");
            var chase = Resources.Load<AudioClip>("NoSpark/Renacimiento/RenacerR08C/audio/chase-rhythm");
            Assert.IsTrue(score && chase);
            Assert.AreNotSame(score,chase);
            Assert.That(score.channels,Is.EqualTo(2));
            Assert.That(score.length,Is.InRange(52f,55f));
        }

        [UnityTest]
        public IEnumerator VirtualGamepadAdvancesPausesResumesAndExitsTheCut()
        {
            string product = PlayerSettings.productName;
            PlayerSettings.productName = FoundryExpeditionReview.RenacerR08CProduct;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                yield return new EnterPlayMode(false);
                Assert.IsTrue(FoundryExpeditionReview.RenacerR08CSelected);
                var camera = new GameObject("Cámara de prueba de montaje").AddComponent<Camera>();
                camera.gameObject.AddComponent<AudioListener>();
                var prior = InputSystem.settings;
                var settings = Object.Instantiate(prior);
                settings.hideFlags = HideFlags.HideAndDontSave;
                settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings = settings;
                var pad = InputSystem.AddDevice<Gamepad>();
                using var input = new ExclusiveInput();
                input.Map.devices = new InputDevice[] { pad };
                object presenter = null;
                try
                {
                    int completed = 0, exited = 0;
                    presenter = Activator.CreateInstance(Presenter, camera, input, null, true,
                        (Action)(() => completed++), (Action)(() => exited++));
                    var update = (Action)Presenter.GetMethod("Update").CreateDelegate(typeof(Action), presenter);
                    var panel = Field("panel");
                    var beat = Field("beat");
                    var paused = Field("paused");
                    Assert.That(panel.GetValue(presenter), Is.EqualTo(0));

                    void Tap(GamepadButton button, Func<bool> pressed)
                    {
                        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
                        InputSystem.Update();
                        Assert.IsTrue(pressed(), $"No se recibió {button} desde el mando virtual.");
                        update();
                        InputSystem.QueueStateEvent(pad, default(GamepadState));
                        InputSystem.Update();
                    }

                    beat.SetValue(presenter, 1.2f);
                    Tap(GamepadButton.South, () => input.UIConfirm);
                    Assert.That(panel.GetValue(presenter), Is.EqualTo(1));
                    Tap(GamepadButton.Start, () => input.Pause);
                    Assert.That(paused.GetValue(presenter), Is.True);
                    float held = (float)beat.GetValue(presenter);
                    update();
                    Assert.That(beat.GetValue(presenter), Is.EqualTo(held));
                    Tap(GamepadButton.Start, () => input.Pause);
                    Assert.That(paused.GetValue(presenter), Is.False);
                    Tap(GamepadButton.Start, () => input.Pause);
                    Tap(GamepadButton.DpadDown, () => input.UINext);
                    yield return new WaitForSecondsRealtime(.22f);
                    Tap(GamepadButton.South, () => input.UIConfirm);
                    Assert.That(exited, Is.EqualTo(1));
                    Assert.That(completed, Is.Zero);
                }
                finally
                {
                    if (presenter != null) Presenter.GetMethod("Dispose").Invoke(presenter, null);
                    InputSystem.RemoveDevice(pad);
                    InputSystem.settings = prior;
                    Object.Destroy(settings);
                    Object.Destroy(camera.gameObject);
                }
                yield return new ExitPlayMode();
            }
            finally
            {
                PlayerSettings.productName = product;
            }
        }

        [UnityTest]
        public IEnumerator FirstRubbleBecomesNonSolidAndRetryRestoresItsCollidersAndArt()
        {
            string previousProduct = PlayerSettings.productName;
            PlayerSettings.productName = FoundryExpeditionReview.RenacerR08CProduct;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                yield return new EnterPlayMode(false);
                var camera = new GameObject("Cámara de prueba de escombros").AddComponent<Camera>();
                camera.gameObject.AddComponent<AudioListener>();
                using var input = new ExclusiveInput();
                var presenter = Activator.CreateInstance(Presenter,camera,input,null,false,(Action)(() => {}),(Action)(() => {}));
                try
                {
                    var step = (Action<float>)Presenter.GetMethod("Step").CreateDelegate(typeof(Action<float>),presenter);
                    var move = Field("move");
                    var root = (Transform)Field("root").GetValue(presenter);
                    var walls = root.GetComponentsInChildren<BoxCollider2D>();
                    var first = walls.Single(w => w.transform.position.x==16);
                    var second = walls.Single(w => w.transform.position.x==34);
                    var paving = root.GetComponentsInChildren<SpriteRenderer>().Where(s => s.name=="Pavimento tras el impacto").ToArray();
                    Assert.That(paving.Length, Is.EqualTo(8));
                    Assert.IsTrue(first.enabled && second.enabled && paving.All(p=>!p.enabled));
                    move.SetValue(presenter, new V(1,.58f));
                    for (int tick=0;tick<600 && first.enabled;tick++) step(.02f);
                    Assert.IsFalse(first.enabled, "La criatura cruza el primer obstáculo.");
                    Assert.IsTrue(second.enabled, "Un obstáculo por delante conserva su colisión.");
                    Assert.That(paving.Count(p=>p.enabled),Is.EqualTo(2));
                    Presenter.GetMethod("ResetEscape",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(presenter,null);
                    Assert.IsTrue(first.enabled && second.enabled && paving.All(p=>!p.enabled));
                }
                finally
                {
                    Presenter.GetMethod("Dispose").Invoke(presenter,null);
                    Object.Destroy(camera.gameObject);
                }
                yield return new ExitPlayMode();
            }
            finally { PlayerSettings.productName = previousProduct; }
        }

        [Test]
        public void GuideKeepsAheadOfTheFasterMigaAndWaitsWithinSight()
        {
            var type = typeof(ExclusiveInput).Assembly.GetType("NoSpark.Renacimiento.Unity.RenacerSpirit", true);
            var guide = Activator.CreateInstance(type, true);
            type.GetMethod("Reset").Invoke(guide,new object[]{6.25f});
            var fly = (Func<float,float,float,bool>)type.GetMethod("GuideChase").CreateDelegate(typeof(Func<float,float,float,bool>),guide);
            var position = (Func<Vector2>)type.GetProperty("Position").GetMethod.CreateDelegate(typeof(Func<Vector2>),guide);
            float miga = 3.8f;
            for (int i=0;i<960 && miga<95f;i++)
            {
                float speed = i is >= 360 and < 440 ? 0f : 5.8f;
                miga += speed*.02f;
                float previous = position().x;
                fly(miga,speed,.02f);
                Assert.That(position().x-previous, Is.InRange(0,.221f));
                Assert.That(position().x-miga, Is.InRange(1.6f,6.51f));
            }
            Assert.That(miga, Is.GreaterThan(94f));
        }

        static FieldInfo Field(string name) => Presenter.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
    }
}
