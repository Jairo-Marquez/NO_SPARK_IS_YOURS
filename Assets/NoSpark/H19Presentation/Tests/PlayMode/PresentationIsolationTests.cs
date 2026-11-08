using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.StageA;
using NoSpark.H19Presentation;

namespace NoSpark.H19PresentationTests
{
    public sealed class PresentationIsolationTests
    {
        [Test] public void MissingArtRemainsOptional()
        {
            Assert.IsNull(H19Resources.Sprite("missing_h19_test_asset"));
        }
        [UnityTest] public IEnumerator PresetsNeverCreatePhysicsOrMoveParent()
        {
            var parent=new GameObject("test-parent");parent.transform.position=new Vector3(2,3,0);
            bool old=ReadableUI.ReduceFlashes;ReadableUI.ReduceFlashes=false;
            try
            {
                foreach(VisualMotion style in Enum.GetValues(typeof(VisualMotion)))
                {
                    var preset=Resources.Load<H19VisualPreset>("NoSpark/H19Presentation/Presets/"+style);
                    Assert.IsNotNull(preset,style.ToString());
                    var instance=preset.Attach(parent.transform);Assert.IsNotNull(instance);
                    yield return null;
                    Assert.AreEqual(new Vector3(2,3,0),parent.transform.position);
                    Assert.IsEmpty(parent.GetComponentsInChildren<Collider2D>());
                    Assert.IsEmpty(parent.GetComponentsInChildren<Rigidbody2D>());
                    UnityEngine.Object.Destroy(instance.gameObject);
                    yield return null;
                }
            }
            finally { ReadableUI.ReduceFlashes=old;UnityEngine.Object.Destroy(parent); }
        }
        [UnityTest] public IEnumerator DisableRestoresVisualPose()
        {
            var go=new GameObject("test-visual");go.transform.localPosition=new Vector3(1,2,0);
            var renderer=go.AddComponent<SpriteRenderer>();renderer.color=new Color(.3f,.4f,.5f,.7f);
            var motion=go.AddComponent<H19Motion>();motion.Play(VisualMotion.DamageSettle);
            yield return null;
            motion.enabled=false;
            Assert.AreEqual(new Vector3(1,2,0),go.transform.localPosition);
            Assert.AreEqual(new Color(.3f,.4f,.5f,.7f),renderer.color);
            UnityEngine.Object.Destroy(go);
        }
        [Test] public void ActorBindingDoesNotDuplicateOrAddPhysics()
        {
            var go=new GameObject("test-actor");
            try
            {
                var actor=go.AddComponent<EnemyActor>();actor.kind=EnemyKind.Podador;
                var rigidbodies=go.GetComponentsInChildren<Rigidbody2D>().Length;
                var colliders=go.GetComponentsInChildren<Collider2D>().Length;
                var view=go.AddComponent<H19ActorView>();view.Bind(null,actor);
                int children=go.transform.childCount;view.Bind(null,actor);
                Assert.AreEqual(children,go.transform.childCount);
                Assert.AreEqual(rigidbodies,go.GetComponentsInChildren<Rigidbody2D>().Length);
                Assert.AreEqual(colliders,go.GetComponentsInChildren<Collider2D>().Length);
            }
            finally { UnityEngine.Object.DestroyImmediate(go); }
        }
    }
}
