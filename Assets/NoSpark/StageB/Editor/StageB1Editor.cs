using System;
using NoSpark.StageA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NoSpark.StageB.Editor
{
    public static class StageB1Editor
    {
        public const string ScenePath = "Assets/NoSpark/StageB/Scenes/NoSpark_EtapaB1.unity";
        [MenuItem("NO SPARK IS YOURS/Etapa B1/Abrir comparación")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }
        [MenuItem("NO SPARK IS YOURS/Etapa B1/Validar A y B1 (solo lectura)")]
        public static void Validate()
        {
            NoSpark.StageA.Editor.StageAEditor.Validate();
            var scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                StageASession session = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent(out StageASession found)) session = found;
                if (!session || !session.config || !session.config.comparison || !session.existingInput || !session.provisionalCat ||
                    !session.unlitMaterial || !session.playerPrefab || !session.podadorPrefab || !session.artilleroPrefab ||
                    !session.corredorPrefab || !session.projectilePrefab || !session.conductorPrefab)
                    throw new InvalidOperationException("B1: falta una referencia serializada.");
                if (!session.config.comparison.Validate(out string error)) throw new InvalidOperationException(error);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
            Debug.Log("Referencias A/B1 y perfil B1 revisados. No equivale a probar Play ni compilar un jugador.");
        }
    }
}
