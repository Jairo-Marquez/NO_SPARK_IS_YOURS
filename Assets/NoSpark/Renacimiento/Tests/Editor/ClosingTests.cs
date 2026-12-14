using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;

namespace NoSpark.Renacimiento.Tests
{
    // Synthetic controls only. Positions are set explicitly unless testing movement.
    public sealed class ClosingTests : ReviewTestScope
    {
        const string Plaza=WorldGraph.AtrioSquare;
        const string Closed="trama.dos_torres.cierre";
        const float Dt=.02f;
        static string Folder => Path.Combine(FixtureRepository.AllowedRoot,"torres");

        static void Add(SaveData d,string id) => d.Restorations=WorldGraph.Add(d.Restorations,id);
        static void Drop(SaveData d,string id) => d.Restorations=d.Restorations.Where(f=>f!=id).ToArray();
        static void SetRoom(SaveData d,string id)
        {
            d.Temporary.Space=d.Checkpoint=id;
            d.Temporary.EncounterCleared=WorldGraph.Has(d.ClearedSpaces,id);
            d.DiscoveredSpaces=WorldGraph.Add(d.DiscoveredSpaces,id);
        }

        static SaveData Seed(string room=Plaza,int mask=7,bool gallery=true,bool reunited=true)
        {
            var d=RefugeR26Tests.Prior(Plaza,reunited,false);
            SetRoom(d,room);
            d.Temporary.Integrity=100;
            if (gallery)
            {
                Add(d,"trama.rescate.inicio.galeria");
                d.DiscoveredSpaces=d.DiscoveredSpaces.Where(r=>r!=WorldGraph.ArrivalPassage).ToArray();
            }
            if ((mask&1)!=0) Add(d,WorldGraph.ExpeditionLoom);
            if ((mask&2)!=0) Add(d,WorldGraph.ArchiveRepair);
            if ((mask&4)==0) { Drop(d,WorldGraph.ReturnInstalled); Add(d,WorldGraph.ReturnKept); }
            Assert.That(d.Valid(),Is.True,"seed "+room);
            return d;
        }

        static GameSession Open(SaveData data=null,TestPhysics physics=null,string folder=null) =>
            OpenRepo(new FixtureRepository(folder??Folder),data,physics);

        static GameSession OpenRepo(FixtureRepository repo,SaveData d=null,TestPhysics physics=null)
        {
            try
            {
                if (d!=null) repo.Commit(d,0);
                return new GameSession(physics??new TestPhysics(),repo,
                    expedition:true,tramaFoundry:true,downstream:true,archiveRun:true,expandedRescueEdition:true,
                    surfaceRicochet:true,deliveryEdition:true,dungeonAccessEdition:true,randomPowerOffers:true,
                    windEdition:true,cisternEdition:true,pathsEdition:true,vigiliaEdition:true,atrioEdition:true,
                    refugeEdition:true,foundryIncursionR28:true,tramaOrientationEdition:true,
                    renacerCombat:true,renacerExpansion:true,repertory:true,dockBoss:true,viveroEdition:true,
                    alternateCampanaFlank:true,brassArchiveEdition:true);
            }
            catch { repo.Dispose(); throw; }
        }
        static void Touch(GameSession s,V at)
        {
            s.Combat.Player.Position=at;
            Assert.That(s.Interact(),Is.True,s.State.Checkpoint+" "+s.Error);
        }
        static void Tick(GameSession s,int n=120)
        {
            for (int i=0;i<n;i++) s.Step(Dt,default);
        }
        static void Wait(GameSession s,Func<bool> stop,int steps=850)
        {
            for (int i=0;i<steps && !stop();i++) s.Step(Dt,default);
            Assert.That(stop(),Is.True,s.Ending+" / "+s.Combat.TowerMoment+" / "+s.Error);
        }
        static void Start(GameSession s)
        {
            Assert.That(s.TowerSignal);
            Touch(s,GameSession.TowerCall);
            Assert.That(s.Ending,Is.EqualTo(StoryEnding.Ask));
            Assert.That(s.AnswerTowers(true),Is.True,s.Error);
            Assert.That(s.Ending,Is.EqualTo(StoryEnding.Fight));
        }
        static void Opening(GameSession s)
        {
            s.Combat.Player.Position=new V(0,-4);
            for (int i=0;i<750 && s.Combat.TowerMoment!=TowerBeat.Open;i++)
            {
                if (s.Combat.TowerMoment==TowerBeat.Shadow)
                    s.Combat.Player.Position=s.Combat.ClawPoint+V.right*3.1f;
                s.Step(Dt,default);
            }
            Assert.That(s.Combat.TowerMoment,Is.EqualTo(TowerBeat.Open));
        }
        static void Link(GameSession s)
        {
            Opening(s);
            int before=s.Combat.TowerLinks;
            s.Combat.Player.Position=s.Combat.TowerTarget-new V(1.32f,0);
            s.Step(Dt,new FrameInput{Aim=V.right,Fire=true});
            Wait(s,()=>s.Combat.TowerLinks>before || s.Ending!=StoryEnding.Fight,35);
        }
        static void Finish(GameSession s)
        {
            Start(s);
            Link(s);Link(s);Link(s);
            Assert.That(s.Ending,Is.EqualTo(StoryEnding.Film),s.Error);
        }

        [TestCase(true)][TestCase(false)]
        public void AllOldCombinationsLoadWithoutRewriteAndOnlyReadyWorksCallBrais(bool gallery)
        {
            for(int mask=0;mask<8;mask++)
            {
                string folder=Folder+mask;
                string path;
                using(var repo=new FixtureRepository(folder)){repo.Commit(Seed(Plaza,mask,gallery),0);path=repo.PathName;}
                var bytes=File.ReadAllBytes(path);
                using(var s=Open(folder:folder))
                {
                    Assert.That(s.Spaces.Length,Is.EqualTo(gallery?87:88));
                    Assert.That(s.Connections.Length,Is.EqualTo(gallery?232:234));
                    Assert.That(s.TowerSignal,Is.EqualTo(mask==7));
                    if(mask!=7) Assert.NotNull(s.WorksExit,"La pieza pendiente tiene ruta");
                    Assert.IsTrue(s.Calm);
                    Assert.AreEqual(6,s.Connections.Count(e=>e.From==Plaza&&s.DoorInteractionBlock(e)==DoorAccessBlock.None));
                    Tick(s);
                    Assert.AreEqual(1,s.State.Revision);
                    Assert.AreEqual(bytes,File.ReadAllBytes(path));
                }
            }
        }

        [TestCase(true)][TestCase(false)]
        public void FirstVisitNeverTrapsThePlayerAndAgreementIsRequired(bool gallery)
        {
            using var s=Open(Seed(Plaza,7,gallery,false));
            Assert.IsFalse(s.TowerSignal);
            Assert.IsFalse(s.AnswerTowers(true));
            Assert.IsTrue(s.Travel(WorldGraph.AtrioTower));
            Assert.IsTrue(s.Travel(Plaza));
            Assert.IsTrue(s.Travel(WorldGraph.AtrioTable));
            Assert.IsTrue(s.Travel(Plaza));
            Assert.IsFalse(s.Travel(WorldGraph.AtrioUpper));
        }

        [TestCase(0)][TestCase(1)][TestCase(2)][TestCase(3)][TestCase(4)][TestCase(5)]
        public void AnyRecoveryOrderIsLocalCancelableAndIdempotent(int choice)
        {
            int[] order=new[]{123,132,213,231,312,321};
            using var s=Open(Seed(Plaza,0));
            int done=0;
            foreach (char part in order[choice].ToString())
            {
                string target=part=='1'?WorldGraph.FoundryRegulation:part=='2'?WorldGraph.EchoWorkshop:WorldGraph.ReturnWorkshop;
                var queue=new System.Collections.Generic.Queue<string>();
                var paths=new System.Collections.Generic.Dictionary<string,Connection> { [s.State.Checkpoint]=null };
                queue.Enqueue(s.State.Checkpoint);
                while (queue.Count>0)
                {
                    string from=queue.Dequeue();
                    foreach(var e in s.Connections.Where(e=>e.From==from&&s.RouteOpen(e)))
                    {
                        if(paths.ContainsKey(e.To))continue;
                        paths[e.To]=e;
                        queue.Enqueue(e.To);
                    }
                }
                Assert.That(paths.ContainsKey(target),Is.True,target);
                var route=new System.Collections.Generic.Stack<Connection>();
                for(var link=paths[target];link!=null;link=paths[link.From]) route.Push(link);
                foreach(var e in route)
                {
                    if(e.To==WorldGraph.FoundryMain)
                        Assert.That(s.State.ClearedSpaces,Does.Contain(e.To),"Solo se cruza Campana despejada");
                    if (!s.Travel(e.To))
                    {
                        Touch(s,e.Door);
                        if (s.PendingArchivePrompt!=ArchivePrompt.None) s.ResolveArchivePrompt(true);
                    }
                    Assert.AreEqual(e.To,s.State.Checkpoint,e.Id+" / "+s.Error);
                    if(e.To==WorldGraph.FoundryMain)
                    {
                        var at=s.State.Revision;
                        Tick(s);
                        Assert.IsTrue(s.Combat.Completed);
                        Assert.IsFalse(s.Combat.Enemies.Any(a=>a.Alive),"No debe pedir Campana otra vez");
                        Assert.AreEqual(at,s.State.Revision);
                    }
                }
                if (part=='2') Touch(s,GameSession.ArchiveSpoolPosition);
                V point=part=='1'?GameSession.LoomPosition:part=='2'?GameSession.ArchiveReaderPosition:GameSession.ReturnBench;
                long rev=s.State.Revision;
                Touch(s,point);
                if(part=='1')s.ResolveLoomChoice(false);else s.ResolveArchivePrompt(false);
                Assert.AreEqual(rev,s.State.Revision);
                Assert.AreEqual(done,s.State.InstalledWorks);
                Touch(s,point);
                if(part=='1')s.ResolveLoomChoice(true);else s.ResolveArchivePrompt(true);
                if(part=='1')s.ResolveLoomChoice(true);else s.ResolveArchivePrompt(true);
                Assert.AreEqual(rev+1,s.State.Revision,s.Error);
                Assert.AreEqual(++done,s.State.InstalledWorks);
                Assert.IsTrue(s.State.Valid());
            }
            Assert.IsTrue(s.TowersReady);
            Assert.IsFalse(s.ReturnPieceKept);
            Assert.IsTrue(s.State.AtrioReunited);
        }

        [Test]
        public void AfterIncursionDefeatUseTheInternalShortcutInsteadOfAReactivatedBoss()
        {
            var d=Seed(StableIds.Bank,6);
            d.ClearedSpaces=d.ClearedSpaces.Where(e=>e!=WorldGraph.FoundryMain && e!=WorldGraph.FoundryRegulation).ToArray();
            using var s=Open(d);
            Assert.That(s.WorksDestination,Is.EqualTo(WorldGraph.FoundryRegulation));
            for(int i=0;i<12&&s.State.Checkpoint!=WorldGraph.FoundryRegulation;i++)
            {
                var next=s.WorksExit;
                Assert.IsNotNull(next,s.State.Checkpoint);
                Assert.AreNotEqual(WorldGraph.FoundryMain,next.To);
                if(!s.Travel(next.To))
                {
                    Touch(s,next.Door);
                    if(s.PendingArchivePrompt!=ArchivePrompt.None)s.ResolveArchivePrompt(true);
                }
                Assert.AreEqual(next.To,s.State.Checkpoint,next.Id+" / "+s.Error);
            }
            Assert.AreEqual(WorldGraph.FoundryRegulation,s.State.Checkpoint);
            Assert.IsTrue(s.SpareAtLoom);
            Assert.IsFalse(s.LoomReady,"La recuperación tampoco salta el encuentro de Regulación");
        }

        [TestCase(true)][TestCase(false)]
        public void LoomLeavesEquippedTwinIntactEvenAfterOldKeep(bool kept)
        {
            var seed=Seed(WorldGraph.FoundryRegulation,6);
            seed.Temporary.TwinNeedle=seed.Temporary.TwinNeedleUsed=true;
            seed.Temporary.LoomDecisionMade=kept;
            using var s=Open(seed);
            Touch(s,GameSession.LoomPosition);s.ResolveLoomChoice(true);
            Assert.That(s.State.InstalledWorks,Is.EqualTo(3));
            Assert.IsTrue(s.Combat.TwinNeedle);
            s.Step(.16f,new FrameInput{Aim=V.right,Fire=true});
            Assert.That(s.Combat.Projectiles.Count(p=>p.Own),Is.EqualTo(2));
            Tick(s);
            Assert.IsTrue(s.Travel(WorldGraph.FoundryMain));
            Assert.IsTrue(s.Travel(StableIds.Bank));
            Assert.IsFalse(s.Combat.TwinNeedle);
            Assert.IsTrue(s.ExpeditionLoomRepaired);
        }

        [TestCase(true)][TestCase(false)]
        public void BrassReaderKeepsOneBounceToExitAndRespectsPiercing(bool piercing)
        {
            var seed=Seed(WorldGraph.EchoWorkshop,5);
            seed.Temporary.PiercingNeedle=piercing;
            using(var s=Open(seed))
            {
                Touch(s,GameSession.ArchiveSpoolPosition);
                Assert.AreEqual(!piercing,s.Combat.BounceNeedle);
                Touch(s,GameSession.ArchiveReaderPosition);s.ResolveArchivePrompt(true);
                Assert.IsTrue(s.ArchiveRestoredReader);
                Assert.IsFalse(s.State.ArchiveSpool);
                Assert.AreEqual(!piercing,s.Combat.BounceNeedle);
                Assert.IsTrue(s.Travel(WorldGraph.EchoDepot));
            }
            using var reopen=Open();
            Assert.AreEqual(!piercing,reopen.Combat.BounceNeedle);
            Assert.IsTrue(reopen.Travel(WorldGraph.Delivery));
            Assert.IsFalse(reopen.Combat.BounceNeedle);
            Assert.IsFalse(reopen.State.Temporary.ReaderBounce);
            Assert.IsTrue(reopen.Travel(WorldGraph.EchoDepot));
            Assert.IsFalse(reopen.Combat.BounceNeedle);
        }

        [TestCase(true)][TestCase(false)]
        public void ReturnRequiresBothConditionsAndKeepsBounceInItsOwnStretch(bool piercing)
        {
            var d=Seed(WorldGraph.ReturnWorkshop,3);
            d.Temporary.PiercingNeedle=piercing;
            using var s=Open(d);
            Touch(s,GameSession.ReturnBench);s.ResolveArchivePrompt(true);
            Assert.IsFalse(s.ReturnPieceKept);
            Assert.AreEqual(!piercing,s.Combat.BounceNeedle);
            Assert.IsTrue(s.Travel(WorldGraph.ReturnSluice));
            Assert.AreEqual(!piercing,s.Combat.BounceNeedle);
            Assert.IsTrue(s.Travel(WorldGraph.Delivery));
            Assert.IsFalse(s.ReturnBounce);
            Assert.IsFalse(s.Combat.BounceNeedle);
            Assert.IsTrue(s.Travel(WorldGraph.ReturnSluice));
        }


        [TestCase(1)][TestCase(2)][TestCase(3)]
        public void FailureAtEitherMechanismCannotConsumeThePiece(int piece)
        {
            string room=piece==1?WorldGraph.FoundryRegulation:piece==2?WorldGraph.EchoWorkshop:WorldGraph.ReturnWorkshop;
            var d=Seed(room,0);
            var repo=new FixtureRepository(Folder);
            using var s=OpenRepo(repo,d);
            V at=piece==1?GameSession.LoomPosition:piece==2?GameSession.ArchiveReaderPosition:GameSession.ReturnBench;
            if(piece==2)Touch(s,GameSession.ArchiveSpoolPosition);
            long rev=s.State.Revision;
            var old=File.ReadAllBytes(repo.PathName);
            Touch(s,at);
            repo.Fault=StorageFault.BeforeReplace;
            if(piece==1)s.ResolveLoomChoice(true);else s.ResolveArchivePrompt(true);
            Assert.AreEqual(rev,s.State.Revision);
            Assert.AreEqual(0,s.State.InstalledWorks);
            Assert.AreEqual(old,File.ReadAllBytes(repo.PathName));
            Assert.IsNotEmpty(s.Error);
            repo.Fault=StorageFault.None;
            if(piece==1)s.ResolveLoomChoice(true);
            else{Touch(s,at);s.ResolveArchivePrompt(true);}
            Assert.AreEqual(rev+1,s.State.Revision);
            Assert.AreEqual(1,s.State.InstalledWorks);
        }

        [Test] public void CarriedIsNotKeptOrInstalledAndTheShortcutWaitsForTheClear()
        {
            var d=Seed(WorldGraph.ReturnWorkshop,3);
            Drop(d,WorldGraph.ReturnKept);
            d.Restorations=d.Restorations.Where(id=>id!="archive.campaign.completed" &&
                !id.Contains(".viento.")&&!id.Contains(".cisternas.")&&!id.Contains(".mojones.")&&
                !id.Contains(".vigilia.")&&!id.Contains(".atriotorres.")&&!id.Contains(".refugios.")).ToArray();
            bool Keep(string id)=>id!=WorldGraph.ReturnSluice&&!WorldGraph.WindSpace(id)&&!WorldGraph.CisternSpace(id)&&
                !WorldGraph.PathsSpace(id)&&!WorldGraph.VigiliaSpace(id)&&!WorldGraph.AtrioSpace(id)&&!WorldGraph.RefugeSpace(id);
            d.DiscoveredSpaces=Array.FindAll(d.DiscoveredSpaces,Keep);
            d.ClearedSpaces=Array.FindAll(d.ClearedSpaces,Keep);
            Assert.IsTrue(d.Valid(),string.Join(" | ",d.Restorations));
            using(var s=Open(d))
            {
                Assert.IsTrue(s.Travel(WorldGraph.ReturnSluice),s.Error);
                Assert.IsFalse(s.ReturnDecisionMade);
                Assert.IsFalse(s.RouteOpen(s.Connections.Single(e=>e.Id==WorldGraph.ReturnShortcut)));
            }
            using(var s=Open(d,folder:Folder+"i"))
            {
                Touch(s,GameSession.ReturnBench);s.ResolveArchivePrompt(true);
                Assert.IsTrue(s.Travel(WorldGraph.ReturnSluice));
                Assert.IsFalse(s.RouteOpen(s.Connections.Single(e=>e.Id==WorldGraph.ReturnShortcut)));
                Assert.IsFalse(s.Travel(WorldGraph.Delivery));
            }
        }

        [Test] public void NoMutuallyExclusiveFactsOrForgedFinal()
        {
            var d=Seed(Plaza,3);
            Add(d,WorldGraph.ReturnInstalled);
            Assert.IsFalse(d.Valid());
            d=Seed(Plaza,5);
            Add(d,Closed);Assert.IsFalse(d.Valid());
            d=Seed(Plaza,7,true,false);
            Add(d,Closed);Assert.IsFalse(d.Valid());
            d=Seed();d.Temporary.ReaderBounce=true;
            Assert.IsFalse(d.Valid());
            d=Seed();d.ClearedSpaces=WorldGraph.Add(d.ClearedSpaces,Plaza);
            Assert.IsFalse(d.Valid());
        }

        [TestCase(0)][TestCase(1)][TestCase(2)]
        public void DefeatAndRetryAtEachLinkPreservesWork(int count)
        {
            var d=Seed();d.Temporary.Integrity=9;
            using var s=Open(d);
            Start(s);for(int i=0;i<count;i++) Link(s);
            if(count==1)s.Combat.Player.Position=new V(0,1.55f);
            Wait(s,()=>s.Defeated);
            Assert.AreEqual(count,s.Combat.TowerLinks);
            Assert.IsFalse(s.State.TowersClosed);
            Assert.IsTrue(s.Retry(),s.Error);
            Assert.AreEqual(StoryEnding.Fight,s.Ending);
            Assert.AreEqual(0,s.Combat.TowerLinks);
            Assert.AreEqual(3,s.State.InstalledWorks);
            Assert.IsFalse(s.Defeated);Assert.AreEqual(Plaza,s.State.Checkpoint);
        }

        [Test] public void DelayedStartCheckpointPauseAbandonAndReopen()
        {
            using(var s=Open(Seed()))
            {
                Touch(s,GameSession.TowerCall);Assert.IsTrue(s.AnswerTowers(false));
                Assert.AreEqual(1,s.State.Revision);
                Start(s);Assert.AreEqual(2,s.State.Revision);
                foreach(var edge in s.Connections.Where(e=>e.From==Plaza))
                {
                    Assert.That(s.DoorInteractionBlock(edge),Is.EqualTo(DoorAccessBlock.Combat));
                    Assert.IsFalse(s.Travel(edge.To));
                }
                s.SetPaused(true);float elapsed=s.Combat.TowerTime;
                Tick(s);Assert.AreEqual(elapsed,s.Combat.TowerTime);
                s.SetPaused(false);Link(s);Link(s);
            }
            using var reopened=Open();
            Assert.AreEqual(StoryEnding.None,reopened.Ending);
            Assert.IsTrue(reopened.TowerSignal);
            Assert.AreEqual(2,reopened.State.Revision);
            Assert.AreEqual(6,reopened.Connections.Count(e=>e.From==Plaza&&reopened.DoorInteractionBlock(e)==DoorAccessBlock.None));
        }

        [TestCase(NeedleKind.Close)][TestCase(NeedleKind.Thrown)]
        public void ThreeRealHitsOneAcknowledgementNoOrdinaryRoomClear(NeedleKind kind)
        {
            var d=Seed();d.Equipment.Needle=(int)kind;
            using var s=Open(d);
            int links=0,wins=0,clears=0;
            s.Changed+=f=>{if(f.Kind=="towers.link")links++;if(f.Kind=="towers.closed")wins++;if(f.Kind=="encounter.complete")clears++;};
            Finish(s);
            Assert.AreEqual(3,links);Assert.AreEqual(1,wins);Assert.AreEqual(0,clears);
            Assert.AreEqual(3,s.State.Revision);Assert.IsTrue(s.State.TowersClosed);
            Assert.IsFalse(s.SaveTowerVictory());
            Assert.AreEqual(StableIds.Bank,s.State.Checkpoint);
            Assert.That(s.State.ClearedSpaces,Does.Not.Contain(Plaza));
            Assert.That(s.State.Restorations.Count(f=>f==Closed),Is.EqualTo(1));
            Assert.AreEqual(3,s.State.Revision);
        }

        [TestCase(StoryEnding.Film)][TestCase(StoryEnding.Patio)]
        [TestCase(StoryEnding.Seated)][TestCase(StoryEnding.Credits)][TestCase(StoryEnding.Menu)]
        public void InterruptionsAfterCommitResumeFreeExploration(StoryEnding cut)
        {
            using(var s=Open(Seed()))
            {
                Finish(s);
                if (cut!=StoryEnding.Film) Assert.IsTrue(s.SkipEnding());
                if (cut==StoryEnding.Seated) Touch(s,GameSession.TesaSeat);
                if (cut==StoryEnding.Credits || cut==StoryEnding.Menu) Assert.IsTrue(s.SkipEnding());
                if (cut==StoryEnding.Menu) Assert.IsTrue(s.SkipEnding());
                Assert.AreEqual(cut,s.Ending);Tick(s,12);
            }
            for(int i=0;i<2;i++)
            {
                using var resumed=Open();
                Assert.IsTrue(resumed.Safe);
                Assert.AreEqual(StoryEnding.None,resumed.Ending);Tick(resumed,130);
                Assert.IsTrue(resumed.State.TowersClosed);
                Assert.IsFalse(resumed.TowersReady);
                Assert.AreEqual(3,resumed.State.Revision);
                Assert.IsTrue(resumed.State.Valid());
            }
        }

        [Test] public void SeatIsNextToTesaAndNeverAnchoredAtTheRoomOrigin()
        {
            V delta=GameSession.TesaSeat-GameSession.TesaPosition;
            Assert.That(delta.x,Is.EqualTo(-.92f).Within(.001f));
            Assert.That(delta.y,Is.EqualTo(-.13f).Within(.001f));
            Assert.That(GameSession.TesaSeat.x,Is.LessThan(-3f));
            Assert.That(GameSession.TesaSeat.y,Is.GreaterThan(1f));
        }

        [Test] public void NaturalTimedEndingWaitsForMigaAndLeadsToMenu()
        {
            using var s=Open(Seed());
            Finish(s);Tick(s,1000);
            Assert.AreEqual(StoryEnding.Patio,s.Ending);
            V p=s.Combat.Player.Position;
            s.Step(.02f,new FrameInput{Move=V.right});
            Assert.Greater(V.Distance(p,s.Combat.Player.Position),0);
            Touch(s,GameSession.TesaSeat);
            Tick(s,1450);Assert.AreEqual(StoryEnding.Menu,s.Ending);
            Assert.AreEqual(3,s.State.Revision);
        }

        [Test] public void FailedCheckpointAndFailedFinalReplaceAreBothRetryable()
        {
            var repo=new FixtureRepository(Folder);using var s=OpenRepo(repo,Seed());
            Touch(s,GameSession.TowerCall);repo.Fault=StorageFault.AccessDenied;
            Assert.IsFalse(s.AnswerTowers(true));Assert.AreEqual(1,s.State.Revision);
            Assert.AreEqual(StoryEnding.Ask,s.Ending);repo.Fault=StorageFault.None;
            Assert.IsTrue(s.AnswerTowers(true));Link(s);Link(s);
            string atGate=File.ReadAllText(repo.PathName);
            repo.Fault=StorageFault.IncompleteTemporary;Link(s);
            Assert.AreEqual(StoryEnding.SaveAgain,s.Ending);
            Assert.IsFalse(s.State.TowersClosed);Assert.AreEqual(2,s.State.Revision);
            Assert.AreEqual(atGate,File.ReadAllText(repo.PathName));
            repo.Fault=StorageFault.None;Assert.IsTrue(s.SaveTowerVictory());
            Assert.AreEqual(3,s.State.Revision);
            Assert.IsTrue(s.State.TowersClosed);Assert.IsFalse(s.SaveTowerVictory());
            Assert.AreEqual(atGate,File.ReadAllText(repo.PathName+".bak"));
        }

        [TestCase(false)][TestCase(true)]
        public void ClawUsesBothSidesOfThePaintedEdgeAndInvulnerabilityOnlyOnce(bool inside)
        {
            using var s=Open(Seed());Start(s);Wait(s,()=>s.Combat.TowerMoment==TowerBeat.Shadow);
            var c=s.Combat;
            c.Player.Position=c.ClawPoint+V.right*(c.ClawRadius+c.Player.Radius+(inside?-.008f:.008f));
            Wait(s,()=>c.TowerMoment==TowerBeat.Strike);Tick(s,16);
            Assert.AreEqual(inside?86:100,c.Integrity.Value,.001);
            Assert.AreEqual(0,c.TowerLinks);
        }

        [TestCase(false)][TestCase(true)]
        public void SweepAlternatesAndUsesTheSameWidthAsItsContact(bool inside)
        {
            using var s=Open(Seed());Start(s);Link(s);
            var c=s.Combat;
            Wait(s,()=>c.TowerMoment==TowerBeat.SweepWarning);
            c.Player.Position=new V(0,c.SweepStart.y+CombatWorld.SweepRadius+c.Player.Radius+(inside?-.006f:.006f));
            var initial=c.SweepStart;
            Wait(s,()=>c.TowerMoment==TowerBeat.Open);
            Assert.AreEqual(inside?86:100,c.Integrity.Value,.001);
            Wait(s,()=>c.TowerMoment==TowerBeat.SweepWarning);
            Assert.AreEqual(-initial.x,c.SweepStart.x,.001);
            Assert.AreEqual(-initial.y,c.SweepStart.y,.001);
        }

        [Test] public void ARealSolidInterceptsTheNeedleBeforeTheOpenPoint()
        {
            var p=new TestPhysics();using var s=Open(Seed(),p);Start(s);Opening(s);
            var c=s.Combat;
            c.Player.Position=c.TowerTarget-new V(3.5f,0);
            p.Walls.Add(new Influence(c.Player.Position+V.right,V.right,.35f,1.5f));
            s.Step(Dt,new FrameInput{Aim=V.right,Fire=true});Tick(s,42);
            Assert.AreEqual(0,c.TowerLinks);p.Walls.Clear();
            s.Step(Dt,new FrameInput{Aim=V.right,Fire=true});Tick(s,42);
            Assert.AreEqual(1,c.TowerLinks);
        }

        [Test] public void SurvivalDoesNotAlterHistoryAndRecoversFromItsOwnBackup()
        {
            using var s=Open(Seed());
            string path=Path.Combine(Folder,"r04-synthetic.json");
            var before=File.ReadAllBytes(path);
            var empty=ReviewRoot.ReadSurvival(out bool recovered);Assert.IsFalse(recovered);
            Assert.AreEqual(0,empty.Revision);
            var a=ReviewRoot.RecordSurvival(800,7,false,0);
            Assert.AreEqual(1,a.Revision);
            Assert.AreEqual(1,ReviewRoot.RecordSurvival(50,1,false,1).Revision);
            Assert.Throws<InvalidOperationException>(()=>ReviewRoot.RecordSurvival(3000,10,false,0));
            Assert.Throws<ArgumentException>(()=>ReviewRoot.RecordSurvival(3000,12,true,1));
            var b=ReviewRoot.RecordSurvival(5000,67,true,1);Assert.AreEqual(2,b.Revision);
            Assert.IsTrue(ReviewRoot.ReadSurvival(out _).Victory);
            File.WriteAllText(Path.Combine(ReviewRoot.Root,"supervivencia.json"),"{");
            Assert.AreEqual(7,ReviewRoot.ReadSurvival(out recovered).BestWave);Assert.IsTrue(recovered);
            Assert.AreEqual(before,File.ReadAllBytes(path));
        }
    }
}
