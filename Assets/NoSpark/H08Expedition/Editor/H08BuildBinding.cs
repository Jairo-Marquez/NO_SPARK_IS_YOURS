using NoSpark.H08Expedition;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace NoSpark.H08Expedition.Editor
{
    // Bind on the temporary processed scene, never save or rewrite the CELULAR files or Build Settings.
    public sealed class H08BuildBinding:IProcessSceneWithReport
    {
        public int callbackOrder=>0;
        public void OnProcessScene(Scene scene,BuildReport report)
        {
            foreach(var root in scene.GetRootGameObjects())foreach(var controller in root.GetComponentsInChildren<H08ExpeditionController>(true))
            {
                var asset=AssetDatabase.LoadAssetAtPath<TextAsset>(H08ContentSource.AssetPath);
                if(asset)controller.hotspotsAsset=asset;
                if(report!=null)
                {
                    if(!asset)throw new BuildFailedException("H08 requiere el TextAsset CELULAR: "+H08ContentSource.AssetPath);
                    H08Catalog.Parse(asset.text);
                    try{H08ContentSource.ResolveBuilder();}catch(System.Exception ex){throw new BuildFailedException(ex.Message);}
                }
            }
        }
    }
}
