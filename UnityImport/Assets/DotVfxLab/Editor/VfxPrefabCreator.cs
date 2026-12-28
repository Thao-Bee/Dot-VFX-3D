#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace DotVfxLab.Editor
{
    internal static class VfxPrefabCreator
    {
        [MenuItem("Tools/Dot VFX Lab/Generate 12 Skill Prefabs")]
        static void Generate()
        {
            const string root = "Assets/DotVfxLab", folder = root + "/GeneratedPrefabs";
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Dot VFX Lab", "Exit Play Mode first.", "OK"); return;
            }
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(root + "/Shaders/DotEnergy.shader");
            var data = AssetDatabase.LoadAssetAtPath<TextAsset>(root + "/Data/LabCatalog.json");
            if (shader == null || data == null)
            {
                EditorUtility.DisplayDialog("Dot VFX Lab", "Missing source shader/catalog.", "OK"); return;
            }
            LabCatalog catalog;
            try { catalog = LabCatalog.Parse(data.text); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Catalog error", e.Message, "OK"); return;
            }
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(root, "GeneratedPrefabs");
            int written = 0;
            foreach (var spell in catalog.spells)
            {
                for (int rank = 0; rank < spell.masteries.Length; rank++)
                {
                    var name = spell.id + "_" + (rank + 1);
                    var template = new GameObject(name);
                    try
                    {
                        template.AddComponent<VfxSkillPlayer>().Configure(shader, data, spell.id, rank, true);
                        string path = AssetDatabase.GenerateUniqueAssetPath(folder + "/" + name + ".prefab");
                        if (PrefabUtility.SaveAsPrefabAsset(template, path) != null) written++;
                    }
                    finally { Object.DestroyImmediate(template); }  // Only temporary object created here, never an existing asset.
                }
            }
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("Dot VFX Lab", $"Generated {written} new skill prefabs in {folder}. No existing asset overwritten.", "OK");
        }
    }
}
#endif
