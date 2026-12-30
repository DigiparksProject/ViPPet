using UnityEngine;

public class GyroCameraController : MonoBehaviour
{
    public float tiltAmount = 5f;      // How many degrees max tilt
    public float smooth = 5f;          // Smoothing factor

    private Quaternion baseRotation;

    void Start()
    {
        baseRotation = transform.localRotation;

        if (!SystemInfo.supportsGyroscope)
        {
            Debug.LogWarning("Gyroscope not supported");
            enabled = false;
            return;
        }

        Input.gyro.enabled = true;
    }

    void Update()
    {
        // Gyro rotation is in a weird coordinate system.
        Quaternion deviceRotation = Input.gyro.attitude;
        deviceRotation = new Quaternion(deviceRotation.x, deviceRotation.y, -deviceRotation.z, -deviceRotation.w);

        // Convert gyro orientation to small tilt only.
        Vector3 tilt = deviceRotation.eulerAngles;

        // Tilt is in 0-360 so convert to -180 to +180
        if (tilt.x > 180) tilt.x -= 360;
        if (tilt.y > 180) tilt.y -= 360;

        // LIMIT tilt to your small range
        float xTilt = Mathf.Clamp(tilt.x, -tiltAmount, tiltAmount);
        float yTilt = Mathf.Clamp(tilt.y, -tiltAmount, tiltAmount);

        // Apply soft camera tilt
        Quaternion target = baseRotation * Quaternion.Euler(xTilt, yTilt, 0);
        transform.localRotation = Quaternion.Lerp(transform.localRotation, target, Time.deltaTime * smooth);
    }
}


