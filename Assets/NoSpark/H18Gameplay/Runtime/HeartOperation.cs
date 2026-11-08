using NoSpark.Core;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using NoSpark.H18Signals;
using UnityEngine;
namespace NoSpark.H18Gameplay
{
    public sealed class HeartOperation:MonoBehaviour,IHeartGameplay
    {
        readonly HeartScenario[] rooms=new HeartScenario[4];
        readonly EncounterDefinition[] objectives=new EncounterDefinition[4];
        readonly RaycastHit2D[] hits=new RaycastHit2D[64];
        readonly GardenArt art=new GardenArt();
        StageASession s;OperationDirector owner;bool choose,epilogue;Vector2 scroll;int releaseChoiceFrame=-1;
        // Presentation-only combat transition tracking; never changes encounter state.
        bool wasHeartCombat;
        public bool Ready {get;private set;}
        public bool Selecting=>choose || Time.frameCount==releaseChoiceFrame;
        public void Bind(StageASession session,OperationJourney journey,OperationDirector director)
        {
            s=session;owner=director;Ready=true;TramaRefuge.H18BlocksInput=()=>Selecting || epilogue;
            for(int i=0;i<4;i++)
            {
                string key="NoSpark/H18Gameplay/Heart0"+(i+1);
                rooms[i]=Resources.Load<HeartScenario>(key);objectives[i]=Resources.Load<EncounterDefinition>(key+"_Objective");
                if(!rooms[i] || !objectives[i] || !rooms[i].Validate(out _) || !objectives[i].Validate(rooms[i],out _))Ready=false;
            }
            owner.QuietudCommitted+=Defeated;owner.EndingCommitted+=Ending;owner.DistrictCommitted+=Entered;
        }
        void OnDestroy(){TramaRefuge.H18BlocksInput=null;if(owner){owner.QuietudCommitted-=Defeated;owner.EndingCommitted-=Ending;owner.DistrictCommitted-=Entered;}}
        void Defeated(){H18SignalBus.Emit("quietud_defeated");}
        void Ending(EndingChoice choice)
        {
            choose=false;epilogue=true;H18SignalBus.Emit("final_choice_select");
            H18SignalBus.Emit(choice==EndingChoice.Circulation?"final_circulation":"final_conservation");
        }
        void Entered(CampaignOperation operation,int room)
        {if(operation==CampaignOperation.Heart && room==16){H18SignalBus.Emit("heart_chamber_enter");H18SignalBus.Emit("amb_heart");}}
        public ComparisonScenario Scenario(int slot)=>rooms[slot];
        public EncounterDefinition Objective(int slot)=>objectives[slot];
        public void ConfigureEnemy(EnemyActor actor)
        {
            if(actor.kind==EnemyKind.Quietud)actor.gameObject.AddComponent<QuietudGuardian>();
            else if(actor.kind==EnemyKind.Sembrador || actor.kind==EnemyKind.Nido)actor.gameObject.AddComponent<GardenEnemy>();
            else if(actor.kind==EnemyKind.Remachador || actor.kind==EnemyKind.Escudero || actor.kind==EnemyKind.Prensa || actor.kind==EnemyKind.Artillero)actor.gameObject.AddComponent<FoundryEnemy>();
            // Quietud art is catalogued as a GDD proposal; do not force it into runtime.
            art.AttachActor(actor,GardenArt.ActorId(actor.kind),new Vector2(.9f,.9f));
        }
        public void Dress(StageASession session)
        {
            if(!session.InCombat && session.RoomIndex==16)choose=false;
            int index=session.RoomIndex-16;
            Color[] tones={new Color(.25f,.4f,.25f),new Color(.45f,.25f,.16f),new Color(.23f,.4f,.48f),new Color(.4f,.32f,.5f)};
            foreach(var cover in session.CoverObjects){var renderer=cover.GetComponent<SpriteRenderer>();if(renderer)renderer.color=tones[index];}
            session.Visuals.Ring("Corazón · salida segura",session.RoomRoot,RoomLayout.Exit,.7f,.08f,StageVisuals.Cyan,6,8);
            session.Notify("Corazón "+(index+1)+"/4 · "+rooms[index].DisplayName+(index==3?" · 6000 integridad; tres parejas aprendidas.":" · resuelve el objetivo y confirma extracción."));
        }
        void Update()
        {
            // Presentacion de audio: emitir solo cuando cambia el estado del combate.
            bool inCombat=owner && owner.IsHeart && !owner.InRefuge && s && s.InCombat;
            if(inCombat!=wasHeartCombat)
            {
                wasHeartCombat=inCombat;
                H18SignalBus.Emit(inCombat?"combat_heart_layer":"combat_layer_stop");
            }
            // Volver de consulta/eleccion sin confirmar un final ni alterar la campana.
            if((choose || epilogue) && s && s.Input!=null && s.Input.PausePressed)
            {releaseChoiceFrame=Time.frameCount;choose=false;epilogue=false;s.Input.Flush();}
        }
        public void Tick(StageASession session,float dt)
        {
            if(session.RoomIndex!=19 || !session.InCombat)return;
            foreach(var enemy in session.Enemies)if(enemy && enemy.Alive && enemy.kind==EnemyKind.Quietud)enemy.GetComponent<QuietudGuardian>().AdvancePhase(dt);
        }
        public bool AtExit(StageASession session)=>Vector2.Distance(session.Player.Position,RoomLayout.Exit)<=1.15f && StagePhysics.Visible(session.Player.Position,RoomLayout.Exit,hits);
        public bool Interact(StageASession session)
        {
            if(session.RoomIndex!=19 || session.Phase!=TrialPhase.Cleared || session.Paused || session.PanelOpen || owner.Overlay || owner.State.OfferPending || !AtExit(session))return false;
            choose=true;session.Input.Flush();return true;
        }
        public void ShowEpilogue(){if(owner.Save.profile.quietudDefeated)epilogue=true;}
        void OnGUI()
        {
            if(!s || !owner || TramaRefuge.AlphaBlocksInput?.Invoke()==true)return;
            if(owner.InRefuge && owner.Save.profile.quietudDefeated && !epilogue)
            {
                using(var ui=new ReadableUI())
                {if(GUI.Button(new Rect(ui.Width-310,58,298,44),"Epílogo · consultar o elegir"))epilogue=true;}
            }
            if(!choose && !epilogue)return;
            if(choose && (owner.InRefuge || !owner.IsHeart || s.Phase!=TrialPhase.Cleared || owner.Overlay || s.Paused || s.PanelOpen)){choose=false;return;}
            int depth=GUI.depth;GUI.depth=-6500;
            using(var ui=new ReadableUI())
            {
                ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));
                GUILayout.BeginArea(new Rect(24,20,ui.Width-48,ui.Height-40));scroll=GUILayout.BeginScrollView(scroll);
                ReadableUI.Title("Quietud interrumpida · elección de epílogo");
                GUILayout.Label("La elección cambia la imagen y el texto del final. Todas las piezas siguen disponibles; puedes volver a elegir desde el refugio sin repetir la campaña.");
                var choice=owner.Save.profile.ending;
                if(epilogue && choice!=EndingChoice.None)
                {
                    Color old=GUI.color;GUI.color=choice==EndingChoice.Circulation?new Color(.3f,.8f,.7f):new Color(.9f,.7f,.35f);
                    art.Banner(choice==EndingChoice.Circulation?"heart_epilogue_circulation":"heart_epilogue_conservation");
                    GUI.color=old;
                    var visual=GUILayoutUtility.GetRect(300,110,GUILayout.ExpandWidth(true));
                    GUI.color=choice==EndingChoice.Circulation?new Color(.12f,.6f,.5f):new Color(.65f,.4f,.12f);
                    for(int i=0;i<4;i++)
                    {
                        float x=visual.x+20+i*(visual.width-60)/4;
                        GUI.DrawTexture(new Rect(x,visual.y+25,42,42),Texture2D.whiteTexture);
                        if(choice==EndingChoice.Circulation && i<3)GUI.DrawTexture(new Rect(x+42,visual.y+43,(visual.width-60)/4-42,7),Texture2D.whiteTexture);
                        if(choice==EndingChoice.Conservation)GUI.DrawTexture(new Rect(x-4,visual.y+75,50,5),Texture2D.whiteTexture);
                    }
                    GUI.color=old;
                    GUILayout.Label(choice==EndingChoice.Circulation?"CIRCULACIÓN · los reguladores devuelven el pulso a las rutas abiertas.":"CONSERVACIÓN · los reguladores preservan el pulso recuperado en los sectores restaurados.");
                }
                if(ReadableUI.Button("Elegir circulación"))owner.ChooseEnding(EndingChoice.Circulation);
                if(ReadableUI.Button("Elegir conservación"))owner.ChooseEnding(EndingChoice.Conservation);
                GUILayout.Label(owner.Message);
                if(ReadableUI.Button(choose?"Volver al recinto · decidir después":"Cerrar epílogo")){choose=false;epilogue=false;}
                GUILayout.EndScrollView();GUILayout.EndArea();
            }
            if(Event.current.isMouse)Event.current.Use();GUI.depth=depth;
        }
    }
}
