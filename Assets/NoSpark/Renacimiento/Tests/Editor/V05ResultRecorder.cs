using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;
namespace NoSpark.Renacimiento.Tests
{
    // Evidence only, Editor test assembly. Never loads a profile or issues runtime actions.
    [InitializeOnLoad] public sealed class V05ResultRecorder:ICallbacks
    {
        static TestRunnerApi api;static V05ResultRecorder recorder;
        const string Output="D:/Unity/OperacionVinculo/V05/evidencias/nunit";
        const string Key="NoSpark.Vinculo.V05.RecordEvidence";
        public static bool Recording=>api!=null;
        static V05ResultRecorder(){if(SessionState.GetBool(Key,false))Start();}
        public static void Start(){SessionState.SetBool(Key,true);if(api)return;api=ScriptableObject.CreateInstance<TestRunnerApi>();api.hideFlags=HideFlags.HideAndDontSave;recorder=new V05ResultRecorder();api.RegisterCallbacks(recorder);}
        public static void Stop(){SessionState.SetBool(Key,false);if(api){api.UnregisterCallbacks(recorder);UnityEngine.Object.DestroyImmediate(api);api=null;}recorder=null;}
        public void RunStarted(ITestAdaptor test){}
        public void TestStarted(ITestAdaptor test){}
        public void TestFinished(ITestResultAdaptor result){}
        public void RunFinished(ITestResultAdaptor result)
        {
            var cases=new List<Case>();Collect(result,cases);
            if(!cases.Exists(c=>c.name.Contains(".V05")||c.name.EndsWith(".NewCompositionGate")||c.name.Contains(".R04InputTests.")))return;
            Directory.CreateDirectory(Output);string id=DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N");
            TestRunnerApi.SaveResultToFile(result,Path.Combine(Output,id+".xml"));
            File.WriteAllText(Path.Combine(Output,id+".json"),JsonUtility.ToJson(new Report{utc=DateTime.UtcNow.ToString("O"),cases=cases.ToArray(),passed=result.PassCount,failed=result.FailCount,skipped=result.SkipCount,duration=result.Duration},true));
        }
        static void Collect(ITestResultAdaptor r,List<Case> cases)
        {if(r.Test.IsSuite){foreach(var c in r.Children)Collect(c,cases);}else cases.Add(new Case{name=r.Test.FullName,status=r.TestStatus.ToString(),message=r.Message,stack=r.StackTrace,duration=r.Duration});}
        [Serializable] sealed class Case {public string name,status,message,stack;public double duration;}
        [Serializable] sealed class Report {public string utc;public Case[] cases;public int passed,failed,skipped;public double duration;public string source="Unity TestRunner ITestResultAdaptor terminal tree and official SaveResultToFile XML, not Pipeline cached status";}
    }
}
