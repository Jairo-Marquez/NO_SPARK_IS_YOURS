using System;
using System.Collections.Generic;
using System.IO;
using NoSpark.Renacimiento.Persistence;
using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    // Owns the playable opening and hands off to the existing menu campaign entry.
    internal sealed partial class RenacerPrologue : IDisposable
    {
        internal const string Art = "NoSpark/Renacimiento/RenacerR08/";
        const string PaintedRoad = "NoSpark/Renacimiento/PrologueArt/";
        internal const string ArrivalArt = "NoSpark/Renacimiento/RenacerR08A/";
        const string Sound = Art + "audio/";
        enum Stage { Escape, Caught, Story }
        static readonly Color Ivory = new Color(.99f,.93f,.80f);
        static readonly Color Ink = new Color(.032f,.035f,.052f,.96f);
        static readonly Color Gold = new Color(.99f,.73f,.43f);
        static readonly string[] StoryLines = {
            "El derrumbe alcanzó hasta la última casa. De su mundo, solo quedaba Miga.",
            "Tras las Puertas, el aire olía a lluvia. Miga había llegado a Trama.",
            "También aquí se abrían las mazmorras. En el Patio del Nudo seguía encendida una lámpara."
        };
        static readonly string[] StoryHeadings = { "La última luz", "Trama", "Una lámpara encendida" };
        static readonly string[] ArrivalLines = {
            "El derrumbe alcanzó hasta la última casa. De su mundo, solo quedaba Miga.",
            "Tras las Puertas, el aire olía a lluvia. Miga había llegado a Trama.",
            "Al pie de la ciudad corría agua. Alguien había dejado una lámpara encendida."
        };
        static readonly string[] RescueStory = {
            "El rencor fue cerrando las casas. Cuando el miedo tomó cuerpo, las calles se quedaron sin voz. Quedaba una luz.",
            "La pequeña luz encontró a Miga y le mostró el camino. La criatura las vio huir. Alcanzaron las Puertas antes que ella.",
            "Del otro lado corría agua. Entre el verdor y las torres quedaban sombras lejanas. Una lámpara seguía encendida."
        };
        static readonly string[] RescueHeadings = { "La última luz", "Las Puertas de Trama", "Al otro lado" };
        static readonly float[] StoryDurations = { 6f, 6f, 7f };
        readonly Camera view;
        readonly ExclusiveInput input;
        readonly Font serif;
        readonly Action complete, cancel;
        readonly Transform root;
        readonly RenacerEscape escape;
        readonly SpriteRenderer miga, creature, limbNear, limbFar, glow;
        readonly bool newOpening = FoundryExpeditionReview.TramaArrivalSelected;
        readonly bool rescueOpening = FoundryExpeditionReview.RenacerRescueSelected;
        readonly RenacerSpirit spirit;
        readonly SpriteRenderer spiritBody, spiritHalo;
        readonly SpriteRenderer[] spiritMotes = new SpriteRenderer[3];
        bool openingPanel, tutorialFinished, spiritMet;
        float tutorialMovedAt;
        readonly SpriteRenderer[] ash = new SpriteRenderer[22];
        readonly Texture2D[] panels;
        readonly Sprite[,] frames;
        readonly List<Sprite> sprites = new List<Sprite>();
        readonly Color oldBackground;
        readonly Vector3 oldCamera;
        readonly bool oldOrthographic;
        readonly float oldSize;
        readonly AudioSource ambience, score, cue;
        readonly R04AudioCapture recorder;
        readonly StreamWriter framesLog, navigationLog;
        float nextNavigation;
        readonly string runId;
        Stage stage;
#if NOSPARK_QA_BACKGROUND && DEVELOPMENT_BUILD && !UNITY_EDITOR
        internal bool QaInEscape => stage == Stage.Escape;
        internal bool QaCaught => stage == Stage.Caught;
        internal V QaPosition => escape.Position;
#endif
        V move, movedAt;
        bool paused, disposed;
        int selected, panel, direction = 2, stepSound, lastSegment;
        float beat, stride, time, nextFootfall, lastPausedAt;
        GUIStyle heading, text, small, button;

        public RenacerPrologue(Camera view, ExclusiveInput input, Font serif, bool arrival, Action complete, Action cancel)
        {
            this.view = view;
            this.input = input;
            this.serif = serif;
            this.complete = complete;
            this.cancel = cancel;
            oldCamera = view.transform.position;
            oldOrthographic = view.orthographic;
            oldBackground = view.backgroundColor;
            oldSize = view.orthographicSize;
            view.orthographic = true;
            view.backgroundColor = new Color(.055f,.053f,.082f);
            root = new GameObject("R-08 · Camino a las Puertas").transform;
            root.SetParent(view.transform.parent, false);
            string name = Path.GetFileName(ReviewRoot.Root);
            if (name.StartsWith(FoundryExpeditionReview.ProfilePrefix+$"qa-{FoundryExpeditionReview.RenacerOpeningId}-", StringComparison.Ordinal))
            {
                var args = Environment.GetCommandLineArgs();
                runId = Guid.NewGuid().ToString("N");
                if (Array.IndexOf(args,"--r08-measure") >= 0)
                {
                    framesLog = new StreamWriter(Path.Combine(ReviewRoot.Telemetry, $"r08-frames-{runId}.csv"));
                    framesLog.WriteLine("phase,frame,elapsed,dt_ms");
                }
                if (Array.IndexOf(args,"--r08-navigation") >= 0)
                    navigationLog = new StreamWriter(Path.Combine(ReviewRoot.Evidence,"r08-navigation.csv")) { AutoFlush = true };
                if (Array.IndexOf(args,"--r08-record") >= 0)
                {
                    recorder = view.gameObject.AddComponent<R04AudioCapture>();
                    recorder.Begin();
                }
            }
            ambience = Source("Viento", true);
            score = Source("Música", true);
            cue = Source("Paso y amenaza", false);

            string[] road = { "road-start","road-0","road-1","road-2","road-3","road-4","road-end" };
            for (int i=0; i<(theatre?12:road.Length); i++)
                Piece("Terreno · " + i, FoundryExpeditionReview.RenacerOrientationSelected
                    ? PaintedRoad + "prologo-" + road[theatre&&i>5?(i==11?6:(i-1)%5+1):i] : (newOpening?ArrivalArt:Art) + road[i], new Vector2((i-1)*24+5,0), new Vector2(24.02f,24), -24);
            var walls = new[] {
                new Vector4(-2,0,1,15), new Vector4(52,7.35f,110,1), new Vector4(52,-7.35f,110,1),
                new Vector4(16,-2.6f,3.2f,8.5f), new Vector4(34,2.6f,3.2f,8.5f),
                new Vector4(51,-2.8f,4.5f,7.7f), new Vector4(68,3.0f,4.5f,7.5f),
                new Vector4(86,-4.2f,4.3f,5.2f), new Vector4(100,4.1f,5,4.8f),
                new Vector4(100,-4.1f,5,4.8f), new Vector4(102,0,1,4)
            };
            if(theatre) walls=StreetWalls();
            for (int index = 0; index < walls.Length; index++)
            {
                var wall = walls[index];
                var solid = new GameObject("Escombro · sólido").transform;
                solid.SetParent(root, false);
                solid.position = new Vector3(wall.x,wall.y,0);
                solid.gameObject.AddComponent<SolidTag>();
                var collider = solid.gameObject.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(wall.z,wall.w);
                if (expandedOpening && index >= 3 && index <= (theatre?14:7)) TrackRubble(collider);
            }
            Physics2D.SyncTransforms();
            escape = new RenacerEscape(new UnityPhysics(null, root),expandedOpening?7.3f:rescueOpening?9.75f:0,expandedOpening,theatre);
            string gateArt = FoundryExpeditionReview.RenacerOrientationSelected ? PaintedRoad : Art;
            Piece("Puertas de Trama", gateArt+"gate", new Vector2(theatre?230:99,-.26f), new Vector2(12,12), 4);
            glow = Piece("Luz de las Puertas", "NoSpark/Renacimiento/Art/Menu/spark_glow", new Vector2(theatre?230:99,0), new Vector2(8,5), 5);
            creature = Piece("Masa perseguidora", Art+"creature", Vector2.zero, new Vector2(18,17), 8);
            limbFar = Piece("Extremidad lejana", Art+"limb", Vector2.zero, new Vector2(14,8), 7);
            limbNear = Piece("Extremidad próxima", Art+"limb", Vector2.zero, new Vector2(15,9), 9);
            limbNear.flipY = true;
            var migaAtlas = Resources.Load<Texture2D>("NoSpark/Renacimiento/TramaC03/miga");
            frames = new Sprite[8,6];
            for (int row=0; row<8; row++)
                for (int col=0; col<6; col++)
                {
                    int frame = col == 5 ? 15 : col;
                    frames[row,col] = MakeSprite(migaAtlas,new Rect(frame*64,migaAtlas.height-(row+1)*64,64,64),new Vector2(.5f,.22f),48);
                }
            miga = new GameObject("Miga").AddComponent<SpriteRenderer>();
            miga.transform.SetParent(root,false);
            miga.sortingOrder = 12;
            for (int i=0; i<ash.Length; i++)
                ash[i] = Piece("Ceniza", "NoSpark/Renacimiento/Art/Menu/spark_glow", Vector2.zero, Vector2.one*.11f, 14);
            panels = theatre ? LoadTheatre() : expandedOpening ? LoadCut() : newOpening
                ? new[] { Resources.Load<Texture2D>(ArrivalArt+"last-light"), Resources.Load<Texture2D>(ArrivalArt+"gates"),
                    Resources.Load<Texture2D>(ArrivalArt+"patio") }
                : new[] { Load("world-lost"), Load("crossing"), Load("trama-vista") };
            if (newOpening)
            {
                spirit=new RenacerSpirit();
                spiritBody=Piece("Espíritu guía",ArrivalArt+"spirit",Vector2.zero,new Vector2(.95f,.95f),16);
                spiritHalo=Piece("Halo del espíritu","NoSpark/Renacimiento/Art/Menu/spark_glow",Vector2.zero,
                    new Vector2(2.4f,2.2f),15);
                for(int i=0;i<spiritMotes.Length;i++) spiritMotes[i]=Piece("Estela",
                    "NoSpark/Renacimiento/Art/Menu/spark_glow",Vector2.zero,Vector2.one*.17f,15);
            }
            if (expandedOpening)
            {
                InitializePhysicalPursuit();
                InitializeRubbleArt();
            }
            if(theatre){InitStreet();StartFilm(arrival?3:0);}
            else if (arrival) BeginStory(rescueOpening?0:1);
            else if (newOpening && !rescueOpening) { openingPanel=true; BeginStory(0); }
            else ResetEscape();
        }

        Texture2D Load(string key) => Resources.Load<Texture2D>(Art + key);
        AudioSource Source(string name,bool loop)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(view.transform,false);
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        Sprite MakeSprite(Texture2D texture, Rect rect, Vector2 pivot, float ppu)
        {
            var sprite = Sprite.Create(texture,rect,pivot,ppu,0,SpriteMeshType.FullRect);
            sprites.Add(sprite);
            return sprite;
        }

        SpriteRenderer Piece(string name,string resource,Vector2 p,Vector2 size,int order)
        {
            var tex = Resources.Load<Texture2D>(resource);
            var node = new GameObject(name).AddComponent<SpriteRenderer>();
            node.transform.SetParent(root,false);
            node.sprite = MakeSprite(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),1);
            node.transform.position = p;
            node.transform.localScale = new Vector3(size.x/tex.width,size.y/tex.height,1);
            node.sortingOrder = order;
            return node;
        }

        void Loop(AudioSource source,string clip)
        {
            source.clip = Resources.Load<AudioClip>(Sound+clip);
            if (source.clip) source.Play();
        }

        void Cue(string clip,float gain)
        {
            var asset = Resources.Load<AudioClip>(clip=="spirit" ? ArrivalArt+"audio/spirit" : Sound+clip);
            if (asset) cue.PlayOneShot(asset,gain*ReviewProfiles.Master*ReviewProfiles.Effects);
        }

        void Report(string fact)
        {
            if (runId != null) Debug.Log("[R08] "+fact);
        }

        void ResetEscape()
        {
            stage = Stage.Escape;
            root.gameObject.SetActive(true);
            move = movedAt = V.zero;
            stride = time = nextFootfall = 0;
            direction = 2;
            stepSound = lastSegment = 0;
            escape.Reset();
            if(expandedOpening)
            {
                ResetPhysicalPursuit();
                ResetRubble();
                if(theatre) ResetStreet();
            }
            spirit?.Reset(rescueOpening?6.25f:3.1f);
            spiritMet=theatre;
            openingPanel=false;
            if(tutorialFinished) tutorialMovedAt=float.NegativeInfinity;
            SetPaused(false);
            Loop(ambience,"ash-wind");
            if (rescueOpening) score.Stop();
            else Loop(score,"pursuit");
            UpdateWorld();
            UpdateAudio();
            Report("escape");
        }

        void BeginStory(int start)
        {
            stage = Stage.Story;
            panel = start;
            beat = 0;
            lastPausedAt = Time.unscaledTime;
            root.gameObject.SetActive(false);
            if (expandedOpening)
            {
                portalFading=true;
                narrativeMusic=false;
                Report("story "+panel);
                return;
            }
            score.Stop();
            if (start >= 1) PlayTramaScore();
            else if (openingPanel || rescueOpening) Loop(ambience,"ash-wind");
            UpdateAudio();
            if(!openingPanel) Cue("gate",.78f);
            Report("story "+panel);
        }

        void PlayTramaScore()
        {
            Loop(ambience,"trama-air");
            Loop(score,"threshold");
        }

        void SetPaused(bool value)
        {
            if (paused == value) return;
            paused = value;
            selected = 0;
            lastPausedAt = Time.unscaledTime;
            foreach (var source in new[] { ambience,score,cue })
                if (value) source.Pause(); else source.UnPause();
            if(chaseAccent) { if(value) chaseAccent.Pause(); else chaseAccent.UnPause(); }
            Report(value ? "paused" : "resumed");
        }

        public void Step(float dt)
        {
            if (paused || stage != Stage.Escape) return;
            if(theatre&&escape.Reached)return;
            bool pursued=escape.Pursued;
            bool approaching=escape.Approaching;
            float previousX=escape.Position.x;
            escape.Step(dt,move);
            if(theatre) StreetStep(dt);
            if(theatre&&escape.Reached){closing=0;move=V.zero;return;}
            if (escape.Reached) { BeginStory(newOpening&&!rescueOpening?1:0); return; }
            if (expandedOpening)
            {
                UpdatePhysicalCue(approaching,pursued);
                if(!theatre) BreakReachedRubble();
                spiritMet |= escape.Position.x >= 3.8f;
                if (!theatre && spiritMet && spirit.GuideChase(escape.Position.x,dt > 0 ? (escape.Position.x-previousX)/dt : 0,dt))
                    Cue("spirit",.45f);
            }
            else if (!pursued && escape.Pursued)
            {
                Loop(score,"pursuit");
                Cue("pursuer",.74f);
                Report("pursuit");
            }
            if (escape.Caught)
            {
                stage = Stage.Caught;
                miga.sprite = frames[direction,5];
                selected = 0;
                lastPausedAt = Time.unscaledTime;
                score.Stop();
                if(chaseAccent) chaseAccent.Stop();
                Cue("pursuer", .88f);
                Report("caught");
            }
        }

        public void Update()
        {
            if (navigationLog != null && Time.unscaledTime > nextNavigation)
            {
                navigationLog.WriteLine(FormattableString.Invariant($"{stage},{escape.Position.x:F3},{escape.Position.y:F3},{escape.Threat:F3},{spirit?.Position.x??0:F3},{spirit?.Position.y??0:F3},{tutorialFinished}"));
                if(pursuitLog!=null) pursuitLog.WriteLine(FormattableString.Invariant($"{time:F3},{stage},{escape.ApproachTime:F3},{escape.Pursued},{escape.Position.x:F3},{escape.Threat:F3},{escape.ThreatSpeed:F3},{footContactTotal},{score.volume:F3},{chaseAccent.volume:F3},{cameraLeftEdge:F3},,"));
                nextNavigation = Time.unscaledTime + .045f;
            }
            if (framesLog != null && !paused)
                framesLog.WriteLine(FormattableString.Invariant($"{stage},{Time.frameCount},{Time.unscaledTime:F4},{1000*Time.unscaledDeltaTime:F3}"));
            if (input.Pause && stage != Stage.Caught)
            {
                SetPaused(!paused);
                return;
            }
            if (paused || stage == Stage.Caught)
            {
                int count = paused && stage != Stage.Story ? 3 : 2;
                if (input.UINext) selected = (selected+1)%count;
                if (input.UIPrevious) selected = (selected+count-1)%count;
                if (input.Retry && stage == Stage.Caught) ResetEscape();
                else if (input.UIConfirm && Time.unscaledTime-lastPausedAt > .18f) Choose(selected);
                return;
            }
            time += Time.unscaledDeltaTime;
            UpdateAudio();
            if (stage == Stage.Story)
            {
                if(theatre){TickFilm();return;}
                beat += Time.unscaledDeltaTime;
                if(expandedOpening && panel==0) TickPortalTransition();
                float duration=expandedOpening ? Cut[panel].Duration : StoryDurations[panel];
                if (beat >= duration || (beat > 1.15f && input.UIConfirm))
                {
                    if (openingPanel) ResetEscape();
                    else if (panel == panels.Length-1)
                    {
                        Report("handoff");
                        complete();
                    }
                    else
                    {
                        panel++;
                        if (!expandedOpening && panel == 1) PlayTramaScore();
                        beat = 0;
                        if(!expandedOpening) Cue("gate",.32f);
                        Report("story "+panel);
                    }
                }
                return;
            }
            if(theatre&&escape.Reached){CloseStreet();return;}
            move = input.Read(view,escape.Position,V.right,false).Move;
            var delta = escape.Position-movedAt;
            movedAt = escape.Position;
            bool moving = delta.sqrMagnitude > .00001f;
            if (moving)
            {
                if(newOpening && !tutorialFinished)
                {
                    tutorialFinished=true;
                    tutorialMovedAt=time;
                    Report("tutorial movido");
                }
                direction = ActorReview.Direction8(delta);
                stride += delta.magnitude*2.2f;
                if (time >= nextFootfall)
                {
                    Cue(stepSound++%2==0?"step-a":"step-b",.25f);
                    nextFootfall = time+.26f;
                }
            }
            int segment = (int)(escape.Position.x / 20);
            if (segment > lastSegment)
            {
                if(!expandedOpening) Cue("pursuer",.62f);
                lastSegment = segment;
                Report("route "+segment);
            }
            miga.sprite = frames[direction,moving ? 1+(int)stride%4 : 0];
            if (spirit!=null && !expandedOpening)
            {
                var position=UnityPhysics.ToUnity(escape.Position);
                spiritMet|=position.x>=3.8f;
                bool spiritCue=rescueOpening
                    ? spiritMet && spirit.Fly(position,Time.unscaledDeltaTime)
                    : spirit.Follow(position,Time.unscaledDeltaTime);
                if (spiritCue) Cue("spirit",.45f);
            }
            UpdateWorld();
        }

        void UpdateAudio()
        {
            if(expandedOpening) { MixPhysicalPursuit(); return; }
            ambience.volume = ReviewProfiles.Master*ReviewProfiles.Ambience*(stage == Stage.Story ? .42f : .62f);
            score.volume = ReviewProfiles.Master*ReviewProfiles.Ambience*(stage == Stage.Story ? .52f : .48f);
        }

        void UpdateWorld()
        {
            Vector2 p = UnityPhysics.ToUnity(escape.Position);
            bool reduced = ReviewProfiles.ReducedMotion;
            float vertical = p.y*.3f;
            float halfHeight = Mathf.Max(8.5f,9/Mathf.Max(.1f, view.aspect));
            view.orthographicSize = halfHeight;
            view.transform.position = new Vector3(Mathf.Min(theatre?230:99,p.x+3),vertical,-10);
            miga.transform.position = p;
            if (!miga.sprite) miga.sprite = frames[direction,0];
            float motion = reduced ? 0 : Mathf.Sin(escape.Elapsed*3.6f);
            float weight = reduced ? 0 : Mathf.Sin(escape.Elapsed*1.8f);
            float beastX = escape.Threat-4.7f;
            if(expandedOpening) PosePhysicalPursuer(reduced);
            else
            {
            creature.enabled=limbNear.enabled=limbFar.enabled=escape.Pursued;
            creature.transform.position = new Vector2(beastX, weight*.7f);
            limbNear.transform.position = new Vector2(beastX+4+motion*.8f,-4.1f+weight*.55f);
            limbFar.transform.position = new Vector2(beastX+3-motion*.8f,4.2f+weight*.55f);
            limbNear.transform.localRotation = Quaternion.Euler(0,0,motion*7);
            limbFar.transform.localRotation = Quaternion.Euler(0,0,-motion*7);
            }
            glow.color = new Color(.55f,.99f,.86f,reduced?.36f:.36f+.10f*Mathf.Sin(time*1.55f));
            if(spirit!=null)
            {
                bool visible=!rescueOpening||spiritMet;
                spiritBody.enabled=spiritHalo.enabled=visible;
                Vector2 pSpirit=(theatre?guide:spirit.Position)+new Vector2(0,reduced?.17f:.20f+Mathf.Sin(time*3.7f)*.16f);
                spiritBody.transform.position=spiritHalo.transform.position=pSpirit;
                spiritHalo.color=new Color(1,.68f,.3f,reduced?.65f:.65f+.10f*Mathf.Sin(time*2.3f));
                for(int i=0;i<spiritMotes.Length;i++)
                {
                    var mote=spiritMotes[i];
                    mote.enabled=visible&&!reduced;
                    mote.transform.position=pSpirit+new Vector2(-.37f-i*.32f,.17f*Mathf.Sin(time*3.2f-i));
                    mote.color=new Color(1,.78f,.48f,.48f/(i+1));
                }
            }
            for(int i=0;i<ash.Length;i++)
            {
                ash[i].enabled = !reduced;
                if (reduced) continue;
                float x = Mathf.Repeat(i*6.27f-time*(.5f+i%4*.18f),31)-15.5f;
                float y = Mathf.Repeat(i*4.81f+time*(.10f+i%3*.09f),19)-9.5f;
                ash[i].transform.position = new Vector2(view.transform.position.x+x,vertical+y);
                ash[i].color = new Color(.91f,.53f,.31f,.29f+i%3*.15f);
            }
        }

        void Choose(int index)
        {
            if (paused && index == 0) SetPaused(false);
            else if (index == (paused && stage != Stage.Story ? 2 : 1)) cancel();
            else ResetEscape();
        }

        void EnsureStyles()
        {
            if (heading != null) return;
            heading = new GUIStyle(GUI.skin.label) {font=serif,fontSize=51,alignment=TextAnchor.MiddleCenter};
            heading.normal.textColor = Ivory;
            text = new GUIStyle(GUI.skin.label) {fontSize=27,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            text.normal.textColor = Color.white;
            small = new GUIStyle(text) {fontSize=18};
            small.normal.textColor = Ivory;
            button = new GUIStyle(text) {fontSize=24,alignment=TextAnchor.MiddleCenter};
        }

        static void Fill(Rect rect,Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = before;
        }

        internal static void DrawControlPrompt(float width,float y,float boxWidth,string message,GUIStyle style,float alpha)
        {
            float x=(width-boxWidth)*.5f;
            Color ink=ReviewProfiles.HighContrast ? Color.black : Ink;
            Fill(new Rect(x,y,boxWidth,58),new Color(ink.r,ink.g,ink.b,ink.a*alpha));
            Color before=GUI.color;
            GUI.color=new Color(before.r,before.g,before.b,before.a*alpha);
            GUI.Label(new Rect(x+8,y+5,boxWidth-16,48),message,style);
            GUI.color=before;
        }

        public void Draw(bool handoff)
        {
            EnsureStyles();
            Matrix4x4 saved = GUI.matrix;
            float scale = Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width-scale*1280)/2,(Screen.height-scale*720)/2,0),
                Quaternion.identity,new Vector3(scale,scale,1));
            text.fontSize = Mathf.RoundToInt(27*ReviewProfiles.TextScale);
            small.fontSize = Mathf.RoundToInt(18*ReviewProfiles.TextScale);
            var ink = ReviewProfiles.HighContrast ? Color.black : Ink;
            if (stage == Stage.Story)
            {
                Fill(new Rect(-2000,-2000,5280,4720),ink);
                float push = newOpening || ReviewProfiles.ReducedMotion ? 0 : Mathf.Clamp01(beat/StoryDurations[panel])*22;
                GUI.BeginGroup(new Rect(0,0,1280,720));
                var frame = new Rect(-push,-push*.5625f,1280+2*push,720+push*1.125f);
                if(theatre) DrawFilm(frame);
                else if(panels[panel])
                    GUI.DrawTexture(frame,panels[panel],newOpening?ScaleMode.ScaleToFit:ScaleMode.ScaleAndCrop);
                GUI.EndGroup();
                if (!ReviewProfiles.ReducedMotion && beat < .4f)
                    Fill(new Rect(0,0,1280,720),new Color(.03f,.03f,.05f,.72f*(1-beat/.4f)));
                if(expandedOpening)
                {
                    float y=panels[panel]?564:322;
                    Fill(new Rect(196,y,888,115),ink);
                    Fill(new Rect(196,y,888,2),Gold);
                    GUI.Label(new Rect(226,y+8,828,66),theatre?FilmCaption():Cut[panel].Caption,text);
                    if(!handoff) GUI.Label(new Rect(256,y+78,768,26),input.Gamepad?"A · Avanzar":"Enter · Avanzar",small);
                }
                else
                {
                Fill(new Rect(190,515,900,176),ink);
                Fill(new Rect(190,515,900,2),Gold);
                GUI.Label(new Rect(240,523,800,54),(rescueOpening?RescueHeadings:StoryHeadings)[panel],heading);
                GUI.Label(new Rect(225,578,830,71),(rescueOpening?RescueStory:newOpening?ArrivalLines:StoryLines)[panel],text);
                if (!handoff) GUI.Label(new Rect(256,657,768,26),input.Gamepad?(openingPanel?"A · Comenzar":"A · Avanzar"):(openingPanel?"Enter · Comenzar":"Enter · Avanzar"),small);
                }
            }
            else if (stage == Stage.Escape)
            {
                if(theatre) DrawStreet();
                bool close = escape.Pursued && escape.Position.x-escape.Threat < 6.4f;
                string guidance = escape.Position.x >= (theatre?213:88) ? "Cruza las Puertas de Trama" :
                    escape.Elapsed < 5.5f ? (input.Gamepad ? "Stick izquierdo · Corre hacia la derecha" :
                    (ReviewProfiles.ArrowMovement ? "Flechas" : "WASD")+" · Corre hacia la derecha") :
                    (newOpening?"Sigue al espíritu hacia las Puertas":"Sigue las brasas hacia las Puertas");
                if(newOpening && !PausedOrHiddenTutorial())
                {
                    float alpha=ReviewProfiles.ReducedMotion ? 1f : tutorialFinished ?
                        Mathf.Clamp01(1-(time-tutorialMovedAt)/.26f) : Mathf.Clamp01((time+.08f)/.55f);
                    string moveName=input.Gamepad?"Stick izquierdo":ReviewProfiles.ArrowMovement?"Flechas":"WASD";
                    DrawControlPrompt(1280,expandedOpening?245:294,380,"Moverse · "+moveName,text,alpha);
                }
                if(!newOpening||close||escape.Position.x>=(theatre?213:88))
                {
                Fill(new Rect(30,27,373,64),ink);
                Fill(new Rect(30,27,close?5:3,64),close?new Color(.98f,.35f,.26f):Gold);
                GUI.Label(new Rect(46,35,337,44),close?"La criatura está cerca":guidance,small);
                }
            }
            if (paused || stage == Stage.Caught)
            {
                Fill(new Rect(-2000,-2000,5280,4720),new Color(.015f,.016f,.024f,.70f));
                Fill(new Rect(404,193,472,327),ink);
                Fill(new Rect(404,193,472,2),Gold);
                GUI.Label(new Rect(416,207,448,69),paused?"Pausa":"Te alcanzó",heading);
                int count = paused && stage != Stage.Story ? 3 : 2;
                for (int i=0; i<count; i++)
                {
                    var rect = new Rect(458,299+i*58,364,49);
                    if (i==selected) Fill(rect,new Color(.35f,.23f,.16f));
                    string label = paused && i==0 ? "Reanudar" : i==count-1 ? "Volver al menú" : "Reintentar";
                    if (GUI.Button(rect,label,button)) Choose(i);
                }
            }
            GUI.matrix = saved;
        }

        bool PausedOrHiddenTutorial() => paused || tutorialFinished &&
            (ReviewProfiles.ReducedMotion || time-tutorialMovedAt>.26f);

        public void FinishCapture()
        {
            if (!recorder || !recorder.Recording) return;
            try { recorder.Finish(Path.Combine(ReviewRoot.Captures,$"r08-prologue-{runId}.wav")); }
            catch (Exception ex) { Debug.LogWarning("[R08] WAV "+ex.Message); }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if(theatre) ReleaseFilm();
            framesLog?.Dispose();
            DisposePhysicalPursuit();
            navigationLog?.Dispose();
            FinishCapture();
            if (recorder) UnityEngine.Object.Destroy(recorder);
            foreach (var source in new[] { ambience,score,cue })
            {
                if (!source) continue;
                source.Stop();
                UnityEngine.Object.Destroy(source.gameObject);
            }
            if (root)
            {
                root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(root.gameObject);
            }
            foreach (var sprite in sprites) UnityEngine.Object.Destroy(sprite);
            if (!view) return;
            view.orthographic = oldOrthographic;
            view.orthographicSize = oldSize;
            view.backgroundColor = oldBackground;
            view.transform.position = oldCamera;
        }
    }
}
