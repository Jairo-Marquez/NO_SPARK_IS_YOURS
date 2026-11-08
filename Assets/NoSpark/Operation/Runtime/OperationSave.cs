using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using UnityEngine;
namespace NoSpark.Operation
{
    public enum EndingChoice { None=0, Circulation=1, Conservation=2 }
    [Serializable] public class CampaignProfile
    {
        public string id=Guid.NewGuid().ToString("N");
        public bool firstRescue,foundryRestored,tutorialSeen;
        public bool reservoirRestored,archiveRestored,viveroRestored;
        public bool quietudDefeated;public EndingChoice ending;
        public bool HeartReady=>foundryRestored && reservoirRestored && archiveRestored && viveroRestored;
        public bool viveroClue,foundryClue,viveroResearch,foundryResearch;
        // 0: legacy profile; 1: additive World narrative fields.
        public int worldVersion;public string[] worldSeen;
        public int shell;
        public bool CanUse(int choice)=>choice==0 || choice==1 && firstRescue || choice==2 && foundryRestored || choice==3 && reservoirRestored && foundryRestored;
        public bool Select(int choice){if(!CanUse(choice))return false;shell=choice;return true;}
        public float Maximum=>shell==1?80:shell==2?120:shell==3?90:100;
        public float Regen=>shell==2?6:8;
    }
    // Additive attempt data. Zero also represents saves written before H10.
    public enum FoundryApproach { Unset = 0, Personal = 1, Ceded = 2 }

    public enum CampaignOperation { Foundry = 0, Reservoir = 1, Archive = 2, Vivero = 3, Heart = 4 }
    [Serializable] public struct ViveroProgress
    {
        public bool depotReleased;
        public bool Valid(int room,TrialPhase phase,BetaSnapshot economy)=>!depotReleased ||
            room==15 && phase==TrialPhase.Cleared && economy!=null && !economy.offerPending &&
            economy.paid!=null && Array.IndexOf(economy.paid,7)>=0;
    }
    public enum WaterRoute { None = 0, North = 1, South = 2 }
    public enum ReservoirAction { IntakeNorth, IntakeSouth, BridgeNorth, BridgeSouth, EnterArena, ChannelNorth, ChannelSouth }

    [Serializable] public struct ReservoirProgress
    {
        public const int ArenaRoom = 8;
        public WaterRoute intake, crossing, channel;
        public bool access;
        public bool Empty => intake==WaterRoute.None && crossing==WaterRoute.None && channel==WaterRoute.None && !access;
        static bool Valid(WaterRoute route) => (int)route>=0 && (int)route<=2;

        public bool Validate(int room, TrialPhase phase)
        {
            if(room<0)return false;
            if(room<ArenaRoom)return Empty;
            if(room!=ArenaRoom || !Valid(intake) || !Valid(crossing) || !Valid(channel))return false;
            if(crossing!=WaterRoute.None && intake==WaterRoute.None || access && crossing==WaterRoute.None)return false;
            if(phase==TrialPhase.Entry)return channel==WaterRoute.None;
            return phase==TrialPhase.Cleared && access;
        }

        public bool TryApply(ReservoirAction action, TrialPhase phase, bool offerPending, out ReservoirProgress next)
        {
            next=this;
            if(phase==TrialPhase.Entry && !access)
            {
                if(intake==WaterRoute.None && (action==ReservoirAction.IntakeNorth || action==ReservoirAction.IntakeSouth))
                {next.intake=action==ReservoirAction.IntakeNorth?WaterRoute.North:WaterRoute.South;return true;}
                if(intake!=WaterRoute.None && crossing==WaterRoute.None && (action==ReservoirAction.BridgeNorth || action==ReservoirAction.BridgeSouth))
                {next.crossing=action==ReservoirAction.BridgeNorth?WaterRoute.North:WaterRoute.South;return true;}
                if(crossing!=WaterRoute.None && action==ReservoirAction.EnterArena)
                {next.access=true;return true;}
            }
            if(phase==TrialPhase.Cleared && access && !offerPending && channel==WaterRoute.None &&
                (action==ReservoirAction.ChannelNorth || action==ReservoirAction.ChannelSouth))
            {next.channel=action==ReservoirAction.ChannelNorth?WaterRoute.North:WaterRoute.South;return true;}
            return false;
        }

        public bool CanComplete(TrialPhase phase,bool offerPending) =>
            phase==TrialPhase.Cleared && access && !offerPending && (channel==WaterRoute.North || channel==WaterRoute.South);
    }

    // The itinerary is fixed before departure; positions 8..11 are standard rooms, 12 is the guardian.
    [Serializable] public struct LivingRoute
    {
        static readonly int[][] Plans={new[]{0,2,4,5},new[]{1,3,4,6},new[]{0,1,5,6}};
        public const int BossRoom=12;
        public int seed, plan, roomMask;
        public bool Active => seed>0;
        public bool Valid => seed==0?plan==0 && roomMask==0:seed>0 && plan>=0 && plan<Plans.Length && roomMask>=0 && roomMask<=7;
        public int TemplateAt(int slot) => Plans[plan][slot];
        public bool Mirrored(int template)
        {
            uint n=unchecked((uint)seed*0x9e3779b9u+(uint)(template+1)*0x85ebca6bu);
            return ((n^(n>>16))&1u)!=0;
        }
        public static string Label(int index) => index==0?"Mantenimiento · menos combate":
            index==1?"Contrafuertes · puentes y desborde":"Aliviadero · presión, turbinas y desborde";
        public bool CompletedMaskValid(int room) 
        {
            int id=TemplateAt(room-8);
            switch(id)
            {
                case 0:case 6:return roomMask==3;
                case 1:return roomMask==1;
                case 3:return roomMask==7;
                default:return roomMask==5 || roomMask==6;
            }
        }
        public bool PaidIsValid(int room,TrialPhase phase,int[] paid)
        {
            if(room<8)return true;
            int count=phase==TrialPhase.Entry?0:Math.Min(room-7,4)+(room==BossRoom?1:0);
            if(paid.Length!=count)return false;
            for(int i=0;i<count;i++)
                if(Array.IndexOf(paid,i==4?7:i)<0)return false;
            return true;
        }
    }

    // Preserve the legacy inventory validator and transaction rules. Only the two new shapes
    // are mapped for validation, then restored in their original slots from the same snapshot.
    internal static class CampaignInventory
    {
        internal static bool IsLivingShape(PieceSnapshot p) =>
            p!=null && p.role==(int)PieceRole.Shape && AbilityCatalog.IsLivingShape(p.value);

        internal static bool TryRestore(BetaSnapshot snapshot,bool allowed,out BetaState state)
        {
            state=null;
            if(snapshot?.equipped==null || snapshot.reserve==null)return false;
            bool extended=Array.Exists(snapshot.equipped,IsLivingShape) || Array.Exists(snapshot.reserve,IsLivingShape);
            if(!extended)return BetaState.TryRestore(snapshot,out state);
            if(!allowed)return false;
            var copy=JsonUtility.FromJson<BetaSnapshot>(JsonUtility.ToJson(snapshot));
            foreach(var p in copy.equipped)if(IsLivingShape(p)){if(!p.real)return false;p.value=0;}
            foreach(var p in copy.reserve)if(IsLivingShape(p)){if(!p.real)return false;p.value=0;}
            if(!BetaState.TryRestore(copy,out state))return false;
            for(int i=0;i<snapshot.equipped.Length;i++)
                if(IsLivingShape(snapshot.equipped[i]))
                    state.Equipped[i]=new BuildPiece(PieceRole.Shape,snapshot.equipped[i].value);
            for(int i=0;i<snapshot.reserve.Length;i++)
                if(IsLivingShape(snapshot.reserve[i]))
                    state.Reserve[i]=new BuildPiece(PieceRole.Shape,snapshot.reserve[i].value);
            return true;
        }
    }

    public enum ArchiveWing { Undecided, Reading, Custody }

    public enum ArchiveRoom
    {
        Gallery, Labels, Stacks, Crossing, Loom, Collation, Counterweights, Vault, Echoes, Guardian
    }

    [Serializable] public struct ArchiveProgress
    {
        public const int FirstRoom=8, CrossingRoom=11, BossRoom=15, AllFragments=7;
        public ArchiveWing wing;
        public int fragments,roomMask;
        public bool recordOpened;
        public bool Empty=>wing==ArchiveWing.Undecided && fragments==0 && roomMask==0 && !recordOpened;

        public static string WingName(ArchiveWing wing)=>wing==ArchiveWing.Reading?"Lectura":
            wing==ArchiveWing.Custody?"Custodia":"Sin elegir";

        public ArchiveRoom TemplateAt(int slot)
        {
            switch(slot)
            {
                case 0:return ArchiveRoom.Gallery;
                case 1:return ArchiveRoom.Labels;
                case 2:return ArchiveRoom.Stacks;
                case 3:return ArchiveRoom.Crossing;
                case 4:return wing==ArchiveWing.Custody?ArchiveRoom.Counterweights:ArchiveRoom.Loom;
                case 5:return wing==ArchiveWing.Custody?ArchiveRoom.Vault:ArchiveRoom.Collation;
                case 6:return ArchiveRoom.Echoes;
                case 7:return ArchiveRoom.Guardian;
                default:throw new ArgumentOutOfRangeException(nameof(slot));
            }
        }

        public bool CanCommit(int room,int mask)
        {
            if(room<FirstRoom || room>BossRoom)return false;
            switch(TemplateAt(room-FirstRoom))
            {
                case ArchiveRoom.Gallery:case ArchiveRoom.Stacks:return mask==3;
                case ArchiveRoom.Labels:return mask==31;
                case ArchiveRoom.Crossing:return mask==5 || mask==6;
                case ArchiveRoom.Loom:return mask==15;
                case ArchiveRoom.Collation:return mask==27;
                case ArchiveRoom.Counterweights:case ArchiveRoom.Vault:case ArchiveRoom.Echoes:return mask==7;
                default:return mask==0 && fragments==AllFragments;
            }
        }

        public ArchiveProgress Commit(int room,int mask)
        {
            if(!CanCommit(room,mask))throw new ArgumentException("Controles incompletos del Archivo.",nameof(mask));
            var next=this;
            next.roomMask=mask;
            switch(room)
            {
                case FirstRoom:next.fragments|=1;break;
                case CrossingRoom:next.wing=mask==5?ArchiveWing.Reading:ArchiveWing.Custody;break;
                case 13:next.fragments|=2;break;
                case 14:next.fragments|=4;break;
            }
            return next;
        }

        public bool Validate(int room,TrialPhase phase,BetaSnapshot economy)
        {
            if(room<0 || room>BossRoom)return false;
            if(room<FirstRoom || phase==TrialPhase.Entry)
                return Empty && (room<FirstRoom || room==FirstRoom && economy.paid.Length==0 && !economy.offerPending);
            if(phase!=TrialPhase.Cleared && (room!=CrossingRoom || phase!=TrialPhase.Workshop))return false;
            int slot=room-FirstRoom;
            if(economy.paid.Length!=slot+1 || economy.offerRoom!=slot || phase==TrialPhase.Workshop && economy.offerPending)return false;
            for(int i=0;i<=slot;i++)if(Array.IndexOf(economy.paid,i)<0)return false;
            if(wing!=ArchiveWing.Undecided && wing!=ArchiveWing.Reading && wing!=ArchiveWing.Custody)return false;
            if((room<CrossingRoom)!=(wing==ArchiveWing.Undecided))return false;
            if(room==CrossingRoom && roomMask!=(wing==ArchiveWing.Reading?5:6))return false;
            if(fragments!=(room<13?1:room==13?3:AllFragments) || !CanCommit(room,roomMask))return false;
            return !recordOpened || room==BossRoom && !economy.offerPending;
        }
    }

    [Serializable] public class RunSave
    {
        public string id;public int shell;public SessionCheckpoint session;public BetaSnapshot economy;
        public bool h08Exploration;public int h08Version;
        public FoundryApproach foundryApproach;
        public CampaignOperation operation;public ReservoirProgress reservoir;public LivingRoute livingRoute;public ArchiveProgress archive;public ViveroProgress vivero;
        public BetaSnapshot refundBefore;public string refundAfter;public bool[] restoration=new bool[3];
    }
    [Serializable] public class OperationSave
    {
        public int schema=1;public CampaignProfile profile=new CampaignProfile();public RunSave run;
        public float textScale=1,damageHelp=1,enemyTempo=1;public bool reduceFlashes=true;
        public bool Validate()
        {
            if(schema!=1 || profile==null || string.IsNullOrEmpty(profile.id) || !profile.CanUse(profile.shell) || !Allowed(damageHelp,new[]{1f,.75f,.5f,.25f}) || !Allowed(enemyTempo,new[]{1f,.9f,.8f}) || textScale<1 || textScale>1.5f)return false;
            if((profile.reservoirRestored || profile.archiveRestored) && !profile.foundryRestored)return false;
            if(!Enum.IsDefined(typeof(EndingChoice),profile.ending) || profile.quietudDefeated && !profile.HeartReady || profile.ending!=EndingChoice.None && !profile.quietudDefeated)return false;
            if(run==null)return true;
            if(run.operation==CampaignOperation.Heart)return ValidateHeartRun();
            bool reservoir=run.operation==CampaignOperation.Reservoir;
            bool archive=run.operation==CampaignOperation.Archive;
            bool vivero=run.operation==CampaignOperation.Vivero;
            if(run.economy==null || run.economy.viveroUnlocked && !profile.viveroRestored)return false;
            if(!vivero && run.vivero.depotReleased)return false;
            if(vivero && !run.vivero.Valid(run.session==null?-1:run.session.room,(TrialPhase)(run.session==null?-1:run.session.phase),run.economy))return false;
            if(!reservoir && !archive && !vivero && run.operation!=CampaignOperation.Foundry || (reservoir || archive) && !profile.foundryRestored)return false;
            if(!archive && !run.archive.Empty)return false;
            if(vivero && (run.h08Exploration || run.foundryApproach!=FoundryApproach.Unset || Array.Exists(run.restoration??Array.Empty<bool>(),v=>v)))return false;
            if(!run.livingRoute.Valid || run.livingRoute.Active && !reservoir)return false;
            bool living=run.livingRoute.Active;
            bool newShapes=(living || archive || vivero) && profile.reservoirRestored && run.session!=null && run.session.room>=8;
            int rooms=living?13:reservoir?9:16;
            if(string.IsNullOrEmpty(run.id) || run.shell<0 || run.shell>3 || !profile.CanUse(run.shell) || run.session==null || !run.session.Validate(rooms) || run.restoration==null || run.restoration.Length!=3 || !CampaignInventory.TryRestore(run.economy,newShapes,out var state) || state.Ended)return false;
            var progress=new NoSpark.Core.JourneyProgress(rooms,3,reservoir?Array.Empty<int>():new[]{11},new[]{8});
            if(!progress.Restore(run.session.room,(TrialPhase)run.session.phase))return false;
            if(run.h08Version<0 || run.h08Version>1 || run.h08Exploration!=(run.h08Version==1))return false;
            if(run.h08Exploration && (run.session.phase!=(int)TrialPhase.Entry || (run.session.room!=0 && run.session.room!=8)))return false;
            switch(run.foundryApproach)
            {
                case FoundryApproach.Unset: break;
                case FoundryApproach.Personal:
                case FoundryApproach.Ceded:
                    if(run.session.room<8)return false;
                    if(run.session.room==8 && run.session.phase==(int)TrialPhase.Entry &&
                        run.session.law!=(int)(run.foundryApproach==FoundryApproach.Ceded?EffectKind.Chispa:EffectKind.Neutro))return false;
                    break;
                default: return false;
            }
            if(!newShapes && Array.Exists(run.session.channels,c=>AbilityCatalog.IsLivingShape(c.shape)))return false;
            if(!profile.viveroRestored && (run.session.law==5 || Array.Exists(run.session.channels,c=>c.trigger==4 || c.shape==6 || c.effect==5)))return false;
            var phase=(TrialPhase)run.session.phase;
            bool standardClear=living && run.session.room>=8 && run.session.room<LivingRoute.BossRoom && phase==TrialPhase.Cleared;
            if(living && (standardClear!=(run.livingRoute.roomMask!=0) || standardClear && !run.livingRoute.CompletedMaskValid(run.session.room) || !run.livingRoute.PaidIsValid(run.session.room,phase,run.economy.paid) ||
                run.session.room>8 && !run.reservoir.access || run.session.room!=LivingRoute.BossRoom && run.reservoir.channel!=WaterRoute.None ||
                run.reservoir.channel!=WaterRoute.None && state.OfferPending))return false;
            int hydraulicRoom=living && run.session.room>=8?8:run.session.room;
            if(reservoir && (run.h08Exploration || run.foundryApproach!=FoundryApproach.Unset ||
                Array.Exists(run.restoration,v=>v) || !run.reservoir.Validate(hydraulicRoom,phase)))return false;
            if(!reservoir && !run.reservoir.Empty)return false;
            if(archive && (run.h08Exploration || run.foundryApproach!=FoundryApproach.Unset ||
                Array.Exists(run.restoration,v=>v) || !run.archive.Validate(run.session.room,phase,run.economy)))return false;
            if(!living && reservoir && run.session.room==ReservoirProgress.ArenaRoom && run.session.phase==(int)TrialPhase.Cleared &&
                (run.economy.paid.Length!=1 || run.reservoir.channel!=WaterRoute.None && state.OfferPending))return false;
            int room=living && run.session.room>=8?(run.session.room==LivingRoute.BossRoom?7:run.session.room-8):
                reservoir && run.session.room==ReservoirProgress.ArenaRoom?7:run.session.room%8;
            if((run.session.phase==(int)TrialPhase.Cleared || run.session.phase==(int)TrialPhase.Workshop) && Array.IndexOf(run.economy.paid,room)<0)return false;
            if(run.session.phase==(int)TrialPhase.Entry && run.economy.paid.Length!=0)return false;
            return true;
        }
        bool ValidateHeartRun()
        {
            if(!profile.HeartReady || string.IsNullOrEmpty(run.id) || !profile.CanUse(run.shell) || run.session==null || !run.session.Validate(20) ||
                run.economy==null || !run.economy.viveroUnlocked || !run.economy.foundryUnlocked || !CampaignInventory.TryRestore(run.economy,true,out var state) || state.Ended ||
                run.h08Exploration || run.h08Version!=0 || run.foundryApproach!=FoundryApproach.Unset || !run.reservoir.Empty || !run.archive.Empty || run.vivero.depotReleased ||
                !run.livingRoute.Valid || run.livingRoute.Active || run.restoration==null || run.restoration.Length!=3 || Array.Exists(run.restoration,v=>v))return false;
            var phase=(TrialPhase)run.session.phase;int room=run.session.room;
            var progress=new NoSpark.Core.JourneyProgress(20,3,new[]{11},new[]{8,16});
            if(!progress.Restore(room,phase))return false;
            int slot=room%8;int count=phase==TrialPhase.Entry?0:slot+1;
            if(run.economy.paid.Length!=count)return false;
            for(int i=0;i<count;i++)if(Array.IndexOf(run.economy.paid,room>=16 && i==3?7:i)<0)return false;
            if(phase!=TrialPhase.Entry && run.economy.offerRoom!=(room==19?7:slot))return false;
            if(run.economy.atWorkshop!=(phase==TrialPhase.Workshop))return false;
            if(phase==TrialPhase.Workshop && run.economy.offerPending)return false;
            if(phase==TrialPhase.Entry && (run.economy.offerRoom!=-1 || room>0 && (run.economy.offerPending || run.economy.entryOffer)))return false;
            if(room>=16 && Array.Exists(run.economy.routes,i=>i>0))return false;
            if(room>=16 && phase!=TrialPhase.Entry && Array.Exists(run.economy.paid,i=>i>2 && i!=7))return false;
            if(room==19 && phase==TrialPhase.Cleared && !profile.quietudDefeated)return false;
            return true;
        }
        static bool Allowed(float f,float[] values)=>Array.IndexOf(values,f)>=0;
    }
    // Domain schema remains 1. Envelope 3 marks H11 data so older executables refuse it safely.
    [Serializable] class SaveEnvelope {public int schema;public string payload,sha256;}
    [Serializable] class SaveDocument
    {
        public int modelSchema;public string profileJson,runJson;
        public float textScale,damageHelp,enemyTempo;public bool reduceFlashes;
    }
    [Serializable] class RunDocument
    {
        public string id;public int shell;public SessionCheckpoint session;public BetaSnapshot economy;
        public bool h08Exploration;public int h08Version;
        public FoundryApproach foundryApproach;
        public CampaignOperation operation;public ReservoirProgress reservoir;public LivingRoute livingRoute;public ArchiveProgress archive;public ViveroProgress vivero;
        public string refundBeforeJson,refundAfter;public bool[] restoration;
    }
    public sealed class OperationSaveStore
    {
        // Read-only notification after real I/O. It is not a second writer or save format.
        public static event Action<OperationSave,bool> WriteObserved;
        static void NotifyWrite(OperationSave model,bool success)
        {
            var listeners=WriteObserved;if(listeners==null)return;
            foreach(Delegate listener in listeners.GetInvocationList())
                try{((Action<OperationSave,bool>)listener)(model,success);}catch(Exception){ }
        }
        readonly string path;
        public OperationSaveStore(string path){this.path=path;}
        static string Hash(string s){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","").ToLowerInvariant();}
        public bool Exists=>File.Exists(path) || File.Exists(path+".bak");
        static T Parse<T>(string json)
        {
            if(string.IsNullOrWhiteSpace(json))throw new InvalidDataException("Faltan datos JSON requeridos.");
            try{return JsonUtility.FromJson<T>(json);}
            catch(ArgumentException ex){throw new InvalidDataException("JSON incompleto o inválido.",ex);}
        }
        static bool IsCorrupt(Exception ex)=>ex is InvalidDataException || ex is ArgumentException;
        public static string Encode(OperationSave save)
        {
            if(save==null || !save.Validate())throw new InvalidDataException("Estado de guardado inválido; se conserva el anterior.");
            string runJson="";
            if(save.run!=null)
            {
                var r=save.run;
                runJson=JsonUtility.ToJson(new RunDocument{id=r.id,shell=r.shell,session=r.session,economy=r.economy,
                    restoration=r.restoration,h08Exploration=r.h08Exploration,h08Version=r.h08Version,foundryApproach=r.foundryApproach,operation=r.operation,reservoir=r.reservoir,livingRoute=r.livingRoute,archive=r.archive,vivero=r.vivero,refundBeforeJson=r.refundBefore==null?"":JsonUtility.ToJson(r.refundBefore),refundAfter=r.refundAfter??""});
            }
            var disk=new SaveDocument{modelSchema=save.schema,profileJson=JsonUtility.ToJson(save.profile),runJson=runJson,
                textScale=save.textScale,damageHelp=save.damageHelp,enemyTempo=save.enemyTempo,reduceFlashes=save.reduceFlashes};
            string payload=JsonUtility.ToJson(disk);
            string result=JsonUtility.ToJson(new SaveEnvelope{schema=DiskVersion(save),payload=payload,sha256=Hash(payload)});
            Decode(result); // Verify the actual representation, not only the object before serialization.
            return result;
        }
        static int DiskVersion(OperationSave save)
        {
            if(save.profile.quietudDefeated || save.profile.ending!=EndingChoice.None || save.run?.operation==CampaignOperation.Heart)return 7;
            if(save.profile.viveroRestored || save.run?.operation==CampaignOperation.Vivero)return 6;
            if(save.profile.archiveRestored || save.run?.operation==CampaignOperation.Archive)return 5;
            if(save.run?.livingRoute.Active==true)return 4;
            return save.profile.reservoirRestored || save.run?.operation==CampaignOperation.Reservoir?3:2;
        }

        public void Write(OperationSave save)
        {
            try{WriteCore(save);}catch(Exception){NotifyWrite(save,false);throw;}
            NotifyWrite(save,true);
        }
        void WriteCore(OperationSave save)
        {
            string json=Encode(save);
            bool primaryValid=false,backupValid=false;
            if(File.Exists(path))
            {
                try{Decode(File.ReadAllText(path));primaryValid=true;}
                catch(Exception ex) when(IsCorrupt(ex)){ }
            }
            if(File.Exists(path+".bak"))
            {
                try{Decode(File.ReadAllText(path+".bak"));backupValid=true;}
                catch(Exception ex) when(IsCorrupt(ex)){ }
            }
            // Future versions and IO/access errors propagate. Never overwrite unrecoverable data.
            if(Exists && !primaryValid && !backupValid)throw new InvalidDataException("No hay un guardado anterior válido; principal y respaldo se conservan para recuperación.");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var file=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {var bytes=Encoding.UTF8.GetBytes(json);file.Write(bytes,0,bytes.Length);file.Flush(true);}
                if(File.Exists(path))File.Replace(temp,path,primaryValid?path+".bak":null);
                else File.Move(temp,path);
            }
            finally
            {
                try{if(File.Exists(temp))File.Delete(temp);}
                catch(IOException){ }catch(UnauthorizedAccessException){ }
            }
        }
        public OperationSave Read(out bool recovered)
        {
            recovered=false;
            if(!Exists)return new OperationSave();
            if(File.Exists(path))
            {
                try{return Decode(File.ReadAllText(path));}
                catch(Exception ex) when(IsCorrupt(ex)){ }
            }
            if(!File.Exists(path+".bak"))throw new InvalidDataException("Principal inválido y sin respaldo; no se crea una partida nueva.");
            var result=Decode(File.ReadAllText(path+".bak"));recovered=true;return result;
        }
        public static OperationSave Decode(string json)
        {
            var e=Parse<SaveEnvelope>(json);
            if(e==null)throw new InvalidDataException("Sin documento.");
            if(e.schema>7)throw new NotSupportedException("Versión futura de guardado; no se sobrescribe ni se sustituye por un respaldo antiguo.");
            if(e.schema!=1 && e.schema!=2 && e.schema!=3 && e.schema!=4 && e.schema!=5 && e.schema!=6 && e.schema!=7)throw new InvalidDataException("Versión de guardado inválida.");
            if(e.payload==null || e.sha256!=Hash(e.payload))throw new InvalidDataException("Checksum de guardado incorrecto.");
            OperationSave save;
            if(e.schema==1)
            {
                // Only explicit null is absence. An inline empty object is ambiguous and stays rejected.
                save=Parse<OperationSave>(e.payload);
                if(save!=null && save.schema>1)throw new NotSupportedException("Versión interior futura; se conserva la información.");
                if(Member(e.payload,"schema")!="1")throw new InvalidDataException("Versión interior legada ausente o inválida.");
                string profile=Member(e.payload,"profile");
                if(profile==null || !profile.StartsWith("{",StringComparison.Ordinal) || Member(profile,"id")==null)throw new InvalidDataException("Perfil legado sin identidad explícita.");
                string run=Member(e.payload,"run");
                if(run==null)throw new InvalidDataException("Guardado legado sin indicador de expedición; se requiere recuperación explícita.");
                if(save!=null && run=="null")save.run=null;
                else if(save==null || save.run==null || !run.StartsWith("{",StringComparison.Ordinal))throw new InvalidDataException("Expedición legada inválida.");
                if(save!=null && save.run!=null && string.IsNullOrEmpty(save.run.refundAfter))save.run.refundBefore=null;
                else if(save!=null && save.run!=null && Member(run,"refundBefore")=="null")save.run.refundBefore=null;
            }
            else
            {
                var disk=Parse<SaveDocument>(e.payload);
                if(disk!=null && disk.modelSchema>1)throw new NotSupportedException("Versión interior futura; se conserva la información.");
                if(disk==null || disk.profileJson==null || disk.runJson==null)throw new InvalidDataException("Falta perfil o indicador de expedición.");
                if(Member(disk.profileJson,"id")==null)throw new InvalidDataException("Perfil sin identidad explícita.");
                save=new OperationSave{schema=disk.modelSchema,profile=Parse<CampaignProfile>(disk.profileJson),
                    textScale=disk.textScale,damageHelp=disk.damageHelp,enemyTempo=disk.enemyTempo,reduceFlashes=disk.reduceFlashes,run=null};
                if(disk.runJson.Length>0)
                {
                    var r=Parse<RunDocument>(disk.runJson);
                    if(r==null || r.refundBeforeJson==null || r.refundAfter==null)throw new InvalidDataException("Expedición o recibo incompletos.");
                    save.run=new RunSave{id=r.id,shell=r.shell,session=r.session,economy=r.economy,restoration=r.restoration,h08Exploration=r.h08Exploration,h08Version=r.h08Version,foundryApproach=r.foundryApproach,operation=r.operation,reservoir=r.reservoir,livingRoute=r.livingRoute,archive=r.archive,vivero=r.vivero,
                        refundBefore=r.refundBeforeJson.Length==0?null:Parse<BetaSnapshot>(r.refundBeforeJson),refundAfter=r.refundAfter.Length==0?null:r.refundAfter};
                }
            }
            if(save!=null && save.schema>1)throw new NotSupportedException("Versión interior futura; se conserva la información.");
            if(save!=null && save.run!=null && save.run.h08Version>1)throw new NotSupportedException("Versión de exploración futura; se conserva el intento.");
            if(save!=null && save.run!=null && (int)save.run.foundryApproach>2)
                throw new NotSupportedException("Decisión de Fundición de una versión futura; se conserva el intento.");
            if(save!=null && save.profile!=null && save.profile.worldVersion>1)throw new NotSupportedException("Versión narrativa futura; se conserva el perfil.");
            if(save?.profile!=null && (int)save.profile.ending>2)throw new NotSupportedException("Elección de epílogo de una versión futura; se conserva la partida.");
            if(save!=null && save.run!=null && (int)save.run.operation>4)throw new NotSupportedException("Operación de una versión futura.");
            if(save==null || !save.Validate() || e.schema!=1 && e.schema<DiskVersion(save) || e.schema==1 && DiskVersion(save)>=3)
                throw new InvalidDataException("Estado o versión interior incompatible.");
            if(save.run!=null && ((save.run.refundBefore==null)!=string.IsNullOrEmpty(save.run.refundAfter) ||
                save.run.refundBefore!=null && !BetaState.TryRestore(save.run.refundBefore,out _)))throw new InvalidDataException("Recibo de taller inválido; no se descarta la expedición.");
            return save;
        }
        // Locate a top-level member, skipping quoted strings and nested objects. Never use id==empty
        // to infer absence, nor a regex that can match a nested key or text inside a string.
        static string Member(string json,string key)
        {
            int i=0;Skip(json,ref i);if(i>=json.Length || json[i++]!='{')throw new InvalidDataException("Se esperaba un objeto JSON.");
            string found=null;bool seen=false;
            while(true)
            {
                Skip(json,ref i);if(i>=json.Length)throw new InvalidDataException("Objeto incompleto.");
                if(json[i]=='}')return found;
                int start=i;StringEnd(json,ref i);string name=JsonUtility.FromJson<KeyName>("{\"name\":"+json.Substring(start,i-start)+"}").name;
                Skip(json,ref i);if(i>=json.Length || json[i++]!=':')throw new InvalidDataException("Miembro sin valor.");
                Skip(json,ref i);start=i;ValueEnd(json,ref i);string value=json.Substring(start,i-start).Trim();
                if(name==key){if(seen)throw new InvalidDataException("Miembro ambiguo duplicado: "+key);seen=true;found=value;}
                Skip(json,ref i);if(i>=json.Length)throw new InvalidDataException("Objeto incompleto.");
                if(json[i]=='}')return found;
                if(json[i++]!=',')throw new InvalidDataException("Separador JSON inválido.");
            }
        }
        [Serializable] class KeyName{public string name;}
        static void Skip(string s,ref int i){while(i<s.Length && char.IsWhiteSpace(s[i]))i++;}
        static void StringEnd(string s,ref int i)
        {
            if(i>=s.Length || s[i++]!='"')throw new InvalidDataException("Se esperaba texto JSON.");
            while(i<s.Length){char c=s[i++];if(c=='"')return;if(c=='\\'){if(i>=s.Length)break;i++;}}
            throw new InvalidDataException("Texto JSON incompleto.");
        }
        static void ValueEnd(string s,ref int i)
        {
            if(i>=s.Length)throw new InvalidDataException("Valor ausente.");
            if(s[i]=='"'){StringEnd(s,ref i);return;}
            if(s[i]=='{' || s[i]=='[')
            {
                char end=s[i++]=='{'?'}':']';
                while(true){Skip(s,ref i);if(i>=s.Length)throw new InvalidDataException("Valor anidado incompleto.");if(s[i]==end){i++;return;}if(s[i]=='"')StringEnd(s,ref i);else if(s[i]=='{' || s[i]=='[')ValueEnd(s,ref i);else i++;}
            }
            int start=i;while(i<s.Length && s[i]!=',' && s[i]!='}')i++;
            if(i==start)throw new InvalidDataException("Valor ausente.");
        }
    }
}
