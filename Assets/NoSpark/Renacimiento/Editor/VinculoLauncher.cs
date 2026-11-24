using UnityEditor;
namespace NoSpark.Renacimiento.Editor
{
    public static class VinculoLauncher
    {
        [MenuItem("NO SPARK/VINCULO/V05 - Tesa identidad narrativa nueva")]
        public static void OpenNarrative()
        {
            OpenAdventure();SessionState.SetBool("NoSpark.Vinculo.V05",true);
            SessionState.SetString(NoSpark.Renacimiento.Unity.ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(NoSpark.Renacimiento.Unity.ReviewStorageBootstrap.AuthorizedParent,"vinculo-v05-editor-"+System.Guid.NewGuid().ToString("N")));
        }
        [MenuItem("NO SPARK/VINCULO/V02 - Una tarea que puede continuar nueva")]
        public static void OpenAdventure()
        {
            OpenCandidate();SessionState.SetBool("NoSpark.Vinculo.V02",true);
            SessionState.SetString(NoSpark.Renacimiento.Unity.ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(NoSpark.Renacimiento.Unity.ReviewStorageBootstrap.AuthorizedParent,"vinculo-v02-editor-"+System.Guid.NewGuid().ToString("N")));
        }
        [MenuItem("NO SPARK/VINCULO/V01 - Tesa y panel experimental nuevo")]
        public static void OpenCandidate()
        {
            SinergiaLauncher.Contextual();SessionState.SetBool("NoSpark.Vinculo.V01",true);
            SessionState.SetString(NoSpark.Renacimiento.Unity.ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(NoSpark.Renacimiento.Unity.ReviewStorageBootstrap.AuthorizedParent,"vinculo-v01-editor-"+System.Guid.NewGuid().ToString("N")));
        }
    }
}
