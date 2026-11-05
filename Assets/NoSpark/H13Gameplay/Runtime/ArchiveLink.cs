using System.Collections.Generic;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;

namespace NoSpark.H13Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StageASession))]
    public sealed class ArchiveLink : MonoBehaviour,IArchiveGameplay
    {
        readonly Dictionary<ArchiveRoom,ArchiveScenario> scenarios=new Dictionary<ArchiveRoom,ArchiveScenario>();
        readonly ArchiveArt art=new ArchiveArt();
        StageASession session;
        OperationDirector owner;
        ArchiveEncounter encounter;
        public int CompletedMask=>encounter?encounter.Mask:0;

        public ComparisonScenario Scenario(ArchiveProgress progress,int slot)
        {
            ArchiveRoom key=progress.TemplateAt(slot);
            if(scenarios.TryGetValue(key,out var scenario))return scenario;
            scenario=ScriptableObject.CreateInstance<ArchiveScenario>();
            scenario.Configure(ArchiveRoomSpec.Get(key));
            scenarios.Add(key,scenario);
            return scenario;
        }

        public void Dress(StageASession stage,ArchiveProgress progress,int slot)
        {
            session=stage;
            if(!owner)owner=stage.GetComponent<OperationDirector>();
            encounter=stage.RoomRoot.gameObject.AddComponent<ArchiveEncounter>();
            encounter.Initialize(stage,ArchiveRoomSpec.Get(progress.TemplateAt(slot)),art,progress);
        }

        public void ConfigureEnemy(EnemyActor actor)
        {
            ArchiveMachine machine;
            switch(actor.kind)
            {
                case EnemyKind.Centinela:machine=actor.gameObject.AddComponent<ArchiveSentinel>();break;
                case EnemyKind.Registrador:machine=actor.gameObject.AddComponent<ArchiveRecorder>();break;
                default:machine=actor.gameObject.AddComponent<ArchivistGuardian>();break;
            }
            machine.UseArt(art);
        }

        bool IsCurrent(StageASession stage)=>encounter && encounter.transform==stage.RoomRoot;
        public void Tick(StageASession stage,float dt){if(IsCurrent(stage))encounter.Step(dt);}
        public bool Interact(StageASession stage)=>IsCurrent(stage) && encounter.Interact();
        public bool Ready(StageASession stage)=>IsCurrent(stage) &&
            owner.ArchiveState.CanCommit(stage.RoomIndex,encounter.Mask);
        public bool AtRecordStation(StageASession stage,bool returning)=>IsCurrent(stage) && encounter.AtRecordStation(returning);

        void Update()
        {
            if(!CanFinish)return;
            if(owner.ArchiveState.recordOpened)encounter.ShowRecordOpened();
            if(session.Input.InteractPressed)TryFinishInteraction();
        }

        public bool TryFinishInteraction()
        {
            if(!CanFinish)return false;
            if(AtRecordStation(session,false) && owner.OpenArchiveRecord())
            {
                encounter.ShowRecordOpened();
                return true;
            }
            return AtRecordStation(session,true) && owner.CompleteArchive();
        }

        bool CanFinish=>session && owner && owner.ArchiveRecordStationsAvailable && IsCurrent(session);

        void OnGUI()
        {
            if(!session || !owner || !owner.IsArchive || owner.InRefuge || owner.Overlay ||
                !IsCurrent(session) || session.Paused || session.PanelOpen || (!session.InCombat && !CanFinish))return;
            int depth=GUI.depth;GUI.depth=-3100;
            using(var ui=new ReadableUI())
            {
                string heading=encounter.Id==ArchiveRoom.Guardian && session.InCombat?BossStatus():
                    session.RoomName+" · fragmentos "+Count(owner.ArchiveState.fragments)+"/3";
                string action=session.InCombat?encounter.Hint:owner.ArchiveState.recordOpened
                    ?"Orden «Quietud» · sectores aislados. E en la salida para confirmar el servicio."
                    :"E en el terminal del norte · consulta el registro antes de regresar.";
                if(session.InCombat && encounter.Id==ArchiveRoom.Guardian && !string.IsNullOrEmpty(session.Notice))
                    action=session.Notice+" "+action;
                if(CanFinish && owner.Message.StartsWith("No se pudo guardar",System.StringComparison.Ordinal))
                    action=owner.Message;
                string text=heading+"\n"+action;
                float height=Mathf.Max(82,GUI.skin.label.CalcHeight(new GUIContent(text),ui.Width-61)+10);
                var panel=new Rect(0,ui.Height-height,ui.Width,height);
                ReadableUI.Backdrop(panel);
                Sprite icon=art.Find(CanFinish?"hud_archive_query":encounter.Warns?"hud_cover_warning":"hud_record_progress");
                if(icon)GUI.DrawTexture(new Rect(ui.Width-44,panel.y+7,33,33),icon.texture,ScaleMode.ScaleToFit);
                GUI.Label(new Rect(11,panel.y+3,ui.Width-61,height-5),text);
            }
            GUI.depth=depth;
        }

        string BossStatus()
        {
            foreach(var enemy in session.Enemies)
                if(enemy.kind==EnemyKind.Archivista)
                    return "ARCHIVISTA · Guardián mecánico · "+Mathf.CeilToInt(enemy.Health)+"/"+ArchivistGuardian.Integrity;
            return "ARCHIVISTA · Guardián mecánico";
        }

        static int Count(int mask)=>(mask&1)+((mask>>1)&1)+((mask>>2)&1);

        void OnDestroy(){foreach(var scenario in scenarios.Values)if(scenario)Destroy(scenario);}
    }
}
