using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Unity;
using NoSpark.Renacimiento.Persistence;
using Object=UnityEngine.Object;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class SelectionRegressionTests : ReviewTestScope
    {
        [Test] public void ReceiverSelectionKeepsRangeAndCoverConstraints()
        {var p=new TestPhysics{UseCart=true};var w=new CombatWorld(p,null,false,NeedleKind.Thrown,PulseForm.Original,new V(-2,-1.9f));Assert.IsTrue(w.CanSelect(w.Cart));p.Walls.Add(new Influence(new V(-1.5f,-1.9f),V.right,.3f,3));Assert.IsFalse(w.CanSelect(w.Cart));p.Walls.Clear();w.Player.Position=new V(-8,-1.9f);Assert.IsFalse(w.CanSelect(w.Cart));}
        [UnityTest] public IEnumerator CartSelectionUsesEndpointWithoutIgnoringInterveningWalls()
        {
            R01Host.FixtureOverride=Path.Combine(FixtureRepository.AllowedRoot,"selection",Guid.NewGuid().ToString("N"));EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);yield return new EnterPlayMode(false);
            var h=Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"missing host");h.enabled=false;h.Session.SetPaused(false);Assert.IsTrue(h.Session.Travel(StableIds.Encounter));var c=h.Session.Combat;c.Player.Position=new V(-2,-1.9f);
            GameObject blocker=null;
            try{
                Assert.IsTrue(c.CanSelect(c.Cart));Assert.IsTrue(c.Request(CommandKind.Transfer,"Carro"));c.Heart.Step(.25f);Assert.IsTrue(c.Request(CommandKind.Order));c.Step(.02f,default);Assert.Greater(c.Cart.Position,0);
                c.Request(CommandKind.Recover);c.Heart.Step(.25f);c.Heart.Step(2);Assert.IsFalse(c.Cart.Busy);
                blocker=new GameObject("Selection regression cover");blocker.transform.position=new Vector3(-1,-1.9f,0);blocker.AddComponent<SolidTag>();blocker.AddComponent<BoxCollider2D>().size=new Vector2(.3f,3);Physics2D.SyncTransforms();Assert.IsFalse(c.CanSelect(c.Cart));Assert.IsFalse(c.Request(CommandKind.Transfer,"Carro"));
                Object.DestroyImmediate(blocker);blocker=null;Physics2D.SyncTransforms();Assert.IsTrue(c.CanSelect(c.Cart));c.Player.Position=c.CartPosition+new V(0,.9f);Assert.IsTrue(c.Request(CommandKind.Transfer,"Carro"));c.Heart.Step(.25f);Assert.IsTrue(c.Request(CommandKind.Order));c.Step(.02f,default);Assert.AreEqual(WorkPhase.Blocked,c.Cart.Phase);
            }finally{if(blocker)Object.DestroyImmediate(blocker);R01Host.FixtureOverride=null;}
            yield return new ExitPlayMode();
        }
    }
}
