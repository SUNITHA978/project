using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class VoiceAvatarConnector : MonoBehaviour
{
    [Header("Dependencies")]
    [Tooltip("Reference to the Avatar Controller Script")]
    public AvatarController avatarController;
    
    [Tooltip("UI Text to display the recognized label. Can be legacy Text or leave null if using TMP (see code).")]
    public Text uiLabelLegacy;

    // Optional: Add support for TextMeshPro if needed
    // public TMPro.TMP_Text uiLabelTMP;

    void Start()
    {
        // Subscribe to speech events
        if (SpeechToTextManager.Instance != null)
        {
            SpeechToTextManager.Instance.OnSpeechRecognized += HandleSpeechRecognized;
            SpeechToTextManager.Instance.OnSpeechError += HandleSpeechError;
        }
        else
        {
            Debug.LogWarning("VoiceAvatarConnector: SpeechToTextManager Instance is null. Ensure it is in the scene.");
        }
    }

    void OnDestroy()
    {
        // Unsubscribe to avoid memory leaks
        if (SpeechToTextManager.Instance != null)
        {
            SpeechToTextManager.Instance.OnSpeechRecognized -= HandleSpeechRecognized;
            SpeechToTextManager.Instance.OnSpeechError -= HandleSpeechError;
        }
    }

    private void HandleSpeechRecognized(string recognizedText)
    {
        Debug.Log($"VoiceAvatarConnector: Recognized '{recognizedText}'");

        // 1. Update Label (Avatar to Label)
        UpdateLabel(recognizedText);

        // 2. Trigger Avatar (Voice to Avatar)
        if (avatarController != null)
        {
            // Optional: Process text (e.g., toLower, trim) before sending to Avatar
            // For now, we pass the raw text or the first word, etc.
            // Let's pass the full text, assuming the Animator has triggers like "hello", "jump", etc.
            // You might want to map "say hello" -> "Hello"
            
            avatarController.PlaySign(recognizedText);
        }
    }

    private void HandleSpeechError(string error)
    {
        Debug.LogError($"VoiceAvatarConnector: Error - {error}");
        UpdateLabel($"Error: {error}");
    }

    private void UpdateLabel(string text)
    {
        if (uiLabelLegacy != null)
        {
            uiLabelLegacy.text = text;
        }
    }
}
