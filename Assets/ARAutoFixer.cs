using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class ARAutoFixer : MonoBehaviour
{
    private string status = "Initializing AR Fixer...";

    void Start()
    {
        StartCoroutine(CheckAndFix());
    }

    IEnumerator CheckAndFix()
    {
        yield return new WaitForSeconds(1.0f); // Wait for AR Session to init

        Camera mainCam = Camera.main;
        if (mainCam == null)
        {
            status = "Error: No Main Camera found!";
            Debug.LogError(status);
            yield break;
        }

        status = "Checking Camera...";
        
        // 1. Check for ARCameraBackground
        var bg = mainCam.GetComponent<ARCameraBackground>();
        if (bg == null)
        {
            status = "Adding ARCameraBackground...";
            mainCam.gameObject.AddComponent<ARCameraBackground>();
            Debug.Log("Fixed: Added ARCameraBackground");
        }

        // 2. Fix Color
        if (mainCam.clearFlags != CameraClearFlags.SolidColor && mainCam.clearFlags != CameraClearFlags.Depth)
        {
             mainCam.clearFlags = CameraClearFlags.SolidColor;
             Debug.Log("Fixed: Set ClearFlags to SolidColor");
        }

        if (mainCam.backgroundColor != Color.black)
        {
            mainCam.backgroundColor = Color.black;
            Debug.Log("Fixed: Set Background Color to Black");
        }

        status = "AR Camera Setup Verified.";
    }

    void OnGUI()
    {
        GUIStyle style = new GUIStyle();
        style.fontSize = 25;
        style.normal.textColor = Color.red;
        GUI.Label(new Rect(10, 150, 800, 100), "AR Fixer: " + status, style);
    }
}
