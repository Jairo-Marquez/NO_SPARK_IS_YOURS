using System.Collections.Generic;
using NoSpark.Core;
using NoSpark.Operation;
using NoSpark.StageA;
using UnityEngine;
namespace NoSpark.H21Gameplay
{
    public sealed class H21TrialJourney:JourneyDefinition
    {
        H21Recipe recipe;OperationDirector owner;H21RoomProfile[] rooms;EncounterDefinition[] objectives;
        readonly HashSet<EnvironmentalDevice> lit=new HashSet<EnvironmentalDevice>();
        readonly HashSet<long> arcs=new HashSet<long>();readonly HashSet<int> seals=new HashSet<int>();
        readonly Vector2[] sealPoints={new Vector2(-5,-2.7f),new Vector2(0,2.7f),new Vector2(5,-2.7f)};
        int progress,completedBeforeRoom,baseArcs,castMask,holding=-1;float held;
        bool kitBroken,seedCast;StageASession subscribed;
        public StageASession Session {get;private set;}
        public bool Awaiting {get;private set;}
        public int ProgressValue=>progress;
        public bool ReadyToCommit=>Session && Session.Phase==TrialPhase.Cleared && Session.RoomIndex==RoomCount-1 && !kitBroken && progress==H21Ids.Required(recipe.Id);
        public override int RoomCount=>H21Ids.Rooms(recipe.Id);
        public override int WorkshopAfterRoom=>RoomCount-2;
        public override bool ExternalLoadout=>true;
        public override bool ExtendedLaws=>true;
        public override bool AllowsArcCheckpoint=>recipe.Id==H21Ids.Circuit;
        public override bool AllowsResinLaw=>recipe.Law==EffectKind.Resina;
        public override bool ControlsRestart=>true;
        public override float EnemyTempo=>owner.Save.enemyTempo;
        public override float PlayerDamageScale(HitInfo hit)=>owner.Save.damageHelp;
        public override string Introduction=>recipe.Principle;
        public override string Completion=>"Objetivo resuelto. Confirma el registro sin dinero ni piezas permanentes.";
        public override ComparisonScenario GetRoom(int room)=>rooms[room];
        public override EncounterDefinition GetEncounter(int room)=>objectives[room];
        public override bool BlocksSimulation(StageASession s)=>Awaiting || ReadyToCommit;
        public override bool CanAdvance(StageASession s)=>s.RoomIndex<RoomCount-1 || s.InCombat && (recipe.Id==H21Ids.Winter || recipe.Id==H21Ids.Reservoir2 && progress==1);
        public void Bind(H21Recipe data,OperationDirector director,int savedProgress)
        {
            recipe=data;owner=director;progress=savedProgress;rooms=new H21RoomProfile[RoomCount];objectives=new EncounterDefinition[RoomCount];
            for(int i=0;i<RoomCount;i++)
            {
                rooms[i]=CreateInstance<H21RoomProfile>();rooms[i].Bind(recipe,i);
                if(recipe.Id==H21Ids.Winter || recipe.Id==H21Ids.Reservoir2 && i==2)
                {var objective=CreateInstance<EncounterDefinition>();objective.kind=EncounterKind.Rescue;objective.interactions=new[]{new Vector2(-6.1f,2.6f),new Vector2(-.5f,-2.5f),new Vector2(6.1f,2.5f)};objectives[i]=objective;}
            }
        }
        public override bool Validate(out string error)
        {
            error=null;if(rooms==null || owner==null)return false;
            for(int i=0;i<RoomCount;i++)if(!rooms[i].Validate(out error) || objectives[i] && !objectives[i].Validate(rooms[i],out error))return false;
            return true;
        }
        public void RestoreProgress(int value){progress=value;completedBeforeRoom=value;}
        public override void ConfigureEnemy(EnemyActor actor)
        {if(recipe.Research && recipe.Id!=H21Ids.Archive2 && recipe.Id!=H21Ids.Vivero2 && Session && Session.RoomIndex==2)actor.gameObject.AddComponent<ResearchTarget>();}
        public override void DressRoom(StageASession s)
        {
            Session=s;Awaiting=s.CanEdit;s.LawSelectionRule=law=>law==recipe.Law;
            if(subscribed!=s){Unsubscribe();subscribed=s;s.Facts.ArcResolved+=OnArc;s.Facts.ReturnTravelled+=OnReturn;s.Facts.ChannelCast+=OnCast;}
            if(s.InCombat)
            {
                lit.Clear();arcs.Clear();seals.Clear();castMask=0;seedCast=false;held=0;holding=-1;baseArcs=s.ArcCount;completedBeforeRoom=progress;
                if(recipe.Id==H21Ids.Return || recipe.Id==H21Ids.Seed)
                    for(int i=0;i<sealPoints.Length;i++)s.Visuals.Ring("Sello "+(i+1),s.RoomRoot,sealPoints[i],.4f,.06f,StageVisuals.Cyan,5,4);
                if(recipe.Id==H21Ids.Furnace)for(int i=0;i<s.Devices.Count;i++)
                    s.Visuals.Ring("Rejilla marcada "+(s.RoomIndex*2+i+1),s.RoomRoot,s.Devices[i].Position,.5f,.055f,StageVisuals.Cyan,5,4);
            }
        }
        void OnArc(ArcResolvedFact fact)
        {
            if(recipe.Id!=H21Ids.Circuit || !Session.InCombat || fact.Room!=Session.RoomIndex || !fact.Donated || Session.Donation.Law!=EffectKind.Chispa || fact.Victims.Count<2 || !arcs.Add(fact.Execution))return;
            progress=Mathf.Min(3,progress+1);
        }
        void OnReturn(ReturnSegmentFact fact)
        {
            if(recipe.Id!=H21Ids.Return || !Session.InCombat || fact.Room!=Session.RoomIndex || Session.Channels[0].Shape!=ShapeKind.Retorno)return;
            // Three global distinct seals; the objective is in the final marked room only.
            if(Session.RoomIndex!=RoomCount-1)return;
            for(int i=0;i<sealPoints.Length;i++)if(fact.Crosses(sealPoints[i],.4f) && seals.Add(i))progress=seals.Count;
        }
        void OnCast(int channel,long execution)
        {
            if(!Session.InCombat)return;
            if(recipe.Id==H21Ids.Rhythms && Session.Channels[0].Trigger==TriggerKind.Ritmo && Session.Channels[1].Trigger==TriggerKind.Manual)castMask|=1<<channel;
            if(recipe.Id==H21Ids.Seed && channel==0 && Session.Channels[0].Shape==ShapeKind.Semilla)seedCast=true;
        }
        public bool StartRoom()
        {
            if(!Session || !Awaiting || !Session.CanEdit)return false;
            Awaiting=false;if(Session.Paused)Session.TogglePause();Session.OpenPlan();Session.SelectLaw(recipe.Law,LayoutKind.Cruce);Session.ConfirmAndStart();
            if(!Session.InCombat){Awaiting=true;return false;}return true;
        }
        bool ValidKit(StageASession s)=>s.Channels[0].Trigger==H21Ids.TriggerA(recipe.Id) && s.Channels[0].Shape==H21Ids.ShapeA(recipe.Id) && s.Channels[0].Effect==H21Ids.EffectA(recipe.Id) && s.Channels[1].Trigger==H21Ids.TriggerB(recipe.Id) && s.Channels[1].Shape==ShapeKind.Halo && s.Channels[1].Effect==H21Ids.EffectB(recipe.Id) && s.Donation.Law==recipe.Law;
        public override void TickRoom(StageASession s,float dt)
        {
            if(!ValidKit(s)){kitBroken=true;return;}
            if(recipe.Id==H21Ids.Furnace)
            {
                foreach(var device in s.Devices)if(device.Cycle.Law==EffectKind.Brasa && (device.Cycle.Phase==DevicePhase.Active || device.Cycle.TotalPulses>0))lit.Add(device);
                progress=completedBeforeRoom+lit.Count;return;
            }
            if(recipe.Id==H21Ids.Seed && s.RoomIndex==RoomCount-1 && seedCast)
            {
                int near=-1;for(int i=0;i<sealPoints.Length;i++)if(!seals.Contains(i) && Vector2.Distance(s.Player.Position,sealPoints[i])<.8f)near=i;
                if(!s.Input.InteractHeld || near<0){holding=-1;held=0;}
                else {if(holding!=near){holding=near;held=0;}held+=dt;if(held>=1){seals.Add(near);progress=seals.Count;held=0;holding=-1;}}
            }
            if(!recipe.Research || s.RoomIndex!=2 || progress!=0)return;
            if(recipe.Id==H21Ids.Vivero && s.ArcCount>baseArcs)progress=1;
            else if(recipe.Id==H21Ids.Foundry || recipe.Id==H21Ids.Foundry2)
            {int count=0;foreach(var d in s.Devices)if(d.Cycle.Law==EffectKind.Brasa && d.Cycle.TotalPulses>=4)count++;if(count>=(recipe.Id==H21Ids.Foundry?1:2))progress=1;}
            else if(recipe.Id==H21Ids.Reservoir || recipe.Id==H21Ids.Reservoir2)
            {foreach(var valve in s.Valves)if(valve.State.Phase==ValvePhase.Active){progress=1;break;}}
            else if(recipe.Id==H21Ids.Archive || recipe.Id==H21Ids.Archive2)
            {foreach(var plate in s.EchoPlates)if(recipe.Id==H21Ids.Archive?plate.Copies>0:plate.EnemyCopies>0){progress=1;break;}}
            else if(recipe.Id==H21Ids.Vivero2)
            {foreach(var b in s.RoomRoot.GetComponentsInChildren<ImpulseBellows>())if(b.DisplacedEnemies>0){progress=1;break;}}
        }
        public override bool CanResolveCombat(StageASession s)
        {
            if(kitBroken)return false;
            if(recipe.Id==H21Ids.Furnace)return lit.Count==2;
            if(recipe.Id==H21Ids.Rhythms)return castMask==3;
            if(recipe.Id==H21Ids.Circuit)return s.RoomIndex<RoomCount-1 || progress==3;
            if(recipe.Id==H21Ids.Return || recipe.Id==H21Ids.Seed)return s.RoomIndex<RoomCount-1 || progress==3;
            return !recipe.Research || s.RoomIndex<2 || progress==1;
        }
        public override void RoomResolved(StageASession s)
        {
            if(recipe.Id==H21Ids.Winter && !kitBroken && s.Objective!=null && s.Objective.Kind==EncounterKind.Rescue && s.Objective.Extracted && ValidKit(s))progress++;
            if(recipe.Id==H21Ids.Rhythms && castMask==3 && !kitBroken)progress++;
        }
        void Unsubscribe(){if(subscribed){subscribed.Facts.ArcResolved-=OnArc;subscribed.Facts.ReturnTravelled-=OnReturn;subscribed.Facts.ChannelCast-=OnCast;}subscribed=null;}
        void OnDestroy()
        {
            Unsubscribe();if(rooms!=null)foreach(var room in rooms)if(room)Destroy(room);
            if(objectives!=null)foreach(var objective in objectives)if(objective)Destroy(objective);
        }
    }
}
