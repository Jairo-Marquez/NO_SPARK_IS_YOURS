#if NOSPARK_FOUNDRY_SPOOL_QA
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
    sealed class FoundrySpoolQa : MonoBehaviour
    {
        const string Template=@"D:\Unity\OperacionFundicion\SegundaVisitaTacticaC01\Evidence\bounce-20261121-170552\previo-eleccion.json";
        enum Stage { Gallery, Pickup, BackToGallery, Offer, EntryExit, Twin, StoreExit, Approach, Volley, Clear, Rooms }
        [Serializable] sealed class Row {public string stage,kind,detail,room,position;public long execution,tick;public float amount;}
        [Serializable] sealed class Result
        {
            public bool passed, pickedUp, stayedUnequippedBeforeE, clearedPressure, returnedToPatio, clean, twin, piercing, collectedCeramic;
            public string label,room,stage,lastFact,reason;
            public int parents, children, otherHits;
        }
        readonly Dictionary<long,long> fragments=new Dictionary<long,long>();
        readonly Dictionary<long,string> splitTargets=new Dictionary<long,string>();
        readonly Dictionary<long,int> fragmentHits=new Dictionary<long,int>();
        R01Host host;
        StreamWriter writer;
        Keyboard keyboard;
        Mouse mouse;
        InputSettings originalSettings,qaSettings;
        KeyboardState keys;
        MouseState pointer;
        string branch, output, lastFact;
        float total, inStage, nearPickupAt=-1, nextE, finishAt;
        int waypoint, mains;
        Stage stage;
        bool continued, ended, passed, picked, waited, captured, hitCaptured, cleared, sawTwin, sawPiercing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Initialize()
        {
            var args=Environment.GetCommandLineArgs();
            int arg=Array.IndexOf(args,"--expedition-spool-qa");
            if(arg<0||arg+1>=args.Length||!FoundryExpeditionReview.PlayerCandidate||!ReviewRoot.IsConfigured)return;
            string branch=args[arg+1];
            if((branch!="detour"&&branch!="main")||
                !Path.GetFileName(ReviewRoot.Root).StartsWith("expedicion-fundicion-qa-carrete-",StringComparison.Ordinal))return;
            var root=new GameObject("Carrete QA");
            DontDestroyOnLoad(root);
            var probe=root.AddComponent<FoundrySpoolQa>();
            probe.branch=branch;
            probe.output=ReviewRoot.Telemetry;
            probe.writer=new StreamWriter(Path.Combine(probe.output,"carrete-eventos.jsonl")){AutoFlush=true};
            Application.runInBackground=true;
            probe.originalSettings=InputSystem.settings;
            probe.qaSettings=Instantiate(probe.originalSettings);
            probe.qaSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings=probe.qaSettings;
        }

        GameSession Session=>host.Session;
        CombatWorld Combat=>Session.Combat;
        V Position=>Combat.Player.Position;
        string Room=>host?Session.State.Temporary.Space:"";
        bool Detour=>branch=="detour";
        Combatant Marker=>Combat.Enemies.Find(e=>e.Role==EnemyRole.Marker);
        Combatant Shuttle=>Combat.Enemies.Find(e=>e.Role==EnemyRole.Shuttle);

        void Feed()
        {
            InputSystem.QueueStateEvent(keyboard,keys);
            InputSystem.QueueStateEvent(mouse,pointer);
        }
        void Update()
        {
            total+=Time.unscaledDeltaTime;
            inStage+=Time.unscaledDeltaTime;
            if(ended){if(total>=finishAt)Application.Quit(passed?0:8);return;}
            try
            {
                if(total>68||inStage>22){Finish(false,"time limit");return;}
                if(!continued)
                {
                    var menu=FindAnyObjectByType<R04Menu>();
                    if(!menu||total<.6f)return;
                    PrepareProfile();
                    continued=menu.Continue();
                    if(!continued)Finish(false,menu.Error);
                    return;
                }
                if(!host)
                {
                    host=FindAnyObjectByType<R01Host>();
                    if(!host||!host.Ready){host=null;return;}
                    if(Room!=StableIds.Beyond||Session.State.Temporary.SplinterSpool||Session.State.ExpeditionCount!=1)
                        throw new InvalidOperationException("Unexpected starting room or old save read");
                    keyboard=InputSystem.AddDevice<Keyboard>("Carrete QA");
                    mouse=InputSystem.AddDevice<Mouse>("Punteria QA");
                    host.Input.Map.devices=new InputDevice[]{keyboard,mouse};
                    Session.Changed+=OnFact;
                    InputSystem.onBeforeUpdate+=Feed;
                    Log("load","fixture anterior al desv\u00EDo");
                }
                keys=default;pointer=default;
                if(Session.Defeated){Finish(false,"defeated");return;}
                if(Session.Paused)
                {
                    if(!keyboard.escapeKey.isPressed)keys=new KeyboardState(Key.Escape);
                    return;
                }
                Drive();
            }
            catch(Exception error){Finish(false,error.ToString());}
        }

        void PrepareProfile()
        {
            var data=FixtureRepository.Decode(File.ReadAllText(Template));
            if(data.Content!=WorldGraph.ExpeditionContent||data.Temporary.Space!=StableIds.Beyond||
                data.ExpeditionCount!=1||!data.TesaSupportRestored||data.Temporary.SplinterSpool)
                throw new InvalidDataException("Not the approved synthetic checkpoint");
            var profile=ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Fixtures,"Profiles","fixture"),ReviewRoot.Fixtures);
            Directory.CreateDirectory(profile);
            File.Copy(Template,Path.Combine(profile,"r04-synthetic.json"));
            File.Copy(Template,Path.Combine(output,"previo-desvio.json"));
        }

        void Drive()
        {
            switch(stage)
            {
                case Stage.Gallery:Door(Detour?new V(8.1f,0):new V(0,3.6f));break;
                case Stage.Pickup:
                    if(picked){Next(Stage.BackToGallery);break;}
                    if(!Walk(GameSession.SpoolPosition,.31f))break;
                    if(nearPickupAt<0)
                    {
                        nearPickupAt=total;
                        Capture("01-carrete.png");
                        Log("offer","in range without E");
                    }
                    if(total-nearPickupAt<.35f)break;
                    waited=!Session.State.Temporary.SplinterSpool&&Session.SpoolOfferAvailable;
                    if(!waited){Finish(false,"pickup without interaction or offer absent");break;}
                    Interact();
                    break;
                case Stage.BackToGallery:
                    if(Room==WorldGraph.Regulator)Door(new V(-8.1f,0));
                    else Door(new V(0,3.6f));
                    break;
                case Stage.Offer:
                    if(Walk(GameSession.PiercingPosition,.34f))Interact();
                    if(Session.State.Temporary.PiercingNeedle)Next(Stage.EntryExit);
                    break;
                case Stage.EntryExit:
                case Stage.StoreExit:
                    if(waypoint==0){if(Walk(new V(Position.x,0),.15f))waypoint++;}
                    else Door(new V(11.7f,0));
                    break;
                case Stage.Twin:
                    if(Walk(GameSession.TwinPosition,.34f))Interact();
                    if(Session.State.Temporary.TwinNeedle)Next(Stage.StoreExit);
                    break;
                case Stage.Approach:
                    if(waypoint==0){if(Walk(new V(Position.x,-.42f),.1f))waypoint++;break;}
                    if(!Walk(new V(3.96f,-.42f),.085f))break;
                    sawTwin=Combat.TwinNeedle;
                    sawPiercing=Combat.PiercingNeedle&&!Combat.BounceNeedle;
                    if(!sawTwin||!sawPiercing||Combat.SplinterSpool!=Detour||Marker==null||Shuttle==null)
                    {Finish(false,"incomplete loadout or encounter");break;}
                    Next(Detour?Stage.Volley:Stage.Clear);
                    break;
                case Stage.Volley:ObserveVolley();break;
                case Stage.Clear:FinishEncounter();break;
                case Stage.Rooms:
                    if(Room==WorldGraph.FoundryMain)Door(new V(0,-5.7f));
                    else Door(new V(11.7f,0));
                    break;
            }
        }

        void ObserveVolley()
        {
            if(mains<2)Fire(Marker.Position);
            if(!captured&&splitTargets.Count==2)
            {
                var live=Combat.Projectiles.Where(s=>s.Active&&s.IsSplinter).ToArray();
                if(live.Length==4&&live.All(s=>s.Remaining<2.24f))
                {
                    Capture("02-gemela-astillas.png");
                    captured=true;
                    Log("capture","two parents, four live shards");
                }
            }
            if(!hitCaptured&&fragmentHits.Count>0)
            {
                Capture("03-impacto-astilla.png");
                hitCaptured=true;
            }
            if(inStage<1.3f)return;
            bool twoPerParent=splitTargets.Count==2&&fragments.Count==4&&
                fragments.Values.GroupBy(parent=>parent).All(group=>group.Count()==2)&&
                fragments.Keys.All(id=>!splitTargets.ContainsKey(id))&&fragmentHits.Values.All(count=>count==1);
            if(!captured||!hitCaptured||!twoPerParent||Combat.Projectiles.Exists(s=>s.Active&&s.IsSplinter))
                Finish(false,"four fragments, second target or terminal impact missing");
            else Next(Stage.Clear);
        }

        void FinishEncounter()
        {
            if(Combat.Completed)
            {
                if(Session.State.Temporary.EncounterCleared){cleared=true;Next(Stage.Rooms);}
                return;
            }
            if(waypoint==0){if(Walk(new V(5.4f,-.42f),.16f))waypoint++;return;}
            var enemy=Marker.Alive?Marker:Shuttle;
            if(V.Distance(Position,enemy.Position)>3.6f)
            {
                Walk(new V(Mathf.Clamp(enemy.Position.x-.8f,4.55f,10),-.42f),.16f);
                return;
            }
            Fire(enemy.Position,-7);
        }

        bool Walk(V target,float tolerance)
        {
            V difference=target-Position;
            if(Mathf.Abs(difference.x)>tolerance)keys=new KeyboardState(difference.x>0?Key.D:Key.A);
            else if(Mathf.Abs(difference.y)>tolerance)keys=new KeyboardState(difference.y>0?Key.W:Key.S);
            else return true;
            return false;
        }
        void Door(V target)
        {
            if(V.Distance(Position,target)<.89f)Interact();
            else Walk(target,.37f);
        }
        void Interact()
        {
            if(host.Input.Released&&total>=nextE){keys=new KeyboardState(Key.E);nextE=total+.22f;}
        }
        void Fire(V target,float offset=0)
        {
            V aim=Position+V.Rotate(target-Position,offset).normalized*4;
            Vector3 screen=host.View.WorldToScreenPoint(UnityPhysics.ToUnity(aim));
            pointer=new MouseState{position=screen}.WithButton(MouseButton.Left,true);
        }

        void OnFact(Fact fact)
        {
            lastFact=fact.Kind+":"+fact.Detail;
            if(fact.Kind=="expedition.item"&&fact.Detail=="Carrete astillado")picked=true;
            if(fact.Kind=="space.entered")
            {
                Log(fact.Kind,fact.Detail,fact);
                if(stage==Stage.Gallery&&fact.Space==WorldGraph.Regulator)Next(Stage.Pickup);
                else if((stage==Stage.Gallery||stage==Stage.BackToGallery)&&fact.Space==WorldGraph.FoundryEntry)Next(Stage.Offer);
                else if(stage==Stage.EntryExit&&fact.Space==WorldGraph.FoundryStore)Next(Stage.Twin);
                else if(stage==Stage.StoreExit&&fact.Space==WorldGraph.FoundryPressure)Next(Stage.Approach);
                else if(stage==Stage.Rooms&&fact.Space==StableIds.Bank)
                {
                    bool clean=ItemsCleared();
                    Finish(cleared&&sawTwin&&sawPiercing&&clean&&Session.State.TesaSupportRestored&&
                        (Detour?picked&&waited&&captured&&fragmentHits.Count>0:!picked&&fragments.Count==0),"return from main");
                }
                return;
            }
            if(fact.Kind=="expedition.item"||fact.Kind=="travel.confirmed"||fact.Kind=="travel.rejected"||
                fact.Kind=="encounter.complete"||fact.Kind.StartsWith("carrete.",StringComparison.Ordinal)||
                stage==Stage.Volley&&fact.Kind=="projectile.emitted")Log(fact.Kind,fact.Detail,fact);
            if(stage!=Stage.Volley)return;
            if(fact.Kind=="projectile.emitted"&&fact.Detail=="Player")mains++;
            if(fact.Kind=="carrete.split")splitTargets[fact.Execution]=fact.Detail;
            if(fact.Kind=="carrete.fragment"&&long.TryParse(fact.Detail,out long parent))fragments[fact.Execution]=parent;
            if(fact.Kind=="carrete.hit"&&fragments.TryGetValue(fact.Execution,out parent)&&
                splitTargets.TryGetValue(parent,out string first)&&first!=fact.Detail)
                fragmentHits[fact.Execution]=fragmentHits.TryGetValue(fact.Execution,out int count)?count+1:1;
        }

        void Next(Stage next){stage=next;waypoint=0;inStage=0;Log("stage",next.ToString());}
        static string Point(V p)=>FormattableString.Invariant($"({p.x:F3},{p.y:F3})");
        void Log(string kind,string detail,Fact fact=default)
        {
            writer.WriteLine(JsonUtility.ToJson(new Row{stage=stage.ToString(),kind=kind,detail=detail,room=Room,
                position=host?Point(Position):"",tick=fact.Tick,execution=fact.Execution,amount=fact.Amount}));
        }
        bool ItemsCleared()
        {
            var temp=Session.State.Temporary;
            return !temp.SplinterSpool&&!temp.TwinNeedle&&!temp.BounceNeedle&&!temp.PiercingNeedle&&!temp.CursedEmber&&
                !Combat.SplinterSpool&&!Combat.TwinNeedle&&Combat.Needle.Kind==NeedleKind.Thrown;
        }

        void Finish(bool ok,string reason)
        {
            if(ended)return;
            ended=true;passed=ok;finishAt=total+.35f;keys=default;pointer=default;
            var result=new Result{passed=ok,label=branch,room=Room,stage=stage.ToString(),reason=reason,lastFact=lastFact,
                pickedUp=picked,stayedUnequippedBeforeE=waited,clearedPressure=cleared,returnedToPatio=Room==StableIds.Bank,
                clean=host&&ItemsCleared(),twin=sawTwin,piercing=sawPiercing,parents=splitTargets.Count,children=fragments.Count,
                otherHits=fragmentHits.Count,collectedCeramic=host&&WorldGraph.Has(Session.State.Restorations,WorldGraph.ExpeditionCeramic)};
            File.WriteAllText(Path.Combine(output,"carrete-resultado.json"),JsonUtility.ToJson(result,true));
        }
        void Capture(string name)
        {
            var target=RenderTexture.GetTemporary(1366,768,24,RenderTextureFormat.ARGB32);
            var previous=RenderTexture.active;
            Texture2D pixels=null;
            try
            {
                var request=new RenderPipeline.StandardRequest{destination=target};
                if(!RenderPipeline.SupportsRenderRequest(host.View,request))throw new InvalidOperationException("camera render request unavailable");
                RenderPipeline.SubmitRenderRequest(host.View,request);
                RenderTexture.active=target;
                pixels=new Texture2D(1366,768,TextureFormat.RGB24,false);
                pixels.ReadPixels(new Rect(0,0,1366,768),0,0);
                File.WriteAllBytes(Path.Combine(output,name),pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active=previous;
                if(pixels)Destroy(pixels);
                RenderTexture.ReleaseTemporary(target);
            }
        }
        void OnDestroy()
        {
            InputSystem.onBeforeUpdate-=Feed;
            if(host)Session.Changed-=OnFact;
            if(qaSettings&&InputSystem.settings==qaSettings)InputSystem.settings=originalSettings;
            if(qaSettings)Destroy(qaSettings);
            writer?.Dispose();
        }
    }
}
#endif
