using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    // Integrated FrameInput sequences, live UnityPhysics. No position/health writes or parked-machine shortcuts.
    public sealed class DespertarIntegrationTests : ReviewTestScope
    {
        [UnityTest] public IEnumerator BothRoomsCloseWithoutLoan()=>Run(NeedleKind.Close,"none");
        [UnityTest] public IEnumerator BothRoomsThrownWithoutLoan()=>Run(NeedleKind.Thrown,"none");
        [UnityTest] public IEnumerator BellowsControlsAndRecoveryReturnsPulse()=>Run(NeedleKind.Thrown,"bellows");
        [UnityTest] public IEnumerator CartMovesFromInitialRailAndRecoveryParksCover()=>Run(NeedleKind.Thrown,"cart");
        static Combatant Target(CombatWorld w){Combatant target=null;float best=float.MaxValue;foreach(var e in w.Enemies)if(e.Alive){float score=V.Distance(w.Player.Position,e.Position)+(e.Shooter?5:0);if(score<best){best=score;target=e;}}return target;}
        static void Step(GameSession s,FrameInput input){s.Step(.02f,input);Assert.IsFalse(s.Defeated,"Driver defeated in "+s.State.Temporary.Space);}
        static void Wait(GameSession s,float seconds){for(int i=0;i<seconds/.02f;i++)Step(s,default);}
        static void Move(GameSession s,V goal)
        {
            int budget=1000;while(V.Distance(s.Combat.Player.Position,goal)>.12f&&budget-->0)Step(s,new FrameInput{Move=(goal-s.Combat.Player.Position).normalized,Aim=(goal-s.Combat.Player.Position).normalized});
            Assert.Greater(budget,0,"Waypoint blocked "+goal.x+","+goal.y);
        }
        static void Fight(GameSession s,NeedleKind kind)
        {
            int budget=9000;V last=s.Combat.Player.Position;float stuck=0,escape=0;V escapeDirection=V.zero;
            while(!s.Combat.Completed&&budget-->0){
                var w=s.Combat;var e=Target(w);V delta=e.Position-w.Player.Position,toward=delta.normalized;float desired=kind==NeedleKind.Close?.9f:3.2f;
                V move=delta.magnitude>desired?toward:delta.magnitude<desired-.3f?-toward:V.zero;bool danger=false;
                foreach(var enemy in w.Enemies)if(enemy.Alive){
                    if(enemy.Role==EnemyRole.Marker&&enemy.AttackState==1&&V.Distance(enemy.AttackPoint,w.Player.Position)<1.6f){move=(w.Player.Position-enemy.AttackPoint).sqrMagnitude>.01f?(w.Player.Position-enemy.AttackPoint).normalized:V.Perpendicular(toward);danger=enemy.AttackRemaining<.3f;}
                    else if(enemy.AttackState==1&&enemy.AttackRemaining<.3f&&V.Distance(enemy.Position,w.Player.Position)<(enemy.Shooter||enemy.Role==EnemyRole.Rusher?8:2)){danger=true;move=V.Perpendicular(enemy.Aim);}
                }
                V pos=w.Player.Position;
                if(e.Shooter&&pos.x<4.1f&&delta.magnitude>1.5f&&pos.y>1.6f){V waypoint=pos.x<2.1f?new V(2.2f,.8f):new V(pos.x,.8f);move=(waypoint-pos).normalized;}
                var obstruction=Physics2D.Linecast(UnityPhysics.ToUnity(pos),UnityPhysics.ToUnity(e.Position));
                if(escape<=0&&(stuck>.15f||(delta.magnitude<=desired+.2f&&obstruction.collider&&obstruction.collider.GetComponent<SolidTag>()))){escape=.65f;escapeDirection=V.Perpendicular(toward);if(pos.y>2.5f)escapeDirection=-escapeDirection;}
                if(escape>0){move=escapeDirection;escape-=.02f;}
                if(pos.y>3.7f&&move.y>0)move=new V(move.x,-1);if(pos.y< -3.7f&&move.y<0)move=new V(move.x,1);if(pos.x>8.7f&&move.x>0)move=new V(-1,move.y);if(pos.x< -8.7f&&move.x<0)move=new V(1,move.y);
                Step(s,new FrameInput{Move=move,Aim=toward,Fire=true,Dodge=danger});
                stuck=V.Distance(last,w.Player.Position)<.005f&&move.sqrMagnitude>.1f?stuck+.02f:0;last=w.Player.Position;
            }
            Assert.IsTrue(s.Combat.Completed,"Driver could not resolve "+s.State.Temporary.Space+" at "+s.Combat.Player.Position.x+","+s.Combat.Player.Position.y+"; targets "+string.Join(";",s.Combat.Enemies.ConvertAll(e=>e.Id+":"+e.Health+"@"+e.Position.x+","+e.Position.y)));Wait(s,2.1f);
        }
        static void Capture(R01Host h,string file)
        {
            h.SendMessage("Paint");h.Presentation.Tick(0);var rt=new RenderTexture(1280,720,24);var old=RenderTexture.active;var target=h.View.targetTexture;var t=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try{h.View.targetTexture=rt;h.View.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1280,720),0,0);t.Apply();File.WriteAllBytes(file,t.EncodeToPNG());}
            finally{h.View.targetTexture=target;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
        }
        static IEnumerator Run(NeedleKind kind,string strategy)
        {
            bool previous=SessionState.GetBool("NoSpark.Despertar.Enabled",false);SessionState.SetBool("NoSpark.Despertar.Enabled",true);
            string output="D:/Unity/OperacionDespertar/D02/evidencias/"+strategy+"-"+kind+"-"+Guid.NewGuid().ToString("N");Directory.CreateDirectory(output);
            EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=Path.Combine(FixtureRepository.AllowedRoot,"despertar-sequence");
            try{
                yield return new EnterPlayMode(false);var h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"Host missing");h.enabled=false;var s=h.Session;s.SetPaused(false);Assert.IsTrue(s.Despertar);Assert.IsTrue(s.Select(kind,PulseForm.Original));
                var counts=new Dictionary<string,int>();s.Changed+=f=>{if(!counts.ContainsKey(f.Kind))counts[f.Kind]=0;counts[f.Kind]++;};
                Assert.IsTrue(s.Travel(StableIds.Encounter));h.SendMessage("Rebuild");Capture(h,output+"/entrada.png");
                if(strategy=="cart"){
                    Move(s,new V(-1,1.5f));Step(s,new FrameInput{Transfer=true,Receiver="Carro"});Wait(s,.26f);Step(s,new FrameInput{Order=true});
                    int budget=200;while(s.Combat.Cart.Position<.85f&&budget-->0)Step(s,default);
                    Assert.Greater(s.Combat.Cart.Position,.8f,"Cart must actually travel from its initial station");Assert.Less(s.Combat.Cart.Position,1);
                    Step(s,new FrameInput{Recover=true});Wait(s,.26f);float parked=s.Combat.Cart.Position;
                    Wait(s,2.8f);Assert.AreEqual(parked,s.Combat.Cart.Position);Assert.IsTrue(counts.ContainsKey("cart.cover"),"No actual projectile intercepted by cart");
                    var closer=Target(s.Combat);Step(s,new FrameInput{Aim=closer.Position-s.Combat.Player.Position,Pulse=true});
                    Assert.IsTrue(counts.ContainsKey("pulse.affected"),"Recovered pulse must create room against a live threat");Capture(h,output+"/carro-recuperado.png");
                }
                Fight(s,kind);Assert.IsTrue(s.RestoreService());Assert.IsTrue(s.Travel(StableIds.Beyond));Assert.IsTrue(s.Travel(WorldGraph.Regulator));h.SendMessage("Rebuild");Capture(h,output+"/ventilacion.png");
                if(strategy=="bellows"){
                    Move(s,new V(-3.3f,1.25f));Step(s,new FrameInput{Transfer=true,Receiver="Fuelle"});Wait(s,.26f);Step(s,new FrameInput{Order=true});
                    Move(s,new V(-3.3f,-.7f));Wait(s,.5f);Assert.IsTrue(counts.ContainsKey("bellows.displaced"));Capture(h,output+"/fuelle-trabajando.png");
                    Step(s,new FrameInput{Recover=true});Assert.IsFalse(s.Combat.Bellows.Busy);Wait(s,2.1f);Assert.IsTrue(s.Combat.Heart.PulseReady);
                    // A recovered pulse remains a real available action; gain and cancellation are both observed.
                    Step(s,new FrameInput{Aim=Target(s.Combat).Position-s.Combat.Player.Position,Pulse=true});Assert.IsTrue(counts.ContainsKey("pulse.accepted"));
                }
                Fight(s,kind);Capture(h,output+"/ventilacion-resuelta.png");
                if(strategy=="none")Assert.IsFalse(counts.ContainsKey("transfer.accepted"));
                File.WriteAllText(output+"/resultado.json","{\"strategy\":\""+strategy+"\",\"needle\":\""+kind+"\",\"integrity\":"+s.Combat.Integrity.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"completedBoth\":true,\"fixture\":\""+h.FixturePath.Replace("\\","/")+"\",\"telemetry\":\""+h.EvidencePath.Replace("\\","/")+"\",\"mode\":\"integrated FrameInput with UnityPhysics, not physical/human input\"}");
                h.ReleaseForReview();Assert.IsTrue(h.ResourcesReleased);yield return new ExitPlayMode();
            }finally{SessionState.SetBool("NoSpark.Despertar.Enabled",previous);R01Host.FixtureOverride=null;}
        }
    }
}
