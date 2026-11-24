using System;
using System.IO;
using System.Text;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
namespace NoSpark.Renacimiento.Persistence {
 // Explicit transfer of one identified profile. Never discovers or rewrites source environments.
 public static class ProfileTransfer {
  [DataContract] sealed class Bundle {
   [DataMember] public int Version=1;
   [DataMember] public string Id,Primary,Backup,Checksum;
  }
  static string Hash(Bundle b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(b.Version+"\n"+b.Id+"\n"+b.Primary+"\n"+b.Backup))).Replace("-","").ToLowerInvariant();}
  static void Id(string id){if(string.IsNullOrEmpty(id)||id.Length>80)throw new ArgumentException("Identidad de perfil inválida");foreach(char c in id)if(!((c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='-'))throw new ArgumentException("Identidad de perfil inválida");}
  static string Profile(string id){Id(id);return ReviewRoot.ValidateChild(Path.Combine(FixtureRepository.AllowedRoot,"Profiles",id),FixtureRepository.AllowedRoot);}
  public static string Export(string id,string expectedContent){
   string profile=Profile(id);if(!Directory.Exists(profile))throw new DirectoryNotFoundException("Perfil inexistente");
   string output=ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Evidence,"transfer-"+id+".json"),ReviewRoot.Evidence);
   using(var repo=new FixtureRepository(profile,expectedContent)){
    repo.Load();var primary=File.ReadAllText(repo.PathName);var state=FixtureRepository.Decode(primary);if(state.Content!=expectedContent)throw new InvalidDataException("Contenido incompatible");
    string backupPath=ReviewRoot.ValidateChild(repo.PathName+".bak",FixtureRepository.AllowedRoot);string backup=File.Exists(backupPath)?File.ReadAllText(backupPath):null;
    if(backup!=null&&FixtureRepository.Decode(backup).Content!=expectedContent)throw new InvalidDataException("Respaldo incompatible");
    var bundle=new Bundle{Id=id,Primary=primary,Backup=backup};bundle.Checksum=Hash(bundle);
    using(var f=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None)){new DataContractJsonSerializer(typeof(Bundle)).WriteObject(f,bundle);f.Flush(true);}
   }return output;
  }
  public static string Import(string filename,string expectedContent){
   if(string.IsNullOrEmpty(filename)||Path.GetFileName(filename)!=filename||filename.IndexOf(':')>=0)throw new ArgumentException("Coloca el paquete en Evidence y usa sólo su nombre");
   string input=ReviewRoot.ValidateChild(Path.Combine(ReviewRoot.Evidence,filename),ReviewRoot.Evidence);
   if(new FileInfo(input).Length>20*1024*1024)throw new InvalidDataException("Paquete demasiado grande");
   Bundle b;using(var f=File.OpenRead(input))b=(Bundle)new DataContractJsonSerializer(typeof(Bundle)).ReadObject(f);
   if(b==null||b.Version!=1)throw new UnsupportedSnapshotException("Versión de transferencia incompatible; datos conservados");
   Id(b.Id);if(b.Checksum!=Hash(b))throw new InvalidDataException("Checksum de transferencia inválido");
   if(FixtureRepository.Decode(b.Primary).Content!=expectedContent||b.Backup!=null&&FixtureRepository.Decode(b.Backup).Content!=expectedContent)throw new UnsupportedSnapshotException("Campaña incompatible; datos conservados");
   string target=Profile(b.Id);if(Directory.Exists(target)||File.Exists(target))throw new IOException("El perfil ya existe; no se sobrescribe ni duplica");
   string stage=ReviewRoot.ValidateChild(Path.Combine(FixtureRepository.AllowedRoot,"Transfers",Guid.NewGuid().ToString("N")),FixtureRepository.AllowedRoot);Directory.CreateDirectory(stage);
   Write(Path.Combine(stage,"r04-synthetic.json"),b.Primary);if(b.Backup!=null)Write(Path.Combine(stage,"r04-synthetic.json.bak"),b.Backup);
   Directory.CreateDirectory(Path.GetDirectoryName(target));Directory.Move(stage,target);return target;
  }
  static void Write(string file,string value){ReviewRoot.ValidateChild(file,FixtureRepository.AllowedRoot);using(var f=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){var bytes=Encoding.UTF8.GetBytes(value);f.Write(bytes,0,bytes.Length);f.Flush(true);}}
 }
}
