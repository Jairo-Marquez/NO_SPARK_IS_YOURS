using System;
namespace NoSpark.Renacimiento
{
    public static class StableIds
    {
        public const string Bank="r01.bank",Encounter="r01.encounter",Beyond="r01.beyond",Lighting="r01.service.lighting",Content="r02.1";
        public static bool Space(string id)=>WorldGraph.Find(id)!=null;
    }
    public enum Team { Player, Enemy, Neutral }
    public enum CommandKind { Recover,Transfer,Order,Pulse,Dodge,Interact }
    public enum Rejection { None,StaleGeneration,Paused,Unsafe,Unavailable,Transit,OutOfRange,Occluded,PendingWork }
    public readonly struct Fact
    {
        public readonly string Kind,Detail,Space,SessionId;public readonly int Generation;public readonly long Tick,Execution;public readonly float Amount;
        public Fact(string kind,string detail,string space,string sessionId,int generation,long tick,long execution=0,float amount=0){Kind=kind;Detail=detail;Space=space;SessionId=sessionId;Generation=generation;Tick=tick;Execution=execution;Amount=amount;}
    }
    public readonly struct Command
    {
        public readonly CommandKind Kind;public readonly int Generation;public readonly long Sequence;public readonly string SessionId,Target;
        public Command(CommandKind kind,string sessionId,int generation,long sequence,string target=""){Kind=kind;SessionId=sessionId;Generation=generation;Sequence=sequence;Target=target;}
    }
    public struct FrameInput
    {
        public V Move,Aim;public bool Fire,Recover,Transfer,Order,Pulse,Dodge,Interact;public string Receiver;
    }
    public sealed class Integrity
    {
        public float Value {get;private set;}=100;public float Protection {get;private set;}
        public void Step(float dt){N.Time(dt);Protection=N.Max(0,Protection-dt);}
        public bool Damage(float amount,bool invulnerable=false)
        {if(invulnerable||Protection>1e-5f||Value<=0||amount<=0||float.IsNaN(amount)||float.IsInfinity(amount))return false;Value=N.Max(0,Value-N.Min(25,amount));Protection=.65f;return true;}
        internal void StoryGrace()=>Protection+=.1f;
        internal void StoryHeal(float amount)=>Value=N.Clamp(Value+amount,0,100);
        internal void NoriaHeal(float amount,float max){Value=N.Clamp(Value+amount,0,max);}internal void NoriaGrace(float time){Protection=time;}public void Restore(float value){if(float.IsNaN(value)||float.IsInfinity(value))throw new ArgumentOutOfRangeException();Value=N.Clamp(value,0,100);Protection=0;}
    }
}
