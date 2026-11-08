using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.H20Presentation;
using NoSpark.H20Audio;
namespace NoSpark.H20PresentationTests
{
    public sealed class PresentationLayerTests
    {
        [UnityTest] public IEnumerator RepeatedContextKeepsOneOwnedRoot()
        {
            var parent=new GameObject("original");parent.transform.position=new Vector3(2,3,0);
            var host=new GameObject("host");var layers=host.AddComponent<H20LayerSet>();
            try
            {
                Assert.IsTrue(layers.SetContext(parent.transform,"vivero",null,false,false,false));
                var first=layers.VisualRoot;
                for(int i=0;i<20;i++)layers.SetContext(parent.transform,"vivero",null,false,false,false);
                yield return null;
                Assert.AreSame(first,layers.VisualRoot);
                Assert.AreEqual(1,parent.transform.childCount);
                Assert.AreEqual(new Vector3(2,3,0),parent.transform.position);
                Assert.IsEmpty(parent.GetComponentsInChildren<Collider2D>());
                Assert.IsEmpty(parent.GetComponentsInChildren<Rigidbody2D>());
            }
            finally {Object.Destroy(host);Object.Destroy(parent);}
        }
        [UnityTest] public IEnumerator MissingContextClearsVisualsAndNullParentIsSafe()
        {
            var parent=new GameObject("original");var host=new GameObject("host");var layers=host.AddComponent<H20LayerSet>();
            try
            {
                layers.SetContext(parent.transform,"refuge",null,false,false,false);
                Assert.IsFalse(layers.SetContext(parent.transform,"not-an-asset",null,false,false,false));
                Assert.IsFalse(layers.SetContext(null,"refuge",null,false,false,false));
                yield return null;yield return null;
                Assert.IsNull(layers.VisualRoot);Assert.AreEqual(0,parent.transform.childCount);
            }
            finally {Object.Destroy(host);Object.Destroy(parent);}
        }
        [UnityTest] public IEnumerator DisableRemovesOnlyOwnedChildren()
        {
            var parent=new GameObject("original");var native=new GameObject("native");native.transform.SetParent(parent.transform);
            var host=new GameObject("host");var layers=host.AddComponent<H20LayerSet>();
            try
            {
                layers.SetContext(parent.transform,"refuge",null,true,false,false);layers.enabled=false;
                yield return null;yield return null;
                Assert.AreEqual(1,parent.transform.childCount);Assert.IsTrue(native);
            }
            finally {Object.Destroy(host);Object.Destroy(parent);}
        }
        [Test] public void MuteControllerCreatesNoAudioOwner()
        {
            var host=new GameObject("H20 test");
            try
            {
                var control=host.AddComponent<H20AudioControl>();control.SetMuted(true);
                Assert.IsTrue(H20AudioControl.SessionMuted);control.SetMuted(false);
                Assert.IsFalse(H20AudioControl.SessionMuted);
                Assert.IsEmpty(host.GetComponentsInChildren<AudioSource>());
                Assert.IsEmpty(host.GetComponentsInChildren<AudioListener>());
            }
            finally {Object.DestroyImmediate(host);}
        }
    }
}
