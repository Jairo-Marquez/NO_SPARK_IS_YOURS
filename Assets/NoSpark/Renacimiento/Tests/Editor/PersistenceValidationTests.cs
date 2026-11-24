using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Runtime.Serialization.Json;
using NUnit.Framework;
using NoSpark.Renacimiento.Persistence;
namespace NoSpark.Renacimiento.Tests
{
    public sealed class PersistenceValidationTests : ReviewTestScope
    {
        static string Json<T>(T value){using(var m=new MemoryStream()){new DataContractJsonSerializer(typeof(T)).WriteObject(m,value);return Encoding.UTF8.GetString(m.ToArray());}}
        [TestCase("model")][TestCase("restoration")][TestCase("space")][TestCase("content")]
        public void ValidChecksumUnknownDataIsPreservedAndNeverFallsBack(string mutation)
        {
            string dir=Path.Combine(FixtureRepository.AllowedRoot,"unknown",Guid.NewGuid().ToString("N"));
            using(var r=new FixtureRepository(dir)){
                var d=r.Commit(new SaveData(),0);r.Commit(d,1);
                if(mutation=="model")d.Schema=99;else if(mutation=="restoration")d.Restorations=new[]{"unrecognized.service"};else if(mutation=="space")d.Temporary.Space="unrecognized.space";else d.Content="future.content";
                string body=Json(d);string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(body))).Replace("-","").ToLowerInvariant();
                string bytes=Json(new Envelope{Payload=body,Sha256=hash});File.WriteAllText(r.PathName,bytes);
                Assert.Throws<UnsupportedSnapshotException>(()=>r.Load());Assert.AreEqual(bytes,File.ReadAllText(r.PathName));Assert.IsTrue(File.Exists(r.PathName+".bak"));
            }
        }
    }
}
