using System;
using System.Collections.Generic;
namespace NoSpark.Renacimiento
{
    public sealed partial class GameSession
    {
        void PrepareRelicClear(SaveData next,bool defense)
        {
            if(Combat.LiveRelics==null||!Combat.RelicFight||Defeated||
                (Combat.DefenseActive&&!defense)||Combat.CursedEmber&&next.Temporary.Integrity<=0)return;
            var data=next.Temporary.Relics=Combat.LiveRelics.Copy();
            var room=data.Visit(State.Temporary.Space);
            if(room.Cleared)return;
            room.Cleared=true;
            if(data.Has(55))data.Stars=Math.Min(6,data.Stars+1);
            if(data.Has(35)&&!Combat.CursedEmber&&next.Temporary.Integrity>0)
            {
                int n=Math.Min(2,Math.Min(8-room.Healing,8-data.Water));
                next.Temporary.Integrity=Math.Min(100,next.Temporary.Integrity+n);
                data.Water+=n;room.Healing+=n;
            }
        }
        void ApplyRelicClear()
        {
            if(Combat.LiveRelics==null)return;
            Combat.LoadRelics(State.Temporary);
            Combat.RestoreRelicHealth(State.Temporary.Integrity);
        }
    }

    public sealed partial class CombatWorld
    {
        internal StoryRelics LiveRelics {get;private set;}
        internal bool RelicFight {get;private set;}
        StoryRoom relicRoom;
        bool walking;
        float stationary;
        readonly Dictionary<Combatant,float> originalHealth=new();
        sealed class Residue
        {
            internal int poison,fire;
            internal float poisonUntil,fireUntil,nextPoison,nextFire,ice,jade;
        }
        readonly Dictionary<Combatant,Residue> residues=new();
        bool HasRelic(int id)=>LiveRelics!=null&&LiveRelics.Has(id);
        internal void LoadRelics(TemporaryData run)
        {
            LiveRelics=run.Relics?.Copy();
            relicRoom=LiveRelics?.Visit(run.Space);
            if(LiveRelics!=null)foreach(var e in Enemies)
                if(e.Alive&&!originalHealth.ContainsKey(e))originalHealth.Add(e,e.Health);
        }
        internal void RestoreRelicHealth(float value)
        {
            if(!Defeated&&!CursedEmber&&value>Integrity.Value)
            {
                Integrity.StoryHeal(value-Integrity.Value);
                Player.Health=Integrity.Value;
            }
        }
        static bool Guardian(Combatant e)=>e.Role is EnemyRole.FurnaceBell or EnemyRole.WaterPump or
            EnemyRole.BrassIndex or EnemyRole.Compas or EnemyRole.Custodio or EnemyRole.Sembradora or
            EnemyRole.Desanudadora or EnemyRole.Bivalva or EnemyRole.Caballete or EnemyRole.BlindHinge or
            EnemyRole.AtrioHoist or EnemyRole.LoadDistributor or EnemyRole.Quietud;
        static bool Common(Combatant e)=>e.Alive&&!Guardian(e)&&e.Role!=EnemyRole.Picket;
        void RecoverRelic(int amount)
        {
            if(Defeated||CursedEmber||Integrity.Value>=100)return;
            int n=Math.Min(amount,8-relicRoom.Healing);
            relicRoom.Healing+=n;
            RestoreRelicHealth(Integrity.Value+n);
        }
        Combatant Neighbor(V at,float radius,Combatant skip=null,bool commonOnly=false)
        {
            Combatant best=null;
            foreach(var e in Enemies)
            {
                if(!e.Alive||e==skip||commonOnly&&!Common(e))continue;
                float d=V.Distance(at,e.Position);
                if(d>radius||!physics.Visible(at,e.Position))continue;
                best=e;radius=d;
            }
            return best;
        }
        void Secondary(Combatant e,float amount)
        {
            if(e!=null&&Common(e))DamageEnemy(e,amount,++execution);
        }
        void Area(V at,float radius)
        {
            foreach(var e in Enemies)
                if(Common(e)&&V.Distance(at,e.Position)<=radius&&physics.Visible(at,e.Position))Secondary(e,4);
        }
        void RelicHurt(float before)
        {
            if(relicRoom==null)return;
            relicRoom.Damaged=true;
            if(Defeated)return;
            if(HasRelic(91))Integrity.StoryGrace();
            if(HasRelic(92)&&before>=40&&Integrity.Value<40&&!relicRoom.Fountain)
            {relicRoom.Fountain=true;RecoverRelic(6);}
            if(HasRelic(23)&&relicRoom.Thorns<=0){relicRoom.Thorns=4;Area(Player.Position,2);}
        }
        float RelicDamage(Combatant e,float amount,V origin)
        {
            if(relicRoom==null)return amount;
            int flat=(HasRelic(0)?1:0)+(HasRelic(3)?1:0)+(HasRelic(4)?1:0)+LiveRelics.Stars/3;
            int bonus=0;
            if(HasRelic(21)&&Integrity.Value>=80)bonus+=8;
            if(HasRelic(22)&&Integrity.Value<=50)bonus+=12;
            if(HasRelic(30)&&Guardian(e))bonus+=8;
            float distance=V.Distance(e.Position,origin);
            if(HasRelic(32)&&distance>5)bonus+=10;
            if(HasRelic(33)&&originalHealth.TryGetValue(e,out var full)&&e.Health==full)bonus+=12;
            if(HasRelic(47)&&walking)bonus+=6;
            if(HasRelic(50)&&distance<3)bonus+=9;
            if(HasRelic(51)&&!Enemies.Exists(other=>other!=e&&other.Alive))bonus+=8;
            if(HasRelic(57)&&stationary>=.5f)bonus+=8;
            if(HasRelic(95)&&!relicRoom.Damaged)bonus+=8;
            return (float)Math.Round(amount*(1+Math.Min(25,bonus)/100f),MidpointRounding.AwayFromZero)+Math.Min(3,flat);
        }
        void RelicHit(Combatant e)
        {
            if(relicRoom==null)return;
            if(!e.Alive&&e.Role!=EnemyRole.Picket)
            {
                relicRoom.Kills++;
                if(HasRelic(15)&&relicRoom.Thread<3){relicRoom.Thread++;RecoverRelic(1);}
                if(HasRelic(90)&&relicRoom.Kills>=3&&!relicRoom.Pincushion){relicRoom.Pincushion=true;RecoverRelic(3);}
                if(HasRelic(26)&&!Guardian(e))Area(e.Position,1.5f);
            }
            if(HasRelic(10)&&relicRoom.Boiler<=0)Jump(e,1.4f,3,ref relicRoom.Boiler,1);
            if(HasRelic(11)&&relicRoom.Coil<=0)Jump(e,3,4,ref relicRoom.Coil,2);
            if(!Common(e)||!HasRelic(13)&&!HasRelic(70)&&!HasRelic(24)&&!HasRelic(65)&&!HasRelic(60))return;
            if(!residues.TryGetValue(e,out var d))residues[e]=d=new Residue();
            if(HasRelic(13)||HasRelic(70))
            {
                if(d.poisonUntil<=Elapsed)d.nextPoison=Elapsed+1;
                d.poison=HasRelic(13)?2:1;d.poisonUntil=Elapsed+3;
            }
            if(HasRelic(60))
            {
                if(d.fireUntil<=Elapsed)d.nextFire=Elapsed+1;
                d.fire=2;d.fireUntil=Elapsed+2;
            }
            if(HasRelic(24))d.jade=Elapsed+1;
            if(HasRelic(65))d.ice=Elapsed+1.5f;
        }
        void Jump(Combatant e,float radius,int amount,ref float cooldown,float seconds)
        {
            var other=Neighbor(e.Position,radius,e,true);
            if(other==null)return;
            cooldown=seconds;Secondary(other,amount);
        }
        float StoryWalking(Combatant e)=>residues.TryGetValue(e,out var d)?
            d.jade>Elapsed?.9f:d.ice>Elapsed?.92f:1:1;
        void RelicStep(float dt)
        {
            if(relicRoom==null||Defeated||!Enemies.Exists(e=>e.Alive))return;
            RelicFight=true;
            var room=relicRoom;
            room.Thorns=Math.Max(0,room.Thorns-dt);
            room.Boiler=Math.Max(0,room.Boiler-dt);
            room.Coil=Math.Max(0,room.Coil-dt);
            if(HasRelic(86)&&room.Honey<3&&(room.Active+=dt)>=6)
            {room.Active-=6;room.Honey++;RecoverRelic(1);}
            if(HasRelic(62)&&(room.Lantern+=dt)>=4)
            {room.Lantern-=4;Secondary(Neighbor(Player.Position,2,null,true),3);}
            foreach(var e in Enemies)
            {
                if(!e.Alive)continue;
                if(!originalHealth.ContainsKey(e))originalHealth.Add(e,e.Health);
                if(!residues.TryGetValue(e,out var d))continue;
                if(d.poison>0&&Elapsed>=d.nextPoison&&d.nextPoison<=d.poisonUntil+.001f)
                {d.nextPoison++;Secondary(e,d.poison);}
                if(d.fire>0&&Elapsed>=d.nextFire&&d.nextFire<=d.fireUntil+.001f)
                {d.nextFire++;Secondary(e,d.fire);}
            }
        }
        void RelicShot(float damage,float range)
        {
            if(relicRoom==null||!Enemies.Exists(e=>e.Alive))return;
            int n=LiveRelics.Shots=(LiveRelics.Shots+1)%12;
            if(n%3==0&&HasRelic(41))Shard(180,.25f);
            else if(n%4==0&&HasRelic(42)){Shard(90,.2f);Shard(-90,.2f);}
            else if(n%3==0&&HasRelic(44))Secondary(Neighbor(Player.Position,4,null,true),4);
            else if(n%4==0&&HasRelic(75))Secondary(Neighbor(Player.Position,4,null,true),5);
            void Shard(float angle,float factor)
            {
                var p=AddProjectile(Player.Position,V.Rotate(lockedAim,angle),ThrownNeedleSpeed,range,
                    (float)Math.Round(damage*factor,MidpointRounding.AwayFromZero),Team.Player,false);
                p.RelicShard=true;
            }
        }
    }
}
