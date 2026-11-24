using System;
using System.Collections;
using System.Collections.Generic;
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
    public sealed class VinculoAdventureRuntimeTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator PhysicalPanelCancellationAndSafeReturnFixture()=>Run(true,NeedleKind.Thrown);
        [UnityTest] public IEnumerator CompleteRouteThrown()=>Run(false,NeedleKind.Thrown);
        [UnityTest] public IEnumerator CompleteRouteClose()=>Run(false,NeedleKind.Close);
        [UnityTest] public IEnumerator NoConversationLongReturn()=>Run(false,NeedleKind.Thrown,true);
        static IEnumerator Run(bool fixture,NeedleKind kind,bool skip=false)
        {
            bool oldA=SessionState.GetBool("NoSpark.Vinculo.V02",false);
            bool oldV=SessionState.GetBool("NoSpark.Vinculo.V01",false),oldD=SessionState.GetBool("NoSpark.Despertar.Enabled",false),oldS=SessionState.GetBool("NoSpark.Sinergia.S01",false);
            int oldF=SessionState.GetInt("NoSpark.Sinergia.S02",0);
            string output="D:/Unity/OperacionVinculo/V02/evidencias/"+(fixture?"physical-fixture-":"integrated-"+kind+"-")+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"vinculo-v02-qa");
            if(fixture){using(var repo=new FixtureRepository(profile)){var d=new SaveData();d.Restorations=new[]{StableIds.Lighting};d.UnlockedRoutes=new[]{WorldGraph.East};d.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.Regulator};d.DiscoveredSpaces=new[]{StableIds.Bank,StableIds.Encounter,StableIds.Beyond,WorldGraph.Regulator};d.Temporary.Space=d.Checkpoint=WorldGraph.Regulator;d.Temporary.EncounterCleared=true;repo.Commit(d,0);}}
            R01Host h=null;Driver driver=null;
            try{
                SessionState.SetBool("NoSpark.Vinculo.V02",!fixture);SessionState.SetBool("NoSpark.Vinculo.V01",true);SessionState.SetBool("NoSpark.Despertar.Enabled",true);SessionState.SetBool("NoSpark.Sinergia.S01",true);SessionState.SetInt("NoSpark.Sinergia.S02",1);
                EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Session.SetPaused(false);
                Assert.IsTrue(h.Session.Vinculo&&h.ContextualControls&&h.CursorSelection&&h.SinergiaSignals);
                driver=new Driver(h,output,fixture);var s=h.Session;
                if(!fixture){
                    Assert.AreEqual(TesaPose.Stopped,s.TesaState);driver.Capture("00-tesa-detenida");
                    if(!skip){driver.Move(GameSession.TesaPosition+new V(-.65f,0));Assert.IsTrue(s.Interact());Assert.AreEqual(TesaPose.Attention,s.TesaState);driver.Capture("01-interaccion");}
                    driver.Step(new FrameInput{Move=V.right});Assert.AreEqual(TesaPose.Stopped,s.TesaState);
                    Assert.IsTrue(s.Select(kind,PulseForm.Original));
                    driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();driver.Fight();driver.Wait(2.1f);
                    driver.Move(new V(4.5f,1));driver.Move(new V(5.8f,2.6f));Assert.IsTrue(s.Interact());Assert.IsTrue(s.State.Restored);
                    driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();
                    Assert.IsTrue(s.VinculoAdventure&&s.EnvironmentalWork&&s.Calm);Assert.IsEmpty(s.Combat.Enemies);
                    Assert.IsFalse(WorldGraph.Has(s.State.ClearedSpaces,WorldGraph.Regulator));Assert.IsFalse(s.State.Temporary.EncounterCleared);
                    Assert.AreEqual(0,driver.Transfers,"No tactical loan before the environmental need");
                    driver.Capture("02-ventilacion-tranquila");

                }
                Assert.IsTrue(driver.PanelSolid);Assert.IsTrue(driver.ReturnSolid);driver.Capture("02-panel-cerrado");
                if(fixture){
                    // Positions are arranged only in this explicitly labelled collision fixture.
                    s.Combat.Player.Position=new V(-1.6f,1.25f);var blocked=driver.Physics.Move(s.Combat.Player.Position,s.Combat.Player.Radius,new V(1.3f,0));Assert.Less(blocked.x,-1.3f);
                    s.Combat.Player.Position=new V(-2.7f,1.25f);driver.StartWind();driver.Wait(.02f);driver.Recover();driver.Wait(.5f);Assert.IsTrue(driver.PanelSolid);Assert.IsFalse(s.State.AirRestored);
                    driver.Wait(2.1f);s.Combat.Player.Position=new V(-2.7f,1.25f);driver.StartWind();driver.Wait(.2f);Assert.IsFalse(driver.PanelSolid);
                    s.Combat.Player.Position=new V(-1,1.25f);driver.Recover();driver.Wait(.5f);Assert.IsFalse(driver.PanelSolid,"Collider must not close over the player");
                    driver.Capture("03-fixture-ocupacion-segura");s.Combat.Player.Position=new V(-.3f,1.25f);driver.Wait(.5f);Assert.IsTrue(driver.PanelSolid);
                    driver.Move(VinculoMechanism.LatchPosition);Assert.IsTrue(s.Interact());Assert.IsFalse(driver.ReturnSolid);driver.Move(new V(-2,2.85f));driver.Capture("04-fixture-retorno");
                    driver.Wait(2.1f);s.Combat.Player.Position=new V(-2.7f,1.25f);driver.StartWind();driver.Wait(.2f);
                    // Arranged occupancy fixture: wind otherwise moves the actor out of the panel naturally.
                    for(int i=0;i<210;i++){s.Combat.Player.Position=new V(-1,1.25f);driver.Step(default);}Assert.IsFalse(driver.PanelSolid);Assert.AreEqual(WorkPhase.Ready,s.Combat.Bellows.Phase);Assert.AreEqual(HeartLocation.Receiver,s.Combat.Heart.Location);Assert.IsFalse(s.State.AirRestored);
                    driver.Capture("04b-fixture-fin-natural-ocupado");s.Combat.Player.Position=new V(-.3f,1.25f);driver.Wait(.5f);Assert.IsTrue(driver.PanelSolid);
                    for(int i=0;i<8&&!s.Defeated;i++){s.Combat.DamagePlayer(25);s.Step(.66f,default);}Assert.IsTrue(s.Defeated);Assert.IsTrue(s.Retry());driver.Rebuild();Assert.IsTrue(driver.PanelSolid&&driver.ReturnSolid);Assert.IsFalse(s.RegulatorMechanism.Prepared);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
                    driver.Capture("04c-fixture-reintento-seguro");driver.Move(new V(-8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();Assert.IsTrue(driver.PanelSolid&&driver.ReturnSolid);
                }
                // Both full routes now use actual movement, contextual transfer/order and physical collision.
                driver.Move(new V(-3.7f,3.6f));driver.Move(new V(-2.7f,1.25f));driver.StartWind();driver.Wait(.18f);
                Assert.IsFalse(driver.PanelSolid);driver.Capture("05-apertura-viento-real");
                driver.Move(new V(.15f,1.25f));Assert.Greater(s.Combat.Player.Position.x,-.4f);driver.Capture("06-cruce");
                driver.Recover();driver.Wait(.4f);Assert.IsTrue(driver.PanelSolid);Assert.IsFalse(s.State.AirRestored);
                driver.Move(VinculoMechanism.LatchPosition);Assert.IsTrue(s.Interact());Assert.IsTrue(s.RegulatorMechanism.ReturnOpen);Assert.IsFalse(driver.ReturnSolid);
                driver.Move(VinculoMechanism.ClosurePosition);Assert.IsTrue(s.Interact());Assert.IsTrue(s.RegulatorMechanism.Prepared);driver.Capture("07-cierre-preparado");
                driver.Move(new V(.1f,2.85f));driver.Move(new V(-2,2.85f));driver.Capture("08-latido-recuperado-retorno");
                driver.Wait(2.1f);driver.Move(new V(-2.7f,1.25f));driver.StartWind();driver.Wait(1.8f);
                Assert.IsTrue(s.State.AirRestored&&s.RegulatorMechanism.Restored);driver.Wait(.4f);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsFalse(driver.PanelSolid||driver.ReturnSolid);driver.Capture("09-regulador-restaurado");
                driver.Wait(2.1f);driver.Move(new V(-3.7f,3.7f));driver.Move(new V(-6,3.7f));driver.Move(new V(-8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();
                if(skip){driver.Move(new V(-8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();driver.Move(new V(-8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();Assert.AreEqual(4,s.State.DiscoveredSpaces.Length);}
                else{driver.Move(new V(0,-3.6f));Assert.IsTrue(s.Interact());driver.Rebuild();driver.Move(new V(0,-3.6f));Assert.IsTrue(s.Interact());driver.Rebuild();}
                Assert.IsTrue(s.Safe);if(!fixture){Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(VinculoStage.Complete,s.AdventureStage);Assert.AreEqual(s.Objective,h.Presentation.VisibleObjective);Assert.AreEqual("Tarea principal completada",h.Presentation.CompletionTitle);}
                driver.Move(GameSession.TesaPosition+new V(-.7f,0));driver.Wait(1.2f);Assert.AreEqual(TesaPose.Mending,s.TesaState);Assert.AreEqual(1,h.Presentation.TesaCount);driver.Capture("10-tesa-trabajando");
                if(!skip){Assert.IsTrue(s.Interact());Assert.IsTrue(s.TesaResponding);driver.Capture("11-respuesta-cuenco");}driver.Step(new FrameInput{Move=V.right});Assert.AreEqual(TesaPose.Mending,s.TesaState);
                // A normal departure and return proves reconstruction, without requiring a dialogue flag.
                driver.Wait(2.1f);driver.Move(new V(8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();driver.Move(new V(-8.1f,0));Assert.IsTrue(s.Interact());driver.Rebuild();
                Assert.AreEqual(TesaPose.Mending,s.TesaState);Assert.AreEqual(1,h.Presentation.TesaCount);driver.Capture("12-reconstruccion-tesa");
                long revision=s.State.Revision;driver.Save();h.ReleaseForReview();Assert.IsTrue(h.ResourcesReleased);driver.Dispose();driver=null;
                yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
                using(var repo=new FixtureRepository(profile))using(var reopened=new GameSession(new TestPhysics(),repo,vinculo:true,vinculoAdventure:!fixture)){Assert.IsTrue(reopened.State.Valid()&&reopened.State.AirRestored);Assert.AreEqual(revision,reopened.State.Revision);Assert.AreEqual(2,reopened.State.Schema);Assert.AreEqual(TesaPose.Mending,reopened.TesaState);}
                using(var lease=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                File.WriteAllText(output+"/reopen.json","{\"passed\":true,\"checksumViaRepository\":true,\"writerReleased\":true,\"schema\":2,\"human\":false}");
            }finally{driver?.Dispose();if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool("NoSpark.Vinculo.V02",oldA);SessionState.SetBool("NoSpark.Vinculo.V01",oldV);SessionState.SetBool("NoSpark.Despertar.Enabled",oldD);SessionState.SetBool("NoSpark.Sinergia.S01",oldS);SessionState.SetInt("NoSpark.Sinergia.S02",oldF);}
        }
        sealed class Driver:IDisposable
        {
            readonly R01Host h;readonly string output;readonly bool fixture;readonly List<string> facts=new List<string>();int ticks,captures;float elapsed;
            public UnityPhysics Physics {get;}
            public int Transfers {get;private set;}
            GameSession S=>h.Session;CombatWorld W=>S.Combat;
            public bool PanelSolid=>Find("V01 · panel físico").enabled;
            public bool ReturnSolid=>Find("V01 · retorno físico").enabled;
            BoxCollider2D Find(string name){foreach(var tag in h.GetComponentsInChildren<SolidTag>())if(tag.name==name)return tag.GetComponent<BoxCollider2D>();throw new Exception(name);}
            public Driver(R01Host host,string path,bool isFixture){h=host;output=path;fixture=isFixture;Transform cart=null;foreach(var tag in h.GetComponentsInChildren<SolidTag>())if(tag.name=="Carro")cart=tag.transform;Physics=new UnityPhysics(cart);S.Changed+=Fact;}
            void Fact(Fact f){if(f.Kind=="transfer.accepted")Transfers++;if(f.Kind.StartsWith("vinculo.")||f.Kind.StartsWith("tesa.")||f.Kind=="restoration.confirmed")facts.Add(ticks+":"+f.Kind+":"+f.Detail);}
            public void Dispose()=>S.Changed-=Fact;
            public void Rebuild(){h.SendMessage("Rebuild");h.SendMessage("Paint");}
            public void Step(FrameInput f){S.Step(.01f,f);ticks++;elapsed+=.01f;Assert.IsFalse(S.Defeated,"Driver defeated "+output);}
            public void Wait(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds/.01f);i++)Step(default);}
            bool Danger(){foreach(var e in W.Enemies)if(e.Alive&&e.AttackState==1&&e.AttackRemaining<.25f){if(e.Role==EnemyRole.Marker&&V.Distance(W.Player.Position,e.AttackPoint)<1.6f)return true;if(e.Role!=EnemyRole.Marker&&V.Distance(W.Player.Position,e.Position)<(e.Shooter||e.Role==EnemyRole.Rusher?8:2))return true;}return false;}
            public void Move(V goal)
            {
                int budget=1800;while(V.Distance(W.Player.Position,goal)>.12f&&budget-->0){var r=W.Enemies.Find(e=>e.Alive&&(e.Role==EnemyRole.Rusher||!e.Shooter));V dir=(goal-W.Player.Position).normalized;Step(new FrameInput{Move=dir,Aim=r!=null?r.Position-W.Player.Position:dir,Fire=r!=null,Dodge=Danger()});}
                Assert.Greater(budget,0,"Blocked waypoint "+goal.x+","+goal.y+" at "+W.Player.Position.x+","+W.Player.Position.y);
            }
            public void Fight()
            {
                V last=W.Player.Position,escapeDir=V.zero;float stuck=0,escape=0;int budget=15000;
                while(!W.Completed&&budget-->0){Combatant target=null;float best=float.MaxValue;foreach(var e in W.Enemies)if(e.Alive){float score=V.Distance(W.Player.Position,e.Position)+(e.Shooter?5:0);if(score<best){best=score;target=e;}}
                    V delta=target.Position-W.Player.Position;float desired=W.Needle.Kind==NeedleKind.Close?.9f:3.2f;V move=delta.magnitude>desired?delta.normalized:delta.magnitude<desired-.3f?-delta.normalized:V.zero;
                    foreach(var e in W.Enemies)if(e.Alive&&e.Role==EnemyRole.Marker&&e.AttackState==1&&V.Distance(W.Player.Position,e.AttackPoint)<1.6f)move=V.Distance(W.Player.Position,e.AttackPoint)<.05f?V.Perpendicular(delta.normalized):(W.Player.Position-e.AttackPoint).normalized;
                    if(escape<=0&&(stuck>.15f||!Physics.Visible(W.Player.Position,target.Position)&&delta.magnitude<5)){escape=.65f;escapeDir=V.Perpendicular(delta.normalized);if(W.Player.Position.y>2.5f)escapeDir=-escapeDir;}
                    if(escape>0){move=escapeDir;escape-=.01f;}V pos=W.Player.Position;if(pos.y>3.7f&&move.y>0)move=new V(move.x,-1);if(pos.y< -3.7f&&move.y<0)move=new V(move.x,1);if(pos.x>8.7f&&move.x>0)move=new V(-1,move.y);if(pos.x< -8.7f&&move.x<0)move=new V(1,move.y);
                    Step(new FrameInput{Move=move,Aim=delta,Fire=true,Dodge=Danger()});stuck=V.Distance(last,W.Player.Position)<.0025f&&move.sqrMagnitude>.1f?stuck+.01f:0;last=W.Player.Position;
                }Assert.IsTrue(W.Completed,"Combat timeout "+output);
            }
            public void StartWind()
            {
                V dir=W.BellowsPosition-W.Player.Position;h.SelectContextReceiver(dir,W.BellowsPosition,true);Assert.AreEqual("Fuelle",h.Selected);
                Step(h.RouteContextual(new FrameInput{Aim=dir},true));Wait(.26f);Assert.AreSame(W.Bellows,W.Heart.Host);Assert.IsFalse(W.Bellows.Busy);
                Step(h.RouteContextual(default,true));Wait(.36f);Assert.AreEqual(WorkPhase.Working,W.Bellows.Phase);
            }
            public void Recover(){Step(new FrameInput{Recover=true});Assert.IsFalse(W.Bellows.Busy);Wait(.3f);Assert.AreEqual(HeartLocation.Frame,W.Heart.Location);}
            public void Capture(string name)
            {
                h.SendMessage("Paint");h.Presentation.Tick(0);var rt=new RenderTexture(1280,720,24);var old=RenderTexture.active;var target=h.View.targetTexture;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);
                try{h.View.targetTexture=rt;h.View.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();File.WriteAllBytes(Path.Combine(output,name+".png"),t.EncodeToPNG());captures++;}
                finally{h.View.targetTexture=target;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
                File.WriteAllText(Path.Combine(output,name+".json"),JsonUtility.ToJson(new CaptureState{fixture=fixture,space=S.State.Temporary.Space,tesa=h.Presentation.TesaVisualState,air=S.State.AirRestored,panelOpen=S.RegulatorMechanism?.Open??false,returnOpen=S.RegulatorMechanism?.ReturnOpen??false,x=W.Player.Position.x,y=W.Player.Position.y,heart=W.Heart.Location.ToString()},true));
            }
            public void Save()=>File.WriteAllText(output+"/sequence.json",JsonUtility.ToJson(new Result{fixture=fixture,needle=W.Needle.Kind.ToString(),ticks=ticks,simulatedSeconds=elapsed,captures=captures,facts=facts.ToArray(),telemetry=h.EvidencePath,profile=h.FixturePath},true));
        }
        [Serializable] sealed class CaptureState{public bool fixture,air,panelOpen,returnOpen;public string space,tesa,heart;public float x,y;public string source="Real Camera.Render on active Play host, no OnGUI; automation, not human";}
        [Serializable] sealed class Result{public bool fixture;public string needle,telemetry,profile;public int ticks,captures;public float simulatedSeconds;public string[] facts;public string mode="Integrated FrameInput on single session and UnityPhysics. Full routes start at Patio with no position/health/state writes. Physical fixture separately identified. No human or performance certification.";}
    }
}
