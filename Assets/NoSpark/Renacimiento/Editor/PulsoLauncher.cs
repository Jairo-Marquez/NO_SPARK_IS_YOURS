using System;
using System.IO;
using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class PulsoLauncher
    {
        [MenuItem("No Spark/PULSO/Abrir candidata")]
        public static void Open(){R04Launcher.OpenMenu();SessionState.SetBool(PulsoReview.Key,true);SessionState.SetString(ReviewStorageBootstrap.RootKey,Path.Combine(ReviewStorageBootstrap.AuthorizedParent,"pulso-editor-"+Guid.NewGuid().ToString("N")));}
    }
}
