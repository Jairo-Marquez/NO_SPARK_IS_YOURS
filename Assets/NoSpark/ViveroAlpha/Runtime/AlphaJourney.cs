using NoSpark.Core;using NoSpark.StageA;using NoSpark.ViveroVS1;using UnityEngine;
namespace NoSpark.ViveroAlpha {
 [CreateAssetMenu(menuName="NO SPARK IS YOURS/Vivero/Alpha")]
 public sealed class AlphaJourney:JourneyDefinition {
  public ComparisonScenario[] rooms;public EncounterDefinition[] objectives;public ViveroPilotKit kit;
  public override int RoomCount=>rooms==null?0:rooms.Length;
  public override int WorkshopAfterRoom=>3;
  public override string Introduction=>"VIVERO ALPHA · siete encuentros, taller tras el cuarto, Jardinero y extracción.";
  public override string Completion=>"Jardinero derrotado. Vivero despejado y efecto recuperado. R reinicia.";
  public override ComparisonScenario GetRoom(int i)=>i>=0&&i<RoomCount?rooms[i]:null;
  public override EncounterDefinition GetEncounter(int i)=>i>=0&&i<RoomCount?objectives[i]:null;
  public override void RoomResolved(StageASession s){s.GetComponent<AlphaDirector>().Wallet.Pay(s.RoomIndex,s.RoomIndex==7);}
  public override void ConfigureEnemy(EnemyActor actor){if(actor.kind==EnemyKind.Brote)actor.kind=EnemyKind.Podador; else if((int)actor.kind>=(int)EnemyKind.Sembrador)actor.gameObject.AddComponent<AlphaEnemy>();}
  public override void DressRoom(StageASession s){kit.Dress(s);var d=s.GetComponent<AlphaDirector>();if(!d)d=s.gameObject.AddComponent<AlphaDirector>();d.Built(s);}
  public override bool Validate(out string error){error=null;if(RoomCount!=8||objectives==null||objectives.Length!=8||!kit||!kit.Valid){error="Alpha necesita siete encuentros y guardián.";return false;}
   for(int i=0;i<8;i++){if(!rooms[i]||!objectives[i]||!rooms[i].Validate(out error)||!objectives[i].Validate(rooms[i],out error))return false;}
   return true;
  }
 }
}