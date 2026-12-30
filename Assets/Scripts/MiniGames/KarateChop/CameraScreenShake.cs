using UnityEngine;

public enum CameraShakeDirection
{
    Horizontal,
    Vertical,
    Both,
}

public class CameraScreenShake : MonoBehaviour
{
    [Header("Shake Settings")]
    [SerializeField] private AnimationCurve shakeCurve;
    [SerializeField] private float shakeAmount = 0.2f;

    [Header("Burst Settings")]
    [SerializeField] private float burstDuration = 0.25f;
    [SerializeField] private float burstSpeed = 8f;
    [SerializeField] private CameraShakeDirection burstShakeDirection = CameraShakeDirection.Vertical;

    [Header("Continuous Settings")]
    [SerializeField] private float continuousSpeed = 5f;
    [SerializeField] private CameraShakeDirection continuousShakeDirection = CameraShakeDirection.Horizontal;

    private Vector3 originalPosition;

    private bool continuousShaking;
    private bool burstShaking;

    private float burstTimer;
    private float continuousTimer;
    private float initialShakeAmount;


    private void Awake()
    {
        originalPosition = transform.localPosition;
        initialShakeAmount = shakeAmount;
    }


    private void LateUpdate()
    {
        Vector3 offset = Vector3.zero;

        // Continuous shake
        if (continuousShaking)
        {
            continuousTimer += Time.deltaTime * continuousSpeed;

            float t = continuousTimer % 1f;

            float curveValue = shakeCurve.Evaluate(t);
            //float y = shakeCurve.Evaluate((t + 0.25f) % 1f);

            switch(continuousShakeDirection)
            {
                case CameraShakeDirection.Horizontal:
                    offset += new Vector3(curveValue, 0f, 0f) * shakeAmount;
                    break;
                case CameraShakeDirection.Vertical:
                    offset += new Vector3(0f, curveValue, 0f) * shakeAmount;
                    break;
                case CameraShakeDirection.Both:
                    offset += new Vector3(curveValue, curveValue, 0f) * shakeAmount;
                    break;
            }
        }

        // Burst shake
        if (burstShaking)
        {
            burstTimer += Time.deltaTime;

            float t = burstTimer / burstDuration;

            if (t >= 1f)
            {
                burstShaking = false;
            }
            else
            {
                float curveValue = shakeCurve.Evaluate((t + 0.25f) % 1f);

                switch (burstShakeDirection)
                {
                    case CameraShakeDirection.Horizontal:
                        offset += new Vector3(curveValue, 0f, 0f) * shakeAmount;
                        break;
                    case CameraShakeDirection.Vertical:
                        offset += new Vector3(0f, curveValue, 0f) * shakeAmount;
                        break;
                    case CameraShakeDirection.Both:
                        offset += new Vector3(curveValue, curveValue, 0f) * shakeAmount;
                        break;
                }
            }
        }

        transform.localPosition = originalPosition + offset;
    }

    public void StartContinuousShake()
    {
        shakeAmount = initialShakeAmount;
        continuousShaking = true;
    }

    public void StopContinuousShake()
    {
        continuousShaking = false;
        continuousTimer = 0f;
    }

    public void IncreaseContinuousShakeIntensity(float intensity)
    {
        shakeAmount += intensity;
    }

    public void ShakeBurst(float amount, float duration)
    {
        shakeAmount = amount;
        burstDuration = duration;

        burstTimer = 0f;
        burstShaking = true;
    }
}
