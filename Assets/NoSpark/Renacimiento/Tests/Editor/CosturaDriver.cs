using System;
using System.IO;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
        internal sealed class CosturaDriver {
            readonly R01Host h;readonly string output;readonly UnityPhysics physics;int ticks;float simulated;GameSession S=>h.Session;CombatWorld W=>S.Combat;
            public CosturaDriver(R01Host h,string output){this.h=h;this.output=output;Transform cart=null;foreach(var t in h.GetComponentsInChildren<SolidTag>())if(t.name=="Carro")cart=t.transform;physics=new UnityPhysics(cart);}
            public void Step(FrameInput f){Assert.IsFalse(S.Paused,"Unexpected gameplay pause outside controlled capture");long previous=S.Tick;S.Step(.02f,f);Assert.Greater(S.Tick,previous,"Gameplay tick did not advance");ticks++;simulated+=.02f;Assert.IsFalse(S.Defeated,"Defeated in "+S.State.Temporary.Space+" output="+output);}
            public void Wait(float seconds){for(int i=0;i<Mathf.CeilToInt(seconds/.02f);i++)Step(default);}
            bool Clear(V a,V b,float padding=.025f)=>!physics.SolidEntry(a,b,W.Player.Radius+padding).HasValue;
            // Search the real Collider2D projections; paths only produce ordinary movement input.
            V Next(V goal){
                V p=W.Player.Position;if(Clear(p,goal))return goal;
                float cell=.5f;int nx=W.Room!=null?51:37,ny=W.Room!=null?27:17;float left=-(nx-1)*cell/2,bottom=-(ny-1)*cell/2;
                int start=Mathf.Clamp(Mathf.RoundToInt((p.x-left)/cell),0,nx-1)+nx*Mathf.Clamp(Mathf.RoundToInt((p.y-bottom)/cell),0,ny-1),end=Mathf.Clamp(Mathf.RoundToInt((goal.x-left)/cell),0,nx-1)+nx*Mathf.Clamp(Mathf.RoundToInt((goal.y-bottom)/cell),0,ny-1);
                Func<int,V> point=i=>new V(left+i%nx*cell,bottom+i/nx*cell);var prev=new int[nx*ny];for(int i=0;i<prev.Length;i++)prev[i]=-1;var q=new Queue<int>();q.Enqueue(start);prev[start]=start;
                while(q.Count>0&&prev[end]<0){int a=q.Dequeue();foreach(int offset in new[]{-1,1,-nx,nx}){int b=a+offset;if(b<0||b>=prev.Length||offset==-1&&a%nx==0||offset==1&&a%nx==nx-1||prev[b]>=0)continue;if(!Clear(a==start?p:point(a),point(b),a==start?0:.025f))continue;prev[b]=a;q.Enqueue(b);}}
                if(prev[end]<0)return p;int n=end;while(prev[n]!=start&&n!=start)n=prev[n];return point(n);
            }
            public void Move(V goal){int budget=3000;V waypoint=goal;while(V.Distance(W.Player.Position,goal)>.13f&&budget-->0){if(budget%8==0||V.Distance(W.Player.Position,waypoint)<.13f)waypoint=Next(goal);Step(new FrameInput{Move=(waypoint-W.Player.Position).normalized,Aim=V.right});}Assert.Greater(budget,0,"Blocked move "+goal.x+","+goal.y+" at "+W.Player.Position.x+","+W.Player.Position.y+" in "+S.State.Temporary.Space);}
            public void Route(string destination){
                var queue=new Queue<string>();var prev=new Dictionary<string,string>();queue.Enqueue(S.State.Temporary.Space);prev[S.State.Temporary.Space]=null;
                while(queue.Count>0){string id=queue.Dequeue();if(id==destination)break;foreach(var e in S.Connections)if(e.From==id&&S.RouteOpen(e)&&!prev.ContainsKey(e.To)){prev[e.To]=id;queue.Enqueue(e.To);}}
                Assert.IsTrue(prev.ContainsKey(destination),"Route "+destination);var path=new List<string>();for(string id=destination;id!=S.State.Temporary.Space;id=prev[id])path.Insert(0,id);foreach(string id in path)Door(id);
            }
            public void Door(string destination){Wait(.3f);var edge=Array.Find(S.Connections,e=>e.From==S.State.Temporary.Space&&e.To==destination);Assert.IsNotNull(edge);Move(edge.Door);Assert.IsTrue(S.Interact(),"Door "+destination);Assert.AreEqual(destination,S.State.Temporary.Space,"Crossed a different door");h.SendMessage("Rebuild");}
            public void Work(string id){V pos=W.ReceiverPosition(W.Receiver(id));h.SelectContextReceiver(pos-W.Player.Position,pos,true);Assert.AreEqual(id,h.Selected);Step(h.RouteContextual(default,true));Wait(.3f);Assert.AreSame(W.Receiver(id),W.Heart.Host);Step(h.RouteContextual(default,true));}
            public void Recover(){Step(new FrameInput{Recover=true});Wait(.3f);}
            public void Fight(){
                int budget=15000;V waypoint=W.Player.Position;float update=0;
                while(!W.Completed&&budget-->0){Combatant target=null;float best=float.MaxValue;foreach(var e in W.Enemies)if(e.Alive){float score=V.Distance(W.Player.Position,e.Position)+(e.Role==EnemyRole.FurnaceBell?30:0);if(score<best){target=e;best=score;}}
                    V delta=target.Position-W.Player.Position;float range=W.Needle.Kind==NeedleKind.Close?1.05f:3;
                    V goal=target.Position-delta.normalized*range;
                    if(target.Role==EnemyRole.Porter||(target.Role==EnemyRole.Quietud||target.Role==EnemyRole.FurnaceBell||target.Role==EnemyRole.WaterPump)){V side=V.Perpendicular(target.Aim);if(V.Dot(side,W.Player.Position-target.Position)<0)side=-side;goal=target.Position+side*range;}
                    else if(!physics.Visible(W.Player.Position,target.Position)){
                        float score=float.MaxValue;for(int i=0;i<16;i++){V candidate=target.Position+V.Rotate(V.right,i*22.5f)*range;
                            if(!Clear(candidate,candidate+new V(.001f,0))||!physics.Visible(candidate,target.Position))continue;
                            float distance=V.Distance(candidate,W.Player.Position);if(distance<score){score=distance;goal=candidate;}
                        }
                    }
                    bool danger=false;foreach(var e in W.Enemies)if(e.Alive&&e.AttackState==1){
                        if(e.Role==EnemyRole.Marker&&V.Distance(W.Player.Position,e.AttackPoint)<1.7f){goal=W.Player.Position+(W.Player.Position-e.AttackPoint).normalized*2;if(V.Distance(W.Player.Position,goal)<.1f)goal=W.Player.Position+new V(0,2);danger=true;}
                        else if(e.Role!=EnemyRole.Marker&&V.Distance(W.Player.Position,e.Position)<(e.Shooter?8:3))danger=true;
                    }
                    if(update<=0){waypoint=Next(goal);update=.16f;}update-=.02f;
                    V move=V.Distance(W.Player.Position,goal)>.15f?(waypoint-W.Player.Position).normalized:V.zero;
                    Step(new FrameInput{Move=move,Aim=delta,Fire=true,Dodge=danger});
                }
                if(!W.Completed){Capture("timeout-"+S.State.Temporary.Space);string actors="";foreach(var e in W.Enemies)actors+=e.Id+" hp="+e.Health+" pos="+e.Position.x+","+e.Position.y+"; ";File.WriteAllText(output+"/timeout.txt","player="+W.Player.Position.x+","+W.Player.Position.y+" "+actors);}
                Assert.IsTrue(W.Completed,"Fight timeout "+S.State.Temporary.Space);Wait(.1f);
            }
            public void Capture(string name){
                h.SendMessage("Paint");h.Presentation.Tick(0);var rt=new RenderTexture(1350,689,24);var old=RenderTexture.active;var target=h.View.targetTexture;var t=new Texture2D(1350,689,TextureFormat.RGB24,false);
                try{h.View.targetTexture=rt;h.View.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1350,689),0,0);t.Apply();File.WriteAllBytes(output+"/"+name+".png",t.EncodeToPNG());}
                finally{h.View.targetTexture=target;RenderTexture.active=old;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(t);}
            }
            public void Save()=>File.WriteAllText(output+"/route.json","{\"passed\":true,\"ticks\":"+ticks+",\"simulatedSeconds\":"+simulated.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"human\":false,\"mode\":\"FrameInput, one GameSession, real UnityPhysics, no teleport, damage API or progress writes; Camera.Render excludes OnGUI\"}");
        }
}
