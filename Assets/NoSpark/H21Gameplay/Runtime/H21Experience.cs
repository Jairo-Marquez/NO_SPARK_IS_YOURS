using System;
using NoSpark.H17Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
namespace NoSpark.H21Gameplay
{
    [DisallowMultipleComponent]
    public sealed class H21Experience:MonoBehaviour
    {
        StageASession original,session;OperationDirector owner;AlphaApplication alpha;
        StageAConfig loanConfig;H21TrialJourney trial;GameObject host;H21Recipe recipe;
        Func<bool> priorBlock,ourBlock;
        H21Attempt restore;string key,selected="",status="";int hint;
        bool menu,initialized,committed,first,writeError,alphaEnabled,ownsSuspension;
        string attemptedStamp="",persistedStamp="";int priorProgress;
        Transform clueRoom;GameObject clueMarker;
        Vector2 scroll;
        readonly ReadableUI.Navigation navigation=new ReadableUI.Navigation();
        H21PresentationSnapshot current=H21PresentationSnapshot.Empty;
        public event Action<H21PresentationSnapshot> SnapshotChanged;
        public H21PresentationSnapshot GetSnapshot()=>current;
        public StageASession ActivitySession=>session;
        public bool ActivityReady=>initialized;
        public bool IsBound=>original && owner;
        // Called inside the existing ReadableUI/scroll scope; no overlay competes for input.
        public event Action<Rect,H21PresentationSnapshot> DrawPresentationCard;
        void Update()
        {
            if(menu && Keyboard.current?.escapeKey.wasPressedThisFrame==true){menu=false;original?.Input?.Flush();}
            if(!IsBound)
            {
                foreach(var s in FindObjectsByType<StageASession>(FindObjectsSortMode.None))if(s.gameObject.scene==gameObject.scene && s.Player && s.GetComponent<OperationDirector>())
                {Bind(s);break;}
            }
            var input=session?session.Input?.Asset:original?original.Input?.Asset:null;
            bool controls=IsBound && TramaRefuge.AlphaBlocksInput?.Invoke()!=true &&
                (menu || host && (!session || !session.InCombat || session.Paused || writeError));
            navigation.Poll(input,controls);
            if(menu && input?.FindAction("UI/Cancel",false)?.WasPressedThisFrame()==true){menu=false;original.Input?.Flush();}
        }
        void Bind(StageASession s)
        {
            if(owner){owner.H21ClueCommitted-=Clue;owner.AdvancedContractCommitted-=AdvancedCompleted;owner.CampaignSnapshotChanged-=CampaignChanged;}
            original=s;owner=s.GetComponent<OperationDirector>();owner.UseFullReservoirItinerary=true;owner.H21CompletionProof=Proof;owner.H21ClueCommitted+=Clue;owner.AdvancedContractCommitted+=AdvancedCompleted;
            owner.CampaignSnapshotChanged+=CampaignChanged;
            InstallBlock();
        }
        void InstallBlock()
        {
            if(ourBlock!=null && ReferenceEquals(TramaRefuge.H18BlocksInput,ourBlock))return;
            priorBlock=TramaRefuge.H18BlocksInput;ourBlock=()=>menu || priorBlock?.Invoke()==true;TramaRefuge.H18BlocksInput=ourBlock;
        }
        void OnEnable(){if(owner){owner.H21ClueCommitted-=Clue;owner.AdvancedContractCommitted-=AdvancedCompleted;owner.H21ClueCommitted+=Clue;owner.AdvancedContractCommitted+=AdvancedCompleted;
            owner.CampaignSnapshotChanged-=CampaignChanged;owner.CampaignSnapshotChanged+=CampaignChanged;
            owner.H21CompletionProof=Proof;InstallBlock();}}
        void OnDisable()
        {
            if(owner){owner.H21ClueCommitted-=Clue;owner.AdvancedContractCommitted-=AdvancedCompleted;
            owner.CampaignSnapshotChanged-=CampaignChanged;owner.H21CompletionProof=null;}
            if(ReferenceEquals(TramaRefuge.H18BlocksInput,ourBlock))TramaRefuge.H18BlocksInput=priorBlock;
            CloseHost();if(clueMarker)Destroy(clueMarker);clueMarker=null;menu=false;current=H21PresentationSnapshot.Empty;
        }
        public bool AcceptPilot(StageASession s,OperationDirector director,int index)
        {
            if(!IsBound && s && director)Bind(s);
            if(director!=owner)return false;
            TryBegin(index==0?H21Ids.Vivero:H21Ids.Foundry);return true; // Never fall back around an H21 gate.
        }
        public bool TryBegin(string id)
        {
            var next=H21Catalog.Find(id);
            if(!isActiveAndEnabled || !IsBound || host || next==null ||
                owner.Save.run!=null && !H21Ids.Advanced(id) || !owner.H21Available(id) ||
                owner.Save.h21Attempt!=null && owner.Save.h21Attempt.id!=id)
            {status="Actividad no disponible o hay otra investigación/contrato suspendido.";return false;}
            if(H21Ids.Advanced(id))
            {
                if(!owner.StartAdvancedContract(id)){status=owner.Message;return false;}
                selected=id;menu=false;status="";Publish(IdleSnapshot());return true;
            }
            restore=owner.Save.h21Attempt;key=restore?.key??Guid.NewGuid().ToString("N");recipe=next;selected=id;
            hint=0;initialized=committed=first=writeError=false;attemptedStamp=persistedStamp="";priorProgress=restore?.progress??0;menu=false;scroll=Vector2.zero;
            trial=ScriptableObject.CreateInstance<H21TrialJourney>();trial.Bind(next,owner,priorProgress);
            if(!trial.Validate(out string error)){status=error??"Escenario H21 inválido";Destroy(trial);trial=null;return false;}
            loanConfig=Instantiate(original.config);
            loanConfig.triggerA=H21Ids.TriggerA(id);loanConfig.shapeA=H21Ids.ShapeA(id);loanConfig.effectA=H21Ids.EffectA(id);
            loanConfig.triggerB=H21Ids.TriggerB(id);loanConfig.shapeB=ShapeKind.Halo;loanConfig.effectB=H21Ids.EffectB(id);
            host=new GameObject("H21 · sesión temporal sin economía");host.SetActive(false);SceneManager.MoveGameObjectToScene(host,gameObject.scene);
            session=host.AddComponent<StageASession>();session.config=loanConfig;session.journey=trial;session.existingInput=original.existingInput;session.provisionalCat=original.provisionalCat;session.unlitMaterial=original.unlitMaterial;
            session.playerPrefab=original.playerPrefab;session.podadorPrefab=original.podadorPrefab;session.artilleroPrefab=original.artilleroPrefab;session.corredorPrefab=original.corredorPrefab;session.projectilePrefab=original.projectilePrefab;session.conductorPrefab=original.conductorPrefab;
            alpha=FindAnyObjectByType<AlphaApplication>();if(alpha){alphaEnabled=alpha.enabled;alpha.enabled=false;}
            ownsSuspension=true;original.gameObject.SetActive(false);host.SetActive(true);status="";Publish(ActivitySnapshot("intro"));return true;
        }
        void LateUpdate()
        {
            if(!IsBound)return;
            if(!host)
            {
                UpdateClue();
                var next=IdleSnapshot();
                bool contractProgress=owner.HasAdvancedContract && next.activityId==current.activityId && next.progress>current.progress;
                Publish(next,contractProgress?"h21.contract.progress":"");return;
            }
            if(!session || !session.Player || session.Input==null)return;
            if(!initialized)
            {
                if(restore!=null)
                {
                    trial.RestoreProgress(restore.progress);
                    if(!(restore.checkpoint.ArcCombat!=null?session.RestoreArcCheckpoint(restore.checkpoint):session.RestoreSafeCheckpoint(restore.checkpoint))){status="No se pudo reanudar; se conserva el punto seguro.";CloseHost();return;}
                    persistedStamp=attemptedStamp=Stamp();
                }
                initialized=true;
            }
            if(trial.Awaiting && session.PanelOpen)session.ClosePanel();
            if(!committed && !session.InCombat && session.Phase!=TrialPhase.Defeated && Stamp()!=attemptedStamp)PersistSafe();
            int progress=trial.ProgressValue;string cue="";
            if(recipe.Contract && progress>priorProgress)cue="h21.contract.progress";
            priorProgress=progress;
            string phase=committed?"completed":writeError || session.Phase==TrialPhase.Defeated?"failed":trial.Awaiting?"intro":session.RoomIndex==2 && recipe.Research?"chamber":session.InCombat?"combat":"return";
            if(current.phaseId!=phase && phase=="chamber" && session.InCombat)cue="h21.research.chamber";
            Publish(ActivitySnapshot(phase),cue);
        }
        string Stamp()=>session.RoomIndex+":"+(int)session.Phase+":"+trial.ProgressValue;
        public bool PersistSafe()
        {
            if(!session || !session.Player || committed)return false;
            var checkpoint=session.CaptureSafeCheckpoint();if(checkpoint==null)return false;
            string stamp=Stamp();if(persistedStamp==stamp){writeError=false;return true;}
            attemptedStamp=stamp;
            if(!owner.SaveH21Attempt(new H21Attempt{id=recipe.Id,key=key,progress=trial.ProgressValue,checkpoint=checkpoint}))return SaveFailed();
            persistedStamp=stamp;writeError=false;status="Punto seguro guardado.";return true;
        }
        bool SaveFailed()
        {writeError=true;status="No se confirmó el guardado. Se conserva el último punto seguro. "+owner.Message;Publish(ActivitySnapshot("failed"),"h21.ui.save_error");return false;}
        public bool ConfirmRoom()=>initialized && !committed && PersistSafe() && trial.StartRoom();
        bool Proof(string id,string token)=>host && initialized && !committed && recipe.Id==id && key==token && trial.ReadyToCommit;
        public bool ConfirmReward()
        {
            if(!initialized || committed || !trial.ReadyToCommit || !PersistSafe())return false;
            if(!owner.CommitH21Activity(recipe.Id,key,out first))return SaveFailed();
            committed=true;writeError=false;status=first?(recipe.Contract?"◆ Emblema cosmético · "+recipe.Title+". Reto confirmado.":"Registro único de investigación confirmado."):"Ya registrado: sin nuevos pagos ni emblemas.";
            Publish(ActivitySnapshot("completed"),first && recipe.Contract?"h21.contract.complete":"");return true;
        }
        public bool Suspend()
        {
            if(!host)return false;
            if(!committed && session && session.InCombat && trial.AllowsArcCheckpoint)
            {
                var combat = session.CaptureArcCheckpoint();
                if (combat == null) { status="No se pudo capturar el combate. El punto previo se conserva."; return false; }
                if (!owner.SaveH21Attempt(new H21Attempt{id=recipe.Id,key=key,progress=trial.ProgressValue,checkpoint=combat}))
                    return SaveFailed();
            }
            if(!committed && session && !session.InCombat && session.Phase!=TrialPhase.Defeated && !PersistSafe())return false;
            if(!committed && owner.Save.h21Attempt?.key!=key)return false;
            var prior=recipe;CloseHost();status=owner.Save.h21Attempt?.checkpoint?.ArcCombat!=null
                ?"Regreso al refugio. El combate quedó guardado."
                :"Regreso al refugio. La actividad conserva su último punto seguro.";
            Publish(new H21PresentationSnapshot(prior.Research?"research":"contract",prior.Id,prior.District,"return",status,0,H21Ids.Required(prior.Id),"none",owner.Save.profile.H21Completed(prior.Id),false,ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated));return true;
        }
        public bool Withdraw()
        {
            if(!IsBound || !owner.InRefuge || !owner.AbandonH21Attempt())return host?SaveFailed():false;
            CloseHost();status="Actividad retirada. Sin pagos ni cambios en la expedición suspendida.";return true;
        }
        void CloseHost()
        {
            if(host){host.SetActive(false);Destroy(host);}
            if(loanConfig)Destroy(loanConfig);if(trial)Destroy(trial);
            if(ownsSuspension && alpha)alpha.enabled=alphaEnabled;
            if(ownsSuspension && original && !original.gameObject.activeSelf && gameObject.scene.isLoaded){original.gameObject.SetActive(true);original.Input?.Flush();}
            ownsSuspension=false;
            host=null;session=null;trial=null;loanConfig=null;alpha=null;restore=null;initialized=false;committed=false;
        }
        public bool RevealPrinciple(){if(!host || !recipe.Research)return false;hint=Math.Max(1,hint);return true;}
        public bool RevealSolution(){if(!host || !recipe.Research || hint<1)return false;hint=2;return true;}
        public bool StartPrecision()=>StartProtocol(H21Ids.Precision);
        public bool StartProtocol(string id)
        {
            if(!IsBound || host || !owner.StartH21Free(id)){status=owner?owner.Message:"No disponible";return false;}
            menu=false;selected=id;Publish(IdleSnapshot(),"h21.protocol.select");return true;
        }
        void UpdateClue()
        {
            int clue=owner.H21VisibleClue;
            if(clue<0){if(clueMarker)clueMarker.SetActive(false);return;}
            if(clueRoom!=original.RoomRoot || !clueMarker)
            {
                if(clueMarker)Destroy(clueMarker);clueRoom=original.RoomRoot;
                clueMarker=new GameObject("Pista H21 · E");clueMarker.transform.SetParent(clueRoom,false);
                original.Visuals.Ring("Pista visible · cuadrado",clueMarker.transform,RoomLayout.Relay,.75f,.07f,StageVisuals.Cyan,7,4);
            }
            clueMarker.SetActive(true);
        }
        void Clue(string id)
        {
            var r=H21Catalog.Find(id);if(r==null)return;
            Publish(new H21PresentationSnapshot("research",id,r.District,"available","Pista registrada; investigación en el refugio.",0,1,"none",owner.Save.profile.H21Completed(id),false,ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated),"h21.research.clue");
        }
        H21PresentationSnapshot ActivitySnapshot(string phase)=>new H21PresentationSnapshot(recipe.Research?"research":"contract",recipe.Id,recipe.District,phase,
            writeError || committed?status:recipe.Principle,trial?trial.ProgressValue:0,H21Ids.Required(recipe.Id),hint==2?"solution":hint==1?"principle":"none",owner.Save.profile.H21Completed(recipe.Id),host!=null,ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated);
        H21PresentationSnapshot IdleSnapshot()
        {
            if(!owner.InRefuge && owner.HasAdvancedContract)
            {
                var active=H21Catalog.Find(owner.ActiveContract);
                return new H21PresentationSnapshot("contract",active.Id,owner.GetCampaignSnapshot().districtId,
                    original.Phase==TrialPhase.Defeated?"failed":original.InCombat?"combat":original.CanEdit?"intro":"return",
                    active.Principle,owner.H21ContractProgress,H21Ids.Required(active.Id),"none",owner.Save.profile.H21Completed(active.Id),
                    active.Id==H21Ids.Echo || active.Id==H21Ids.Custodian,ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated);
            }
            bool precision=!owner.InRefuge && H21Ids.Protocol(owner.H21Protocol);
            if(precision)return new H21PresentationSnapshot("protocol",owner.H21Protocol,owner.GetCampaignSnapshot().districtId,original.Phase==TrialPhase.Defeated?"failed":original.InCombat?"combat":original.CanEdit?"intro":"return",H21Catalog.Find(owner.H21Protocol)?.Principle??"",owner.H21Protocol==H21Ids.Precision?owner.H21Cures:0,owner.H21Protocol==H21Ids.Precision?1:0,"none",false,false,ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated);
            // H26: the normal campaign publishes objective truth, not a generic "none" card.
            if(!owner.InRefuge || string.IsNullOrEmpty(selected))
            {
                var fact=owner.GetCampaignSnapshot();
                return new H21PresentationSnapshot(owner.InRefuge?"refuge":"operation","",fact.districtId,
                    fact.phaseId,fact.objective,fact.progress,fact.required,"none",false,false,
                    ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated);
            }
            var r=H21Catalog.Find(selected);bool available=r!=null && (H21Ids.Protocol(r.Id)?owner.H21CanStartFree:owner.H21Available(r.Id));
            return new H21PresentationSnapshot(owner.InRefuge?"refuge":"none",owner.InRefuge?selected:"",owner.InRefuge?r?.District??"":"",available?"available":"locked",owner.InRefuge?r?.Blocked??r?.Principle??"":"",0,r!=null?H21Ids.Required(r.Id):0,"none",r!=null && owner.Save.profile.H21Completed(r.Id),false,ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated);
        }
        void AdvancedCompleted(string id,bool first)
        {
            var item=H21Catalog.Find(id);
            Publish(new H21PresentationSnapshot("contract",id,item.District,"completed",item.Principle,
                H21Ids.Required(id),H21Ids.Required(id),"none",true,false,ReadableUI.ReduceFlashes,owner.Save.profile.quietudDefeated),
                first?"h21.contract.complete":"");
        }
        void CampaignChanged(CampaignGameplaySnapshot state)
        {
            if(isActiveAndEnabled && IsBound && !host)Publish(IdleSnapshot());
        }
        void Publish(H21PresentationSnapshot next,string cue="")
        {
            if (IsBound)
            {
                var profile = owner.Save.profile;
                string ending = profile.ending == EndingChoice.None ? "" : profile.ending.ToString().ToLowerInvariant();
                next = next.WithCampaign(owner.GetCampaignSnapshot(),ending);
            }
            if(current.Same(next))return;current=next;var listeners=SnapshotChanged;
            if(listeners!=null)foreach(Delegate listener in listeners.GetInvocationList())try{((Action<H21PresentationSnapshot>)listener)(next.WithCue(cue));}catch(Exception){}
        }
        void OnGUI()
        {
            if(!IsBound)return;
            if(!host && !owner.InRefuge)
            {
                if(clueMarker && clueMarker.activeInHierarchy)using(var ui=new ReadableUI())GUI.Label(new Rect(12,ui.Height-48,ui.Width-24,40),"□ Pista visible junto al relé · E");
                return;
            }
            if(!host && TramaRefuge.AlphaBlocksInput?.Invoke()==true)return;
            int depth=GUI.depth;GUI.depth=-8500;
            using(var ui=new ReadableUI(navigation))
            {
                if(!host && !menu)
                {
                    DrawCard(new Rect(8,ui.Height-164,ui.Width-16,96));
                    if(GUI.Button(new Rect(8,ui.Height-55,284,46),"H21–H24 · Actividades opcionales")){menu=true;scroll=Vector2.zero;}
                }
                else if(host && (!initialized || !session.Player))GUILayout.Label("Preparando equipo temporal…");
                else if(host && session.InCombat && !session.Paused && !writeError)
                {
                    DrawCard(new Rect(8,ui.Height-196,ui.Width-16,96));
                    GUI.Label(new Rect(10,ui.Height-64,ui.Width-20,58),recipe.Title+" · "+trial.ProgressValue+"/"+H21Ids.Required(recipe.Id)+" · Esc: ayuda/retorno");
                }
                else
                {
                    ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));GUILayout.BeginArea(new Rect(22,16,ui.Width-44,ui.Height-32));scroll=GUILayout.BeginScrollView(scroll);
                    if(host)ActivityPanel();else RefugePanel();
                    GUILayout.EndScrollView();GUILayout.EndArea();
                    if(Event.current.isMouse)Event.current.Use();
                }
            }
            GUI.depth=depth;
        }
        void RefugePanel()
        {
            ReadableUI.Title("Actividades opcionales · H21–H24");GUILayout.Label("No son necesarias para terminar la campaña. Préstamos aislados; sin remaches ni poder permanente.");
            if(DrawPresentationCard!=null)DrawCard(GUILayoutUtility.GetRect(240,96,GUILayout.ExpandWidth(true)));
            foreach(var r in H21Catalog.Recipes)if(ReadableUI.Button((r.Id==selected?"› ":"")+r.Title+(owner.Save.profile.H21Completed(r.Id)?" · registrado":"")))selected=r.Id;
            var selectedRecipe=H21Catalog.Find(selected);
            if(selectedRecipe!=null)
            {
                GUILayout.Label(selectedRecipe.Principle);if(selectedRecipe.Research)GUILayout.Label("PROPUESTA_NO_APROBADA: disposición técnica y texto provisional; validación de diseño pendiente.");if(selectedRecipe.Contract && owner.Save.profile.H21Completed(selectedRecipe.Id))GUILayout.Label("◆ Emblema cosmético · "+selectedRecipe.Title+". Reto confirmado.");if(selectedRecipe.Blocked!=null)GUILayout.Label("No disponible · "+selectedRecipe.Blocked);
                else if(H21Ids.Protocol(selectedRecipe.Id))
                {GUI.enabled=owner.H21CanStartFree;if(ReadableUI.Button("Iniciar expedición libre · "+selectedRecipe.Title))StartProtocol(selectedRecipe.Id);GUI.enabled=true;}
                else
                {
                    GUILayout.Label("Semilla fija "+selectedRecipe.Seed+" · "+selectedRecipe.Equipment);
                    if(!owner.H21Available(selected))GUILayout.Label(selectedRecipe.Contract?"Requiere Archivo restaurado y un espacio de intento disponible.":"Encuentra primero la pista visible del distrito.");
                    GUI.enabled=owner.H21Available(selected) && (owner.Save.h21Attempt==null || owner.Save.h21Attempt.id==selected);
                    if(ReadableUI.Button((owner.Save.h21Attempt?.id==selected || owner.Save.run?.contractId==selected)?"Reanudar punto seguro":"Entrar con equipo temporal"))TryBegin(selected);GUI.enabled=true;
                }
            }
            if(owner.Save.h21Attempt!=null)
            {GUILayout.Label("Actividad suspendida: "+owner.Save.h21Attempt.id);if(ReadableUI.Button("Retirar únicamente esa actividad"))Withdraw();}
            GUILayout.Label(status);if(ReadableUI.Button("Cerrar y volver al refugio"))menu=false;
        }
        void ActivityPanel()
        {
            ReadableUI.Title(recipe.Title);GUILayout.Label("Semilla "+recipe.Seed+" · "+recipe.Equipment);GUILayout.Label(recipe.Principle);GUILayout.Label(status);
            if(DrawPresentationCard!=null)DrawCard(GUILayoutUtility.GetRect(240,96,GUILayout.ExpandWidth(true)));
            if(recipe.Research)
            {
                GUILayout.Label("Dos combates finitos y una cámara conocida. El préstamo se devuelve al salir.");
                if(hint==0 && ReadableUI.Button("Consultar principio"))RevealPrinciple();
                if(hint>=1)GUILayout.Label(recipe.Principle);
                if(hint==1 && ReadableUI.Button("Consultar solución completa · sin perder registro"))RevealSolution();
                if(hint==2)GUILayout.Label(recipe.Solution);
            }
            if(writeError && ReadableUI.Button("Reintentar punto seguro"))PersistSafe();
            if(trial.Awaiting && ReadableUI.Button("Confirmar equipo temporal y continuar"))ConfirmRoom();
            if(session.Paused && !trial.Awaiting && ReadableUI.Button("Volver a jugar"))session.TogglePause();
            if(!committed && trial.ReadyToCommit && ReadableUI.Button("Confirmar registro único"))ConfirmReward();
            if(session.Phase==TrialPhase.Defeated)GUILayout.Label("Derrota: reanuda el último punto seguro o retira el ensayo; ningún pago nuevo.");
            if(ReadableUI.Button(committed?"Regresar al refugio":trial.AllowsArcCheckpoint && session.InCombat?"Guardar combate y volver al refugio":"Volver al último punto seguro y devolver préstamo")){Suspend();return;}
            if(!committed && ReadableUI.Button("Retirar esta actividad sin recompensa"))Withdraw();
        }
        void DrawCard(Rect area)
        {
            var listeners=DrawPresentationCard;
            if(listeners!=null)foreach(Action<Rect,H21PresentationSnapshot> draw in listeners.GetInvocationList())
                try{draw(area,current);}catch(Exception exception){Debug.LogException(exception);}
        }
    }
}
