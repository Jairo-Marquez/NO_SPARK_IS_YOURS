using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NoSpark.H09Integration.Editor
{
    public sealed class H09BuildBinding : IProcessSceneWithReport
    {
        public int callbackOrder => 1;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var link in root.GetComponentsInChildren<H09FoundryLink>(true))
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(H09FoundryLink.AssetPath);
                if (asset) link.foundryAsset = asset;
                if (report == null) continue;
                if (!asset) throw new BuildFailedException("H09 requiere " + H09FoundryLink.AssetPath);
                try
                {
                    H09FoundryLink.ResolveBuilder();
                    FoundryCatalog.Parse(asset.text);
                }
                catch (Exception ex) { throw new BuildFailedException(ex.Message); }
            }
        }
    }
}
