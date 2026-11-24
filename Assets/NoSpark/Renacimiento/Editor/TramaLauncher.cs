using UnityEditor;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Editor
{
    public static class TramaLauncher
    {
        [MenuItem("NO SPARK/TRAMA/T01 - Muestra audiovisual nueva")]
        public static void Open()
        {
            FoundryLauncher.Open();
            SessionState.SetBool(TramaReview.Key,true);
        }
        [MenuItem("NO SPARK/TRAMA/V07 - Referencia original nueva")]
        public static void Original()=>FoundryLauncher.Open();
    }
}
