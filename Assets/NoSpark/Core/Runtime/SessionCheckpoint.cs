using System;
namespace NoSpark.StageA
{
    [Serializable] public class ChannelCheckpoint
    {public int trigger,shape,effect;public float capacity,regen,charge,remaining;}
    [Serializable] public class SessionCheckpoint
    {
        public int source=-1;
        public int room,phase,law,layout;public bool revision;
        public float integrity,maximum,elapsed,protection,dodge;public ChannelCheckpoint[] channels;
        public bool Validate(int roomCount)
        {
            if(room<0 || room>=roomCount || (phase!=(int)TrialPhase.Entry && phase!=(int)TrialPhase.Workshop && phase!=(int)TrialPhase.Cleared) || !Finite(integrity) || !Finite(maximum) || maximum<=0 || integrity<=0 || integrity>maximum || !Finite(protection) || protection<0 || !Finite(dodge) || dodge<0 || !Finite(elapsed) || elapsed<0 || channels==null || channels.Length!=2 || (law!=0 && law!=1 && law!=2 && law!=3 && law!=4 && law!=5) || layout<0 || layout>1)return false;
            foreach(var c in channels)if(c==null || c.trigger<0 || c.trigger>4 || c.shape<0 || c.shape>6 || c.effect<0 || c.effect>5 || !Finite(c.capacity) || c.capacity<=0 || !Finite(c.regen) || c.regen<0 || !Finite(c.charge) || c.charge<0 || c.charge>c.capacity || !Finite(c.remaining) || c.remaining<0)return false;
            return law==0?source==-1:source>=0 && source<2 && channels[source].effect==law;
        }
        static bool Finite(float f)=>!float.IsNaN(f) && !float.IsInfinity(f);
    }
}
