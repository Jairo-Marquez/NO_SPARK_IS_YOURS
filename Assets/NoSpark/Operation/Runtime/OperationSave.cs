using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using NoSpark.StageA;
using NoSpark.ViveroBeta;
using UnityEngine;
namespace NoSpark.Operation
{
    [Serializable] public class CampaignProfile
    {
        public string id=Guid.NewGuid().ToString("N");
        public bool firstRescue,foundryRestored,tutorialSeen;
        public bool viveroClue,foundryClue,viveroResearch,foundryResearch;
        // 0: legacy profile; 1: additive World narrative fields.
        public int worldVersion;public string[] worldSeen;
        public int shell;
        public bool CanUse(int choice)=>choice==0 || choice==1 && firstRescue || choice==2 && foundryRestored;
        public bool Select(int choice){if(!CanUse(choice))return false;shell=choice;return true;}
        public float Maximum=>shell==1?80:shell==2?120:100;
        public float Regen=>shell==2?6:8;
    }
    // Additive attempt data. Zero also represents saves written before H10.
    public enum FoundryApproach { Unset = 0, Personal = 1, Ceded = 2 }

    [Serializable] public class RunSave
    {
        public string id;public int shell;public SessionCheckpoint session;public BetaSnapshot economy;
        public bool h08Exploration;public int h08Version;
        public FoundryApproach foundryApproach;
        public BetaSnapshot refundBefore;public string refundAfter;public bool[] restoration=new bool[3];
    }
    [Serializable] public class OperationSave
    {
        public int schema=1;public CampaignProfile profile=new CampaignProfile();public RunSave run;
        public float textScale=1,damageHelp=1,enemyTempo=1;public bool reduceFlashes=true;
        public bool Validate()
        {
            if(schema!=1 || profile==null || string.IsNullOrEmpty(profile.id) || !profile.CanUse(profile.shell) || !Allowed(damageHelp,new[]{1f,.75f,.5f,.25f}) || !Allowed(enemyTempo,new[]{1f,.9f,.8f}) || textScale<1 || textScale>1.5f)return false;
            if(run==null)return true;
            if(string.IsNullOrEmpty(run.id) || run.shell<0 || run.shell>2 || !profile.CanUse(run.shell) || run.session==null || !run.session.Validate(16) || run.restoration==null || run.restoration.Length!=3 || !BetaState.TryRestore(run.economy,out var state) || state.Ended)return false;
            var progress=new NoSpark.Core.JourneyProgress(16,3,new[]{11},new[]{8});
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
            int room=run.session.room%8;
            if((run.session.phase==(int)TrialPhase.Cleared || run.session.phase==(int)TrialPhase.Workshop) && Array.IndexOf(run.economy.paid,room)<0)return false;
            if(run.session.phase==(int)TrialPhase.Entry && run.economy.paid.Length!=0)return false;
            return true;
        }
        static bool Allowed(float f,float[] values)=>Array.IndexOf(values,f)>=0;
    }
    // Domain schema remains 1. Disk schema 2 encodes optional objects as JSON strings.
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
        public string refundBeforeJson,refundAfter;public bool[] restoration;
    }
    public sealed class OperationSaveStore
    {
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
                    restoration=r.restoration,h08Exploration=r.h08Exploration,h08Version=r.h08Version,foundryApproach=r.foundryApproach,refundBeforeJson=r.refundBefore==null?"":JsonUtility.ToJson(r.refundBefore),refundAfter=r.refundAfter??""});
            }
            var disk=new SaveDocument{modelSchema=save.schema,profileJson=JsonUtility.ToJson(save.profile),runJson=runJson,
                textScale=save.textScale,damageHelp=save.damageHelp,enemyTempo=save.enemyTempo,reduceFlashes=save.reduceFlashes};
            string payload=JsonUtility.ToJson(disk);
            string result=JsonUtility.ToJson(new SaveEnvelope{schema=2,payload=payload,sha256=Hash(payload)});
            Decode(result); // Verify the actual representation, not only the object before serialization.
            return result;
        }
        public void Write(OperationSave save)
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
            if(e.schema>2)throw new NotSupportedException("Versión futura de guardado; no se sobrescribe ni se sustituye por un respaldo antiguo.");
            if(e.schema!=1 && e.schema!=2)throw new InvalidDataException("Versión de guardado inválida.");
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
                    save.run=new RunSave{id=r.id,shell=r.shell,session=r.session,economy=r.economy,restoration=r.restoration,h08Exploration=r.h08Exploration,h08Version=r.h08Version,foundryApproach=r.foundryApproach,
                        refundBefore=r.refundBeforeJson.Length==0?null:Parse<BetaSnapshot>(r.refundBeforeJson),refundAfter=r.refundAfter.Length==0?null:r.refundAfter};
                }
            }
            if(save!=null && save.schema>1)throw new NotSupportedException("Versión interior futura; se conserva la información.");
            if(save!=null && save.run!=null && save.run.h08Version>1)throw new NotSupportedException("Versión de exploración futura; se conserva el intento.");
            if(save!=null && save.run!=null && (int)save.run.foundryApproach>2)
                throw new NotSupportedException("Decisión de Fundición de una versión futura; se conserva el intento.");
            if(save!=null && save.profile!=null && save.profile.worldVersion>1)throw new NotSupportedException("Versión narrativa futura; se conserva el perfil.");
            if(save==null || !save.Validate())throw new InvalidDataException("Estado o versión interior incompatible.");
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
