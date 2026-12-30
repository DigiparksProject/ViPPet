using Mapbox.Examples;
using Mapbox.Unity.Location;
using Mapbox.Unity.Map;
using Mapbox.Utils;
using UnityEngine;

/// <summary>
/// Replaces Mapbox's ImmediatePositionWithLocationProvider: instead of teleporting the player
/// to each new GPS fix, the player walks there (or runs on longer jumps).
/// Very large jumps (first fix, GPS reacquired) still snap.
/// </summary>
public class SmoothPositionWithLocationProvider : MonoBehaviour
{
    [Header("Speeds (meters / second)")]
    [SerializeField] private float walkSpeed = 2f;
    [SerializeField] private float runSpeed = 7f;

    [Header("Distances (meters)")]
    [Tooltip("Start running when the target is further away than this.")]
    [SerializeField] private float runDistance = 12f;
    [Tooltip("While running, go back to walking when closer than this.")]
    [SerializeField] private float walkBackDistance = 4f;
    [Tooltip("Snap directly to the target when further away than this.")]
    [SerializeField] private float teleportDistance = 150f;
    [Tooltip("Considered arrived when closer than this.")]
    [SerializeField] private float arriveDistance = 0.3f;
    [Tooltip("While standing still, ignore GPS changes smaller than this (GPS jitter).")]
    [SerializeField] private float startMoveDistance = 3f;

    [Header("Rotation")]
    [SerializeField] private float turnSpeed = 10f;

    [Header("Animation")]
    [Tooltip("Float parameter on the ViPPet animator. 0 = idle, otherwise it is the playback speed of the Move clip.")]
    [SerializeField] private string moveSpeedParameter = "MoveSpeed";
    [Tooltip("Move clip playback speed while walking (the clip is a full run, so walk plays it slower).")]
    [SerializeField] private float walkAnimationSpeed = 0.5f;
    [Tooltip("Move clip playback speed while running.")]
    [SerializeField] private float runAnimationSpeed = 1f;
    [SerializeField] private float animationDampTime = 0.15f;

    private AbstractMap _map;
    private ILocationProvider _locationProvider;
    private bool _isInitialized;
    private bool _hasLocation;
    private bool _snapNext = true;
    private bool _isRunning;
    private bool _isMoving;

    private Vector3 _target;
    private Vector2d _targetGeo;
    private Vector2d _currentGeo;

    private Animator _animator;
    private int _moveSpeedHash;
    private bool _animatorHasParameter;

    private void Awake()
    {
        // Make sure the old Mapbox scripts can't fight this one.
        var immediate = GetComponent<ImmediatePositionWithLocationProvider>();
        if (immediate != null) immediate.enabled = false;

        var rotate = GetComponent<RotateWithLocationProvider>();
        if (rotate != null) rotate.enabled = false;

        _moveSpeedHash = Animator.StringToHash(moveSpeedParameter);
    }

    private void Start()
    {
        var factory = LocationProviderFactory.Instance;
        if (factory == null)
        {
            Debug.LogWarning("[SmoothPosition] No LocationProviderFactory in scene.");
            enabled = false;
            return;
        }

        _map = factory.mapManager;
        _locationProvider = factory.DefaultLocationProvider;

        _map.OnInitialized += OnMapInitialized;
        _map.OnUpdated += OnMapUpdated;
        _locationProvider.OnLocationUpdated += OnLocationUpdated;
    }

    private void OnDestroy()
    {
        if (_map != null)
        {
            _map.OnInitialized -= OnMapInitialized;
            _map.OnUpdated -= OnMapUpdated;
        }
        if (_locationProvider != null)
        {
            _locationProvider.OnLocationUpdated -= OnLocationUpdated;
        }
    }

    private void OnMapInitialized()
    {
        _isInitialized = true;
        _targetGeo = _locationProvider.CurrentLocation.LatitudeLongitude;
        _hasLocation = true;
        _snapNext = true;
    }

    private void OnLocationUpdated(Location location)
    {
        _targetGeo = location.LatitudeLongitude;
        _hasLocation = true;
    }

    private void OnMapUpdated()
    {
        // Map re-centred or zoomed: world coordinates changed. Keep the player at the
        // same geo position instead of snapping to the target.
        if (!_isInitialized || _snapNext) return;

        transform.localPosition = _map.GeoToWorldPosition(_currentGeo);
    }

    private void LateUpdate()
    {
        if (!_isInitialized || !_hasLocation) return;

        // Recomputed every frame on purpose: the terrain height is only known once the
        // map tiles have loaded (before that Mapbox returns 0 = under the ground).
        // The lookup is a dictionary hit plus a height sample, so it's cheap.
        _target = _map.GeoToWorldPosition(_targetGeo);

        float scale = Mathf.Max(_map.WorldRelativeScale, 0.0001f);
        Vector3 current = transform.localPosition;
        Vector3 toTarget = _target - current;
        Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
        float meters = flat.magnitude / scale;

        float animSpeed = 0f;

        // Start moving only past the jitter threshold; once moving, keep going until arrived.
        if (!_isMoving && meters > startMoveDistance) _isMoving = true;
        if (_isMoving && meters <= arriveDistance) _isMoving = false;

        if (_snapNext || meters > teleportDistance)
        {
            transform.localPosition = _target;
            _snapNext = false;
            _isRunning = false;
            _isMoving = false;
        }
        else if (_isMoving)
        {
            if (_isRunning)
            {
                if (meters < walkBackDistance) _isRunning = false;
            }
            else if (meters > runDistance)
            {
                _isRunning = true;
            }

            float speed = _isRunning ? runSpeed : walkSpeed;
            Vector3 next = Vector3.MoveTowards(
                new Vector3(current.x, 0f, current.z),
                new Vector3(_target.x, 0f, _target.z),
                speed * scale * Time.deltaTime);
            next.y = GroundHeightAt(next);
            transform.localPosition = next;
            animSpeed = _isRunning ? runAnimationSpeed : walkAnimationSpeed;

            if (flat.sqrMagnitude > 0.000001f)
            {
                Quaternion look = Quaternion.LookRotation(flat.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
            }
        }
        else
        {
            // Idle: still follow the ground in case the tiles/height just finished loading.
            _isRunning = false;
            Vector3 pos = current;
            pos.y = GroundHeightAt(pos);
            transform.localPosition = pos;
        }

        _currentGeo = _map.WorldToGeoPosition(transform.localPosition);
        UpdateAnimator(animSpeed);
    }

    private float GroundHeightAt(Vector3 position)
    {
        return _map.GeoToWorldPosition(_map.WorldToGeoPosition(position)).y;
    }

    private void UpdateAnimator(float value)
    {
        if (_animator == null)
        {
            // The ViPPet model is spawned at runtime, so keep looking until it exists.
            _animator = GetComponentInChildren<Animator>();
            if (_animator == null) return;

            _animatorHasParameter = false;
            foreach (var p in _animator.parameters)
            {
                if (p.nameHash == _moveSpeedHash && p.type == AnimatorControllerParameterType.Float)
                {
                    _animatorHasParameter = true;
                    break;
                }
            }
        }

        if (!_animatorHasParameter || _animator.runtimeAnimatorController == null) return;

        _animator.SetFloat(_moveSpeedHash, value, animationDampTime, Time.deltaTime);
    }
}
