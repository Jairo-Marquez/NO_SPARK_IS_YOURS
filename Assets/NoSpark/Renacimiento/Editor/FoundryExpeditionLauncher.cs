using UnityEditor;
using System;
using System.IO;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class FoundryExpeditionLauncher
    {
        [MenuItem("NO SPARK/EXPEDICIÓN/C01 - Primera expedición jugable a la Fundición")]
        public static void Open()
        {
            R04Launcher.OpenDespertar();
            SessionState.SetBool("NoSpark.Fundicion.Expedition.C01",true);
            SessionState.SetString(ReviewStorageBootstrap.RootKey,Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"expedicion-fundicion-editor-"+Guid.NewGuid().ToString("N")));
        }
    }
}
