using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class AtrioR25Tests:ReviewTestScope
    {
        static SaveData Prior(bool patrol)
        {
            var data=PathsR23Tests.Prior();
            foreach(var room in new[]{WorldGraph.PathsJunction,WorldGraph.PathsOrchard,WorldGraph.PathsGlass,WorldGraph.VigiliaAsh,
                WorldGraph.VigiliaAtrium,WorldGraph.VigiliaBench,WorldGraph.VigiliaPlatform,WorldGraph.VigiliaMarkers,
                WorldGraph.VigiliaRest,WorldGraph.VigiliaBoss,WorldGraph.VigiliaExit,WorldGraph.Delivery})
            {
                data.DiscoveredSpaces=WorldGraph.Add(data.DiscoveredSpaces,room);
                if(WorldGraph.Find(room).Encounter)data.ClearedSpaces=WorldGraph.Add(data.ClearedSpaces,room);
            }
            foreach(var id in new[]{WorldGraph.PathsCartography,WorldGraph.VigiliaLedger,WorldGraph.VigiliaSiraMark})
                data.Restorations=WorldGraph.Add(data.Restorations,id);
            data.Checkpoint=data.Temporary.Space=patrol?WorldGraph.Delivery:WorldGraph.VigiliaExit;
            data.Temporary.EncounterCleared=false;
            Assert.That(data.Valid());
            return data;
        }

        sealed class Stage:IWorldPhysics,IProjectileSurfacePhysics,IAtrioDynamicPhysics,IAdvancedEcho,IAdvancedRicochet
        {
            public float WallX=3.2f;
            public readonly Box?[] obstacles=new Box?[2];
            public readonly object Face=new();
            public bool DoubleEchoEnabled=>true;
            public bool RicochetSweepEnabled=>true;
            public V Move(V from,float radius,V delta)=>from+delta;
            public bool Visible(V from,V to)=>!SolidEntry(from,to,.01f).HasValue;
            public bool ReceiverVisible(V from,V to,bool _) => Visible(from,to);
            public float? SolidEntry(V from,V to,float radius)=>ProjectileSolidEntry(from,to,radius)?.Fraction;
            public SolidSurfaceContact? ProjectileSolidEntry(V from,V to,float radius,SolidSurfaceContact? departure=null)
            {
                float d=to.x-from.x;
                if(Math.Abs(d)<1e-7f||departure.HasValue)return null;
                if(d>0)
                {
                    float t=(WallX-radius-from.x)/d;
                    if(t>=0&&t<=1)return new SolidSurfaceContact(t,-V.right,V.zero,Face);
                }
                return null;
            }
            public void SetCart(V p,V size){}
            public void SetAtrioObstacle(int index,V p,V size)=>obstacles[index]=size.sqrMagnitude>.001f?new Box(p,size):null;
        }

        static GameSession Open(FixtureRepository r,bool atrio=true)=>new(new Stage{WallX=80},r,
            expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,expandedRescueEdition:true,
            deliveryEdition:true,dungeonAccessEdition:true,randomPowerOffers:true,windEdition:true,cisternEdition:true,
            pathsEdition:true,vigiliaEdition:true,atrioEdition:atrio);
        static void Touch(GameSession s,V p){s.Combat.Player.Position=p;Assert.That(s.Interact(),Is.True,s.Error);}
        static void Move(GameSession s,string id)
        {
            var edge=s.Connections.Single(e=>e.From==s.State.Checkpoint&&e.To==id);
            Assert.That(s.RouteOpen(edge),Is.True,edge.Id);
            Touch(s,edge.Door);
            if(id==WorldGraph.AtrioGuides&&s.State.Checkpoint==WorldGraph.AtrioTower)
            {
                Assert.That(s.PendingDungeonName,Is.EqualTo(WorldGraph.AtrioDungeonName));
                var prior=s.State.Revision;
                s.ResolveArchivePrompt(false);
                Assert.That(s.State.Revision,Is.EqualTo(prior));
                Touch(s,edge.Door);
                s.ResolveArchivePrompt(true);
            }
            Assert.That(s.State.Checkpoint,Is.EqualTo(id),s.Error);
        }
        static void Resolve(GameSession s)
        {
            foreach(var actor in s.Combat.Enemies)s.Combat.DamageEnemy(actor,300);
            s.Step(.02f,default);
            Assert.That(s.State.ClearedSpaces,Does.Contain(s.State.Checkpoint));
        }
        static void ReachTower(GameSession s,bool patrol)
        {
            Move(s,patrol?WorldGraph.AtrioBridge:WorldGraph.AtrioWalk);
            Move(s,WorldGraph.AtrioSquare);
            Move(s,WorldGraph.AtrioTable);
            Touch(s,GameSession.AtrioLedger);
            Move(s,WorldGraph.AtrioSquare);
            Move(s,WorldGraph.AtrioTower);
        }

        [Test] public void ExtendsTheCumulativeCampaign()
        {
            Assert.That(WorldGraph.ValidateAtrioCampaign());
            Assert.That(WorldGraph.AtrioCampaignSpaces.Length,Is.EqualTo(80));
            Assert.That(WorldGraph.AtrioCampaignConnections.Length,Is.EqualTo(210));
            Assert.That(WorldGraph.AtrioCampaignSpaces.Take(68),Is.EqualTo(WorldGraph.VigiliaCampaignSpaces));
        }

        [TestCase(true)][TestCase(false)]
        public void EachEntryRestoresTheUpperWalkAndTheOptionalBranchStaysIndependent(bool patrol)
        {
            using var r=new FixtureRepository(Path.Combine(FixtureRepository.AllowedRoot,"entry"));
            r.Commit(Prior(patrol),0);
            using var s=Open(r);
            ReachTower(s,patrol);
            Move(s,WorldGraph.AtrioGuides);Resolve(s);
            Move(s,WorldGraph.AtrioPit);Resolve(s);
            Move(s,WorldGraph.AtrioBoss);Resolve(s);
            Assert.That(s.RouteOpen(s.Connections.Single(e=>e.From==WorldGraph.AtrioBoss&&e.To==WorldGraph.AtrioUpper)),Is.False);
            Touch(s,GameSession.AtrioBossRecord);
            long revision=s.State.Revision;
            Touch(s,GameSession.AtrioBossRecord);
            Assert.That(s.State.Revision,Is.EqualTo(revision));
            Move(s,WorldGraph.AtrioUpper);Move(s,WorldGraph.AtrioSquare);
            Assert.That(s.State.AtrioReunited&&s.State.Schema==2);
            Assert.That(s.State.AtrioMatrixRecovered,Is.False);
            if(patrol)return;
            Move(s,WorldGraph.AtrioPorch);
            Move(s,WorldGraph.AtrioWells);Resolve(s);
            Move(s,WorldGraph.AtrioSeals);
            Touch(s,GameSession.AtrioMatrixDesk);
            Move(s,WorldGraph.PathsOrchard);
            Touch(s,GameSession.PathsMara);
            Assert.That(r.Load().AtrioMaraInformed);
        }

        [Test]
        public void OfferRetryRetainsConsumptionWithoutRearmingThePower()
        {
            var profile=Path.Combine(FixtureRepository.AllowedRoot,"power");
            using(var initial=new FixtureRepository(profile))
            {
                initial.Commit(Prior(true),0);
                using var s=Open(initial);
                ReachTower(s,true);
                Touch(s,GameSession.AtrioFirstOffer);
                var pick=s.CurrentPowerOffer.Options.First(x=>x>=ExpeditionPower.Mampara);
                Assert.That(s.AcceptPowerOffer(pick));
                Assert.That(s.State.Temporary.Mampara||s.State.Temporary.Lastre);
                s.Combat.Integrity.Restore(0);
                Assert.That(s.Retry());
                Assert.That(s.State.Temporary.Mampara||s.State.Temporary.Lastre,Is.False);
                Assert.That(s.State.Temporary.PowerOffers.Single(x=>x.Site==ExpeditionOfferSite.AtrioTower).Selected,Is.EqualTo(pick));
            }
            using(var reopened=new FixtureRepository(profile))
            using(var fresh=Open(reopened))
                Assert.That(fresh.State.Checkpoint,Is.EqualTo(WorldGraph.AtrioTower));

            using var previousEdition=new FixtureRepository(profile);
            Assert.Throws<InvalidOperationException>(()=>Open(previousEdition,false));
        }

        public static IEnumerable<TestCaseData> Pairs()
        {
            for(int a=1;a<=8;a++)for(int b=a+1;b<=8;b++)
                yield return new TestCaseData((ExpeditionPower)a,(ExpeditionPower)b)
                    .SetName("Pair_"+(ExpeditionPower)a+"_"+(ExpeditionPower)b);
        }
        static void Loadout(CombatWorld c,ExpeditionPower a,ExpeditionPower b)
        {
            bool Equipped(ExpeditionPower p)=>p==a||p==b;
            c.ConfigureExpedition(Equipped(ExpeditionPower.Twin),Equipped(ExpeditionPower.Bounce),Equipped(ExpeditionPower.Piercing),
                Equipped(ExpeditionPower.Ember),Equipped(ExpeditionPower.Spool),Equipped(ExpeditionPower.Echo),Equipped(ExpeditionPower.Bounce));
            c.ConfigureAtrioPowers(Equipped(ExpeditionPower.Mampara),Equipped(ExpeditionPower.Lastre));
        }
        static void Fire(CombatWorld c,Func<bool> arrived)
        {
            for(int i=0;i<94&&!arrived();i++)c.Step(.01f,new FrameInput{Aim=V.right,Fire=i==0});
        }

        [TestCaseSource(nameof(Pairs))]
        public void PairKeepsDirectDamageAndRespectsSpatialEffectCaps(ExpeditionPower a,ExpeditionPower b)
        {
            bool mampara=a==ExpeditionPower.Mampara||b==ExpeditionPower.Mampara;
            bool lastre=a==ExpeditionPower.Lastre||b==ExpeditionPower.Lastre;
            foreach(bool mirroredOrder in new[]{false,true})
            {
                var events=new List<string>();
                var physics=new Stage();
                var world=new CombatWorld(physics,(kind,detail,_,amount)=>events.Add(kind+"|"+detail),
                    false,NeedleKind.Thrown,PulseForm.Original,V.zero,archiveRun:true,expedition:true,surfaceRicochet:true);
                world.Enemies.Clear();
                world.Enemies.Add(new Combatant("observer",new V(11,-7),true){Health=180,Recovery=100});
                Loadout(world,mirroredOrder?b:a,mirroredOrder?a:b);
                Fire(world,()=>world.AtrioScreen!=null);
                Assert.That(world.AtrioScreen!=null,Is.EqualTo(mampara));
                if(mampara)
                {
                    var shot=world.Spawn(new V(2.98f,0),-V.right,8,8,12,Team.Enemy,false);
                    world.TickProjectile(shot,.16f);
                    Assert.That(shot.Active||world.AtrioScreen!=null,Is.False);
                    Assert.That(events.Count(x=>x=="atrio.mampara|intercepción"),Is.EqualTo(1));
                }

                var run=new CombatWorld(new Stage{WallX=80},null,false,NeedleKind.Thrown,PulseForm.Original,V.zero,
                    archiveRun:true,expedition:true,surfaceRicochet:true,space:"none");
                run.Enemies.Clear();
                var target=new Combatant("movil",new V(2.2f,0),role:EnemyRole.AtrioSetter){Health=330,Radius=.75f,Recovery=100};
                run.Enemies.Add(target);
                Loadout(run,mirroredOrder?b:a,mirroredOrder?a:b);
                Fire(run,()=>target.Health<330);
                Assert.That(target.Health,Is.LessThan(330));
                Assert.That(run.AtrioIsWeighted(target),Is.EqualTo(lastre));
            }
        }

        [Test]
        public void HoistStaggersItsDrumsAndTheSettledWeightStopsTheSweep()
        {
            var stage=new Stage{WallX=80};
            var world=new CombatWorld(stage,null,false,NeedleKind.Thrown,PulseForm.Original,V.zero,
                space:WorldGraph.AtrioBoss,archiveRun:true,expedition:true,atrioEdition:true);
            world.Player.Position=new V(-4,0);
            var boss=world.AtrioHoist;
            for(int i=0;i<355&&!world.AtrioDrumAt(0).Solid;i++)world.Step(.02f,default);
            Assert.That(world.AtrioDrumAt(0).Solid&&stage.obstacles[0].HasValue);
            Assert.That(world.AtrioSweepTip(0).x,Is.GreaterThan(world.AtrioDrumAt(0).Position.x));
            world.DamageEnemy(boss,70);
            world.Step(.02f,default);
            Assert.That(world.AtrioCounterphase);
            world.Player.Position=new V(1.8f,0);
            for(int i=0;i<7&&!world.Completed;i++)
            {
                var target=boss.Position;
                world.Step(.02f,new FrameInput{Aim=target-world.Player.Position,Fire=true});
                for(int j=0;j<95&&!world.Completed;j++)world.Step(.01f,default);
            }
            Assert.That(world.Completed);
            Assert.That(stage.obstacles.All(x=>!x.HasValue));
        }
    }
}
