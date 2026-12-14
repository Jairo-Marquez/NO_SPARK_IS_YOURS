using System;
using System.IO;
using System.Text;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
namespace NoSpark.Renacimiento.Persistence
{
    public enum StorageFault { None,BeforeReplace,AccessDenied,NoSpace,IncompleteTemporary }
    public sealed class UnsupportedSnapshotException:IOException {public UnsupportedSnapshotException(string message):base(message){} }
    [DataContract] public sealed class Envelope
    {[DataMember]public int Version=1;[DataMember]public string Payload;[DataMember]public string Sha256;}
    public sealed class FixtureRepository:ISnapshotRepository
    {
        public static string AllowedRoot=>ReviewRoot.Fixtures;
        readonly string path,expectedContent;FileStream lease;bool disposed;public StorageFault Fault {get;set;}
        public bool Recovered {get;private set;}public string PathName=>path;
        public FixtureRepository(string directory,string expectedContent=null)
        {
            this.expectedContent=expectedContent;string full=ReviewRoot.ValidateChild(directory,AllowedRoot);
            Directory.CreateDirectory(full);path=Path.Combine(full,ReviewRoot.LocalPlayer?"historia.json":"r04-synthetic.json");
            ReviewRoot.ValidateChild(Path.Combine(full,"writer.lock"),AllowedRoot);
            lease=new FileStream(Path.Combine(full,"writer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            ReviewRoot.RepositoryOpened();
        }
        static string Hash(string s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","").ToLowerInvariant();}
        internal static string Json<T>(T value){using(var m=new MemoryStream()){new DataContractJsonSerializer(typeof(T)).WriteObject(m,value);return Encoding.UTF8.GetString(m.ToArray());}}
        internal static T Parse<T>(string value){try{using(var m=new MemoryStream(Encoding.UTF8.GetBytes(value)))return (T)new DataContractJsonSerializer(typeof(T)).ReadObject(m);}catch(Exception e) when(e is SerializationException||e is ArgumentException){throw new InvalidDataException("Malformed synthetic snapshot",e);}}
        public static string Encode(SaveData state){if(state==null||!state.Valid())throw new InvalidDataException("Invalid candidate snapshot");string body=Json(state);return Json(new Envelope{Payload=body,Sha256=Hash(body)});}
        public static SaveData Decode(string text)
        {
            var e=Parse<Envelope>(text);if(e==null)throw new InvalidDataException("Missing envelope");if(e.Version!=1)throw new UnsupportedSnapshotException("Unknown disk schema; bytes preserved");
            if(e.Payload==null||e.Sha256!=Hash(e.Payload))throw new InvalidDataException("Checksum mismatch");
            var d=Parse<SaveData>(e.Payload);if(d==null)throw new InvalidDataException("Missing model");
            if(d.Schema!=2||(d.Content!=StableIds.Content&&d.Content!=WorldGraph.FoundryContent&&d.Content!=WorldGraph.ExpeditionContent&&d.Content!=WorldGraph.DownstreamContent&&d.Content!=WorldGraph.ArchiveRunContent&&d.Content!=WorldGraph.ExpansionContent&&d.Content!=WorldGraph.EcosContent&&d.Content!=WorldGraph.FinalContent&&d.Content!=WorldGraph.EvolutionContent&&d.Content!=WorldGraph.CosturaContent&&d.Content!=WorldGraph.TesituraContent))throw new UnsupportedSnapshotException("Unknown model/content schema; preserved");
            if(!d.Valid())throw new UnsupportedSnapshotException("Unknown identifiers or invalid model; no destructive fallback");return d;
        }
        void Ensure(){if(disposed)throw new ObjectDisposedException(nameof(FixtureRepository));ReviewRoot.ValidateChild(path,AllowedRoot);ReviewRoot.ValidateChild(path+".bak",AllowedRoot);}
        SaveData ReadSnapshot(string file){
            // Bound allocation before decoding corrupt/hostile files, while preserving their bytes.
            if(new FileInfo(file).Length>8*1024*1024)throw new UnsupportedSnapshotException("Snapshot exceeds the supported size; bytes preserved");
            var d=Decode(File.ReadAllText(file));
            if(expectedContent!=null&&d.Content!=expectedContent)throw new UnsupportedSnapshotException("Incompatible campaign content; bytes preserved, no fallback or migration");
            return d;
        }
        public SaveData Load()
        {
            Ensure();Recovered=false;
            if(File.Exists(path))try{return ReadSnapshot(path);}catch(UnsupportedSnapshotException){throw;}catch(InvalidDataException){ }
            if(File.Exists(path+".bak")){var d=ReadSnapshot(path+".bak");Recovered=true;return d;}
            if(File.Exists(path))throw new InvalidDataException("Primary invalid and no valid backup; no new profile created");
            return new SaveData{Content=expectedContent??StableIds.Content}; // absent files only; incomplete .tmp is never treated as committed
        }
        public SaveData Commit(SaveData candidate,long expectedRevision)
        {
            Ensure();if(expectedContent!=null&&candidate!=null&&candidate.Content!=expectedContent)throw new UnsupportedSnapshotException("Foreign candidate content; existing bytes preserved");var previous=Load();if(previous.Revision!=expectedRevision)throw new InvalidOperationException("Stale revision");
            if(candidate.Revision!=expectedRevision)throw new InvalidOperationException("Candidate revision mismatch");
            var next=candidate.Copy();next.Revision=expectedRevision+1;string encoded=Encode(next);
            if(Fault==StorageFault.AccessDenied)throw new UnauthorizedAccessException("Simulated fixture access denial");
            if(Fault==StorageFault.NoSpace)throw new IOException("Simulated fixture disk full");
            string tmp=path+".tmp-"+Guid.NewGuid().ToString("N");
            try{
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){byte[] b=Encoding.UTF8.GetBytes(Fault==StorageFault.IncompleteTemporary?"{incomplete":encoded);f.Write(b,0,b.Length);f.Flush(true);}
                if(Fault==StorageFault.IncompleteTemporary)throw new IOException("Simulated incomplete temporary; never committed");
                Decode(File.ReadAllText(tmp));
                if(Fault==StorageFault.BeforeReplace)throw new IOException("Simulated replacement failure");
                bool principalValid=false;if(File.Exists(path))try{Decode(File.ReadAllText(path));principalValid=true;}catch(InvalidDataException){}
                if(File.Exists(path))File.Replace(tmp,path,principalValid?path+".bak":null);else File.Move(tmp,path);
                return next;
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        public void Dispose(){if(disposed)return;disposed=true;lease?.Dispose();lease=null;ReviewRoot.RepositoryClosed();}
    }
}
