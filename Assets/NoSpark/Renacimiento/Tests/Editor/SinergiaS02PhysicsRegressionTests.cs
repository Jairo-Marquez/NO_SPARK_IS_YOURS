using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using NoSpark.Renacimiento.Unity;

namespace NoSpark.Renacimiento.Tests
{
    // Physical fixtures, not integrated play. Each uses the production CombatWorld and UnityPhysics.
    public sealed class SinergiaS02PhysicsRegressionTests
    {
        GameObject root; Transform cart; UnityPhysics physics; CombatWorld world;
        string output; int deflections; Projectile own;bool movedCartCover;readonly List<TracePoint> trajectory=new List<TracePoint>();
        [Serializable] public sealed class TracePoint {public string kind;public float x,y,remaining;public bool grace,insideGrace;}
        [Serializable] public sealed class Sample { public float x,y,angle,delay,damage,remaining; public bool deflected,neutral; }
        [Serializable] public sealed class Samples { public string mode="Physical fixtures, no human or integrated traversal"; public Sample[] samples; }
        void Wall(string name,V pos,V size)
        {
            var g=new GameObject(name);g.transform.SetParent(root.transform);g.transform.position=UnityPhysics.ToUnity(pos);g.transform.localScale=new Vector3(size.x,size.y,1);g.AddComponent<SolidTag>();g.AddComponent<BoxCollider2D>();
            if(name=="Carro")cart=g.transform;
        }
        void Create(bool originalCandidate,V start,bool baseline=false,bool allAlive=false,NeedleKind kind=NeedleKind.Thrown)
        {
            root=new GameObject("S01 physical fixture");
            Wall("Oeste",new V(-9.7f,0),new V(.4f,9.8f));Wall("Este",new V(9.7f,0),new V(.4f,9.8f));
            Wall("Norte",new V(0,4.7f),new V(19.8f,.4f));Wall("Sur",new V(0,-4.7f),new V(19.8f,.4f));
            Wall("Cobertura 1",baseline?new V(3,2.5f):originalCandidate?new V(.9f,-.3f):new V(2,-.3f),new V(1.2f,1));
            Wall("Cobertura 2",baseline?new V(3,-2.5f):originalCandidate?new V(3.2f,.425f):new V(3,2.5f),new V(1.2f,1));
            Wall("Carro",new V(0,-1.9f),new V(.65f,1.6f));physics=new UnityPhysics(cart);
            deflections=0;own=null;movedCartCover=false;trajectory.Clear();counts.Clear();distance=exposure=protectedTime=0;clock=0;
            world=new CombatWorld(physics,(k,d,e,a)=>{if(!counts.ContainsKey(k))counts[k]=0;counts[k]++;if(k=="cart.cover"&&world.Cart.Position>.8f)movedCartCover=true;if(k=="projectile.deflected")deflections++;if(k=="projectile.deflected"||k=="projectile.contact")foreach(var s in world.Projectiles)if(s.Execution==e)Record(k,s);},false,kind,PulseForm.Original,start,despertar:true,space:WorldGraph.Regulator);
            foreach(var e in world.Enemies){if(e.Role==EnemyRole.Marker)e.Position=baseline?new V(1.8f,1.25f):originalCandidate?new V(1.8f,.425f):new V(4.15f,.425f);else if(!allAlive)e.Health=0;}
            Physics2D.SyncTransforms();
        }
        void Destroy()
        {world?.Close();world=null;if(root)UnityEngine.Object.DestroyImmediate(root);root=null;}
        [SetUp] public void Setup(){output="D:/Unity/OperacionSinergia/S02/evidencias/fisica-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);}
        [TearDown] public void Cleanup()=>Destroy();
        void Step(FrameInput input)
        {
            V before=world.Player.Position;world.Step(.01f,input);clock+=.01f;distance+=V.Distance(before,world.Player.Position);
            bool visible=false,hasShooter=false;foreach(var e in world.Enemies)if(e.Alive&&e.Shooter){hasShooter=true;if(physics.Visible(e.Position,world.Player.Position))visible=true;}
            if(visible)exposure+=.01f;else if(hasShooter)protectedTime+=.01f;
            foreach(var s in world.Projectiles)if(s.Own){own=s;Record("step",s);}
        }
        void Record(string kind,Projectile s)=>trajectory.Add(new TracePoint{kind=kind,x=s.Position.x,y=s.Position.y,remaining=s.Remaining,grace=s.Grace!=null,insideGrace=s.Grace!=null&&s.Grace.Contains(s.Position,.055f)});
        void Wait(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds/.01f);i++)Step(default);}
        void StartWind()
        {
            Step(new FrameInput{Transfer=true,Receiver="Fuelle"});Wait(.26f);Assert.AreEqual(HeartLocation.Receiver,world.Heart.Location);
            Step(new FrameInput{Order=true});Wait(.36f);Assert.AreEqual(WorkPhase.Working,world.Bellows.Phase);
        }
        Sample Shoot(V start,float angle,float delay,bool lend,bool initial=false)
        {
            Create(initial,start);if(lend)StartWind();Wait(delay);
            Step(new FrameInput{Aim=lend?V.Rotate(new V(0,1),angle):world.Enemies[0].Position-start,Fire=true});
            Wait(.65f);Assert.NotNull(own);
            return new Sample{x=start.x,y=start.y,angle=angle,delay=delay,damage=48-world.Enemies[0].Health,remaining=own.Remaining,deflected=own.Deflected,neutral=own.Team==Team.Neutral};
        }
        [Test] public void S00InnerTargetCanBeHitOnlyAfterBoundaryGraceHasActuallyEnded()
        {
            var s=Shoot(new V(0,-.5f),0,.1f,true,true);
            File.WriteAllText(output+"/s00-observed.json",JsonUtility.ToJson(s,true));File.WriteAllText(output+"/boundary-trajectory.json",JsonUtility.ToJson(new TracePoints{points=trajectory.ToArray()},true));
            Assert.IsTrue(s.deflected);Assert.IsTrue(s.neutral);
            foreach(var point in trajectory)if(point.kind=="projectile.contact")Assert.IsFalse(point.insideGrace,"No valid contact while still contained by the retained grace volume");
        }
        [Serializable] public sealed class TracePoints {public TracePoint[] points;}
        readonly Dictionary<string,int> counts=new Dictionary<string,int>();float clock,distance,exposure,protectedTime;
        [Serializable] public sealed class Probe {public bool baseline;public string strategy,needle;public float seconds,walked,visibleToShooterSeconds,occludedFromShootersSeconds,health;public bool completed;public string[] facts;}
        bool Danger()
        {
            foreach(var e in world.Enemies)if(e.Alive&&e.AttackState==1&&e.AttackRemaining<.25f){
                if(e.Role==EnemyRole.Marker&&V.Distance(world.Player.Position,e.AttackPoint)<1.6f)return true;
                if(e.Role!=EnemyRole.Marker&&V.Distance(e.Position,world.Player.Position)<(e.Shooter||e.Role==EnemyRole.Rusher?8:2))return true;
            }return false;
        }
        void Checked(FrameInput input){Step(input);Assert.IsFalse(world.Defeated,"Probe defeated, facts at "+output);}
        void Move(V goal,bool attackRusher=true)
        {
            int budget=1800;while(V.Distance(world.Player.Position,goal)>.12f&&budget-->0){
                Combatant r=world.Enemies.Find(e=>e.Role==EnemyRole.Rusher&&e.Alive);V direction=(goal-world.Player.Position).normalized;
                Checked(new FrameInput{Move=direction,Aim=r!=null?r.Position-world.Player.Position:direction,Fire=attackRusher&&r!=null,Dodge=Danger()});
            }Assert.Greater(budget,0,"Blocked probe waypoint "+goal.x+","+goal.y+" at "+world.Player.Position.x+","+world.Player.Position.y);
        }
        void Fight(bool repeatWind=false)
        {
            V last=world.Player.Position,escapeDirection=V.zero;float stuck=0,escape=0;int budget=15000;
            while(!world.Completed&&budget-->0){
                Combatant target=null;float best=float.MaxValue;foreach(var e in world.Enemies)if(e.Alive){float score=V.Distance(e.Position,world.Player.Position)+(e.Shooter?5:0);if(score<best){best=score;target=e;}}
                V delta=target.Position-world.Player.Position;float desired=world.Needle.Kind==NeedleKind.Close?.9f:3.2f;
                V move=delta.magnitude>desired?delta.normalized:delta.magnitude<desired-.3f?-delta.normalized:V.zero;
                foreach(var e in world.Enemies)if(e.Alive&&e.AttackState==1&&e.Role==EnemyRole.Marker&&V.Distance(world.Player.Position,e.AttackPoint)<1.6f)move=V.Distance(world.Player.Position,e.AttackPoint)<.05f?V.Perpendicular(delta.normalized):(world.Player.Position-e.AttackPoint).normalized;
                if(escape<=0&&(stuck>.15f||!physics.Visible(world.Player.Position,target.Position)&&delta.magnitude<5)){escape=.65f;escapeDirection=V.Perpendicular(delta.normalized);if(world.Player.Position.y>2.5f)escapeDirection=-escapeDirection;}
                if(escape>0){move=escapeDirection;escape-=.01f;}
                V pos=world.Player.Position;if(pos.y>3.7f&&move.y>0)move=new V(move.x,-1);if(pos.y< -3.7f&&move.y<0)move=new V(move.x,1);if(pos.x>8.7f&&move.x>0)move=new V(-1,move.y);if(pos.x< -8.7f&&move.x<0)move=new V(1,move.y);
                Checked(new FrameInput{Move=move,Aim=delta,Fire=true,Dodge=Danger(),Order=repeatWind&&world.Heart.Location==HeartLocation.Receiver&&!world.Bellows.Busy&&world.Heart.Cooldown<=.00001f});
                stuck=V.Distance(last,world.Player.Position)<.0025f&&move.sqrMagnitude>.1f?stuck+.01f:0;last=world.Player.Position;
            }Assert.IsTrue(world.Completed,"Probe combat timeout");
        }
        void Relay()
        {
            StartWind();for(int i=0;i<125;i++)Checked(new FrameInput{Aim=new V(0,1),Fire=true,Dodge=Danger()});
            Assert.GreaterOrEqual(deflections,2);Assert.Less(world.Enemies[0].Health,48,"Actual relay damage required");
            Checked(new FrameInput{Recover=true});Wait(.42f);Assert.AreEqual(HeartLocation.Frame,world.Heart.Location);
            StartWind();for(int i=0;i<60;i++)Checked(new FrameInput{Aim=new V(0,1),Fire=true,Dodge=Danger()});
            Checked(new FrameInput{Recover=true});Wait(.3f);Assert.AreEqual(HeartLocation.Frame,world.Heart.Location);
        }
        [TestCase(true,NeedleKind.Thrown,"none")]
        [TestCase(true,NeedleKind.Close,"none")]
        [TestCase(false,NeedleKind.Thrown,"none")]
        [TestCase(false,NeedleKind.Close,"none")]
        [TestCase(false,NeedleKind.Thrown,"bellows")]
        [TestCase(false,NeedleKind.Close,"bellows")]
        [TestCase(false,NeedleKind.Thrown,"cart")]
        [TestCase(true,NeedleKind.Thrown,"direct")]
        [TestCase(true,NeedleKind.Close,"direct")]
        [TestCase(false,NeedleKind.Thrown,"direct")]
        [TestCase(false,NeedleKind.Close,"direct")]
        public void TacticalGateFromNormalRoomEntry(bool baseline,NeedleKind kind,string strategy)
        {
            Create(false,new V(-7.6f,0),baseline,true,kind);
            try{
                if(strategy=="cart"){
                    V stand=new V(-1,2);Move(stand);
                    // Clear a living rail blocker and actually hold the firing position: dodging with no move input follows aim and can leave that position.
                    for(int i=0;i<400&&world.Enemies.Exists(e=>e.Role==EnemyRole.Rusher&&e.Alive);i++){
                        var r=world.Enemies.Find(e=>e.Role==EnemyRole.Rusher&&e.Alive);V delta=stand-world.Player.Position;
                        Checked(new FrameInput{Move=delta.magnitude>.12f?delta.normalized:V.zero,Aim=r.Position-world.Player.Position,Fire=true});
                    }
                    Move(stand);Checked(new FrameInput{Transfer=true,Receiver="Carro"});Wait(.26f);
                    var shooter=world.Enemies.Find(e=>e.Id=="lanzadera.aire");int warningBudget=800;
                    while(warningBudget-->0&&!(shooter.AttackState==1&&V.Dot(shooter.Aim,(world.Player.Position-shooter.Position).normalized)>.999f))Checked(default);
                    Assert.Greater(warningBudget,0,"Wait for an actual aimed warning before moving cover, without inducing enemy state");
                    Checked(new FrameInput{Order=true});for(int i=0;i<520;i++)Checked(default);
                    Assert.AreEqual(1,world.Cart.Position);Assert.IsTrue(movedCartCover,"Carro must intercept actual live shots after moving to its useful upper position");
                    Checked(new FrameInput{Recover=true});Wait(.3f);Move(new V(-1,.5f));Move(new V(.8f,-.5f));Relay();
                }else if(strategy=="bellows"&&kind==NeedleKind.Thrown){Move(new V(.8f,-.5f));Relay();}
                else if(strategy=="bellows"){
                    Move(new V(-3.3f,1.25f),false);StartWind();Move(new V(-1,1.25f),false);Fight(true);
                    Assert.IsTrue(counts.ContainsKey("bellows.interrupted")||counts.ContainsKey("bellows.displaced"),"Close maneuver requires real control, not just activation");
                    Checked(new FrameInput{Recover=true});Wait(.3f);Assert.AreEqual(HeartLocation.Frame,world.Heart.Location);
                }
                if(strategy=="direct")Move(new V(1.3f,1.1f));
                Fight();if(strategy=="none"||strategy=="direct")Assert.IsFalse(counts.ContainsKey("transfer.accepted"));
            }finally{
                var facts=new List<string>();foreach(var pair in counts)facts.Add(pair.Key+":"+pair.Value);
                var result=new Probe{baseline=baseline,strategy=strategy,needle=kind.ToString(),seconds=clock,walked=distance,visibleToShooterSeconds=exposure,occludedFromShootersSeconds=protectedTime,health=world.Integrity.Value,completed=world.Completed,facts=facts.ToArray()};
                File.WriteAllText(output+"/tactical-probe.json",JsonUtility.ToJson(result,true));
            }
        }
        [Test] public void RelayRetainsExecutionDamageSpeedAndFiniteRangeAndCannotDeflectTwice()
        {
            Create(false,new V(.8f,-.5f));StartWind();
            var s=world.Spawn(world.Player.Position,new V(0,1),13.125f,4.5f,20,Team.Player,true);long execution=s.Execution;
            for(int i=0;i<100&&s.Active&&!s.Deflected;i++)Step(default);
            Assert.IsTrue(s.Deflected);Assert.IsTrue(s.Own);Assert.AreEqual(Team.Neutral,s.Team);Assert.AreEqual(execution,s.Execution);Assert.AreEqual(20,s.Damage);Assert.AreEqual(13.125f,s.Speed);Assert.Less(s.Remaining,4.5f);
            V direction=s.Direction;Assert.IsFalse(s.Deflect(new Influence(V.zero,new V(0,1),10,10)));Assert.AreEqual(direction.x,s.Direction.x);Assert.AreEqual(direction.y,s.Direction.y);
            float remaining=s.Remaining;world.TickProjectile(s,1);Assert.IsFalse(s.Active);Assert.LessOrEqual(s.Remaining,remaining);Assert.AreEqual(28,world.Enemies[0].Health);
        }
        [Test] public void InteriorGraceProtectsUntilExitThenNeutralCanHitMiga()
        {
            Create(false,new V(4.2f,1.25f));var zone=new Influence(world.BellowsPosition,V.right,5.8f,1.65f);
            world.Enemies[0].Position=new V(3,1.25f);
            var s=world.Spawn(new V(2.7f,1.25f),V.right,10,4.5f,20,Team.Player,true);Assert.IsTrue(s.Deflect(zone));
            world.TickProjectile(s,.04f);Assert.AreEqual(48,world.Enemies[0].Health);Assert.AreEqual(100,world.Integrity.Value);Assert.IsNotNull(s.Grace);
            world.TickProjectile(s,.2f);Assert.IsFalse(s.Active);Assert.IsNull(s.Grace);Assert.AreEqual(80,world.Integrity.Value);Assert.AreEqual(48,world.Enemies[0].Health);
        }
        [Test] public void CartStopsProjectilesOfBothFactionsWithoutDamageOrSecondContact()
        {
            Create(false,new V(1,-1.9f));world.Enemies[0].Position=new V(1,-1.9f);
            foreach(var team in new[]{Team.Player,Team.Enemy}){
                var s=world.Spawn(new V(-1,-1.9f),V.right,10,4.5f,20,team,team==Team.Player);world.TickProjectile(s,.3f);
                Assert.IsFalse(s.Active);Assert.AreEqual(100,world.Integrity.Value);Assert.AreEqual(48,world.Enemies[0].Health);
            }Assert.GreaterOrEqual(counts["cart.cover"],2);
        }
        [Test] public void ChargingEnemyActuallyMovesWhileRelayRetainsFixedDirection()
        {
            Create(false,new V(.8f,-.5f));StartWind();var r=world.Enemies[1];r.Health=56;r.Position=new V(4.8f,.37f);r.AttackState=2;r.AttackRemaining=.55f;r.Aim=new V(-1,0);
            V initial=r.Position;Step(new FrameInput{Aim=new V(0,1),Fire=true});Wait(.6f);
            Assert.Greater(V.Distance(initial,r.Position),.5f);Assert.NotNull(own);Assert.IsTrue(own.Deflected);Assert.AreEqual(1,own.Direction.x);Assert.AreEqual(0,own.Direction.y);
            File.WriteAllText(output+"/mobile-target.json",JsonUtility.ToJson(new Mobile{startX=initial.x,endX=r.Position.x,health=r.Health,projectileActive=own.Active,projectileRemaining=own.Remaining},true));
        }
        [Serializable] public sealed class Mobile {public float startX,endX,health,projectileRemaining;public bool projectileActive;}
        [TestCase(3.6f,NeedleKind.Thrown)]
        [TestCase(-3.6f,NeedleKind.Thrown)]
        [TestCase(3.6f,NeedleKind.Close)]
        [TestCase(-3.6f,NeedleKind.Close)]
        public void UpperAndLowerPerimeterRemainReachableWithoutLoan(float y,NeedleKind kind)
        {
            Create(false,new V(-7.6f,0),false,true,kind);
            Move(new V(-7.6f,y));Move(new V(4.4f,y));Move(new V(4.4f,1.25f));Fight();
            Assert.IsTrue(world.Completed);Assert.IsFalse(counts.ContainsKey("transfer.accepted"));
            File.WriteAllText(output+"/perimeter.json",JsonUtility.ToJson(new Probe{strategy="perimeter "+y,needle=kind.ToString(),seconds=clock,walked=distance,health=world.Integrity.Value,completed=world.Completed},true));
        }
        [Test] public void CandidateDataIsLimitedToRegulatorAndMatchesActualFixtureFootprints()
        {
            Create(false,new V(-7.6f,0));world.Close();
            foreach(string space in new[]{StableIds.Bank,StableIds.Encounter,StableIds.Beyond,WorldGraph.Regulator,WorldGraph.Passage}){
                bool safe=space!=StableIds.Encounter&&space!=WorldGraph.Regulator;
                world=new CombatWorld(physics,null,safe,NeedleKind.Thrown,PulseForm.Original,new V(-7.6f,0),despertar:true,space:space,sinergia:true);
                if(space==WorldGraph.Regulator){
                    Assert.AreEqual(UnityPhysics.ToDomain(root.transform.Find("Cobertura 1").position).x,world.CoverFirst.x);Assert.AreEqual(UnityPhysics.ToDomain(root.transform.Find("Cobertura 1").position).y,world.CoverFirst.y);
                    Assert.AreEqual(UnityPhysics.ToDomain(root.transform.Find("Cobertura 2").position).y,world.CoverSecond.y);Assert.AreEqual(4.15f,world.Enemies[0].Position.x);Assert.AreEqual(48,world.Enemies[0].Health);
                }else{Assert.AreEqual(3,world.CoverFirst.x);Assert.AreEqual(2.5f,world.CoverFirst.y);Assert.AreEqual(-2.5f,world.CoverSecond.y);if(!safe){Assert.AreEqual(-2.7f,world.Enemies[0].Position.x);Assert.AreEqual(3,world.Enemies.Count);}}
                world.Close();
            }
        }
        [Test] public void AdjustedOuterTargetWorksAcrossPositionAimAndTimingMargins()
        {
            var rows=new List<Sample>();
            foreach(float dx in new[]{-.2f,0,.2f})foreach(float dy in new[]{-.15f,0,.15f})foreach(float angle in new[]{-6f,0,6f})foreach(float delay in new[]{0,.3f,.6f}){
                var row=Shoot(new V(.8f+dx,-.5f+dy),angle,delay,true);rows.Add(row);Destroy();
            }
            File.WriteAllText(output+"/margin-matrix.json",JsonUtility.ToJson(new Samples{samples=rows.ToArray()},true));
            foreach(var s in rows){Assert.IsTrue(s.deflected,JsonUtility.ToJson(s));Assert.IsTrue(s.neutral);Assert.AreEqual(20,s.damage,JsonUtility.ToJson(s));Assert.GreaterOrEqual(s.remaining,0);}
        }
        [Test] public void OuterTargetDirectShotIsOccludedButRelayDealsUnmodifiedDamage()
        {
            var direct=Shoot(new V(.8f,-.5f),0,0,false);Destroy();var relay=Shoot(new V(.8f,-.5f),0,0,true);
            File.WriteAllText(output+"/direct-relay-fixture.json",JsonUtility.ToJson(new Samples{samples=new[]{direct,relay}},true));
            Assert.AreEqual(0,direct.damage);Assert.AreEqual(20,relay.damage);Assert.AreEqual(1,deflections);Assert.AreEqual(20,own.Damage);
            Assert.IsFalse(physics.Visible(world.Enemies[0].Position,world.Player.Position),"The firing position must also be occluded from the target");
        }
    }
}
