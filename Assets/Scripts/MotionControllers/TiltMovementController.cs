using UnityEngine;

public class TiltMovementController : MonoBehaviour
{
    public float speed = 10f;
    public float smooth = 5f;

    private Rigidbody rb;
    private Vector3 velocity;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        Vector3 tilt = Input.acceleration;

        // Map tilt axes (phone forward/back = cube forward/back)
        Vector3 direction = new Vector3(tilt.x, 0, tilt.y);

        // Smooth motion
        velocity = Vector3.Lerp(velocity, direction * speed, Time.deltaTime * smooth);

        // Apply movement but force Y = 0 so it never jumps/falls
        rb.linearVelocity = new Vector3(velocity.x, 0f, velocity.z);
    }
}
