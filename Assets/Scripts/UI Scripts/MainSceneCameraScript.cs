using UnityEngine;

// Lives on the Main Camera in the main scene. MainUIController survives scene
// loads, so it reaches this through Instance instead of an Inspector reference.
public class MainSceneCameraScript : MonoBehaviour
{
    public static MainSceneCameraScript Instance { get; private set; }

    // Empty GameObjects in the scene marking where the camera should sit.
    // Place them in the Scene view (GameObject > Align With View is handy).
    [Tooltip("Optional. If empty, the camera's start pose is used.")]
    [SerializeField] private Transform defaultPoint;

    [SerializeField] private Transform levelPoint;

    [SerializeField] private Transform animalPoint;

    [Tooltip("Used by both the Shop and Inventory tabs.")]
    [SerializeField] private Transform shopPoint;

    [SerializeField] private Transform chatPoint;

    [Tooltip("Hidden while the camera is at the chat point.")]
    [SerializeField] private GameObject[] hideInChatView;

    [SerializeField] private float moveSpeed = 4f;

    private Vector3 startPosition;
    private Quaternion startRotation;

    private Vector3 targetPosition;
    private Quaternion targetRotation;

    void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;

        MoveToDefault();
    }

    void OnEnable()
    {
        Instance = this;
    }

    void OnDisable()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void MoveToLevelView()
    {
        MoveTo(levelPoint);
    }

    public void MoveToAnimalView()
    {
        MoveTo(animalPoint);
    }

    public void MoveToShopView()
    {
        MoveTo(shopPoint);
    }

    public void MoveToChatView()
    {
        MoveTo(chatPoint);
    }

    public void MoveToDefault()
    {
        MoveTo(defaultPoint);
    }

    private void MoveTo(Transform point)
    {
        bool inChatView = point != null && point == chatPoint;
        foreach (var obj in hideInChatView)
        {
            if (obj != null)
            {
                obj.SetActive(!inChatView);
            }
        }

        if (point != null)
        {
            targetPosition = point.position;
            targetRotation = point.rotation;
        }
        else
        {
            targetPosition = startPosition;
            targetRotation = startRotation;
        }
    }

    void Update()
    {
        // Frame-rate independent ease-out toward the target pose.
        float t = 1f - Mathf.Exp(-moveSpeed * Time.deltaTime);

        transform.SetPositionAndRotation(
            Vector3.Lerp(transform.position, targetPosition, t),
            Quaternion.Slerp(transform.rotation, targetRotation, t));
    }
}
