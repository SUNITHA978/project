using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using System.Linq;

[InitializeOnLoad]
public class ARSetupFixer
{
    static ARSetupFixer()
    {
        EditorApplication.delayCall += CheckAndFixRenderer;
    }

    static void CheckAndFixRenderer()
    {
        // Find all UniversalRendererData assets
        string[] guids = AssetDatabase.FindAssets("t:UniversalRendererData");
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            UniversalRendererData data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            
            if (data == null) continue;

            // We are looking for Mobile_Renderer or similar used by the app
            // But good to check all to be safe, or just ones named "Mobile"
            
            bool hasARFeature = data.rendererFeatures.Any(f => f != null && f.GetType().Name == "ARBackgroundRendererFeature");

            if (!hasARFeature)
            {
                Debug.Log($"[ARSetupFixer] Checking {data.name}...");
                
                // create the feature
                ScriptableRendererFeature feature = ScriptableObject.CreateInstance("UnityEngine.XR.ARFoundation.ARBackgroundRendererFeature") as ScriptableRendererFeature;
                
                if (feature != null)
                {
                    feature.name = "AR Background Renderer Feature";
                    
                    // Add to data
                    if (data.rendererFeatures != null)
                    {
                        // Reflectively add because rendererFeatures list might be internal/protected in some versions or just a List
                        // Actually in recent URP it is a public list but let's try standard add
                        
                        AssetDatabase.AddObjectToAsset(feature, data);
                        data.rendererFeatures.Add(feature);
                        
                        data.SetDirty();
                        EditorUtility.SetDirty(data);
                        AssetDatabase.SaveAssets(); // Save main asset
                        
                        Debug.Log($"<color=green>FIXED: Added ARBackgroundRendererFeature to {data.name}</color>");
                    }
                }
                else
                {
                    Debug.LogWarning($"[ARSetupFixer] Could not create ARBackgroundRendererFeature. Is ARFoundation package installed?");
                }
            }
        }
    }
}
