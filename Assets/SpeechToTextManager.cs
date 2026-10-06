using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Android;

public class SpeechToTextManager : MonoBehaviour
{
    public static SpeechToTextManager Instance;

    public System.Action<string> OnSpeechRecognized;
    public System.Action<string> OnSpeechError;
    public System.Action OnSpeechStart;
    public System.Action OnSpeechEnd;

    private bool _isListening = false;

    // Android Objects
    private AndroidJavaObject _speechRecognizer;
    private AndroidJavaObject _recognizerIntent;
    private RecognitionListenerProxy _listenerProxy;

    // Thread Dispatching
    private Queue<System.Action> _mainThreadActions = new Queue<System.Action>();
    private object _queueLock = new object();

    void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else 
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        if (Application.platform == RuntimePlatform.Android)
        {
            RequestMicrophonePermission();
            InitializeSpeechRecognizer();
        }
    }

    void Update()
    {
        lock (_queueLock)
        {
            while (_mainThreadActions.Count > 0)
            {
                _mainThreadActions.Dequeue()?.Invoke();
            }
        }
    }

    private void RequestMicrophonePermission()
    {
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }
    }

    private void InitializeSpeechRecognizer()
    {
        // Run on UI thread to create SpeechRecognizer
        RunOnAndroidUiThread(() => {
            AndroidJavaObject activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
            AndroidJavaClass speechRecognizerClass = new AndroidJavaClass("android.speech.SpeechRecognizer");
            
            if (speechRecognizerClass != null)
            {
                _speechRecognizer = speechRecognizerClass.CallStatic<AndroidJavaObject>("createSpeechRecognizer", activity);
                
                if (_speechRecognizer != null)
                {
                    _listenerProxy = new RecognitionListenerProxy(this);
                    _speechRecognizer.Call("setRecognitionListener", _listenerProxy);

                    AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent");
                    string actionRecognizeSpeech = "android.speech.action.RECOGNIZE_SPEECH";
                    _recognizerIntent = new AndroidJavaObject("android.content.Intent", actionRecognizeSpeech);
                    
                    // High Accuracy Settings
                    _recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "free_form");
                    _recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PARTIAL_RESULTS", true);
                    _recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.MAX_RESULTS", 5); 
                    // Create generous silence windows for short utterances (like letters)
                    _recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.SPEECH_INPUT_POSSIBLY_COMPLETE_SILENCE_LENGTH_MILLIS", 5000); // 5s wait
                    _recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.SPEECH_INPUT_COMPLETE_SILENCE_LENGTH_MILLIS", 5000); // 5s wait
                    // Ensure we capture everything
                    _recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.DICTATION_MODE", true); 
                }
            }
        });
    }

    public void StartListening()
    {
        if (_isListening) return;

        if (Application.platform == RuntimePlatform.Android)
        {
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Debug.LogError("STT: Microphone permission not granted.");
                RequestMicrophonePermission();
                return;
            }

            if (_speechRecognizer != null)
            {
                 RunOnAndroidUiThread(() => {
                    _speechRecognizer.Call("startListening", _recognizerIntent);
                 });
                 _isListening = true;
                 OnSpeechStart?.Invoke();
                 Debug.Log("STT: Android Start Listening...");
            }
            else
            {
                Debug.LogError("STT: SpeechRecognizer is null. Re-initializing...");
                InitializeSpeechRecognizer();
            }
        }
        else
        {
            // Unity Editor Simulation
            _isListening = true;
            OnSpeechStart?.Invoke();
            Debug.Log("STT: Simulated Start Listening...");
            StartCoroutine(SimulateSpeech());
        }
    }

    public void StopListening()
    {
        if (!_isListening) return;

        if (Application.platform == RuntimePlatform.Android && _speechRecognizer != null)
        {
             RunOnAndroidUiThread(() => {
                _speechRecognizer.Call("stopListening");
             });
        }
        
        _isListening = false;
        OnSpeechEnd?.Invoke();
        Debug.Log("STT: Stop Listening.");
    }

    private void RunOnAndroidUiThread(System.Action action)
    {
        AndroidJavaObject activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer").GetStatic<AndroidJavaObject>("currentActivity");
        activity.Call("runOnUiThread", new AndroidJavaRunnable(action));
    }

    public void EnqueueAction(System.Action action)
    {
        lock (_queueLock)
        {
            _mainThreadActions.Enqueue(action);
        }
    }

    private IEnumerator SimulateSpeech()
    {
        yield return new WaitForSeconds(2.0f);
        
        string simulatedText = "Hello World";
        Debug.Log("STT Result: " + simulatedText);
        
        OnSpeechRecognized?.Invoke(simulatedText);
        
        _isListening = false; // Auto-stop after simulation
        OnSpeechEnd?.Invoke();
    }

    // Proxy Class for Android Callbacks
    class RecognitionListenerProxy : AndroidJavaProxy
    {
        private SpeechToTextManager _manager;

        public RecognitionListenerProxy(SpeechToTextManager manager) : base("android.speech.RecognitionListener")
        {
            _manager = manager;
        }

        public void onReadyForSpeech(AndroidJavaObject paramsBundle) { Debug.Log("STT: onReadyForSpeech"); }
        public void onBeginningOfSpeech() { Debug.Log("STT: onBeginningOfSpeech"); }
        public void onRmsChanged(float rmsdB) { }
        public void onBufferReceived(byte[] buffer) { }
        
        public void onEndOfSpeech() 
        { 
            Debug.Log("STT: onEndOfSpeech"); 
            _manager.EnqueueAction(() => {
                 _manager._isListening = false;
                 _manager.OnSpeechEnd?.Invoke();
            });
        }

        public void onError(int error) 
        { 
            Debug.LogError("STT Error Code: " + error);
            _manager.EnqueueAction(() => {
                 _manager._isListening = false;
                 
                 string errorMessage = "Error: " + error;
                 switch(error) {
                     case 7: errorMessage = "No match (Try speaking louder/closer)"; break;
                     case 6: errorMessage = "No speech input"; break;
                 }
                 
                 _manager.OnSpeechError?.Invoke(errorMessage);
                 _manager.OnSpeechEnd?.Invoke();
            });
        }

        public void onResults(AndroidJavaObject results)
        {
            Debug.Log("STT: onResults");
            
            // "results_recognition" constant value
            AndroidJavaObject matches = results.Call<AndroidJavaObject>("getStringArrayList", "results_recognition");
            
            // Note: retrieving float scores ("confidence_scores") can be tricky in JNI, often better to just take the first result
            // as it is sorted by confidence by Android default.

            if (matches != null)
            {
                 int size = matches.Call<int>("size");
                 if (size > 0)
                 {
                     string bestMatch = matches.Call<string>("get", 0);
                     _manager.EnqueueAction(() => {
                         _manager.OnSpeechRecognized?.Invoke(bestMatch);
                     });
                 }
            }
        }

        public void onPartialResults(AndroidJavaObject partialResults) { }
        public void onEvent(int eventType, AndroidJavaObject paramsBundle) { }
    }
}
