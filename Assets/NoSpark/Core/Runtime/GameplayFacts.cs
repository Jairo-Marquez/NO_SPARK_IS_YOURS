using System;
using System.Collections.Generic;
using UnityEngine;
namespace NoSpark.StageA
{
    // Observations are session-scoped and emitted only by the resolving producer.
    public readonly struct ArcResolvedFact
    {
        public readonly long Execution;
        public readonly int Room, Pair;
        public readonly bool Donated;
        public readonly IReadOnlyList<int> Victims;
        internal ArcResolvedFact(long execution,int room,int pair,bool donated,List<int> victims)
        {Execution=execution;Room=room;Pair=pair;Donated=donated;Victims=Array.AsReadOnly(victims.ToArray());}
    }
    public readonly struct ReturnSegmentFact
    {
        public readonly long Execution;
        public readonly int Room;
        public readonly Vector2 From,To;
        internal ReturnSegmentFact(long execution,int room,Vector2 from,Vector2 to)
        {Execution=execution;Room=room;From=from;To=to;}
        public bool Crosses(Vector2 seal,float radius)=>radius>=0 && (To-From).sqrMagnitude>0 && StageRules.SegmentDistance(seal,From,To)<=radius+.055f;
    }
    public sealed class SessionFacts
    {
        public event Action<ArcResolvedFact> ArcResolved;
        public event Action<ReturnSegmentFact> ReturnTravelled;
        public event Action<int,long> ChannelCast;
        internal void Arc(ArcResolvedFact fact)=>Emit(ArcResolved,fact);
        internal void Return(ReturnSegmentFact fact)=>Emit(ReturnTravelled,fact);
        internal void Cast(int channel,long execution)
        {if(ChannelCast!=null)foreach(Action<int,long> f in ChannelCast.GetInvocationList())try{f(channel,execution);}catch(Exception e){Debug.LogException(e);}}
        static void Emit<T>(Action<T> listeners,T fact)
        {if(listeners!=null)foreach(Action<T> f in listeners.GetInvocationList())try{f(fact);}catch(Exception e){Debug.LogException(e);}}
    }
}
