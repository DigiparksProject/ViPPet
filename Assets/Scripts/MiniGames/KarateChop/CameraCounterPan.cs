using UnityEngine;

public class CameraCounterPan : MonoBehaviour
{
    public float counterPanValue = 0.7f;
    private Transform parent;

    private void Start()
    {
        parent = transform.parent;
    }

    private void LateUpdate()
    {  
        float parentXRot = parent.localEulerAngles.x;

        if (parentXRot > 180)
        {
            parentXRot -= 360;
        }

        float targetXRot = -parentXRot * counterPanValue;

        //Without smoothing
        transform.localRotation = Quaternion.Euler(targetXRot, 0, 0);
    }
}
