using System;
using System.IO;
using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class EvolutionLauncher
    {
        [MenuItem("No Spark/EVOLUCIÓN/Abrir candidata")]
        public static void Open(){R04Launcher.OpenMenu();SessionState.SetBool(EvolutionReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"evolucion-editor-"+Guid.NewGuid().ToString("N")));}
    }
}
