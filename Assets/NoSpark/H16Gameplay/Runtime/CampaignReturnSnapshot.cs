using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using NoSpark.Operation;
using NoSpark.World;

[assembly: InternalsVisibleTo("NoSpark.H16Gameplay.Tests")]

namespace NoSpark.H14Gameplay
{
    internal enum ReturnServiceState { Unverified, Locked, Pending, Restored }

    internal sealed class ReturnService
    {
        internal string Name { get; }
        internal ReturnServiceState State { get; }
        internal string Text { get; }
        internal string Icon { get; }

        internal ReturnService(string name, ReturnServiceState state)
        {
            Name=name; State=state;
            string status;
            switch(state)
            {
                case ReturnServiceState.Restored: status="Restaurado"; Icon="service_restored"; break;
                case ReturnServiceState.Pending: status="Disponible · pendiente de restauración"; Icon="service_pending"; break;
                case ReturnServiceState.Locked: status="Bloqueado"; Icon="service_locked"; break;
                default: status="No verificable · recuperar guardado"; Icon="service_locked"; break;
            }
            Text=name+" · "+status;
        }
    }

    // Transient value-only view. No Save/Run/Profile reference escapes this capture.
    // This class never validates, repairs, writes, marks a record or consumes a notice.
    internal sealed class CampaignReturnSnapshot
    {
        internal const string Title="Estado al regresar";
        internal const string Limits="Vivero · estación pendiente. Corazón · bloqueado.";
        internal const string Recovery="La partida requiere recuperación antes de iniciar o reanudar una expedición.";
        internal IReadOnlyList<ReturnService> Services { get; }
        internal bool Verified { get; }
        internal bool HasAttempt { get; }
        internal bool CanResume { get; }
        internal string Attempt { get; }
        internal string AttemptIcon { get; }
        internal string Next { get; }

        CampaignReturnSnapshot(OperationSave save, bool usable, bool foundryAvailable,
            bool reservoirAvailable, bool archiveAvailable)
        {
            // OperationDirector owns validation; a missing checkpoint is not a fresh profile.
            Verified=usable && save?.profile!=null &&
                (save.run==null || save.run.session!=null && save.run.economy!=null);
            HasAttempt=save?.run!=null;
            CanResume=Verified && HasAttempt;
            var rows=new ReturnService[3];
            string[] names={"Fundición","Embalse","Archivo"};
            for(int i=0;i<rows.Length;i++)
            {
                var state=ReturnServiceState.Unverified;
                if(Verified)
                {
                    var operation=(CampaignOperation)i;
                    var sector=WorldFacts.Sector(save.profile,i+1,reservoirAvailable,archiveAvailable);
                    if(CampaignGuide.Restored(save.profile,operation))state=ReturnServiceState.Restored;
                    else if(sector==SectorState.Blocked || i==0 && !foundryAvailable)state=ReturnServiceState.Locked;
                    else state=ReturnServiceState.Pending;
                }
                rows[i]=new ReturnService(names[i],state);
            }
            Services=Array.AsReadOnly(rows);
            Attempt=Verified?(HasAttempt?"Intento suspendido · ":"")+CampaignGuide.Checkpoint(save.run):
                HasAttempt?"Intento conservado · reanudación no disponible hasta recuperar el guardado.":
                "Intento no verificable · recuperar guardado.";
            AttemptIcon=CanResume?"attempt_suspended":Verified?"attempt_empty":"service_locked";
            Next=!Verified?Recovery:!save.profile.foundryRestored && !foundryAvailable?
                "Fundición no está disponible en este contexto. Vuelve a la campaña para preparar la expedición.":
                CampaignGuide.Next(save.profile,reservoirAvailable,archiveAvailable);
        }

        internal static CampaignReturnSnapshot Capture(OperationSave save, bool usable,
            bool foundryAvailable, bool reservoirAvailable, bool archiveAvailable)=>
            new CampaignReturnSnapshot(save,usable,foundryAvailable,reservoirAvailable,archiveAvailable);

        internal static CampaignReturnSnapshot From(OperationDirector owner, bool foundryAvailable)=>
            Capture(owner.Save,owner.CanUseCampaign,foundryAvailable,owner.ReservoirAvailable,owner.ArchiveAvailable);
    }
}
