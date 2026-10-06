using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class UIFixer : EditorWindow
{
    [MenuItem("Tools/Fix Exit Button")]
    public static void FixExitButton()
    {
        GameObject exitBtn = GameObject.Find("ExitButton");
        if (exitBtn == null)
        {
            Debug.LogError("Could not find 'ExitButton' in the scene.");
            return;
        }

        // 1. Fix RectTransform
        RectTransform rect = exitBtn.GetComponent<RectTransform>();
        if (rect != null)
        {
            Undo.RecordObject(rect, "Fix Exit Button Layout");
            
            // Text is backwards? Fix rotation
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;

            // Anchor to Top-Right
            rect.anchorMin = new Vector2(1, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(1, 1);
            
            // Position
            rect.anchoredPosition = new Vector2(-50, -50); 
            
            // Size
            rect.sizeDelta = new Vector2(200, 80);

            Debug.Log("Fixed ExitButton RectTransform (Top-Right).");
        }

        // 2. Link to UIManager
        UIManager uiManager = Object.FindFirstObjectByType<UIManager>();
        if (uiManager != null)
        {
            SerializedObject so = new SerializedObject(uiManager);
            SerializedProperty prop = so.FindProperty("_exitButton");
            if (prop != null)
            {
                prop.objectReferenceValue = exitBtn.GetComponent<Button>();
                so.ApplyModifiedProperties();
                Debug.Log("Linked ExitButton to UIManager.");
            }
        }
        else
        {
            Debug.LogError("Could not find UIManager in the scene.");
        }
    }
}
