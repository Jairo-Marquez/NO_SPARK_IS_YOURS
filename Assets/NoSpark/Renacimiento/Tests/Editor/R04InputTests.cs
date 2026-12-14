using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using NoSpark.Renacimiento.Persistence;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using Object=UnityEngine.Object;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class R04InputTests : ReviewTestScope
    {
        static IEnumerator Tap(Action<Key?> set,Key key){set(key);for(int i=0;i<5;i++)yield return null;set(null);for(int i=0;i<5;i++)yield return null;yield return new WaitForSecondsRealtime(.25f);}
        static T AtlasState<T>(R04Presentation ui,string member) =>
            (T)typeof(R04Presentation).GetField(member,System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .GetValue(ui);

        static IEnumerator PadFrames(int frames=6)
        {
            for (int i=0;i<frames;i++) yield return null;
        }

        [TestCase(false, "<Keyboard>/w", "<Keyboard>/upArrow")]
        [TestCase(true, "<Keyboard>/upArrow", "<Keyboard>/w")]
        public void MovementOptionKeepsOnlyItsSelectedKeyboardBinding(bool arrows,string selected,string alternate)
        {
            bool previous=ReviewProfiles.ArrowMovement;
            try
            {
                ReviewProfiles.ArrowMovement=arrows;
                using var input=new ExclusiveInput();
                var paths=System.Linq.Enumerable.Select(input.Map.FindAction("Move",throwIfNotFound:true).bindings,
                    binding=>binding.effectivePath);
                Assert.That(paths,Has.Member(selected));
                Assert.That(paths,Has.No.Member(alternate));
                Assert.That(paths,Has.Member("<Gamepad>/leftStick"));
            }
            finally
            {
                ReviewProfiles.ArrowMovement=previous;
            }
        }

        [UnityTest] public IEnumerator ArchiveAtlasUsesGamepadZoomPanCenterAndTerritoryWithoutWritingProgress()
        {
            const string preview="NoSpark.Fundicion.Expedition.C08Atlas";
            const string coverName="TRAMA · cobertura ambiental";
            bool original=SessionState.GetBool(preview,false);
            string fixture=Path.Combine(FixtureRepository.AllowedRoot,"atlas-"+Guid.NewGuid().ToString("N"));
            using (var repo=new FixtureRepository(fixture))
                repo.Commit(FoundryExpeditionReview.InitialSnapshot(true),0);
            R01Host.FixtureOverride=fixture;
            SessionState.SetBool(preview,true);
            EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);
            yield return new EnterPlayMode(false);
            var prior=InputSystem.settings;
            var settings=Object.Instantiate(prior);
            settings.hideFlags=HideFlags.HideAndDontSave;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings=settings;
            var pad=InputSystem.AddDevice<Gamepad>();
            GamepadState state=default;
            Action feed=()=>{if(InputState.currentUpdateType==InputUpdateType.Dynamic) InputSystem.QueueStateEvent(pad,state);};
            InputSystem.onBeforeUpdate+=feed;
            R01Host host=null;
            try
            {
                double end=EditorApplication.timeSinceStartup+40;
                while (((host=Object.FindAnyObjectByType<R01Host>())==null||!host.Ready)&&EditorApplication.timeSinceStartup<end)
                    yield return null;
                Assert.IsTrue(host && host.Ready,host?host.Error:"Falta host");
                Assert.IsTrue(host.Session.ArchiveRun && FoundryExpeditionReview.RoomPlanSelected);
                host.Input.Map.devices=new InputDevice[]{pad};
                var ui=host.Presentation;
                var s=host.Session;
                var position=s.Combat.Player.Position;
                long revision=s.State.Revision;
                var discovery=(string[])s.State.DiscoveredSpaces.Clone();
                yield return PadFrames();
                state=new GamepadState().WithButton(GamepadButton.Select);
                yield return PadFrames();
                Assert.IsTrue(ui.Modal);
                state=default;
                yield return PadFrames();
                int level=AtlasState<int>(ui,"atlasZoom");
                var center=AtlasState<Vector2>(ui,"atlasCenter");
                state=new GamepadState().WithButton(GamepadButton.RightShoulder);
                yield return PadFrames();
                Assert.AreEqual(level+1,AtlasState<int>(ui,"atlasZoom"));
                state=new GamepadState{leftStick=Vector2.right};
                yield return new WaitForSecondsRealtime(.18f);
                Assert.Greater(AtlasState<Vector2>(ui,"atlasCenter").x,center.x+.02f);
                state=new GamepadState().WithButton(GamepadButton.North);
                yield return PadFrames();
                Assert.AreEqual(level,AtlasState<int>(ui,"atlasZoom"));
                var centered=AtlasState<Vector2>(ui,"atlasCenter");
                // The 100% position is measured in atlas cells. Bank uses the 19 x 9 ordinary footprint.
                Assert.That(centered.x,Is.EqualTo(.73f*position.x/19f).Within(.001f));
                Assert.That(centered.y,Is.EqualTo(1f-.65f*position.y/9f).Within(.001f));
                state=new GamepadState().WithButton(GamepadButton.West);
                yield return PadFrames();
                Assert.IsTrue(AtlasState<bool>(ui,"planWorld"));
                Assert.That(host.Input.Map.FindAction("InteractOrTransfer").IsPressed(),Is.True);
                var selectedZone=AtlasState<object>(ui,"focusedZone");
                Assert.IsNotNull(selectedZone);
                var worldCenter=AtlasState<Vector2>(ui,"worldOffset");
                state=new GamepadState{leftStick=Vector2.right};
                yield return new WaitForSecondsRealtime(.18f);
                Assert.That(AtlasState<Vector2>(ui,"worldOffset").x,Is.GreaterThan(worldCenter.x+1f));
                state=new GamepadState().WithButton(GamepadButton.South);
                yield return PadFrames();
                // Confirm centers the highlighted zone. View or X returns to the sector.
                Assert.IsTrue(AtlasState<bool>(ui,"planWorld"));
                Assert.That(AtlasState<object>(ui,"focusedZone"),Is.SameAs(selectedZone));
                Assert.That(Vector2.Distance(AtlasState<Vector2>(ui,"worldOffset"),worldCenter),Is.LessThan(.01f));
                state=new GamepadState().WithButton(GamepadButton.West);
                yield return PadFrames();
                Assert.IsFalse(AtlasState<bool>(ui,"planWorld"));
                Assert.AreEqual(StableIds.Bank,AtlasState<string>(ui,"atlasRoom"));
                Assert.AreEqual(position,s.Combat.Player.Position);
                Assert.AreEqual(revision,s.State.Revision);
                CollectionAssert.AreEqual(discovery,s.State.DiscoveredSpaces);
                state=new GamepadState().WithButton(GamepadButton.East);
                yield return PadFrames();
                Assert.IsFalse(ui.Modal);
                state=new GamepadState{leftStick=Vector2.right};
                yield return new WaitForSecondsRealtime(.24f);
                Assert.That(s.Combat.Player.Position.x,Is.GreaterThan(position.x+.25f));
                state=default;
                yield return PadFrames();
                string[] objects=Array.ConvertAll(host.GetComponentsInChildren<Transform>(true),part=>part.name);
                CollectionAssert.DoesNotContain(objects,"Mamparo fijo");
                CollectionAssert.DoesNotContain(objects,coverName);
                CollectionAssert.DoesNotContain(objects,"Carro");
                CollectionAssert.DoesNotContain(objects,"Receptor Fuelle");
                CollectionAssert.DoesNotContain(objects,"Rail real del Carro");
                Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);

                state=default;
                Assert.IsTrue(s.Travel(StableIds.Encounter));
                yield return PadFrames();
                var packed=Array.Find(host.GetComponentsInChildren<BoxCollider2D>(),p=>p.name==coverName);
                Assert.IsNotNull(packed);
                var coverCenter=UnityPhysics.ToDomain(packed.bounds.center);
                var physics=new UnityPhysics(null);
                Assert.IsFalse(physics.Visible(coverCenter-new V(1,0),coverCenter+new V(1,0)));
                Assert.IsTrue(physics.SolidEntry(coverCenter-new V(1,0),coverCenter+new V(1,0),.055f).HasValue);
                Assert.Less(physics.Move(coverCenter-new V(1,0),s.Combat.Player.Radius,new V(2,0)).x,coverCenter.x);
                WorldTests.Clear(s);
                Assert.IsTrue(s.Travel(StableIds.Beyond));
                yield return PadFrames();
                Assert.IsNull(Array.Find(host.GetComponentsInChildren<BoxCollider2D>(),p=>p.name==coverName));
                Assert.IsTrue(s.Travel(WorldGraph.Regulator));
                yield return PadFrames();
                Assert.IsFalse(s.State.AirRestored||ui.PanelVisualOpen);
                s.Combat.Player.Position=s.ServicePosition;
                yield return PadFrames();
                long before=s.State.Revision;
                state=new GamepadState().WithButton(GamepadButton.West);
                yield return PadFrames();
                Assert.AreEqual(before+1,s.State.Revision);
                Assert.IsTrue(s.State.AirRestored&&ui.PanelVisualOpen);
                Assert.IsTrue(System.Linq.Enumerable.Any(ui.Audio.AtmosphereEvents,e=>e.clip=="restore_aire"&&e.played));
                Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
            }
            finally
            {
                if(host && host.Input!=null) host.Input.Map.devices=null;
                InputSystem.onBeforeUpdate-=feed;
                InputSystem.RemoveDevice(pad);
                InputSystem.settings=prior;
                Object.Destroy(settings);
                SessionState.SetBool(preview,original);
                R01Host.FixtureOverride=null;
            }
            yield return new ExitPlayMode();
        }

        [Test] public void VentilationAndRouteGatesComposeWithoutALegacyCart()
        {
            var root=new GameObject("Sólidos de expedición");
            try
            {
                var physics=new UnityPhysics(null,root.transform);
                physics.ConfigureVinculo(true);
                physics.SyncVinculo(new VinculoMechanism());
                Assert.IsTrue(physics.PanelSolid && physics.ReturnSolid);
                physics.ExpansionBarrier(true);
                Assert.AreEqual(2,root.transform.childCount);
                Assert.AreEqual(7,root.GetComponentsInChildren<SolidTag>().Length);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static IEnumerator WaitForInputScene<T>(Func<T,bool> ready) where T : MonoBehaviour
        {
            double deadline=EditorApplication.timeSinceStartup+20;
            while (EditorApplication.timeSinceStartup<deadline)
            {
                var instance=Object.FindAnyObjectByType<T>();
                if (instance && ready(instance)) yield break;
                yield return null;
            }
        }

        [UnityTest] public IEnumerator MenuBankNumericKeysPauseAndContinueUseExclusiveInput()
        {
            const string legacyEdition="NoSpark.Fundicion.Expedition.LegacyInputTest";
            bool previousEdition=SessionState.GetBool(legacyEdition,false);
            SessionState.SetBool(legacyEdition,true);
            R01Host.FixtureOverride=null;ReviewProfiles.Direct();EditorSceneManager.OpenScene(R04Menu.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            var prior=InputSystem.settings;var settings=Object.Instantiate(prior);settings.hideFlags=HideFlags.HideAndDontSave;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;InputSystem.settings=settings;
            var keyboard=InputSystem.AddDevice<Keyboard>();KeyboardState keys=default;InputActionMap last=null;
            Action feed=()=>{
                if(InputState.currentUpdateType!=InputUpdateType.Dynamic)return;
                var host=Object.FindAnyObjectByType<R01Host>();
                var menu=Object.FindAnyObjectByType<R04Menu>();
                var map=host?host.Input?.Map:menu?menu.Input?.Map:null;
                if(map!=null&&!ReferenceEquals(last,map)){last=map;map.devices=new InputDevice[]{keyboard};}
                InputSystem.QueueStateEvent(keyboard,keys);
            };
            InputSystem.onBeforeUpdate+=feed;
            Action<Key?> set=k=>keys=k.HasValue?new KeyboardState(k.Value):default;
            try{
                yield return WaitForInputScene<R04Menu>(opened=>opened.Input!=null || opened.Error!="");
                var menu=Object.FindAnyObjectByType<R04Menu>();
                Assert.IsTrue(menu && menu.Input!=null,menu?menu.Error:"Falta R04Menu");
                yield return Tap(set,Key.Enter);yield return Tap(set,Key.Enter);
                yield return WaitForInputScene<R01Host>(running=>running.Ready || running.Error!="");
                var host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host && host.Ready,host?host.Error:"Nueva no cargo R01Host");string profile=host.FixturePath;
                yield return Tap(set,Key.K);Assert.IsTrue(host.Presentation.Modal);
                foreach(var pair in new[]{(Key.Digit1,PulseForm.Original),(Key.Digit2,PulseForm.Fan),(Key.Digit3,PulseForm.Wedge)}){yield return Tap(set,pair.Item1);Assert.AreEqual(pair.Item2,host.Session.Combat.Form);}
                yield return Tap(set,Key.Enter);Assert.IsFalse(host.Presentation.Modal);Assert.IsFalse(host.Session.Paused);
                yield return Tap(set,Key.Escape);yield return Tap(set,Key.DownArrow);yield return Tap(set,Key.Enter);
                yield return WaitForInputScene<R04Menu>(opened=>opened.Input!=null || opened.Error!="");
                menu=Object.FindAnyObjectByType<R04Menu>();
                Assert.IsTrue(menu && menu.Input!=null,menu?menu.Error:"Falta R04Menu tras volver");
                Assert.IsNull(Object.FindAnyObjectByType<R01Host>());
                yield return Tap(set,Key.DownArrow);yield return Tap(set,Key.Enter);
                yield return WaitForInputScene<R01Host>(running=>running.Ready || running.Error!="");
                host=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(host && host.Ready,host?host.Error:"Continuar no cargo R01Host");Assert.AreEqual(profile,host.FixturePath);Assert.AreEqual(PulseForm.Wedge,host.Session.Combat.Form);Assert.IsFalse(R01Host.HistoricalPresent());
                File.WriteAllText(ReviewTestScope.EvidenceFile("entrada-corregida.json"),"{\"passed\":true,\"mode\":\"Virtual keyboard through exclusive input map; not human gameplay\",\"menuNew\":true,\"numericForms\":true,\"bankConfirm\":true,\"pauseReturn\":true,\"continue\":true}");
            }finally{
                SessionState.SetBool(legacyEdition,previousEdition);
                if(last!=null&&last.enabled)last.devices=null;
                InputSystem.onBeforeUpdate-=feed;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings=prior;
                Object.Destroy(settings);
            }
            yield return new ExitPlayMode();ReviewProfiles.Direct();
        }
    }
}
