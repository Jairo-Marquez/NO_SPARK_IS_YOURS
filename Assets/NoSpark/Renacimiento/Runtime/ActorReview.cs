using UnityEngine;
namespace NoSpark.Renacimiento.Unity
{
    public static class ActorReview
    {
        public const string Key="NoSpark.Trama.Actors.T063";
        public static bool Selected {get {
#if UNITY_EDITOR
            return IntegrationReview.Selected||FoundryExpeditionReview.Selected||UnityEditor.SessionState.GetBool(Key,false);
#else
                return IntegrationReview.Selected||FoundryExpeditionReview.PlayerCandidate;
#endif
        }}
        public static int Direction8(V delta)=>delta.sqrMagnitude<.000001f?0:((int)Mathf.Round(Mathf.Atan2(delta.x,-delta.y)*Mathf.Rad2Deg/45)+8)%8;
        public static int Direction4(V aim)=>Mathf.Abs(aim.x)>Mathf.Abs(aim.y)?aim.x>0?1:3:aim.y>0?2:0;
        public static int MigaFrame(CombatWorld c,bool moving,float stride,bool damaged,bool interaction)
        {
            if(c.Defeated)return 15;if(damaged)return 14;if(c.DashRemaining>0)return 10;
            if(c.Needle.Phase==NeedlePhase.Preparation)return c.Needle.Kind==NeedleKind.Close?5:7;
            if(c.Needle.Phase==NeedlePhase.Impact)return c.Needle.Kind==NeedleKind.Close?6:8;
            if(c.Needle.Phase==NeedlePhase.Recovery)return c.Needle.Kind==NeedleKind.Thrown&&c.Needle.Remaining>NeedleTuning.Recovery(c.Needle.Kind)-.12f?8:9;
            if(c.PulseRemaining>0)return 11;if(c.Heart.Location==HeartLocation.ToReceiver)return 12;if(c.Heart.Location==HeartLocation.ToFrame)return 13;
            if(interaction)return 16;return moving?1+(int)stride%4:0;
        }
        public static int EnemyFrame(Combatant e,bool damaged,bool interrupted,bool moved,bool defeatedObserved)
        {
            if(!e.Alive)return defeatedObserved?7:0;
            if(e.AttackState==1)return 2;if(e.AttackState==2)return 3;if(e.AttackState==3)return 4;if(e.AttackState==4)return 8;
            if(interrupted)return 5;if(damaged)return 6;return moved?1:0;
        }
    }
}
