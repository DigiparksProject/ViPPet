using UnityEngine;

public class CameraGoScript : MonoBehaviour
{
    [Header("Target")]
    public Transform playerTarget;

    [Header("Camera Follow Smoothness")]
    public float followSmoothness = 8f;

    [Header("Camera Start Pos")]
    public float distance = 30f;

    [Header("Framing")]
    [Tooltip("Where the player sits on screen, as viewport height (0 = bottom, 0.5 = center). The camera pitches up to put the player there, so the map ahead fills the rest of the screen.")]
    [Range(0.05f, 0.5f)]
    public float playerScreenHeight = 0.3f;

    private Camera cam;

    // Tilt
    private float minTilt = 20f;   // Min vertical angle
    private float maxTilt = 80f;   // Max vertical angle
    private float tiltSpeed = 0.1f;

    // Zoom
    private float zoomSpeedMouse = 20f;
    private float zoomSpeedPinch = 0.02f;
    private float minZoom = 10f;
    private float maxZoom = 50f;

    // Rotation
    public float rotationSpeed = 0.1f;

    [Header("Touch Sensitivity")]
    [Tooltip("Degrees of horizontal rotation for a swipe across the full screen height")]
    public float touchYawPerScreen = 180f;
    [Tooltip("Degrees of vertical tilt for a swipe across the full screen height")]
    public float touchPitchPerScreen = 90f;

    private float currentZoom;
    private float yaw;    // horizontal rotation
    private float pitch;  // vertical rotation
    private Vector3 smoothPlayerPos;

    void Start()
    {
        cam = GetComponent<Camera>();
        currentZoom = distance;
        yaw = 0f;
        pitch = 60f; // start tilt

        if (playerTarget != null)
            smoothPlayerPos = playerTarget.position;
    }

    void LateUpdate()
    {
        if (playerTarget == null) return;

        HandleZoom();
        HandleRotation();

        UpdatePlayerPosition();
        FollowPlayer();

        HandleResetClick();
    }

    void HandleZoom()
    {
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        currentZoom -= scroll * zoomSpeedMouse;

        if (Input.touchCount == 2)
        {
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            Vector2 prev0 = t0.position - t0.deltaPosition;
            Vector2 prev1 = t1.position - t1.deltaPosition;

            float prevDist = (prev0 - prev1).magnitude;
            float currDist = (t0.position - t1.position).magnitude;

            float delta = currDist - prevDist;
            currentZoom -= delta * zoomSpeedPinch;
        }

        currentZoom = Mathf.Clamp(currentZoom, minZoom, maxZoom);
    }

    void HandleRotation()
    {
        // Mouse rotation (editor/desktop only).
        // Skipped while touching, since Unity simulates mouse input from touches
        // which would otherwise apply the rotation twice on mobile.
        if (Input.touchCount == 0 && Input.GetMouseButton(0))
        {
            yaw += Input.GetAxis("Mouse X") * rotationSpeed * 80f;
            pitch -= Input.GetAxis("Mouse Y") * tiltSpeed * 80f; // vertical rotation
        }

        // Mobile rotation.
        // Delta is normalized by screen height so it feels the same on any resolution:
        // swiping the full screen height rotates by touchYawPerScreen / touchPitchPerScreen degrees.
        if (Input.touchCount == 1)
        {
            Touch t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Moved)
            {
                Vector2 delta = t.deltaPosition / Screen.height;
                yaw += delta.x * touchYawPerScreen;
                pitch -= delta.y * touchPitchPerScreen;
            }
        }

        // Clamp pitch to avoid flipping
        pitch = Mathf.Clamp(pitch, minTilt, maxTilt);
    }

    void FollowPlayer()
    {
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = rotation * new Vector3(0, 0, -currentZoom);

        transform.position = smoothPlayerPos + offset;
        transform.LookAt(smoothPlayerPos);

        // Tilt the view up around the camera's own right axis so the player lands at playerScreenHeight instead of
        // the center. Rotating (not moving) keeps the orbit distance and zoom feel unchanged.
        if (cam != null && !cam.orthographic)
        {
            float halfFovTan = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float lift = Mathf.Atan((0.5f - playerScreenHeight) * 2f * halfFovTan) * Mathf.Rad2Deg;
            transform.Rotate(-lift, 0f, 0f, Space.Self);
        }
    }

    void UpdatePlayerPosition()
    {
        smoothPlayerPos = Vector3.Lerp(smoothPlayerPos, playerTarget.position, Time.deltaTime * followSmoothness);
    }

    void HandleResetClick()
    {
        if (Input.GetMouseButtonDown(0))
            TryReset(Input.mousePosition);

        if (Input.touchCount == 1 && Input.GetTouch(0).phase == TouchPhase.Began)
            TryReset(Input.GetTouch(0).position);
    }

    void TryReset(Vector2 screenPos)
    {
        Ray ray = Camera.main.ScreenPointToRay(screenPos);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            if (hit.transform == playerTarget)
            {
                yaw = 0f;
                pitch = 60f; // reset to default tilt
            }
        }
    }
}