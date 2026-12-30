using UnityEngine;

public class CameraTopViewScript : MonoBehaviour
{
    [Header("Target")]
    public Transform playerTarget;

    [Header("Follow")]
    public float followSmoothness = 5f;

    [Header("Height")]
    public float height = 150f;

    [Header("Zoom")]
    public float zoomSpeedMouse = 20f;
    public float zoomSpeedPinch = 0.02f;
    public float minHeight = 20f;
    public float maxHeight = 150f;

    [Header("Offset")]
    public Vector3 positionOffset = Vector3.zero;

    [Header("Pan Bounds")]
    [Tooltip("How far the camera can be panned away from the player (world units).")]
    public Vector2 maxPanDistance = new Vector2(100f, 75f);

    private Vector3 smoothPosition;
    private Vector2 panOffset = Vector2.zero;
    private Vector3 lastMousePosition;

    void Start()
    {
        if (playerTarget != null)
            smoothPosition = playerTarget.position;

        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }

    void OnEnable()
    {
        panOffset = Vector2.zero;
        if (playerTarget != null)
            smoothPosition = playerTarget.position;
    }

    void LateUpdate()
    {
        if (playerTarget == null) return;

        HandleZoom();
        HandlePan();
        FollowPlayer();
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        height -= scroll * zoomSpeedMouse;

        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            Vector2 prev0 = t0.position - t0.deltaPosition;
            Vector2 prev1 = t1.position - t1.deltaPosition;

            float prevDistance = (prev0 - prev1).magnitude;
            float currentDistance = (t0.position - t1.position).magnitude;

            float delta = currentDistance - prevDistance;
            height -= delta * zoomSpeedPinch;
        }

        height = Mathf.Clamp(height, minHeight, maxHeight);
    }

    void HandlePan()
    {
        if (Input.GetMouseButtonDown(0))
            lastMousePosition = Input.mousePosition;

        if (Input.GetMouseButton(0))
        {
            Vector3 delta = Input.mousePosition - lastMousePosition;
            panOffset.x -= delta.x * (height / Screen.width);
            panOffset.y -= delta.y * (height / Screen.height);
            lastMousePosition = Input.mousePosition;
        }

        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Moved)
            {
                panOffset.x -= t.deltaPosition.x * (height / Screen.width);
                panOffset.y -= t.deltaPosition.y * (height / Screen.height);
            }
        }

        // Bounds follow the player, since map tiles are loaded around the player.
        panOffset.x = Mathf.Clamp(panOffset.x, -maxPanDistance.x, maxPanDistance.x);
        panOffset.y = Mathf.Clamp(panOffset.y, -maxPanDistance.y, maxPanDistance.y);
    }

    void FollowPlayer()
    {
        smoothPosition = Vector3.Lerp(
            smoothPosition,
            playerTarget.position,
            Time.deltaTime * followSmoothness
        );

        Vector3 targetPosition = smoothPosition + positionOffset;
        targetPosition.x += panOffset.x;
        targetPosition.z += panOffset.y;
        targetPosition.y = height;

        transform.position = targetPosition;
        transform.rotation = Quaternion.Euler(90f, 0f, 0f);
    }
}