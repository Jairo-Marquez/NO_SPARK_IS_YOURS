using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class EcosLauncher
    {
        [MenuItem("NO SPARK/ECOS/Nueva campaña acumulativa")]
        public static void Open(){R04Launcher.OpenMenu();SessionState.SetBool(EcosReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"ecos-editor-"+System.Guid.NewGuid().ToString("N")));}
    }
}
