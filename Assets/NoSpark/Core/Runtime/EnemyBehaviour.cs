using UnityEngine;
namespace NoSpark.StageA {
 public abstract class EnemyBehaviour : MonoBehaviour {
  public abstract float MaximumHealth(StageAConfig config);
  public virtual float Radius => StageRules.U(11);
  public virtual bool IsGuardian => false;
  public abstract void Initialize(StageASession session, EnemyActor actor);
  public abstract void Tick(float dt,float speed);
  public virtual float IncomingDamageScale(Vector2 origin) => 1;
 }
}