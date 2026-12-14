using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;

namespace NoSpark.Renacimiento.Persistence
{
    public static partial class ReviewRoot
    {
        public static bool LocalPlayer { get; private set; }
        static string owner;
        const string PlayerKind = "NoSparkIsYours.Trama.V4";
        static string IdentityKind => LocalPlayer ? PlayerKind : "NoSpark.Forja.Review";
        static string IdentityHash(string full, string id) =>
            Hash(IdentityKind + "\n1\n" + full + "\n" + id + (LocalPlayer ? "\n" + owner : ""));
        static string Marker => LocalPlayer ? "perfil.json" : MarkerName;
        static string Lease => LocalPlayer ? ".escritor.lock" : ".review-writer.lock";

        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("advapi32.dll")] static extern bool GetTokenInformation(IntPtr token, int kind,
            IntPtr data, int size, out int length);
        [DllImport("advapi32.dll")] static extern int GetLengthSid(IntPtr sid);

        // Read only the Windows account SID of this process. Neither user name nor
        // account identifier is placed in the marker, only a product-specific hash.
        static string Owner()
        {
            const uint query = 8;
            const int tokenUser = 1;
            if (!OpenProcessToken(GetCurrentProcess(),query,out var token)) throw new UnauthorizedAccessException();
            IntPtr data=IntPtr.Zero;
            try
            {
                GetTokenInformation(token,tokenUser,IntPtr.Zero,0,out int bytes);
                if (bytes < IntPtr.Size || bytes > 8192) throw new UnauthorizedAccessException();
                data=Marshal.AllocHGlobal(bytes);
                if (!GetTokenInformation(token,tokenUser,data,bytes,out _)) throw new UnauthorizedAccessException();
                IntPtr sid=Marshal.ReadIntPtr(data);
                int count=GetLengthSid(sid);
                if (count<=0 || count>bytes) throw new UnauthorizedAccessException();
                byte[] value=new byte[count];
                Marshal.Copy(sid,value,0,count);
                return Hash(PlayerKind + "\n" + Convert.ToBase64String(value));
            }
            finally
            {
                if (data!=IntPtr.Zero) Marshal.FreeHGlobal(data);
                CloseHandle(token);
            }
        }

        // The caller supplies neither a path nor a profile id. Resolve the OS local
        // data folder, including the per-process Windows environment used in isolation.
        public static string PlayerDirectory()
        {
            string local = Environment.GetEnvironmentVariable("LOCALAPPDATA");
            string system = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(local)) local = system;
            string folder = Normalize(local);
            if (!string.Equals(folder,system,StringComparison.OrdinalIgnoreCase) &&
                !folder.EndsWith(Path.DirectorySeparatorChar + "AppData" + Path.DirectorySeparatorChar + "Local",
                    StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("La carpeta local de Windows no es válida.");
            return Path.Combine(folder, "NoSparkIsYours", "Trama", "V4");
        }

        public static void ConfigurePlayer()
        {
            if (IsConfigured || repositories != 0 || portableParent != null)
                throw new InvalidOperationException("Ya hay un perfil en uso.");
            string full = PlayerDirectory();
            NoReparse(full);
            owner = Owner();
            portableParent = Path.GetDirectoryName(full);
            LocalPlayer = true;
            try
            {
                Configure(full, Directory.Exists(full));
            }
            catch
            {
                Release();
                throw;
            }
        }

        // Refuse foreign files and reparse points before opening or creating the writer.
        // An interrupted new game can leave its own directory with just a lock/temp.
        static void VerifyLocalDirectory(string full)
        {
            if (!LocalPlayer) return;
            foreach (string entry in Directory.EnumerateFileSystemEntries(full))
            {
                Probe(entry);
                string id = Path.GetFileName(entry);
                bool directory = Directory.Exists(entry);
                if (directory && id == "Historia") { VerifyHistory(entry); continue; }
#if DEVELOPMENT_BUILD || UNITY_EDITOR
                if (directory && (id == "Evidence" || id == "Captures" || id == "Telemetry")) continue;
#endif
                if (!directory && (id == Lease || id == Marker || id == "trama-options.json" ||
                    id == "trama-options.json.bak" || id == "supervivencia.json" || id == "supervivencia.json.bak" ||
                    TemporaryOf(id, "trama-options.json") || TemporaryOf(id, "supervivencia.json"))) continue;
                throw new InvalidDataException("Hay contenido desconocido en la carpeta del juego.");
            }
        }

        static bool TemporaryOf(string name, string file) =>
            name.StartsWith(file+".tmp-",StringComparison.Ordinal) &&
            Guid.TryParseExact(name.Substring(file.Length+5), "N", out _);

        static void VerifyHistory(string root)
        {
            foreach (string area in Directory.EnumerateFileSystemEntries(root))
            {
                Probe(area);
                if (!Directory.Exists(area) || Path.GetFileName(area) != "Profiles") throw new InvalidDataException();
                foreach (string profile in Directory.EnumerateFileSystemEntries(area))
                {
                    Probe(profile);
                    string id = Path.GetFileName(profile);
                    if (!Directory.Exists(profile) || id.Length != 30 || id[17]!='-' ||
                        !long.TryParse(id.Substring(0,17), out _) ||
                        !long.TryParse(id.Substring(18), System.Globalization.NumberStyles.HexNumber,
                            System.Globalization.CultureInfo.InvariantCulture, out _)) throw new InvalidDataException();
                    foreach (string file in Directory.EnumerateFileSystemEntries(profile))
                    {
                        Probe(file);
                        string name = Path.GetFileName(file);
                        if (Directory.Exists(file) || name != "writer.lock" && name != "historia.json" &&
                            name != "historia.json.bak" && !TemporaryOf(name,"historia.json"))
                            throw new InvalidDataException("Hay un archivo desconocido junto a la partida.");
                    }
                }
            }
        }

        public static string Explain(Exception e)
        {
            string reason = e is UnauthorizedAccessException ? "Windows ha denegado el acceso de escritura." :
                e is InvalidDataException || e is SerializationException || e is ArgumentException ||
                e is UnsupportedSnapshotException || e is FileNotFoundException
                ? "La carpeta o el perfil no se reconocen para esta cuenta." :
                e is IOException ? "Comprueba si el juego ya está abierto y si hay espacio para guardar." :
                "No se ha podido validar el almacenamiento.";
            return reason + " Se han conservado los datos. Cierra el juego y vuelve a intentarlo.";
        }
    }
}
