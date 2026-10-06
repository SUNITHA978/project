using UnityEngine;
using UnityEditor;
using UnityEngine.UI;

public class ButtonCreator : MonoBehaviour
{
    [MenuItem("Tools/Create Speak Button")]
    public static void CreateSpeakButton()
    {
        CreateButton("SpeakButton", "Speak", new Vector2(200, 100), new Vector2(-200, 100)); // Bottom Right area
    }

    [MenuItem("Tools/Create Test Audio Button")]
    public static void CreateTestAudioButton()
    {
        CreateButton("TestAudioButton", "Test Audio", new Vector2(200, 60), new Vector2(-200, 200)); // Above Speak Button
    }

    [MenuItem("Tools/Create Capture Button")]
    public static void CreateCaptureButton()
    {
        CreateButton("CaptureButton", "Capture", new Vector2(200, 100), new Vector2(0, 100)); // Bottom Center area
    }

    private static void CreateButton(string buttonName, string buttonText, Vector2 size, Vector2 anchoredPosition)
    {
        // 1. Find Canvas
        Canvas canvas = FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("No Canvas found in the Scene! Please create a UI Canvas first.");
            return;
        }

        // 2. Check if button already exists
        Transform existing = canvas.transform.Find(buttonName);
        if (existing != null)
        {
            Debug.LogWarning($"Button '{buttonName}' already exists under Canvas.");
            return;
        }

        // 3. Create Button Object
        GameObject buttonObj = new GameObject(buttonName);
        buttonObj.transform.SetParent(canvas.transform, false);

        // 4. Add Components
        Image image = buttonObj.AddComponent<Image>();
        image.color = Color.white;
        
        Button button = buttonObj.AddComponent<Button>();

        // 5. RectTransform Layout
        RectTransform rect = buttonObj.GetComponent<RectTransform>();
        rect.sizeDelta = size;
        rect.anchorMin = new Vector2(1, 0); // Bottom Right
        rect.anchorMax = new Vector2(1, 0);
        rect.pivot = new Vector2(1, 0);
        rect.anchoredPosition = anchoredPosition;

        // 6. Add Text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform, false);
        Text text = textObj.AddComponent<Text>();
        text.text = buttonText;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.black;
        text.fontSize = 24;
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;

        // 7. Auto-Assign to UIManager
        UIManager uiManager = FindFirstObjectByType<UIManager>();
        if (uiManager != null)
        {
            SerializedObject so = new SerializedObject(uiManager);
            
            if (buttonName == "SpeakButton")
            {
                SerializedProperty prop = so.FindProperty("_speakButton");
                prop.objectReferenceValue = button;
                so.ApplyModifiedProperties();
                Debug.Log("Assigned SpeakButton to UIManager.");
            }
            else if (buttonName == "TestAudioButton")
            {
                SerializedProperty prop = so.FindProperty("_testAudioButton");
                prop.objectReferenceValue = button;
                so.ApplyModifiedProperties();
                Debug.Log("Assigned TestAudioButton to UIManager.");
            }
            else if (buttonName == "CaptureButton")
            {
                SerializedProperty prop = so.FindProperty("_captureButton");
                prop.objectReferenceValue = button;
                so.ApplyModifiedProperties();
                Debug.Log("Assigned CaptureButton to UIManager.");
            }
        }

        // 8. Select it
        Selection.activeGameObject = buttonObj;
        Debug.Log($"Created '{buttonName}' successfully!");
    }
}
