using System;
using System.IO;
using System.Security.Cryptography;
using NoSpark.H19Gameplay.Editor;
using UnityEngine;
namespace NoSpark.H20Gameplay.Editor
{
    public static class H20WindowsBuild
    {
        [Serializable] sealed class Receipt {public string baseCommit,unity,utc,result,executable,sha256,h19Receipt;}
        [Serializable] sealed class Prior {public string result,executable;public bool configurationUnchanged;}
        public static void Run()
        {
            string output=Environment.GetEnvironmentVariable("NOSPARK_H20_BUILD_DIR");
            if(string.IsNullOrWhiteSpace(output))throw new InvalidOperationException("Set NOSPARK_H20_BUILD_DIR to a NEW external directory.");
            string previous=Environment.GetEnvironmentVariable("NOSPARK_H19_BUILD_DIR");
            try
            {
                Environment.SetEnvironmentVariable("NOSPARK_H19_BUILD_DIR",output);H19WindowsBuild.Run();
                string priorPath=Path.Combine(output,"H19_BUILD_RESULT.json");var prior=JsonUtility.FromJson<Prior>(File.ReadAllText(priorPath));
                if(prior.result!="Succeeded" || !prior.configurationUnchanged || !File.Exists(prior.executable))throw new InvalidOperationException("Existing builder did not produce a verified executable.");
                string hash;using(var sha=SHA256.Create())using(var f=File.OpenRead(prior.executable))hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();
                File.WriteAllText(Path.Combine(output,"H20_BUILD_RESULT.json"),JsonUtility.ToJson(new Receipt{baseCommit="8f07d15 declared snapshot without .git",unity=Application.unityVersion,utc=DateTime.UtcNow.ToString("O"),result="Succeeded",executable=prior.executable,sha256=hash,h19Receipt=priorPath},true));
            }
            finally{Environment.SetEnvironmentVariable("NOSPARK_H19_BUILD_DIR",previous);}
        }
    }
}
