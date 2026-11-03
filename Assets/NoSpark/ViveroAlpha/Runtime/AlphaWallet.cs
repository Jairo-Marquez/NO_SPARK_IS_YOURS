using System.Collections.Generic;
namespace NoSpark.ViveroAlpha {
 public sealed class AlphaWallet {
  readonly HashSet<int> paid=new HashSet<int>();public int Money {get;private set;} public int Earned {get;private set;} public bool Healed {get;private set;}
  public bool Pay(int room,bool guardian){if(!paid.Add(room))return false;int amount=guardian?30:10;Money+=amount;Earned+=amount;return true;}
  public bool BuyHeal(){if(Healed||Money<25)return false;Money-=25;Healed=true;return true;}
  public void End(){Money=0;}
 }
}