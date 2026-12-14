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
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RicochetSceneTests : ReviewTestScope
    {
        const string Atlas = "NoSpark.Fundicion.Expedition.C08Atlas";
        const float Step = .02f;
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator SecondPressureBanksAroundTheRealPartition() => InRoom(WorldGraph.FoundryPressure, Pressure);

        [UnityTest]
        public IEnumerator CampanaRejectsThenAcceptsTheSameBankShotAcrossItsOpening() => InRoom(WorldGraph.FoundryMain, Campana);

        static IEnumerator InRoom(string room, Action<R01Host,UnityPhysics> exercise)
        {
            string fixture = Path.Combine(FixtureRepository.AllowedRoot,"p08");
            using (var repo = new FixtureRepository(fixture)) repo.Commit(Seed(room),0);
            bool previousAtlas = SessionState.GetBool(Atlas,false);
            bool reduced = ReviewProfiles.ReducedMotion;
            R01Host host = null;
            try
            {
                SessionState.SetBool(Atlas,true);
                R01Host.FixtureOverride = fixture;
                EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);
                yield return new EnterPlayMode(false);
                double deadline = EditorApplication.timeSinceStartup+40;
                while (((host=Object.FindAnyObjectByType<R01Host>())==null || !host.Ready) &&
                    EditorApplication.timeSinceStartup<deadline) yield return null;
                Assert.That(host && host.Ready,Is.True,host ? host.Error : "R01Host");
                host.enabled=false;
                host.ResumeFromUI();
                ReviewProfiles.ReducedMotion=false;
                var physics = (UnityPhysics)typeof(R01Host).GetField("physics",Private).GetValue(host);
                Assert.That(host.Session.State.Temporary.Space,Is.EqualTo(room));
                Assert.That(host.Session.Combat.BounceNeedle && host.Session.Combat.SurfaceRicochetEnabled,Is.True);
                exercise(host,physics);
            }
            finally
            {
                if (host) host.ReleaseForReview();
                SessionState.SetBool(Atlas,previousAtlas);
                ReviewProfiles.ReducedMotion=reduced;
                R01Host.FixtureOverride=null;
            }
            yield return new ExitPlayMode();
            ReopenEnvironmentAfterPlay();
            using var repoAfter = new FixtureRepository(fixture);
            var after = repoAfter.Load();
            Assert.That(after.Schema,Is.EqualTo(2));
            Assert.That(after.Temporary.Space,Is.EqualTo(room));
            Assert.That(after.Temporary.BounceNeedle,Is.True);
        }

        static SaveData Seed(string room)
        {
            var seed = FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
            bool pressure = room==WorldGraph.FoundryPressure;
            seed.ExpeditionCount=pressure ? 2 : 1;
            seed.Temporary.Space=seed.Checkpoint=room;
            seed.Temporary.EncounterCleared=false;
            seed.Temporary.BounceNeedle=true;
            seed.DiscoveredSpaces=WorldGraph.Add(seed.DiscoveredSpaces,room);
            foreach (string cleared in new[] {StableIds.Encounter,WorldGraph.FoundryStore,WorldGraph.FoundryPressure,
                WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation})
            {
                if (cleared==room) continue;
                seed.DiscoveredSpaces=WorldGraph.Add(seed.DiscoveredSpaces,cleared);
                seed.ClearedSpaces=WorldGraph.Add(seed.ClearedSpaces,cleared);
            }
            foreach (string restoration in new[] {WorldGraph.Draft,WorldGraph.Circuit})
                seed.Restorations=WorldGraph.Add(seed.Restorations,restoration);
            foreach (string route in new[] {WorldGraph.OvenRoute,WorldGraph.MainRoute,WorldGraph.InternalShortcut})
                seed.UnlockedRoutes=WorldGraph.Add(seed.UnlockedRoutes,route);
            return seed;
        }

        static void Pressure(R01Host host, UnityPhysics physics)
        {
            var s = host.Session;
            var c = s.Combat;
            Assert.That(s.RepeatPressure,Is.True);
            Walk(s,new V(-4,1.05f));
            Walk(s,new V(1.35f,1.05f));
            var marker = c.Enemies.Single(e=>e.Role==EnemyRole.Marker);
            Assert.That(physics.Visible(c.Player.Position,marker.Position),Is.False);
            var facts = new List<Fact>();
            s.Changed+=facts.Add;
            float surface = c.Room.Solids[0].yMin-.055f;
            long execution = BankShot(s,facts,new V(marker.Position.x,2*surface-marker.Position.y));
            var shot = c.Projectiles.Single(p=>p.Execution==execution);
            Assert.That(shot.Direction.y,Is.Negative);
            CaptureBoth(host,"presion");
            Until(s,()=>facts.Any(f=>f.Kind=="enemy.damage"&&f.Detail==marker.Id&&f.Execution==execution),
                "El disparo reflejado debe pasar por detrás del mamparo");
            Assert.That(facts.Single(f=>f.Kind=="enemy.damage"&&f.Execution==execution).Amount,Is.EqualTo(20));
            Assert.That(host.Presentation.Audio.AtmosphereEvents.Any(e=>e.kind=="projectile.bounce"&&e.clip=="cart_block"&&e.played),
                Is.True,"Señal metálica admitida");
            TestContext.WriteLine($"P08_ROOM {s.State.Temporary.Space} rebote={execution} blanco={marker.Id} dano=20");
        }

        static void Campana(R01Host host,UnityPhysics physics)
        {
            var s = host.Session;
            var c = s.Combat;
            var bell = c.RedesignedCampana;
            Assert.That(bell,Is.Not.Null);
            Walk(s,new V(5.35f,0));
            Walk(s,new V(7.45f,-1.37f));
            Assert.That(physics.Visible(c.Player.Position,bell.Position),Is.True);
            float surface=c.Room.Solids[2].yMax+.055f;
            V aim=new V(bell.Position.x,2*surface-bell.Position.y);
            var facts = new List<Fact>();
            s.Changed+=facts.Add;
            Until(s,()=>c.CampanaPrimaryWarning,"Aviso de Campana");
            long closed = BankShot(s,facts,aim);
            Until(s,()=>facts.Any(f=>f.Kind=="projectile.contact"&&f.Detail==bell.Id&&f.Execution==closed),
                "El rebote debe alcanzar Campana cerrada");
            Assert.That(facts.Any(f=>f.Kind=="guardian.guarded"&&f.Detail==bell.Id),Is.True);
            Assert.That(bell.Health,Is.EqualTo(3));
            Until(s,()=>c.ClocksReady&&bell.AttackState==3,"Apertura de Campana y aguja lista");
            long exposed = BankShot(s,facts,aim);
            CaptureBoth(host,"campana");
            Until(s,()=>bell.Health==2,"El rebote debe liberar un solo cierre");
            Assert.That(facts.Single(f=>f.Kind=="enemy.damage"&&f.Detail==bell.Id).Execution,Is.EqualTo(exposed));
            Assert.That(bell.AttackState,Is.EqualTo(4));
            TestContext.WriteLine($"P08_ROOM {s.State.Temporary.Space} guardia={closed} apertura={exposed} cierres=3,2");
        }

        static long BankShot(GameSession s,List<Fact> facts,V virtualTarget)
        {
            int first=facts.Count;
            V aim=(virtualTarget-s.Combat.Player.Position).normalized;
            s.Step(Step,new FrameInput{Fire=true,Aim=aim});
            Until(s,()=>facts.Skip(first).Any(f=>f.Kind=="projectile.bounce"),"Reflexión en sólido de la escena");
            var reflection=facts.Skip(first).First(f=>f.Kind=="projectile.bounce");
            Assert.That(reflection.Amount,Is.EqualTo(1));
            return reflection.Execution;
        }

        static void Until(GameSession s,Func<bool> ready,string message)
        {
            for (int i=0;i<450&&!ready()&&!s.Defeated;i++) s.Step(Step,default);
            Assert.That(ready(),Is.True,message);
        }

        static void Walk(GameSession s,V target)
        {
            var c=s.Combat;
            for (int i=0;i<280&&V.Distance(c.Player.Position,target)>.065f&&!s.Defeated;i++)
                s.Step(Step,new FrameInput{Move=(target-c.Player.Position).normalized*
                    N.Min(1,V.Distance(c.Player.Position,target)/.105f)});
            Assert.That(V.Distance(c.Player.Position,target),Is.LessThanOrEqualTo(.071f),"Ruta física hacia "+target.x+","+target.y);
        }

        static void CaptureBoth(R01Host host,string location)
        {
            int normalSparks = 0;
            foreach (bool reduced in new[] {false,true})
            {
                ReviewProfiles.ReducedMotion=reduced;
                typeof(R01Host).GetMethod("Paint",Private).Invoke(host,null);
                host.Presentation.Tick(0);
                var sprites=host.GetComponentsInChildren<SpriteRenderer>();
                int sparks=sprites.Count(r=>r.enabled&&r.name=="Rebote · chispa");
                int trail=sprites.Count(r=>r.enabled&&r.name=="Rebote · estela");
                if (!reduced)
                {
                    normalSparks=sparks;
                    Assert.That(normalSparks,Is.GreaterThanOrEqualTo(3));
                    Assert.That(normalSparks%3,Is.Zero);
                }
                else Assert.That(sparks,Is.EqualTo(normalSparks/3*2));
                Assert.That(trail,Is.GreaterThan(0));
                string name=location+(reduced?"-reducido":"-normal");
                Capture(host,name);
                TestContext.WriteLine($"P08_FRAME {name} | chispas={sparks} estela={trail}");
            }
            ReviewProfiles.ReducedMotion=false;
        }

        static void Capture(R01Host host,string name)
        {
            const int width=1280,height=720;
            var view=host.View;
            var frame=RenderTexture.GetTemporary(width,height,24);
            var bitmap=new Texture2D(width,height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            var target=view.targetTexture;
            float aspect=view.aspect;
            try
            {
                view.aspect=(float)width/height;
                view.targetTexture=frame;
                view.Render();
                RenderTexture.active=frame;
                bitmap.ReadPixels(new Rect(0,0,width,height),0,0);
                bitmap.Apply();
                Assert.That(bitmap.GetPixels32().Where((_,i)=>i%911==0).Distinct().Count(),Is.GreaterThan(20));
                string file=EvidenceFile("P08-"+name+".png");
                File.WriteAllBytes(file,bitmap.EncodeToPNG());
                TestContext.WriteLine("P08_CAPTURE "+file);
            }
            finally
            {
                view.targetTexture=target;
                view.aspect=aspect;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(frame);
                Object.DestroyImmediate(bitmap);
            }
        }
    }
}
