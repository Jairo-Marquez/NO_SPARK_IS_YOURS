using System;
using NoSpark.StageA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoSpark.Vivero.Editor
{
    public static class ViveroEditor
    {
        public const string ScenePath = "Assets/NoSpark/Vivero/Scenes/NoSpark_Vivero_VS0.unity";
        [MenuItem("NO SPARK IS YOURS/Vivero VS0/Abrir recorrido")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("NO SPARK IS YOURS/Vivero VS0/Validar referencias (solo lectura)")]
        public static void Validate()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Detén Play antes de validar assets.");
            var journey = AssetDatabase.LoadAssetAtPath<ViveroJourney>("Assets/NoSpark/Vivero/Data/Vivero_VS0.asset");
            if (!journey) throw new InvalidOperationException("Falta el recorrido Vivero VS0.");
            if (!journey.Validate(out string error)) throw new InvalidOperationException(error);
            foreach (string dependency in AssetDatabase.GetDependencies(ScenePath, true))
                if (!dependency.StartsWith("Resources/unity_builtin_extra") && !AssetDatabase.LoadMainAssetAtPath(dependency))
                    throw new InvalidOperationException("Dependencia no importada: " + dependency);
            var scene = SceneManager.GetSceneByPath(ScenePath); bool opened = !scene.IsValid() || !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                int sessions = 0;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root) != 0) throw new InvalidOperationException("Missing Script en Vivero.");
                    if (!root.TryGetComponent(out StageASession s)) continue;
                    sessions++;
                    if (s.journey != journey || !s.config || s.config.comparison || !s.existingInput || !s.unlitMaterial || !s.provisionalCat ||
                        !s.playerPrefab || !s.podadorPrefab || !s.artilleroPrefab || !s.corredorPrefab || !s.projectilePrefab || !s.conductorPrefab)
                        throw new InvalidOperationException("Referencia de sesión ausente o perfil B1 mezclado.");
                }
                if (sessions != 1) throw new InvalidOperationException("Se requiere exactamente una sesión.");
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
            Debug.Log("Vivero VS0: perfiles y referencias comprobados. Ejecuta los tests y el recorrido manual antes de certificar.");
        }
    }
}
