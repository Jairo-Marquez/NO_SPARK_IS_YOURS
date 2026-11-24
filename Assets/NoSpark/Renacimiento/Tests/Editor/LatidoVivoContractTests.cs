using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class LatidoVivoContractTests:ReviewTestScope {
  CombatWorld World(string room,NeedleKind needle=NeedleKind.Thrown,bool safe=false)=>new CombatWorld(new TestPhysics(),null,safe,needle,PulseForm.Original,new V(-6,0),despertar:true,space:room,sinergia:true,foundry:true){PulsoEnabled=true,LatidoVivoEnabled=true};
  [Test] public void GraphSchemaAndAuthorityRemain46And132(){
   string folder=Path.Combine(FixtureRepository.AllowedRoot,"live-contract-"+Guid.NewGuid().ToString("N"));
   using(var r=new FixtureRepository(folder,WorldGraph.CosturaContent)){r.Commit(new SaveData{Content=WorldGraph.CosturaContent},0);using(var s=new GameSession(new TestPhysics(),r,latidoVivo:true)){
    Assert.IsTrue(s.LatidoVivo&&s.Costura&&s.Pulso&&s.Combat.LatidoVivoEnabled);Assert.AreEqual(46,s.Spaces.Length);Assert.AreEqual(132,s.Connections.Length);Assert.AreEqual(2,s.State.Schema);Assert.IsTrue(s.State.Valid());
    foreach(var n in WorldGraph.EvolutionSpaces)Assert.IsTrue(s.Spaces.Contains(n));foreach(var e in WorldGraph.EvolutionConnections)Assert.IsTrue(s.Connections.Contains(e));
   }}
  }
  [Test] public void ShuttleCommitsOneOrdinaryProjectileAndThenExposesFlank(){
   var c=World(WorldGraph.FoundryPressure);var e=c.Enemies.Single(x=>x.Role==EnemyRole.Shuttle);foreach(var a in c.Enemies)if(a!=e)a.Health=0;
   e.AttackState=1;e.AttackRemaining=.01f;e.Aim=-V.right;V start=e.Position;c.Step(.02f,default);
   Assert.AreEqual(1,c.Projectiles.Count);Assert.AreEqual(3,e.AttackState);var shot=c.Projectiles[0];Assert.AreEqual(Team.Enemy,shot.Team);Assert.IsFalse(shot.Own);c.Step(.2f,default);Assert.Greater(V.Distance(start,e.Position),.1f);c.Close();
  }
  [Test] public void ObservationReceivesTheRealContextButtonAndNeverWritesProgress(){
   string folder=Path.Combine(FixtureRepository.AllowedRoot,"live-observe-"+Guid.NewGuid().ToString("N"));using(var r=new FixtureRepository(folder,WorldGraph.CosturaContent)){
    r.Commit(new SaveData{Content=WorldGraph.CosturaContent},0);using(var s=new GameSession(new TestPhysics(),r,latidoVivo:true)){
     s.Combat.Player.Position=s.PulsoInspectionPoint;string before=FixtureRepository.Encode(s.State);Assert.IsTrue(s.PulsoInspectionAvailable);Assert.IsTrue(s.AtDoor);Assert.IsTrue(s.Interact());Assert.AreEqual(before,FixtureRepository.Encode(s.State));
    }
   }
  }
  [Test] public void FailedCloserLungeHasLongOpeningAndDoesNotTrackDodge(){
   var c=World(WorldGraph.FoundryStore);var e=c.Enemies.Single();e.Position=V.zero;e.Aim=V.right;e.AttackState=1;e.AttackRemaining=.01f;c.Player.Position=new V(0,3);
   for(int i=0;i<30;i++)c.Step(.01f,default);Assert.AreEqual(V.right,e.Aim);Assert.AreEqual(3,e.AttackState);Assert.Greater(e.Recovery,1.5f);Assert.AreEqual(100,c.Integrity.Value);c.Close();
  }
  [Test] public void AttackSlotsPostponeAThirdWarning(){
   var c=World(WorldGraph.FoundryRegulation);var candidate=c.Enemies[0];candidate.Recovery=0;candidate.Position=V.zero;c.Player.Position=new V(2,0);
   var a=new Combatant("slot-a",new V(20,20)){AttackState=1,AttackRemaining=10};var b=new Combatant("slot-b",new V(20,-20)){AttackState=1,AttackRemaining=10};c.Enemies.Add(a);c.Enemies.Add(b);
   c.Step(.02f,default);Assert.AreEqual(0,candidate.AttackState);a.Health=0;c.Step(.02f,default);Assert.AreEqual(1,candidate.AttackState);c.Close();
  }
  [TestCase(NeedleKind.Close)] [TestCase(NeedleKind.Thrown)] public void NeedlesKeepDamageAndInterruptRealWarning(NeedleKind kind){
   var c=World(WorldGraph.FoundryStore,kind);var e=c.Enemies.Single();e.Position=V.zero;e.AttackState=1;e.AttackRemaining=.78f;c.Player.Position=new V(-.85f,0);float hp=e.Health;
   for(int i=0;i<35&&e.Health==hp;i++)c.Step(.01f,new FrameInput{Aim=V.right,Fire=true});
   Assert.AreEqual(hp-(kind==NeedleKind.Close?14:20),e.Health);Assert.AreEqual(0,e.AttackState);Assert.Greater(e.Recovery,0);c.Close();
  }
  [Test] public void PumpFollowUpIsSeparatelyWarnedThenOpens(){
   var c=World(WorldGraph.Pump);var e=c.Enemies.Single();e.Health=2;e.AttackState=1;e.AttackRemaining=.01f;e.Aim=new V(-1,.35f).normalized;c.Player.Position=new V(-6,-5);
   c.Step(.02f,default);Assert.AreEqual(1,e.AttackState);Assert.Greater(e.AttackRemaining,.98f);Assert.IsTrue(e.LiveFollowUp);Assert.Less(e.Aim.y,0);
   for(int i=0;i<150;i++)c.Step(.01f,default);Assert.AreEqual(3,e.AttackState);Assert.IsFalse(e.LiveFollowUp);Assert.Greater(e.Recovery,2);c.Close();
  }
  [Test] public void GuardedLocksAndRepeatedExecutionCannotSkipPhases(){
   foreach(string room in new[]{WorldGraph.FoundryMain,WorldGraph.Pump,WorldGraph.FinalQuiet}){
    var c=World(room);var e=c.Enemies.First();float hp=e.Health;e.AttackState=1;e.Aim=V.right;c.DamageEnemy(e,100,1,e.Position+new V(0,2));Assert.AreEqual(hp,e.Health);
    e.AttackState=3;c.DamageEnemy(e,100,1,e.Position+new V(0,2));Assert.AreEqual(hp-1,e.Health);c.DamageEnemy(e,100,1,e.Position+new V(0,2));Assert.AreEqual(hp-1,e.Health);c.Close();
   }
  }
  [Test] public void CosturaRecoveryRemainsAvailableUnderStaple(){
   var c=World(WorldGraph.CosturaScreens);foreach(var e in c.Enemies)if(e.Role==EnemyRole.Shuttle)e.Health=0;
   c.Player.Position=c.CartPosition+new V(-1.4f,0);Assert.IsTrue(c.Request(CommandKind.Transfer,"Carro"));
   for(int i=0;i<1400&&c.StapledReceiver=="";i++)c.Step(.01f,default);
   Assert.AreEqual("Carro",c.StapledReceiver);Assert.IsFalse(c.Request(CommandKind.Order));Assert.IsTrue(c.Request(CommandKind.Recover));c.Close();
  }
  [Test] public void CompleteEncounterAuditRecordsActualRolesWithoutChangingGraph(){
   var rows=new List<AuditRow>();foreach(var n in WorldGraph.CosturaSpaces){var c=World(n.Id,safe:!n.Encounter);rows.Add(new AuditRow{room=n.Id,label=WorldGraph.Label(n.Id),encounter=n.Encounter,roles=c.Enemies.Select(e=>e.Role+":"+e.Health).ToArray()});c.Close();}
   Directory.CreateDirectory("D:/Unity/OperacionLatidoVivo/evidencias");File.WriteAllText("D:/Unity/OperacionLatidoVivo/evidencias/AUDITORIA_46.json",JsonUtility.ToJson(new Audit{rooms=rows.ToArray()},true));Assert.AreEqual(46,rows.Count);
  }
  [Serializable] sealed class AuditRow {public string room,label;public bool encounter;public string[] roles;}
  [Serializable] sealed class Audit {public string evidence="Static composition audit, not 46 played encounters";public AuditRow[] rooms;}
 }
}
