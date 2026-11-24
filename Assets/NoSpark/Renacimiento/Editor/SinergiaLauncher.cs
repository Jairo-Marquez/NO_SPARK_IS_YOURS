using UnityEditor;
namespace NoSpark.Renacimiento.Editor
{
    public static class SinergiaLauncher
    {
        [MenuItem("NO SPARK/SINERGIA/S01 A - DESPERTAR referencia nueva")]
        public static void Reference()=>R04Launcher.OpenDespertar();
        [MenuItem("NO SPARK/SINERGIA/S01 B - Ventilacion candidata nueva")]
        public static void Candidate(){R04Launcher.OpenDespertar();SessionState.SetBool("NoSpark.Sinergia.S01",true);}
        [MenuItem("NO SPARK/SINERGIA/S02 A - DESPERTAR originales")]
        public static void S02Reference()=>Reference();
        [MenuItem("NO SPARK/SINERGIA/S02 B - S01 originales")]
        public static void S02Original()=>Candidate();
        [MenuItem("NO SPARK/SINERGIA/S02 C - S01 contextual")]
        public static void Contextual(){Candidate();SessionState.SetInt("NoSpark.Sinergia.S02",1);}
        [MenuItem("NO SPARK/SINERGIA/S02 D - Cursor originales y senales")]
        public static void CursorOnly(){Candidate();SessionState.SetInt("NoSpark.Sinergia.S02",2);}
        [MenuItem("NO SPARK/SINERGIA/S02 E - Angular originales y senales")]
        public static void SignalsOnly(){Candidate();SessionState.SetInt("NoSpark.Sinergia.S02",3);}
    }
}
