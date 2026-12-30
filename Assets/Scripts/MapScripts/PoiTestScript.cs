using UnityEngine;
using Mapbox.Unity.Location;
using Mapbox.Unity.Map;
using Mapbox.Utils;
using UnityEngine.UIElements;
using System.Collections.Generic;

public class PoiTestScript : MonoBehaviour
{
    [System.Serializable]
    public class QuestModel
    {
        public QuestType questType;
        public GameObject modelPrefab;
        [Tooltip("VFX prefab spawned under the model transform, played when the player is close.")]
        public ParticleSystem vfx;
    }

    public Quest quest;
    [HideInInspector] public string questSceneOverride; // Set by SpawnOnMapPoiCurrentLocation
    [HideInInspector] public QuestPoiRecord record; // Set by SpawnOnMapPoiCurrentLocation

    [SerializeField] AbstractMap map;
    [SerializeField] Transform model;
    [SerializeField] UIDocument poiUIDocument;
    [SerializeField] Transform uiTransform;

    [Tooltip("3D model per quest type, spawned under the model transform. Types not listed keep the placeholder cube.")]
    [SerializeField] List<QuestModel> questModels;
    [Tooltip("Replaces every material on the model once the quest has been played, e.g. a grey material.")]
    [SerializeField] Material doneMaterial;
    [Tooltip("Child shown above the model once the quest has been played, e.g. the checkmark with its sparkles. Replaces the close-range VFX. Keep it outside the model so it doesn't spin.")]
    [SerializeField] GameObject doneMarker;
    [Tooltip("VFX prefab spawned under the model once the quest has been played, in place of the quest type VFX. Played when the player is close.")]
    [SerializeField] ParticleSystem doneVfx;
    [Tooltip("Size multiplier for the quest type and done VFX.")]
    [SerializeField] float vfxScale = 2f;
    [Tooltip("In the top-down view the model is turned to face the camera and scaled by this, so it's easier to see.")]
    [SerializeField] float topViewModelScale = 2f;
    [Tooltip("Extra turn (degrees) around the model's own up axis in the top-down view. Set to 180 if the models show their back.")]
    [SerializeField] float topViewFacingYaw = 0f;

    private Label distanceLabel;

    private Label timeLabel;
    private bool showingTime = false;
    private const float WALKING_SPEED_MPS = 1.4f; // average walking speed m/s

    public Renderer cubeRenderer; 

    public ParticleSystem glowEffect;


    MapUIController ui;

    public float activationDistance = 20f;
    private float rotationSpeed = 45f;
    private float bounceHeight = 0.15f;
    private float bounceSpeed = 2f;

    Color highlightColor = Color.yellow;
    private Color originalColor;
    private float colorFadeSpeed = 2f;

    Vector3 startPos;
    Quaternion startRotation;
    Vector3 startScale;
    // The close-range spin, kept as an angle so LateUpdate can put it on top of either camera's facing.
    float spinAngle;
    bool isCloseEnough = false;
    float currentDistance = -1f;

    // Every quest on the map, for the map tutorial (closest distance, "you're close" step).
    public static readonly List<PoiTestScript> All = new List<PoiTestScript>();
    public float CurrentDistance => currentDistance;
    public bool IsCloseEnough => isCloseEnough;
    public bool IsDone => record != null && record.done;

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    void Start()
    {
        // First, so LateUpdate never scales the model by an unset (zero) scale.
        startPos = model.localPosition;
        startRotation = model.localRotation;
        startScale = model.localScale;

        ApplyQuestModel();
        ApplyDoneMaterial();
        ApplyQuestVfx();

        if (map == null)
            map = FindFirstObjectByType<AbstractMap>();

        if (ui == null)
            ui = FindFirstObjectByType<MapUIController>();

        if (cubeRenderer != null)
        {
            originalColor = cubeRenderer.material.color;
        }

        distanceLabel = poiUIDocument.rootVisualElement.Q<Label>("DistanceLabelPoi");
        timeLabel = poiUIDocument.rootVisualElement.Q<Label>("TimeLabelPoi");

        var container = poiUIDocument.rootVisualElement.Q<VisualElement>("distance-container-poi");
        container.RegisterCallback<ClickEvent>(ev => ToggleLabel());

        LocationProviderFactory.Instance.DefaultLocationProvider
            .OnLocationUpdated += OnLocationUpdated;

    }

    // Swaps the placeholder cube for the quest type's model, if one is assigned.
    void ApplyQuestModel()
    {
        var entry = FindQuestEntry();
        if (entry == null || entry.modelPrefab == null) return;

        var instance = Instantiate(entry.modelPrefab, model);
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;

        // Hide the cube but keep its collider for clicks. Custom models keep their own materials.
        if (cubeRenderer != null)
        {
            cubeRenderer.enabled = false;
            cubeRenderer = null;
        }
    }

    QuestModel FindQuestEntry()
    {
        if (quest == null || questModels == null) return null;

        foreach (var entry in questModels)
        {
            if (entry.questType == quest.questType)
                return entry;
        }
        return null;
    }

    // Spawns the quest type's VFX in place of the placeholder glow, or the done VFX once the quest is done.
    void ApplyQuestVfx()
    {
        bool done = record != null && record.done;
        var vfxPrefab = done ? doneVfx : FindQuestEntry()?.vfx;

        // Done quests never show the placeholder glow, only the done VFX (if any).
        if (done || vfxPrefab != null)
        {
            if (glowEffect != null)
                glowEffect.gameObject.SetActive(false);
            glowEffect = null;
        }

        if (vfxPrefab != null)
        {
            glowEffect = Instantiate(vfxPrefab, model);
            glowEffect.transform.localPosition = Vector3.zero;
            glowEffect.transform.localRotation = Quaternion.identity;

            // The VFX use Local scaling, so each system only follows its own transform's scale.
            foreach (var ps in glowEffect.GetComponentsInChildren<ParticleSystem>(true))
                ps.transform.localScale *= vfxScale;
        }

        // Hidden until the player is close, see Update.
        if (glowEffect != null)
            glowEffect.gameObject.SetActive(false);

        if (doneMarker != null)
            doneMarker.SetActive(done);
    }

    // Greys out the model of a quest that has already been played.
    void ApplyDoneMaterial()
    {
        if (record == null || !record.done || doneMaterial == null) return;

        foreach (var r in model.GetComponentsInChildren<Renderer>())
        {
            if (r is ParticleSystemRenderer) continue;

            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = doneMaterial;
            r.sharedMaterials = mats;
        }

        // Skip the color tint/highlight so the done material stays as is.
        cubeRenderer = null;
    }

    void OnDestroy()
    {
        if (LocationProviderFactory.Instance != null)
        {
            LocationProviderFactory.Instance.DefaultLocationProvider
                .OnLocationUpdated -= OnLocationUpdated;
        }
    }

    void Update()
    {
        
        if (isCloseEnough)
        {
            spinAngle = (spinAngle + rotationSpeed * Time.deltaTime) % 360f;

            float offset = Mathf.Sin(Time.time * bounceSpeed) * bounceHeight;
            model.localPosition = startPos + new Vector3(0, offset, 0);

            if (glowEffect != null && !glowEffect.gameObject.activeSelf)
            {
                glowEffect.gameObject.SetActive(true);
                glowEffect.Play();
            }

            if (cubeRenderer != null)
                cubeRenderer.material.color = Color.Lerp(
                    cubeRenderer.material.color, 
                    highlightColor, 
                    Time.deltaTime * colorFadeSpeed
                );
        }
        else
        {
            // Hide particles
            if (glowEffect != null && glowEffect.gameObject.activeSelf)
                glowEffect.gameObject.SetActive(false);

            // Reset color
            if (cubeRenderer != null)
                cubeRenderer.material.color = Color.Lerp(
                    cubeRenderer.material.color, 
                    originalColor, 
                    Time.deltaTime * colorFadeSpeed
                );
        }

        // Mouse
        if (Input.GetMouseButtonDown(0))
        {
            HandleInput(Input.mousePosition);
        }

        // Touch
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            HandleInput(Input.GetTouch(0).position);
        }
    }

    void LateUpdate()
    {
        Camera cam = ActiveCameraManager.ActiveCamera;

        // Rotate UI based on camera
        bool isGoView = cam.CompareTag("MainCamera");
        uiTransform.localRotation = Quaternion.Euler(isGoView ? 90f : 0f, 0f, 0f);
        // Billboard after rotation so it doesn't get overwritten
        uiTransform.forward = cam.transform.forward;

        // Larger UI in TopView for better visibility
        float targetScale = isGoView ? 1f : 2f;
        uiTransform.localScale = Vector3.one * targetScale;

        UpdateModelFacing(cam, isGoView);
    }

    // Go view: the model stands on the map as placed. Top view: looking straight down only shows its top, so turn
    // its front to the camera (screen up = model up) and scale it up. The close-range spin is applied around the
    // model's own up axis in both, so it still reads as a turntable.
    void UpdateModelFacing(Camera cam, bool isGoView)
    {
        Quaternion spin = Quaternion.Euler(0f, spinAngle, 0f);

        if (isGoView)
        {
            model.localRotation = startRotation * spin;
            model.localScale = startScale;
        }
        else
        {
            Quaternion faceCamera = Quaternion.LookRotation(-cam.transform.forward, cam.transform.up);
            model.rotation = faceCamera * Quaternion.Euler(0f, topViewFacingYaw, 0f) * spin;
            model.localScale = startScale * topViewModelScale;
        }
    }

    void OnLocationUpdated(Location location)
    {

        Vector2d playerLatLon = location.LatitudeLongitude;

        Vector3 playerWorld = map.GeoToWorldPosition(playerLatLon, true);

        // Skip obviously invalid positions
        if (playerWorld == Vector3.zero) return;

        float distance = Vector3.Distance(playerWorld, model.position);

        currentDistance = distance;
        isCloseEnough = distance < activationDistance;

        if (distanceLabel != null)
        {
            UpdateLabels(distance);
        }
    }

    void ToggleLabel()
    {
        showingTime = !showingTime;
        distanceLabel.style.display = showingTime ? DisplayStyle.None : DisplayStyle.Flex;
        timeLabel.style.display = showingTime ? DisplayStyle.Flex : DisplayStyle.None;
    }

    void UpdateLabels(float distance)
    {
        distanceLabel.text = $"{distance:F0}m";
        timeLabel.text = FormatWalkTime(distance);
    }

    static string FormatWalkTime(float distance)
    {
        if (distance < 0f)
            return "-- min";

        float seconds = distance / WALKING_SPEED_MPS;
        if (seconds < 60f)
            return "< 1 min";

        return $"{Mathf.CeilToInt(seconds / 60f)} min";
    }

    void HandleInput(Vector2 screenPosition)
    {
        // The tutorial card is UI Toolkit, which doesn't stop this raycast.
        if (MapTutorialController.IsScreenPointOverCard(screenPosition)) return;

        Ray ray = ActiveCameraManager.ActiveCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                OnClicked();
            }
        }
    }

    void OnClicked()
    {
        if (record != null && record.done)
        {
            ui.ShowQuestDone(quest);
            return;
        }

        if (isCloseEnough)
        {
            Debug.Log("POI clicked and close enough!");

            string questSceneName = string.IsNullOrEmpty(questSceneOverride)
                ? $"MiniGame{quest.miniGameSceneIndex + 1}"
                : questSceneOverride;

            QuestPoiStore.Pending = record;
            ui.Show(quest.questName, quest.questDescription, questSceneName);
        }
        else
        {
            ui.ShowQuestInfo(quest, FormatWalkTime(currentDistance));
        }
    }
}