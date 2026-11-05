using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoSpark.H09Content.Editor
{
    public static class H09FoundryPreview
    {
        [MenuItem("No Spark/Hito 09/Previsualizar Fundición sin restaurar")]
        public static void Cold() => Preview(false);
        [MenuItem("No Spark/Hito 09/Previsualizar Fundición restaurada")]
        public static void Restored() => Preview(true);
        static void Preview(bool restored)
        {
            // A new, unsaved additive scene protects every existing scene. No gameplay services are created.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var host = new GameObject(restored ? "PREVIEW · restaurada" : "PREVIEW · pendiente");
            SceneManager.MoveGameObjectToScene(host, scene);
            try
            {
                GameObject root = H09FoundryBuilder.Build(host.transform, restored);
                Selection.activeGameObject = root;
                if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Frame(new Bounds(Vector3.zero, new Vector3(21, 11, 1)), true);
            }
            catch
            {
                EditorSceneManager.CloseScene(scene, true);
                throw;
            }
        }
    }
}
