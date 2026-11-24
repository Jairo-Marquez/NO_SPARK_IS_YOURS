using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class IntegrationLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T06.5 - Primer arco integrado nuevo")]
        public static void Open()
        {
            R04Launcher.OpenMenu();SessionState.SetBool(IntegrationReview.Key,true);
            SessionState.SetString(ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"trama-expansion-editor-t065-"+System.Guid.NewGuid().ToString("N")));
        }
    }
}
