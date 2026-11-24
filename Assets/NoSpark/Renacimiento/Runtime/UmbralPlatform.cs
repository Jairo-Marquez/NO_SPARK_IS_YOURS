using System.Runtime.InteropServices;
namespace NoSpark.Renacimiento.Unity {
 public static class UmbralPlatform {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int MessageBoxW(System.IntPtr hwnd,string text,string title,uint type);
#endif
 public static void ShowStorageError(string error){
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
 MessageBoxW(System.IntPtr.Zero,error+"\n\nEl progreso permanece intacto. Extrae el ZIP en una carpeta con permiso de escritura.","NO SPARK IS YOURS — Alpha interna",0x10);
#endif
 }
 }
}
