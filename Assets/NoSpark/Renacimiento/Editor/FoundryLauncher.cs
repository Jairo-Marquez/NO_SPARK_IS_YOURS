using UnityEditor;
namespace NoSpark.Renacimiento.Editor
{
    public static class FoundryLauncher
    {
        [MenuItem("NO SPARK/VINCULO/V07 - Capitulo Fundicion nuevo")]
        public static void Open()
        {
            VinculoLauncher.OpenNarrative();SessionState.SetBool("NoSpark.Vinculo.V07",true);
            SessionState.SetString(Unity.ReviewStorageBootstrap.RootKey,System.IO.Path.Combine(Unity.ReviewStorageBootstrap.AuthorizedParent,"vinculo-v07-editor-"+System.Guid.NewGuid().ToString("N")));
        }
    }
}
