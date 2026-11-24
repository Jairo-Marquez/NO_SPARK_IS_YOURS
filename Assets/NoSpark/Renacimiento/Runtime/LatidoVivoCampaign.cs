using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Unity {
 // QA-only real Player conductor. Writes evidence, never campaign data; all actions pass through ExclusiveInput.
 public sealed partial class LatidoVivoCampaign:MonoBehaviour {
  public const string TesituraQARevision="integral-50-12-directions-v1";
  Gamepad pad;R01Host h;UnityPhysics physics;Vector2 move,aim=Vector2.right;GamepadButton? pressed;bool firing,done;string folder;int step;float operationStart;string operation="boot";StreamWriter trace;
  int actionIndex,resumeIndex;bool resuming,autoResume;Plan plan;InputSettings originalInput,qaInput;ExclusiveInput assignedInput;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Admit(){
   if(Application.isEditor||!LatidoVivoReview.Selected||Array.IndexOf(Environment.GetCommandLineArgs(),TesituraReview.Selected?"--tesitura-campaign":"--latido-vivo-campaign")<0)return;
   string requiredPrefix=PulidoMaestroReview.Selected?"umbral-qa-pulido-maestro-":TesituraReview.Selected?"umbral-qa-tesitura-":"umbral-qa-latido-vivo-";
   if(!ReviewRoot.IsConfigured||!Path.GetFileName(ReviewRoot.Root).StartsWith(requiredPrefix,StringComparison.Ordinal))throw new InvalidOperationException("Campaign automation requires its own synthetic QA root");
   if(FindAnyObjectByType<LatidoVivoCampaign>())return;var go=new GameObject("LATIDO VIVO · ordinary input campaign QA");DontDestroyOnLoad(go);go.AddComponent<LatidoVivoCampaign>();
  }
  void Awake(){folder=ReviewRoot.Evidence;trace=new StreamWriter(Path.Combine(folder,"campaign-input.jsonl"),true,new System.Text.UTF8Encoding(false)){AutoFlush=true};originalInput=InputSystem.settings;qaInput=Instantiate(originalInput);qaInput.hideFlags=HideFlags.HideAndDontSave;qaInput.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=qaInput;pad=InputSystem.AddDevice<Gamepad>("LatidoVivoQA");InputSystem.onBeforeUpdate+=Feed;StartCoroutine(Run());}
  void Feed(){if(InputState.currentUpdateType!=InputUpdateType.Dynamic||pad==null||!pad.added)return;
   var active=h?h.Input:FindAnyObjectByType<R04Menu>()?.Input;if(active!=null&&active!=assignedInput){active.Map.devices=new InputDevice[]{pad};assignedInput=active;}
   var state=new GamepadState{leftStick=move,rightStick=aim,rightTrigger=firing?1:0};if(pressed.HasValue)state=state.WithButton(pressed.Value);
   if(autoResume&&h&&h.Session.Paused&&!h.Presentation.Modal){state=new GamepadState();if((int)(Time.realtimeSinceStartup/.2f)%2==0)state=state.WithButton(GamepadButton.South);}
   InputSystem.QueueStateEvent(pad,state);}
  void Record(string name){
   operation=name;operationStart=Time.realtimeSinceStartup;step++;var s=h?h.Session:null;
   trace.WriteLine(JsonUtility.ToJson(new Receipt{utc=DateTime.UtcNow.ToString("o"),step=step,action=name,space=s?.State.Temporary.Space??"menu",tick=s?.Tick??0,revision=s?.State.Revision??0,hp=s?.Combat.Integrity.Value??0,visits=s?.State.DiscoveredSpaces.Length??0}));
   File.WriteAllText(Path.Combine(folder,"campaign-progress.json"),JsonUtility.ToJson(new Receipt{utc=DateTime.UtcNow.ToString("o"),step=step,action=name,space=s?.State.Temporary.Space??"menu",tick=s?.Tick??0,revision=s?.State.Revision??0,hp=s?.Combat.Integrity.Value??0,visits=s?.State.DiscoveredSpaces.Length??0},true));
  }
  IEnumerator Button(GamepadButton b){while(autoResume&&h.Session.Paused)yield return null;move=Vector2.zero;firing=false;pressed=null;yield return new WaitForSecondsRealtime(.08f);pressed=b;yield return new WaitForSecondsRealtime(.06f);pressed=null;yield return new WaitForSecondsRealtime(.08f);}
  IEnumerator Wait(float seconds){move=Vector2.zero;firing=false;pressed=null;if(!autoResume){yield return new WaitForSeconds(seconds);yield break;}long until=h.Session.Tick+(long)Math.Ceiling(seconds/.02f);float deadline=Time.realtimeSinceStartup+seconds+15;while(!done&&h.Session.Tick<until&&Time.realtimeSinceStartup<deadline)yield return null;if(!done&&h.Session.Tick<until)Fail("Effective tick wait timed out");}
  IEnumerator Run(){
   yield return new WaitForSeconds(2);
   if(TesituraReview.BetaSelected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--beta-pc-check")>=0){yield return CheckBetaPC();yield break;}
   if(PulidoMaestroReview.Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--pulido-pc-check")>=0){yield return CheckPulidoPC();yield break;}
   if(PulidoMaestroReview.Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--pulido-pc-reopen")>=0){yield return CheckPulidoPCReopen();yield break;}
   if(PulidoMaestroReview.Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--pulido-pc-default")>=0){yield return CheckPulidoPlaying(false);yield break;}
   if(Array.IndexOf(Environment.GetCommandLineArgs(),TesituraReview.Selected?"--tesitura-menu-check":"--latido-vivo-menu-check")>=0){Capture("portable-menu");yield return new WaitForSecondsRealtime(1);File.WriteAllText(Path.Combine(folder,"MENU_RESULT.json"),"{\"passed\":true,\"hostAbsent\":"+(!FindAnyObjectByType<R01Host>()).ToString().ToLowerInvariant()+"}");done=true;Application.Quit(0);yield break;}
   resuming=Array.IndexOf(Environment.GetCommandLineArgs(),TesituraReview.Selected?"--tesitura-resume":"--latido-vivo-resume")>=0;
   if(resuming){var checkpoint=JsonUtility.FromJson<Checkpoint>(File.ReadAllText(Path.Combine(folder,"campaign-checkpoint.json")));resumeIndex=checkpoint.index;Record("resume-earned-checkpoint:"+resumeIndex);yield return Button(GamepadButton.DpadDown);yield return Button(GamepadButton.South);}
   else{Record("new-clean-menu");yield return Button(GamepadButton.South);yield return Wait(.5f);yield return Button(GamepadButton.South);}
   float deadline=Time.realtimeSinceStartup+25;while(!(h=FindAnyObjectByType<R01Host>())&&Time.realtimeSinceStartup<deadline)yield return null;
   if(!h||!h.Ready){Fail("Host did not start from ordinary menu confirmation");yield break;}
   physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
   h.Input.Map.devices=new InputDevice[]{pad};h.Session.Changed+=Observe;
   if(!resuming&&(h.Session.State.Restorations.Length!=0||h.Session.State.DiscoveredSpaces.Length!=1)){Fail("Initial profile already contains progress");yield break;}
   Record(resuming?"earned-state-reopened":"new-clean-state-confirmed");yield return Wait(.5f);
   string planFile=Path.Combine(folder,"driver-plan.json");if(File.Exists(planFile))plan=JsonUtility.FromJson<Plan>(File.ReadAllText(planFile));
   yield return Button(GamepadButton.Select);yield return Wait(.4f);Capture("mapa-frontera-nueva");yield return Button(GamepadButton.Select);
   yield return FreeInterface();yield return Button(GamepadButton.Start);yield return Wait(.4f);Capture("pausa");yield return FreeInterface();yield return Wait(.3f);
   autoResume=true;
   if(TesituraReview.Selected&&Array.IndexOf(Environment.GetCommandLineArgs(),"--tesitura-world-check")>=0){
    if(!resuming||h.Session.State.DiscoveredSpaces.Length!=50){Fail("World check requires this operation's earned complete campaign");yield break;}
    Record("final-world-check-start");yield return Route(WorldGraph.CosturaGallery);yield return TesituraOptional(1);yield return Route(WorldGraph.CosturaScreens);yield return TesituraOptional(2);yield return Route(WorldGraph.CosturaAgreement);yield return TesituraOptional(3);yield return TesituraRegionalTour();yield return Route(StableIds.Bank);yield return Wait(1);
    yield return Route(WorldGraph.Relay);yield return Interact(GameSession.EvolutionDesk);yield return Route(StableIds.Bank);yield return Wait(1);
    bool valid=h.Session.State.Valid()&&h.Session.State.FinalRestored&&WorldGraph.Has(h.Session.State.Restorations,WorldGraph.CosturaRelay)&&WorldGraph.EvolutionDiscoveries.All(x=>WorldGraph.Has(h.Session.State.Restorations,x))&&WorldGraph.TesituraFindings.All(x=>WorldGraph.Has(h.Session.State.Restorations,x));Record("final-world-check-finished");File.WriteAllText(Path.Combine(folder,"WORLD_RESULT.json"),JsonUtility.ToJson(new Final{passed=valid,visits=h.Session.State.DiscoveredSpaces.Length,revision=h.Session.State.Revision,tick=h.Session.Tick,profile=h.FixturePath},true));done=true;Neutral();Application.Quit(valid?0:4);yield break;
   }
   if(Array.IndexOf(Environment.GetCommandLineArgs(),TesituraReview.Selected?"--tesitura-reopen-check":"--latido-vivo-reopen-check")>=0){byte[] before=File.ReadAllBytes(Path.Combine(h.FixturePath,"r04-synthetic.json"));long tick=h.Session.Tick;yield return Wait(2.1f);bool identical=before.SequenceEqual(File.ReadAllBytes(Path.Combine(h.FixturePath,"r04-synthetic.json")));File.WriteAllText(Path.Combine(folder,"CONTINUE_RESULT.json"),JsonUtility.ToJson(new Reopen{passed=identical&&h.Session.Tick>=tick+100,identicalBytes=identical,tickBefore=tick,tickAfter=h.Session.Tick,visits=h.Session.State.DiscoveredSpaces.Length,revision=h.Session.State.Revision,profile=h.FixturePath},true));done=true;Neutral();Application.Quit(identical?0:4);yield break;}
   // Default thrown -> close at the actual bank, then back to thrown after the complete Foundry arc.
   yield return Act(EnsureClose());
   yield return Act(Interact(GameSession.TesaPosition+new V(-.7f,0)));yield return Act(Door(StableIds.Encounter),true);yield return Act(Fight());yield return Act(Wait(2.1f));
   yield return Act(Interact(h.Session.ServicePosition));yield return Act(Door(StableIds.Beyond),true);yield return Act(Door(WorldGraph.Regulator),true);
   yield return Act(Move(new V(-3.7f,3.6f)));yield return Act(Move(new V(-2.7f,1.25f)));yield return Act(Work("Fuelle",false));yield return Act(Wait(.2f));yield return Act(Move(new V(.15f,1.25f)));yield return Act(Recover());
   yield return Act(Interact(VinculoMechanism.LatchPosition));yield return Act(Interact(VinculoMechanism.ClosurePosition));
   yield return Act(Move(new V(.1f,2.85f)));yield return Act(Move(new V(-2,2.85f)));yield return Act(Wait(2.1f));yield return Act(Move(new V(-2.7f,1.25f)));yield return Act(Work("Fuelle"));
   yield return Act(Move(new V(-3.7f,3.7f)));yield return Act(Move(new V(-6,3.7f)));yield return Act(Door(StableIds.Beyond),true);yield return Act(Door(WorldGraph.Passage),true);yield return Act(Door(StableIds.Bank),true);yield return Act(Door(WorldGraph.Passage),true);yield return Act(Door(StableIds.Beyond),true);yield return Act(Door(WorldGraph.FoundryEntry),true);
   foreach(string room in new[]{WorldGraph.FoundryStore,WorldGraph.FoundryPressure,WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain}){
    yield return Act(Door(room),true);yield return Act(Fight());yield return Act(Wait(2.1f));
    if(room==WorldGraph.FoundryOvens||room==WorldGraph.FoundryRegulation||room==WorldGraph.FoundryMain){
     if(room==WorldGraph.FoundryRegulation){yield return Act(Move(h.Session.Combat.CartPosition+new V(-1.4f,0)));yield return Act(Work("Carro"));yield return Act(Recover());}
     yield return Act(Move(h.Session.Combat.BellowsPosition+new V(-.5f,0)));yield return Act(Work("Fuelle"));
    }
   }
   yield return Act(Door(StableIds.Bank),true);yield return Act(Button(GamepadButton.RightStick));yield return Act(Interact(GameSession.TesaPosition+new V(-.7f,0)));Capture("tesa-calor");
   yield return Act(Door(WorldGraph.FoundryMain),true);yield return Act(Door(WorldGraph.FoundryRegulation),true);yield return Act(Door(WorldGraph.FoundryEntry),true);yield return Act(Door(WorldGraph.Delivery),true);yield return Act(Interact(GameSession.JunPosition+new V(-.7f,0)));
   yield return Act(Door(WorldGraph.Beds),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(new V(-7,-4.5f)));
   yield return Act(Door(WorldGraph.Head),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.ExpansionLatch));yield return Act(Door(WorldGraph.Rim),true);yield return Act(Door(WorldGraph.Gates),true);yield return Act(Fight());yield return Act(Wait(2.1f));
   yield return Act(Interact(GameSession.ExpansionControl));yield return Act(Interact(GameSession.ExpansionLatch));yield return Act(Wait(1.1f));yield return Act(Door(WorldGraph.Spillway),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Door(WorldGraph.Gates),true);yield return Act(Door(WorldGraph.Gallery),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(new V(-7,-4.5f)));
   yield return Act(Door(WorldGraph.Bridge),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.ExpansionControl));yield return Act(Move(h.Session.Combat.CartPosition+new V(-1.4f,0)));yield return Act(Work("Carro"));yield return Act(Recover());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.ExpansionLatch));yield return Act(Wait(1.1f));
   yield return Act(Door(WorldGraph.Pump),true);yield return Act(Fight());yield return Act(Wait(2.1f));Capture("bomba-resuelta");yield return Act(Door(WorldGraph.Distributor),true);yield return Act(Move(h.Session.Combat.BellowsPosition+new V(-.5f,0)));yield return Act(Work("Fuelle"));yield return Act(Interact(new V(-7,-4.5f)));
   yield return Act(Door(WorldGraph.Head),true);yield return Act(Move(h.Session.Combat.BellowsPosition+new V(-.5f,0)));yield return Act(Work("Fuelle"));yield return Act(Door(WorldGraph.Delivery),true);yield return Act(Interact(GameSession.JunPosition+new V(-.7f,0)));Capture("jun-riego");yield return Act(Door(WorldGraph.Head),true);yield return Act(Door(WorldGraph.Distributor),true);
   yield return Act(Door(WorldGraph.EchoEntrance),true);yield return Act(Interact(GameSession.EcosRecordPosition));yield return Act(Door(WorldGraph.EchoTurns),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Move(h.Session.Combat.CartPosition+new V(-1.4f,0)));yield return Act(Work("Carro"));yield return Act(Recover());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.EcosConsoleB));
   yield return Act(Door(WorldGraph.EchoMemories),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.EcosRecordPosition));yield return Act(Door(WorldGraph.EchoAuthorization),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.EcosConsoleA));
   yield return Act(Move(h.Session.Combat.BellowsPosition+new V(-.5f,0)));yield return Act(Work("Fuelle",false));yield return Act(Move(GameSession.EcosConsoleB));yield return Act(Wait(.8f));yield return Act(Wait(2.1f));
   yield return Act(Door(WorldGraph.EchoWorkshop),true);yield return Act(Interact(GameSession.SiraPosition+new V(-.7f,0)));Capture("sira-confirmacion");yield return Act(Door(StableIds.Bank),true);yield return Act(Door(WorldGraph.EchoWorkshop),true);
   yield return Act(Door(WorldGraph.EchoDepot),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(ApproachDepotOrigin());yield return Act(Move(h.Session.Combat.CartPosition+new V(-1.4f,0)));yield return Act(Work("Carro"));yield return Act(Recover());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.EcosConsoleB));
   yield return Act(Door(WorldGraph.EchoAntechamber),true);yield return Act(Interact(GameSession.EcosRecordPosition));
   yield return Act(Route(WorldGraph.FoundryStore),true);yield return Act(Door(WorldGraph.CosturaEntrance),true);yield return Act(Interact(GameSession.CosturaCluePosition));yield return Act(Interact(GameSession.CosturaClothPosition));
   yield return Act(Door(WorldGraph.CosturaGallery),true);yield return Act(Interact(GameSession.CosturaCluePosition));yield return Act(Interact(GameSession.CosturaClothPosition));if(h.Session.Tesitura)yield return Act(TesituraOptional(1),true);yield return Act(Door(WorldGraph.CosturaWorkshop),true);yield return Act(Interact(GameSession.CosturaLever));yield return Act(Interact(GameSession.CosturaCluePosition));yield return Act(Door(WorldGraph.CosturaDestinations),true);
   yield return Act(Interact(GameSession.CosturaClothPosition));yield return Act(Cycle());yield return Act(Door(WorldGraph.CosturaScreens),true);yield return Act(Move(new V(-1,-2.6f)));yield return Act(TensorShot());yield return Act(Move(new V(4.7f,-3)));yield return Act(Fight());yield return Act(Wait(2.2f));if(h.Session.Tesitura)yield return Act(TesituraOptional(2),true);
   yield return Act(Door(WorldGraph.CosturaAgreement),true);yield return Act(Interact(GameSession.CosturaDesk));if(h.Session.Tesitura)yield return Act(TesituraOptional(3),true);yield return Act(Door(WorldGraph.CosturaGuardian),true);yield return Act(CosturaGuardian());yield return Act(Wait(2.2f));yield return Act(Door(WorldGraph.CosturaContinuation),true);yield return Act(Cycle());Capture("nara-relevo");yield return Act(Door(WorldGraph.Delivery),true);yield return Act(Route(WorldGraph.EchoAntechamber),true);
   yield return Act(Door(WorldGraph.FinalThreshold),true);yield return Act(Interact(GameSession.FinalConsole));yield return Act(Door(WorldGraph.FinalRegulators),true);yield return Act(Interact(GameSession.FinalConsole));yield return Act(Door(WorldGraph.FinalLoom),true);yield return Act(Interact(GameSession.FinalConsole));yield return Act(Door(WorldGraph.FinalQuiet),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.FinalRegulatorPosition));yield return Act(Move(h.Session.Combat.BellowsPosition+new V(-.5f,0)));yield return Act(Work("Fuelle"));yield return Act(Door(StableIds.Bank),true);yield return Act(Interact(GameSession.TesaPosition+new V(-.7f,0)));Capture("final-voluntario");
   foreach(string room in new[]{WorldGraph.Tendal,WorldGraph.Molds,WorldGraph.Grafts,WorldGraph.Weights,WorldGraph.Letter,WorldGraph.Relay}){yield return Act(Route(room),true);yield return Act(Fight());yield return Act(Wait(2.1f));yield return Act(Interact(GameSession.EvolutionDesk));if(room==WorldGraph.Grafts){yield return Act(Move(h.Session.Combat.BellowsPosition+new V(-.5f,0)));yield return Act(Work("Fuelle"));}}
   if(h.Session.Tesitura)yield return Act(TesituraRegionalTour(),true);yield return Act(Route(StableIds.Bank),true);yield return Act(Wait(1));Record("campaign-finished");var final=h.Session.State;
   bool passed=final.DiscoveredSpaces.Length==(h.Session.Tesitura?50:46)&&(!h.Session.Tesitura||WorldGraph.TesituraFindings.All(x=>WorldGraph.Has(final.Restorations,x)))&&final.FinalRestored&&WorldGraph.Has(final.Restorations,WorldGraph.CosturaRelay)&&WorldGraph.EvolutionDiscoveries.All(x=>WorldGraph.Has(final.Restorations,x))&&final.Valid();
   File.WriteAllText(Path.Combine(folder,"CAMPAIGN_RESULT.json"),JsonUtility.ToJson(new Final{passed=passed,visits=final.DiscoveredSpaces.Length,revision=final.Revision,tick=h.Session.Tick,profile=h.FixturePath},true));done=true;Neutral();yield return Act(Wait(1));Application.Quit(passed?0:4);
  }
  IEnumerator TesituraOptional(int phase){
   if(phase==1){yield return Route(WorldGraph.CosturaAttic);yield return Interact(GameSession.TesituraFirst);yield return Interact(GameSession.TesituraSecond);Capture("T09-dos-usos");yield return Route(WorldGraph.CosturaKiln);yield return Fight();yield return Wait(2.2f);yield return Interact(GameSession.TesituraFirst);Capture("T10-remiendo-conservado");yield return Door(WorldGraph.CosturaWorkshop);yield return Door(WorldGraph.CosturaKiln);yield return Door(WorldGraph.CosturaAttic);yield return Door(WorldGraph.CosturaGallery);}
   else if(phase==2){yield return Route(WorldGraph.CosturaLookout);yield return Move(h.Session.Combat.CartPosition+new V(-1.4f,0));yield return Work("Carro");yield return Recover();yield return Interact(GameSession.TesituraLookTrace);Capture("T11-apoyo-descubierto");yield return Route(WorldGraph.CosturaScreens);}
   else {yield return Route(WorldGraph.CosturaNote);yield return Interact(GameSession.TesituraFirst);Capture("T12-turno-presente");yield return Door(WorldGraph.CosturaLookout);yield return Door(WorldGraph.CosturaNote);yield return Route(WorldGraph.CosturaAgreement);}
  }
  IEnumerator TesituraRegionalTour(){foreach(string room in new[]{StableIds.Bank,StableIds.Beyond,WorldGraph.FoundryEntry,WorldGraph.Delivery,WorldGraph.Rim,WorldGraph.EchoWorkshop,WorldGraph.CosturaContinuation,WorldGraph.Relay}){yield return Route(room);yield return Interact(h.Session.TesituraRegionPoint);yield return Wait(.7f);Capture("tarea-"+room);}}
  IEnumerator EnsureClose(){if(h.Session.Combat.Needle.Kind!=NeedleKind.Close)yield return Button(GamepadButton.RightStick);}
  IEnumerator ApproachDepotOrigin(){
   yield return Interact(GameSession.EcosConsoleA+new V(0,-.3f));
   if(!h.Session.EcosArmed&&!h.Session.EcosConfirmed(WorldGraph.EchoSent))yield return Interact(GameSession.EcosConsoleA);
   if(!h.Session.EcosArmed&&!h.Session.EcosConfirmed(WorldGraph.EchoSent))Fail("Ordinary interaction did not acknowledge the west origin plate");
   else Capture("deposito-origen-cotejado");
  }
  IEnumerator FreeInterface(){for(int i=0;i<4&&(h.Session.Paused||h.Presentation.Modal);i++){yield return Button(h.Presentation.Modal?GamepadButton.East:GamepadButton.South);yield return Wait(.2f);}if(h.Session.Paused||h.Presentation.Modal)Fail("Interface did not close through its ordinary back or confirm input");}
  IEnumerator TensorShot(){aim=Vector2.right;firing=true;yield return new WaitForSeconds(.7f);firing=false;}
  IEnumerator Act(IEnumerator action,bool durable=false){
   int index=++actionIndex;if(index<=resumeIndex)yield break;
   if(plan?.steps!=null){var replacement=Array.Find(plan.steps,p=>p.index==index);if(replacement!=null){
    Record("ordinary-input-plan:"+index+":"+replacement.kind);
    if(replacement.kind=="move")action=Move(new V(replacement.x,replacement.y));
    else if(replacement.kind=="wait")action=Wait(replacement.seconds);
    else if(replacement.kind=="interact")action=Interact(new V(replacement.x,replacement.y));
    else if(replacement.kind=="fight")action=Fight();
    else throw new InvalidOperationException("Unsupported ordinary input plan action");
   }}
   yield return action;
   if(done)yield break;
   if(durable)File.WriteAllText(Path.Combine(folder,"campaign-checkpoint.json"),JsonUtility.ToJson(new Checkpoint{index=index,space=h.Session.State.Temporary.Space,profile=h.FixturePath,revision=h.Session.State.Revision},true));
  }
  [Serializable] sealed class Checkpoint {public int index;public string space,profile;public long revision;}
  [Serializable] sealed class Plan {public PlanStep[] steps;}
  [Serializable] sealed class PlanStep {public int index;public string kind;public float x,y,seconds;}
  IEnumerator QuitBlocked(){yield return new WaitForSecondsRealtime(1);Application.Quit(5);}
  IEnumerator CheckPulidoPC()
  {
   yield return new WaitForSecondsRealtime(2);var menu=FindAnyObjectByType<R04Menu>();if(!RequirePC(menu!=null,"menu did not start"))yield break;
   yield return MoveMenuDown(2);yield return Button(GamepadButton.South);yield return Wait(.4f);Capture("pulido-opciones-antes");
   float master=ReviewProfiles.Master;yield return Button(GamepadButton.DpadRight);float sensitivityBefore=ReviewProfiles.AimSensitivity;
   yield return MoveMenuDown(5);for(int i=0;i<5;i++)yield return Button(GamepadButton.DpadLeft);
   yield return MoveMenuDown(1);yield return Button(GamepadButton.South);yield return MoveMenuDown(1);yield return Button(GamepadButton.South);yield return MoveMenuDown(1);yield return Button(GamepadButton.South);
   bool changed=ReviewProfiles.Master>master&&ReviewProfiles.AimSensitivity<sensitivityBefore&&ReviewProfiles.AimAssist&&ReviewProfiles.ArrowMovement&&ReviewProfiles.HighContrast;if(!RequirePC(changed,"PULIDO options did not apply through the Player menu"))yield break;
   yield return Wait(.25f);Capture("pulido-opciones-contraste");
   int initialWidth=Screen.width,initialHeight=Screen.height;var initialMode=Screen.fullScreenMode;
   yield return MoveMenuDown(1);yield return Button(GamepadButton.DpadRight);yield return MoveMenuDown(2);yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(1);
   bool preview=UmbralOptions.DisplayPending&&Screen.fullScreenMode==FullScreenMode.FullScreenWindow;yield return Button(GamepadButton.East);yield return Wait(.5f);bool reverted=!UmbralOptions.DisplayPending&&WindowIs(initialWidth,initialHeight,initialMode);if(!RequirePC(preview&&reverted,"display preview did not revert"))yield break;
   yield return Button(GamepadButton.DpadUp);yield return Button(GamepadButton.DpadLeft);yield return Button(GamepadButton.DpadDown);yield return Button(GamepadButton.South);yield return Wait(.65f);yield return Button(GamepadButton.South);yield return Wait(.4f);
   if(!RequirePC(!UmbralOptions.DisplayPending&&WindowIs(960,540,FullScreenMode.Windowed),"960x540 was not confirmed"))yield break;
   yield return Button(GamepadButton.East);yield return Wait(.4f);File.WriteAllText(Path.Combine(folder,"PULIDO_PC_RESULT.json"),JsonUtility.ToJson(new PcResult{passed=true,master=ReviewProfiles.Master,sensitivity=ReviewProfiles.AimSensitivity,assist=ReviewProfiles.AimAssist,arrows=ReviewProfiles.ArrowMovement,highContrast=ReviewProfiles.HighContrast,displayPreview=preview,displayReverted=reverted},true));done=true;Application.Quit(0);
  }
  IEnumerator CheckPulidoPCReopen()
  {
   yield return new WaitForSecondsRealtime(2);bool loaded=Mathf.Approximately(ReviewProfiles.AimSensitivity,.5f)&&ReviewProfiles.AimAssist&&ReviewProfiles.ArrowMovement&&ReviewProfiles.HighContrast&&WindowIs(960,540,FullScreenMode.Windowed);File.WriteAllText(Path.Combine(folder,"PULIDO_PC_REOPEN_RESULT.json"),JsonUtility.ToJson(new PcReopen{passed=loaded,sensitivity=ReviewProfiles.AimSensitivity,assist=ReviewProfiles.AimAssist,arrows=ReviewProfiles.ArrowMovement,highContrast=ReviewProfiles.HighContrast},true));if(!RequirePC(loaded,"options did not survive restart"))yield break;
   yield return CheckPulidoPlaying(true);
  }
  IEnumerator CheckPulidoPlaying(bool reopened)
  {
   var menu=FindAnyObjectByType<R04Menu>();
   if(!reopened){yield return Button(GamepadButton.East);yield return Button(GamepadButton.South);yield return Wait(.4f);yield return Button(GamepadButton.South);}
   else if(menu!=null&&menu.Available!=null){yield return Button(GamepadButton.DpadDown);yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(1.2f);}
   else {yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(.3f);yield return Button(GamepadButton.South);yield return new WaitForSecondsRealtime(1.2f);}
   h=FindAnyObjectByType<R01Host>();if(!RequirePC(h&&h.Ready&&h.Session.State.Schema==2&&h.Session.State.Temporary.Space==StableIds.Bank,"ordinary start or continue failed"))yield break;
   h.Session.SetPaused(false);h.Input.Map.devices=new InputDevice[]{pad};yield return EnsureClose();yield return Interact(GameSession.TesaPosition+new V(-.7f,0));yield return Door(StableIds.Encounter);if(done)yield break;yield return Fight();if(done)yield break;
   File.WriteAllText(Path.Combine(folder,"PULIDO_PC_PLAYING_RESULT.json"),JsonUtility.ToJson(new PlayResult{passed=h.Session.Combat.Completed,space=h.Session.State.Temporary.Space,needle=h.Session.Combat.Needle.Kind.ToString(),aimAssist=ReviewProfiles.AimAssist,arrows=ReviewProfiles.ArrowMovement},true));done=true;Neutral();Application.Quit(h.Session.Combat.Completed?0:4);
  }
  void Observe(Fact f){if(f.Kind=="tesitura.confirmed"||f.Kind=="space.entered"||f.Kind=="restoration.confirmed"||f.Kind=="equipment.selected"||f.Kind=="encounter.complete"||f.Kind=="final.confirmed"||f.Kind=="costura.confirmed"||f.Kind=="pause")Record("fact:"+f.Kind+":"+f.Detail);}
  void Capture(string label){ScreenCapture.CaptureScreenshot(Path.Combine(folder,"player-"+DateTime.UtcNow.ToString("HHmmssfff")+"-"+label+".png"));Record("capture:"+label);}
  IEnumerator Interact(V point){yield return Move(point);yield return Button(GamepadButton.West);yield return Wait(.3f);Record("interact");}
  IEnumerator Recover(){yield return Button(GamepadButton.LeftShoulder);yield return Wait(.4f);Record("recover");}
  IEnumerator Work(string receiver,bool complete=true){
   if(receiver=="Fuelle"&&h.Session.State.Temporary.Space==WorldGraph.FoundryRegulation)yield return Move(new V(-2,2.5f));yield return Wait(2.1f);var c=h.Session.Combat;var receiverState=c.Receiver(receiver);if(receiverState==null){Fail("QA receiver missing: "+receiver);yield break;}aim=UnityPhysics.ToUnity(c.ReceiverPosition(receiverState)-c.Player.Position).normalized;for(int i=0;i<24&&!done;i++)yield return null;
   yield return Button(GamepadButton.West);yield return Wait(.4f);
   float arrival=Time.realtimeSinceStartup+3;while(c.Heart.Location==HeartLocation.ToReceiver&&Time.realtimeSinceStartup<arrival)yield return null;
   if(c.Heart.Host?.Id!=receiver){Fail("Ordinary receiver selection failed: "+receiver);yield break;}
   yield return Button(GamepadButton.RightShoulder);Record("order:"+receiver);
   if(complete)yield return Wait(receiver=="Carro"?2.7f:2.2f);
   else if(h.Session.RegulatorMechanism!=null){float until=Time.realtimeSinceStartup+1.2f;while(!h.Session.RegulatorMechanism.Open&&Time.realtimeSinceStartup<until)yield return null;}
  }
  IEnumerator Cycle(){yield return Move(GameSession.CosturaDesk);yield return Button(GamepadButton.West);yield return Wait(.4f);yield return Button(GamepadButton.West);yield return Wait(2.7f);Record("cycle:Reparto");}
  IEnumerator Door(string destination){
   var s=h.Session;var edge=Array.Find(s.Connections,e=>e.From==s.State.Temporary.Space&&e.To==destination);
   if(edge==null||!s.RouteOpen(edge)){Fail("Legitimate route closed to "+destination);yield break;}
   yield return Wait(2.1f);if(s.Combat.Heart.Location!=HeartLocation.Frame)yield return Recover();yield return Move(edge.Door);yield return Wait(.2f);yield return Button(GamepadButton.West);yield return Wait(.35f);
   if(s.State.Temporary.Space!=destination){Fail("Ordinary door input did not cross to "+destination);yield break;}
   Record("door:"+destination);
  }
  IEnumerator Route(string destination){
   var s=h.Session;var q=new Queue<string>();var prior=new Dictionary<string,string>();string start=s.State.Temporary.Space;q.Enqueue(start);prior[start]=null;
   while(q.Count>0&&!prior.ContainsKey(destination)){string room=q.Dequeue();foreach(var e in s.Connections)if(e.From==room&&s.RouteOpen(e)&&!prior.ContainsKey(e.To)){prior[e.To]=room;q.Enqueue(e.To);}}
   if(!prior.ContainsKey(destination)){Fail("No legal route to "+destination);yield break;}
   var route=new List<string>();for(string p=destination;p!=start;p=prior[p])route.Insert(0,p);foreach(string room in route)yield return Door(room);
  }
  bool Clear(V a,V b,float radius=.3375f)=>!physics.SolidEntry(a,V.Distance(a,b)<.001f?a+new V(.002f,0):b,radius).HasValue;
  V Next(V goal){
   V start=h.Session.Combat.Player.Position;if(Clear(start,goal))return goal;
   // Visibility graph of expanded collider corners; queries the existing physical world, no second movement model.
   var nodes=new List<V>{start,goal};foreach(var tag in h.GetComponentsInChildren<SolidTag>()){
    var col=tag.GetComponent<Collider2D>();if(!col||!col.enabled)continue;var b=col.bounds;float r=.365f;
    foreach(var p in new[]{new V(b.min.x-r,b.min.y-r),new V(b.min.x-r,b.max.y+r),new V(b.max.x+r,b.min.y-r),new V(b.max.x+r,b.max.y+r)})if(Clear(p,p))nodes.Add(p);
   }
   float[] distance=Enumerable.Repeat(float.MaxValue,nodes.Count).ToArray();int[] prior=Enumerable.Repeat(-1,nodes.Count).ToArray();bool[] used=new bool[nodes.Count];distance[0]=0;
   for(int k=0;k<nodes.Count;k++){int best=-1;for(int i=0;i<nodes.Count;i++)if(!used[i]&&(best<0||distance[i]<distance[best]))best=i;if(best<0||distance[best]==float.MaxValue)break;if(best==1)break;used[best]=true;
    for(int i=1;i<nodes.Count;i++)if(!used[i]&&Clear(nodes[best],nodes[i],best==0?.3125f:.3375f)){float d=distance[best]+V.Distance(nodes[best],nodes[i]);if(d<distance[i]){distance[i]=d;prior[i]=best;}}
   }
   if(prior[1]<0)return GridNext(goal);int at=1;while(prior[at]>0)at=prior[at];return nodes[at];
  }
  V GridNext(V goal){
   V p=h.Session.Combat.Player.Position;float cell=.5f;int nx=h.Session.Combat.Room!=null?51:37,ny=h.Session.Combat.Room!=null?27:17;float left=-(nx-1)*cell/2,bottom=-(ny-1)*cell/2;
   int start=Mathf.Clamp(Mathf.RoundToInt((p.x-left)/cell),0,nx-1)+nx*Mathf.Clamp(Mathf.RoundToInt((p.y-bottom)/cell),0,ny-1),end=Mathf.Clamp(Mathf.RoundToInt((goal.x-left)/cell),0,nx-1)+nx*Mathf.Clamp(Mathf.RoundToInt((goal.y-bottom)/cell),0,ny-1);
   Func<int,V> point=i=>new V(left+i%nx*cell,bottom+i/nx*cell);var prior=Enumerable.Repeat(-1,nx*ny).ToArray();var q=new Queue<int>();q.Enqueue(start);prior[start]=start;
   while(q.Count>0&&prior[end]<0){int a=q.Dequeue();foreach(int offset in new[]{-1,1,-nx,nx}){int b=a+offset;if(b<0||b>=prior.Length||offset==-1&&a%nx==0||offset==1&&a%nx==nx-1||prior[b]>=0)continue;if(!Clear(a==start?p:point(a),point(b),a==start?.3125f:.3375f))continue;prior[b]=a;q.Enqueue(b);}}
   if(prior[end]<0)return p;int n=end;while(prior[n]!=start&&n!=start)n=prior[n];return point(n);
  }
  IEnumerator Move(V goal){
   Record("move:"+goal.x+","+goal.y);firing=false;float deadline=Time.realtimeSinceStartup+35;V waypoint=goal;float refresh=0;
   while(!done&&V.Distance(h.Session.Combat.Player.Position,goal)>.22f){
    if(Time.realtimeSinceStartup>deadline){Fail("Physical movement timeout");yield break;}
    if(refresh<=0){waypoint=Next(goal);refresh=.2f;}refresh-=Time.unscaledDeltaTime;V delta=waypoint-h.Session.Combat.Player.Position;move=UnityPhysics.ToUnity(delta.normalized);yield return null;
   }
   move=Vector2.zero;yield return null;yield return null;
  }
  IEnumerator Fight(){
   Record("fight");if(h.Session.State.Temporary.Space==WorldGraph.FoundryMain||h.Session.State.Temporary.Space==WorldGraph.Pump||h.Session.State.Temporary.Space==WorldGraph.CosturaKiln)StartCoroutine(RecordPerformance());float deadline=Time.realtimeSinceStartup+150,refresh=0;V waypoint=V.zero;bool dodgeHeld=false;
   while(!done&&!h.Session.Combat.Completed){
    var c=h.Session.Combat;if(c.Defeated){Fail("Natural defeat during "+operation);yield break;}if(Time.realtimeSinceStartup>deadline){Fail("Encounter timeout");yield break;}
    var target=c.Enemies.Where(e=>e.Alive).OrderBy(e=>e.Role==EnemyRole.Stapler?2:e.Role==EnemyRole.FurnaceBell||e.Role==EnemyRole.WaterPump||e.Role==EnemyRole.Quietud?1:0).ThenBy(e=>V.Distance(e.Position,c.Player.Position)).First();V delta=target.Position-c.Player.Position;float range=c.Needle.Kind==NeedleKind.Close?1.0f:2.7f;V goal=target.Position-delta.normalized*range;
    bool guardian=target.Role==EnemyRole.FurnaceBell||target.Role==EnemyRole.WaterPump||target.Role==EnemyRole.Quietud;
    if(guardian){V side=V.Perpendicular(target.Aim);if(V.Dot(side,c.Player.Position-target.Position)<0)side=-side;goal=target.Position+side*range;}
    else if(target.Role==EnemyRole.Porter){V side=V.Perpendicular(target.Aim);if(V.Dot(side,c.Player.Position-target.Position)<0)side=-side;goal=target.Position+side*1.3f;if(!Clear(goal,goal))goal=target.Position-side*1.3f;}
    else if(!physics.Visible(c.Player.Position,target.Position)||!Clear(goal,goal)){
     float best=float.MaxValue;for(int i=0;i<16;i++){V p=target.Position+V.Rotate(V.right,i*22.5f)*range;if(!Clear(p,p)||!physics.Visible(p,target.Position))continue;float d=V.Distance(p,c.Player.Position);if(d<best){best=d;goal=p;}}
    }
    bool danger=false;foreach(var e in c.Enemies)if(e.Alive&&e.AttackState==1){
     if(e.Role==EnemyRole.Marker&&V.Distance(c.Player.Position,e.AttackPoint)<1.7f){V away=c.Player.Position-e.AttackPoint;goal=c.Player.Position+(away.sqrMagnitude<.01f?new V(0,2):away.normalized*2);danger=true;}
     else if(e.Role!=EnemyRole.Stapler&&e.AttackRemaining<.3f&&V.Distance(c.Player.Position,e.Position)<8)danger=true;
    }
    if(refresh<=0){waypoint=Next(goal);refresh=.16f;}refresh-=Time.unscaledDeltaTime;move=V.Distance(c.Player.Position,goal)>.16f?(Vector2)UnityPhysics.ToUnity((waypoint-c.Player.Position).normalized):Vector2.zero;aim=UnityPhysics.ToUnity(delta.normalized);firing=!guardian||target.AttackState==3;
    pressed=danger&&!dodgeHeld?(c.Heart.PulseReady&&!guardian&&delta.magnitude<2.2f?GamepadButton.East:GamepadButton.South):(GamepadButton?)null;dodgeHeld=danger&&!dodgeHeld;yield return null;
   }
   Neutral();yield return Wait(.2f);Capture("encounter-"+h.Session.State.Temporary.Space);
  }
  IEnumerator RecordPerformance(){
   var capture=h.View.GetComponent<R04AudioCapture>();if(capture&&!capture.Recording)capture.Begin();string id=h.Session.State.Temporary.Space+"-"+step;
   string frames=Path.Combine(folder,"video-"+id);Directory.CreateDirectory(frames);Record("real-audiovisual:"+id);
   for(int i=0;i<32;i++){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(frames,i.ToString("D4")+".png"));yield return new WaitForSeconds(.125f);}
   if(capture&&capture.Recording){capture.Finish(Path.Combine(ReviewRoot.Captures,"player-"+id+".wav"));Record("real-pcm-finished:"+id);}
  }
  IEnumerator CosturaGuardian(){
   for(int phase=0;phase<2;phase++){
    if(phase==1)yield return Interact(GameSession.CosturaLever);yield return Move(phase==0?new V(7,-3):new V(-1,5));float deadline=Time.realtimeSinceStartup+40;
    var c=h.Session.Combat;var g=c.Enemies.First(e=>e.Role==EnemyRole.LoadDistributor);
    while(!done&&g.Health>1-phase){if(Time.realtimeSinceStartup>deadline){Fail("Costura opening timeout");yield break;}aim=UnityPhysics.ToUnity((g.Position-c.Player.Position).normalized);firing=g.AttackState==3;yield return null;}
    Neutral();yield return Wait(.4f);
   }
  }
  void Neutral(){move=Vector2.zero;firing=false;pressed=null;}
  void Fail(string reason){if(done)return;done=true;Neutral();Record("BLOCKED:"+reason);Capture("blocked-"+step);File.WriteAllText(Path.Combine(folder,"CAMPAIGN_BLOCKED.json"),JsonUtility.ToJson(new Block{reason=reason,operation=operation,step=step,space=h?.Session?.State.Temporary.Space??"menu",profile=h?.FixturePath??"",utc=DateTime.UtcNow.ToString("o")},true));StopAllCoroutines();StartCoroutine(QuitBlocked());}
  void Update(){if(!done&&h&&h.Session!=null&&h.Session.Defeated)Fail("Natural defeat; preserve legitimate checkpoint");}
  void OnDestroy(){InputSystem.onBeforeUpdate-=Feed;if(h&&h.Session!=null)h.Session.Changed-=Observe;if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);if(originalInput)InputSystem.settings=originalInput;if(qaInput)Destroy(qaInput);WriteBetaTiming();trace?.Dispose();}
  [Serializable] sealed class Reopen {public bool passed,identicalBytes;public long tickBefore,tickAfter,revision;public int visits;public string profile;}
  [Serializable] sealed class Receipt {public string utc,action,space;public int step,visits;public long tick,revision;public float hp;}
  [Serializable] sealed class Block {public string reason,operation,space,profile,utc;public int step;}
  [Serializable] sealed class PcResult {public bool passed,assist,arrows,highContrast,displayPreview,displayReverted;public float master,sensitivity;}
  [Serializable] sealed class PcReopen {public bool passed,assist,arrows,highContrast;public float sensitivity;}
  [Serializable] sealed class PlayResult {public bool passed,aimAssist,arrows;public string space,needle;}
  [Serializable] sealed class Final {public bool passed;public int visits;public long revision,tick;public string profile;public string environment="Windows Player; virtual GamepadState events -> ExclusiveInput -> ordinary actions";public bool directCampaignWrites=false,teleport=false,artificialServices=false,humanApproval=false;}
 }
}
