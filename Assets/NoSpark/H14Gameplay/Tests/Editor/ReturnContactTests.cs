using System.Collections;
using NoSpark.Operation;
using NoSpark.StageA;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object=UnityEngine.Object;

namespace NoSpark.H14Gameplay.Tests
{
    public sealed class ReturnContactTests
    {
        [UnityTest]
        public IEnumerator RealReturnDealsExactlyTwelvePerLegAndIgnoresAnotherTargetAfterTheReturnContact()
        {
            yield return new EnterPlayMode();
            yield return CampaignTests.Load();
            var session=Object.FindAnyObjectByType<StageASession>();
            var owner=session.GetComponent<OperationDirector>();
            float previousScale=Time.timeScale;
            using(var temp=new CampaignTests.TestStore())
            {
                TravelForm form=null;
                try
                {
                    Time.timeScale=0;
                    var checkpoint=CampaignTests.Checkpoint(CampaignOperation.Reservoir);
                    checkpoint.profile.reservoirRestored=true;
                    checkpoint.run.session.room=8;
                    checkpoint.run.session.phase=(int)TrialPhase.Entry;
                    checkpoint.run.livingRoute.plan=0;
                    checkpoint.run.livingRoute.seed=1921;
                    checkpoint.run.reservoir.channel=WaterRoute.None;
                    var economy=new NoSpark.ViveroBeta.BetaState{ExtendedCatalog=true,FoundryUnlocked=true};
                    economy.ResolveOffer(false);checkpoint.run.economy=economy.Capture();
                    temp.Store.Write(checkpoint);
                    Assert.IsTrue(owner.UseStore(temp.Store));
                    Assert.IsTrue(owner.Resume());
                    Assert.IsTrue(owner.Continue());
                    session.ConfirmAndStart();
                    Assert.IsTrue(session.InCombat);
                    var first=session.Enemies[0];
                    var extra=session.Enemies[1];
                    var origin=new Vector2(-7,0);
                    session.Player.Teleport(new Vector2(-8.55f,0));
                    Move(first,new Vector2(-6.10f,0));
                    Move(extra,new Vector2(-8,2.7f));
                    var spec=AbilityCatalog.Shape(ShapeKind.Retorno);
                    form=new TravelForm(session,origin,Vector2.right,spec,
                        new HitInfo(session.NextExecution(),Team.Player,HitSource.Channel,spec.Damage,
                            EffectKind.Escarcha,0,ShapeKind.Retorno,origin:origin));

                    float start=first.Health,extraStart=extra.Health;
                    int contacts=0;
                    bool active=true;
                    void Step()
                    {
                        float before=first.Health;
                        active=form.Tick(.02f);
                        float damage=before-first.Health;
                        if(damage!=0){Assert.AreEqual(12f,damage);contacts++;}
                        Assert.AreEqual(extraStart,extra.Health,"El proyectil no debe consumir un tercer contacto.");
                    }

                    for(int step=0;step<8 && contacts==0;step++){Assert.IsTrue(active);Step();}
                    Assert.IsTrue(active);
                    Assert.AreEqual(1,contacts);
                    Assert.AreEqual(start-12,first.Health);
                    Assert.IsTrue(first.Frosted);
                    first.Status.Tick(.25f);
                    float frost=first.Status.FrostRemaining;

                    // The cast has completed its outbound step. No rendered frame or simulation tick
                    // runs between these assertions and placement of the target on the inbound path.
                    Move(first,new Vector2(-7.17f,0));
                    for(int step=0;step<8 && contacts==1;step++){Assert.IsTrue(active);Step();}
                    Assert.IsTrue(active);
                    Assert.AreEqual(2,contacts);
                    Assert.AreEqual(start-24,first.Health);
                    Assert.AreEqual(frost,first.Status.FrostRemaining,"El regreso causa daño base sin reaplicar Escarcha.");

                    // Leave the first collider in the path and place another farther along the same line.
                    Move(extra,new Vector2(-8.08f,0));
                    for(int step=0;step<24 && active;step++)Step();
                    Assert.IsFalse(active,"Retorno debe poder llegar a su dueña tras agotar su contacto.");
                    Assert.AreEqual(2,contacts);
                    Assert.AreEqual(start-24,first.Health);
                }
                finally
                {
                    form?.Stop();
                    Time.timeScale=previousScale;
                }
            }
            yield return new ExitPlayMode();
        }

        static void Move(EnemyActor enemy,Vector2 point)
        {
            enemy.GetComponent<Rigidbody2D>().position=point;
            Physics2D.SyncTransforms();
        }
    }
}
