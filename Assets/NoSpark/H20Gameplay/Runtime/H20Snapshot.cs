using System;
using NoSpark.StageA;
using NoSpark.H18Gameplay;
using NoSpark.Operation;
namespace NoSpark.H20Gameplay
{
    public enum SaveFeedback { None,Success,Error }
    public readonly struct H20Snapshot:IEquatable<H20Snapshot>
    {
        public readonly bool Depot,Service,Continue,Locked,Workshop,ReduceFlashes;
        public readonly SaveFeedback Save;
        public readonly int SaveSequence;
        public H20Snapshot(bool depot,bool service,bool resume,bool locked,bool workshop,bool reduced,SaveFeedback save,int sequence)
        {Depot=depot;Service=service;Continue=resume;Locked=locked;Workshop=workshop;ReduceFlashes=reduced;Save=save;SaveSequence=sequence;}
        public static H20Snapshot Capture(StageASession session,OperationDirector owner,SaveFeedback feedback,int sequence)
        {
            if(!session || !owner || owner.Session!=session)return new H20Snapshot(false,false,false,false,false,ReadableUI.ReduceFlashes,SaveFeedback.None,0);
            return new H20Snapshot(!owner.InRefuge && owner.IsVivero && session.RoomIndex==15 && session.Phase==TrialPhase.Cleared,
                owner.CanUseCampaign && owner.Save.profile.viveroRestored,
                owner.InRefuge && owner.CanUseCampaign && owner.Save.run!=null,
                owner.InRefuge && !owner.HeartAvailable,
                !owner.InRefuge && session.Phase==TrialPhase.Workshop,ReadableUI.ReduceFlashes,feedback,sequence);
        }
        public bool Active(string id)
        {
            switch(id)
            {case "depot_frame":return Depot;case "service_glow":return Service;case "ui_continue":return Continue;
             case "ui_mission_locked":return Locked;case "ui_workshop":return Workshop;
             case "ui_save_ok":return Save==SaveFeedback.Success;case "ui_save_error":return Save==SaveFeedback.Error;default:return false;}
        }
        public bool Equals(H20Snapshot other)=>Depot==other.Depot && Service==other.Service && Continue==other.Continue && Locked==other.Locked && Workshop==other.Workshop && ReduceFlashes==other.ReduceFlashes && Save==other.Save && SaveSequence==other.SaveSequence;
        public override bool Equals(object obj)=>obj is H20Snapshot other && Equals(other);
        public override int GetHashCode()=>HashCode.Combine(Depot,Service,Continue,Locked,Workshop,ReduceFlashes,Save,SaveSequence);
        public static string ActorWarning(EnemyActor actor)
        {
            if(!actor || !actor.Alive)return null;
            if(actor.kind==EnemyKind.Podador && actor.WarningActive)return "podador_alert";
            if(actor.kind==EnemyKind.Corredor && actor.WarningActive)return "corredor_alert";
            var garden=actor.GetComponent<GardenEnemy>();
            if(actor.kind==EnemyKind.Sembrador && garden && garden.WarningActive)return "sembrador_alert";
            return null; // Nido has no warning; Brote source identity is not retained by Core.
        }
    }
}
