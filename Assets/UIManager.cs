using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField]
    private Text _translationText; // Legacy Text

    [SerializeField]
    private TMP_Text _tmpTranslationText; // TextMeshPro Support

    [SerializeField]
    private GestureRecognizer _gestureRecognizer;

    [SerializeField]
    private Button _speakButton;

    [SerializeField]
    private Button _testAudioButton;

    [SerializeField]
    private Button _exitButton;
    
    [SerializeField]
    private Button _captureButton;

    // Debug State
    private string _currentText = "Initializing...";

    // Timer for clearing text
    private Coroutine _clearCoroutine;
    private bool _isListening = false;

    void Awake()
    {
        // Auto-connect if missing
        if (_translationText == null && _tmpTranslationText == null)
        {
            // 1. Try specific names
            GameObject textObj = GameObject.Find("TranslationText");
            if (textObj == null) textObj = GameObject.Find("Subtitle");
            if (textObj == null) textObj = GameObject.Find("OutputText");

            if (textObj != null)
            {
                _translationText = textObj.GetComponent<Text>();
                _tmpTranslationText = textObj.GetComponent<TMP_Text>();
            }

            // 2. Fallback to any text if specific one not found (Legacy behavior)
            if (_translationText == null && _tmpTranslationText == null)
            {
                 _translationText = FindAnyObjectByType<Text>(); // Unity 2023+
                 if (_translationText == null) _translationText = Object.FindFirstObjectByType<Text>(); // Older Unity
                 
                 _tmpTranslationText = FindAnyObjectByType<TMP_Text>();
                 if (_tmpTranslationText == null) _tmpTranslationText = Object.FindFirstObjectByType<TMP_Text>();
            }
            
            if (_translationText != null || _tmpTranslationText != null)
            {
                Debug.Log($"UIManager: Auto-connected to Text component: {(_translationText ? _translationText.name : _tmpTranslationText.name)}");
            }
            else
            {
                Debug.LogError("UIManager: Could not find ANY Text or TMP_Text component for translation output!");
            }
        }
        
        if (_speakButton == null)
        {
             // Try to find a button named "SpeakButton"
             GameObject btnObj = GameObject.Find("SpeakButton");
             if (btnObj != null) _speakButton = btnObj.GetComponent<Button>();
        }

        if (_testAudioButton == null)
        {
             // Try to find a button named "TestAudioButton"
             GameObject btnObj = GameObject.Find("TestAudioButton");
             if (btnObj != null) _testAudioButton = btnObj.GetComponent<Button>();
        }

        if (_exitButton == null)
        {
             // Try to find a button named "ExitButton"
             GameObject btnObj = GameObject.Find("ExitButton");
             if (btnObj != null) _exitButton = btnObj.GetComponent<Button>();
        }
        
        if (_captureButton == null)
        {
             GameObject btnObj = GameObject.Find("CaptureButton");
             if (btnObj != null) _captureButton = btnObj.GetComponent<Button>();
        }
    }

    void OnEnable()
    {
        // Reset when enabled/app resumed
        UpdateText("");
        _currentText = "System Ready (Waiting for Gesture/Speech)";
    }

    void Start()
    {
        // Auto-clear "New Text" or "System Ready" so the view is clean
        UpdateText(""); 
        _currentText = "System Ready (Waiting for Gesture/Speech)"; 
        
        // Auto-Locate GestureRecognizer if not assigned
        if (_gestureRecognizer == null)
        {
             _gestureRecognizer = FindFirstObjectByType<GestureRecognizer>();
        }

        // Subscribe to Gesture events
        if (_gestureRecognizer != null)
        {
            _gestureRecognizer.OnGestureRecognized += HandleGestureRecognized;
        }

        // Subscribe to Speech events
        if (SpeechToTextManager.Instance != null)
        {
            SpeechToTextManager.Instance.OnSpeechRecognized += UpdateTranslation;
            SpeechToTextManager.Instance.OnSpeechStart += OnSpeechStart;
            SpeechToTextManager.Instance.OnSpeechEnd += OnSpeechEnd;
            SpeechToTextManager.Instance.OnSpeechError += OnSpeechError;
        }

        // Hook up button
        if (_speakButton != null)
        {
            _speakButton.onClick.AddListener(OnSpeakButtonClicked);
        }

        // Hook up test audio button
        if (_testAudioButton != null)
        {
            _testAudioButton.onClick.AddListener(OnTestAudioClicked);
        }

        if (_exitButton != null)
        {
            _exitButton.onClick.AddListener(OnExitButtonClicked);
        }
        
        if (_captureButton != null)
        {
            _captureButton.onClick.AddListener(OnCaptureButtonClicked);
        }
    }

    void OnDestroy()
    {
        if (_gestureRecognizer != null)
        {
            _gestureRecognizer.OnGestureRecognized -= HandleGestureRecognized;
        }

        if (SpeechToTextManager.Instance != null)
        {
            SpeechToTextManager.Instance.OnSpeechRecognized -= UpdateTranslation;
            SpeechToTextManager.Instance.OnSpeechStart -= OnSpeechStart;
            SpeechToTextManager.Instance.OnSpeechEnd -= OnSpeechEnd;
            SpeechToTextManager.Instance.OnSpeechError -= OnSpeechError;
        }
        
        if (_speakButton != null)
        {
            _speakButton.onClick.RemoveListener(OnSpeakButtonClicked);
        }

        if (_testAudioButton != null)
        {
            _testAudioButton.onClick.RemoveListener(OnTestAudioClicked);
        }

        if (_exitButton != null)
        {
            _exitButton.onClick.RemoveListener(OnExitButtonClicked);
        }
        
        if (_captureButton != null)
        {
            _captureButton.onClick.RemoveListener(OnCaptureButtonClicked);
        }
    }

    private void OnTestAudioClicked()
    {
        UpdateText("Testing Audio...");
        if (TextToSpeechManager.Instance != null)
        {
            TextToSpeechManager.Instance.Speak("Audio System Active");
        }
        else
        {
            UpdateText("Error: TTS Manager Missing");
        }
    }

    private void HandleGestureRecognized(string label, float confidence)
    {
        if (string.IsNullOrEmpty(label))
        {
            // Just silently clear the text, DO NOT pause the recognizer for 60 seconds
            UpdateText("");
            return;
        }

        // Display: "Hello (95%)"
        string displayText = $"{label} ({confidence:P0})";
        
        // Update UI directly but manage specific logic
        // Update UI directly but manage specific logic
        UpdateText(displayText);
        
        // Don't pause on Gestures (unless requested?), just standard clear
        // Restart clear timer (Standard short duration for gestures?)
        // User request "After speech... stopped for a minute". Implies Gestures are normal.
        
        if (_clearCoroutine != null) StopCoroutine(_clearCoroutine);
        // Use a shorter timer for gestures (e.g. 2s) or same? 
        // Let's stick to a standard shorter timer for gestures so they feel responsive,
        // unless we want to unify. Let's use 2s for gestures.
        _clearCoroutine = StartCoroutine(ClearGestureRoutine());

        // Speech: only read the label, not the percentage
        if (label != _lastSpokenText)
        {
            _lastSpokenText = label;
            if (TextToSpeechManager.Instance != null)
            {
                TextToSpeechManager.Instance.Speak(label);
            }
        }
    }

    private string _lastSpokenText = "";

    private void UpdateTranslation(string text)
    {
        // Show the text (Gesture or Speech)
        UpdateText(text);
        
        // Pause gestures while showing speech result (so it isn't overwritten)
        // If this came from Gesture, we might not want to pause? 
        // But user specifically said "While using speak button... stopped for a minute".
        // Let's assume this applies to Speech results.
        
        if (_gestureRecognizer != null) _gestureRecognizer.SetPaused(true);

        // Restart the clear timer
        if (_clearCoroutine != null) StopCoroutine(_clearCoroutine);
        _clearCoroutine = StartCoroutine(ClearTextRoutine());

        // Speak the text if it's new (prevent spam) (Logic unchanged)
        if (text != _lastSpokenText && !string.IsNullOrEmpty(text))
        {
            _lastSpokenText = text;
            if (TextToSpeechManager.Instance != null)
            {
                TextToSpeechManager.Instance.Speak(text);
            }
        }
    }

    private void OnSpeechStart()
    {
        _isListening = true;
        UpdateText("Listening...");
        
        // Optional: Visual cue for listening (change button color, etc.)
        if (_speakButton != null)
        {
            _speakButton.image.color = Color.red; // Visual indicator
        }
        
        if (_gestureRecognizer != null) _gestureRecognizer.SetPaused(true);
    }

    private void OnSpeechEnd()
    {
        _isListening = false;
        // Don't clear text immediately, let the result show
        // Button reset
        if (_speakButton != null)
        {
            _speakButton.image.color = Color.white;
        }
        
        // Don't resume immediately! Wait for text display.
        // if (_gestureRecognizer != null) _gestureRecognizer.SetPaused(false);
    }

    private void OnSpeechError(string error)
    {
        UpdateText("Error: " + error);
        if (_clearCoroutine != null) StopCoroutine(_clearCoroutine);
        _clearCoroutine = StartCoroutine(ClearTextRoutine());
    }
    
    private IEnumerator ClearTextRoutine()
    {
        // User requesting "Pause for a minute" (60s)
        // Using 60s as the timeout.
        yield return new WaitForSeconds(60.0f); 
        
        if (!_isListening)
        {
            UpdateText(""); // Clear UI
            _lastSpokenText = ""; // Reset spoken text
            _currentText = "Waiting..."; // Update debug status
            
            // Resume Gestures
            if (_gestureRecognizer != null) _gestureRecognizer.SetPaused(false);
        }
    }

    private IEnumerator ClearGestureRoutine()
    {
        yield return new WaitForSeconds(2.0f); // Short duration for gestures
        if (!_isListening)
        {
            UpdateText(""); 
            _lastSpokenText = "";
            _currentText = "Waiting...";
        }
    }

    private void UpdateText(string newText)
    {
        // Update internal status
        if (!string.IsNullOrEmpty(newText)) 
        {
            _currentText = newText;
            
            // Check for close command
            string lowerFn = newText.ToLower();
            if (lowerFn.Contains("close application") || lowerFn.Contains("exit application"))
            {
                 StartCoroutine(QuitRoutine());
            }
        }

        if (_translationText != null)
        {
            _translationText.text = newText;
        }

        if (_tmpTranslationText != null)
        {
            _tmpTranslationText.text = newText;
        }
    }

    private void OnSpeakButtonClicked()
    {
        if (SpeechToTextManager.Instance != null)
        {
             SpeechToTextManager.Instance.StartListening();
        }
        else
        {
            Debug.LogError("SpeechToTextManager Instance is null!");
        }
    }

    // Debug Fallback
    void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 20;
        style.normal.textColor = Color.white; 
        GUI.Label(new Rect(10, 10, 400, 50), "Debug: " + _currentText, style);

        if (_gestureRecognizer != null)
        {
            RenderTexture tex = _gestureRecognizer.GetDebuggerTexture();
            if (tex != null)
            {
                // Draw in bottom left corner, 256x256
                GUI.DrawTexture(new Rect(10, Screen.height - 266, 256, 256), tex, ScaleMode.ScaleToFit, false);
            }
        }
        
        // Draw Center Crosshair / Crop Box helper
        int minDim = Mathf.Min(Screen.width, Screen.height);
        int startX = (Screen.width - minDim) / 2;
        int startY = (Screen.height - minDim) / 2;
        
        // Draw outline box (4 rects)
        Texture2D whiteTex = Texture2D.whiteTexture; // simple white pixel
        GUI.color = new Color(0, 1, 0, 0.5f); // Semi-transparent green
        
        // Top edge
        GUI.DrawTexture(new Rect(startX, startY, minDim, 4), whiteTex);
        // Bottom edge
        GUI.DrawTexture(new Rect(startX, startY + minDim - 4, minDim, 4), whiteTex);
        // Left edge
        GUI.DrawTexture(new Rect(startX, startY, 4, minDim), whiteTex);
        // Right edge
        GUI.DrawTexture(new Rect(startX + minDim - 4, startY, 4, minDim), whiteTex);
        
        GUI.color = Color.white; // Reset color
    }

    private void OnExitButtonClicked()
    {
        StartCoroutine(QuitRoutine());
    }

    private void OnCaptureButtonClicked()
    {
        if (_gestureRecognizer != null)
        {
            _lastSpokenText = ""; // Clear spam history so duplicate manual captures always trigger feedback
            _gestureRecognizer.CaptureSingleFrame(); // Capture pristine frame (NO TEXT ON SCREEN!)
        }
        else
        {
            Debug.LogWarning("UIManager: Capture button pressed but GestureRecognizer is missing!");
        }
    }

    private IEnumerator QuitRoutine()
    {
        UpdateText("Closing...");
        if (TextToSpeechManager.Instance != null) TextToSpeechManager.Instance.Speak("Closing Application");
        yield return new WaitForSeconds(1.5f);
        QuitApplication();
    }

    public void QuitApplication()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
