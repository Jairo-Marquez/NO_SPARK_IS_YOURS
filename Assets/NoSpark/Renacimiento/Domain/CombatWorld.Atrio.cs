using System;

namespace NoSpark.Renacimiento
{
    public interface IAtrioDynamicPhysics
    {
        void SetAtrioObstacle(int index,V center,V size);
    }

    internal sealed class AtrioVolley
    {
        public bool Mampara,Lastre;
    }

    public sealed partial class CombatWorld
    {
        public const float MamparaLength=1.85f,MamparaSeconds=1.65f,MamparaRecovery=3.05f,
            LastreSeconds=.92f,LastreRecovery=2.55f,LastreMultiplier=.56f;
        bool mamparaPower,lastrePower;
        Influence atrioScreen;
        float screenUntil,nextScreen;
        public Influence AtrioScreen=>Elapsed<screenUntil?atrioScreen:null;

        public void ConfigureAtrioPowers(bool mampara,bool lastre)
        {
            mamparaPower=mampara;lastrePower=lastre;
            if(!mampara)atrioScreen=null;
            if(!lastre)foreach(var actor in Enemies)actor.AtrioLastreUntil=0;
        }

        AtrioVolley PrepareAtrioVolley()=>mamparaPower||lastrePower?
            new AtrioVolley{Mampara=mamparaPower,Lastre=lastrePower}:null;

        bool AtrioMobilityTarget(Combatant actor)=>actor.Role is EnemyRole.AtrioCable or EnemyRole.AtrioTender or EnemyRole.AtrioSetter or
            EnemyRole.Cimbra or EnemyRole.SeedComb || actor.Role==EnemyRole.Standard&&!actor.Shooter;

        public bool AtrioIsWeighted(Combatant actor)=>actor.Alive&&actor.AtrioLastreUntil>Elapsed;
        float AtrioWalking(Combatant actor)=>Math.Min(AtrioIsWeighted(actor)?LastreMultiplier:1,StoryWalking(actor));

        void ApplyAtrioLastre(AtrioVolley volley,Combatant actor,long executionId)
        {
            if(!lastrePower||volley?.Lastre!=true||!actor.Alive||!AtrioMobilityTarget(actor))return;
            volley.Lastre=false;
            if(Elapsed<actor.AtrioLastreResistsUntil)return;
            actor.AtrioLastreUntil=Elapsed+LastreSeconds;
            actor.AtrioLastreResistsUntil=Elapsed+LastreRecovery;
            Emit("atrio.lastre",actor.Id,executionId);
        }

        void PlaceAtrioScreen(Projectile shot,SolidSurfaceContact? surface)
        {
            if(!mamparaPower||shot.AtrioPowerVolley?.Mampara!=true||!surface.HasValue)return;
            shot.AtrioPowerVolley.Mampara=false;
            if(AtrioScreen!=null||Elapsed<nextScreen||surface.Value.Normal.sqrMagnitude<.1f)return;
            V normal=surface.Value.Normal;
            V tangent=V.Perpendicular(normal).normalized;
            V center=shot.Position+normal*.60f;
            if(!physics.Visible(shot.Position+normal*.10f,center))return;
            atrioScreen=new Influence(center-tangent*(MamparaLength*.5f),tangent,MamparaLength,.17f);
            screenUntil=Elapsed+MamparaSeconds;
            nextScreen=Elapsed+MamparaRecovery;
            Emit("atrio.mampara","colocada",shot.Execution);
        }

        bool AtrioScreenContact(Projectile shot,V from,V to,ref float best)
        {
            var screen=AtrioScreen;
            if(screen==null||shot.Team!=Team.Enemy||shot.TargetsDefense)return false;
            var contact=screen.Entry(from,to,.055f);
            if(!contact.HasValue||contact.Value>=best-1e-6f)return false;
            best=contact.Value;
            return true;
        }

        void ConsumeAtrioScreen(Projectile shot)
        {
            atrioScreen=null;
            shot.Stop();
            Emit("atrio.mampara","intercepción",shot.Execution);
        }

        public enum AtrioDrumStage {Idle, Warning, Settled, Sweep, Lifting}
        public sealed class AtrioDrum
        {
            public AtrioDrumStage Stage {get;internal set;}
            public V Position {get;internal set;}
            public float Remaining {get;internal set;}
            internal bool HasHit;
            internal int Cycle;
            public bool Solid=>Stage is AtrioDrumStage.Settled or AtrioDrumStage.Sweep;
        }

        readonly AtrioDrum[] atrioDrums={new(),new()};
        public AtrioDrum AtrioDrumAt(int index)=>atrioDrums[index];
        public static V AtrioWeightSize=>new(1.30f,1.44f);
        public V AtrioSweepStart(int index)=>new(11.0f,atrioDrums[index].Position.y);
        public V AtrioSweepTip(int index)
        {
            V from=AtrioSweepStart(index);
            V end=new(-10.32f,from.y);
            float distance=physics.SolidEntry(from,end,.06f)??1;
            if(atrioDrums[index].Solid)
            {
                float weight=(from.x-(atrioDrums[index].Position.x+AtrioWeightSize.x*.5f))/(from.x-end.x);
                distance=N.Min(distance,N.Clamp01(weight));
            }
            return V.Lerp(from,end,distance);
        }
        int atrioNextDrum;
        float atrioDrumDelay=1.15f;
        bool atrioCounterphase;
        public bool AtrioCounterphase=>atrioCounterphase;
        public Combatant AtrioHoist {get;private set;}
        public bool AtrioWellsUpper {get;private set;}=true;
        public float AtrioWellTime {get;private set;}=4.2f;
        public static V AtrioWellSize=>new(1.05f,3.45f);
        public V AtrioWellPosition(int index)=>new(index==0?-2.2f:2.75f,index==0==AtrioWellsUpper?2.52f:-2.52f);
        IAtrioDynamicPhysics AtrioPhysics=>physics as IAtrioDynamicPhysics;

        public static bool IsAtrioEnemy(EnemyRole role)=>role is EnemyRole.AtrioCable or EnemyRole.AtrioTender or
            EnemyRole.AtrioSetter or EnemyRole.AtrioHoist;

        void ComposeAtrioEncounter(string room)
        {
            Enemies.Clear();
            switch(room)
            {
                case WorldGraph.AtrioGuides:
                    Enemies.Add(new Combatant("atrio.cantero",new V(2.55f,0),role:EnemyRole.AtrioCable){Health=44,Radius=.5f,Recovery=1.35f});
                    break;
                case WorldGraph.AtrioPit:
                    Enemies.Add(new Combatant("atrio.guardacuerda",new V(4.1f,.75f),true,role:EnemyRole.AtrioTender){Health=43,Radius=.48f,Recovery=1.22f});
                    Enemies.Add(new Combatant("atrio.asentador",new V(1.05f,-2.55f),role:EnemyRole.AtrioSetter){Health=43,Radius=.58f,Recovery=1.55f});
                    break;
                case WorldGraph.AtrioBoss:
                    AtrioHoist=new Combatant("atrio.alzador",new V(5.34f,0),role:EnemyRole.AtrioHoist){Health=134,Radius=.89f,Recovery=1.4f};
                    Enemies.Add(AtrioHoist);
                    break;
                case WorldGraph.AtrioWells:
                    Enemies.Add(new Combatant("atrio.pozos.guardacuerda",new V(4.1f,1.5f),true,role:EnemyRole.AtrioTender){Health=37,Radius=.48f,Recovery=1.20f});
                    Enemies.Add(new Combatant("atrio.pozos.cantero",new V(.68f,-1.9f),role:EnemyRole.AtrioCable){Health=36,Radius=.48f,Recovery=1.45f});
                    break;
            }
        }

        void StepAtrioMechanisms(float dt)
        {
            if(spaceId!=WorldGraph.AtrioWells||Completed)return;
            AtrioWellTime-=dt;
            if(AtrioWellTime>0)return;
            for(int i=0;i<2;i++)
            {
                var candidate=new Box(new V(AtrioWellPosition(i).x,-AtrioWellPosition(i).y),AtrioWellSize);
                if(candidate.Contains(Player.Position,Player.Radius))
                {
                    AtrioWellTime=.16f;
                    return;
                }
                foreach(var actor in Enemies)
                    if(actor.Alive&&candidate.Contains(actor.Position,actor.Radius))
                    {
                        AtrioWellTime=.16f;
                        return;
                    }
            }
            AtrioWellsUpper=!AtrioWellsUpper;
            AtrioWellTime=4.2f;
            for(int i=0;i<2;i++)AtrioPhysics?.SetAtrioObstacle(i,AtrioWellPosition(i),AtrioWellSize);
            Emit("atrio.pozos",AtrioWellsUpper?"norte":"sur");
        }

        void StepAtrioEnemy(Combatant actor,float dt)
        {
            actor.Clock+=dt;
            if(actor==AtrioHoist)
            {
                StepAtrioHoist(actor,dt);
                return;
            }
            var delta=Player.Position-actor.Position;
            bool caster=actor.Role==EnemyRole.AtrioTender;
            bool cable=actor.Role==EnemyRole.AtrioCable;
            if(actor.AttackState==1)
            {
                actor.AttackRemaining-=dt;
                if(actor.AttackRemaining>0)return;
                actor.AttackState=0; actor.Recovery=caster?1.79f:1.34f;
                if(caster)
                {
                    Spawn(actor.Position,actor.Aim,7.9f,14,12,Team.Enemy,false);
                    Spawn(actor.Position,V.Rotate(actor.Aim,13),6.5f,13,10,Team.Enemy,false);
                }
                else if(cable)
                {
                    var lane=new Influence(actor.Position,actor.Aim,5.3f,1.05f);
                    if(lane.Contains(Player.Position,Player.Radius)&&physics.Visible(actor.Position,Player.Position))DamagePlayer(14);
                }
                else if(delta.magnitude<2.20f&&physics.Visible(actor.Position,Player.Position))DamagePlayer(16);
                Emit("atrio.enemy.strike",actor.Id);
                return;
            }
            actor.Recovery-=dt;
            float range=caster?8.35f:cable?5.15f:2.05f;
            if(actor.Recovery<=0&&delta.magnitude<range&&physics.Visible(actor.Position,Player.Position))
            {
                actor.Aim=delta.sqrMagnitude>.0001f?delta.normalized:V.right;
                actor.AttackState=1;
                actor.AttackRemaining=caster?.73f:cable?.97f:.83f;
                Emit("atrio.enemy.warn",actor.Id);
                return;
            }
            if(!caster||delta.magnitude>6.4f)
                actor.Position=physics.Move(actor.Position,actor.Radius,delta.normalized*((caster?.85f:cable?1.70f:1.26f)*AtrioWalking(actor)*dt));
        }

        void StartAtrioDrum(int index)
        {
            var drum=atrioDrums[index];
            drum.Stage=AtrioDrumStage.Warning;
            float lane=index==0?2.26f:-2.26f;
            bool followsPlayer=atrioCounterphase&&((drum.Cycle+index)&1)==1;
            if(followsPlayer)lane=N.Clamp(Player.Position.y,-3.10f,3.10f);
            drum.Cycle++;
            drum.Position=new V(N.Clamp(Player.Position.x,-7.8f,7.0f),lane);
            drum.Remaining=.99f;
            drum.HasHit=false;
            Emit("atrio.weight.warn",index==0?"norte":"sur",amount:index);
        }

        void StepAtrioHoist(Combatant actor,float dt)
        {
            V target=new(5.1f+N.Sin(actor.Clock*.74f)*.72f,
                        N.Sin(actor.Clock*(atrioCounterphase?1.62f:1.05f))*(atrioCounterphase?1.90f:1.26f));
            actor.Position+= (target-actor.Position)*N.Min(1,dt*3.4f);
            if(!atrioCounterphase&&actor.Health<=67)
            {
                atrioCounterphase=true;
                atrioDrumDelay=.52f;
                Emit("atrio.hoist.phase","dos tambores");
            }

            for(int i=0;i<2;i++)StepAtrioDrum(i,dt);
            if(V.Distance(Player.Position,actor.Position)>14.0f)return;
            atrioDrumDelay-=dt;
            if(atrioDrumDelay>0)return;
            if(!atrioCounterphase&&(atrioDrums[0].Stage!=AtrioDrumStage.Idle||atrioDrums[1].Stage!=AtrioDrumStage.Idle))return;
            if(atrioDrums[atrioNextDrum].Stage!=AtrioDrumStage.Idle)return;
            StartAtrioDrum(atrioNextDrum);
            atrioNextDrum=1-atrioNextDrum;
            atrioDrumDelay=atrioCounterphase?1.44f:2.65f;
        }

        void StepAtrioDrum(int index,float dt)
        {
            var drum=atrioDrums[index];
            if(drum.Stage==AtrioDrumStage.Idle)return;
            drum.Remaining-=dt;
            if(drum.Stage==AtrioDrumStage.Sweep&&!drum.HasHit)
            {
                var from=AtrioSweepStart(index);
                var end=AtrioSweepTip(index);
                var lane=new Influence(from,-V.right,V.Distance(from,end),1.12f);
                if(lane.Contains(Player.Position,Player.Radius))
                {
                    drum.HasHit=true;
                    DamagePlayer(17);
                }
            }
            if(drum.Remaining>0)return;
            switch(drum.Stage)
            {
                case AtrioDrumStage.Warning:
                    if(V.Distance(Player.Position,drum.Position)<1.12f+Player.Radius)
                    {
                        DamagePlayer(20);
                        var offset=Player.Position.y>=drum.Position.y?1.12f:-1.12f;
                        if(N.Abs(drum.Position.y+offset)>4.7f)offset=-offset;
                        Player.Position=physics.Move(Player.Position,Player.Radius,new V(0,drum.Position.y+offset-Player.Position.y));
                    }
                    drum.Stage=AtrioDrumStage.Settled;drum.Remaining=.62f;
                    AtrioPhysics?.SetAtrioObstacle(index,drum.Position,AtrioWeightSize);
                    Emit("atrio.weight.land","contrapeso",amount:index);
                    break;
                case AtrioDrumStage.Settled:
                    drum.Stage=AtrioDrumStage.Sweep;drum.Remaining=.41f;
                    Emit("atrio.weight.sweep","rastra",amount:index);
                    break;
                case AtrioDrumStage.Sweep:
                    drum.Stage=AtrioDrumStage.Lifting;drum.Remaining=.67f;
                    AtrioPhysics?.SetAtrioObstacle(index,drum.Position,V.zero);
                    Emit("atrio.weight.lift","contrapeso",amount:index);
                    break;
                case AtrioDrumStage.Lifting:
                    drum.Stage=AtrioDrumStage.Idle;
                    break;
            }
        }

        void ClearAtrioOnVictory(Combatant actor)
        {
            if(actor!=AtrioHoist)return;
            for(int i=0;i<2;i++)
            {
                atrioDrums[i].Stage=AtrioDrumStage.Idle;
                AtrioPhysics?.SetAtrioObstacle(i,V.zero,V.zero);
            }
        }
    }
}
