#if UNITY_EDITOR || DEVELOPMENT_BUILD || UNITY_INCLUDE_TESTS
using System;
using System.IO;
using NoSpark.Core;
using NoSpark.H17Gameplay;
using NoSpark.Operation;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
namespace NoSpark.H19Gameplay
{
    // Fixture only. No registration or normal-play entry; excluded from release players.
    public sealed class H19DemoFixtures:IDisposable
    {
        static H19DemoFixtures active;
        readonly Func<OperationSaveStore> priorDirector,priorTitle;
        public string Root {get;}
        public string Path=>System.IO.Path.Combine(Root,"operation-v1.json");
        public OperationSaveStore Store=>new OperationSaveStore(Path);
        public H19DemoFixtures()
        {
            if(active!=null)throw new InvalidOperationException("Only one isolated QA profile at a time.");
            Root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"nospark-h19-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(Root);
            priorDirector=OperationDirector.StoreOverride;priorTitle=AlphaApplication.StoreOverride;
            active=this;OperationDirector.StoreOverride=()=>Store;AlphaApplication.StoreOverride=()=>Store;
        }
        public void Dispose()
        {
            if(active!=this)return;
            OperationDirector.StoreOverride=priorDirector;AlphaApplication.StoreOverride=priorTitle;active=null;
            if(Directory.Exists(Root))Directory.Delete(Root,true);
        }
        public static OperationSave Profile(int mask=0)=>new OperationSave{profile=new CampaignProfile{
            foundryRestored=(mask&1)!=0,reservoirRestored=(mask&2)!=0,archiveRestored=(mask&4)!=0,viveroRestored=(mask&8)!=0,worldSeen=new[]{"world.intro.skip"}}};
        public static OperationSave HeartCheckpoint(int room,TrialPhase phase)
        {
            if(room<0 || room>19 || (phase!=TrialPhase.Entry && phase!=TrialPhase.Workshop && phase!=TrialPhase.Cleared))throw new ArgumentOutOfRangeException();
            var save=Profile(15);var state=new BetaState{ExtendedCatalog=true,FoundryUnlocked=true,ViveroUnlocked=true};state.ResolveOffer(false);
            if(phase==TrialPhase.Entry && room>0)
            {
                for(int district=0;district<(room>=16?2:1);district++)
                {for(int i=0;i<8;i++){state.PayAndOffer(i);state.ResolveOffer(false);}state.BeginNextDistrict();}
            }
            int count=phase==TrialPhase.Entry?0:room%8+1;
            for(int i=0;i<count;i++){state.PayAndOffer(room>=16 && i==3?7:i);state.ResolveOffer(false);}
            for(int i=0;i<Math.Min(7,count+1);i++)state.ChooseRoute(i,0);
            if(phase==TrialPhase.Workshop)state.EnterWorkshop();
            save.profile.quietudDefeated=room==19 && phase==TrialPhase.Cleared;
            save.run=new RunSave{id="h19-fixture-"+Guid.NewGuid().ToString("N"),operation=CampaignOperation.Heart,economy=state.Capture(),
                session=new SessionCheckpoint{room=room,phase=(int)phase,integrity=100,maximum=100,channels=new[]{
                    new ChannelCheckpoint{effect=1,capacity=50,regen=8,charge=50},new ChannelCheckpoint{trigger=1,shape=1,effect=2,capacity=50,regen=8,charge=50}}}};
            if(!save.Validate())throw new InvalidOperationException("Fixture does not satisfy the canonical save validator.");
            return save;
        }
    }
}
#endif
