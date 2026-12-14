#if NOSPARK_FOUNDRY_TACTICS_QA
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Unity
{
    sealed class FoundryTacticsQa : MonoBehaviour
    {
        enum Stage { Gallery, Offer, LeaveEntry, Gemela, LeaveStore, Approach, Special, Evidence, Clear, Exit }

        [Serializable] sealed class Record
        {
            public string branch, stage, room, kind, detail, position, aim;
            public long tick, execution;
            public float amount;
        }

        [Serializable] sealed class Result
        {
            public string branch, stage, room, reason, position, lastFact;
            public bool passed, blockedDirect, exclusive, gemela, cleared, exitConfirmed;
            public long specialExecution;
            public float integrity;
        }

        Keyboard keyboard;
        Mouse mouse;
        KeyboardState keys;
        MouseState pointer;
        R01Host host;
        StreamWriter trace;
        Stage stage;
        float total, inStage, nextInteract, finishAt, nextSampleAt;
        int waypoint;
        bool bouncing, menuContinued, ended, passed, blockedDirect, exclusive, gemela, cleared;
        InputSettings originalInputSettings, qaInputSettings;
        string branch, capture, lastFact;
        long specialExecution;
        readonly HashSet<long> specialContacts = new HashSet<long>();
        readonly HashSet<long> firstHits = new HashSet<long>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args=Environment.GetCommandLineArgs();
            int arg=Array.IndexOf(args,"--expedition-tactics-qa");
            if(arg<0||arg+1>=args.Length||!FoundryExpeditionReview.PlayerCandidate||!ReviewRoot.IsConfigured) return;
            string branch=args[arg+1];
            if((branch!="bounce"&&branch!="pierce")||!Path.GetFileName(ReviewRoot.Root).StartsWith("expedicion-fundicion-qa-tactica-",StringComparison.Ordinal))
                return;
            var root=new GameObject("Fundición · QA táctico");
            DontDestroyOnLoad(root);
            var probe=root.AddComponent<FoundryTacticsQa>();
            probe.branch=branch;
            probe.bouncing=branch=="bounce";
            probe.trace=new StreamWriter(Path.Combine(ReviewRoot.Telemetry,"tactica-eventos.jsonl")){AutoFlush=true};
            Application.runInBackground=true;
            // The hidden QA window must receive virtual events without changing the project asset.
            probe.originalInputSettings=InputSystem.settings;
            probe.qaInputSettings=Instantiate(probe.originalInputSettings);
            probe.qaInputSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=probe.qaInputSettings;
        }

        void Feed()
        {
            InputSystem.QueueStateEvent(keyboard,keys);
            InputSystem.QueueStateEvent(mouse,pointer);
        }

        void Update()
        {
            total+=Time.unscaledDeltaTime;
            inStage+=Time.unscaledDeltaTime;
            if(ended)
            {
                if(total>=finishAt)Application.Quit(passed?0:8);
                return;
            }
            try
            {
                if(total>72) { Finish(false,"Tiempo máximo de partida"); return; }
                if(!menuContinued)
                {
                    var menu=FindAnyObjectByType<R04Menu>();
                    if(!menu||total<.65f) return;
                    PrepareCheckpoint();
                    menuContinued=menu.Continue();
                    if(!menuContinued)Finish(false,menu.Error);
                    return;
                }
                if(!host)
                {
                    host=FindAnyObjectByType<R01Host>();
                    if(!host||!host.Ready) {host=null;return;}
                    if(Room!=StableIds.Beyond)throw new InvalidOperationException("Sala de origen inesperada");
                    keyboard=InputSystem.AddDevice<Keyboard>("Teclado QA táctico");
                    mouse=InputSystem.AddDevice<Mouse>("Ratón QA táctico");
                    host.Input.Map.devices=new InputDevice[]{keyboard,mouse};
                    InputSystem.onBeforeUpdate+=Feed;
                    host.Session.Changed+=OnFact;
                    Log("resume", "revision="+host.Session.State.Revision+"|focus="+Application.isFocused);
                }
                keys=default;
                pointer=default;
                if(total>=nextSampleAt)
                {
                    var move=host.Input.Map["Move"].ReadValue<Vector2>();
                    Log("input", "focus="+Application.isFocused+"|paused="+host.Session.Paused+"|modal="+host.Presentation.Modal+
                        "|move="+Point(UnityPhysics.ToDomain(move))+"|device="+keyboard.enabled);
                    nextSampleAt=total+2;
                }
                if(host.Session.Defeated) {Finish(false,"Miga ha caído");return;}
                if(inStage>25) {Finish(false,"Tiempo máximo de la fase");return;}
                if(host.Session.Paused)
                {
                    if(!keyboard.escapeKey.isPressed)keys=new KeyboardState(Key.Escape);
                    return;
                }
                Drive();
            }
            catch(Exception error) {Finish(false,error.ToString());}
        }

        void PrepareCheckpoint()
        {
            var save=FoundryExpeditionReview.InitialSnapshot(airRestored:true);
            save.ExpeditionCount=1;
            save.Temporary=new TemporaryData{Space=StableIds.Beyond,Integrity=100};
            save.Checkpoint=StableIds.Beyond;
            save.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.FoundryStore,WorldGraph.FoundryPressure,
                WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain};
            save.DiscoveredSpaces=Array.ConvertAll(WorldGraph.SpacesFor(true), room=>room.Id);
            save.Restorations=new[]{StableIds.Lighting,WorldGraph.Air,WorldGraph.Draft,WorldGraph.Circuit,
                WorldGraph.Heat,WorldGraph.ExpeditionCeramic,WorldGraph.TesaRepair};
            save.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts,WorldGraph.OvenRoute,
                WorldGraph.MainRoute,WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut};
            using(var repo=new FixtureRepository(Path.Combine(ReviewRoot.Fixtures,"Profiles","checkpoint-comun"),WorldGraph.ExpeditionContent))
            {
                repo.Commit(save,0);
                File.Copy(repo.PathName,Path.Combine(ReviewRoot.Telemetry,"previo-eleccion.json"));
            }
        }

        GameSession Session=>host.Session;
        CombatWorld Combat=>Session.Combat;
        string Room=>host?Session.State.Temporary.Space:"";
        V Position=>Combat.Player.Position;
        Combatant Marker=>Combat.Enemies.Find(e=>e.Role==EnemyRole.Marker);
        Combatant Shuttle=>Combat.Enemies.Find(e=>e.Role==EnemyRole.Shuttle);

        void Drive()
        {
            switch(stage)
            {
                case Stage.Gallery:
                    Door(new V(0,3.6f));
                    break;
                case Stage.Offer:
                    if(Walk(bouncing?GameSession.SecondBouncePosition:GameSession.PiercingPosition,.37f))Interact();
                    if(bouncing?Session.State.Temporary.BounceNeedle:Session.State.Temporary.PiercingNeedle)
                    {
                        exclusive=Session.State.Temporary.BounceNeedle!=Session.State.Temporary.PiercingNeedle&&!Session.SecondNeedleOfferAvailable;
                        Next(Stage.LeaveEntry);
                    }
                    break;
                case Stage.LeaveEntry:
                case Stage.LeaveStore:
                    if(waypoint==0)
                    {
                        if(Walk(new V(Position.x,0),.15f))waypoint++;
                    }
                    else Door(new V(11.7f,0));
                    break;
                case Stage.Gemela:
                    if(Walk(GameSession.TwinPosition,.37f))Interact();
                    if(Session.State.Temporary.TwinNeedle) {gemela=true;Next(Stage.LeaveStore);}
                    break;
                case Stage.Approach:
                    if(bouncing)
                    {
                        if(!Walk(new V(1.35f,1.05f),.075f))break;
                        blockedDirect=new UnityPhysics(null).SolidEntry(Position,Marker.Position,.055f).HasValue;
                    }
                    else
                    {
                        if(waypoint==0) {if(Walk(new V(Position.x,-.42f),.095f))waypoint++;break;}
                        if(waypoint==1) {if(Walk(new V(4.04f,-.42f),.09f))waypoint++;break;}
                        if(!Walk(new V(4.04f,1),.075f))break;
                    }
                    Log("firing_position","directBlocked="+blockedDirect+"|marker="+Point(Marker.Position)+"|shuttle="+Point(Shuttle.Position));
                    Next(Stage.Special);
                    break;
                case Stage.Special:
                    if(bouncing)FireBank();
                    else FireAt(Marker.Position);
                    if(specialExecution>0)
                    {
                        capture=Path.Combine(ReviewRoot.Captures,"tactica-"+branch+".png");
                        Capture(capture);
                        Next(Stage.Evidence);
                    }
                    break;
                case Stage.Evidence:
                    if(inStage>.35f)Next(Stage.Clear);
                    break;
                case Stage.Clear:
                    if(Combat.Completed)
                    {
                        cleared=Session.State.Temporary.EncounterCleared;
                        if(cleared)Next(Stage.Exit);
                    }
                    else FinishEnemies();
                    break;
                case Stage.Exit:
                    if(waypoint==0)
                    {
                        if(Walk(new V(Position.x,-.42f),.14f))waypoint++;
                    }
                    else Door(new V(11.7f,0),false);
                    break;
            }
        }

        void FinishEnemies()
        {
            if(bouncing&&Marker.Alive) {FireBank();return;}
            if(waypoint==0)
            {
                if(Walk(new V(Position.x,-.42f),.15f))waypoint++;
                return;
            }
            if(waypoint==1)
            {
                if(Walk(new V(5.4f,-.42f),.16f))waypoint++;
                return;
            }
            var enemy=Marker.Alive?Marker:Shuttle;
            if(V.Distance(Position,enemy.Position)>3.8f)
            {
                Walk(new V(Mathf.Clamp(enemy.Position.x-.7f,4.55f,10),-.42f),.18f);
                return;
            }
            FireAt(enemy.Position);
        }

        void FireBank()
        {
            float wall=Combat.Room.Solids[0].yMin-.055f;
            FireAt(new V(Marker.Position.x,2*wall-Marker.Position.y));
        }

        void FireAt(V target)
        {
            // One edge of Gemela's existing spread is lined up with the intended shot.
            V point=Position+V.Rotate(target-Position,-7).normalized*5;
            pointer=new MouseState{position=host.View.WorldToScreenPoint(UnityPhysics.ToUnity(point))}.WithButton(MouseButton.Left,true);
        }

        bool Walk(V target,float tolerance,bool horizontalFirst=true)
        {
            V delta=target-Position;
            bool x=Mathf.Abs(delta.x)>tolerance,y=Mathf.Abs(delta.y)>tolerance;
            if((horizontalFirst||!y)&&x)keys=new KeyboardState(delta.x>0?Key.D:Key.A);
            else if(y)keys=new KeyboardState(delta.y>0?Key.W:Key.S);
            else return true;
            return false;
        }

        void Door(V target,bool horizontalFirst=true)
        {
            if(V.Distance(Position,target)<.9f)Interact();
            else Walk(target,.38f,horizontalFirst);
        }

        void Interact()
        {
            if(host.Input.Released&&total>=nextInteract)
            {
                keys=new KeyboardState(Key.E);
                nextInteract=total+.22f;
            }
        }

        void Next(Stage next)
        {
            stage=next;inStage=0;waypoint=0;
            Log("stage",next.ToString());
        }

        void OnFact(Fact fact)
        {
            lastFact=fact.Kind+":"+fact.Detail;
            if(fact.Kind=="space.entered")
            {
                Log(fact.Kind,fact.Detail,fact);
                if(stage==Stage.Gallery&&fact.Space==WorldGraph.FoundryEntry)
                {
                    if(Session.State.ExpeditionCount!=2||WorldGraph.Has(Session.State.ClearedSpaces,WorldGraph.FoundryPressure))
                        Finish(false,"No se reabrió Presión al inicio de la segunda visita");
                    else Next(Stage.Offer);
                }
                else if(stage==Stage.LeaveEntry&&fact.Space==WorldGraph.FoundryStore)Next(Stage.Gemela);
                else if(stage==Stage.LeaveStore&&fact.Space==WorldGraph.FoundryPressure)Next(Stage.Approach);
                else if(stage==Stage.Exit&&fact.Space==WorldGraph.FoundryOvens)
                    Finish(specialExecution>0&&exclusive&&gemela&&cleared&&(!bouncing||blockedDirect),"Salida este confirmada");
                return;
            }
            if(fact.Kind=="travel.confirmed"||fact.Kind=="travel.rejected"||fact.Kind=="expedition.item"||fact.Kind=="encounter.complete"||
                fact.Kind=="enemy.damage"||fact.Kind=="projectile.bounce"||fact.Kind=="projectile.pierce"||
                fact.Kind=="projectile.emitted"||fact.Kind=="player.damage")
                Log(fact.Kind,fact.Detail,fact);
            if(fact.Space!=WorldGraph.FoundryPressure||stage!=Stage.Special) return;
            if(bouncing&&fact.Kind=="projectile.bounce"||!bouncing&&fact.Kind=="projectile.pierce"&&fact.Detail=="foundry.marcador")
                specialContacts.Add(fact.Execution);
            if(fact.Kind!="enemy.damage")return;
            if(fact.Detail=="foundry.marcador")firstHits.Add(fact.Execution);
            if(specialContacts.Contains(fact.Execution)&&firstHits.Contains(fact.Execution)&&
                fact.Detail==(bouncing?"foundry.marcador":"foundry.lanzadera"))
                specialExecution=fact.Execution;
        }

        static string Point(V p)=>FormattableString.Invariant($"({p.x:F3},{p.y:F3})");

        void Capture(string path)
        {
            if(Application.isFocused)
            {
                ScreenCapture.CaptureScreenshot(path);
                Log("capture","pantalla");
                return;
            }
            var target=RenderTexture.GetTemporary(1366,768,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            Texture2D pixels=null;
            try
            {
                var request=new RenderPipeline.StandardRequest{destination=target};
                if(!RenderPipeline.SupportsRenderRequest(host.View,request))
                    throw new InvalidOperationException("La c\u00E1mara QA no admite captura fuera de foco");
                RenderPipeline.SubmitRenderRequest(host.View,request);
                RenderTexture.active=target;
                pixels=new Texture2D(1366,768,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,1366,768),0,0);
                File.WriteAllBytes(path,pixels.EncodeToPNG());
                Log("capture","c\u00E1mara del Player, sin HUD");
            }
            finally
            {
                RenderTexture.active=previous;
                if(pixels)Destroy(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }

        void Log(string kind,string detail,Fact fact=default)
        {
            trace.WriteLine(JsonUtility.ToJson(new Record{branch=branch,stage=stage.ToString(),room=Room,kind=kind,detail=detail,
                tick=fact.Tick,execution=fact.Execution,amount=fact.Amount,position=host?Point(Position):"",aim=host?Point(Combat.Player.Aim):""}));
        }

        void Finish(bool passed,string reason)
        {
            if(ended)return;
            this.passed=passed;
            ended=true;finishAt=total+.55f;keys=default;pointer=default;
            var result=new Result{branch=branch,stage=stage.ToString(),room=Room,reason=reason,passed=passed,
                blockedDirect=blockedDirect,exclusive=exclusive,gemela=gemela,cleared=cleared,exitConfirmed=Room==WorldGraph.FoundryOvens,
                specialExecution=specialExecution,lastFact=lastFact,position=host?Point(Position):"",integrity=host?Combat.Integrity.Value:0};
            File.WriteAllText(Path.Combine(ReviewRoot.Telemetry,"tactica-resultado.json"),JsonUtility.ToJson(result,true));
            if(!passed&&host)ScreenCapture.CaptureScreenshot(Path.Combine(ReviewRoot.Captures,"tactica-bloqueo.png"));
        }

        void OnDestroy()
        {
            InputSystem.onBeforeUpdate-=Feed;
            if(host)host.Session.Changed-=OnFact;
            if(qaInputSettings&&InputSystem.settings==qaInputSettings)InputSystem.settings=originalInputSettings;
            if(qaInputSettings)Destroy(qaInputSettings);
            trace?.Dispose();
        }
    }
}
#endif
