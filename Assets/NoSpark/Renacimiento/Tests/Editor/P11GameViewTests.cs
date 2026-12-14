using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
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
    public sealed class P11GameViewTests : ReviewTestScope
    {
        const string Preview = "NoSpark.Fundicion.Expedition.C08Atlas";
        const int Width = 1280, Height = 720;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        const string Cue = "sector_discovery";

        [UnityTest] public IEnumerator RecordsNormalDiscoveryWithHudAndContinuesWithoutRepetition() => Run(false);
        [UnityTest] public IEnumerator ReducedDiscoveryFreezesOnPauseAndClearsOnFastTravel() => Run(true);

        static IEnumerator Run(bool reduced)
        {
            Assert.That(Application.isBatchMode, Is.False, "The genuine Game View requires the graphical Editor.");
            bool oldPreview = SessionState.GetBool(Preview,false), oldReduced = ReviewProfiles.ReducedMotion;
            float oldMaster = ReviewProfiles.Master, oldEffects = ReviewProfiles.Effects, oldAmbience = ReviewProfiles.Ambience;
            R01Host host = null;
            string tag = reduced ? "reducido" : "normal";
            string profile = Path.Combine(FixtureRepository.AllowedRoot,"Profiles","p11-"+tag);
            using (var repo = new FixtureRepository(profile)) repo.Commit(P11SectorTests.BankWithSupport(),0);
            using var game = new GameViewScope();
            using var devices = new InputScope();
            try
            {
                SessionState.SetBool(Preview,true);
                R01Host.FixtureOverride = profile;
                EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                game.Focus();
                yield return Until(() => (host=Object.FindAnyObjectByType<R01Host>()) && host.Ready &&
                    Screen.width==Width && Screen.height==Height,"Ready and fixed Game View",35);
                devices.Attach(host);
                host.ResumeFromUI();
                ReviewProfiles.ReducedMotion = reduced;
                ReviewProfiles.Master = reduced ? 0 : .80f;
                ReviewProfiles.Effects = .75f;
                ReviewProfiles.Ambience = .38f;
                var s = host.Session;
                var p = host.Presentation;
                var facts = new List<Fact>();
                s.Changed += facts.Add;
                Assert.That(s.Safe && s.State.TesaSupportRestored, Is.True);
                Assert.That(Name(p), Is.Empty);
                var threshold = s.Connections.Single(e=>e.From==StableIds.Bank && e.To==WorldGraph.Canal);
                Assert.That(s.RouteOpen(threshold) && !s.State.DiscoveredSpaces.Contains(WorldGraph.Canal), Is.True);
                devices.Keys(Key.A);
                yield return Until(() => V.Distance(s.Combat.Player.Position,threshold.Door)<.96f,"Walk to Canal threshold");
                devices.Keys();
                yield return new WaitForSecondsRealtime(.24f);

                if (reduced) yield return Reduced(host, game, devices, facts);
                else yield return Record(host, game, devices, facts);

                long revision = s.State.Revision;
                devices.Keys();
                devices.Aim(false);
                R01Host.FixtureOverride = null;
                if (reduced) ReviewProfiles.Master = .8f;
                host.ReturnToMenu();
                host = null;
                R04Menu menu=null;
                yield return Until(() => (menu=Object.FindAnyObjectByType<R04Menu>()) && menu.Audio != null,"Return to title",20);
                game.Focus();
                yield return Snapshot(game, tag+"-menu");
                Assert.That(menu.Available, Is.EqualTo(profile));
                Assert.That(menu.Continue(), Is.True);
                yield return Until(() => (host=Object.FindAnyObjectByType<R01Host>()) && host.Ready,"Continue synthetic profile",30);
                devices.Attach(host);
                host.ResumeFromUI();
                Assert.That(host.Session.State.Revision, Is.EqualTo(revision));
                Assert.That(host.Session.State.Schema, Is.EqualTo(2));
                Assert.That(host.Session.State.DiscoveredSpaces, Does.Contain(WorldGraph.Canal));
                Assert.That(Name(host.Presentation), Is.Empty);
                Assert.That(host.Presentation.Audio.AtmosphereEvents.Any(e=>e.clip==Cue), Is.False);
                yield return Snapshot(game, tag+"-continuar");
                host.ReleaseForReview();
                host=null;
                using var recheck = new FixtureRepository(profile);
                var saved = recheck.Load();
                Assert.That(saved.Valid() && !recheck.Recovered && saved.Revision==revision, Is.True);
                TestContext.WriteLine($"P11_PROFILE {profile} {revision}");
            }
            finally
            {
                if (host) host.ReleaseForReview();
                R01Host.FixtureOverride=null;
                SessionState.SetBool(Preview,oldPreview);
                ReviewProfiles.ReducedMotion=oldReduced;
                ReviewProfiles.Master=oldMaster;
                ReviewProfiles.Effects=oldEffects;
                ReviewProfiles.Ambience=oldAmbience;
            }
            yield return new ExitPlayMode();
        }

        static IEnumerator Record(R01Host host, GameViewScope game, InputScope devices, List<Fact> facts)
        {
            var s=host.Session;
            var p=host.Presentation;
            var pcm=host.View.GetComponent<R04AudioCapture>();
            string video=Path.Combine(ReviewRoot.Captures,"p11-normal.rgb");
            string pcmFile=Path.Combine(ReviewRoot.Captures,"p11-normal.wav");
            var records=new List<string>{"real_s,unity_frame,dsp_s,alpha,room"};
            byte[] heroShot=null, endShot=null, fadeShot=null;
            V entry=V.zero, aim=V.zero;
            string entryFrame="";
            int segment=-1;
            double start=Time.realtimeSinceStartupAsDouble, dsp=AudioSettings.dspTime, next=0;
            pcm.Begin();
            using (var writer=File.Open(video,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                while (Time.realtimeSinceStartupAsDouble-start<5.45)
                {
                    double time=Time.realtimeSinceStartupAsDouble-start;
                    int phase=time<.63?0:time<.86?1:time<1.18?2:time<1.52?3:time<2.15?4:5;
                    if (phase!=segment)
                    {
                        segment=phase;
                        if (phase==1) devices.Keys(Key.E);
                        if (phase==2) devices.Keys();
                        if (phase==3) { devices.Keys(Key.D); devices.Aim(false); }
                        if (phase==4) { devices.Keys(Key.D); devices.Aim(true); }
                        if (phase==5) { devices.Keys(); devices.Aim(false); }
                    }
                    if (time<next)
                    {
                        yield return null;
                        continue;
                    }
                    game.Repaint();
                    yield return new WaitForEndOfFrame();
                    double observed=Time.realtimeSinceStartupAsDouble-start;
                    float alpha=Opacity(p,false);
                    game.Read();
                    writer.Write(game.Rgb,0,game.Rgb.Length);
                    records.Add(FormattableString.Invariant($"{observed:F6},{Time.frameCount},{AudioSettings.dspTime-dsp:F6},{alpha:F6},{s.State.Temporary.Space}"));
                    next=(Math.Floor(observed*24)+1)/24;
                    if (entryFrame.Length==0 && s.State.Temporary.Space==WorldGraph.Canal)
                    {
                        entry=s.Combat.Player.Position;
                        aim=s.Combat.Player.Aim;
                        entryFrame=Time.frameCount.ToString(CultureInfo.InvariantCulture);
                    }
                    if (heroShot==null && alpha>=.999f && observed>=1.70) heroShot=(byte[])game.Rgb.Clone();
                    if (fadeShot==null && alpha>.25f && alpha<.75f) fadeShot=(byte[])game.Rgb.Clone();
                    if (endShot==null && observed>4.70 && alpha==0) endShot=(byte[])game.Rgb.Clone();
                    yield return null;
                }
            }
            pcm.Finish(pcmFile);
            Assert.That(records.Count, Is.GreaterThan(35), "Frames of the live Game View");
            Assert.That(pcm.SampleCount, Is.GreaterThan(150000));
            Assert.That(pcm.Peak, Is.InRange(.01f,.99f));
            Assert.That(pcm.Clipped, Is.Zero);
            Assert.That(facts.Count(f=>f.Kind=="sector.discovered"&&f.Detail=="Canal"), Is.EqualTo(1));
            Assert.That(s.State.Temporary.Space, Is.EqualTo(WorldGraph.Canal));
            Assert.That(V.Distance(entry,s.Combat.Player.Position), Is.GreaterThan(.3f));
            Assert.That(V.Distance(aim,s.Combat.Player.Aim), Is.GreaterThan(.2f));
            Assert.That(facts.Any(f=>f.Kind=="projectile.emitted"&&f.Detail=="Player"), Is.True);
            Assert.That(p.Audio.AtmosphereEvents.Count(e=>e.clip==Cue&&e.played), Is.EqualTo(1));
            Assert.That(Opacity(p,false), Is.Zero);
            Assert.That(heroShot!=null && fadeShot!=null && endShot!=null, Is.True);
            game.WritePng("normal-anuncio",heroShot);
            game.WritePng("normal-fundido",fadeShot);
            game.WritePng("normal-fin",endShot);
            string timeline=EvidenceFile("p11-normal-tiempos.csv");
            File.WriteAllLines(timeline,records);
            TestContext.WriteLine("P11_VIDEO "+video);
            TestContext.WriteLine("P11_AUDIO "+pcmFile);
            TestContext.WriteLine("P11_TIMELINE "+timeline);
            TestContext.WriteLine($"P11_RECORD {Width}x{Height} {records.Count-1} entryFrame={entryFrame} " +
                $"pcm={pcm.SampleCount} peak={pcm.Peak:F6} clipped={pcm.Clipped}");
        }

        static IEnumerator Reduced(R01Host host,GameViewScope game,InputScope devices,List<Fact> facts)
        {
            var s=host.Session;
            var p=host.Presentation;
            var pcm=host.View.GetComponent<R04AudioCapture>();
            pcm.Begin();
            devices.Keys(Key.E);
            yield return Until(()=>s.State.Temporary.Space==WorldGraph.Canal,"First Canal through E");
            devices.Keys();
            yield return Snapshot(game,"reducido-anuncio");
            Assert.That(Name(p),Is.EqualTo("Canal"));
            Assert.That(Opacity(p,true),Is.EqualTo(1));
            var admitted=p.Audio.AtmosphereEvents.Single(e=>e.clip==Cue&&e.played);
            Assert.That(admitted.priority,Is.EqualTo(115));
            var voice=host.GetComponentsInChildren<AudioSource>().Single(a=>a.clip&&a.clip.name==Cue);
            Assert.That(voice.volume,Is.Zero);
            devices.Keys(Key.Escape);
            yield return Until(()=>s.Paused,"Pause during announcement");
            devices.Keys();
            float frozen=Age(p);
            yield return Snapshot(game,"reducido-pausa");
            yield return new WaitForSecondsRealtime(.65f);
            Assert.That(Age(p),Is.EqualTo(frozen).Within(.015));
            devices.Keys(Key.Escape);
            yield return Until(()=>!s.Paused,"Resume");
            devices.Keys();
            yield return Snapshot(game,"reducido-reanuda");
            Assert.That(Opacity(p,true),Is.EqualTo(1));

            devices.Keys(Key.M);
            yield return Until(()=>(bool)Field(p,"map"),"Open the local map");
            devices.Keys();
            yield return Snapshot(game,"reducido-mapa-m");
            devices.Keys(Key.Escape);
            yield return Until(()=>!(bool)Field(p,"map"),"Close local map with Escape");
            devices.Keys();
            yield return new WaitForSecondsRealtime(.12f);

            string audio=Path.Combine(ReviewRoot.Captures,"p11-reducido-silencio.wav");
            pcm.Finish(audio);
            Assert.That(pcm.Peak,Is.LessThan(.0001f));
            TestContext.WriteLine("P11_AUDIO "+audio);
            TestContext.WriteLine($"P11_SILENCE samples={pcm.SampleCount} peak={pcm.Peak:F6}");
            Assert.That(Opacity(p,true),Is.EqualTo(1),"The quick return must take place during the active notice");
            devices.Keys(Key.E);
            yield return Until(()=>s.State.Temporary.Space==StableIds.Bank,"Return promptly via the live Canal threshold");
            devices.Keys();
            Assert.That(Name(p),Is.Empty);
            Assert.That(!voice.isPlaying || !voice.clip || voice.clip.name!=Cue,Is.True);
            Assert.That(facts.Count(f=>f.Kind=="sector.discovered"),Is.EqualTo(1));
            yield return Snapshot(game,"reducido-cruce-rapido");
        }

        static object Field(R04Presentation p,string name) => typeof(R04Presentation).GetField(name,Private).GetValue(p);
        static string Name(R04Presentation p) => (string)Field(p,"discoveryName");
        static float Age(R04Presentation p) => (float)Field(p,"clock")-(float)Field(p,"discoveryAt");
        static float Opacity(R04Presentation p,bool reduced) => Name(p).Length==0 ? 0 :
            (float)typeof(R04Presentation).GetMethod("SectorDiscoveryOpacity", BindingFlags.NonPublic|BindingFlags.Static)
                .Invoke(null,new object[]{Age(p),reduced});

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
            public InputScope()
            {
                isolated=Object.Instantiate(saved);
                isolated.hideFlags=HideFlags.HideAndDontSave;
                isolated.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                isolated.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.settings=isolated;
                keyboard=InputSystem.AddDevice<Keyboard>();
                mouse=InputSystem.AddDevice<Mouse>();
            }
            public void Attach(R01Host host) => host.Input.Map.devices=new InputDevice[]{keyboard,mouse};
            public void Keys(params Key[] pressed) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(pressed));
            public void Aim(bool fire)
            {
                var state=new MouseState{position=new Vector2(974,483)};
                if(fire) state=state.WithButton(MouseButton.Left);
                InputSystem.QueueStateEvent(mouse,state);
            }
            public void Dispose()
            {
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings=saved;
                Object.DestroyImmediate(isolated);
            }
        }

        sealed class GameViewScope:IDisposable
        {
            readonly EditorWindow view;
            readonly FieldInfo target;
            readonly PropertyInfo selector;
            readonly MethodInfo select,remove;
            readonly object group;
            readonly int original,custom,recommended;
            readonly bool added;
            Texture2D buffer;
            public byte[] Rgb {get;}=new byte[Width*Height*3];
            public GameViewScope()
            {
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
                        added=i>=builtin && label=="P11 QA";
                        break;
                    }
                }
                if(recommended<0)
                {
                    Type size=assembly.GetType("UnityEditor.GameViewSize");
                    var mode=Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution");
                    Call("AddCustomSize",Activator.CreateInstance(size,Members,null,new[]{mode,(object)Width,Height,"P11 QA"},null));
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
                    string file=EvidenceFile("p11-"+name+".png");
                    File.WriteAllBytes(file,image.EncodeToPNG());
                    TestContext.WriteLine("P11_GAMEVIEW "+file);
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
                    TestContext.WriteLine($"P11_VIEW temporaryRemoved={recommended} previousSelection={original}");
                }
            }
        }
    }
}

