using UnityEngine;

public class SensorManager : MonoBehaviour
{
    [Header("References")]
    public GameObject cube;             
    public Camera mainCamera;

    [Header("Scripts")]
    public TiltMovementController tiltScript;
    public GyroCameraController gyroScript;
    public SpinController compassScript;

    void Start()
    {
        // Disable all optional sensors at start
        DisableAllSensors();
    }

    public void EnableAccelerometer()
    {
        DisableAllSensors();
        tiltScript.enabled = true;
    }

    public void EnableGyroscope()
    {
        DisableAllSensors();
        gyroScript.enabled = true;
    }

    public void EnableCompass()
    {
        DisableAllSensors();
        compassScript.enabled = true;
    }

    public void DisableAllSensors()
    {
        tiltScript.enabled = false;
        gyroScript.enabled = false;
        compassScript.enabled = false;
    }
}
