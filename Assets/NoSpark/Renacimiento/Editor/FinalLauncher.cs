using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class FinalLauncher
    {
        [MenuItem("NO SPARK/LATIDO FINAL/Nueva campaña acumulativa")]
        public static void Open(){R04Launcher.OpenMenu();SessionState.SetBool(FinalReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"latido-editor-"+System.Guid.NewGuid().ToString("N")));}
    }
}
