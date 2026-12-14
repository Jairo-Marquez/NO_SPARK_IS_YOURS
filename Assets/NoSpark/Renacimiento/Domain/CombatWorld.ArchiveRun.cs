namespace NoSpark.Renacimiento
{
    public sealed partial class CombatWorld
    {
        public bool ArchiveRunEnabled { get; }
        const string ArchiveKeeper = "fichas.guarda";
        public const float ArchiveChargeSpeed=11.5f;
        const float ArchiveChargeReach=11.5f;
        public static bool IsArchiveKeeper(Combatant enemy)=>enemy.Id==ArchiveKeeper||enemy.Id=="reparto.guardavia"||enemy.Id==FactoryKeeperId;
        public static float ArchiveChargeRange(Combatant enemy) => V.Distance(enemy.AttackPoint,enemy.Position);
        static readonly FoundryRoom ReaderChamber=new FoundryRoom(WorldGraph.EchoDepot,
            new V(-4,1),new V(.45f,-3.65f),new V(.5f,3.6f),
            new Box(new V(-5.9f,3),new V(3.7f,1.15f)),
            new Box(new V(3,-4.8f),new V(2.45f,1)),
            new Box(new V(-.9f,1.25f),new V(.65f,2.4f)),
            new Box(new V(9.1f,3.15f),new V(3.5f,1.2f)));

        void ComposeArchiveEnemies(string space)
        {
            if(space==WorldGraph.EchoTurns)
                Enemies.Add(new Combatant(ArchiveKeeper,new V(4.1f,0),role:EnemyRole.RailKeeper)
                    {Health=54,Radius=.55f,Recovery=.75f});
            else if(space==WorldGraph.FirstDeliveryHall)
                Enemies.Add(new Combatant("reparto.guardavia",new V(1.2f,0),role:EnemyRole.RailKeeper)
                    {Health=44,Radius=.55f,Recovery=.48f});
            else if(space==WorldGraph.FirstDeliveryAntechamber)
            {
                Enemies.Add(new Combatant("reparto.tensor",new V(3.8f,-1.25f),role:EnemyRole.CableWinch)
                    {Health=42,Radius=.62f,Recovery=.58f});
                Enemies.Add(new Combatant("reparto.cruceta",new V(4.1f,1.7f),true,role:EnemyRole.CrossShuttle)
                    {Health=44,Radius=.58f,Recovery=1.48f});
            }
            else if (space == WorldGraph.DistributionRoom)
            {
                Enemies.Add(new Combatant("distribucion.tensor",new V(5,-1.35f),role:EnemyRole.CableWinch)
                    {Health=32,Radius=.62f,Recovery=.35f});
                Enemies.Add(new Combatant("distribucion.cruceta",new V(3.3f,1.75f),true,role:EnemyRole.CrossShuttle)
                    {Health=32,Radius=.58f});
            }
            else if (space==WorldGraph.DispatchDock)
                Enemies.Add(new Combatant(DispatchProwler,new V(-6.5f,.45f),role:EnemyRole.DispatchProwler)
                    {Health=46,Radius=.51f,Recovery=.5f});
            else if (space==WorldGraph.ReturnWorkshop)
                Enemies.Add(new Combatant("retorno.cruceta",new V(-5.65f,1.4f),true,role:EnemyRole.CrossShuttle)
                    {Health=20,Radius=.58f,Recovery=.45f});
            else if (space==WorldGraph.ReturnSluice)
            {
                Enemies.Add(new Combatant(DispatchProwler,new V(-6.5f,.45f),role:EnemyRole.DispatchProwler)
                    {Health=40,Radius=.51f,Recovery=.5f});
                Enemies.Add(new Combatant(ReturnWinch,new V(8.65f,-1.65f),role:EnemyRole.CableWinch)
                    {Health=40,Radius=.62f,Recovery=.95f});
            }
            else if(space==WorldGraph.EchoDepot)
            {
                Enemies.Add(new Combatant("fichas.tensor",new V(5.7f,-4.15f),role:EnemyRole.CableWinch)
                    {Health=48,Radius=.62f,Recovery=.62f});
                Enemies.Add(new Combatant("fichas.cruceta",new V(2.6f,1.75f),true,role:EnemyRole.CrossShuttle)
                    {Health=48,Radius=.58f,Recovery=1.65f});
            }
        }

        public const string DispatchProwler = "embarcadero.rondador";
        public const string ReturnWinch = "retorno.tensor";
        bool ReturnEncounter => ArchiveRunEnabled && spaceId==WorldGraph.ReturnSluice;
        bool returnProwlerTurn=true;

        bool ReturnCanWarn(Combatant actor)
        {
            if (!ReturnEncounter) return true;
            bool prowler=actor.Role==EnemyRole.DispatchProwler;
            var other=Enemies.Find(e=>e!=actor && e.Alive);
            return other==null || prowler==returnProwlerTurn && other.AttackState!=1 && other.AttackState!=2;
        }

        const float DispatchRushSpeed = 9.6f;
        const float DispatchRushDuration = .46f;
        static readonly V dispatchWestCorner = new V(-1.12f,-2.55f);
        static readonly V dispatchEastCorner = new V(3.12f,-2.55f);

        public V DispatchWarningEnd(Combatant enemy)
        {
            V end = enemy.Position + enemy.Aim * (DispatchRushSpeed * DispatchRushDuration);
            return V.Lerp(enemy.Position,end,physics.SolidEntry(enemy.Position,end,enemy.Radius) ?? 1f);
        }

        void InterruptDispatchProwler(Combatant enemy)
        {
            if (enemy.AttackState!=1 && enemy.AttackState!=0) return;
            enemy.AttackState=3;
            enemy.Recovery=.56f;
            Emit("enemy.interrupted",enemy.Id);
        }

        void StepDispatchProwler(Combatant enemy,float dt)
        {
            if (enemy.AttackState==1)
            {
                enemy.AttackRemaining-=dt;
                if (enemy.AttackRemaining>0) return;
                enemy.AttackState=2;
                enemy.AttackRemaining=DispatchRushDuration;
                Emit("enemy.charge",enemy.Id);
                return;
            }
            if (enemy.AttackState==2)
            {
                V before=enemy.Position;
                float distance=DispatchRushSpeed*N.Min(dt,enemy.AttackRemaining);
                enemy.Position=physics.Move(before,enemy.Radius,enemy.Aim*distance);
                enemy.AttackRemaining-=dt;
                bool contact=Influence.CircleEntry(before,enemy.Position,Player.Position,enemy.Radius+Player.Radius).HasValue &&
                    physics.Visible(before,Player.Position);
                if (contact) DamagePlayer(14);
                if (!contact && enemy.AttackRemaining>0 && V.Distance(before,enemy.Position)>=distance*.5f) return;
                enemy.AttackState=3;
                enemy.Recovery=.62f;
                Emit("enemy.opening",enemy.Id);
                return;
            }

            enemy.Recovery=N.Max(0,enemy.Recovery-dt);
            if (enemy.AttackState==3 && enemy.Recovery>0) return;
            enemy.AttackState=0;
            V offset=Player.Position-enemy.Position;
            bool visible=physics.Visible(enemy.Position,Player.Position);
            if (visible && offset.magnitude<3.5f && enemy.Recovery<=0 && ReturnCanWarn(enemy))
            {
                if (offset.sqrMagnitude>.001f) enemy.Aim=offset.normalized;
                enemy.AttackState=1;
                enemy.AttackRemaining=.68f;
                if (ReturnEncounter) returnProwlerTurn=false;
                Emit("enemy.warning",enemy.Id);
                return;
            }

            if (ReturnEncounter && offset.magnitude<1.75f) return;
            V approach=offset.normalized;
            if (!physics.SolidEntry(enemy.Position,Player.Position,enemy.Radius).HasValue)
            {
                V side=V.Perpendicular(approach)*(enemy.Position.y>Player.Position.y ? -1 : 1);
                V angled=(approach+side*.48f).normalized;
                if (!physics.SolidEntry(enemy.Position,enemy.Position+angled*1.2f,enemy.Radius).HasValue)
                    approach=angled;
            }
            else
            {
                V west=ReturnEncounter ? new V(6.18f,1.68f) : dispatchWestCorner;
                V east=ReturnEncounter ? new V(8.12f,1.68f) : dispatchEastCorner;
                float axis=ReturnEncounter ? 7.15f : 1;
                V far=Player.Position.x>=axis ? east : west;
                V near=enemy.Position.x<axis ? west : east;
                V goal=physics.SolidEntry(enemy.Position,far,enemy.Radius).HasValue ? near : far;
                approach=(goal-enemy.Position).normalized;
            }
            if (approach.sqrMagnitude>.001f) enemy.Aim=approach;
            enemy.Position=physics.Move(enemy.Position,enemy.Radius,approach*(4.15f*dt));
        }

        EnemyRole distributionTurn = EnemyRole.CableWinch;
        bool DistributionEncounter => ArchiveRunEnabled && spaceId==WorldGraph.DistributionRoom;

        bool DistributionCanWarn(Combatant actor)
        {
            if (!DistributionEncounter) return true;
            var partner = Enemies.Find(enemy => enemy != actor && enemy.Alive);
            return partner == null || distributionTurn == actor.Role && partner.AttackState != 1 && partner.AttackState != 2;
        }

        void DistributionWarned(Combatant actor)
        {
            if (DistributionEncounter)
                distributionTurn = actor.Role == EnemyRole.CableWinch ? EnemyRole.CrossShuttle : EnemyRole.CableWinch;
        }

        Combatant CablePartner => Enemies.Find(e=>e.Alive&&e.Role==EnemyRole.CrossShuttle);
        bool CoordinatedCable => ArchiveRunEnabled&&(spaceId==WorldGraph.Head||spaceId==WorldGraph.EchoDepot||spaceId==WorldGraph.FirstDeliveryAntechamber);
        public Influence CableSideLane(Combatant winch)
        {
            if(!CoordinatedCable||!winch.LiveFollowUp||CablePartner==null)return null;
            if (StaggeredHead) return new Influence(new V(-10.6f,winch.AttackPoint.y+winch.Aim.y*1.8f),V.right,20.5f,.80f);
            return new Influence(new V(-10.6f,winch.AttackPoint.y+winch.Aim.y*1.25f),V.right,20.5f,.96f);
        }
        void PrepareCableSide(Combatant winch)
        {
            winch.LiveFollowUp=CoordinatedCable&&CablePartner!=null;
            if(!winch.LiveFollowUp)return;
            float side=winch.AttackPoint.y>2.9f?-1:winch.AttackPoint.y<-2.9f?1:winch.PatternStep%4==0?1:-1;
            winch.Aim=new V(0,side);
            winch.CableSideContact=false;
            Emit("enemy.cable.cover",CablePartner.Id,amount:side);
        }

        void ResolveCableSide(Combatant winch)
        {
            if(Invulnerable||winch.CableSideContact||!ViveroSideActive(winch))return;
            var lane=CableSideLane(winch);
            if(lane==null||!lane.Contains(Player.Position,Player.Radius))return;
            winch.CableSideContact=true;
            DamagePlayer(16);
            Emit("enemy.cable.crossfire",CablePartner?.Id??"",amount:winch.Aim.y);
        }
    }
}
