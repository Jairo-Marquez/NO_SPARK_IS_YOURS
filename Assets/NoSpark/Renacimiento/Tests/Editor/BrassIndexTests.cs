using System.Collections.Generic;
using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class BrassIndexTests
    {
        static CombatWorld Create(string room, bool enabled=true, List<string> facts=null)
        {
            return new CombatWorld(new TestPhysics(), (kind,detail,_,amount)=>facts?.Add(kind+"/"+detail),
                false,NeedleKind.Thrown,PulseForm.Original,new V(4.8f,1.55f),
                space:room,foundry:true,tramaFoundry:true,expedition:true,archiveRun:true,
                renacerExpansion:true,brassArchive:enabled);
        }

        static void ToPhase(CombatWorld combat,int phase)
        {
            for (int i=0;i<900 && combat.BrassIndex.AttackState!=phase;i++) combat.Step(.01f,default);
            Assert.That(combat.BrassIndex.AttackState,Is.EqualTo(phase));
        }

        [Test]
        public void HistoricalArchiveKeepsItsComposition()
        {
            var old=Create(WorldGraph.EchoDepot,false);
            Assert.That(old.BrassIndex,Is.Null);
            Assert.That(old.Enemies.Exists(e=>e.Role==EnemyRole.CableWinch),Is.True);
            Assert.That(Create(WorldGraph.EchoDepot).Enemies.Count,Is.EqualTo(1));
        }

        [Test]
        public void CachedDirectionMatchesThePaintedLaneAndCostsIntegrity()
        {
            var combat=Create(WorldGraph.EchoDepot);
            ToPhase(combat,1);
            Assert.That(combat.BrassLaneEnd.x,Is.LessThan(combat.BrassLaneStart.x));
            combat.Player.Position=(combat.BrassLaneStart+combat.BrassLaneEnd)*.5f;
            ToPhase(combat,2);
            Assert.That(combat.Integrity.Value,Is.EqualTo(87));
            ToPhase(combat,1);
            Assert.That(combat.BrassLaneEnd.y,Is.LessThan(combat.BrassLaneStart.y));
        }

        [Test]
        public void ActualNeedleReleasesOnlyOneSealPerOpeningAndFinalPairAlternates()
        {
            var facts=new List<string>();
            var combat=Create(WorldGraph.EchoDepot,facts:facts);
            var boss=combat.BrassIndex;
            ToPhase(combat,1);
            combat.DamageEnemy(boss,100,21);
            Assert.That(boss.Health,Is.EqualTo(3));
            for (int seal=0;seal<3;seal++)
            {
                ToPhase(combat,3);
                float before=boss.Health;
                V face=combat.BrassHingeSide;
                combat.DamageEnemy(boss,100,40+seal,boss.Position+V.Perpendicular(face)*1.02f);
                Assert.That(boss.Health,Is.EqualTo(before));
                combat.Player.Position=boss.Position+face*2.2f;
                var shot=new FrameInput { Aim=-face, Fire=true };
                for (int tick=0;tick<110 && boss.Health==before;tick++) combat.Step(.01f,shot);
                Assert.That(boss.Health,Is.EqualTo(before-1));
                combat.DamageEnemy(boss,100,30+seal);
                Assert.That(boss.Health,Is.EqualTo(before-1));
            }
            Assert.That(combat.Completed,Is.True);
            CollectionAssert.AreEqual(new[]{"index.warning/oeste","index.warning/sur","index.warning/oeste","index.warning/sur"},
                facts.FindAll(f=>f.StartsWith("index.warning/")));
        }

        [Test]
        public void TurnosWarnsFromTheSameMouthThatReleasesThePicket()
        {
            var combat=Create(WorldGraph.EchoTurns);
            var nest=combat.Enemies.Find(e=>e.Role==EnemyRole.NestBuilder);
            var first=combat.Enemies.Find(e=>e.Role==EnemyRole.Picket);
            for(int i=0;i<180 && nest.AttackState!=1;i++) combat.Step(.01f,default);
            var point=nest.AttackPoint;
            Assert.That(point.y,Is.GreaterThan(nest.Position.y));
            for(int i=0;i<130 && !first.Alive;i++) combat.Step(.01f,default);
            Assert.That(first.Position,Is.EqualTo(point));
            combat.DamageEnemy(first,100);
            for(int i=0;i<230 && nest.AttackState!=1;i++) combat.Step(.01f,default);
            Assert.That(nest.AttackPoint.y,Is.LessThan(nest.Position.y));
        }
    }
}
