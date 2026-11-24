using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class AtmosphereLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T06.4 - Atmosfera audiovisual experimental nueva")]
        public static void Open(){ActorLauncher.Open();SessionState.SetBool(AtmosphereReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"trama-expansion-editor-atmosphere-"+System.Guid.NewGuid().ToString("N")));}
    }
}
