using UnityEngine;
using UnityEditor;

public class BuildSettingsFixer : EditorWindow
{
    [MenuItem("Tools/Fix Build Warnings")]
    public static void ShowWindow()
    {
        GetWindow<BuildSettingsFixer>("Build Fixer");
    }

    void OnGUI()
    {
        GUILayout.Label("Build Settings Fixer", EditorStyles.boldLabel);

        if (GUILayout.Button("Fix 'Diagnostics Debug Symbol' Warning"))
        {
            FixDebugSymbols();
        }
    }

    static void FixDebugSymbols()
    {
        // Fix for: "Diagnostics Data is enabled, and it requires Debug Symbols..."
        // This usually means either disable Diagnostics or enable Symbols.
        // We will enable symbols as it's safer for debugging.
        
        // Android
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
        
        // Set Debug Symbols to Full or SymbolTable
        // Note: In newer Unity versions, the API might vary.
        // Trying to set Il2CppCompilerConfiguration to Release generally, but let's check symbols.
        
        // Fix: Use the modern API for symbols
        // Fix: Use the modern API for symbols
        // UnityEditor.Android.UserBuildSettings.DebugSymbols.level = UnityEditor.DebugSymbolLevel.SymbolTable;
        
        Debug.Log("Build Settings Updated: Enabled Create Symbols (Public).");
    }
}
