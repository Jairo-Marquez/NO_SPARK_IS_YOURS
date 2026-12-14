using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerCompasTests
    {
        sealed class RoomPhysics : IWorldPhysics, IProjectileSurfacePhysics, ISecondFoundryEncounter
        {
            readonly IWorldPhysics inner;
            public RoomPhysics(IWorldPhysics inner, bool enabled=true)
            {this.inner=inner;CompasEnabled=enabled;}
            public bool CompasEnabled { get; }
            public V Move(V p, float r, V d) => inner.Move(p,r,d);
            public bool Visible(V p,V q) => inner.Visible(p,q);
            public float? SolidEntry(V p,V q,float r) => inner.SolidEntry(p,q,r);
            public bool ReceiverVisible(V p,V q,bool cart) => inner.ReceiverVisible(p,q,cart);
            public void SetCart(V p,V s) => inner.SetCart(p,s);
            public SolidSurfaceContact? ProjectileSolidEntry(V p,V q,float radius,SolidSurfaceContact? departure=null) =>
                (inner as IProjectileSurfacePhysics)?.ProjectileSolidEntry(p,q,radius,departure);
        }

        static CombatWorld Room(string room, IWorldPhysics physics, int visit=2, V? start=null, System.Action<string,string,long,float> log=null) =>
            new CombatWorld(physics,log,false,NeedleKind.Thrown,PulseForm.Original,start??new V(-1,-.38f),
                space:room,foundry:true,tramaFoundry:true,archiveRun:true,expedition:true,
                repeatPressure:visit==2&&room==WorldGraph.FoundryPressure,
                repeatOvens:visit==2&&room==WorldGraph.FoundryOvens,
                renacerCombat:visit==1,renacerExpansion:true,allowDodge:false,surfaceRicochet:true);

        static void Until(CombatWorld w, CompasPhase phase)
        {
            for (int i=0;i<650&&w.CompasPose!=phase;i++)w.Step(.01f,default);
            Assert.That(w.CompasPose,Is.EqualTo(phase));
        }

        [TestCase(WorldGraph.FoundryPressure,1,6)]
        [TestCase(WorldGraph.FoundryOvens,1,3)]
        [TestCase(WorldGraph.FoundryPressure,2,1)]
        [TestCase(WorldGraph.FoundryOvens,2,2)]
        [TestCase(WorldGraph.FoundryPressure,3,2)]
        [TestCase(WorldGraph.FoundryOvens,3,3)]
        public void CompositionIsExclusiveToTheSecondVisit(string room,int visit,int live)
        {
            var w=Room(room,new RoomPhysics(new TestPhysics()),visit);
            try
            {
                Assert.That(w.Enemies.Count(x=>x.Alive),Is.EqualTo(live));
                Assert.That(w.Compas!=null,Is.EqualTo(visit==2));
                if (visit==2 && room==WorldGraph.FoundryPressure)
                {
                    w.DamageEnemy(w.Compas,100);
                    Assert.That(w.Completed,Is.False);
                    CollectionAssert.AreEquivalent(new[]{EnemyRole.Marker,EnemyRole.Shuttle},
                        w.Enemies.Where(e=>e.Alive).Select(e=>e.Role));
                }
                if (visit==2 && room==WorldGraph.FoundryOvens)
                    Assert.That(w.Enemies.Any(e=>e.Role==EnemyRole.SlagBellows),Is.True);
            }
            finally { w.Close(); }
        }

        [TestCase(WorldGraph.FoundryPressure,EnemyRole.Porter)]
        [TestCase(WorldGraph.FoundryOvens,EnemyRole.Shuttle)]
        public void PriorEditionStillProducesItsExistingRepeatComposition(string room,EnemyRole previous)
        {
            var w=Room(room,new RoomPhysics(new TestPhysics(),false));
            try
            {
                Assert.That(w.Compas,Is.Null);
                Assert.That(w.Enemies.Any(e=>e.Role==previous),Is.True);
            }
            finally { w.Close(); }
        }

        [Test]
        public void LockedStrokeUsesRealSolidCastAndNeverHitsAfterTheWall()
        {
            var root=new GameObject("R12 synthetic physical solid");
            var wall=root.AddComponent<BoxCollider2D>();
            root.AddComponent<SolidTag>();
            wall.size=new Vector2(.20f,2f);
            root.transform.position=new Vector3(.35f,-.38f);
            Physics2D.SyncTransforms();
            var physics=new UnityPhysics(null,root.transform);
            var w=Room(WorldGraph.FoundryPressure,new RoomPhysics(physics));
            try
            {
                Until(w,CompasPhase.Plant);
                var lane=w.CompasDanger;
                float fraction=physics.SolidEntry(lane.Origin,lane.Origin+lane.Direction*CombatWorld.CompasReach,
                    lane.Width*.5f).Value;
                Assert.That(lane.Length,Is.EqualTo(fraction*CombatWorld.CompasReach).Within(.001f));
                Assert.That(lane.Contains(w.Player.Position,w.Player.Radius),Is.False);
                Until(w,CompasPhase.Sweep);
                Assert.That(w.CompasDanger,Is.SameAs(lane));
                Assert.That(w.Integrity.Value,Is.EqualTo(100));
                Until(w,CompasPhase.Recover);
                Assert.That(w.CompasDanger,Is.Null);
                Assert.That(w.Enemies.Count(x=>x.Alive),Is.EqualTo(3));
            }
            finally { w.Close(); Object.DestroyImmediate(root); }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StrokeIsLockedAndOneCanLeaveOnFoot(bool leave)
        {
            var w=Room(WorldGraph.FoundryPressure,new RoomPhysics(new TestPhysics()));
            try
            {
                Until(w,CompasPhase.Plant);
                var lane=w.CompasDanger;
                Assert.That(lane.Contains(w.Player.Position,w.Player.Radius),Is.True);
                if (leave) w.Step(.36f,new FrameInput{Move=new V(0,-1)});
                Assert.That(w.CompasDanger,Is.SameAs(lane));
                Until(w,CompasPhase.Sweep);
                Assert.That(w.Integrity.Value,Is.EqualTo(leave?100:90));
                w.Step(.15f,default);
                Assert.That(w.Integrity.Value,Is.EqualTo(leave?100:90));
                Until(w,CompasPhase.Recover);
                float before=w.Compas.Health;
                w.DamageEnemy(w.Compas,14);
                Assert.That(w.Compas.Health,Is.EqualTo(before-14));
                Until(w,CompasPhase.Travel);
                var former=w.Compas.Position;
                w.Step(.40f,default);
                Assert.That(V.Distance(former,w.Compas.Position),Is.GreaterThan(.1f));
                Assert.That(w.CompasDanger,Is.Null);
            }
            finally { w.Close(); }
        }

        [Test]
        public void InOvensSteamAndSweepDoNotCommitTogether()
        {
            var w=Room(WorldGraph.FoundryOvens,new RoomPhysics(new TestPhysics()));
            try
            {
                var steam=w.Enemies.Single(e=>e.Role==EnemyRole.SlagBellows);
                bool warned=false,steamed=false;
                for(int i=0;i<1200;i++)
                {
                    w.Player.Position=new V(-1.1f,.95f);
                    w.Step(.01f,default);
                    bool compas=w.CompasPose is CompasPhase.Plant or CompasPhase.Sweep;
                    bool bellows=steam.AttackState==1||steam.AttackState==2;
                    Assert.That(compas&&bellows,Is.False);
                    warned|=compas;
                    steamed|=bellows;
                }
                Assert.That(warned&&steamed,Is.True);
            }
            finally { w.Close(); }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void NorthBankAndSouthAlignmentUseExistingNeedleAndPhysicalSolids(bool rebound)
        {
            var root=new GameObject("R12 synthetic repeat pressure solids");
            var physics=new UnityPhysics(null,root.transform);
            var recorded=new List<(string kind,string detail)>();
            V origin=rebound?new V(1.35f,1.05f):new V(4.03f,1);
            var w=Room(WorldGraph.FoundryPressure,new RoomPhysics(physics),start:origin,
                log:(kind,detail,_,__)=>recorded.Add((kind,detail)));
            try
            {
                foreach(var box in w.Room.Solids)
                {
                    var go=new GameObject("Cobertura de Presion");
                    go.transform.SetParent(root.transform);
                    go.transform.position=new Vector2((box.xMin+box.xMax)*.5f,(box.yMin+box.yMax)*.5f);
                    go.AddComponent<SolidTag>();
                    go.AddComponent<BoxCollider2D>().size=new Vector2(box.xMax-box.xMin,box.yMax-box.yMin);
                }
                Physics2D.SyncTransforms();
                w.DamageEnemy(w.Compas,100);
                var marker=w.Enemies.Single(a=>a.Role==EnemyRole.Marker);
                var shuttle=w.Enemies.Single(a=>a.Role==EnemyRole.Shuttle);
                marker.Recovery=shuttle.Recovery=30;
                var target=marker.Position;
                w.ConfigureExpedition(twin:rebound,bounce:rebound,piercing:!rebound,cursed:false,splinterSpool:!rebound);
                if(rebound)
                {
                    Assert.That(physics.Visible(origin,target),Is.False);
                    float surface=w.Room.Solids[0].yMin-.055f;
                    target.y=2*surface-target.y;
                }
                else Assert.That(physics.Visible(origin,target),Is.True);
                V aim=(target-origin).normalized;
                if(rebound) aim=V.Rotate(aim,7); // The left needle of Gemela follows the bank.
                var input=new FrameInput {Aim=aim,Fire=true};
                for(int i=0;i<60;i++)w.Step(.02f,input);
                string facts=string.Join(", ",recorded.Select(f=>$"{f.kind} {f.detail}"));
                Assert.That(recorded.Any(f=>f.kind==(rebound?"projectile.bounce":"projectile.pierce")),Is.True,facts);
                Assert.That(marker.Health,Is.LessThan(48),facts);
                if(!rebound)Assert.That(shuttle.Health,Is.LessThan(48));
            }
            finally {w.Close();Object.DestroyImmediate(root);}
        }

        sealed class Store : ISnapshotRepository
        {
            SaveData saved;
            public Store(SaveData data) { saved=data.Copy(); }
            public SaveData Load() => saved.Copy();
            public bool Recovered => false;
            public SaveData Commit(SaveData candidate,long revision)
            {
                Assert.That(revision,Is.EqualTo(saved.Revision));
                Assert.That(candidate.Valid(),Is.True);
                saved=candidate.Copy();
                saved.Revision++;
                return Load();
            }
            public void Dispose() {}
        }

        static GameSession Open(Store store) => new GameSession(new RoomPhysics(new TestPhysics()),store,
            expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,
            surfaceRicochet:true,renacerCombat:true,randomPowerOffers:true,renacerExpansion:true,
            alternateCampanaFlank:true,brassArchiveEdition:true,deliveryEdition:true);

        static void Clear(GameSession s)
        {
            if(s.Combat.Compas!=null && s.Combat.Compas.Alive)
                s.Combat.DamageEnemy(s.Combat.Compas,1000);
            foreach(var e in s.Combat.Enemies)e.Health=0;
            s.Step(.06f,default);
            Assert.That(s.Combat.Completed,Is.True);
        }

        [Test]
        public void SecondVisitUsesExistingClearRetryReturnAndThirdVisit()
        {
            var seed=FoundryExpeditionReview.InitialSnapshot(trama:true,airRestored:true);
            seed.Temporary.Space=seed.Checkpoint=StableIds.Beyond;
            seed.ClearedSpaces=new[]{StableIds.Encounter};
            using var store=new Store(seed);
            using(var s=Open(store))
            {
                Assert.That(s.Travel(WorldGraph.FoundryEntry),Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryStore),Is.True);
                Clear(s);
                Assert.That(s.Travel(WorldGraph.FoundryPressure),Is.True);
                Assert.That(s.Combat.Compas,Is.Null);
                Clear(s);
                // The authored first Hornos roster contains three pending reserves.
                Assert.That(s.Travel(WorldGraph.FoundryOvens),Is.True);
                for(int i=0;i<4&&!s.Combat.Completed;i++)
                {
                    foreach(var e in s.Combat.Enemies)e.Health=0;
                    s.Step(.02f,default);
                }
                Assert.That(s.Combat.Completed,Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryRegulation),Is.True);
                Clear(s);
                Assert.That(s.Travel(WorldGraph.FoundryMain),Is.True);
                Assert.That(s.Combat.RedesignedCampana,Is.Not.Null);
                Assert.That(s.Combat.RedesignedCampana.Health,Is.EqualTo(3));
                Clear(s);
                Assert.That(s.Travel(StableIds.Bank),Is.True);
                Assert.That(s.Travel(StableIds.Encounter),Is.True);
                Assert.That(s.Travel(StableIds.Beyond),Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryEntry),Is.True);
                Assert.That(s.State.ExpeditionCount,Is.EqualTo(2));
                Assert.That(s.Travel(WorldGraph.FoundryStore),Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryPressure),Is.True);
                Assert.That(s.Combat.Compas,Is.Not.Null);
                for(int i=0;i<4&&!s.Defeated;i++)
                {
                    s.Combat.DamagePlayer(25);
                    s.Step(.68f,default);
                }
                Assert.That(s.Defeated,Is.True);
                Assert.That(s.Retry(),Is.True);
                Assert.That(s.Combat.Enemies.Count(e=>e.Alive),Is.EqualTo(1));
                Assert.That(s.State.ExpeditionCount,Is.EqualTo(2));
                Clear(s);
                Assert.That(s.Travel(WorldGraph.FoundryOvens),Is.True);
                Assert.That(s.Combat.Compas,Is.Not.Null);
                Assert.That(s.State.SecondOvensCleared,Is.False);
                Assert.That(s.Travel(WorldGraph.FoundryRegulation),Is.False);
                Clear(s);
                Assert.That(s.State.SecondOvensCleared,Is.True);
                Assert.That(s.State.Schema,Is.EqualTo(2));
            }
            using(var s=Open(store))
            {
                long reopened=s.State.Revision;
                s.Step(.05f,default);
                Assert.That(s.State.Revision,Is.EqualTo(reopened));
                Assert.That(s.Combat.Completed,Is.True);
                Assert.That(s.Combat.Enemies.Any(e=>e.Alive),Is.False);
                Assert.That(s.Travel(WorldGraph.FoundryRegulation),Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryEntry),Is.True);
                Assert.That(s.Travel(StableIds.Beyond),Is.True);
                Assert.That(s.Travel(StableIds.Encounter),Is.True);
                Assert.That(s.Travel(StableIds.Bank),Is.True);
                Assert.That(s.Travel(StableIds.Encounter),Is.True);
                Assert.That(s.Travel(StableIds.Beyond),Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryEntry),Is.True);
                Assert.That(s.State.ExpeditionCount,Is.EqualTo(3));
                Assert.That(s.Travel(WorldGraph.FoundryStore),Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryPressure),Is.True);
                Assert.That(s.Combat.Compas,Is.Null);
                Assert.That(s.Combat.Completed,Is.True);
                Assert.That(s.Travel(WorldGraph.FoundryOvens),Is.True);
                Assert.That(s.Combat.Compas,Is.Null);
                Assert.That(s.Combat.Completed,Is.True);
            }
        }

        [Test]
        public void ArtAndSoundAreImportedAtTheirAuthoredDimensions()
        {
            const string r="NoSpark/Renacimiento/RenacerR12/";
            var atlas=Resources.Load<Texture2D>(r+"compas");
            Assert.That(atlas,Is.Not.Null);
            Assert.That((atlas.width,atlas.height),Is.EqualTo((1440,480)));
            foreach(var key in new[]{"traslado","aviso","barrido","recuperacion"})
            {
                var clip=Resources.Load<AudioClip>(r+"r12_"+key);
                Assert.That(clip,Is.Not.Null,key);
                Assert.That(clip.length,Is.GreaterThan(.35f),key);
            }
        }
    }
}
