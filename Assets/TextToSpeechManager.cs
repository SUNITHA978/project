using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TextToSpeechManager : MonoBehaviour
{
    private static TextToSpeechManager _instance;

    public static TextToSpeechManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindFirstObjectByType<TextToSpeechManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("TextToSpeechManager");
                    _instance = go.AddComponent<TextToSpeechManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
        private set
        {
            _instance = value;
        }
    }
    
    // Android TTS Variables
    private AndroidJavaObject _ttsObject;
#if UNITY_ANDROID
#pragma warning disable 0414
    private bool _isInitialized = false;
#pragma warning restore 0414
#endif
    
    void Awake()
    {
        if (_instance == null) 
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this) 
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        #if UNITY_ANDROID && !UNITY_EDITOR
        InitializeAndroidTTS();
        #endif
    }

    private void InitializeAndroidTTS()
    {
        try
        {
            // Initialize TTS with the Unity Activity as context
            // We need a proxy for OnInitListener
            _ttsObject = new AndroidJavaObject("android.speech.tts.TextToSpeech", 
                GetUnityActivity(), 
                new TTSOnInitListener(this));
        }
        catch (System.Exception e)
        {
            Debug.LogError("TTS Init Failed: " + e.Message);
        }
    }

    private AndroidJavaObject GetUnityActivity()
    {
        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            return unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
        }
    }

    public void OnTTSInit(int status)
    {
        // status: 0 = SUCCESS, -1 = ERROR
        if (status == 0) // TextToSpeech.SUCCESS
        {
            Debug.Log("TTS Initialized Successfully.");
            
            // Set Language to US
            int result = _ttsObject.Call<int>("setLanguage", new AndroidJavaClass("java.util.Locale").GetStatic<AndroidJavaObject>("US"));
            
            if (result == -1 || result == -2) // LANG_MISSING_DATA or LANG_NOT_SUPPORTED
            {
                Debug.LogError("TTS Language US not supported/missing data.");
            }
            else
            {
#if UNITY_ANDROID
                _isInitialized = true;
#endif
            }
        }
        else
        {
            Debug.LogError("TTS Init Failed with status: " + status);
        }
    }

    public void Speak(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Debug.Log("TTS Speaking: " + text);

        #if UNITY_EDITOR || UNITY_STANDALONE_WIN
            // Windows Fallback using PowerShell
            try {
                System.Diagnostics.Process.Start("powershell", $"-c \"Add-Type -AssemblyName System.Speech; (New-Object System.Speech.Synthesis.SpeechSynthesizer).Speak('{text}');\"");
            } catch (System.Exception e) {
                Debug.LogError("Windows TTS Error: " + e.Message);
            }
        #elif UNITY_ANDROID
            if (_isInitialized && _ttsObject != null)
            {
                // Call speak method: speak(String text, int queueMode, HashMap<String, String> params)
                // queueMode 0 = QUEUE_FLUSH (interrupts), 1 = QUEUE_ADD
                _ttsObject.Call<int>("speak", text, 0, null);
            }
            else
            {
                Debug.LogWarning("TTS Not Initialized yet. Skipping: " + text);
            }
        #endif
    }

    // Proxy for OnInitListener
    private class TTSOnInitListener : AndroidJavaProxy
    {
        private TextToSpeechManager _manager;

        public TTSOnInitListener(TextToSpeechManager manager) : base("android.speech.tts.TextToSpeech$OnInitListener")
        {
            _manager = manager;
        }

        public void onInit(int status)
        {
            _manager.OnTTSInit(status);
        }
    }
}
