using System;
using System.IO;
using System.Text;
using System.Globalization;

namespace NoSpark.Renacimiento.Persistence
{
    // Independent lifetime record. An arena run still ends on leaving the arena.
    // It shares the current root lease. It never opens a campaign repository.
    public static partial class ReviewRoot
    {
        [Serializable]
        public sealed class SurvivalRecord
        {
            public int Version=1, BestScore, BestWave;
            public bool Victory;
            public long Revision;
            public string Checksum;
            string Digest() => Hash(string.Format(CultureInfo.InvariantCulture,
                "Noria/{0}/{1}/{2}/{3}/{4}", Version, Revision, BestScore, BestWave, Victory));
            internal void Seal() => Checksum=Digest();
            internal bool Valid => Version==1 && Revision>0 && BestScore>=0 && BestWave>=1 &&
                BestWave<=67 && (!Victory || BestWave==67) && Checksum==Digest();
        }

        static string ArenaPath => ValidateChild(Path.Combine(Root,"supervivencia.json"),Root);
        static SurvivalRecord ReadRecord(string path)
        {
            if (new FileInfo(path).Length>4096) throw new UnsupportedSnapshotException("Registro no reconocido.");
            var record=FixtureRepository.Parse<SurvivalRecord>(File.ReadAllText(path));
            if (record != null && record.Version!=1) throw new UnsupportedSnapshotException("Versión desconocida.");
            if (record == null || !record.Valid) throw new InvalidDataException("Registro dañado.");
            return record;
        }

        public static SurvivalRecord ReadSurvival(out bool recovered)
        {
            string path=ArenaPath, backup=ValidateChild(path+".bak",Root);
            recovered=false;
            if (File.Exists(path))
            {
                try { return ReadRecord(path); }
                catch (InvalidDataException) when (File.Exists(backup)) { }
            }
            if (!File.Exists(backup)) return new SurvivalRecord();
            var record=ReadRecord(backup);
            recovered=true;
            return record;
        }

        public static SurvivalRecord RecordSurvival(int score,int wave,bool won,long expectedRevision)
        {
            var prior=ReadSurvival(out bool recovered);
            if (prior.Revision!=expectedRevision) throw new InvalidOperationException("Registro desactualizado.");
            if (score<0 || wave<1 || wave>67 || won && wave!=67) throw new ArgumentException("Resultado inválido.");
            if (score<=prior.BestScore && wave<=prior.BestWave && (!won || prior.Victory)) return prior;
            var record=new SurvivalRecord {
                Revision=checked(prior.Revision+1), BestScore=Math.Max(prior.BestScore,score),
                BestWave=Math.Max(prior.BestWave,wave), Victory=prior.Victory || won
            };
            record.Seal();
            var path=ArenaPath;
            var temporary=ValidateChild(path+".tmp-"+Guid.NewGuid().ToString("N"),Root);
            try
            {
                using (var f=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    var bytes=Encoding.UTF8.GetBytes(FixtureRepository.Json(record));
                    f.Write(bytes,0,bytes.Length);
                    f.Flush(true);
                }
                if (ReadRecord(temporary).Checksum!=record.Checksum) throw new InvalidDataException();
                if (File.Exists(path)) File.Replace(temporary,path,recovered?null:path+".bak");
                else File.Move(temporary,path);
                return record;
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
