using UnityEngine;

public class SpinController : MonoBehaviour
{
    [SerializeField] private Transform compassNeedle; 
    [SerializeField] private float smoothSpeed = 5f;  

    void Start()
    {
        
        Input.compass.enabled = true;

    }

    void Update()
    {
        
        float targetAngle = Input.compass.trueHeading;

        
        Quaternion targetRotation = Quaternion.Euler(0, targetAngle, 0);

        
        compassNeedle.rotation = Quaternion.Slerp(
            compassNeedle.rotation,
            targetRotation,
            Time.deltaTime * smoothSpeed
        );
    }
}
