using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using NoSpark.Renacimiento.Persistence;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class Trama3AuditTests:ReviewTestScope {
  [Serializable] sealed class Row {public string id;public int solids,trajectories,doors;public float halfWidth,halfHeight;public bool passed;}
  [Serializable] sealed class Report {public bool passed=true;public bool preparedFixtures=true;public bool campaign=false;public Row[] rooms;public int trajectories,doors;}
  [UnityTest] public IEnumerator AuditAll46ActualHostRooms(){
   string output="D:/Unity/OperacionTrama/Fase5/evidencias/legacy-fase3/E01/auditoria-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(output);
   bool selected=SessionState.GetBool(CosturaReview.Key,false);float scale=Time.timeScale,volume=AudioListener.volume;R01Host h=null;var rows=new List<Row>();var report=new Report();
   try{
    var full=CosturaContractTests.Prepared(WorldGraph.CosturaGuardian,4,true);full.DiscoveredSpaces=Array.ConvertAll(WorldGraph.CosturaSpaces,n=>n.Id);full.ClearedSpaces=Array.ConvertAll(Array.FindAll(WorldGraph.CosturaSpaces,n=>n.Encounter),n=>n.Id);Assert.IsTrue(full.Valid());
    string fixture=CosturaContractTests.Folder();using(var r=new FixtureRepository(fixture,WorldGraph.CosturaContent))r.Commit(full,0);
    SessionState.SetBool(CosturaReview.Key,true);EditorSceneManager.OpenScene(R01Host.ScenePath,OpenSceneMode.Single);R01Host.FixtureOverride=fixture;yield return new EnterPlayMode(false);
    h=UnityEngine.Object.FindAnyObjectByType<R01Host>();Assert.IsTrue(h&&h.Ready,h?h.Error:"no host");h.enabled=false;h.Input.Map.Disable();Time.timeScale=0;AudioListener.volume=0;
    var physics=(UnityPhysics)typeof(R01Host).GetField("physics",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(h);
    foreach(var room in WorldGraph.CosturaSpaces){
     h.Session.Dispose();var d=full.Copy();d.Temporary.Space=d.Checkpoint=room.Id;d.Temporary.EncounterCleared=room.Encounter;d.Revision=0;Assert.IsTrue(d.Valid(),room.Id);
     var repo=new FixtureRepository(CosturaContractTests.Folder(),WorldGraph.CosturaContent);repo.Commit(d,0);var s=new GameSession(physics,repo,costura:true);typeof(R01Host).GetProperty("Session").SetValue(h,s);h.SendMessage("Rebuild");Physics2D.SyncTransforms();
     float x=s.Combat.Room==null?9.5f:13,y=s.Combat.Room==null?4.5f:7,radius=s.Combat.Player.Radius;var row=new Row{id=room.Id,halfWidth=x,halfHeight=y,solids=h.GetComponentsInChildren<SolidTag>().Count(t=>t.GetComponent<Collider2D>().enabled),passed=true};rows.Add(row);
     // Real sweep from interior towards every edge/corner: walk, dodge and a large physical impulse.
     foreach(float distance in new[]{.094f,1.5f,30f})foreach(int side in new[]{0,1,2,3})for(int sample=0;sample<=12;sample++){
      float t=sample/12f;V p=side<2?new V((side==0?-1:1)*(x-radius-.02f),Mathf.Lerp(-y+radius+.02f,y-radius-.02f,t)):new V(Mathf.Lerp(-x+radius+.02f,x-radius-.02f,t),(side==2?-1:1)*(y-radius-.02f));
      V normal=side==0?new V(-1,0):side==1?V.right:side==2?new V(0,-1):new V(0,1);
      foreach(float tangent in new[]{-1f,0f,1f}){V next=physics.Move(p,radius,(normal+V.Perpendicular(normal)*tangent).normalized*distance);row.trajectories++;Assert.LessOrEqual(Mathf.Abs(next.x)+radius,x+.015f,room.Id+" x");Assert.LessOrEqual(Mathf.Abs(next.y)+radius,y+.015f,room.Id+" y");}
     }
     foreach(var name in new[]{"Oeste","Este","Norte","Sur"}){
      var collider=h.GetComponentsInChildren<SolidTag>().Single(t=>t.name==name).GetComponent<Collider2D>();
      var visual=h.GetComponentsInChildren<SpriteRenderer>().Single(t=>t.name=="TRAMA3 · contacto visible · "+name);Assert.Less(Vector2.Distance(collider.bounds.center,visual.bounds.center),.001f);Assert.Less(Vector2.Distance(collider.bounds.size,visual.bounds.size),.001f);
     }
     var walker=new CosturaDriver(h,output);
     foreach(var edge in s.Connections.Where(e=>e.From==room.Id)){
      Assert.Less(Mathf.Abs(edge.Door.x)+radius,x,edge.Id);Assert.Less(Mathf.Abs(edge.Door.y)+radius,y,edge.Id);row.doors++;
      walker.Move(edge.Door);Assert.IsTrue(s.AtDoor,edge.Id+" interaction");Assert.Less(Mathf.Abs(s.Combat.Player.Position.x)+radius,x+.015f);Assert.Less(Mathf.Abs(s.Combat.Player.Position.y)+radius,y+.015f);
     }
     report.trajectories+=row.trajectories;report.doors+=row.doors;
     if(room.Id==StableIds.Bank||room.Id==WorldGraph.CosturaWorkshop||room.Id==WorldGraph.FoundryStore||room.Id==WorldGraph.FinalQuiet){var driver=new CosturaDriver(h,output);driver.Capture("limites-"+room.Id);}
    }
    report.rooms=rows.ToArray();File.WriteAllText(output+"/auditoria.json",JsonUtility.ToJson(report,true));
    h.ReleaseForReview();yield return new ExitPlayMode();ReopenEnvironmentAfterPlay();h=null;
   }finally{if(h)h.ReleaseForReview();R01Host.FixtureOverride=null;SessionState.SetBool(CosturaReview.Key,selected);Time.timeScale=scale;AudioListener.volume=volume;}
  }
 }
}
