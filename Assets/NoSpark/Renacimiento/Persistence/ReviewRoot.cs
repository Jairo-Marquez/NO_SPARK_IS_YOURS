using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
namespace NoSpark.Renacimiento.Persistence
{
    // One review environment, not another save model/repository. No filesystem access on import.
    public static partial class ReviewRoot
    {
#if NOSPARK_V4_PLAYER && !UNITY_EDITOR
        public const string AuthorizedParent="";
#else
        public const string AuthorizedParent="D:/Unity/OperacionForja/F03.1/ReviewRuns";
#endif
        const string MarkerName="review-environment.json";
        static FileStream writer;static string root;static int repositories;static string portableParent;
        // Explicit opt-in for UMBRAL only; legacy callers retain the fixed F03.1 guard.
        public static void UsePortableParent(string value){
            if(IsConfigured||repositories!=0||portableParent!=null)throw new InvalidOperationException("Parent selection requires released storage");
            string full=Normalize(value);
            if(Path.GetFileName(full)!="ReviewRuns"||Path.GetFileName(Path.GetDirectoryName(full))!="UmbralData")throw new ArgumentException("Dedicated UmbralData/ReviewRuns required");
            NoReparse(full);portableParent=full;
        }
        static readonly HashSet<string> accesses=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static bool IsConfigured=>writer!=null;
        public static string Root {get{Require();return root;}}
        public static string Fixtures=>Area(LocalPlayer?"Historia":"Fixtures");
        public static string Telemetry=>Area("Telemetry");
        public static string Captures=>Area("Captures");
        public static string Evidence=>Area("Evidence");
        public static string[] Accesses=>new List<string>(accesses).ToArray();
        [DataContract] sealed class Identity
        {
            [DataMember] public string Kind="NoSpark.Forja.Review";
            [DataMember] public int Version=1;
            [DataMember] public string Id;
            [DataMember] public string CanonicalRoot;
            [DataMember] public string Checksum;
            [DataMember(EmitDefaultValue=false)] public string Owner;
        }
        static string Hash(string s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","").ToLowerInvariant();}
        static string Normalize(string value)
        {
            if(string.IsNullOrWhiteSpace(value)||!Path.IsPathRooted(value)||value.Length<3||value[1]!=':'||(value[2]!='/'&&value[2]!='\\'))throw new ArgumentException("Absolute drive path required");
            var parts=value.Replace('\\','/').Split('/');
            foreach(var p in parts)if(p=="."||p=="..")throw new ArgumentException("Navigation segments rejected");
            string full=Path.GetFullPath(value).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if(full.IndexOf(':',2)>=0)throw new ArgumentException("Alternate streams rejected");
            return full;
        }
        static bool ChildOf(string child,string parent)=>child.StartsWith(parent+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
        public static string ValidateRoot(string value)
        {
            string full=Normalize(value),parent=Normalize(portableParent??AuthorizedParent);
            if(!ChildOf(full,parent)||!string.Equals(Path.GetDirectoryName(full),parent,StringComparison.OrdinalIgnoreCase))throw new ArgumentException("Review root must be a direct child of the selected review parent");
            string id=Path.GetFileName(full);
            if(id.Length<1||id.Length>80)throw new ArgumentException("Invalid review id");
            foreach(char c in id)if(!((c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='-'))throw new ArgumentException("Review id must be ASCII alphanumeric/hyphen");
            return full; // Historical/exterior paths rejected before even checking their existence.
        }
        static void Probe(string path)
        {
            accesses.Add(path);
            var attributes=File.GetAttributes(path);
            if((attributes&FileAttributes.ReparsePoint)!=0)throw new ArgumentException("Reparse point rejected: "+path);
        }
        static void NoReparse(string path)
        {
            for(var p=new DirectoryInfo(path);p!=null;p=p.Parent)
            {
                // File.GetAttributes also sees dangling links; File/Directory.Exists alone does not.
                try{Probe(p.FullName);}catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
            }
        }
        static void CheckIdentity(string full,string marker)
        {
            accesses.Add(marker);Identity identity;
            if(new FileInfo(marker).Length>16384)throw new InvalidDataException();
            using(var f=new FileStream(marker,FileMode.Open,FileAccess.Read,FileShare.Read))identity=(Identity)new DataContractJsonSerializer(typeof(Identity)).ReadObject(f);
            if(identity==null||identity.Kind!=IdentityKind||identity.Version!=1||identity.CanonicalRoot!=full||
                identity.Id!=Path.GetFileName(full)||identity.Owner!=owner||identity.Checksum!=IdentityHash(full,identity.Id))throw new InvalidDataException("Unknown/incompatible review environment identity");
        }
        public static void Configure(string value,bool reopen)
        {
            if(IsConfigured)throw new InvalidOperationException("Review root is immutable until explicitly released");
            string full=ValidateRoot(value);NoReparse(full);
            accesses.Add(full);bool exists=Directory.Exists(full);
            if(reopen&&!exists)throw new ArgumentException("Explicit reopen requires identified existing review environment");
            if(!reopen&&(exists||File.Exists(full)))throw new ArgumentException("New review requires a new directory");
            if(!reopen)Directory.CreateDirectory(full);
            NoReparse(full);
            FileStream acquired=null;
            try
            {
                string lease=Path.Combine(full,Lease),marker=Path.Combine(full,Marker);
                NoReparse(lease);NoReparse(marker);
                if(reopen){CheckIdentity(full,marker);VerifyLocalDirectory(full);} // Unknown directories are rejected without creating a lock/file.
                accesses.Add(lease);
                acquired=new FileStream(lease,reopen?FileMode.OpenOrCreate:FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None);
                if(reopen)
                {
                    CheckIdentity(full,marker);VerifyLocalDirectory(full);
                }
                else
                {
                    var identity=new Identity{Kind=IdentityKind,Owner=owner,Id=Path.GetFileName(full),CanonicalRoot=full};
                    identity.Checksum=IdentityHash(full,identity.Id);
                    accesses.Add(marker);using(var f=new FileStream(marker,FileMode.CreateNew,FileAccess.Write,FileShare.None)){new DataContractJsonSerializer(typeof(Identity)).WriteObject(f,identity);f.Flush(true);}
                }
                root=full;writer=acquired;acquired=null;
                if(LocalPlayer) Area("Historia");
                else foreach(string area in new[]{"Fixtures","Telemetry","Captures","Evidence"})Area(area);
            }
            catch{writer?.Dispose();writer=null;root=null;throw;}
            finally{acquired?.Dispose();}
        }
        public static void Require(){if(!IsConfigured)throw new InvalidOperationException("Storage blocked: explicit --review-root and valid review environment required");}
        static string Area(string name){Require();string path=Path.Combine(root,name);NoReparse(path);accesses.Add(path);Directory.CreateDirectory(path);return path;}
        public static string ValidateChild(string value,string parent)
        {
            Require();string full=Normalize(value),basePath=Normalize(parent);
            if((basePath!=root&&!ChildOf(basePath,root))||!ChildOf(full,basePath))throw new ArgumentException("Explicit child of the configured review area required");
            NoReparse(full);return full;
        }
        internal static void RepositoryOpened(){Require();repositories++;}
        internal static void RepositoryClosed(){repositories--;}
        public static void Release()
        {
            if(repositories!=0)throw new InvalidOperationException("Close fixture repositories before releasing review environment");
            writer?.Dispose();writer=null;root=null;portableParent=null;owner=null;LocalPlayer=false;
        }
    }
}
