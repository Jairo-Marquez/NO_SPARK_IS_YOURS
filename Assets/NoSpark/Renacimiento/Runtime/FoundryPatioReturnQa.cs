#if NOSPARK_FOUNDRY_PATIO_QA
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;

namespace NoSpark.Renacimiento.Unity
{
    sealed class FoundryPatioReturnQa : MonoBehaviour
    {
        [Serializable] sealed class Receipt
        {
            public string mode, room, reason, playerAtStart, playerAfterMove, image, checkpoint;
            public bool passed, support, ceramic, temporariesCleared, returnedTwice, moveDuringReaction;
            public int deliveries, cues, ventFrame;
            public int[] reactionFrames;
            public long revision;
        }

        string mode, evidence, qaStage="before-first-return", image;
        R01Host host;
        Keyboard keyboard;
        KeyboardState keys;
        InputSettings originalInput,qaInput;
        float started,enteredAt,finishAt,nextInteract;
        bool continued,ending,passed,returnedTwice;
        int deliveries,returns;
        V patioSpawn,afterMove;
        readonly HashSet<int> reactionFrames=new HashSet<int>();
        StreamWriter facts;
        R04AudioCapture audioCapture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,"--expedition-patio-qa");
            if(index<0||index+1>=args.Length||!FoundryExpeditionReview.PlayerCandidate||!ReviewRoot.IsConfigured) return;
            string mode=args[index+1];
            if((mode!="before"&&mode!="return"&&mode!="reopen")||
                !Path.GetFileName(ReviewRoot.Root).StartsWith("expedicion-fundicion-qa-apoyo-",StringComparison.Ordinal)) return;
            var go=new GameObject("Patio QA");
            DontDestroyOnLoad(go);
            var driver=go.AddComponent<FoundryPatioReturnQa>();
            driver.mode=mode;
            driver.evidence=ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Telemetry,"patio-"+mode),ReviewRoot.Telemetry);
            Directory.CreateDirectory(driver.evidence);
            driver.facts=new StreamWriter(Path.Combine(driver.evidence,"facts.jsonl")){AutoFlush=true};
            Application.runInBackground=true;
            driver.originalInput=InputSystem.settings;
            driver.qaInput=Instantiate(driver.originalInput);
            driver.qaInput.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=driver.qaInput;
        }

        void Feed()=>InputSystem.QueueStateEvent(keyboard,keys);
        GameSession Session=>host.Session;
        V Position=>Session.Combat.Player.Position;
        string Room=>Session.State.Temporary.Space;
        int Cues=>host.Presentation.Audio.AtmosphereEvents.Count(e=>e.kind=="patio.vent"&&e.clip=="fuelle_work"&&e.played);
        int VentFrame
        {
            get
            {
                var vent=host.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r=>r.name=="Rejilla de calor del Patio");
                return vent&&vent.sprite?Mathf.RoundToInt(vent.sprite.rect.x/64):-1;
            }
        }

        void Update()
        {
            started+=Time.unscaledDeltaTime;
            if(ending){if(started>=finishAt)Application.Quit(passed?0:8);return;}
            try
            {
                if(started>38){Finish(false,"timeout: "+qaStage);return;}
                if(!continued)
                {
                    var menu=FindAnyObjectByType<R04Menu>();
                    if(!menu||started<.6f)return;
                    if(mode!="reopen")PrepareProfile();
                    continued=menu.Continue();
                    if(!continued)Finish(false,menu.Error);
                    return;
                }
                if(!host)
                {
                    host=FindAnyObjectByType<R01Host>();
                    if(!host||!host.Ready){host=null;return;}
                    keyboard=InputSystem.AddDevice<Keyboard>("Patio QA");
                    host.Input.Map.devices=new InputDevice[]{keyboard};
                    InputSystem.onBeforeUpdate+=Feed;
                    Session.Changed+=OnFact;
                    enteredAt=started;
                    if(mode=="return")
                    {
                        audioCapture=host.View.GetComponent<R04AudioCapture>();
                        if(audioCapture)audioCapture.Begin();
                    }
                }
                keys=default;
                if(Session.Paused){if(!keyboard.escapeKey.isPressed)keys=new KeyboardState(Key.Escape);return;}
                if(mode=="return")DriveReturn();
                else if(started-enteredAt>2)
                {
                    bool restored=mode=="reopen";
                    image=Capture(restored?"03-reapertura.png":"01-antes.png");
                    Finish(Room==StableIds.Bank&&Session.State.TesaSupportRestored==restored&&
                        VentFrame==(restored?2:0)&&Cues==0&&deliveries==0&&
                        (!restored||Session.State.Restorations.Contains(WorldGraph.ExpeditionCeramic)&&TemporaryCleared()),"estado del Patio");
                }
            }
            catch(Exception error){Finish(false,error.ToString());}
        }

        void PrepareProfile()
        {
            var data=FoundryExpeditionReview.InitialSnapshot(airRestored:true);
            if(mode=="return")
            {
                data.ExpeditionCount=1;
                data.Temporary=new TemporaryData{Space=WorldGraph.FoundryMain,Integrity=20,EncounterCleared=true,
                    TwinNeedle=true,BounceNeedle=true,CursedEmber=true,TwinNeedleUsed=true};
                data.Checkpoint=WorldGraph.FoundryMain;
                data.ClearedSpaces=new[]{StableIds.Encounter,WorldGraph.FoundryStore,WorldGraph.FoundryPressure,
                    WorldGraph.FoundryOvens,WorldGraph.FoundryRegulation,WorldGraph.FoundryMain};
                data.DiscoveredSpaces=Array.ConvertAll(WorldGraph.SpacesFor(true),room=>room.Id);
                data.Restorations=new[]{StableIds.Lighting,WorldGraph.Air,WorldGraph.Draft,WorldGraph.Circuit,WorldGraph.Heat,WorldGraph.ExpeditionCeramic};
                data.UnlockedRoutes=new[]{WorldGraph.East,WorldGraph.Shortcuts,WorldGraph.OvenRoute,WorldGraph.MainRoute,
                    WorldGraph.InternalShortcut,WorldGraph.FoundryShortcut};
            }
            using(var repo=new FixtureRepository(Path.Combine(ReviewRoot.Fixtures,"Profiles","fixture"),WorldGraph.ExpeditionContent))
            {
                repo.Commit(data,0);
                File.Copy(repo.PathName,Path.Combine(evidence,"initial.json"));
            }
        }

        void DriveReturn()
        {
            if(Room==WorldGraph.FoundryMain){Door(new V(0,-5.7f));return;}
            if(Room!=StableIds.Bank){Finish(false,"unexpected room "+Room);return;}
            float time=started-enteredAt;
            if(returns==1&&qaStage=="reaction")
            {
                reactionFrames.Add(host.Presentation.ActorTesaFrame);
                if(time>.90f&&time<1.16f)keys=new KeyboardState(Key.D);
                if(time>=1.16f&&afterMove.Equals(patioSpawn))afterMove=Position;
                if(time>=1.16f&&time<1.65f&&Position.x>patioSpawn.x+.09f)keys=new KeyboardState(Key.A);
                if(VentFrame==1&&image==null)image=Capture("02-primer-regreso.png");
                if(time>2.7f)
                {
                    Capture("02b-patio-restaurado.png");
                    if(audioCapture){audioCapture.Finish(Path.Combine(ReviewRoot.Captures,"regreso.wav"));audioCapture=null;}
                    if(image==null||!reactionFrames.IsSupersetOf(new[]{6,7,8})||
                        V.Distance(afterMove,patioSpawn)<.6f||Session.Paused||host.Presentation.Modal||
                        deliveries!=1||Cues!=1||!TemporaryCleared()||VentFrame!=2)
                    {Finish(false,"incomplete first reaction or controls");return;}
                    qaStage="reentry";
                }
                return;
            }
            if(returns==1){Door(new V(0,3.6f));return;}
            if(time>2)
            {
                returnedTwice=returns==2;
                Capture("03a-tras-volver-a-entrar.png");
                Finish(returnedTwice&&deliveries==1&&Cues==1&&VentFrame==2&&TemporaryCleared()&&
                    Session.State.TesaSupportRestored&&Session.State.Restorations.Contains(WorldGraph.ExpeditionCeramic),"regreso y nueva entrada");
            }
        }

        bool TemporaryCleared()
        {
            var temporary=Session.State.Temporary;
            return !temporary.TwinNeedle&&!temporary.BounceNeedle&&!temporary.PiercingNeedle&&!temporary.CursedEmber&&
                !temporary.TwinNeedleUsed&&!temporary.LoomDecisionMade&&Mathf.Approximately(temporary.Integrity,100)&&
                Session.Combat.Needle.Kind==NeedleKind.Thrown;
        }

        void Door(V target)
        {
            V delta=target-Position;
            if(V.Distance(Position,target)<.89f)
            {
                if(host.Input.Released&&started>=nextInteract){keys=new KeyboardState(Key.E);nextInteract=started+.22f;}
            }
            else if(Mathf.Abs(delta.x)>.28f)keys=new KeyboardState(delta.x>0?Key.D:Key.A);
            else if(Mathf.Abs(delta.y)>.28f)keys=new KeyboardState(delta.y>0?Key.W:Key.S);
        }

        void OnFact(Fact fact)
        {
            if(fact.Kind=="expedition.support.delivered"&&fact.Detail==WorldGraph.TesaRepair)deliveries++;
            if(fact.Kind=="space.entered"&&fact.Space==StableIds.Bank&&mode=="return")
            {
                returns++;
                enteredAt=started;
                if(returns==1){qaStage="reaction";patioSpawn=afterMove=Position;}
            }
            if(fact.Kind=="travel.confirmed"||fact.Kind=="space.entered"||fact.Kind=="expedition.support.delivered"||fact.Kind=="save.failed")
                facts.WriteLine(JsonUtility.ToJson(new FactRow{kind=fact.Kind,detail=fact.Detail,room=fact.Space,tick=fact.Tick,generation=fact.Generation}));
        }

        [Serializable] sealed class FactRow {public string kind,detail,room;public long tick;public int generation;}

        string Capture(string file)
        {
            string path=Path.Combine(evidence,file);
            var target=RenderTexture.GetTemporary(1366,768,24,RenderTextureFormat.ARGB32);
            var active=RenderTexture.active;
            Texture2D pixels=null;
            try
            {
                var request=new RenderPipeline.StandardRequest{destination=target};
                if(!RenderPipeline.SupportsRenderRequest(host.View,request))throw new InvalidOperationException("missing render request");
                RenderPipeline.SubmitRenderRequest(host.View,request);
                RenderTexture.active=target;
                pixels=new Texture2D(1366,768,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,1366,768),0,0);
                File.WriteAllBytes(path,pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=active;
                if(pixels)Destroy(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
            return path;
        }

        static string Point(V p)=>FormattableString.Invariant($"({p.x:F3},{p.y:F3})");
        void Finish(bool ok,string reason)
        {
            if(ending)return;
            ending=true;passed=ok;finishAt=started+.3f;keys=default;
            bool ready=host&&host.Ready;
            var receipt=new Receipt{mode=mode,passed=ok,reason=reason,room=ready?Room:"",
                deliveries=deliveries,cues=ready?Cues:0,ventFrame=ready?VentFrame:-1,returnedTwice=returnedTwice,
                moveDuringReaction=V.Distance(afterMove,patioSpawn)>=.6f,playerAtStart=Point(patioSpawn),playerAfterMove=Point(afterMove),
                reactionFrames=reactionFrames.OrderBy(frame=>frame).ToArray(),image=image,
                support=ready&&Session.State.TesaSupportRestored,ceramic=ready&&Session.State.Restorations.Contains(WorldGraph.ExpeditionCeramic),
                temporariesCleared=ready&&TemporaryCleared(),revision=ready?Session.State.Revision:0,checkpoint=ready?Session.State.Checkpoint:""};
            File.WriteAllText(Path.Combine(evidence,"result.json"),JsonUtility.ToJson(receipt,true));
        }

        void OnDestroy()
        {
            InputSystem.onBeforeUpdate-=Feed;
            if(host)Session.Changed-=OnFact;
            if(qaInput&&InputSystem.settings==qaInput)InputSystem.settings=originalInput;
            if(qaInput)Destroy(qaInput);
            facts?.Dispose();
        }
    }
}
#endif
