using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class PatioLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T06.1 - Patio transformado nueva")]
        public static void Open(){ExpansionLauncher.Open();SessionState.SetBool(PatioReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"trama-expansion-editor-patio-"+System.Guid.NewGuid().ToString("N")));}
    }
}
