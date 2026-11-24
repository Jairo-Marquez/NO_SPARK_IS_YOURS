using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class ExpansionLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T02-T05 - Vivero Embalse nueva")]
        public static void Open(){FoundryLauncher.Open();SessionState.SetBool(ExpansionReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"trama-expansion-editor-"+System.Guid.NewGuid().ToString("N")));}
    }
}
