using System;
using NoSpark.StageA;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NoSpark.StageA.Editor
{
    public static class StageAEditor
    {
        public const string Root = "Assets/NoSpark/StageA/";
        public const string ScenePath = Root + "Scenes/NoSpark_EtapaA.unity";
        // Same GUID as m_DefaultUnlitMaterial in the project's existing Renderer2D.asset.
        public const string UnlitMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";

        [MenuItem("NO SPARK IS YOURS/Etapa A/Abrir escena de prueba")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) return;
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("NO SPARK IS YOURS/Etapa A/Validar entrega (solo lectura)")]
        public static void Validate()
        {
            if (Application.unityVersion != "6000.5.5f1")
                Debug.LogWarning("Versión esperada: 6000.5.5f1; actual: " + Application.unityVersion + ". No se modificó la configuración.");
            Require<StageAConfig>(Root + "Data/StageA_Default.asset");
            var input = Require<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
            foreach (string action in new[] { "Player/Move", "Player/Attack", "Player/Jump", "Player/Interact", "UI/Point", "UI/Click", "UI/Navigate" })
                if (input.FindAction(action) == null) throw new InvalidOperationException("Falta acción existente: " + action);
            Require<Sprite>(Root + "Art/Cat_Provisional.png");
            var material = Require<Material>(AssetDatabase.GUIDToAssetPath(UnlitMaterialGuid));
            if (!material.shader) throw new InvalidOperationException("Falta el shader del material provisional.");
            foreach (var message in ShaderUtil.GetShaderMessages(material.shader))
                if (message.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) Debug.LogError(message.message);
            foreach (string prefab in new[] { "CatPlayer", "Podador", "Artillero", "Corredor", "Projectile", "ConductorPair" })
            {
                var go = Require<GameObject>(Root + "Prefabs/" + prefab + ".prefab");
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go) != 0) throw new InvalidOperationException("Script perdido: " + prefab);
            }
            Require<SceneAsset>(ScenePath);
            foreach (string dependency in AssetDatabase.GetDependencies(ScenePath, true))
                if (!dependency.StartsWith("Resources/unity_builtin_extra") && AssetDatabase.LoadMainAssetAtPath(dependency) == null) throw new InvalidOperationException("Dependencia no importada: " + dependency);
            InspectSceneReferences();
            Debug.Log("Etapa A: assets y acciones inspeccionados. Esta validación no demuestra ejecución, balance ni ausencia de errores en Play.");
        }

        static void InspectSceneReferences()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                StageASession session = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent(out StageASession found)) { session = found; break; }
                if (!session || !session.config || !session.existingInput || !session.provisionalCat || !session.unlitMaterial ||
                    !session.playerPrefab || !session.podadorPrefab || !session.artilleroPrefab || !session.corredorPrefab ||
                    !session.projectilePrefab || !session.conductorPrefab)
                    throw new InvalidOperationException("La escena tiene una referencia serializada ausente.");
            }
            finally { if (openedHere) EditorSceneManager.CloseScene(scene, true); }
        }

        [MenuItem("NO SPARK IS YOURS/Etapa A/Crear copia de la escena con referencias automáticas")]
        public static void CreateSceneCopy()
        {
            if (EditorApplication.isPlaying) return;
            Validate();
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("NO SPARK IS YOURS · Ensayo A");
            var session = go.AddComponent<StageASession>();
            session.config = Require<StageAConfig>(Root + "Data/StageA_Default.asset");
            session.existingInput = Require<InputActionAsset>("Assets/Settings/InputSystem_Actions.inputactions");
            session.provisionalCat = Require<Sprite>(Root + "Art/Cat_Provisional.png");
            session.unlitMaterial = Require<Material>(AssetDatabase.GUIDToAssetPath(UnlitMaterialGuid));
            session.playerPrefab = Require<GameObject>(Root + "Prefabs/CatPlayer.prefab").GetComponent<PlayerActor>();
            session.podadorPrefab = Require<GameObject>(Root + "Prefabs/Podador.prefab").GetComponent<EnemyActor>();
            session.artilleroPrefab = Require<GameObject>(Root + "Prefabs/Artillero.prefab").GetComponent<EnemyActor>();
            session.corredorPrefab = Require<GameObject>(Root + "Prefabs/Corredor.prefab").GetComponent<EnemyActor>();
            session.projectilePrefab = Require<GameObject>(Root + "Prefabs/Projectile.prefab").GetComponent<ProjectileActor>();
            session.conductorPrefab = Require<GameObject>(Root + "Prefabs/ConductorPair.prefab").GetComponent<ConductorPair>();
            string path = AssetDatabase.GenerateUniqueAssetPath(Root + "Scenes/NoSpark_EtapaA_Copia.unity");
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log("Copia nueva abierta, sin sustituir la escena existente: " + path);
        }
        static T Require<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) throw new InvalidOperationException("No se pudo importar " + path + " como " + typeof(T).Name);
            return asset;
        }
    }
}
