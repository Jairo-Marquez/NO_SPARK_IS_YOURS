using System;
using System.Collections.Generic;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.World;
using UnityEngine;
namespace NoSpark.H08Expedition
{
    // Optional scene component. The original H08 scene has no district extension.
    public interface IH08DistrictLink : IH08ContentSource
    {
        void Prepare(GameObject root, H08Catalog story, StageASession session);
        void Show(Transform markersRoot, StageASession session);
        bool Target(Vector2 player, out float distance, out string hint);
        string Interact(Vector2 player);
        bool AccessOpen { get; }
        string Objective { get; }
    }

    [DisallowMultipleComponent]
    public sealed class H08ExpeditionController:MonoBehaviour
    {
        public TextAsset hotspotsAsset;
        [SerializeField] MonoBehaviour approachLink; // Only the H10 scene binds this adapter.
        public IH08ContentSource ContentOverride {get;set;} // Test seam, never creates a production substitute.
        IH08DistrictLink foundryLink, currentLink;
        readonly HashSet<string> visitReads=new HashSet<string>(StringComparer.Ordinal);
        readonly RaycastHit2D[] sightHits=new RaycastHit2D[64];
        bool FoundryVisit=>currentLink!=null;
        StageASession session;OperationDirector owner;TramaRefuge refuge;
        GameObject holder,zone;H08Catalog catalog;
        bool active,busy,registered,queued,blocked;string panel="",message="";int selected=-1,line;float latch;
        Vector2 scroll;Vector3 cameraPosition;float cameraSize;
        readonly Dictionary<string,List<SpriteRenderer>> markers=new Dictionary<string,List<SpriteRenderer>>();
        public bool Active=>active;
        public string Status=>message;
        public GameObject ContentRoot=>zone;
        void Update()
        {
            if(!registered)
            {
                session=GetComponent<StageASession>();owner=GetComponent<OperationDirector>();refuge=GetComponent<TramaRefuge>();
                if(!session || session.Input==null || !owner || !refuge)return;
                foundryLink=approachLink ? approachLink as IH08DistrictLink :
                    GetComponent(typeof(IH08DistrictLink)) as IH08DistrictLink;
                owner.FoundryApproachEnabled=approachLink && foundryLink!=null;
                registered=true;owner.H08Enabled=true;owner.PrepareFoundryExploration=foundryLink!=null;owner.SafeDistrictEntry+=DistrictEntered;
                refuge.NewAttemptOverride=RequestNew;refuge.ResumeOverride=RequestResume;
            }
            if(queued && !active && !owner.InRefuge)
            {
                queued=false;
                try
                {
                    bool alreadySaved=foundryLink!=null && owner.H08Exploring &&
                        owner.Save.run?.session.room==8 && owner.Save.run.h08Exploration;
                    if(!alreadySaved && !owner.SetExplorationCheckpoint(true)){blocked=true;message=owner.Message;}
                    else{PrepareContent(8);BeginWalking();blocked=false;}
                }
                catch(Exception ex){ContentFailed(ex);}
            }
            if(blocked && owner.InRefuge){blocked=false;refuge.RestorePresentation();}
            if(!active)return;
            if(owner.InRefuge){StopWalking();return;}
            latch=Mathf.Max(0,latch-Time.unscaledDeltaTime);
            if(session.Input.PausePressed){panel=panel==""?"pause":"";session.Input.Flush();latch=.2f;}
            if(session.Input.InteractPressed && latch<=0)
            {
                latch=.2f;
                if(panel=="story")AdvanceStory();
                else if(panel=="")TryInteract();
            }
        }
        void DistrictEntered(int room){if(room==8 && owner.H08Enabled && !busy)queued=true;}
        IH08ContentSource Source()
        {
            if(ContentOverride!=null)return ContentOverride;
#if UNITY_EDITOR
            if(!hotspotsAsset)hotspotsAsset=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(H08ContentSource.AssetPath);
#endif
            return new H08ContentSource(hotspotsAsset);
        }
        void PrepareContent(int room)
        {
            if(holder)throw new InvalidOperationException("Ya existe una entrada H08 preparada.");
            currentLink=room==8?foundryLink:null;
            var source=currentLink!=null?(IH08ContentSource)currentLink:Source();catalog=source.Read();
            holder=new GameObject("H08 · conector LAPTOP");holder.transform.SetParent(transform,false);
            zone=source.Build(holder.transform,owner.Save.profile.foundryRestored);
            H08Navigation.AdaptAndCheckRoot(zone,holder.transform);
            if(!zone.activeSelf)throw new InvalidOperationException("Build devolvió una raíz inactiva.");
            Physics2D.SyncTransforms();
            if(FoundryVisit)currentLink.Prepare(zone,catalog,session);
            else H08Navigation.ValidatePath(zone.transform,catalog,session.Player.Radius,owner.Save.profile);
            holder.SetActive(false);
        }
        public bool RequestNew()
        {
            if(!registered || busy || active || !refuge.Active || !owner.InRefuge || !owner.CanUseCampaign)return false;
            busy=true;
            try
            {
                PrepareContent(0);
                if(!owner.TryStartOperation(true)){DisposeContent();return false;}
                BeginWalking();return true;
            }
            catch(Exception ex){ContentFailed(ex);return false;}
            finally{busy=false;}
        }
        public bool RequestResume()
        {
            if(!registered || busy || active || !refuge.Active || !owner.InRefuge)return false;
            busy=true;
            try
            {
                bool walking=owner.Save.run!=null && owner.Save.run.h08Exploration;
                if(walking)PrepareContent(owner.Save.run.session.room);
                if(!owner.Resume()){DisposeContent();return false;}
                if(walking)BeginWalking();else refuge.SuspendPresentation();
                // For a normal checkpoint only the physical refuge needs to hide; re-enable its observer.
                if(!walking)refuge.RestorePresentation();
                return true;
            }
            catch(Exception ex){ContentFailed(ex);return false;}
            finally{busy=false;}
        }
        void BeginWalking()
        {
            if(active)throw new InvalidOperationException("Doble entrada a exploración rechazada.");
            active=true;panel="";latch=.25f;message="";
            if(FoundryVisit)message=owner.FoundryApproachEnabled
                ?"Entrada segura: se conserva tu elección. La válvula, el relé y la compuerta se reinician."
                :"Entrada segura: los mecanismos se reinician al salir y reanudar.";
            refuge.SuspendPresentation();
            if(session.RoomRoot)session.RoomRoot.gameObject.SetActive(false);
            var hud=session.GetComponent<ReadableHUD>();if(hud)hud.enabled=false;
            cameraPosition=session.GameCamera.transform.position;cameraSize=session.GameCamera.orthographicSize;
            holder.SetActive(true);session.Player.FinishRoom();session.Player.Teleport(zone.transform.TransformPoint(H08Navigation.Entry));session.Input.Flush();Physics2D.SyncTransforms();
            var gates=new GameObject("Conector · accesos de ida y regreso").transform;gates.SetParent(zone.transform,false);
            session.Visuals.Ring("Regreso",gates,H08Navigation.Entry,.65f,.06f,StageVisuals.Copper,25,4);
            session.Visuals.Ring("Continuar operación",gates,H08Navigation.Exit,.65f,.06f,StageVisuals.Cyan,25,6);
            if(FoundryVisit)currentLink.Show(gates,session);
            foreach(var h in catalog.hotspots)if(h.Available(owner.Save.profile))
                markers[h.id]=session.Visuals.Ring("Examinar · "+h.title,gates,h.Position,.4f,.035f,Seen(h)?StageVisuals.Copper:StageVisuals.Amber,24,12);
        }
        void FixedUpdate()
        {
            if(!active || !session || !zone)return;
            session.Input.Poll(panel!="",true);session.Player.Tick(Time.fixedDeltaTime,false);
            var local=zone.transform.InverseTransformPoint(session.Player.Position);
            local.x=Mathf.Clamp(local.x,-10,10);local.y=Mathf.Clamp(local.y,-5,5);
            session.Player.Teleport(zone.transform.TransformPoint(local));Physics2D.SyncTransforms();
        }
        void LateUpdate()
        {
            if(!active || !zone)return;
            if(session.RoomRoot)session.RoomRoot.gameObject.SetActive(false);
            var hud=session.GetComponent<ReadableHUD>();if(hud)hud.enabled=false;
            Vector3 center=zone.transform.TransformPoint(Vector3.zero);
            session.GameCamera.transform.position=new Vector3(center.x,center.y,cameraPosition.z);
            Vector3 axisX=zone.transform.TransformVector(new Vector3(10,0)),axisY=zone.transform.TransformVector(new Vector3(0,5));
            Vector3 extent=new Vector3(Mathf.Abs(axisX.x)+Mathf.Abs(axisY.x),Mathf.Abs(axisX.y)+Mathf.Abs(axisY.y));
            session.GameCamera.orthographicSize=Mathf.Max(6.5f,Mathf.Abs(extent.y)+1.5f,(Mathf.Abs(extent.x)+1)/Mathf.Max(.1f,session.GameCamera.aspect));
        }
        bool Seen(H08Hotspot h)=>FoundryVisit?visitReads.Contains(h.id):WorldFacts.Seen(owner.Save.profile,H08Story.SeenId(h.id));
        bool CanSee(Vector2 target)=>!FoundryVisit ||
            (target-session.Player.Position).sqrMagnitude<.000001f ||
            StagePhysics.Visible(session.Player.Position,target,sightHits);
        int NearestHotspot()
        {
            if(!zone)return -1;float nearest=1.15f;int result=-1;
            for(int i=0;i<catalog.hotspots.Length;i++)
            {
                var h=catalog.hotspots[i];if(!h.Available(owner.Save.profile))continue;
                float distance=Vector2.Distance(session.Player.Position,zone.transform.TransformPoint(h.Position));
                if(distance<nearest && CanSee(zone.transform.TransformPoint(h.Position))){result=i;nearest=distance;}
            }
            return result;
        }
        public bool TryInteract()
        {
            if(!active || panel!="" || !zone)return false;
            Vector2 position=session.Player.Position;
            if(Vector2.Distance(position,zone.transform.TransformPoint(H08Navigation.Entry))<1.15f){panel="return";return true;}
            int candidate=NearestHotspot();
            if(FoundryVisit)
            {
                if(currentLink.AccessOpen && NearExit(position))return ContinueOperation();
                if(currentLink.Target(position,out float distance,out _) &&
                    (candidate<0 || distance<=Vector2.Distance(position,zone.transform.TransformPoint(catalog.hotspots[candidate].Position))))
                {message=currentLink.Interact(position);return true;}
                if(candidate<0 && NearExit(position))
                {message="Acceso cerrado. "+currentLink.Objective;return true;}
            }
            else if(NearExit(position)){panel="exit";return true;}
            if(candidate<0)return false;
            selected=candidate;line=0;panel="story";scroll=Vector2.zero;return true;
        }
        bool NearExit(Vector2 position)
        {
            Vector2 exit=zone.transform.TransformPoint(H08Navigation.Exit);
            return Vector2.Distance(position,exit)<1.15f && CanSee(exit);
        }
        public bool AdvanceStory()
        {
            if(!active || panel!="story" || selected<0 || selected>=catalog.hotspots.Length)return false;
            var h=catalog.hotspots[selected];
            if(!h.Available(owner.Save.profile) || Vector2.Distance(session.Player.Position,zone.transform.TransformPoint(h.Position))>=1.15f){panel="";return false;}
            if(line+1<h.lines.Length){line++;scroll=Vector2.zero;return true;}
            if(!FoundryVisit && !owner.MarkWorldSeen(H08Story.SeenId(h.id))){message="No se ha podido registrar la lectura. Conserva esta sesión y vuelve a intentarlo.";return false;}
            if(markers.TryGetValue(h.id,out var ring))foreach(var sprite in ring)if(sprite)sprite.color=StageVisuals.Copper;
            if(FoundryVisit)visitReads.Add(h.id);
            panel="";message=FoundryVisit?"Observación leída en esta visita.":"Lectura registrada.";return true;
        }
        public bool ContinueOperation()
        {
            if(!active || FoundryVisit && !currentLink.AccessOpen || !H08Story.CanContinue(session.RoomIndex,session.Phase) || !NearExit(session.Player.Position))return false;
            session.Player.FinishRoom();
            if(!owner.SetExplorationCheckpoint(false)){message=owner.Message;return false;}
            StopWalking();return true;
        }
        public bool ReturnToRefuge()
        {
            if(!active)return false;session.Player.FinishRoom();
            if(!owner.ReturnToRefuge())return false;
            StopWalking();return true;
        }
        void StopWalking()
        {
            active=false;panel="";
            session.Input.Flush();session.GameCamera.transform.position=cameraPosition;session.GameCamera.orthographicSize=cameraSize;
            DisposeContent();refuge.RestorePresentation();
            if(session.RoomRoot)session.RoomRoot.gameObject.SetActive(!owner.InRefuge);
            var hud=session.GetComponent<ReadableHUD>();if(hud)hud.enabled=!owner.InRefuge;
        }
        void DisposeContent(){if(holder){holder.SetActive(false);Destroy(holder);}holder=null;zone=null;catalog=null;currentLink=null;markers.Clear();visitReads.Clear();}
        void ContentFailed(Exception error)
        {
            if(active)StopWalking();else DisposeContent();
            blocked=!owner.InRefuge;message=error.Message;owner.Message=(foundryLink!=null?"No se abrió el enlace de expedición: ":"No se abrió el enlace H08: ")+message;
        }
        void OnGUI()
        {
            if(!active && !blocked)return;
            int old=GUI.depth;GUI.depth=-5000;
            using(var ui=new ReadableUI())
            {
                if(blocked)
                {
                    ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));GUILayout.BeginArea(new Rect(20,20,ui.Width-40,ui.Height-40));
                    ReadableUI.Title(foundryLink!=null?"Enlace a Fundición detenido":"Enlace H08 detenido de forma segura");GUILayout.Label(message);GUILayout.Label("No se saltará la exploración ni se generará un escenario sustituto. Conserva el checkpoint e instala/corrige el paquete CELULAR.");
                    if(ReadableUI.Button("Reintentar el enlace")){blocked=false;queued=true;}
                    if(ReadableUI.Button("Guardar y volver al refugio"))
                    {
                        if(owner.ReturnToRefuge()){blocked=false;refuge.RestorePresentation();}
                        else message=owner.Message;
                    }
                    GUILayout.EndArea();
                }
                else if(panel=="")
                {
                    string heading=FoundryVisit?"FUNDICIÓN DE BARRO · "+currentLink.Objective:session.RoomIndex==0?"VIVERO · Explora antes de los encuentros. Atravesarlo no restaura su estación.":"VIVERO · Enlace hacia Fundición. Equipo e integridad conservados; la estación de Vivero sigue pendiente.";
                    float headerHeight=Mathf.Max(66,GUI.skin.label.CalcHeight(new GUIContent(heading),ui.Width-20)+12);
                    ReadableUI.Backdrop(new Rect(0,0,ui.Width,headerHeight));GUI.Label(new Rect(10,4,ui.Width-20,headerHeight-8),heading);
                    var p=session.Player.Position;string hint=FoundryVisit && owner.FoundryApproachEnabled
                        ?"WASD mover · Espacio esquivar · E interactuar · Esc guardar y volver"
                        :"WASD mover · E examinar · Esc: guardar y volver / ayuda";
                    if(Vector2.Distance(p,zone.transform.TransformPoint(H08Navigation.Entry))<1.15f)hint="E — Regresar al refugio conservando el intento";
                    else if(FoundryVisit)
                    {
                        int nearest=NearestHotspot();
                        if(currentLink.AccessOpen && NearExit(p))hint="E — Entrar en la operación de Fundición";
                        else if(currentLink.Target(p,out float distance,out string action) &&
                            (nearest<0 || distance<=Vector2.Distance(p,zone.transform.TransformPoint(catalog.hotspots[nearest].Position))))hint=action;
                        else if(nearest>=0)hint="E — "+catalog.hotspots[nearest].title+(Seen(catalog.hotspots[nearest])?" · leído":"");
                        else if(NearExit(p))hint="E — Examinar acceso cerrado";
                        if(message!="")hint+="\n"+message;
                    }
                    else if(NearExit(p))hint=session.RoomIndex==8?"E — Continuar a Fundición":"E — Continuar a los encuentros de Vivero";
                    else{int nearest=NearestHotspot();if(nearest>=0){var h=catalog.hotspots[nearest];hint="E — "+h.title+(Seen(h)?" · leído":"");}}
                    float hintHeight=Mathf.Max(64,GUI.skin.label.CalcHeight(new GUIContent(hint),ui.Width-20)+12);
                    ReadableUI.Backdrop(new Rect(0,ui.Height-hintHeight,ui.Width,hintHeight));GUI.Label(new Rect(10,ui.Height-hintHeight+4,ui.Width-20,hintHeight-8),hint);
                }
                else
                {
                    ReadableUI.Backdrop(new Rect(8,8,ui.Width-16,ui.Height-16));GUILayout.BeginArea(new Rect(20,18,ui.Width-40,ui.Height-36));scroll=GUILayout.BeginScrollView(scroll);
                    if(panel=="story")
                    {
                        var h=catalog.hotspots[selected];ReadableUI.Title(h.title);GUILayout.Label(h.lines[line]);GUILayout.Label((line+1)+" / "+h.lines.Length);
                        if(ReadableUI.Button(line+1<h.lines.Length?"Continuar · E":"Terminar lectura · E"))AdvanceStory();
                    }
                    else
                    {
                        ReadableUI.Title(panel=="exit"?"Continuar la expedición":FoundryVisit?"Fundición · punto seguro":"Vivero · punto seguro");
                        GUILayout.Label(FoundryVisit
                            ?"Reanudas en la entrada segura de Fundición. Los mecanismos y las lecturas de esta visita se reinician. El intento y sus decisiones se conservan."
                            :"Puedes regresar y reanudar este intento desde la entrada de exploración. Se conservan decisiones y lecturas; no se guarda posición exacta ni combate en curso.");
                        if(panel=="exit" && ReadableUI.Button(session.RoomIndex==8?"Entrar en Fundición":"Continuar con los siete encuentros de Vivero"))ContinueOperation();
                        if(ReadableUI.Button("Guardar checkpoint de entrada"))owner.SaveSafe();
                        if(ReadableUI.Button("Guardar y regresar al refugio"))ReturnToRefuge();
                    }
                    GUILayout.Label(owner.Message+"\n"+message);
                    if(ReadableUI.Button("Cerrar · Esc")){panel="";session.Input.Flush();}
                    GUILayout.EndScrollView();GUILayout.EndArea();
                }
            }
            GUI.depth=old;
        }
        void OnDestroy()
        {
            if(owner){owner.SafeDistrictEntry-=DistrictEntered;owner.H08Enabled=false;if(approachLink)owner.FoundryApproachEnabled=false;if(foundryLink!=null)owner.PrepareFoundryExploration=false;}
            if(refuge){refuge.NewAttemptOverride=null;refuge.ResumeOverride=null;refuge.RestorePresentation();}
            DisposeContent();
        }
    }
}
