namespace NoSpark.Renacimiento.Unity {
 // A view of the existing session; no saved tutorial flags, clocks or commands.
 public static class CosturaLearning {
  public static bool Clue(GameSession s)=>WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaClue);
  public static bool Distributed(GameSession s)=>WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaDistribution);
  public static bool Relay(GameSession s)=>WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaRelay);
  public static V Focus(GameSession s){
   var c=s.Combat;string room=s.State.Temporary.Space;
   if(room==WorldGraph.CosturaEntrance||room==WorldGraph.CosturaGallery)return GameSession.CosturaCluePosition;
   if(room==WorldGraph.CosturaWorkshop)return GameSession.CosturaLever;
   if(room==WorldGraph.CosturaContinuation)return Relay(s)?new V(11.7f,0):GameSession.CosturaDesk;
   if(room==WorldGraph.CosturaDestinations)return !Clue(s)?GameSession.CosturaCluePosition:!Distributed(s)||s.CosturaPreparedPriority!=s.State.CosturaPriority||c.Heart.Location!=HeartLocation.Frame?GameSession.CosturaDesk:new V(11.7f,0);
   if(room==WorldGraph.CosturaAgreement)return WorldGraph.Has(s.State.Restorations,WorldGraph.CosturaAccord)?new V(11.7f,0):GameSession.CosturaDesk;
   if(room==WorldGraph.CosturaScreens&&c.Completed)return new V(11.7f,0);
   if(room==WorldGraph.CosturaGuardian&&c.Completed)return new V(11.7f,0);
   if(!c.CosturaEncounterAwake){if(s.CosturaNearCart||ReferenceEquals(c.Heart.Host,c.Cart)||c.Heart.Location==HeartLocation.ToReceiver)return c.CartPosition;if(V.Distance(c.Player.Position,GameSession.CosturaLever)<2)return GameSession.CosturaLever;return c.CosturaScreenTurns>0?new V(4,0):c.CosturaCartTrips>0?GameSession.CosturaLever:c.CartPosition;}
   var g=c.Enemies.Find(e=>e.Alive&&e.Role==EnemyRole.LoadDistributor);
   if(g!=null)return c.ScreenOrientation!=g.PatternStep?GameSession.CosturaLever:g.Position;
   var pin=c.Enemies.Find(e=>e.Alive&&e.Role==EnemyRole.Stapler&&e.AttackState==2);
   return pin!=null?pin.Position:GameSession.CosturaLever;
  }
  public static bool Preview(GameSession s){
   var c=s.Combat;if(!c.CosturaHasScreen)return false;
   if(V.Distance(c.Player.Position,GameSession.CosturaLever)<2)return true;
   foreach(var t in CombatWorld.CosturaTensors){var d=t-c.Player.Position;if(d.magnitude<5&&V.Dot(d.normalized,c.Player.Aim)>.94f)return true;}
   return false;
  }
  public static string Receiver(GameSession s){
   var c=s.Combat;
   if(c.StapledReceiver=="Reparto")return "Orden bloqueada · R recupera";
   if(!c.Completed)return "Receptor en espera";
   if(c.Reparto.Busy)return "Trabajando · R cancela";
   if(c.Heart.Location==HeartLocation.ToReceiver)return "Recibiendo el latido…";
   if(ReferenceEquals(c.Heart.Host,c.Reparto))return "E · trabajar / R · recuperar";
   if(c.Heart.Location!=HeartLocation.Frame)return "R · recuperar el latido";
   return "E · prestar al receptor";
  }
 }
}
