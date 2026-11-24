using System;
using System.Collections.Generic;
using NUnit.Framework;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    internal sealed class TestPhysics:IWorldPhysics
    {
        public readonly List<Influence> Walls=new List<Influence>();V cart=new V(0,-1.9f),size=new V(.65f,1.6f);public bool UseCart;
        public V Move(V p,float r,V d){var hit=SolidEntry(p,p+d,r);return hit.HasValue?p+d*N.Max(0,hit.Value-.01f/N.Max(.01f,d.magnitude)):p+d;}
        public float? SolidEntry(V from,V to,float r){float best=2;foreach(var w in Walls){var f=w.Entry(from,to,r);if(f.HasValue)best=N.Min(best,f.Value);}if(UseCart){var w=new Influence(cart-new V(size.x*.5f,0),V.right,size.x,size.y);var f=w.Entry(from,to,r);if(f.HasValue)best=N.Min(best,f.Value);}return best<=1?best:(float?)null;}
        public bool Visible(V f,V t)=>!SolidEntry(f,t,.01f).HasValue;
        public bool ReceiverVisible(V f,V t,bool cartTarget){bool previous=UseCart;if(cartTarget)UseCart=false;try{return Visible(f,t);}finally{UseCart=previous;}}
        public void SetCart(V p,V s){cart=p;size=s;}
    }
    // Controlled encounter contracts; these fixtures do not validate player preference.
    public sealed class TacticalEncounterTests : ReviewTestScope
    {
        [Test] public void VariantWindInterruptsAndRecoveryStopsItUnderRuleA()
        {
            var w=new CombatWorld(new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-3,1.25f),true);
            var e=w.Enemies[0];w.BeginAttack(e,new V(-1,0));
            Assert.IsTrue(w.Request(CommandKind.Transfer,"Fuelle"));w.Heart.Step(.25f);
            Assert.IsTrue(w.Request(CommandKind.Order));Assert.IsFalse(w.Request(CommandKind.Pulse));
            w.Bellows.Step(.35f);float before=e.Position.x;w.Step(.01f,default);
            Assert.AreEqual(0,e.AttackState);Assert.Greater(e.Position.x,before);Assert.AreEqual(56,e.Health);
            Assert.IsTrue(w.Request(CommandKind.Recover));Assert.IsFalse(w.Bellows.Busy);
            w.Heart.Step(.25f);Assert.IsFalse(w.Request(CommandKind.Pulse));w.Heart.Step(2);
            Assert.IsTrue(w.Request(CommandKind.Pulse));w.Close();
        }
        [Test] public void VariantCartCanParkAcrossUpperShotAndRecoverWithoutReversing()
        {
            var p=new TestPhysics{UseCart=true};var w=new CombatWorld(p,null,false,NeedleKind.Close,PulseForm.Original,new V(-1,1.25f),true);
            Assert.IsTrue(p.Visible(w.Player.Position,w.Enemies[1].Position));
            Assert.IsTrue(w.Request(CommandKind.Transfer,"Carro"));w.Heart.Step(.25f);Assert.IsTrue(w.Request(CommandKind.Order));
            w.Cart.Step(CartWork.TravelTime,(_,__)=>true);p.SetCart(w.CartPosition,w.CartSize);
            Assert.IsFalse(p.Visible(w.Player.Position,w.Enemies[1].Position));Assert.IsTrue(w.Request(CommandKind.Recover));
            float parked=w.Cart.Position;w.Cart.Step(.5f,(_,__)=>true);Assert.AreEqual(parked,w.Cart.Position);
            var shot=w.Spawn(w.Enemies[1].Position,new V(-1,0),100f/32,14,10,Team.Enemy,false);w.TickProjectile(shot,2);
            Assert.IsFalse(shot.Active);Assert.AreEqual(100,w.Integrity.Value);w.Close();
        }
        [Test] public void VariantSessionPersistsCompletionButNeverSelectionOrTemporaryHeart()
        {
            string path=System.IO.Path.Combine(NoSpark.Renacimiento.Persistence.FixtureRepository.AllowedRoot,"id01");
            using(var s=new GameSession(new TestPhysics(),new NoSpark.Renacimiento.Persistence.FixtureRepository(path),true)){
                Assert.IsTrue(s.Travel(StableIds.Encounter));Assert.AreEqual(3,s.Combat.Enemies.Count);
                foreach(var e in s.Combat.Enemies)s.Combat.DamageEnemy(e,1000);s.Step(.02f,default);
                Assert.IsTrue(s.RestoreService());Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Regulator));
                Assert.AreEqual(2,s.Combat.Enemies.Count,"Ventilation remains original");
                Assert.IsTrue(s.Combat.Request(CommandKind.Transfer,"Fuelle"));
            }
            using(var s=new GameSession(new TestPhysics(),new NoSpark.Renacimiento.Persistence.FixtureRepository(path))){
                Assert.IsFalse(s.TacticalEntrance);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);
                Assert.AreEqual(2,s.Combat.Enemies.Count);Assert.IsTrue(s.Travel(StableIds.Beyond)==false,"Unresolved ventilation still blocks travel");
                Assert.IsTrue(WorldGraph.Has(s.State.ClearedSpaces,StableIds.Encounter));
            }
        }
    }
    public sealed class TacticalRuntimeTests : ReviewTestScope
    {
        [UnityTest] public IEnumerator OriginalCloseWithoutLoan()=>Run(false,NeedleKind.Close);
        [UnityTest] public IEnumerator OriginalThrownWithoutLoan()=>Run(false,NeedleKind.Thrown);
        [UnityTest] public IEnumerator VariantCloseWithoutLoan()=>Run(true,NeedleKind.Close);
        [UnityTest] public IEnumerator VariantThrownWithoutLoan()=>Run(true,NeedleKind.Thrown);
        static void Capture(R01Host h,string path)
        {
            h.SendMessage("Paint");h.Presentation.Tick(0);
            var rt=new RenderTexture(1280,720,24);var old=RenderTexture.active;var target=h.View.targetTexture;
            var image=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try{h.View.targetTexture=rt;h.View.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());}
            finally{h.View.targetTexture=target;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(image);}
        }
        static IEnumerator Run(bool variant,NeedleKind kind)
        {
            bool previous=SessionState.GetBool("NoSpark.IteracionDiseno01.Tactical",false);
            string output="D:/Unity/IteracionDiseno01/evidencias/"+(variant?"variante":"original")+"-"+kind+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            SessionState.SetBool("NoSpark.IteracionDiseno01.Tactical",variant);
            R01Host.FixtureOverride=Path.Combine(FixtureRepository.AllowedRoot,"id01-bot");
            EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);
            try{
                yield return new EnterPlayMode(false);
                var h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"No host");h.enabled=false;
                var s=h.Session;s.SetPaused(false);Assert.IsTrue(s.Select(kind,PulseForm.Original));Assert.IsTrue(s.Travel(StableIds.Encounter));
                Assert.AreEqual(variant,s.TacticalEntrance);Assert.AreEqual(variant?3:2,s.Combat.Enemies.Count);
                Assert.AreEqual(1,UnityEngine.Object.FindObjectsByType<R01Host>().Length);Assert.IsFalse(R01Host.HistoricalPresent());
                h.SendMessage("Rebuild");Capture(h,output+"/inicio.png");
                int loans=0,pulses=0,damage=0;float dealt=0;string telemetry=h.EvidencePath;
                s.Changed+=f=>{if(f.Kind=="transfer.accepted")loans++;if(f.Kind=="pulse.accepted")pulses++;if(f.Kind=="player.damage"){damage++;dealt+=f.Amount;}};
                int steps=0;V last=s.Combat.Player.Position;float stuck=0;
                while(!s.Combat.Completed&&!s.Defeated&&steps++<9000){
                    var w=s.Combat;Combatant target=null;float best=float.MaxValue;
                    foreach(var e in w.Enemies)if(e.Alive){float score=V.Distance(w.Player.Position,e.Position)+(e.Shooter?5:0);if(score<best){best=score;target=e;}}
                    V delta=target.Position-w.Player.Position;float distance=delta.magnitude;V toward=delta.normalized;
                    float desired=kind==NeedleKind.Close?.95f:3.2f;
                    V move=distance>desired?toward:distance<desired-.3f?-toward:V.zero;
                    bool danger=false;foreach(var e in w.Enemies)if(e.Alive&&e.AttackState==1&&e.AttackRemaining<.3f&&V.Distance(e.Position,w.Player.Position)<(e.Shooter?8:2))danger=true;
                    // Test driver waypoint around the existing northern cover, shared by A/B.
                    var location=w.Player.Position;
                    if(target.Shooter&&location.x<4.1f&&distance>1.5f){
                        V waypoint=location.x<2.1f?new V(2.2f,.8f):location.y>1.4f?new V(location.x,.8f):new V(4.2f,.8f);
                        move=(waypoint-location).normalized;
                    }
                    if(danger)move=V.Perpendicular(toward);
                    if(stuck>.2f)move=V.Rotate(toward,90);
                    // Keep an open escape from arena bounds; no position assignment or invulnerability.
                    var pos=w.Player.Position;if(pos.y>3.8f&&move.y>0)move=new V(move.x,-1);if(pos.y< -3.8f&&move.y<0)move=new V(move.x,1);
                    if(pos.x>8.7f&&move.x>0)move=new V(-1,move.y);if(pos.x< -8.7f&&move.x<0)move=new V(1,move.y);
                    s.Step(.02f,new FrameInput{Move=move,Aim=toward,Fire=true,Dodge=danger});
                    stuck=V.Distance(last,w.Player.Position)<.005f&&move.sqrMagnitude>.1f?stuck+.02f:0;last=w.Player.Position;
                    if(steps==500)Capture(h,output+"/combate.png");
                    if(steps%200==0){h.SendMessage("Paint");h.Presentation.Tick(.02f);yield return null;}
                }
                Capture(h,output+"/final.png");
                File.WriteAllText(output+"/resultado.json","{\"variant\":"+variant.ToString().ToLowerInvariant()+",\"needle\":\""+kind+"\",\"completed\":"+s.Combat.Completed.ToString().ToLowerInvariant()+",\"defeated\":"+s.Defeated.ToString().ToLowerInvariant()+",\"steps\":"+steps+",\"loans\":"+loans+",\"pulses\":"+pulses+",\"damageEvents\":"+damage+",\"damage\":"+dealt.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"integrity\":"+s.Combat.Integrity.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"telemetry\":\""+telemetry.Replace("\\","/")+"\",\"evidence\":\"automated Session.Step with live UnityPhysics; not human gameplay\"}");
                Assert.AreEqual(0,loans);Assert.AreEqual(HeartLocation.Frame,s.Combat.Heart.Location);Assert.IsTrue(s.Combat.Completed,"Bot did not complete; see "+output);
                Assert.IsTrue(WorldGraph.Has(s.State.ClearedSpaces,StableIds.Encounter));
                h.ReleaseForReview();Assert.IsTrue(h.ResourcesReleased);Assert.IsFalse(h.Input.Map.enabled);
                yield return new ExitPlayMode();
            }finally{SessionState.SetBool("NoSpark.IteracionDiseno01.Tactical",previous);R01Host.FixtureOverride=null;}
        }
    }
    public sealed class DomainTests
    {
        static CombatWorld World(TestPhysics p=null)=>new CombatWorld(p??new TestPhysics(),null,false,NeedleKind.Thrown,PulseForm.Original,new V(-5.7f,0));
        [Test] public void HeartTransitRecoveryCancelsReservedAndWork()
        {var h=new HeartAuthority();var b=new BellowsWork();Assert.IsTrue(h.Transfer(b,true));Assert.IsFalse(h.TryPulse(null));Assert.IsFalse(h.Order(null));Assert.IsTrue(h.Recover());h.Step(.25f);Assert.AreEqual(HeartLocation.Frame,h.Location);Assert.IsNull(h.Reserved);h.Transfer(b,true);h.Step(.25f);Assert.IsTrue(h.Order(null));Assert.IsTrue(b.Busy);h.Recover();Assert.IsFalse(b.Busy);h.Step(.25f);Assert.Greater(h.Cooldown,0);}
        [Test] public void SingleCooldownRuleAAndInvalidReceiverReturn()
        {var h=new HeartAuthority();var b=new BellowsWork();h.Transfer(b,true);h.Step(.25f);Assert.IsTrue(h.Order(null));h.Step(2);Assert.IsFalse(h.TryPulse(null));Assert.AreEqual(0,h.Cooldown);b.Available=false;h.Step(0);Assert.AreEqual(HeartLocation.ToFrame,h.Location);h.Step(.25f);Assert.IsTrue(h.TryPulse(null));Assert.AreEqual(2,h.Cooldown);Assert.IsFalse(h.Order(null));}
        [Test] public void RecoverWinsTransferOrderAndPulseInOneFrame()
        {var w=World();w.Player.Position=w.BellowsPosition-new V(1,0);w.Heart.Transfer(w.Bellows,true);w.Heart.Step(.25f);w.Step(.02f,new FrameInput{Recover=true,Transfer=true,Order=true,Pulse=true,Receiver="Carro"});Assert.AreEqual(HeartLocation.ToFrame,w.Heart.Location);Assert.AreEqual(0,w.Heart.Cooldown);Assert.IsFalse(w.Cart.Busy);}
        [Test] public void PausedHeartAndInvalidTimes()
        {var h=new HeartAuthority();h.TryPulse(null);h.Step(1,true);Assert.AreEqual(2,h.Cooldown);Assert.Throws<ArgumentOutOfRangeException>(()=>h.Step(float.NaN));Assert.Throws<ArgumentOutOfRangeException>(()=>World().Step(-1,default));}
        [TestCase(NeedleKind.Close,.5f,1.2f,14f)][TestCase(NeedleKind.Thrown,.7f,4.5f,20f)]
        public void NeedleCycleBoundaryAndNoQueuedRestart(NeedleKind kind,float cycle,float range,float damage)
        {var n=new NeedleCycle(kind);int starts=0,impacts=0;n.Step(cycle,true,true,()=>starts++,()=>impacts++);Assert.AreEqual(NeedlePhase.Ready,n.Phase);Assert.AreEqual(1,starts);Assert.GreaterOrEqual(impacts,1);Assert.AreEqual(range,NeedleTuning.Range(kind));Assert.AreEqual(damage,NeedleTuning.Damage(kind));n.Step(.1f,true,false,()=>starts++,null);Assert.AreEqual(1,starts);}
        [Test] public void CloseHitsMultipleOnceAndRespectsOcclusion()
        {var p=new TestPhysics();var w=World(p);w.Select(NeedleKind.Close,PulseForm.Original);w.Player.Position=V.zero;w.Enemies[0].Position=new V(.8f,.2f);w.Enemies[1].Position=new V(.8f,-.2f);foreach(var e in w.Enemies)e.Recovery=100;w.Step(.12f,new FrameInput{Fire=true,Aim=V.right});Assert.AreEqual(42,w.Enemies[0].Health);Assert.AreEqual(34,w.Enemies[1].Health);w.Step(.07f,default);Assert.AreEqual(42,w.Enemies[0].Health);p.Walls.Add(new Influence(new V(.3f,0),V.right,.1f,3));Assert.IsFalse(p.Visible(V.zero,w.Enemies[0].Position));}
        [Test] public void ThrownFirstTargetAndOwnSlotSurvivesNeutrality()
        {var w=World();w.Enemies[0].Position=new V(1,0);w.Enemies[1].Position=new V(2,0);var s=w.Spawn(V.zero,V.right,13.125f,4.5f,20,Team.Player,true);Assert.Throws<InvalidOperationException>(()=>w.Spawn(V.zero,V.right,1,1,1,Team.Player,true));w.TickProjectile(s,.2f);Assert.IsFalse(s.Active);Assert.AreEqual(36,w.Enemies[0].Health);Assert.AreEqual(48,w.Enemies[1].Health);var t=w.Spawn(new V(-4,0),V.right,1,4,20,Team.Player,true);t.Deflect(new Influence(new V(-4,0),V.right,1,1));Assert.IsTrue(w.OwnProjectileActive);Assert.AreEqual(Team.Neutral,t.Team);}
        [TestCase(PulseForm.Original)][TestCase(PulseForm.Fan)][TestCase(PulseForm.Wedge)]
        public void PulseInterruptsWithoutDamageAndKeepsCooldown(PulseForm form)
        {var w=World();w.Player.Position=V.zero;w.Select(NeedleKind.Thrown,form);var e=w.Enemies[0];e.Position=new V(1,0);w.BeginAttack(e,new V(-1,0));float hp=e.Health;Assert.IsTrue(w.Request(CommandKind.Pulse));Assert.AreEqual(hp,e.Health);Assert.AreEqual(0,e.AttackState);Assert.Greater(e.Position.x,1);Assert.AreEqual(2,w.Heart.Cooldown);Assert.IsFalse(w.Request(CommandKind.Pulse));}
        [Test] public void PulseGeometriesHaveDifferentAngularReachAndContinuousEntry()
        {Assert.IsTrue(Influence.Pulse(PulseForm.Fan,V.zero,V.right).Contains(new V(1.2f,1.2f),11f/32));Assert.IsFalse(Influence.Pulse(PulseForm.Wedge,V.zero,V.right).Contains(new V(1.2f,1.2f),11f/32));var z=Influence.Pulse(PulseForm.Wedge,V.zero,V.right);Assert.IsTrue(z.Contains(new V(2.7f,0)));Assert.IsFalse(z.Contains(new V(3.1f,0)));Assert.IsTrue(z.Entry(new V(4,0),new V(-1,0),.055f).HasValue);}
        [Test] public void CoverOccludesPulseAndProjectileSolidWinsTie()
        {var p=new TestPhysics();p.Walls.Add(new Influence(new V(.4f,0),V.right,.2f,4));var w=World(p);w.Player.Position=V.zero;w.Enemies[0].Position=new V(1,0);w.BeginAttack(w.Enemies[0],new V(-1,0));w.Request(CommandKind.Pulse);Assert.AreEqual(1,w.Enemies[0].AttackState);var s=w.Spawn(new V(1,0),new V(-1,0),10,5,10,Team.Enemy,false);w.TickProjectile(s,.2f);Assert.IsFalse(s.Deflected);Assert.IsFalse(s.Active);Assert.AreEqual(100,w.Integrity.Value);}
        [Test] public void NeutralGracePersistsAfterPulseExpiresThenCanHitEitherFaction()
        {var w=World();w.Player.Position=V.zero;foreach(var e in w.Enemies)e.Position=new V(8,4);var z=new Influence(new V(-.3f,0),V.right,2.05f,1.7f);var s=w.Spawn(V.zero,V.right,10,8,10,Team.Enemy,false);Assert.IsTrue(s.Deflect(z));Assert.IsFalse(s.Deflect(new Influence(new V(9,0),V.right,1,1)));w.TickProjectile(s,.1f);Assert.IsTrue(s.Active);Assert.AreEqual(100,w.Integrity.Value);w.Enemies[0].Position=new V(2.5f,0);w.TickProjectile(s,.2f);Assert.IsFalse(s.Active);Assert.AreEqual(46,w.Enemies[0].Health);var t=w.Spawn(new V(-2,0),V.right,10,8,10,Team.Player,false);t.Deflect(new Influence(new V(-2.5f,0),V.right,.1f,.2f));w.TickProjectile(t,.3f);Assert.AreEqual(90,w.Integrity.Value);}
        [Test] public void BellowsTimingAndCartBlocksWithoutReversal()
        {var b=new BellowsWork();b.Begin();Assert.AreEqual(.15f,b.Step(.5f),1e-5f);Assert.AreEqual(WorkPhase.Working,b.Phase);b.Cancel();Assert.AreEqual(WorkPhase.Ready,b.Phase);var c=new CartWork();c.Begin();c.Step(.5f,(_,__)=>false);Assert.AreEqual(WorkPhase.Blocked,c.Phase);Assert.AreEqual(0,c.Position);Assert.AreEqual(1,c.Destination);c.Step(2.5f,(_,__)=>true);Assert.AreEqual(1,c.Position);Assert.AreEqual(0,c.Destination);}
        [Test] public void CartActualBodyBlockingAndTransferCancellation()
        {var w=World();w.Player.Position=w.RailA+new V(0,.9f);w.Heart.Transfer(w.Cart,true);w.Heart.Step(.25f);w.Heart.Order(null);w.Step(.2f,default);Assert.AreEqual(WorkPhase.Blocked,w.Cart.Phase);w.Request(CommandKind.Recover);Assert.IsFalse(w.Cart.Busy);}
        [Test] public void WindInterruptsAndMovesWithoutDealingDamage()
        {var w=World();var e=w.Enemies[0];e.Position=w.BellowsPosition+new V(1,0);w.Player.Position=new V(-6,-3);w.BeginAttack(e,new V(-1,0));w.Heart.Transfer(w.Bellows,true);w.Heart.Step(.25f);w.Heart.Order(null);w.Bellows.Step(.35f);w.Step(.01f,default);Assert.AreEqual(0,e.AttackState);Assert.Greater(e.Position.x,w.BellowsPosition.x+1);Assert.AreEqual(56,e.Health);}
        [Test] public void IntegrityProtectionDashAndMovementContracts()
        {var w=World();w.Player.Position=new V(-6,-3);w.Step(.02f,new FrameInput{Move=V.right,Aim=V.right});Assert.AreEqual(-6+150f/32*.02f,w.Player.Position.x,1e-4);w.Step(.02f,new FrameInput{Move=V.right,Dodge=true});w.DamagePlayer(10);Assert.AreEqual(100,w.Integrity.Value);var i=new Integrity();Assert.IsTrue(i.Damage(1000));Assert.AreEqual(75,i.Value);Assert.IsFalse(i.Damage(10));i.Step(.65f);Assert.IsTrue(i.Damage(10));Assert.AreEqual(65,i.Value);}
    }
}
