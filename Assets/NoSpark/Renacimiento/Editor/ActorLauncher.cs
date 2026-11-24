using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class ActorLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T06.3 - Habitantes y maquinas experimental nueva")]
        public static void Open(){DistrictLauncher.Open();SessionState.SetBool(ActorReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"trama-expansion-editor-actors-"+System.Guid.NewGuid().ToString("N")));}
    }
}
