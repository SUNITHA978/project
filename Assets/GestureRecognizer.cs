using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using System.Linq;

// Note: In a real project, you would import the TensorFlow Lite Unity Plugin namespace here.
using TensorFlowLite; 

public class GestureRecognizer : MonoBehaviour
{
    [Header("Model Settings")]
    [SerializeField]
    private string _modelFileName = "model.tflite";
    
    [SerializeField]
    private TextAsset _labelsFile;
    
    [Header("Inference")]
    [SerializeField]
    private Camera _arCamera; // To capture frames if not using ARFoundation camera image directly

    public System.Action<string, float> OnGestureRecognized;

    private bool _isProcessing = false;
    private string[] _labels;

    [Header("Detection Settings")]
    [Range(0f, 1f)]
    public float detectionThreshold = 0.45f; 

    [Range(0.01f, 1f)]
    [Tooltip("Smoothing speed. Lower is smoother/slower, Higher is faster/twitchy.")]
    public float smoothingSpeed = 0.4f;

    [Tooltip("How many frames the same gesture must be detected before confirming.")]
    public int consecutiveDetectionFrames = 2;

    private float[] _smoothedScores;
    private int _consecutiveCount = 0;
    private int _nothingCount = 0;
    private string _lastCandidate = "";
    
    [Header("Manual Capture")]
    [Tooltip("If true, the recognizer only runs when CaptureSingleFrame() is called.")]
    public bool isManualCaptureOnly = true; 
    
    private bool _captureRequested = false;

    void OnEnable()
    {
        ResetState();
    }

    void Start()
    {
        ResetState();

        // Safety Fallback: Automatically update old saved model names
        if (string.IsNullOrEmpty(_modelFileName) || _modelFileName == "model_unquant.tflite") 
        {
            _modelFileName = "model.tflite";
            Debug.LogWarning("Model ID overridden, defaulting to: " + _modelFileName);
        }

        LoadLabels();
        // LoadModel(); // Removed (using async LoadFilesAndInit now)
    }

    private void ResetState()
    {
        _isProcessing = false;
        _consecutiveCount = 0;
        _nothingCount = 0;
        _lastCandidate = "";
        
        // Clear buffer
        if (_smoothedScores != null)
        {
            System.Array.Clear(_smoothedScores, 0, _smoothedScores.Length);
        }
        
        Debug.Log("GestureRecognizer: State Reset.");
    }

    void Update()
    {
        if (!_isProcessing)
        {
            // If manual capture is requested, ALWAYS process frame even if paused.
            // Otherwise, only run if not paused and continuous scanning is active.
            if (_captureRequested || (!_isPaused && !isManualCaptureOnly))
            {
                StartCoroutine(ProcessFrame());
            }
        }
    }

    public void CaptureSingleFrame()
    {
        _captureRequested = true;
    }

    private bool _isPaused = false;
    public void SetPaused(bool paused)
    {
        _isPaused = paused;
        if (paused)
        {
            // Optional: reset state
            _consecutiveCount = 0;
            _nothingCount = 0;
            // OnGestureRecognized?.Invoke("", 0f); // Don't clear output, let UI handle it
        }
    }

    public RenderTexture GetDebuggerTexture()
    {
        return _resizeTexture;
    }

    private void LoadLabels()
    {
        // 1. Default fallback
        List<string> finalLabels = new List<string>() { "Hello", "Fine", "No", "Yes", "Help" };

        // 2. Try Loading from StreamingAssets (TFLite Export)
        // On Android, we need to copy to persistentDataPath first if not already done.
        // But for simplicity in LoadLabels, we will try to read from persistent path if it exists there, 
        // or let the Coroutine handle the copying first.
        
        StartCoroutine(LoadFilesAndInit());
    }

    private IEnumerator LoadFilesAndInit()
    {
        string headerPath = System.IO.Path.Combine(Application.streamingAssetsPath, "labels.txt");
        string modelPath = System.IO.Path.Combine(Application.streamingAssetsPath, _modelFileName);

        string finalLabelsPath = System.IO.Path.Combine(Application.persistentDataPath, "labels.txt");
        string finalModelPath = System.IO.Path.Combine(Application.persistentDataPath, _modelFileName);

        // 1. Copy Labels
        debugInitStatus = "Copying labels...";
        if (headerPath.Contains("://") || headerPath.Contains("jar:"))
        {
            using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequest.Get(headerPath))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    System.IO.File.WriteAllBytes(finalLabelsPath, www.downloadHandler.data);
                }
                else
                {
                    debugInitStatus = "Labels Copy Failed: " + www.error;
                }
            }
        }
        else // Editor/Standalone
        {
             if (System.IO.File.Exists(headerPath))
                 System.IO.File.Copy(headerPath, finalLabelsPath, true);
        }

        // 2. Load Labels from Persistent Path
        if (System.IO.File.Exists(finalLabelsPath))
        {
            try 
            {
                string[] fileLines = System.IO.File.ReadAllLines(finalLabelsPath);
                List<string> finalLabels = new List<string>();
                foreach (string line in fileLines)
                {
                    if (!string.IsNullOrWhiteSpace(line)) finalLabels.Add(line.Trim());
                }
                _labels = finalLabels.ToArray();
                 debugInitStatus = $"Labels Loaded: {_labels.Length}";
            }
            catch (System.Exception e) { debugInitStatus = "Labels Read Err: " + e.Message; }
        }
        else
        {
             // Fallback to inspector
             if (_labelsFile != null)
             {
                 string[] loaded = _labelsFile.text.Split(new char[] { '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
                 _labels = loaded;
             }
        }


        // 3. Copy Model
        debugInitStatus = "Copying model...";
        byte[] modelData = null;
        
        if (modelPath.Contains("://") || modelPath.Contains("jar:"))
        {
            using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequest.Get(modelPath))
            {
                yield return www.SendWebRequest();
                if (www.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    modelData = www.downloadHandler.data;
                    System.IO.File.WriteAllBytes(finalModelPath, modelData);
                }
                else
                {
                    debugInitStatus = "Model Copy Failed: " + www.error;
                }
            }
        }
        else
        {
             if (System.IO.File.Exists(modelPath))
             {
                 modelData = System.IO.File.ReadAllBytes(modelPath);
                 System.IO.File.WriteAllBytes(finalModelPath, modelData); // Ensure consistency
             }
        }

        // 4. Init TFLite
        if (modelData != null)
        {
            InitializeInterpreter(modelData);
        }
        else if (System.IO.File.Exists(finalModelPath))
        {
             InitializeInterpreter(System.IO.File.ReadAllBytes(finalModelPath));
        }
        else
        {
            debugInitStatus = "Model File NOT Found!";
        }
    }

    private string debugInitStatus = "Initializing...";

    // --- REAL IMPLEMENTATION ---
    // (Plugin is now installed)
    private Interpreter _interpreter;
    private float[] _outputs; 
    private float[,,] _inputs; // 224, 224, 3
    private Texture2D _captureTexture;
    private RenderTexture _resizeTexture;

    private void InitializeInterpreter(byte[] modelData)
    {
        try
        {
             var options = new InterpreterOptions();
             options.threads = 2; 
             _interpreter = new Interpreter(modelData, options);
             _interpreter.ResizeInputTensor(0, new int[] { 1, 128, 128, 3 });
             _interpreter.AllocateTensors();
             
             int outputCount = _interpreter.GetOutputTensorInfo(0).shape[1];
             _outputs = new float[outputCount];
             _inputs = new float[128, 128, 3];

             _captureTexture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
             _resizeTexture = new RenderTexture(128, 128, 24);
             
             debugInitStatus = "Success! TFLite Running.";
             Debug.Log("TFLite Initialized.");
        }
        catch (System.Exception e)
        {
            debugInitStatus = "Init Exception: " + e.Message;
            Debug.LogError("TFLite Init Failed: " + e.Message);
        }

    }

    private void RunInference()
    {
        if (_interpreter == null) return;

        try 
        {
            // 1. Capture Screen
            // The AI model requires a square image (aspect ratio 1:1). 
            // Phones are usually 16:9 or 20:9. We need to crop a perfect square from the DEAD CENTER of the screen.
            int minDim = Mathf.Min(Screen.width, Screen.height);
            
            // Calculate the exact center of the screen to start our square crop
            int startX = (Screen.width - minDim) / 2;
            int startY = (Screen.height - minDim) / 2;
            
            if (_captureTexture == null || _captureTexture.width != minDim)
            {
                _captureTexture = new Texture2D(minDim, minDim, TextureFormat.RGB24, false);
            }
            
            // ReadPixels reads from (x, y) upward and rightward. 
            // In Unity, Screen Space Y=0 is the BOTTOM of the screen. 
            // This natively matches our startY calculation.
            _captureTexture.ReadPixels(new Rect(startX, startY, minDim, minDim), 0, 0);
            _captureTexture.Apply();

            // 2. Resize to 128x128
            // Sometimes ReadPixels flips the image vertically depending on the graphics API (Vulkan/GLES).
            // We use Blit to resize. If we need to flip it here to fix orientation, we can use scale/offset.
            // For now, doing a standard Blit. We'll adjust the pixel reading logic below instead.
            Graphics.Blit(_captureTexture, _resizeTexture);
            
            // 3. Read pixels from Render Texture check
            Texture2D scaledTex = new Texture2D(128, 128, TextureFormat.RGB24, false);
            RenderTexture.active = _resizeTexture;
            scaledTex.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
            scaledTex.Apply();
            RenderTexture.active = null;

            // 4. To Tensor
            Color32[] pixels = scaledTex.GetPixels32();
            
            for (int i = 0; i < pixels.Length; i++)
            {
                int iy = i / 128;
                int ix = i % 128;

                // The screenshot shows the image in the bottom-left debugger is upside down relative to the world!
                // ReadPixels often grabs the image upside down on Android due to Vulkan/OpenGL differences.
                // We must flip the Y-axis when feeding the pixels into the tensor so the AI sees it right-side up.
                
                float r = pixels[i].r;
                float g = pixels[i].g;
                float b = pixels[i].b;

                // Normalize: Model expects 0-255 inputs because of Rescaling layer
                float nr = r;
                float ng = g;
                float nb = b;

                // Force Flip Y (127 - iy) so the image is upright for the AI
                _inputs[127 - iy, ix, 0] = nr;
                _inputs[127 - iy, ix, 1] = ng;
                _inputs[127 - iy, ix, 2] = nb;
            }
            
            Destroy(scaledTex); // Cleanup

            // 5. Invoke
            _interpreter.SetInputTensorData(0, _inputs);
            _interpreter.Invoke();
            _interpreter.GetOutputTensorData(0, _outputs);

            // 6. EMA Smoothing & Result
            if (_smoothedScores == null || _smoothedScores.Length != _outputs.Length)
            {
                _smoothedScores = new float[_outputs.Length];
            }

            float maxVal = 0f;
            int maxIdx = -1;

            for (int i = 0; i < _outputs.Length; i++)
            {
                if (_captureRequested)
                {
                    _smoothedScores[i] = _outputs[i];
                }
                else
                {
                    _smoothedScores[i] = Mathf.Lerp(_smoothedScores[i], _outputs[i], smoothingSpeed);
                }

                if (_smoothedScores[i] > maxVal)
                {
                    maxVal = _smoothedScores[i];
                    maxIdx = i;
                }
            }

            if (maxIdx >= 0 && (maxVal > detectionThreshold || _captureRequested) && maxIdx < _labels.Length)
            {
                _nothingCount = 0;
                string candidate = _labels[maxIdx];

                if (candidate == _lastCandidate)
                {
                    _consecutiveCount++;
                }
                else
                {
                    _consecutiveCount = 0;
                    _lastCandidate = candidate;
                }

                if (_consecutiveCount >= consecutiveDetectionFrames || _captureRequested)
                {
                    OnGestureRecognized?.Invoke(candidate, maxVal);
                    if (_captureRequested) _captureRequested = false;
                }
            }
            else
            {
                _consecutiveCount = 0;
                _lastCandidate = "";
                _nothingCount++;

                if (_captureRequested)
                {
                     OnGestureRecognized?.Invoke("Unknown", 0f);
                     _captureRequested = false;
                }
                else if ((_nothingCount >= consecutiveDetectionFrames) && !isManualCaptureOnly)
                {
                    OnGestureRecognized?.Invoke("", 0f);
                    _nothingCount = 0; 
                }
            }
        } 
        catch (System.Exception ex) 
        {
            Debug.LogError("RunInference Error: " + ex.Message);
            OnGestureRecognized?.Invoke("ERR: " + ex.Message, 0f);
            if (_captureRequested) _captureRequested = false;
        }
    }

    private IEnumerator ProcessFrame()
    {
        _isProcessing = true;

        _isProcessing = true;

        // Interpreter init is now async in Start()
        if (_interpreter == null) 
        {
             // If manual capture was requested, inform the user that it failed
             if (_captureRequested)
             {
                 OnGestureRecognized?.Invoke("ERR: AI Model Not Loaded (" + debugInitStatus + ")", 0f);
                 _captureRequested = false;
             }
             
             // Wait...
             _isProcessing = false;
             yield break; 
        }

        // Wait for end of frame to read screen
        yield return new WaitForEndOfFrame();

        if (_interpreter != null)
        {
            RunInference();
        }
        else
        {
             // Fallback simulation if Init failed
             // Fallback simulation if Init failed
             // if (Random.value > 0.98f && _labels != null && _labels.Length > 0) 
             // {
             //    string detectedLabel = _labels[Random.Range(0, _labels.Length)].Trim();
             //    OnGestureRecognized?.Invoke(detectedLabel + " (Sim)", 0.95f);
             // }
        }

        _isProcessing = false;
    }

}
