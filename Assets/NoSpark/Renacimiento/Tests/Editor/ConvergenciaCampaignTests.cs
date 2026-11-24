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
    public sealed class ConvergenciaCampaignTests:ReviewTestScope
    {
        [UnityTest] public IEnumerator NewCampaignMixedNeedlesThrough46Rooms()=>Run(NeedleKind.Close);
        [UnityTest,Explicit("Continuation of a preserved CONVERGENCIA synthetic run")] public IEnumerator ResumeEarnedCosturaThroughEnding()=>Run(NeedleKind.Close,true);
        [UnityTest,Explicit("Continuation of a preserved CONVERGENCIA synthetic run")] public IEnumerator ResumeEarnedEndingThroughOptionalRooms()=>Run(NeedleKind.Close,true,true);
        static IEnumerator Run(NeedleKind kind,bool resume=false,bool finalResume=false){
            bool oldExpansion=SessionState.GetBool(ExpansionReview.Key,false);bool oldTrama=SessionState.GetBool(TramaReview.Key,false);bool previous=SessionState.GetBool("NoSpark.Vinculo.V07",false);R01Host h=null;
            string output="D:/Unity/OperacionConvergencia/evidencias/campana-"+kind+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            string profile=Path.Combine(FixtureRepository.AllowedRoot,"v07-integrated-"+Guid.NewGuid().ToString("N"));
            // Normal initial V07 campaign only, no unlocked service/cleared enemy/health fixture.
            if(resume){
             const string root="D:/Unity/OperacionForja/F03.1/ReviewRuns/f04-test-350e48b7e7aa4331925eb33b9570a4db";
             ReviewStorageBootstrap.Release();ReviewRoot.Configure(root,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,root);SessionState.SetBool(ReviewStorageBootstrap.ReopenKey,true);
             profile=root+"/Fixtures/v07-integrated-835d765165914e849af31f98bdf82637";
             using(var repo=new FixtureRepository(profile,WorldGraph.CosturaContent)){var earned=repo.Load();Assert.IsTrue(earned.ArchiveRestored&&earned.Irrigated&&earned.HeatRestored);if(finalResume){Assert.AreEqual(StableIds.Bank,earned.Temporary.Space);Assert.IsTrue(earned.FinalRestored);Assert.IsTrue(WorldGraph.Has(earned.Restorations,WorldGraph.CosturaRelay));}else{Assert.AreEqual(WorldGraph.CosturaScreens,earned.Temporary.Space);Assert.AreEqual(2,earned.CosturaPriority);}}
            }else {using(var repo=new FixtureRepository(profile,WorldGraph.CosturaContent))repo.Commit(new SaveData{Content=WorldGraph.CosturaContent},0);}
            File.WriteAllText(output+"/campaign-identity.json",JsonUtility.ToJson(new Identity{profile=profile,root=ReviewRoot.Root,resumed=resume},true));
            try{
                SessionState.SetBool(CosturaReview.Key,true);SessionState.SetBool(FinalReview.Key,true);SessionState.SetBool("NoSpark.Vinculo.V07",true);SessionState.SetBool(TramaReview.Key,true);SessionState.SetBool(ExpansionReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=profile;
                yield return new EnterPlayMode(false);h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;h.Session.SetPaused(false);
                var d=new Driver(h,output);var s=h.Session;Assert.IsTrue(s.FoundryCampaign);if(finalResume)goto OptionalRooms;if(!resume){Assert.IsTrue(s.Safe);Assert.IsTrue(s.Select(kind,PulseForm.Original));
                d.Move(GameSession.TesaPosition+new V(-.7f,0));Assert.IsTrue(s.Interact());d.Capture("00-tesa");d.Door(StableIds.Encounter);d.Fight();d.Wait(2.1f);
                d.Move(new V(4.5f,1));d.Move(s.ServicePosition);Assert.IsTrue(s.Interact());d.Door(StableIds.Beyond);d.Door(WorldGraph.Regulator);
                d.Move(new V(-3.7f,3.6f));d.Move(new V(-2.7f,1.25f));d.Work("Fuelle");d.Wait(.2f);d.Move(new V(.15f,1.25f));d.Recover();d.Wait(.4f);
                d.Move(VinculoMechanism.LatchPosition);Assert.IsTrue(s.Interact());d.Move(VinculoMechanism.ClosurePosition);Assert.IsTrue(s.Interact());
                d.Move(new V(.1f,2.85f));d.Move(new V(-2,2.85f));d.Wait(2.1f);d.Move(new V(-2.7f,1.25f));d.Work("Fuelle");d.Wait(1.8f);Assert.IsTrue(s.State.AirRestored);d.Wait(.4f);
                d.Move(new V(-3.7f,3.7f));d.Move(new V(-6,3.7f));d.Door(StableIds.Beyond);d.Door(WorldGraph.Passage);d.Door(StableIds.Bank);d.Door(WorldGraph.Passage);d.Door(StableIds.Beyond);d.Door(WorldGraph.FoundryEntry);d.Capture("01-entrada");
                foreach(string room in new[]{WorldGraph.FoundryStore,WorldGraph.FoundryPressure,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain}){
                    d.Door(room);d.Fight();d.Capture("02-"+room);d.Wait(2.1f);
                    if(room==WorldGraph.FoundryOvens||room==WorldGraph.FoundryRegulation||room==WorldGraph.FoundryMain){
                        if(room==WorldGraph.FoundryRegulation){d.Move(s.Combat.CartPosition+new V(-1.4f,0));d.Work("Carro");d.Wait(2.6f);Assert.Greater(s.Combat.Cart.Position,.8f);d.Recover();}
                        d.Move(s.Combat.BellowsPosition+new V(-.5f,0));d.Work("Fuelle");d.Wait(1.8f);d.Wait(.4f);Assert.IsTrue(s.State.Valid());
                    }
                }
                Assert.IsTrue(s.State.HeatRestored);d.Door(StableIds.Bank);Assert.IsTrue(s.State.TesaSupportRestored);Assert.IsTrue(s.Safe);Assert.IsTrue(s.Select(NeedleKind.Thrown,PulseForm.Original));d.Move(GameSession.TesaPosition+new V(-.7f,0));Assert.IsTrue(s.Interact());d.Capture("03-tesa-cuenco");
                
                // The expansion follows the complete V07 journey, no pre-unlocked save or state mutation.
                d.Door(WorldGraph.FoundryMain);d.Door(WorldGraph.FoundryRegulation);d.Door(WorldGraph.FoundryEntry);d.Door(WorldGraph.Delivery);
                d.Move(GameSession.JunPosition+new V(-.7f,0));Assert.IsTrue(s.Interact());d.Capture("04-jun-seco");
                yield return CaptureSettled(h,output,"04-jun-seco-gameview");
                d.Door(WorldGraph.Beds);d.Fight();d.Wait(2.1f);d.Move(new V(-7,-4.5f));Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.SecretPath));
                d.Door(WorldGraph.Head);d.Fight();d.Wait(2.1f);d.Move(GameSession.ExpansionLatch);Assert.IsTrue(s.Interact());Assert.IsFalse(s.State.WaterRestored||s.State.Irrigated);d.Capture("05-cabecera-seca");
                d.Door(WorldGraph.Rim);d.Capture("06-cornisa");d.Door(WorldGraph.Gates);d.Fight();d.Wait(2.1f);
                d.Move(GameSession.ExpansionControl);Assert.IsTrue(s.Interact());d.Move(GameSession.ExpansionLatch);Assert.IsTrue(s.Interact());d.Wait(1.1f);Assert.IsFalse(s.ExpansionBarrierClosed);d.Capture("07-compuerta-abierta");
                d.Door(WorldGraph.Spillway);d.Fight();d.Wait(2.1f);d.Capture("07b-aliviadero");d.Door(WorldGraph.Gates);d.Door(WorldGraph.Gallery);d.Fight();d.Wait(2.1f);d.Move(new V(-7,-4.5f));Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.Memory));
                d.Door(WorldGraph.Bridge);d.Fight();d.Wait(2.1f);d.Move(GameSession.ExpansionControl);Assert.IsTrue(s.Interact());
                d.Move(s.Combat.CartPosition+new V(-1.4f,0));d.Work("Carro");d.Wait(2.6f);Assert.Greater(s.Combat.Cart.Position,.8f);d.Recover();d.Wait(.4f);
                d.Move(GameSession.ExpansionLatch);Assert.IsTrue(s.Interact());d.Wait(1.1f);Assert.IsFalse(s.ExpansionBarrierClosed);d.Capture("08-pasarela");
                d.Door(WorldGraph.Pump);d.Capture("09-bomba-antes");d.Fight();d.Wait(2.1f);Assert.IsFalse(s.State.WaterRestored);d.Capture("09-bomba-resuelta");
                d.Door(WorldGraph.Distributor);d.Move(s.Combat.BellowsPosition+new V(-.5f,0));d.Work("Fuelle");d.Wait(2.2f);Assert.IsTrue(s.State.WaterRestored);Assert.IsFalse(s.State.Irrigated);
                d.Move(new V(-7,-4.5f));Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.WaterPost));d.Capture("10-agua-distribuida");
                d.Door(WorldGraph.Head);Assert.IsFalse(s.State.Irrigated);d.Capture("11-regreso-antes-riego");
                d.Move(s.Combat.BellowsPosition+new V(-.5f,0));d.Work("Fuelle");d.Wait(2.2f);Assert.IsTrue(s.State.Irrigated);d.Capture("11-riego-confirmado");
                yield return CaptureSettled(h,output,"11-riego-gameview");
                d.Door(WorldGraph.Delivery);d.Move(GameSession.JunPosition+new V(-.7f,0));Assert.IsTrue(s.Interact());d.Capture("12-jun-trabaja");
                d.Door(WorldGraph.Head);d.Door(WorldGraph.Distributor);Assert.IsFalse(s.RouteCompleted);
                d.Door(WorldGraph.EchoEntrance);d.Move(GameSession.EcosRecordPosition);Assert.IsTrue(s.Interact());Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoFiche));
                d.Door(WorldGraph.EchoTurns);d.Fight();d.Wait(2.1f);Assert.IsFalse(s.EcosConfirmed(WorldGraph.EchoTurn));d.Move(s.Combat.CartPosition+new V(-1.4f,0));d.Work("Carro");d.Wait(2.6f);d.Recover();d.Wait(2.1f);d.Move(GameSession.EcosConsoleB);Assert.IsTrue(s.Interact());Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoTurn));
                d.Door(WorldGraph.EchoMemories);d.Fight();d.Wait(2.1f);d.Move(GameSession.EcosRecordPosition);Assert.IsTrue(s.Interact());Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoRecord));
                d.Door(WorldGraph.EchoAuthorization);d.Fight();d.Wait(2.1f);d.Move(GameSession.EcosConsoleA);Assert.IsTrue(s.Interact());d.Move(s.Combat.BellowsPosition+new V(-.5f,0));d.Work("Fuelle");d.Move(GameSession.EcosConsoleB);d.Wait(.8f);Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoPermit));d.Wait(2.1f);
                d.Door(WorldGraph.EchoWorkshop);d.Move(GameSession.SiraPosition+new V(-.7f,0));Assert.IsTrue(s.Interact());Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoSira));
                d.Door(StableIds.Bank);Assert.AreEqual(100,s.Combat.Integrity.Value);d.Door(WorldGraph.EchoWorkshop);
                d.Door(WorldGraph.EchoDepot);d.Fight();d.Wait(2.1f);d.Move(GameSession.EcosConsoleA);Assert.IsTrue(s.Interact());d.Move(s.Combat.CartPosition+new V(-1.4f,0));d.Work("Carro");d.Wait(2.6f);d.Recover();d.Wait(2.1f);d.Move(GameSession.EcosConsoleB);Assert.IsTrue(s.Interact());Assert.IsTrue(s.EcosConfirmed(WorldGraph.EchoSent));
                d.Door(WorldGraph.EchoAntechamber);d.Move(GameSession.EcosRecordPosition);Assert.IsTrue(s.Interact());Assert.IsTrue(s.State.ArchiveRestored);Assert.AreEqual(28,s.State.DiscoveredSpaces.Length);
                yield return CaptureSettled(h,output,"ecos-antesala-gameview");
                // All original services were earned above. Reach the optional eight rooms by real open doors.
                d.Route(WorldGraph.FoundryStore);d.Door(WorldGraph.CosturaEntrance);d.Move(GameSession.CosturaCluePosition);Assert.IsTrue(s.Interact());d.Move(GameSession.CosturaClothPosition);Assert.IsTrue(s.Interact());
                d.Door(WorldGraph.CosturaGallery);d.Move(GameSession.CosturaCluePosition);Assert.IsTrue(s.Interact());d.Move(GameSession.CosturaClothPosition);Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaClue));
                d.Door(WorldGraph.CosturaWorkshop);d.Move(GameSession.CosturaLever);Assert.IsTrue(s.Interact());Assert.IsTrue(s.CosturaMoldAligned);d.Move(GameSession.CosturaCluePosition);Assert.IsTrue(s.Interact());
                d.Door(WorldGraph.CosturaDestinations);}
                if(s.State.Temporary.Space==WorldGraph.CosturaDestinations){d.Move(GameSession.CosturaClothPosition);Assert.IsTrue(s.Interact());d.Move(GameSession.CosturaDesk);Assert.IsTrue(s.Interact());d.Wait(.3f);Assert.IsTrue(s.Interact());d.Wait(2.6f);Assert.AreEqual(2,s.State.CosturaPriority);
                yield return CaptureSettled(h,output,"costura-reparto-legitimo");
                d.Door(WorldGraph.CosturaScreens);}
                Assert.AreEqual(WorldGraph.CosturaScreens,s.State.Temporary.Space);d.Move(new V(-1,-2.6f));for(int i=0;i<35;i++)d.Step(new FrameInput{Aim=V.right,Fire=i==0});d.Move(new V(4.7f,-3));d.Fight();d.Wait(2.2f);
                d.Door(WorldGraph.CosturaAgreement);d.Move(GameSession.CosturaDesk);Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaAccord));
                d.Door(WorldGraph.CosturaGuardian);var guardian=s.Combat.Enemies.Find(e=>e.Role==EnemyRole.LoadDistributor);
                for(int phase=0;phase<2;phase++){
                 if(phase==1){d.Move(GameSession.CosturaLever);Assert.IsTrue(s.Interact());Assert.AreEqual(1,s.Combat.ScreenOrientation);}
                 d.Move(phase==0?new V(7,-3):new V(-1,5));int budget=1200;
                 while(guardian.Health>1-phase&&budget-->0)d.Step(new FrameInput{Aim=guardian.Position-s.Combat.Player.Position,Fire=guardian.AttackState==3});Assert.Greater(budget,0,"costura delivery "+phase);
                }
                Assert.IsTrue(s.Combat.Completed);d.Wait(2.2f);d.Door(WorldGraph.CosturaContinuation);d.Move(GameSession.CosturaDesk);Assert.IsTrue(s.Interact());d.Wait(.3f);Assert.IsTrue(s.Interact());d.Wait(2.6f);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay));Assert.IsFalse(s.State.FinalRestored);
                yield return CaptureSettled(h,output,"costura-relevo-legitimo");d.Door(WorldGraph.Delivery);d.Route(WorldGraph.EchoAntechamber);

                d.Door(WorldGraph.FinalThreshold);d.Move(GameSession.FinalConsole);Assert.IsTrue(s.Interact());
                d.Door(WorldGraph.FinalRegulators);d.Move(GameSession.FinalConsole);Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.FinalLocal));
                d.Door(WorldGraph.FinalLoom);d.Move(GameSession.FinalConsole);Assert.IsTrue(s.Interact());Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.FinalCertificate));d.Capture("final-telar");
                d.Door(WorldGraph.FinalQuiet);d.Capture("final-quietud");d.Fight();d.Wait(2.1f);Assert.IsFalse(s.State.FinalRestored);d.Move(GameSession.FinalRegulatorPosition);Assert.IsTrue(s.Interact());
                d.Move(s.Combat.BellowsPosition+new V(-.5f,0));d.Work("Fuelle");d.Wait(2.2f);Assert.IsTrue(s.State.FinalRestored);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);d.Capture("final-restauracion");
                d.Door(StableIds.Bank);Assert.IsTrue(s.RouteCompleted);d.Move(GameSession.TesaPosition+new V(-.7f,0));Assert.IsTrue(s.Interact());Assert.IsTrue(s.FinalSitting);d.Capture("final-cuenco");
                yield return CaptureSettled(h,output,"final-epilogo-gameview");
                d.Door(WorldGraph.FinalRegulators);d.Door(WorldGraph.FinalLoom);d.Door(WorldGraph.FinalQuiet);Assert.IsTrue(s.Combat.Completed);d.Door(StableIds.Bank);Assert.IsTrue(s.RouteCompleted);Assert.AreEqual(40,s.State.DiscoveredSpaces.Length);
                
                OptionalRooms:
                // New optional routes use the same ordinary physical driver, after the common ending.
                foreach(string optional in new[]{WorldGraph.Tendal,WorldGraph.Molds,WorldGraph.Grafts,WorldGraph.Weights,WorldGraph.Letter,WorldGraph.Relay}){
                    d.Route(optional);d.Fight();d.Wait(2.1f);d.Move(GameSession.EvolutionDesk);Assert.IsTrue(s.Interact());
                    if(optional==WorldGraph.Grafts){d.Move(s.Combat.BellowsPosition+new V(-.5f,0));d.Work("Fuelle");d.Wait(2.2f);}
                    int index=WorldGraph.EvolutionIndex(optional);Assert.IsTrue(WorldGraph.Has(s.State.Restorations,WorldGraph.EvolutionDiscoveries[index]));Assert.IsTrue(s.State.Valid());
                    yield return CaptureSettled(h,output,"evolution-"+index+"-gameview");d.Capture("evolution-"+index);
                }
                d.Route(StableIds.Bank);Assert.AreEqual(46,s.State.DiscoveredSpaces.Length);Assert.IsTrue(s.RouteCompleted);Assert.IsTrue(s.State.FinalRestored);
                File.WriteAllText(output+"/ecos-state.json",JsonUtility.ToJson(s.State,true));d.Capture("13-patio-consecuencia");
                yield return CaptureSettled(h,output,"13-patio-gameview");

                long revision=s.State.Revision;d.Save();h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();
                using(var repo=new FixtureRepository(profile,WorldGraph.CosturaContent))using(var reopen=new GameSession(new TestPhysics(),repo,costura:true)){Assert.AreEqual(revision,reopen.State.Revision);Assert.IsTrue(reopen.RouteCompleted&&reopen.State.Valid());}
                using(var lease=new FileStream(Path.Combine(profile,"writer.lock"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
                File.WriteAllText(output+"/reopen.json","{\"passed\":true,\"checksumViaRepository\":true,\"writerReleased\":true,\"human\":false}");
            }finally{if(h&&h.Session!=null){File.WriteAllText(output+"/last-state.json",JsonUtility.ToJson(h.Session.State,true));File.WriteAllText(output+"/last-live.json",JsonUtility.ToJson(new Live{hp=h.Session.Combat.Integrity.Value,space=h.Session.State.Temporary.Space,tick=h.Session.Tick},true));}SessionState.SetBool(CosturaReview.Key,false);SessionState.SetBool(FinalReview.Key,false);if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool("NoSpark.Vinculo.V07",previous);SessionState.SetBool(TramaReview.Key,oldTrama);SessionState.SetBool(ExpansionReview.Key,oldExpansion);}
        }
        static IEnumerator CaptureSettled(R01Host h,string output,string name){
            Assert.IsFalse(h.Session.Paused,"Gameplay was paused before the controlled capture");
            long tickBefore=h.Session.Tick;string stateBefore=JsonUtility.ToJson(h.Session.State);
            Time.timeScale=0;h.Input.Map.Disable();h.Session.SetPaused(false);yield return null;h.Presentation.Tick(1);
            yield return TramaPresentationTests.Capture(h,output,name);
            bool pausedByFocus=h.Session.Paused;
            h.enabled=false;h.Input.Map.Enable();h.Session.SetPaused(false);Time.timeScale=1;
            Assert.AreEqual(tickBefore,h.Session.Tick,"Capture must not advance gameplay");Assert.AreEqual(stateBefore,JsonUtility.ToJson(h.Session.State),"Capture must not change progress");
            File.WriteAllText(output+"/"+name+"-focus.json",JsonUtility.ToJson(new CaptureFocus{tick=tickBefore,pausedByFocus=pausedByFocus},true));
            foreach(var file in Directory.GetFiles(output,name+"*.json")){string raw=File.ReadAllText(file);File.WriteAllText(file,raw.Replace("synthetic state;","integrated ordinary FrameInput route from new synthetic campaign;"));}
        }
        [Serializable] sealed class Identity {public string profile,root;public bool resumed;}
        [Serializable] sealed class Live {public float hp;public string space;public long tick;}
        [Serializable] sealed class CaptureFocus {public long tick;public bool pausedByFocus;public string source="Controlled GameView focus/resolution change only. Domain ticks and snapshot unchanged. Gameplay steps independently assert not paused and advancing tick.";}
        sealed class Driver {
            readonly R01Host h;readonly string output;readonly UnityPhysics physics;int ticks;float simulated;GameSession S=>h.Session;CombatWorld W=>S.Combat;
            public Driver(R01Host h,string output){this.h=h;this.output=output;Transform cart=null;foreach(var t in h.GetComponentsInChildren<SolidTag>())if(t.name=="Carro")cart=t.transform;physics=new UnityPhysics(cart);}
            public void Step(FrameInput f){Assert.IsFalse(S.Paused,"Unexpected gameplay pause outside controlled capture");long previous=S.Tick;S.Step(.02f,f);Assert.Greater(S.Tick,previous,"Gameplay tick did not advance");ticks++;simulated+=.02f;Assert.IsFalse(S.Defeated,"Defeated in "+S.State.Temporary.Space+" output="+output);}
            public void Wait(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds/.02f);i++)Step(default);}
            bool Clear(V a,V b,float padding=.025f)=>!physics.SolidEntry(a,b,W.Player.Radius+padding).HasValue;
            // Search the real Collider2D projections; paths only produce ordinary movement input.
            V Next(V goal){
                V p=W.Player.Position;if(Clear(p,goal))return goal;
                float cell=.5f;int nx=W.Room!=null?51:37,ny=W.Room!=null?27:17;float left=-(nx-1)*cell/2,bottom=-(ny-1)*cell/2;
                int start=Mathf.Clamp(Mathf.RoundToInt((p.x-left)/cell),0,nx-1)+nx*Mathf.Clamp(Mathf.RoundToInt((p.y-bottom)/cell),0,ny-1),end=Mathf.Clamp(Mathf.RoundToInt((goal.x-left)/cell),0,nx-1)+nx*Mathf.Clamp(Mathf.RoundToInt((goal.y-bottom)/cell),0,ny-1);
                Func<int,V> point=i=>new V(left+i%nx*cell,bottom+i/nx*cell);var prev=new int[nx*ny];for(int i=0;i<prev.Length;i++)prev[i]=-1;var q=new Queue<int>();q.Enqueue(start);prev[start]=start;
                while(q.Count>0&&prev[end]<0){int a=q.Dequeue();foreach(int offset in new[]{-1,1,-nx,nx}){int b=a+offset;if(b<0||b>=prev.Length||offset==-1&&a%nx==0||offset==1&&a%nx==nx-1||prev[b]>=0)continue;if(!Clear(a==start?p:point(a),point(b),a==start?0:.025f))continue;prev[b]=a;q.Enqueue(b);}}
                if(prev[end]<0)return p;int n=end;while(prev[n]!=start&&n!=start)n=prev[n];return point(n);
            }
            public void Move(V goal){int budget=3000;V waypoint=goal;while(V.Distance(W.Player.Position,goal)>.13f&&budget-->0){if(budget%8==0||V.Distance(W.Player.Position,waypoint)<.13f)waypoint=Next(goal);Step(new FrameInput{Move=(waypoint-W.Player.Position).normalized,Aim=V.right});}Assert.Greater(budget,0,"Blocked move "+goal.x+","+goal.y+" at "+W.Player.Position.x+","+W.Player.Position.y+" in "+S.State.Temporary.Space);}
            public void Route(string destination){
                var queue=new Queue<string>();var prev=new Dictionary<string,string>();queue.Enqueue(S.State.Temporary.Space);prev[S.State.Temporary.Space]=null;
                while(queue.Count>0){string id=queue.Dequeue();if(id==destination)break;foreach(var e in S.Connections)if(e.From==id&&S.RouteOpen(e)&&!prev.ContainsKey(e.To)){prev[e.To]=id;queue.Enqueue(e.To);}}
                Assert.IsTrue(prev.ContainsKey(destination),"Route "+destination);var path=new List<string>();for(string id=destination;id!=S.State.Temporary.Space;id=prev[id])path.Insert(0,id);foreach(string id in path)Door(id);
            }
            public void Door(string destination){Wait(.3f);var edge=Array.Find(S.Connections,e=>e.From==S.State.Temporary.Space&&e.To==destination);Assert.IsNotNull(edge);Move(edge.Door);Assert.IsTrue(S.Interact(),"Door "+destination);Assert.AreEqual(destination,S.State.Temporary.Space,"Crossed a different door");h.SendMessage("Rebuild");File.AppendAllText(output+"/transiciones.jsonl",JsonUtility.ToJson(new Live{hp=W.Integrity.Value,space=S.State.Temporary.Space,tick=S.Tick})+"\n");File.WriteAllText(output+"/checkpoint.json",NoSpark.Renacimiento.Persistence.FixtureRepository.Encode(S.State));}
            public void Work(string id){V pos=W.ReceiverPosition(W.Receiver(id));h.SelectContextReceiver(pos-W.Player.Position,pos,true);Assert.AreEqual(id,h.Selected);Step(h.RouteContextual(default,true));Wait(.3f);Assert.AreSame(W.Receiver(id),W.Heart.Host);Step(h.RouteContextual(default,true));}
            public void Recover(){Step(new FrameInput{Recover=true});Wait(.3f);}
            public void Fight(){
                int budget=15000;V waypoint=W.Player.Position;float update=0;
                while(!W.Completed&&budget-->0){Combatant target=null;float best=float.MaxValue;foreach(var e in W.Enemies)if(e.Alive){float score=V.Distance(W.Player.Position,e.Position)+(e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.Stapler&&W.Enemies.Exists(a=>a.Alive&&a.Role==EnemyRole.Shuttle)?30:0);if(score<best){target=e;best=score;}}
                    V delta=target.Position-W.Player.Position;float range=W.Needle.Kind==NeedleKind.Close?1.05f:3;
                    V goal=target.Position-delta.normalized*range;
                    if(target.Role==EnemyRole.Porter||(target.Role==EnemyRole.Quietud||target.Role==EnemyRole.FurnaceBell||target.Role==EnemyRole.WaterPump)){V side=V.Perpendicular(target.Aim);if(V.Dot(side,W.Player.Position-target.Position)<0)side=-side;goal=target.Position+side*range;}
                    else if(!physics.Visible(W.Player.Position,target.Position)){
                        float score=float.MaxValue;for(int i=0;i<16;i++){V candidate=target.Position+V.Rotate(V.right,i*22.5f)*range;
                            if(!Clear(candidate,candidate+new V(.001f,0))||!physics.Visible(candidate,target.Position))continue;
                            float distance=V.Distance(candidate,W.Player.Position);if(distance<score){score=distance;goal=candidate;}
                        }
                    }
                    bool danger=false;foreach(var e in W.Enemies)if(e.Alive&&e.AttackState==1){
                        if(e.Role==EnemyRole.Marker&&V.Distance(W.Player.Position,e.AttackPoint)<1.7f){goal=W.Player.Position+(W.Player.Position-e.AttackPoint).normalized*2;if(V.Distance(W.Player.Position,goal)<.1f)goal=W.Player.Position+new V(0,2);danger=true;}
                        else if(e.Role!=EnemyRole.Marker&&V.Distance(W.Player.Position,e.Position)<(e.Shooter?8:3))danger=true;
                    }
                    if(update<=0){waypoint=Next(goal);update=.16f;}update-=.02f;
                    V move=V.Distance(W.Player.Position,goal)>.15f?(waypoint-W.Player.Position).normalized:V.zero;
                    Step(new FrameInput{Move=move,Aim=delta,Fire=true,Dodge=danger});
                }
                if(!W.Completed){Capture("timeout-"+S.State.Temporary.Space);string actors="";foreach(var e in W.Enemies)actors+=e.Id+" hp="+e.Health+" pos="+e.Position.x+","+e.Position.y+"; ";File.WriteAllText(output+"/timeout.txt","player="+W.Player.Position.x+","+W.Player.Position.y+" "+actors);}
                Assert.IsTrue(W.Completed,"Fight timeout "+S.State.Temporary.Space);Wait(.1f);
            }
            public void Capture(string name){
                h.SendMessage("Paint");h.Presentation.Tick(0);var rt=new RenderTexture(1350,689,24);var old=RenderTexture.active;var target=h.View.targetTexture;var t=new Texture2D(1350,689,TextureFormat.RGB24,false);
                try{h.View.targetTexture=rt;h.View.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1350,689),0,0);t.Apply();File.WriteAllBytes(output+"/"+name+".png",t.EncodeToPNG());}
                finally{h.View.targetTexture=target;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
            }
            public void Save()=>File.WriteAllText(output+"/route.json","{\"passed\":true,\"ticks\":"+ticks+",\"simulatedSeconds\":"+simulated.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"human\":false,\"mode\":\"FrameInput, one GameSession, real UnityPhysics, no teleport, damage API or progress writes; Camera.Render excludes OnGUI\"}");
        }
    }
}
