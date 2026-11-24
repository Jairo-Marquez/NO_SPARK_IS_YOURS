using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class DistrictLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T06.2 - Distritos experimentales nueva")]
        public static void Open(){PatioLauncher.Open();SessionState.SetBool(DistrictReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"trama-expansion-editor-districts-"+System.Guid.NewGuid().ToString("N")));}
    }
}
