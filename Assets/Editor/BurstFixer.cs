using UnityEngine;
using UnityEditor;
#if UNITY_BURST
using Unity.Burst;
#endif

[InitializeOnLoad]
public class BurstFixer : EditorWindow
{
    static BurstFixer()
    {
        // Run on load
        DisableBurst();
    }

    [MenuItem("Tools/Fix Burst Error (Disable Burst)")]
    public static void DisableBurst()
    {
        bool wasEnabled = EditorPrefs.GetBool("BurstCompilation", true);
        
        // 1. Disable via EditorPrefs (General setting)
        EditorPrefs.SetBool("BurstCompilation", false);

        // 2. Try to disable via BurstCompilerOptions (Properties)
        try
        {
            // Reflection to check/set 'IsEnabled' property if method fails
            var burstOptionsType = System.Type.GetType("Unity.Burst.BurstCompilerOptions, Unity.Burst");
            if (burstOptionsType != null)
            {
                var isEnabledProp = burstOptionsType.GetProperty("IsEnabled", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
                if (isEnabledProp != null)
                {
                    isEnabledProp.SetValue(null, false);
                }
            }
             
            #if UNITY_BURST
            BurstCompilerOptions.SetBurstEnabled(false);
            #endif
        }
        catch (System.Exception) { /* Ignore */ }

        if (wasEnabled)
        {
            Debug.Log("BurstFixer: Burst Compilation has been FORCE DISABLED to prevent build errors.");
        }
    }
}
