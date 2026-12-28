#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TuTienLab.Editor
{
    // Only operates in the dedicated source project with ProjectSettings/TuTienLab.marker.
    // It creates previously nonexistent Unity-owned assets at first import; never replaces an assigned pipeline or scene.
    internal static class ArenaSetup
    {
        const string ArenaPath="Assets/Scenes/TrainingArena.unity";
        const string Generated="Assets/TuTienLab/Generated";
        const string ResourcesPath="Assets/TuTienLab/Resources/TuTien";
        static bool Dedicated=>File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath,"..","ProjectSettings","TuTienLab.marker")));

        [InitializeOnLoadMethod]
        static void OnImport(){if(Dedicated)EditorApplication.delayCall+=FirstImport;}
        static void FirstImport()
        {
            if(!Dedicated||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)return;
            try{EnsureProject();}
            catch(Exception e){Debug.LogError("[TuTien arena setup] "+e.Message+" — see Tools > TuTien VFX > Set up dedicated project.");}
        }

        [MenuItem("Tools/TuTien VFX/Set up dedicated project")]
        static void SetupMenu()
        {
            if(!Dedicated){EditorUtility.DisplayDialog("TuTien VFX","This is not the dedicated training project; no project changes were made.","OK");return;}
            try{EnsureProject();EditorUtility.DisplayDialog("TuTien VFX","Setup checked. Open TrainingArena and Play; inspect the Console.","OK");}
            catch(Exception e){EditorUtility.DisplayDialog("Setup blocked",e.Message,"OK");}
        }

        static void EnsureProject()
        {
            if(!Dedicated||EditorApplication.isPlayingOrWillChangePlaymode) return;
            if(!AssetDatabase.IsValidFolder(Generated))AssetDatabase.CreateFolder("Assets/TuTienLab","Generated");
            if(GraphicsSettings.defaultRenderPipeline==null && QualitySettings.renderPipeline==null)
            {
                const string rendererPath=Generated+"/TuTienRenderer.asset",pipelinePath=Generated+"/TuTienURP.asset";
                UniversalRendererData renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if(renderer==null)
                {
                    if(File.Exists(rendererPath))throw new IOException("Existing renderer asset is not loadable; no overwrite.");
                    renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
                    ResourceReloader.ReloadAllNullIn(renderer,UniversalRenderPipelineAsset.packagePath);
                    AssetDatabase.CreateAsset(renderer,rendererPath);
                }
                UniversalRenderPipelineAsset asset=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
                if(asset==null)
                {
                    if(File.Exists(pipelinePath))throw new IOException("Existing pipeline asset is not loadable; no overwrite.");
                    asset=UniversalRenderPipelineAsset.Create(renderer);
                    asset.supportsHDR=true;asset.shadowDistance=28f;asset.msaaSampleCount=4;
                    AssetDatabase.CreateAsset(asset,pipelinePath);
                }
                GraphicsSettings.defaultRenderPipeline=asset;
            }
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)
            {
                const string materialPath=ResourcesPath+"/StageUrpTemplate.mat";
                if(AssetDatabase.LoadAssetAtPath<Material>(materialPath)==null && !File.Exists(materialPath))
                {
                    var s=Shader.Find("Universal Render Pipeline/Lit");
                    if(s!=null)AssetDatabase.CreateAsset(new Material(s){name="Stage URP template"},materialPath);
                }
            }
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaPath)==null && !File.Exists(ArenaPath))CreateScene(ArenaPath);
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaPath)!=null &&
                !EditorBuildSettings.scenes.Any(x=>x.path==ArenaPath))
            {
                var scenes=EditorBuildSettings.scenes.ToList();scenes.Add(new EditorBuildSettingsScene(ArenaPath,true));
                EditorBuildSettings.scenes=scenes.ToArray();
            }
            AssetDatabase.SaveAssets();
        }

        static void CreateScene(string path)
        {
            if(File.Exists(path)||AssetDatabase.LoadAssetAtPath<SceneAsset>(path)!=null)throw new IOException("Refusing to overwrite scene.");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                var host=new GameObject("TuTien Martial Arena");
                SceneManager.MoveGameObjectToScene(host,scene);host.AddComponent<MartialArena>();
                if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Failed to save scene.");
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }

        [MenuItem("Tools/TuTien VFX/Open Training Arena")]
        static void Open()
        {
            if(!Dedicated||EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            EnsureProject();
            if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaPath)!=null)EditorSceneManager.OpenScene(ArenaPath);
        }

        [MenuItem("Tools/TuTien VFX/Create Additional Arena Scene")]
        static void CreateAdditional()
        {
            if(!Dedicated||EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
            string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/TrainingArena_New.unity");
            CreateScene(path);EditorSceneManager.OpenScene(path);
        }
    }

    internal sealed class DustAtlasImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(assetPath!="Assets/TuTienLab/Resources/TuTien/DustMaskAtlas.png")return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Default;t.sRGBTexture=false;
            t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=false;
            t.mipmapEnabled=false;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;
            t.npotScale=TextureImporterNPOTScale.None;t.textureCompression=TextureImporterCompression.Uncompressed;
        }
    }
}
#endif
