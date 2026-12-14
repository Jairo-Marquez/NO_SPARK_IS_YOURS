using System;
using System.Collections;
using System.Reflection;
using NoSpark.Renacimiento.Unity;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class TeatroStreetTests:ReviewTestScope
    {
        [UnityTest]
        public IEnumerator BothLanesThroughTheatreToTrama()
        {
            string product=PlayerSettings.productName,version=PlayerSettings.bundleVersion;
            PlayerSettings.productName=FoundryExpeditionReview.RenacerR08CProduct;
            PlayerSettings.bundleVersion=FoundryExpeditionReview.RenacerOrientationVersion;
            try
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                yield return new EnterPlayMode(false);
                Assert.IsTrue(FoundryExpeditionReview.RenacerOrientationSelected);
                var camera=new GameObject("Prueba").AddComponent<Camera>();
                camera.gameObject.AddComponent<AudioListener>();
                var type=typeof(ExclusiveInput).Assembly.GetType("NoSpark.Renacimiento.Unity.RenacerPrologue",true);
                using var input=new ExclusiveInput();
                int done=0;
                var obj=Activator.CreateInstance(type,camera,input,null,false,(Action)(()=>done++),(Action)(()=>Assert.Fail()));
                FieldInfo Field(string name)=>type.GetField(name,BindingFlags.NonPublic|BindingFlags.Instance);
                object Read(string name)=>Field(name).GetValue(obj);
                void Call(string name)=>type.GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(obj,null);
                var step=(Action<float>)type.GetMethod("Step").CreateDelegate(typeof(Action<float>),obj);
                var update=(Action)type.GetMethod("Update").CreateDelegate(typeof(Action),obj);
                try
                {
                    Assert.AreEqual(0,Read("panel"));
                    Assert.AreEqual("Story",Read("stage").ToString());
                    Assert.AreEqual(5,((Texture2D[])Read("panels")).Length);
                    Assert.IsFalse((bool)Read("fallback"));
                    Assert.AreEqual(0,Read("shown"));
                    Assert.IsTrue((AudioClip)Read("theatreMusic"));
                    Assert.That(((AudioClip)Read("theatreMusic")).length,Is.EqualTo(30).Within(.05));
                    for(int i=0;i<3;i++){Field("beat").SetValue(obj,8f);update();}
                    var state=(RenacerEscape)Read("escape");
                    Assert.AreEqual("Escape",Read("stage").ToString());
                    for(int route=0;route<2;route++)
                    {
                        if(route==1)Call("ResetEscape");
                        Assert.AreEqual(0,state.Progress);
                        var walls=((Transform)Read("root")).GetComponentsInChildren<BoxCollider2D>();
                        Assert.IsFalse(Array.Find(walls,w=>w.transform.position.x==54).enabled,"El tercer derrumbe solo debe bloquear después del aviso.");
                        int stages=0;
                        for(int i=0;i<3300&&!state.Caught&&!state.Reached;i++)
                        {
                            float x=state.Position.x,y=0;
                            foreach(var w in walls)
                            {
                                var p=w.transform.position;
                                if(w.size.x>30||p.x<10||p.x>=221||p.x==143||p.x+w.size.x*.5f+.6f<=x||p.x-x>=11)continue;
                                y=p.y==0?(route==0?4.5f:-4.5f):p.y>0?-3.35f:3.35f;
                                break;
                            }
                            Field("move").SetValue(obj,new V(1,Mathf.Abs(y-state.Position.y)>.14f?Mathf.Sign(y-state.Position.y):0));
                            step(.02f);
                            stages|=1<<state.Phase;
                        }
                        Debug.Log($"Teatro {route}: {state.Position.x}, {state.Elapsed} s");
                        Assert.IsTrue(state.Reached&&!state.Caught);
                        Assert.AreEqual(31,stages);
                        Assert.That(state.Elapsed,Is.InRange(45f,60f));
                    }
                    Field("closing").SetValue(obj,1.5f);update();
                    Assert.AreEqual(3,Read("panel"));
                    Assert.AreEqual(570,Read("shown"));
                    Assert.IsFalse((bool)Read("fallback"));
                    for(int i=0;i<2;i++){Field("beat").SetValue(obj,8f);update();}
                    Assert.AreEqual(1,done);
                }
                finally{((IDisposable)obj).Dispose();UnityEngine.Object.Destroy(camera.gameObject);}
                yield return new ExitPlayMode();
            }
            finally{PlayerSettings.productName=product;PlayerSettings.bundleVersion=version;}
        }
    }
}
