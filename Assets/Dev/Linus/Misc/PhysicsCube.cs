using NUnit.Framework.Constraints;
using UnityEngine;

public class PhysicsCube : MonoBehaviour
{
    private Rigidbody rb;

    private Vector3 inputVector;
    private Vector3 movement;

    private float forceMultiplier = 20f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }
    private void Update()
    {
        inputVector = Input.acceleration;
        movement = new Vector3(inputVector.x, 0, inputVector.y);
    }

    private void FixedUpdate()
    {
        rb.AddForce(movement * forceMultiplier);
    }
}
