using System;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// An egg in the character creation scene. It lies on the ground with a soft drop shadow and every few
/// seconds gives a little wobble, as if something inside is moving.
/// While it hatches, EggHatchSequence adds its own rocking and squashing through <see cref="SetHatchPose"/>;
/// both are combined here, so the two never fight over the shell.
/// </summary>
public class VippetEgg : MonoBehaviour
{
    [Tooltip("The egg model, a child of this object. It wobbles while this object stays where the carousel puts it.")]
    public Transform shell;
    [Tooltip("Soft shadow lying on the ground under the egg.")]
    public Renderer dropShadow;

    [Header("Idle wobble")]
    [Tooltip("Seconds between wobbles, picked at random in this range.")]
    public Vector2 wobbleInterval = new Vector2(1.8f, 3.6f);
    [Tooltip("Strongest tilt of a wobble, in degrees.")]
    public float wobbleAngle = 6f;
    public float wobbleDuration = 0.8f;
    [Tooltip("Rocks per second.")]
    public float wobbleFrequency = 3.2f;
    [Tooltip("Height of the point the egg rocks around (0 = bottom, 0.5 = middle). About 0.3 keeps a round-bottomed egg on the ground.")]
    [Range(0f, 1f)] public float pivotHeight = 0.3f;

    /// <summary>Raised when an idle wobble starts.</summary>
    public event Action Wobbled;

    /// <summary>When set, a wobble that already started finishes, but no new one starts.</summary>
    public bool IdlePaused { get; set; }

    /// <summary>How far the drop shadow is faded out (0-1), e.g. while the egg lights up.</summary>
    public float ShadowFade { get; set; }

    /// <summary>Bounds of the resting shell, in this object's space.</summary>
    public Bounds RestBounds { get; private set; }

    public Vector3 CenterWorld => transform.TransformPoint(RestBounds.center);
    public Vector3 BaseWorld => transform.TransformPoint(new Vector3(RestBounds.center.x, RestBounds.min.y, RestBounds.center.z));
    public Vector3 Size => Vector3.Scale(RestBounds.size, transform.lossyScale);

    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

    private Vector3 restPosition;
    private Quaternion restRotation;
    private Vector3 restScale;
    private Vector3 pivot;
    private Vector3 shadowScale;
    private MaterialPropertyBlock shadowProperties;

    private float nextWobbleTime;
    private float wobbleTime = -1f;
    private float wobbleStrength = 1f;

    private Quaternion hatchTilt = Quaternion.identity;
    private Vector3 hatchScale = Vector3.one;
    private float hatchLift;

    private void Awake()
    {
        if (shell == null || shell == transform || shell.parent != transform)
        {
            Debug.LogWarning($"{name}: VippetEgg needs its shell to be a direct child, so the egg can wobble in place.", this);
            enabled = false;
            return;
        }

        shell.GetLocalPositionAndRotation(out restPosition, out restRotation);
        restScale = shell.localScale;
        RestBounds = MeasureShell();
        pivot = new Vector3(RestBounds.center.x, RestBounds.min.y + RestBounds.size.y * pivotHeight, RestBounds.center.z);

        if (dropShadow != null)
        {
            shadowScale = dropShadow.transform.localScale;
            shadowProperties = new MaterialPropertyBlock();
        }

        // Eggs side by side shouldn't all wobble in sync.
        ScheduleWobble(Random.Range(0.6f, wobbleInterval.y));
    }

    /// <summary>Starts a wobble after the given delay, unless the idle wobble is paused by then.</summary>
    public void ScheduleWobble(float delay)
    {
        nextWobbleTime = Time.time + delay;
    }

    /// <summary>Rocking, squashing and lifting added on top of the idle wobble (pivoting near the egg's bottom).</summary>
    public void SetHatchPose(Quaternion tilt, Vector3 scale, float lift)
    {
        hatchTilt = tilt;
        hatchScale = scale;
        hatchLift = lift;
    }

    private void LateUpdate()
    {
        float roll = 0f;

        if (wobbleTime >= 0f)
        {
            wobbleTime += Time.deltaTime;
            float t = wobbleTime / wobbleDuration;
            if (t >= 1f)
            {
                wobbleTime = -1f;
                ScheduleWobble(Random.Range(wobbleInterval.x, wobbleInterval.y));
            }
            else
            {
                // A nudge from inside that rocks back and forth and settles.
                float envelope = Mathf.Clamp01(t * 8f) * (1f - t) * (1f - t);
                roll = Mathf.Sin(wobbleTime * wobbleFrequency * 2f * Mathf.PI) * wobbleAngle * wobbleStrength * envelope;
            }
        }
        else if (!IdlePaused && Time.time >= nextWobbleTime)
        {
            StartWobble();
        }

        ApplyPose(roll);
    }

    private void StartWobble()
    {
        wobbleTime = 0f;
        // Random size and side, so it never looks mechanical.
        wobbleStrength = Random.Range(0.7f, 1.1f) * (Random.value < 0.5f ? -1f : 1f);
        Wobbled?.Invoke();
    }

    private void ApplyPose(float roll)
    {
        // A touch of forward/backward rock makes the wobble feel less like a metronome.
        Quaternion tilt = hatchTilt * Quaternion.Euler(roll * 0.25f, 0f, roll);
        Vector3 fromPivot = Vector3.Scale(restPosition - pivot, hatchScale);

        shell.SetLocalPositionAndRotation(pivot + tilt * fromPivot + Vector3.up * hatchLift, tilt * restRotation);
        shell.localScale = Vector3.Scale(restScale, hatchScale);

        UpdateShadow();
    }

    private void UpdateShadow()
    {
        if (dropShadow == null)
        {
            return;
        }

        // Smaller and lighter while the egg is in the air, and wider when it swells.
        float height = RestBounds.size.y > 0f ? hatchLift / RestBounds.size.y : 0f;
        float grounded = Mathf.Clamp01(1f - height * 4f);
        dropShadow.transform.localScale = shadowScale * (Mathf.Lerp(0.7f, 1f, grounded) * hatchScale.x);

        shadowProperties.SetFloat(OpacityId, grounded * (1f - ShadowFade));
        dropShadow.SetPropertyBlock(shadowProperties);
    }

    // Shell bounds in this object's space, measured at rest.
    private Bounds MeasureShell()
    {
        Renderer[] renderers = shell.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(shell.localPosition, Vector3.one);
        }

        Bounds bounds = ToLocal(renderers[0].bounds);
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(ToLocal(renderers[i].bounds));
        }
        return bounds;
    }

    private Bounds ToLocal(Bounds world)
    {
        Bounds local = new Bounds(transform.InverseTransformPoint(world.center), Vector3.zero);
        local.Encapsulate(transform.InverseTransformPoint(world.min));
        local.Encapsulate(transform.InverseTransformPoint(world.max));
        return local;
    }
}
