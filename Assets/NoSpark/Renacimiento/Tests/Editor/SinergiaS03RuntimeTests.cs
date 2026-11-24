using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class SinergiaS03RuntimeTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator ReferenceThrown()=>Run(false,NeedleKind.Thrown,"none");
        [UnityTest] public IEnumerator ReferenceClose()=>Run(false,NeedleKind.Close,"none");
        [UnityTest] public IEnumerator CandidateThrownWithoutLoan()=>Run(true,NeedleKind.Thrown,"none");
        [UnityTest] public IEnumerator CandidateCloseWithoutLoan()=>Run(true,NeedleKind.Close,"none");
        [UnityTest] public IEnumerator CandidateThrownRelay()=>Run(true,NeedleKind.Thrown,"bellows");
        [UnityTest] public IEnumerator CandidateCloseControl()=>Run(true,NeedleKind.Close,"bellows");
        [UnityTest] public IEnumerator CandidateCartThenRelay()=>Run(true,NeedleKind.Thrown,"cart");
        [UnityTest] public IEnumerator CandidateDefeatRetryFixture()=>Run(true,NeedleKind.Thrown,"retry-fixture");
        [UnityTest] public IEnumerator ContextualThrownRelay()=>Run(true,NeedleKind.Thrown,"bellows",true);
        [UnityTest] public IEnumerator ContextualCloseControl()=>Run(true,NeedleKind.Close,"bellows",true);
        [UnityTest] public IEnumerator ContextualCartThenRelay()=>Run(true,NeedleKind.Thrown,"cart",true);
        [UnityTest] public IEnumerator ContextualThrownWithoutLoan()=>Run(true,NeedleKind.Thrown,"none",true);
        [UnityTest] public IEnumerator ContextualCloseWithoutLoan()=>Run(true,NeedleKind.Close,"none",true);
        [UnityTest] public IEnumerator ContextualDefeatRetryFixture()=>Run(true,NeedleKind.Thrown,"retry-fixture",true);
        static IEnumerator Run(bool candidate,NeedleKind kind,string strategy,bool contextual=false)
        {
            int oldFlow=SessionState.GetInt("NoSpark.Sinergia.S02",0);SessionState.SetInt("NoSpark.Sinergia.S02",contextual?1:0);
            bool oldD=SessionState.GetBool("NoSpark.Despertar.Enabled",false),oldS=SessionState.GetBool("NoSpark.Sinergia.S01",false);
            SessionState.SetBool("NoSpark.Despertar.Enabled",true);SessionState.SetBool("NoSpark.Sinergia.S01",candidate);
            string output="D:/Unity/OperacionSinergia/S03/evidencias/integrada-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            R01Host h=null;Driver driver=null;string profile=null;long revision=0;
            EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=Path.Combine(FixtureRepository.AllowedRoot,"s03-sequence");
            try{
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;
                var s=h.Session;s.SetPaused(false);Assert.AreEqual(candidate,s.SinergiaVentilation);Assert.IsTrue(s.Select(kind,PulseForm.Original));
                driver=new Driver(h,output);driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());h.SendMessage("Rebuild");
                // The control entrance is completed by ordinary integrated movement/fire, not by clearing flags.
                Assert.AreEqual(3,s.Combat.CoverFirst.x);Assert.AreEqual(2.5f,s.Combat.CoverFirst.y);
                driver.Fight();driver.Wait(2.1f);driver.Move(new V(4.5f,1));driver.Move(new V(5.8f,2.6f));driver.Wait(2.1f);Assert.IsTrue(s.Interact());
                driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());h.SendMessage("Rebuild");driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());h.SendMessage("Rebuild");Assert.AreEqual(WorldGraph.Regulator,s.State.Temporary.Space);
                driver.Reset();driver.Capture("00-ventilacion");float initialHealth=s.Combat.Integrity.Value;
                if(strategy=="retry-fixture"){
                    // Damage is capped at 25 and grants .65s protection: exercise those rules rather than assigning zero health.
                    for(int i=0;i<8&&!s.Defeated;i++){s.Combat.DamagePlayer(25);if(!s.Defeated)s.Step(.66f,default);}
                    Assert.IsTrue(s.Defeated);Assert.IsTrue(s.Retry());h.SendMessage("Rebuild");Assert.AreEqual(100,s.Combat.Integrity.Value);Assert.AreEqual(2,s.Combat.CoverFirst.x);Assert.AreEqual(4.15f,s.Combat.Enemies[0].Position.x);driver.Reset();
                }
                if(strategy=="cart")driver.CartApproach();
                if(strategy=="cart"||strategy=="bellows"&&kind==NeedleKind.Thrown){driver.Move(new V(.8f,-.5f));driver.Relay();}
                else if(strategy=="bellows"){
                    // Stay outside the existing 1.1 service-interaction radius so the current E dispatch really transfers in combat.
                    driver.Move(new V(-3.7f,1.25f),false);driver.StartWind();driver.Move(new V(-1,1.25f),false);driver.Fight(true);
                    Assert.IsTrue(driver.Count("bellows.interrupted")>0||driver.Count("bellows.displaced")>0);driver.Recover();
                }
                driver.Fight();Assert.IsTrue(s.Combat.Completed);if(strategy=="none")Assert.AreEqual(0,driver.Count("transfer.accepted"));driver.Capture("04-resuelta");
                driver.Save(candidate,kind,strategy,initialHealth);driver.Wait(2.1f);
                // Service is a separate mandatory use after combat, excluded from voluntary combat metrics.
                driver.Move(new V(4.5f,1.15f));
                if(s.Combat.CartPosition.y>1){driver.Move(new V(4.5f,3.6f));driver.Move(new V(-3.7f,3.6f));}
                driver.Move(new V(-3.7f,1.15f));driver.StartWind();driver.Wait(1.8f);driver.Wait(.3f);
                Assert.IsTrue(s.State.AirRestored);Assert.IsTrue(s.State.Valid());Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);driver.Capture("05-servicio");
                profile=h.FixturePath;revision=s.State.Revision;h.ReleaseForReview();Assert.IsTrue(h.ResourcesReleased);driver.Dispose();driver=null;
                yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();using(var repo=new FixtureRepository(profile)){var data=repo.Load();Assert.IsTrue(data.AirRestored);Assert.AreEqual(revision,data.Revision);Assert.AreEqual(2,data.Schema);Assert.AreEqual((int)kind,data.Equipment.Needle);}
                File.WriteAllText(output+"/persistence-pass.json","{\"schema\":2,\"checksumRepositoryLoad\":true,\"exclusiveWriterReopened\":true,\"revision\":"+revision+",\"human\":false}");
            }finally{
                driver?.Dispose();if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetInt("NoSpark.Sinergia.S02",oldFlow);SessionState.SetBool("NoSpark.Despertar.Enabled",oldD);SessionState.SetBool("NoSpark.Sinergia.S01",oldS);
            }
        }
        sealed class Driver:IDisposable
        {
            readonly R01Host h;readonly string output;readonly UnityPhysics physics;readonly Dictionary<string,int> counts=new Dictionary<string,int>();readonly List<Frame> frames=new List<Frame>();
            GameSession S=>h.Session;CombatWorld W=>S.Combat;float elapsed,walked,visible,occluded;int ticks,images,actions,selectionsValid,selectionsInvalid,attackInterruptions,moveInterruptions;float transferAt,activationLatency;bool traceImages,movedCover,lastFire;V lastMove;float lastImage;
            public int Count(string k)=>counts.TryGetValue(k,out int n)?n:0;
            public Driver(R01Host host,string path){h=host;output=path;Transform cart=null;foreach(var tag in h.GetComponentsInChildren<SolidTag>())if(tag.name=="Carro")cart=tag.transform;physics=new UnityPhysics(cart);S.Changed+=Fact;}
            public void Dispose()=>S.Changed-=Fact;
            void Fact(Fact f){if(!counts.ContainsKey(f.Kind))counts[f.Kind]=0;counts[f.Kind]++;if(f.Kind=="transfer.accepted")transferAt=elapsed;if(f.Kind=="order.accepted")activationLatency+=elapsed-transferAt;if(f.Kind=="cart.cover"&&W.Cart.Position>.8f)movedCover=true;}
            public void Reset(){counts.Clear();frames.Clear();elapsed=walked=visible=occluded=0;ticks=images=actions=selectionsValid=selectionsInvalid=attackInterruptions=moveInterruptions=0;transferAt=activationLatency=0;traceImages=movedCover=false;}
            public void Step(FrameInput input)
            {
                if(h.ContextualControls&&input.Order){input.Order=false;input=h.RouteContextual(input,true);}
                if(input.Order||input.Transfer||input.Recover||input.Pulse){actions++;if(lastFire&&!input.Fire)attackInterruptions++;if(lastMove.sqrMagnitude>.01f&&input.Move.sqrMagnitude<=.01f)moveInterruptions++;}
                lastFire=input.Fire;lastMove=input.Move;V before=W.Player.Position;S.Step(.01f,input);elapsed+=.01f;walked+=V.Distance(before,W.Player.Position);ticks++;Assert.IsFalse(S.Defeated,"Integrated driver defeated at "+output);
                bool has=false,seen=false;foreach(var e in W.Enemies)if(e.Alive&&e.Shooter){has=true;if(physics.Visible(e.Position,W.Player.Position))seen=true;}if(seen)visible+=.01f;else if(has)occluded+=.01f;
                if(ticks%5==0)frames.Add(Frame.From(W,elapsed));
                if(traceImages&&images<12&&elapsed-lastImage>.035f&&W.Projectiles.Exists(p=>p.Own&&p.Deflected&&p.Active)){Capture("trayectoria-"+images.ToString("D2"));images++;lastImage=elapsed;}
            }
            public void Wait(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds/.01f);i++)Step(default);}
            bool Danger(){foreach(var e in W.Enemies)if(e.Alive&&e.AttackState==1&&e.AttackRemaining<.25f){if(e.Role==EnemyRole.Marker&&V.Distance(W.Player.Position,e.AttackPoint)<1.6f)return true;if(e.Role!=EnemyRole.Marker&&V.Distance(W.Player.Position,e.Position)<(e.Shooter||e.Role==EnemyRole.Rusher?8:2))return true;}return false;}
            public void Move(V goal,bool attackRusher=true)
            {
                int budget=1800;while(V.Distance(W.Player.Position,goal)>.12f&&budget-->0){var r=W.Enemies.Find(e=>e.Alive&&(e.Role==EnemyRole.Rusher||!e.Shooter));V dir=(goal-W.Player.Position).normalized;Step(new FrameInput{Move=dir,Aim=r!=null?r.Position-W.Player.Position:dir,Fire=attackRusher&&r!=null,Dodge=Danger()});}
                Assert.Greater(budget,0,"Blocked integrated waypoint "+goal.x+","+goal.y+" at "+W.Player.Position.x+","+W.Player.Position.y);
            }
            public void Fight(bool repeatWind=false)
            {
                V last=W.Player.Position,escapeDir=V.zero;float stuck=0,escape=0;int budget=15000;
                while(!W.Completed&&budget-->0){Combatant target=null;float best=float.MaxValue;foreach(var e in W.Enemies)if(e.Alive){float score=V.Distance(W.Player.Position,e.Position)+(e.Shooter?5:0);if(score<best){best=score;target=e;}}
                    V delta=target.Position-W.Player.Position;float desired=W.Needle.Kind==NeedleKind.Close?.9f:3.2f;V move=delta.magnitude>desired?delta.normalized:delta.magnitude<desired-.3f?-delta.normalized:V.zero;
                    foreach(var e in W.Enemies)if(e.Alive&&e.Role==EnemyRole.Marker&&e.AttackState==1&&V.Distance(W.Player.Position,e.AttackPoint)<1.6f)move=V.Distance(W.Player.Position,e.AttackPoint)<.05f?V.Perpendicular(delta.normalized):(W.Player.Position-e.AttackPoint).normalized;
                    if(escape<=0&&(stuck>.15f||!physics.Visible(W.Player.Position,target.Position)&&delta.magnitude<5)){escape=.65f;escapeDir=V.Perpendicular(delta.normalized);if(W.Player.Position.y>2.5f)escapeDir=-escapeDir;}
                    if(escape>0){move=escapeDir;escape-=.01f;}V pos=W.Player.Position;if(pos.y>3.7f&&move.y>0)move=new V(move.x,-1);if(pos.y< -3.7f&&move.y<0)move=new V(move.x,1);if(pos.x>8.7f&&move.x>0)move=new V(-1,move.y);if(pos.x< -8.7f&&move.x<0)move=new V(1,move.y);
                    Step(new FrameInput{Move=move,Aim=delta,Fire=true,Dodge=Danger(),Order=repeatWind&&W.Heart.Location==HeartLocation.Receiver&&!W.Bellows.Busy&&W.Heart.Cooldown<=.00001f});stuck=V.Distance(last,W.Player.Position)<.0025f&&move.sqrMagnitude>.1f?stuck+.01f:0;last=W.Player.Position;
                }Assert.IsTrue(W.Completed,"Integrated combat timeout "+output);
            }
            void Transfer(string id)
            {
                V dir=W.ReceiverPosition(W.Receiver(id))-W.Player.Position;if(h.CursorSelection)h.SelectContextReceiver(dir,W.ReceiverPosition(W.Receiver(id)),true);else h.SendMessage("SelectReceiver",dir);if(h.Selected==id)selectionsValid++;else selectionsInvalid++;Assert.AreEqual(id,h.Selected);Assert.IsFalse(S.AtDoor,"Current E would dispatch service/door rather than transfer at this position");
                Step(h.ContextualControls?h.RouteContextual(new FrameInput{Aim=dir},true):new FrameInput{Aim=dir,Transfer=true,Receiver=h.Selected});Wait(.26f);Assert.AreEqual(HeartLocation.Receiver,W.Heart.Location);
            }
            public void StartWind(){Transfer("Fuelle");Step(h.ContextualControls?h.RouteContextual(default,true):new FrameInput{Order=true});Wait(.36f);Assert.AreEqual(WorkPhase.Working,W.Bellows.Phase);}
            public void Recover(){Step(new FrameInput{Recover=true});Assert.IsFalse(W.Bellows.Busy);Wait(.3f);Assert.AreEqual(HeartLocation.Frame,W.Heart.Location);}
            public void Relay()
            {
                StartWind();Capture("01-fuelle");traceImages=true;
                for(int i=0;i<125;i++)Step(new FrameInput{Aim=new V(0,1),Fire=true,Dodge=Danger()});Assert.GreaterOrEqual(Count("projectile.deflected"),2);Assert.Less(W.Enemies[0].Health,48);if(h.SinergiaSignals)Assert.Greater(h.Presentation.RedirectedImpacts,0);
                Recover();Wait(.12f);StartWind();for(int i=0;i<60;i++)Step(new FrameInput{Aim=new V(0,1),Fire=true,Dodge=Danger()});Recover();traceImages=false;Capture("02-recuperado");
            }
            public void CartApproach()
            {
                V stand=new V(-1,2);Move(stand);
                for(int i=0;i<400&&W.Enemies.Exists(e=>e.Role==EnemyRole.Rusher&&e.Alive);i++){var r=W.Enemies.Find(e=>e.Role==EnemyRole.Rusher&&e.Alive);V d=stand-W.Player.Position;Step(new FrameInput{Move=d.magnitude>.12f?d.normalized:V.zero,Aim=r.Position-W.Player.Position,Fire=true});}
                Move(stand);Transfer("Carro");var shooter=W.Enemies.Find(e=>e.Id=="lanzadera.aire");int budget=800;while(budget-->0&&!(shooter.AttackState==1&&V.Dot(shooter.Aim,(W.Player.Position-shooter.Position).normalized)>.999f))Step(default);Assert.Greater(budget,0);
                Step(h.ContextualControls?h.RouteContextual(default,true):new FrameInput{Order=true});Wait(5.2f);Assert.AreEqual(1,W.Cart.Position);Assert.IsTrue(movedCover);Capture("01-carro");Recover();Move(new V(-1,.5f));
            }
            public void Capture(string name)
            {
                h.SendMessage("Paint");h.Presentation.Tick(0);var rt=new RenderTexture(1280,720,24);var old=RenderTexture.active;var target=h.View.targetTexture;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);
                try{h.View.targetTexture=rt;h.View.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),t.EncodeToPNG());}
                finally{h.View.targetTexture=target;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
            }
            public void Save(bool candidate,NeedleKind kind,string strategy,float initial)
            {
                var f=new List<string>();foreach(var p in counts)f.Add(p.Key+":"+p.Value);
                File.WriteAllText(output+"/resultado.json",JsonUtility.ToJson(new Result{contextual=h.ContextualControls,candidate=candidate,needle=kind.ToString(),strategy=strategy,seconds=elapsed,walked=walked,visibleToShooterSeconds=visible,occludedFromShootersSeconds=occluded,initialHealth=initial,health=W.Integrity.Value,completed=W.Completed,fixture=h.FixturePath,telemetry=h.EvidencePath,actions=actions,validSelections=selectionsValid,invalidSelections=selectionsInvalid,activationLatencySum=activationLatency,attackInterruptions=attackInterruptions,moveInterruptions=moveInterruptions,facts=f.ToArray()},true));
                File.WriteAllText(output+"/secuencia.json",JsonUtility.ToJson(new Frames{frames=frames.ToArray()},true));
            }
        }
        [Serializable] public sealed class Result {public bool contextual,candidate,completed;public string needle,strategy,fixture,telemetry;public float seconds,walked,visibleToShooterSeconds,occludedFromShootersSeconds,initialHealth,health;public int actions,validSelections,invalidSelections,attackInterruptions,moveInterruptions;public float activationLatencySum;public string[] facts;public string mode="Integrated FrameInput routed through host contextual resolver and UnityPhysics from Patio; interruptions are zero by scripted scheduling, not observations of human attention; no actor/health writes except separately labelled retry-fixture. Simulated seconds, not performance or human input. Service excluded from combat metrics.";}
        [Serializable] public sealed class Frames {public Frame[] frames;}
        [Serializable] public sealed class Dot {public float x,y,hp;public long execution;public string kind;public bool neutral,deflected;}
        [Serializable] public sealed class Frame
        {
            public float time,x,y,hp,cart;public bool wind;public string heart;public Dot[] enemies,shots;
            public static Frame From(CombatWorld w,float time){var enemies=new List<Dot>();foreach(var e in w.Enemies)enemies.Add(new Dot{x=e.Position.x,y=e.Position.y,hp=e.Health,kind=e.Role.ToString()});var shots=new List<Dot>();foreach(var p in w.Projectiles)if(p.Active)shots.Add(new Dot{x=p.Position.x,y=p.Position.y,execution=p.Execution,kind=p.Own?"needle":"enemy",neutral=p.Team==Team.Neutral,deflected=p.Deflected});return new Frame{time=time,x=w.Player.Position.x,y=w.Player.Position.y,hp=w.Integrity.Value,cart=w.Cart.Position,wind=w.Bellows.Phase==WorkPhase.Working,heart=w.Heart.Location.ToString(),enemies=enemies.ToArray(),shots=shots.ToArray()};}
        }
    }
}
