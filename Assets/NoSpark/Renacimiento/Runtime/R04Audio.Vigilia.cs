using UnityEngine;

namespace NoSpark.Renacimiento.Unity
{
    public sealed partial class R04Audio
    {
        AudioSource vigiliaScore;

        public void StartVigiliaScore()
        {
            if(!vigiliaScore)
            {
                vigiliaScore=Source("Vigilia · La hora del paso");
                vigiliaScore.clip=AClip("r24_evacuacion");
                vigiliaScore.priority=45;
            }
            vigiliaScore.volume=.83f*ReviewProfiles.Master*ReviewProfiles.Ambience;
            if(vigiliaScore.clip)vigiliaScore.Play();
        }

        public void SeekVigiliaScore(float time)
        {
            if(vigiliaScore&&vigiliaScore.clip)vigiliaScore.time=Mathf.Min(time,vigiliaScore.clip.length-.01f);
        }

        public void PauseVigiliaScore(bool pausedNow)
        {
            if(!vigiliaScore)return;
            if(pausedNow)vigiliaScore.Pause();else vigiliaScore.UnPause();
        }

        public void StopVigiliaScore()
        {
            if(vigiliaScore)vigiliaScore.Stop();
        }

        static string VigiliaMusic(GameSession session,string fallback)
        {
            if(!session.InVigilia)return fallback;
            string room=session.State.Temporary.Space;
            if(room==WorldGraph.VigiliaBoss&&!session.Combat.Completed)return "r24_bisagra";
            if(room==WorldGraph.VigiliaExit||room==WorldGraph.VigiliaRest)return "r24_llaves";
            return session.Calm||session.Combat.Completed?"r24_dinteles":"r24_anden";
        }

        bool VigiliaAudioFact(Fact fact)
        {
            switch(fact.Kind)
            {
                case "vigilia.warn": APlay("r24_aviso",40,.55f,fact.Kind,fact.Detail,"vigilia");return true;
                case "vigilia.wire.cue": APlay("r24_tension",40,.49f,fact.Kind,fact.Detail,"vigilia");return true;
                case "vigilia.launch":
                case "vigilia.wire":
                    CancelFoundryWarning(fact.Detail,"vigilia");
                    APlay(fact.Kind=="vigilia.launch"?"r24_disco":"r24_tension",46,.53f,fact.Kind);
                    return true;
                case "vigilia.reflect": APlay("r24_rebote",45,.50f,fact.Kind);return true;
                case "vigilia.anchor":
                    CancelFoundryWarning("vigilia.bisagra","vigilia");
                    APlay("r24_anclaje",50,.59f,fact.Kind);
                    return true;
                case "vigilia.lamp":APlay("r24_palanca",43,.59f,fact.Kind);return true;
                case "vigilia.copies":
                case "vigilia.sira":APlay("r24_copia",55,.53f,fact.Kind);return true;
                case "enemy.defeated" when fact.Detail.StartsWith("vigilia.",System.StringComparison.Ordinal):
                    CancelFoundryWarning(fact.Detail,"vigilia");return false;
                default:return false;
            }
        }
    }
}
