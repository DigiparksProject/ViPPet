using UnityEngine;
using UnityEngine.InputSystem;

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class StepsController : MonoBehaviour
{
    public bool isReady;
    public float currentSteps;
    public float totalSteps;

    private long stepOffset = 0;
    private float logTimer = 0f;
    private const float logInterval = 5f;

    void Start()
    {
        if (Application.isEditor) return;

        RequestPermission();

        if (StepCounter.current != null) { 
            InputSystem.EnableDevice(StepCounter.current);
            isReady = true;
        }
        else
            Debug.Log("[StepsController] StepCounter device not found.");
    }

    void Update()
    {
        if (Application.isEditor) return;
        if (StepCounter.current == null) return;

        if (stepOffset == 0)
        {
            stepOffset = StepCounter.current.stepCounter.ReadValue();
            Debug.Log("[StepsController] Steps Offset: " + stepOffset);
        }

        long steps = StepCounter.current.stepCounter.ReadValue() - stepOffset;

        logTimer += Time.deltaTime;

        if (logTimer >= logInterval)
        {
            Debug.Log("[StepsController] Steps: " + steps);
            currentSteps = steps;
            logTimer = 0f;
        }
    }

    void RequestPermission()
    {
        #if UNITY_ANDROID && !UNITY_EDITOR
                string permission = "android.permission.ACTIVITY_RECOGNITION";

                if (!Permission.HasUserAuthorizedPermission(permission))
                {
                    Permission.RequestUserPermission(permission);
                    Debug.Log("[StepsController] Requested Activity Recognition permission");
                }
                else
                {
                    Debug.Log("[StepsController] Activity Recognition permission already granted");
                }
        #endif

        #if UNITY_EDITOR
                Debug.Log("[StepsController] Editor platform — skipping permission request");
        #endif
    }
}
