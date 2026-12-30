using UnityEngine;

public class FloatingAnimation : MonoBehaviour
{
    public float height = 0.3f;
    public float speed = 1.5f;
    public float rotationAmount = 3f;

    // Local space, so the object still floats correctly while its parent moves (e.g. the egg carousel).
    private Vector3 startLocalPosition;
    private bool hasBasePosition;

    void Start()
    {
        if (!hasBasePosition)
        {
            startLocalPosition = transform.localPosition;
            hasBasePosition = true;
        }
    }

    /// <summary>The local position the object floats around.</summary>
    public Vector3 BaseLocalPosition => hasBasePosition ? startLocalPosition : transform.localPosition;

    /// <summary>Moves the point the object floats around (e.g. when the egg carousel wraps an egg around).</summary>
    public void SetBaseLocalPosition(Vector3 basePosition)
    {
        startLocalPosition = basePosition;
        hasBasePosition = true;
    }

    void Update()
    {
        float wave = Mathf.Sin(Time.time * speed);

        transform.SetLocalPositionAndRotation(
            startLocalPosition + Vector3.up * wave * height,
            Quaternion.Euler(0f, 0f, wave * rotationAmount));
    }
}
