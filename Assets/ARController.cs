using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem.EnhancedTouch; // New Input System
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch; // Alias to avoid conflict

[RequireComponent(typeof(ARRaycastManager))]
public class ARController : MonoBehaviour
{
    private ARRaycastManager _raycastManager;
    private GameObject _spawnedObject;

    [SerializeField]
    private GameObject _contentPrefab;

    [SerializeField]
    private Camera _arCamera;

    private List<ARRaycastHit> _hits = new List<ARRaycastHit>();

    void Awake()
    {
        _raycastManager = GetComponent<ARRaycastManager>();
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    void Update()
    {
        // New Input System Touch Logic
        if (Touch.activeTouches.Count > 0)
        {
            Touch touch = Touch.activeTouches[0];

            // TouchPhase.Began in New Input is usually checked via phase
            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                // Note: EnhancedTouch positions are screen space, same as headers
                if (_raycastManager.Raycast(touch.screenPosition, _hits, TrackableType.PlaneWithinPolygon))
                {
                    Pose hitPose = _hits[0].pose;

                    if (_spawnedObject == null)
                    {
                        _spawnedObject = Instantiate(_contentPrefab, hitPose.position, hitPose.rotation);
                        
                        // Default to Main Camera if not assigned
                        if (_arCamera == null) _arCamera = Camera.main;

                        // Make the object face the camera (Y-axis only usually better, but keeping original logic)
                        if (_arCamera != null)
                        {
                            _spawnedObject.transform.LookAt(new Vector3(_arCamera.transform.position.x, _spawnedObject.transform.position.y, _arCamera.transform.position.z));
                        }
                        
                        Debug.Log("Object placed at: " + hitPose.position);
                    }
                    else
                    {
                        // Reposition
                        _spawnedObject.transform.position = hitPose.position;
                    }
                }
            }
        }
    }
}
