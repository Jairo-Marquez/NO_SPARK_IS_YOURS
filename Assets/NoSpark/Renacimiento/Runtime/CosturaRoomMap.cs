using System;
using UnityEngine;
namespace NoSpark.Renacimiento.Unity {
 // Authored cartographic positions only. WorldGraph still owns every door and requirement.
 // The world has folded returns (including east-to-east doors); these use selectable exit tabs.
 public static class CosturaRoomMap {
  public static Vector2 Slot(string id){
   if(id==WorldGraph.CosturaAttic)return new Vector2(2,-2);
   if(id==WorldGraph.CosturaKiln)return new Vector2(3,-2);
   if(id==WorldGraph.CosturaLookout)return new Vector2(5,-2);
   if(id==WorldGraph.CosturaNote)return new Vector2(6,-2);
   if(id==WorldGraph.CosturaEntrance)return new Vector2(1,1);
   if(id==WorldGraph.CosturaGallery)return new Vector2(2,1);
   if(id==WorldGraph.CosturaWorkshop)return new Vector2(3,1);
   if(id==WorldGraph.CosturaDestinations)return new Vector2(4,1);
   if(id==WorldGraph.CosturaScreens)return new Vector2(5,1);
   if(id==WorldGraph.CosturaAgreement)return new Vector2(6,1);
   if(id==WorldGraph.CosturaGuardian)return new Vector2(7,1);
   if(id==WorldGraph.CosturaContinuation)return new Vector2(8,1);
   int i=Array.FindIndex(WorldGraph.CosturaSpaces,n=>n.Id==id);
   if(i<0)throw new ArgumentException("Unknown map room",nameof(id));
   if(i<5)return new Vector2(i,2);
   if(i<11)return new Vector2(i-5,0);
   if(i<17)return new Vector2(i-11,4);
   if(i==17)return new Vector2(4,5);
   if(i<21)return new Vector2(i-12,4);
   if(i<28)return new Vector2(i-19,7);
   if(i<32)return new Vector2(i-19,7);
   if(i==32)return new Vector2(4,3);
   if(i==33)return new Vector2(1,-1);
   if(i==34)return new Vector2(0,3);
   if(i==35)return new Vector2(4,6);
   if(i==36)return new Vector2(6,6);
   if(i==37)return new Vector2(10,6);
   return new Vector2(i-37,1);
  }
  public static bool Adjacent(Connection e){
   Vector2 d=Slot(e.To)-Slot(e.From),direction=DoorDirection(e);
   return d==direction;
  }
  public static Vector2 DoorDirection(Connection e)=>e.Door.y!=0?new Vector2(0,-Math.Sign(e.Door.y)):new Vector2(Math.Sign(e.Door.x),0);
  public static string Symbol(GameSession s,string id){
   if(id==s.State.Temporary.Space)return "M";
   if(!ExplorationMapView.Visited(s,id))return "";
   if(id==StableIds.Bank)return "B";
   if(id==WorldGraph.CosturaGuardian||id==WorldGraph.FoundryMain||id==WorldGraph.Pump||id==WorldGraph.FinalQuiet)return "G";
   if(id==WorldGraph.CosturaWorkshop||id==WorldGraph.CosturaAgreement||id==WorldGraph.EchoWorkshop||id==WorldGraph.Delivery)return "T";
   if(id==WorldGraph.Regulator||id==WorldGraph.Head||id==WorldGraph.Distributor)return "S";
   return WorldGraph.Find(id).Encounter?"·":"";
  }
 }
}
