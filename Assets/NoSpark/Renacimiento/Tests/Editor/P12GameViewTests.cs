using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NoSpark.Renacimiento.Persistence;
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
    public sealed partial class P12GameViewTests : ReviewTestScope
    {
        const string Preview = "NoSpark.Fundicion.Expedition.C08Atlas";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [UnityTest] public IEnumerator PartialAtlasAt1280() => Run(false,1280,720);
        [UnityTest] public IEnumerator CompleteAtlasAt1600() => Run(true,1600,900);

        static IEnumerator Run(bool full,int width,int height)
        {
            Assert.That(Application.isBatchMode, Is.False);
            bool baseline=Environment.GetEnvironmentVariable("NOSPARK_P12_BASELINE")=="1";
            string tag=(baseline?"antes-":"despues-")+(full?"completo":"parcial");
            bool oldPreview=SessionState.GetBool(Preview,false), oldReduced=ReviewProfiles.ReducedMotion;
            R01Host host=null;
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"Profiles",tag);
            var seed=full ? CompleteSeed() : P11SectorTests.BankWithSupport();
            Assert.That(seed.Valid(), Is.True);
            using (var repo=new FixtureRepository(profile)) repo.Commit(seed,0);
            using var game=new GameViewScope(width,height);
            using var devices=new InputScope();
            try
            {
                SessionState.SetBool(Preview,true);
                R01Host.FixtureOverride=profile;
                EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                game.Focus();
                yield return Until(()=>(host=Object.FindAnyObjectByType<R01Host>()) && host.Ready &&
                    Screen.width==width && Screen.height==height,"Official graphical Game View",35);
                devices.Attach(host);
                host.ResumeFromUI();
                ReviewProfiles.ReducedMotion=full;
                var s=host.Session;
                var p=host.Presentation;
                Assert.That(s.State.Temporary.Space, Is.EqualTo(StableIds.Bank));
                Assert.That(s.State.Schema, Is.EqualTo(2));
                yield return Snapshot(game,tag+"-hud");
                long revision=s.State.Revision;

                devices.Keys(Key.M);
                yield return Until(()=>Open(p) && !World(p),"First M: local");
                long ticks=s.Tick;
                devices.Keys();
                yield return Snapshot(game,tag+"-sector");
                devices.Keys(baseline?Key.Tab:Key.M);
                yield return Until(()=>Open(p) && World(p),"Overview");
                if (!baseline) AssertSectorProjection(p,s,full);
                devices.Keys();
                yield return Snapshot(game,tag+"-trama");
                devices.Keys(baseline?Key.Tab:Key.M);
                yield return Until(()=>Open(p) && !World(p),"Return to current sector");
                devices.Keys();
                yield return Snapshot(game,tag+"-sector-regreso");
                Assert.That(s.State.Revision, Is.EqualTo(revision));
                Assert.That(s.Paused, Is.True);
                Assert.That(s.Tick, Is.EqualTo(ticks));
                devices.Keys(Key.Escape);
                yield return Until(()=>!Open(p) && !s.Paused,"Escape resumes gameplay");
                devices.Keys();
                yield return Snapshot(game,tag+"-hud-regreso");
                if (!baseline)
                {
                    if (full)
                    {
                        yield return ExercisePad(host,devices);
                        yield return ExercisePointer(host,game,devices);
                    }
                    else
                    {
                        yield return RecordCycle(host,game,devices);
                        yield return ExerciseKeyboardAndTravel(host,game,devices);
                        host=Object.FindAnyObjectByType<R01Host>();
                        revision=host.Session.State.Revision;
                    }
                }
                TestContext.WriteLine($"P12_PROFILE {profile} {revision}");
                host.ReleaseForReview();
                host=null;
                using var recheck=new FixtureRepository(profile);
                Assert.That(recheck.Load().Revision, Is.EqualTo(revision));
            }
            finally
            {
                if(!host) host=Object.FindAnyObjectByType<R01Host>();
                if(host) host.ReleaseForReview();
                R01Host.FixtureOverride=null;
                SessionState.SetBool(Preview,oldPreview);
                ReviewProfiles.ReducedMotion=oldReduced;
            }
            yield return new ExitPlayMode();
        }

        static void AssertSectorProjection(R04Presentation view,GameSession session,bool full)
        {
            var plans=(Array)typeof(R04Presentation).GetMethod("DiscoveredPlans",Private)
                .Invoke(view,new object[]{session});
            var names=plans.Cast<object>().Select(plan=>(string)plan.GetType().GetField("Name").GetValue(plan));
            var expected=full ? Enum.GetValues(typeof(FoundrySector)).Cast<FoundrySector>()
                    .Where(sector=>sector!=FoundrySector.None).Select(WorldGraph.C08SectorName)
                : new[]{WorldGraph.C08SectorName(FoundrySector.PatioLavadero),WorldGraph.C08SectorName(FoundrySector.Foundry)};
            Assert.That(names,Is.EquivalentTo(expected));
            var links=(IDictionary)typeof(R04Presentation).GetMethod("AtlasSectorLinks",Private)
                .Invoke(view,new object[]{session});
            var rendered=links.Keys.Cast<object>().Select(pair=>string.Join(" -> ",
                new[]{"Item1","Item2"}.Select(item=>pair.GetType().GetField(item).GetValue(pair))
                    .Select(plan=>(string)plan.GetType().GetField("Name").GetValue(plan))));
            var expectedLinks=session.Connections.Where(edge=>!ExplorationMapView.Hidden(edge,session) &&
                    (full || session.State.DiscoveredSpaces.Contains(edge.From) && session.State.DiscoveredSpaces.Contains(edge.To)))
                .Select(edge=>(WorldGraph.C08Sector(edge.From),WorldGraph.C08Sector(edge.To)))
                .Where(pair=>pair.Item1!=pair.Item2).Distinct()
                .Select(pair=>WorldGraph.C08SectorName(pair.Item1)+" -> "+WorldGraph.C08SectorName(pair.Item2));
            Assert.That(rendered,Is.EquivalentTo(expectedLinks));
            TestContext.WriteLine($"P12_GRAPH {plans.Length} sectors {links.Count} directed links");
        }

        internal static SaveData CompleteSeed()
        {
            var seed=P11SectorTests.BankWithSupport();
            seed.Content=WorldGraph.ArchiveRunContent;
            seed.DiscoveredSpaces=WorldGraph.ArchiveRunSpaces.Select(space=>space.Id).ToArray();
            seed.ClearedSpaces=WorldGraph.ArchiveRunSpaces.Where(space=>space.Encounter).Select(space=>space.Id).ToArray();
            seed.FirstDeliveryStarted=seed.FirstDeliveryClosed=true;
            foreach (var fact in new[]{WorldGraph.CanalFlow,WorldGraph.Irrigation,WorldGraph.ArchiveDone,
                WorldGraph.DistributionRestored,WorldGraph.DispatchDelivered,WorldGraph.ReturnPiece,WorldGraph.ReturnInstalled})
                seed.Restorations=WorldGraph.Add(seed.Restorations,fact);
            return seed;
        }

        static IEnumerator ExercisePad(R01Host host,InputScope devices)
        {
            var view=host.Presentation;
            devices.Pad(new GamepadState().WithButton(GamepadButton.Select));
            yield return Until(()=>Open(view) && !World(view) && host.Input.Gamepad,"View opens the current sector");
            devices.Pad(default);
            yield return null;
            devices.Pad(new GamepadState().WithButton(GamepadButton.RightShoulder));
            yield return Until(()=>(int)Field(view,"atlasZoom")==2,"RB zooms in locally");
            devices.Pad(default);
            yield return null;
            Vector2 start=(Vector2)Field(view,"atlasCenter");
            devices.Pad(new GamepadState{leftStick=Vector2.right});
            yield return Until(()=>Vector2.Distance(start,(Vector2)Field(view,"atlasCenter"))>.09f,"Left stick pans");
            devices.Pad(new GamepadState().WithButton(GamepadButton.DpadRight));
            yield return Until(()=>(string)Field(view,"atlasRoom")!=StableIds.Bank,"D-pad selects a visited room");
            devices.Pad(new GamepadState().WithButton(GamepadButton.North));
            yield return Until(()=>(string)Field(view,"atlasRoom")==StableIds.Bank,"Y centres on Miga");
            devices.Pad(new GamepadState().WithButton(GamepadButton.Select));
            yield return Until(()=>World(view) && Open(view),"View switches to Trama");
            devices.Pad(default);
            yield return null;
            devices.Pad(new GamepadState().WithButton(GamepadButton.RightShoulder));
            yield return Until(()=>(int)Field(view,"worldZoom")==2,"RB zooms in on Trama");
            object focus=Field(view,"focusedZone");
            devices.Pad(new GamepadState().WithButton(GamepadButton.DpadRight));
            yield return Until(()=>Field(view,"focusedZone")!=focus,"D-pad selects a discovered sector");
            devices.Pad(new GamepadState().WithButton(GamepadButton.South));
            yield return Until(()=>((Vector2)Field(view,"worldOffset")).sqrMagnitude>1,"A centres the selected sector");
            Assert.That(World(view),Is.True);
            devices.Pad(new GamepadState().WithButton(GamepadButton.Select));
            yield return Until(()=>!World(view) && Open(view),"View returns to the current sector");
            devices.Pad(new GamepadState().WithButton(GamepadButton.East));
            yield return Until(()=>!Open(view) && !host.Session.Paused,"B closes without toggling pause again");
            devices.Pad(default);
        }

        static IEnumerator ExercisePointer(R01Host host,GameViewScope game,InputScope devices)
        {
            var p=host.Presentation;
            devices.Keys(Key.M);
            yield return Until(()=>Open(p) && !World(p),"Open locally after controller input");
            devices.Keys();
            yield return Snapshot(game,"despues-completo-antes-raton");
            game.Pointer(EventType.ScrollWheel,new Vector2(0,-3),Vector2.zero);
            yield return Until(()=>(int)Field(p,"atlasZoom")==2,"Game View wheel zooms the sector");
            devices.Keys(Key.M);
            yield return Until(()=>World(p),"Switch to Trama for pointer controls");
            devices.Keys();
            yield return null;
            game.Pointer(EventType.ScrollWheel,new Vector2(0,-3),Vector2.zero);
            yield return Until(()=>(int)Field(p,"worldZoom")==2,"Game View wheel zooms Trama");
            Vector2 before=(Vector2)Field(p,"worldOffset");
            game.Pointer(EventType.MouseDown,Vector2.zero,Vector2.zero);
            game.Pointer(EventType.MouseDrag,new Vector2(56,0),new Vector2(56,0));
            game.Pointer(EventType.MouseUp,Vector2.zero,new Vector2(56,0));
            yield return Until(()=>Vector2.Distance(before,(Vector2)Field(p,"worldOffset"))>15,"Game View drag pans Trama");
            devices.Keys(Key.Escape);
            yield return Until(()=>!Open(p),"Close after mouse controls");
            devices.Keys();
        }

        static IEnumerator ExerciseKeyboardAndTravel(R01Host host,GameViewScope game,InputScope devices)
        {
            var s=host.Session;
            var p=host.Presentation;
            var gate=s.Connections.Single(edge=>edge.From==StableIds.Bank&&edge.To==WorldGraph.Canal);
            devices.Keys(Key.M);
            yield return Until(()=>Open(p) && !World(p),"Reopen locally");
            devices.Keys(Key.Equals);
            yield return Until(()=>(int)Field(p,"atlasZoom")==2,"Keyboard zoom");
            Vector2 beforePan=(Vector2)Field(p,"atlasCenter");
            devices.Keys(Key.D);
            yield return Until(()=>Vector2.Distance(beforePan,(Vector2)Field(p,"atlasCenter"))>.09f,"WASD pans the viewport");
            devices.Keys(Key.RightArrow);
            yield return Until(()=>(string)Field(p,"atlasRoom")!=StableIds.Bank,"Arrows select a visited room");
            devices.Keys(Key.C);
            yield return Until(()=>(string)Field(p,"atlasRoom")==StableIds.Bank,"C centres on Miga");
            devices.Keys(Key.DownArrow);
            yield return Until(()=>Field(p,"planDoor")!=null,"Down selects an access");
            devices.Keys(Key.Escape);
            yield return Until(()=>!Open(p) && !s.Paused,"Escape closes locally");
            devices.Keys(Key.A);
            yield return Until(()=>V.Distance(s.Combat.Player.Position,gate.Door)<.96f,"Walk to the official Canal threshold");
            devices.Keys(Key.E);
            yield return Until(()=>s.State.Temporary.Space==WorldGraph.Canal,"Cross to Canal using E");
            devices.Keys();
            yield return new WaitForSecondsRealtime(.75f);
            devices.Keys(Key.M);
            yield return Until(()=>Open(p) && !World(p) && (string)Field(p,"atlasRoom")==WorldGraph.Canal,"New sector and Miga marker");
            devices.Keys();
            yield return Snapshot(game,"despues-canal-sector");
            devices.Keys(Key.M);
            yield return Until(()=>World(p),"New sector appears in Trama");
            devices.Keys();
            yield return Snapshot(game,"despues-canal-trama");
            devices.Keys(Key.Escape);
            yield return Until(()=>!Open(p),"Close from overview");
            devices.Keys();
            long revision=s.State.Revision;
            R01Host.FixtureOverride=null;
            host.ReturnToMenu();
            R04Menu menu=null;
            yield return Until(()=>(menu=Object.FindAnyObjectByType<R04Menu>()) && menu.Audio!=null,"Return to official title",20);
            Assert.That(menu.Continue(),Is.True);
            yield return Until(()=>(host=Object.FindAnyObjectByType<R01Host>()) && host.Ready,"Continue the same synthetic profile",30);
            devices.Attach(host);
            host.ResumeFromUI();
            Assert.That(host.Session.State.Revision,Is.EqualTo(revision));
            Assert.That(host.Session.State.Schema,Is.EqualTo(2));
            Assert.That(host.Session.State.Temporary.Space,Is.EqualTo(WorldGraph.Canal));
            Assert.That(host.Session.State.DiscoveredSpaces,Does.Contain(WorldGraph.Canal));
            p=host.Presentation;
            Assert.That(Field(p,"discoveryName"),Is.Empty);
            devices.Keys(Key.M);
            yield return Until(()=>Open(p) && !World(p) && (string)Field(p,"atlasRoom")==WorldGraph.Canal,"Continue opens Canal locally");
            devices.Keys();
            yield return Snapshot(game,"despues-continuar-canal");
        }

        static IEnumerator RecordCycle(R01Host host,GameViewScope game,InputScope devices)
        {
            var view=host.Presentation;
            var audio=host.View.GetComponent<R04AudioCapture>();
            Assert.That(audio,Is.Not.Null);
            string rgb=Path.Combine(ReviewRoot.Captures,"p12-ciclo.rgb");
            string wav=Path.Combine(ReviewRoot.Captures,"p12-ciclo.wav");
            var frames=new List<string>{"real_s,unity_frame,map,world"};
            var phaseKeys=new[]{Key.None,Key.M,Key.None,Key.M,Key.None,Key.M,Key.None,Key.Escape,Key.None};
            double start=Time.realtimeSinceStartupAsDouble, next=0;
            int phase=-1;
            audio.Begin();
            using (var output=File.Open(rgb,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                while (Time.realtimeSinceStartupAsDouble-start<4.6)
                {
                    double now=Time.realtimeSinceStartupAsDouble-start;
                    int step=Math.Min(phaseKeys.Length-1,(int)(now/.49));
                    if (step!=phase)
                    {
                        phase=step;
                        if (phaseKeys[phase]==Key.None) devices.Keys();
                        else devices.Keys(phaseKeys[phase]);
                    }
                    if (now<next) { yield return null; continue; }
                    game.Repaint();
                    yield return new WaitForEndOfFrame();
                    double observed=Time.realtimeSinceStartupAsDouble-start;
                    game.Read();
                    output.Write(game.Rgb,0,game.Rgb.Length);
                    frames.Add(FormattableString.Invariant($"{observed:F6},{Time.frameCount},{Open(view)},{World(view)}"));
                    next=(Math.Floor(observed*24)+1)/24;
                }
            }
            devices.Keys();
            audio.Finish(wav);
            string timeline=EvidenceFile("p12-ciclo-tiempos.csv");
            File.WriteAllLines(timeline,frames);
            TestContext.WriteLine("P12_VIDEO "+rgb);
            TestContext.WriteLine("P12_AUDIO "+wav);
            TestContext.WriteLine("P12_TIMELINE "+timeline);
            TestContext.WriteLine($"P12_RECORD {frames.Count-1} frames, {audio.SampleCount} samples, peak {audio.Peak:F6}, clipping {audio.Clipped}");
            string[] order=frames.Skip(1).Select(row=>string.Join(",",row.Split(',').Skip(2)))
                .Where((value,index)=>index==0 || value!=string.Join(",",frames[index].Split(',').Skip(2))).ToArray();
            Assert.That(order,Is.EqualTo(new[]{"False,False","True,False","True,True","True,False","False,False"}));
        }

        static bool Open(R04Presentation view) => (bool)Field(view,"map");
        static bool World(R04Presentation view) => (bool)Field(view,"planWorld");
        static object Field(R04Presentation view,string key) => typeof(R04Presentation).GetField(key,Private).GetValue(view);

        static IEnumerator Until(Func<bool> condition,string evidence,double seconds=8)
        {
            double limit=Time.realtimeSinceStartupAsDouble+seconds;
            while (!condition() && Time.realtimeSinceStartupAsDouble<limit) yield return null;
            Assert.That(condition(),Is.True,evidence);
        }

        static IEnumerator Snapshot(GameViewScope game,string tag)
        {
            for (int i=0;i<3;i++) { game.Repaint(); yield return null; }
            yield return new WaitForEndOfFrame();
            game.Read();
            game.WritePng(tag,game.Rgb);
        }

        sealed class InputScope:IDisposable
        {
            readonly InputSettings saved=InputSystem.settings;
            readonly InputSettings isolated;
            readonly Keyboard keyboard;
            readonly Mouse mouse;
            readonly Gamepad pad;
            public InputScope()
            {
                isolated=Object.Instantiate(saved);
                isolated.hideFlags=HideFlags.HideAndDontSave;
                isolated.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                isolated.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings=isolated;
                keyboard=InputSystem.AddDevice<Keyboard>();
                mouse=InputSystem.AddDevice<Mouse>();
                pad=InputSystem.AddDevice<Gamepad>();
            }
            public void Attach(R01Host host) => host.Input.Map.devices=new InputDevice[]{keyboard,mouse,pad};
            public void Keys(params Key[] pressed) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(pressed));
            public void Pad(GamepadState state) => InputSystem.QueueStateEvent(pad,state);
            public void Dispose()
            {
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings=saved;
                Object.DestroyImmediate(isolated);
            }
        }

        sealed class GameViewScope:IDisposable
        {
            readonly int Width, Height;
            readonly EditorWindow view;
            readonly FieldInfo target;
            readonly PropertyInfo selector;
            readonly MethodInfo select,remove;
            readonly object group;
            readonly int original,custom,recommended;
            readonly bool added;
            Texture2D buffer;
            public byte[] Rgb {get;}
            public GameViewScope(int width,int height)
            {
                Width=width;
                Height=height;
                Rgb=new byte[width*height*3];
                var assembly=typeof(EditorWindow).Assembly;
                var sizeType=assembly.GetType("UnityEditor.GameViewSizes");
                var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizeType).GetProperty("instance",Members).GetValue(null);
                group=sizeType.GetProperty("currentGroup",Members).GetValue(sizes);
                var format=group.GetType();
                object Call(string name,params object[] input)=>format.GetMethod(name,Members).Invoke(group,input);
                var type=assembly.GetType("UnityEditor.GameView");
                target=type.GetField("m_RenderTexture",Members);
                selector=type.GetProperty("selectedSizeIndex",Members);
                select=type.GetMethod("SizeSelectionCallback",Members);
                remove=format.GetMethod("RemoveCustomSize",Members);
                view=EditorWindow.GetWindow(type);
                original=(int)selector.GetValue(view);
                int builtin=(int)Call("GetBuiltinCount");
                custom=(int)Call("GetCustomCount");
                recommended=-1;
                for(int i=0;i<builtin+custom;i++)
                {
                    var size=Call("GetGameViewSize",i);
                    if ((int)size.GetType().GetProperty("width",Members).GetValue(size)==Width &&
                        (int)size.GetType().GetProperty("height",Members).GetValue(size)==Height)
                    {
                        recommended=i;
                        var label=size.GetType().GetProperty("baseText",Members)?.GetValue(size) as string;
                        added=i>=builtin && label=="P12 QA";
                        break;
                    }
                }
                if(recommended<0)
                {
                    Type size=assembly.GetType("UnityEditor.GameViewSize");
                    var mode=Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution");
                    Call("AddCustomSize",Activator.CreateInstance(size,Members,null,new[]{mode,(object)Width,Height,"P12 QA"},null));
                    recommended=builtin+custom;
                    added=true;
                }
            }
            public void Focus()
            {
                select.Invoke(view,new object[]{recommended,null});
                view.Show();
                view.Focus();
                view.Repaint();
            }
            public void Repaint()=>view.Repaint();
            public void Pointer(EventType kind,Vector2 delta,Vector2 offset)
            {
                view.SendEvent(new Event
                {
                    type=kind, button=0, delta=delta,
                    mousePosition=view.position.size*.5f+offset
                });
            }
            public void Read()
            {
                var render=(RenderTexture)target.GetValue(view);
                Assert.That(render && render.IsCreated(),Is.True,"Game View render target");
                Assert.That((render.width,render.height),Is.EqualTo((Width,Height)));
                if(!buffer)buffer=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                var previous=RenderTexture.active;
                try
                {
                    RenderTexture.active=render;
                    buffer.ReadPixels(new Rect(0,0,Width,Height),0,0,false);
                    buffer.GetRawTextureData<byte>().CopyTo(Rgb);
                }
                finally { RenderTexture.active=previous; }
            }
            public void WritePng(string name, byte[] pixels)
            {
                // GameView's D3D11 readback starts with the top row. Texture2D starts at the bottom.
                var rows=new byte[pixels.Length];
                int stride=Width*3;
                for(int y=0;y<Height;y++)Buffer.BlockCopy(pixels,y*stride,rows,(Height-1-y)*stride,stride);
                var image=new Texture2D(Width,Height,TextureFormat.RGB24,false);
                try
                {
                    image.LoadRawTextureData(rows);
                    image.Apply(false,false);
                    Assert.That(image.GetPixels32().Where((_,i)=>i%953==0).Distinct().Count(),Is.GreaterThan(25));
                    string file=EvidenceFile(name+".png");
                    File.WriteAllBytes(file,image.EncodeToPNG());
                    TestContext.WriteLine("P12_GAMEVIEW "+file);
                }
                finally { Object.DestroyImmediate(image); }
            }
            public void Dispose()
            {
                if(buffer)Object.DestroyImmediate(buffer);
                if(view)selector.SetValue(view,added && original==recommended ? 0 : original);
                if(added)
                {
                    var count=group.GetType().GetMethod("GetCustomCount",Members);
                    int before=(int)count.Invoke(group,null);
                    remove.Invoke(group,new object[]{recommended});
                    Assert.That((int)count.Invoke(group,null),Is.EqualTo(before-1),"Restore Game View sizes");
                    TestContext.WriteLine($"P12_VIEW temporaryRemoved={recommended} previousSelection={original}");
                }
            }
        }
    }
}

