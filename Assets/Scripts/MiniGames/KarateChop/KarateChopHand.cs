using UnityEngine;

public class KarateChopHand : MonoBehaviour
{
    public Transform targetTransform;
    public float handSpeed = 3f;
    public float minDampingValue = 0f;
    public float stopDampingDistance = 1.5f;
    public float maxDampingValue = 5f;
    public float maxDampingDistance = 0.1f;

    private Vector3 originPosition;
    private bool initialized = false;
    private Rigidbody rb;
    private Vector3 direction;
    private bool activeTargeting = false;

    public void Initialize()
    {
        initialized = true;
        originPosition = transform.position;
    }

    public void SetHandActiveTargeting(bool active)
    {
        activeTargeting = active;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        if(initialized)
        {
            if (activeTargeting)
            {
                direction = targetTransform.position - transform.position;

                //Smoothen hand movement
                float yDiff = Mathf.Abs(targetTransform.position.y - transform.position.y);
                float i = Mathf.InverseLerp(maxDampingDistance, stopDampingDistance, yDiff);
                rb.linearDamping = Mathf.Lerp(maxDampingValue, minDampingValue, i);
            }
            else
            {
                //Return to default position
                direction = originPosition - transform.position;

                //Smoothen hand movement
                float yDiff = Mathf.Abs(originPosition.y - transform.position.y);
                float i = Mathf.InverseLerp(maxDampingDistance, stopDampingDistance, yDiff);
                rb.linearDamping = Mathf.Lerp(maxDampingValue, minDampingValue, i);
            }
        }
    }

    private void FixedUpdate()
    {
        if (initialized)
        {
            rb.AddForce(direction * handSpeed);
        }
    }

    public void MoveHandToNewBlock(Transform newTransform)
    {
        transform.position = newTransform.position;
        transform.rotation = newTransform.rotation;
    }
}
