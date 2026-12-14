#if NOSPARK_RENACER_R07_OBSERVER && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace NoSpark.Renacimiento.Unity
{
    sealed class RenacerR08FoundryObserver : MonoBehaviour
    {
        [Serializable] sealed class Receipt
        {
            public string tag, error, room, product;
            public int width,height,seconds,schema, revision, audioClips;
            public float hp, listenerPeak;
            public bool support, twin, reduced, silent;
            public List<string> steps = new List<string>();
        }

        [Serializable] sealed class ViewFact
        {
            public string kind, detail, room;
            public int flank;
            public float amount, px, py, hp;
            public long tick;
            public int generation;
        }

        R01Host host;
        Gamepad pad;
        Keyboard keyboard;
        Mouse mouse;
        GameSession Session => host.Session;
        CombatWorld Combat => Session.Combat;
        string Room => Session.State.Temporary.Space;
        UnityPhysics queries;
        R04AudioCapture listener;
        StreamWriter facts;
        Receipt report;
        string scenario, recording;
        readonly HashSet<string> captures = new HashSet<string>();
        readonly List<float> frameTimes = new List<float>(15000);
        bool collectPerformance;
        float lastFrame;
        V? campanaEscape;
        V FiringStance => new V(3.5f, scenario.EndsWith("-norte", StringComparison.Ordinal) ? 1.85f :
            scenario.EndsWith("-sur", StringComparison.Ordinal) ? -1.85f : 0);
        readonly List<V> regulationCorners = new List<V>();
        V regulationWaypoint;
        Combatant regulationTarget;
        int regulationRouteTick;
        bool regulationBlocked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartObserver()
        {
            string[] args = Environment.GetCommandLineArgs();
            string edition=FoundryExpeditionReview.RenacerOpeningId;
            int i = Array.IndexOf(args, $"--{edition}-foundry-observe");
            if (i < 0 || i + 1 >= args.Length || !FoundryExpeditionReview.RenacerOpeningSelected ||
                !ReviewRoot.IsConfigured ||
                !Path.GetFileName(ReviewRoot.Root).StartsWith($"expedicion-fundicion-qa-{edition}-", StringComparison.Ordinal))
                return;
            var root = new GameObject("RENACER R-08 · observación sintética de Fundición");
            DontDestroyOnLoad(root);
            var observer = root.AddComponent<RenacerR08FoundryObserver>();
            observer.scenario = args[i + 1];
            observer.StartCoroutine(observer.RunSafely());
        }

        void Update()
        {
            if (collectPerformance && lastFrame != 0) frameTimes.Add(Time.unscaledTime - lastFrame);
            lastFrame = Time.unscaledTime;
        }

        IEnumerator RunSafely()
        {
            report = new Receipt { tag=scenario, product=Application.productName };
            var stack = new Stack<IEnumerator>();
            stack.Push(Run());
            float start = Time.realtimeSinceStartup;
            while (stack.Count > 0 && Time.realtimeSinceStartup - start < 465)
            {
                object next;
                try
                {
                    var current = stack.Peek();
                    if (!current.MoveNext()) { stack.Pop(); continue; }
                    next = current.Current;
                }
                catch (Exception error) { report.error=error.ToString(); break; }
                if (next is IEnumerator nested) { stack.Push(nested); continue; }
                yield return next;
            }
            if (stack.Count>0 && string.IsNullOrEmpty(report.error)) report.error="Observer timeout";
            if (listener && listener.Recording) FinishAudio();
            if (host && host.Ready)
            {
                var s=Session;
                report.room=s.State.Temporary.Space;
                report.hp=Combat.Integrity.Value;
                report.schema=s.State.Schema;
                report.revision=(int)s.State.Revision;
                report.support=s.State.TesaSupportRestored;
                report.twin=Combat.TwinNeedle;
                s.Changed-=Fact;
                host.ReleaseForReview();
            }
            if (pad!=null) InputSystem.RemoveDevice(pad);
            if (keyboard!=null) InputSystem.RemoveDevice(keyboard);
            if (mouse!=null) InputSystem.RemoveDevice(mouse);
            facts?.Dispose();
            report.width=Screen.width;
            report.height=Screen.height;
            report.seconds=(int)(Time.realtimeSinceStartup-start);
            File.WriteAllText(Path.Combine(ReviewRoot.Evidence,"r07-result.json"),JsonUtility.ToJson(report,true));
            File.WriteAllLines(Path.Combine(ReviewRoot.Evidence,"r07-frame-ms.csv"),
                frameTimes.Select(t=>(t*1000).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)));
            Application.Quit(string.IsNullOrEmpty(report.error) ? 0 : 5);
        }

        IEnumerator Run()
        {
            Application.runInBackground=true;
            var menu=FindAnyObjectByType<R04Menu>();
            Need(menu && menu.Continue(),"Perfil sintético admitido");
            float until=Time.realtimeSinceStartup+45;
            while ((!(host=FindAnyObjectByType<R01Host>()) || !host.Ready) && Time.realtimeSinceStartup<until) yield return null;
            Need(host && host.Ready,"Sesión de Player lista");
            pad=InputSystem.AddDevice<Gamepad>();
            keyboard=InputSystem.AddDevice<Keyboard>();
            mouse=InputSystem.AddDevice<Mouse>();
            CursorAt(new Vector2(Screen.width*.5f,Screen.height*.5f));
            queries=new UnityPhysics(null);
            facts=new StreamWriter(Path.Combine(ReviewRoot.Evidence,"r07-facts.jsonl")) { AutoFlush=true };
            Session.Changed+=Fact;
            listener=host.View.GetComponent<R04AudioCapture>();
            report.reduced=scenario.StartsWith("campana-movil-",StringComparison.Ordinal);
            report.silent=report.reduced;
            if (Session.Paused) host.ResumeFromUI();
            ReviewProfiles.ReducedMotion=report.reduced;
            if(report.silent) ReviewProfiles.Master=0;
            yield return Wait(.85f);
            Save("inicio");
            if (scenario.StartsWith("campana-", StringComparison.Ordinal))
            {
                Need(Room == WorldGraph.FoundryMain && !Combat.TwinNeedle && !Combat.BounceNeedle,
                    "Campana con aguja inicial");
                bool fixedPosition = scenario.StartsWith("campana-fija-", StringComparison.Ordinal);
                if (!fixedPosition)
                {
                    VerifyCampanaCover(new V(4, 5.55f), new V(1.50f, 5.55f), new V(1.50f, 1.85f), new V(3.50f, 1.85f), "norte");
                    VerifyCampanaCover(new V(7, -5.40f), new V(5.50f, -5.40f), new V(5.50f, -1.85f), new V(3.50f, -1.85f), "sur");
                }
                BeginAudio(scenario);
                yield return FightAttempt(fixedPosition);
                if (!fixedPosition) Need(Combat.Completed && !Session.Defeated, "Campana y Cerrador despejados");
                else Need(!Combat.Completed && Combat.RedesignedCampana.Health == 2 &&
                    Combat.CampanaOpenFlank != 0, "La posici?n fija libera uno de tres cierres");
                yield return Wait(.35f);
                FinishAudio();
                yield break;
            }

            Need(Room == WorldGraph.FoundryRegulation, "Punto de control de Regulación");
            if (scenario == "regulacion-inicial")
            {
                Need(!Combat.TwinNeedle && !Combat.BounceNeedle && !Combat.Completed,
                    "Aguja inicial y encuentro pendiente");
                BuildRegulationCorners();
                BeginAudio(scenario);
                yield return FightAttempt(false);
                Need(Combat.Completed && !Session.Defeated, "Tres enemigos despejados");
                Need(WorldGraph.Has(Session.State.Restorations, WorldGraph.Circuit), "Circuito de Regulación confirmado");
                FinishAudio();
                yield return Wait(.35f);
                yield break;
            }

            bool install = scenario.EndsWith("-instalar", StringComparison.Ordinal);
            if (scenario.StartsWith("telar-reapertura-", StringComparison.Ordinal))
            {
                Need(Combat.Completed && Session.State.Schema == 2 && Session.State.Temporary.LoomDecisionMade,
                    "Decisión persistida en schema 2");
                VerifyLoom(install);
                Save("telar-reabierto");
                yield return Wait(.35f);
                yield break;
            }
            Need(scenario.StartsWith("telar-", StringComparison.Ordinal), "Ensayo de Telar");
            Need(Combat.Completed && Combat.TwinNeedle && !Session.State.Temporary.LoomDecisionMade,
                "Regulación despejada y Gemela antes de elegir");
            yield return Walk(GameSession.LoomPosition, .18f);
            yield return Wait(.35f);
            Save("telar-punto-interaccion");
            File.WriteAllText(Path.Combine(ReviewRoot.Evidence, "telar-esperando-e"), "");
            float untilOpen = Time.unscaledTime + 35;
            while (!Session.LoomChoicePending && Time.unscaledTime < untilOpen) yield return null;
            Need(Session.LoomChoicePending, "E de teclado abrió el diálogo");
            long priorRevision = Session.State.Revision;
            Save("telar-dialogo");
            yield return Wait(.35f);
            File.WriteAllText(Path.Combine(ReviewRoot.Evidence, "telar-esperando-flecha"), "");
            string selected = Path.Combine(ReviewRoot.Evidence, "telar-flecha-enviada");
            float untilSelect = Time.unscaledTime + 30;
            while (!File.Exists(selected) && Time.unscaledTime < untilSelect) yield return null;
            Need(File.Exists(selected) && Session.LoomChoicePending && Session.State.Revision == priorRevision,
                "Seleccionar mantiene el diálogo y la revisión");
            Save("telar-seleccion");
            yield return Wait(.35f);
            File.WriteAllText(Path.Combine(ReviewRoot.Evidence, "telar-esperando-enter"), "");
            float untilChoice = Time.unscaledTime + 35;
            while (Session.LoomChoicePending && Time.unscaledTime < untilChoice) yield return null;
            Need(!Session.LoomChoicePending && Session.State.Revision == priorRevision + 1,
                "Enter confirmó la decisión y escribió una revisión");
            VerifyLoom(install);
            Save("telar-decision");
            yield return Wait(.35f);
        }

        void VerifyLoom(bool install)
        {
            Need(Session.State.Temporary.LoomDecisionMade && Combat.TwinNeedle != install &&
                WorldGraph.Has(Session.State.Restorations, WorldGraph.ExpeditionLoom) == install,
                install ? "Gemela instalada y retirada del equipo" : "Gemela conservada y telar sin instalar");
        }

        void VerifyCampanaCover(V cover, V outer, V inner, V stance, string side)
        {
            V bell = Combat.RedesignedCampana.Position;
            Need(!queries.Visible(bell, cover) && ClearLine(cover, outer, .35f) &&
                ClearLine(outer, inner, .35f) && ClearLine(inner, stance, .35f) &&
                V.Distance(stance, bell) < 4.12f && ClearLine(stance, bell, .07f),
                "Cobertura y ruta a un ángulo de aguja inicial: " + side);
        }

        void Fact(Fact f)
        {
            if(f.Kind=="projectile.emitted" || f.Kind=="enemy.warning" || f.Kind=="space.entered" ||
                f.Kind.StartsWith("campana.",StringComparison.Ordinal) || f.Kind.StartsWith("guardian.",StringComparison.Ordinal) ||
                f.Kind.StartsWith("expedition.",StringComparison.Ordinal) || f.Kind.StartsWith("r03a.",StringComparison.Ordinal) ||
                f.Kind.StartsWith("r04.",StringComparison.Ordinal) || f.Kind=="encounter.complete" || f.Kind=="enemy.damage" ||
                f.Kind=="loom.choice" || f.Kind=="enemy.defeated" || f.Kind=="enemy.opening" || f.Kind=="player.damage" || f.Kind=="loom.choice.confirmed" || f.Kind=="enemy.interrupted")
                facts.WriteLine(JsonUtility.ToJson(new ViewFact { kind=f.Kind,detail=f.Detail,amount=f.Amount,flank=Combat.CampanaOpenFlank,
                    tick=f.Tick,room=f.Space,generation=f.Generation,px=Combat.Player.Position.x,
                    py=Combat.Player.Position.y,hp=Combat.Integrity.Value }));
        }

        void Need(bool result,string message)
        {
            if(!result) throw new InvalidOperationException(message + (host && host.Ready
                ? " en " + Session.State.Temporary.Space + " @ " + Combat.Player.Position + " · " + Combat.Integrity.Value
                : string.Empty));
            report.steps.Add(message);
        }

        IEnumerator Wait(float seconds)
        {
            float end=Time.unscaledTime+seconds;
            while(Time.unscaledTime<end) yield return null;
        }

        void InputState(V move,V aim,bool fire)
        {
            InputSystem.QueueStateEvent(pad,new GamepadState
            {
                leftStick=UnityPhysics.ToUnity(move),rightStick=UnityPhysics.ToUnity(aim),rightTrigger=fire ? 1 : 0
            });
        }

        void CursorAt(Vector2 p,bool click=false)
        {
            var state=new MouseState { position=p };
            if(click) state=state.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(mouse,state);
        }

        IEnumerator TapKey(Key key)
        {
            InputState(V.zero,V.zero,false);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return Wait(.12f);
        }

        bool ClearLine(V a,V b,float radius) => !queries.SolidEntry(a,b,radius).HasValue;

        V RouteStep(V start,V goal,float radius)
        {
            if(ClearLine(start,goal,radius)) return goal;
            var nodes=new List<V> { start, goal };
            foreach(var solid in host.GetComponentsInChildren<SolidTag>())
            {
                var box=solid.GetComponent<BoxCollider2D>();
                if(!box || !box.enabled) continue;
                var b=box.bounds;
                float margin=radius+.23f;
                if(b.size.x>12 || b.size.y>10) continue;
                nodes.Add(new V(b.min.x-margin,b.min.y-margin));
                nodes.Add(new V(b.max.x+margin,b.min.y-margin));
                nodes.Add(new V(b.min.x-margin,b.max.y+margin));
                nodes.Add(new V(b.max.x+margin,b.max.y+margin));
            }
            var distance=new float[nodes.Count];
            var previous=new int[nodes.Count];
            var closed=new bool[nodes.Count];
            for(int i=1;i<nodes.Count;i++){distance[i]=float.PositiveInfinity;previous[i]=-1;}
            for(int iteration=0;iteration<nodes.Count;iteration++)
            {
                int node=-1;
                for(int i=0;i<nodes.Count;i++)
                    if(!closed[i] && !float.IsInfinity(distance[i]) && (node<0 || distance[i]<distance[node])) node=i;
                if(node<0 || node==1) break;
                closed[node]=true;
                for(int i=1;i<nodes.Count;i++)
                {
                    if(closed[i] || !ClearLine(nodes[node],nodes[i],radius)) continue;
                    float d=distance[node]+V.Distance(nodes[node],nodes[i]);
                    if(d>=distance[i]) continue;
                    distance[i]=d; previous[i]=node;
                }
            }
            if(previous[1]<0) return goal;
            int first=1;
            while(previous[first]>0) first=previous[first];
            return nodes[first];
        }

        IEnumerator Walk(V goal,float margin=.38f)
        {
            float end=Time.unscaledTime+17;
            V way=RouteStep(Combat.Player.Position,goal,Combat.Player.Radius+.04f);
            while(V.Distance(Combat.Player.Position,goal)>margin && Time.unscaledTime<end && !Session.Defeated)
            {
                V player=Combat.Player.Position;
                if(V.Distance(way,player)<.25f) way=RouteStep(player,goal,Combat.Player.Radius+.04f);
                InputState((way-player).normalized,V.zero,false);
                yield return null;
            }
            InputState(V.zero,V.zero,false);
            Need(V.Distance(Combat.Player.Position,goal)<=margin,"Llegada física " + goal);
            yield return null;
        }

        static float GapToLane(V origin,V aim,V point,float max)
        {
            V d=point-origin;
            float along=V.Dot(d,aim);
            return along<0 || along>max ? 100 : (d-aim*along).magnitude;
        }

        float Danger(V point)
        {
            var c=Combat;
            float danger=0;
            foreach(var e in c.Enemies)
            {
                if(!e.Alive) continue;
                float dist=V.Distance(e.Position,point);
                bool visible=dist<22 && queries.Visible(e.Position,point);
                if(!visible) continue;
                if(e.Role==EnemyRole.FurnaceBell)
                {
                    if(c.CampanaPrimaryWarning) danger+=Mathf.Max(0,1.14f-GapToLane(e.Position,e.Aim,point,18))*13;
                    if(c.CampanaSecondaryWarning) danger+=Mathf.Max(0,1.14f-GapToLane(e.Position,c.CampanaSecondaryAim,point,18))*14;
                    if(c.CampanaSteamActive || c.CampanaSteamWarning)
                        danger+=Mathf.Max(0,1.92f-Mathf.Min(V.Distance(point,c.CampanaSteamFirst),V.Distance(point,c.CampanaSteamSecond)))*17;
                }
                else if(e.Role==EnemyRole.Marker && e.AttackState==1)
                    danger+=Mathf.Max(0,1.62f-V.Distance(e.AttackPoint,point))*7;
                else if(e.Role==EnemyRole.SlagBellows && (e.AttackState==1 || e.AttackState==2))
                    danger+=e.LiveFollowUp ? Mathf.Max(0,2.72f-V.Distance(e.AttackPoint,point))*16 :
                        Mathf.Max(0,1.68f-GapToLane(e.Position,e.Aim,point,18))*13;
                else if(e.Role==EnemyRole.CrossShuttle && e.AttackState==1)
                {
                    int count=c.RenacerRayCount(e);
                    for (int ray=0; ray<count; ray++)
                        danger+=Mathf.Max(0,.71f-GapToLane(e.Position,c.RenacerRay(e,ray),point,11.5f))*9;
                }
                else if(e.Role==EnemyRole.CinderPress && (e.AttackState==1 || e.AttackState==2))
                    danger+=Mathf.Max(0,1.06f-GapToLane(e.Position,e.Aim,point,4.6f))*13;
                else if(e.Role==EnemyRole.Shuttle && e.AttackState==1)
                    danger+=Mathf.Max(0,.65f-GapToLane(e.Position,e.Aim,point,18))*3;
                else if(!e.Shooter && e.Role!=EnemyRole.SlagBellows)
                {
                    float bias=V.Dot((point-e.Position).normalized,e.Aim);
                    danger+=Mathf.Max(0,(e.AttackState==1 || e.AttackState==2 ? 1.96f : 1f)-dist)*(bias>.32f ? 7 : 2);
                }
            }
            foreach(var p in c.Projectiles)
            {
                if(p.Own || !p.Active) continue;
                danger+=Mathf.Max(0,.83f-GapToLane(p.Position,p.Direction,point,p.Speed*.51f))*16;
            }
            return danger;
        }

        void BuildRegulationCorners()
        {
            foreach (var solid in host.GetComponentsInChildren<SolidTag>())
            {
                var box = solid.GetComponent<BoxCollider2D>();
                if (!box || !box.enabled || box.bounds.size.x > 12 || box.bounds.size.y > 10) continue;
                var bounds = box.bounds;
                foreach (float x in new[] { bounds.min.x - .47f, bounds.max.x + .47f })
                    foreach (float y in new[] { bounds.min.y - .47f, bounds.max.y + .47f })
                        if (InsideRegulation(new V(x, y))) regulationCorners.Add(new V(x, y));
            }
        }

        bool InsideRegulation(V point) => Mathf.Abs(point.x) < 12.3f && Mathf.Abs(point.y) < 6.42f &&
            ClearLine(point, point + new V(.015f, 0), .42f);

        float RegulationRisk(V point)
        {
            float risk = 0;
            foreach (var actor in Combat.Enemies)
            {
                if (!actor.Alive) continue;
                if (actor.Role == EnemyRole.Marker && actor.AttackState == 1)
                    risk += Mathf.Max(0, 1.85f - V.Distance(point, actor.AttackPoint)) * 13;
                if (actor.Role == EnemyRole.CinderPress)
                {
                    risk += Mathf.Max(0, 1.7f - V.Distance(point, actor.Position)) * 3;
                    if (actor.AttackState == 1 || actor.AttackState == 2)
                        risk += Mathf.Max(0, 1.04f - GapToLane(actor.Position, actor.Aim, point, 4.6f)) * 17;
                }
            }
            foreach (var shot in Combat.Projectiles)
                if (!shot.Own && shot.Active)
                    risk += Mathf.Max(0, .73f - GapToLane(shot.Position, shot.Direction, point, shot.Speed * .46f)) * 18;
            return risk;
        }

        V FindRegulationStance(V player, Combatant target)
        {
            float best = float.PositiveInfinity;
            V selected = player;
            for (int i = 0; i < 16; i++)
            {
                V stance = target.Position + V.Rotate(V.right, 22.5f * i) * 3.26f;
                if (!InsideRegulation(stance) || !ClearLine(stance, target.Position, .085f)) continue;
                float remaining = RegulationRisk(stance) * .4f;
                if (ClearLine(player, stance, .35f))
                {
                    float cost = V.Distance(player, stance) + remaining;
                    if (cost < best) { best = cost; selected = stance; }
                    continue;
                }
                foreach (var corner in regulationCorners)
                {
                    if (!ClearLine(player, corner, .35f) || !ClearLine(corner, stance, .35f)) continue;
                    float cost = V.Distance(player, corner) + V.Distance(corner, stance) + remaining;
                    if (cost < best) { best = cost; selected = corner; }
                }
            }
            return selected;
        }

        (V move, V aim, bool fire) ChooseFight()
        {
            V player = Combat.Player.Position;
            var target = Combat.Enemies.Where(e => e.Alive).OrderBy(e => V.Distance(player, e.Position) +
                (ClearLine(player, e.Position, .075f) ? 0 : 2.6f)).FirstOrDefault();
            if (target == null) return (V.zero, V.zero, false);
            V aim = (target.Position - player).normalized;
            bool guarded = target.Role == EnemyRole.CinderPress && target.AttackState == 2 &&
                V.Dot(-aim, target.Aim) >= .65f;
            bool clear = ClearLine(player, target.Position, .075f);
            bool fire = !guarded && clear && V.Distance(player, target.Position) < 4.18f;
            if (fire && RegulationRisk(player) < .15f) return (V.zero, aim, true);
            V goal = target.Position - aim * 3.2f;
            if (!clear || !ClearLine(player, goal, .34f))
            {
                if (!regulationBlocked)
                {
                    regulationBlocked = true;
                    report.steps.Add("Línea tapada: buscar un puesto de disparo alrededor de las coberturas");
                }
                if (regulationTarget != target || Session.Tick >= regulationRouteTick ||
                    V.Distance(player, regulationWaypoint) < .35f)
                {
                    regulationWaypoint = FindRegulationStance(player, target);
                    regulationTarget = target;
                    regulationRouteTick = (int)Session.Tick + 15;
                }
                goal = regulationWaypoint;
            }
            V move = V.zero;
            float best = RegulationRisk(player) + V.Distance(player, goal);
            for (int i = 0; i < 16; i++)
            {
                V direction = V.Rotate(V.right, 22.5f * i);
                V to = player + direction * .56f;
                if (!InsideRegulation(to) || !ClearLine(player, to, .33f)) continue;
                float cost = RegulationRisk(to) + V.Distance(to, goal) + .035f;
                if (cost < best) { best = cost; move = direction; }
            }
            return (move, aim, fire);
        }

        (V move,V aim,bool fire) ChooseCampana()
        {
            var c=Combat;
            var bell=c.RedesignedCampana;
            var reserve=c.Enemies.Single(e=>e.Role==EnemyRole.Closer);
            V player=c.Player.Position;
            V stance = bell.PatternStep == 0 ? FiringStance : new V(3.5f, c.CampanaOpenFlank * 1.85f);
            V move = V.Distance(player, stance) > .17f ? (RouteStep(player, stance, .35f) - player).normalized : V.zero;
            if(campanaEscape.HasValue && (V.Distance(player,campanaEscape.Value)<.19f || Danger(campanaEscape.Value)>.1f))
                campanaEscape=null;
            if(!campanaEscape.HasValue && Danger(player)>.14f)
            {
                float preferred=float.NegativeInfinity;
                for(int i=0;i<16;i++)
                {
                    V direction=V.Rotate(V.right,22.5f*i);
                    V possible=queries.Move(player,c.Player.Radius,direction*2.4f);
                    if(V.Distance(possible,player)<.18f || !queries.Visible(player,possible)) continue;
                    float score=V.Distance(player,possible)-.08f*V.Distance(possible,stance)-Danger(possible)*3;
                    if(score<=preferred) continue;
                    preferred=score; campanaEscape=possible;
                }
            }
            if(campanaEscape.HasValue) move=(campanaEscape.Value-player).normalized;
            else if(Danger(player+move*.20f)>.25f) move=V.zero;
            if(!bell.Alive && reserve.Alive && !campanaEscape.HasValue && V.Distance(player,reserve.Position)>3.8f)
                move=(RouteStep(player,reserve.Position,.35f)-player).normalized;
            var target=bell.Alive && bell.AttackState==3 ? bell : reserve;
            V delta=target.Position-player;
            bool fire=target.Alive && delta.magnitude<(c.BounceNeedle?5.85f:4.12f) && ClearLine(player,target.Position,.065f);
            if (target == bell) fire &= c.CampanaFlankAllows(player);
            if(fire && !campanaEscape.HasValue && target==bell) move=V.zero;
            return (move,delta.normalized,fire);
        }

        IEnumerator FightAttempt(bool stationary)
        {
            string space=Session.State.Temporary.Space;
            float end=Time.unscaledTime+(stationary?24:65);
            campanaEscape=null;
            if (stationary || Combat.RedesignedCampana != null)
            {
                yield return Walk(FiringStance, .18f);
                report.steps.Add("Puesto inicial: " + Combat.Player.Position);
            }
            collectPerformance=true;
            while(!Combat.Completed && !Session.Defeated && Time.unscaledTime<end)
            {
                CaptureThreats(space);
                (V move, V aim, bool fire) input = stationary ? (V.zero, (Combat.RedesignedCampana.Position - Combat.Player.Position).normalized, true) :
                    Combat.RedesignedCampana != null ? ChooseCampana() : ChooseFight();
                InputState(input.move,input.aim,input.fire);
                yield return null;
            }
            collectPerformance=false;
            InputState(V.zero,V.zero,false);
            if(stationary)
            {
                report.steps.Add("Estático: cierres restantes " + Combat.RedesignedCampana.Health + ", Miga " +
                    Combat.Integrity.Value + ", posición " + Combat.Player.Position);
                Save("ensayo-posicion-fija");
                yield return Wait(.24f);
                yield break;
            }
            if(Session.Defeated)
            {
                report.steps.Add("Derrota durante la prueba en "+space);
                yield break;
            }
            Need(Combat.Completed,"Despeje " + space + " · integridad " + Combat.Integrity.Value);
            yield return Wait(.45f);
            Save("despeje-"+space.Split('.').Last());
        }

        void CaptureThreats(string space)
        {
            var c=Combat;
            if(c.RedesignedCampana!=null)
            {
                var b=c.RedesignedCampana;
                if(c.CampanaPrimaryWarning && b.PatternStep==0) Save("campana-I-corredor");
                if(c.CampanaPrimaryWarning && c.CampanaSecondaryWarning) Save("campana-II-doble");
                if(c.CampanaSteamWarning) Save("campana-III-vapor-aviso");
                if(c.CampanaSteamActive) Save("campana-III-vapor-activo");
                if(b.Alive && b.AttackState==3) Save("campana-apertura-"+(b.PatternStep+1));
            }
            else if(space==WorldGraph.FoundryStore || space==WorldGraph.FoundryRegulation)
            {
                foreach(var e in c.Enemies)
                {
                    if(!e.Alive || e.Role==EnemyRole.Closer) continue;
                    if(e.AttackState==1) Save(e.Role+"-aviso");
                    if(e.Role==EnemyRole.RollingScreen && e.AttackState==CombatWorld.ScreenGuard) Save("biombo-guardia");
                    if(e.AttackState==3 && (e.Role==EnemyRole.CinderPress || e.Role==EnemyRole.RollingScreen))
                        Save(e.Role+"-apertura");
                }
            }
        }

        void Save(string name)
        {
            if(!captures.Add(name)) return;
            ScreenCapture.CaptureScreenshot(Path.Combine(ReviewRoot.Captures,name+".png"));
        }

        void BeginAudio(string name)
        {
            recording=name; listener.Begin();
        }

        void FinishAudio()
        {
            listener.Finish(Path.Combine(ReviewRoot.Captures,scenario+"-"+recording+".wav"));
            report.listenerPeak=Mathf.Max(report.listenerPeak,listener.Peak);
            report.audioClips+=listener.Clipped;
        }
    }
}
#endif
