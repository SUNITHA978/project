using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Animator))]
public class AvatarController : MonoBehaviour
{
    private Animator _animator;

    void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    public void PlaySign(string signLabel)
    {
        Debug.Log("Avatar playing sign: " + signLabel);
        
        // Assumption: The Animator Controller has triggers matching the sign labels (e.g., "Hello", "Thanks")
        // Check if parameter exists usually, but here we just try SetTrigger
        try 
        {
            _animator.SetTrigger(signLabel);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Animation trigger not found for: " + signLabel + ". " + e.Message);
        }
    }
}
