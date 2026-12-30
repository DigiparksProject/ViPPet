using System;
using UnityEngine;

public class ShakeDetector : MonoBehaviour
{
    public Action<bool> OnShakeDetected;
    public float shakeThreshold = 3.0f;
    public float shakeCallbackInterval = 0.1f;
    public float decayRate = 2.0f;

    private float shakeTimer = 0f;
    private bool debugAutoShakeActive = false;

    private void Update()
    {
        //Hijack shake-detection and trigger auto-success for debug purpose.
        if(debugAutoShakeActive)
        {
            ShakeDetectionCallback(true);
            return;
        }

        Vector3 acceleration = Input.acceleration;

        float shakeAmount = acceleration.sqrMagnitude - 1.0f;

        if (shakeAmount > shakeThreshold)
        {
            shakeTimer += Time.deltaTime;
        }
        else
        {
            shakeTimer -= Time.deltaTime * decayRate;
            shakeTimer = Mathf.Max(shakeTimer, 0.0f);
        }

        if (shakeTimer >= shakeCallbackInterval)
        {
            ShakeDetectionCallback(true);
        }
        else if (shakeTimer <= 0.0f)
        {
            ShakeDetectionCallback(false);
        }
    }

    private void ShakeDetectionCallback(bool shakeActive)
    {
        if (OnShakeDetected != null)
        {
            OnShakeDetected.Invoke(shakeActive);
        }
    }

    public void ForceDebugShake(bool shakeActive)
    {
        debugAutoShakeActive = shakeActive;
    }
}