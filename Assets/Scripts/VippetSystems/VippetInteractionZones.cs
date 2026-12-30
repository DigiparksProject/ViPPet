using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds trigger colliders on the live Vippet model so item interactions can tell
/// whether the finger is over the mouth or the body:
///   MouthZone: a sphere that follows head_jnt.
///   BodyZone:  a capsule sized from the model's renderer bounds.
///
/// The model is spawned at runtime (VippetBaseApperance), so the zones are created
/// lazily once the bones exist, and rebuilt if the model is replaced.
///
/// Only add this to the ViPPet in the Main scene (as a scene override, not on the
/// prefab), so the other scenes that use the ViPPet prefab get no extra colliders.
///
/// Hit tests use Collider.Raycast, which only tests that one collider. The zones sit
/// on the "Ignore Raycast" layer so other systems' raycasts never hit them.
/// </summary>
public class VippetInteractionZones : MonoBehaviour
{
    [Header("Mouth")]
    [SerializeField] private string headBoneName = "head_jnt";
    [Tooltip("World-space radius of the mouth zone.")]
    [SerializeField] private float mouthRadius = 0.3f;
    [Tooltip("World-space offset from the head bone, applied when the zone is built (e.g. push it forward toward the muzzle).")]
    [SerializeField] private Vector3 mouthOffset = Vector3.zero;

    [Header("Body")]
    [Tooltip("Bone the body zone follows. Leave empty to use the spawned model's root.")]
    [SerializeField] private string bodyBoneName = "";
    [Tooltip("Shrinks the body capsule relative to the model's bounds so the edges aren't too generous.")]
    [SerializeField, Range(0.3f, 1.2f)] private float bodyInset = 0.85f;

    [Header("Body surface (cleaning)")]
    [Tooltip("How often (seconds) the skin collider is re-baked to follow the animation while scrubbing. 0 = bake once.")]
    [SerializeField] private float surfaceRefreshInterval = 0.1f;

    private const int ZoneLayer = 2; // built-in "Ignore Raycast"

    private Transform _head;
    private SphereCollider _mouth;
    private CapsuleCollider _body;

    public bool IsReady => EnsureBuilt();

    public Vector3 MouthPosition => EnsureBuilt() ? _mouth.bounds.center : transform.position;
    public float MouthRadius => EnsureBuilt() ? _mouth.bounds.extents.x : 0f;
    public Vector3 BodyCenter => EnsureBuilt() ? _body.bounds.center : transform.position;

    public bool IsPointerOverMouth(Vector2 screenPos) => EnsureBuilt() && HitsCollider(_mouth, screenPos);
    public bool IsPointerOverBody(Vector2 screenPos) => EnsureBuilt() && HitsCollider(_body, screenPos);

    // ---------- Body surface (cleaning) ----------
    // The capsule is too rough to put the soap on the skin, so while scrubbing we bake the
    // live skinned mesh into MeshColliders and raycast those. They only exist (enabled)
    // between BeginSurfaceTracking and EndSurfaceTracking, so dropped items never hit them.

    private class Surface
    {
        public SkinnedMeshRenderer renderer;
        public MeshCollider collider;
        public Mesh mesh;
    }

    private readonly List<Surface> _surfaces = new List<Surface>();
    private bool _tracking;
    private float _nextSurfaceRefresh;

    public void BeginSurfaceTracking()
    {
        if (!EnsureBuilt()) return;

        BuildSurfaces();
        foreach (var s in _surfaces) s.collider.enabled = true;
        _tracking = true;
        RefreshSurfaces();
    }

    public void EndSurfaceTracking()
    {
        _tracking = false;
        foreach (var s in _surfaces)
        {
            if (s.collider != null) s.collider.enabled = false;
        }
    }

    /// <summary>Where the finger's ray meets the Vippet's actual skin (only while tracking).</summary>
    public bool TryGetBodySurfacePoint(Vector2 screenPos, out RaycastHit hit)
    {
        hit = default;
        if (!_tracking) return false;

        Camera cam = Camera.main;
        if (cam == null) return false;

        if (surfaceRefreshInterval > 0f && Time.time >= _nextSurfaceRefresh) RefreshSurfaces();

        Ray ray = cam.ScreenPointToRay(screenPos);
        bool found = false;
        foreach (var s in _surfaces)
        {
            if (s.collider == null || !s.collider.enabled) continue;
            if (s.collider.Raycast(ray, out RaycastHit h, cam.farClipPlane) && (!found || h.distance < hit.distance))
            {
                hit = h;
                found = true;
            }
        }
        return found;
    }

    private void BuildSurfaces()
    {
        _surfaces.RemoveAll(s => s.renderer == null || s.collider == null);

        Transform modelRoot = FindModelRoot(_head);
        foreach (var smr in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!smr.enabled || _surfaces.Exists(s => s.renderer == smr)) continue;

            // Child of the renderer at unit world scale; BakeMesh(useScale) puts the scale in the vertices.
            var go = new GameObject("BodySurface") { layer = ZoneLayer };
            go.transform.SetParent(smr.transform, false);
            Vector3 ls = smr.transform.lossyScale;
            go.transform.localScale = new Vector3(SafeInverse(ls.x), SafeInverse(ls.y), SafeInverse(ls.z));

            var mesh = new Mesh { name = "BodySurface" };
            var col = go.AddComponent<MeshCollider>();
            col.enabled = false;
            _surfaces.Add(new Surface { renderer = smr, collider = col, mesh = mesh });
        }
    }

    private void RefreshSurfaces()
    {
        _nextSurfaceRefresh = Time.time + surfaceRefreshInterval;
        foreach (var s in _surfaces)
        {
            if (s.renderer == null || s.collider == null) continue;
            s.renderer.BakeMesh(s.mesh, true);
            s.collider.sharedMesh = null;    // force the collider to re-cook the new pose
            s.collider.sharedMesh = s.mesh;
        }
    }

    private void DestroySurfaces()
    {
        foreach (var s in _surfaces)
        {
            if (s.collider != null) Destroy(s.collider.gameObject);
            if (s.mesh != null) Destroy(s.mesh);
        }
        _surfaces.Clear();
        _tracking = false;
    }

    private static bool HitsCollider(Collider c, Vector2 screenPos)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        Ray ray = cam.ScreenPointToRay(screenPos);
        return c.Raycast(ray, out _, cam.farClipPlane);
    }

    private void LateUpdate()
    {
        // Build as soon as the model appears so the gizmos show without needing an interaction.
        EnsureBuilt();
    }

    private bool EnsureBuilt()
    {
        // Built and the model is still the same one.
        if (_head != null && _mouth != null && _body != null) return true;

        // Model missing or replaced: clear any old zones and try again.
        DestroyZones();

        _head = TransformUtils.FindDeepChild(transform, headBoneName);
        if (_head == null) return false;

        Transform modelRoot = FindModelRoot(_head);
        Transform bodyBone = TransformUtils.FindDeepChild(modelRoot, bodyBoneName);
        if (bodyBone == null) bodyBone = modelRoot;

        if (!TryGetModelBounds(modelRoot, out Bounds bounds))
        {
            _head = null;
            return false;
        }

        _mouth = CreateZone<SphereCollider>("MouthZone", _head, _head.position + mouthOffset);
        _mouth.radius = mouthRadius;

        _body = CreateZone<CapsuleCollider>("BodyZone", bodyBone, bounds.center);
        Vector3 size = bounds.size * bodyInset;
        int axis = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
        float a = axis == 0 ? size.y : size.x;
        float b = axis == 2 ? size.y : size.z;
        _body.direction = axis;
        _body.radius = Mathf.Min(a, b) * 0.5f;
        _body.height = Mathf.Max(size[axis], _body.radius * 2f);

        return true;
    }

    /// <summary>The direct child of this object that contains the head bone (the spawned variant).</summary>
    private Transform FindModelRoot(Transform bone)
    {
        Transform t = bone;
        while (t.parent != null && t.parent != transform) t = t.parent;
        return t.parent == transform ? t : transform;
    }

    private static bool TryGetModelBounds(Transform root, out Bounds bounds)
    {
        bounds = default;
        bool found = false;
        var renderers = new List<Renderer>();
        renderers.AddRange(root.GetComponentsInChildren<SkinnedMeshRenderer>());
        renderers.AddRange(root.GetComponentsInChildren<MeshRenderer>());

        foreach (var r in renderers)
        {
            if (!r.enabled) continue;
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return found;
    }

    /// <summary>
    /// Creates a trigger collider on a child of the given bone, at a world position,
    /// world-axis aligned and with unit world scale so sizes can be given in world units.
    /// </summary>
    private static T CreateZone<T>(string name, Transform parent, Vector3 worldPos) where T : Collider
    {
        var go = new GameObject(name) { layer = ZoneLayer };
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.identity;

        Vector3 s = parent.lossyScale;
        go.transform.localScale = new Vector3(SafeInverse(s.x), SafeInverse(s.y), SafeInverse(s.z));

        var col = go.AddComponent<T>();
        col.isTrigger = true;
        return col;
    }

    private static float SafeInverse(float v) => Mathf.Abs(v) > 1e-5f ? 1f / v : 1f;

    private void DestroyZones()
    {
        if (_mouth != null) Destroy(_mouth.gameObject);
        if (_body != null) Destroy(_body.gameObject);
        DestroySurfaces();
        _mouth = null;
        _body = null;
        _head = null;
    }

    private void OnDestroy() => DestroyZones();

    [Header("Debug")]
    [Tooltip("Draw the zones in the Scene view (and the Game view when its Gizmos toggle is on). Zones only exist in Play mode.")]
    [SerializeField] private bool showGizmos = true;

    private void OnDrawGizmos()
    {
        if (!showGizmos) return;

        if (_mouth != null)
        {
            Vector3 c = _mouth.bounds.center;
            float r = _mouth.bounds.extents.x;
            Gizmos.color = new Color(0f, 1f, 0f, 0.35f);
            Gizmos.DrawSphere(c, r);
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(c, r);
        }
        if (_body != null)
        {
            // Draw the actual capsule shape in its own space: two end spheres plus a box between them.
            Transform t = _body.transform;
            Gizmos.matrix = Matrix4x4.TRS(t.TransformPoint(_body.center), t.rotation, Vector3.one);
            Vector3 axis = _body.direction == 0 ? Vector3.right : (_body.direction == 1 ? Vector3.up : Vector3.forward);
            float r = _body.radius;
            float half = Mathf.Max(0f, _body.height * 0.5f - r);
            Vector3 boxSize = Vector3.one * r * 2f + axis * half * 2f;

            Gizmos.color = new Color(0f, 1f, 1f, 0.25f);
            Gizmos.DrawSphere(axis * half, r);
            Gizmos.DrawSphere(-axis * half, r);
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(axis * half, r);
            Gizmos.DrawWireSphere(-axis * half, r);
            Gizmos.DrawWireCube(Vector3.zero, boxSize);
            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
