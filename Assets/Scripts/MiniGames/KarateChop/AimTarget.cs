using System;
using System.Collections;
using UnityEngine;

public enum ChopTimingQuality
{
    Perfect,
    Good,
    Okay,
    Poor
}

public class AimTarget : MonoBehaviour
{
    public float startHeight = -0.5f;
    public float maxHeight = 1f;
    public float moveDuration = 3f;
    public float startRotation = 0f;
    public float finalXRotation = -30;
    public float duration = 3f;

    public Color startColor = Color.white;
    public Color finalColor = Color.green;

    public AnimationCurve movementCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve rotationCurve = AnimationCurve.Linear(0, 0, 1, 1);
    public AnimationCurve colorCurve =
    AnimationCurve.EaseInOut(0, 0, 1, 1);

    public event Action<ChopTimingQuality> ChopTimingQualityChanged;

    [SerializeField] private float perfectWindow = 0.05f;
    [SerializeField] private float goodWindow = 0.12f;
    [SerializeField] private float okayWindow = 0.22f;

    private float elapsedTime;
    private float normalizedTime;
    private bool isActive;
    private Transform originTransform;


    private ChopTimingQuality chopTiming = ChopTimingQuality.Poor;

    public ChopTimingQuality ChopTiming { get => chopTiming; set => chopTiming = value; }

    private void Awake()
    {
        originTransform = transform;
        SetTargetVisibility(false);
    }

    public void ActivateTarget()
    {
        StartCoroutine(MoveTowardsMaxHeightAndRotation());
        //StartCoroutine(ChangeColor());
        StartCoroutine(TimingRoutine());

        SetTargetVisibility(true);

        elapsedTime = 0f;
        normalizedTime = 0f;
        isActive = true;
    }

    private IEnumerator MoveTowardsMaxHeightAndRotation()
    {
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;

            // Normalized time: 0 -> 1
            float time = Mathf.Clamp01(elapsed / moveDuration);

            // Apply the animation curve
            float curveValue = movementCurve.Evaluate(time);

            // Position
            float currentHeight = Mathf.Lerp(
                startHeight,
                maxHeight,
                curveValue
            );

            Vector3 position = transform.position;
            position.y = currentHeight;
            transform.position = position;

            float rotCurveValue = rotationCurve.Evaluate(time);

            // Rotation
            float currentXRotation = Mathf.Lerp(
                startRotation,
                finalXRotation,
                rotCurveValue
            );

            Vector3 rotation = transform.eulerAngles;
            rotation.x = currentXRotation;
            transform.eulerAngles = rotation;

            yield return null;
        }

        // Ensure final values are exact
        Vector3 finalPosition = transform.position;
        finalPosition.y = maxHeight;
        transform.position = finalPosition;

        Vector3 finalRotation = transform.eulerAngles;
        finalRotation.x = finalXRotation;
        transform.eulerAngles = finalRotation;
    }

    /*
    private IEnumerator ChangeColor()
    {
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float time = Mathf.Clamp01(elapsed / duration);

            // Use the AnimationCurve to control the interpolation
            float curveValue = colorCurve.Evaluate(time);

            // Change the color
            Color currentColor = Color.Lerp(
                startColor,
                finalColor,
                curveValue
            );

            playerAimHandRenderer.material.color = currentColor;

            yield return null;
        }

        // Make sure we finish exactly on the final color
        playerAimHandRenderer.material.color = finalColor;
    }
    */

    private IEnumerator TimingRoutine()
    {
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;

            normalizedTime = Mathf.Clamp01(elapsedTime / duration);

            UpdateCurrentChopTimingValue();

            yield return null;
        }

        // Animation has reached the end.
        normalizedTime = 1f;
        isActive = false;
    }

    private void UpdateCurrentChopTimingValue()
    {
        ChopTimingQuality qualityBuffer = chopTiming;

        // Perfect is exactly in the middle.
        float perfectTime = 4f;

        // How far away from the perfect point are we?
        float distance = Mathf.Abs(elapsedTime - perfectTime);

        if (distance <= perfectWindow)
            chopTiming = ChopTimingQuality.Perfect;

        else if (distance <= goodWindow)
            chopTiming = ChopTimingQuality.Good;

        else if (distance <= okayWindow)
            chopTiming = ChopTimingQuality.Okay;

        else chopTiming = ChopTimingQuality.Poor;

        if(chopTiming != qualityBuffer)
        {
            ChopTimingQualityChanged?.Invoke(chopTiming);
        }
    }

    private void SetTargetVisibility(bool visible)
    {
        MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>();
        foreach(MeshRenderer renderer in renderers)
        {
            if (!renderer.gameObject.CompareTag("Target"))
            {
                renderer.enabled = visible;
            }
        }
    }

    public void ResetAimTarget()
    {
        Debug.Log("Aim target reset");
        StopAllCoroutines();

        transform.position = originTransform.position;
        transform.rotation = originTransform.rotation;
        SetTargetVisibility(false);


        elapsedTime = 0f;
        normalizedTime = 0f;
        isActive = false;
    }
}
