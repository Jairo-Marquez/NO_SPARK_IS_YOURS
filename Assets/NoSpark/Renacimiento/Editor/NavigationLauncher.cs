using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class NavigationLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T06.6 - Navegacion interna nueva")]
        public static void Open(){R04Launcher.OpenMenu();SessionState.SetBool(NavigationReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"trama-expansion-editor-t066-"+System.Guid.NewGuid().ToString("N")));}
    }
}
