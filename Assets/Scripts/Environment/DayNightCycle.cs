using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Drives a directional light (sun by day, moon by night) + RenderSettings from a DayNightProfile.
/// Drop one into any level; per-level look lives in the profile asset.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class DayNightCycle : MonoBehaviour
{
    public enum TimeSource
    {
        RealTime,   // device clock
        Simulated,  // runs from startHour at dayLengthMinutes per day
        Fixed,      // stays at fixedHour
    }

    public static DayNightCycle Instance { get; private set; }
    /// <summary>Fires when crossing sunrise/sunset. Arg: true = night started.</summary>
    public static event Action<bool> NightChanged;

    [SerializeField] private DayNightProfile profile;
    [SerializeField] private Light sun;

    [Header("Time")]
    [SerializeField] private TimeSource timeSource = TimeSource.RealTime;
    [SerializeField, Range(0f, 24f)] private float startHour = 8f;
    [SerializeField, Min(0.1f)] private float dayLengthMinutes = 10f;
    [SerializeField, Range(0f, 24f)] private float fixedHour = 12f;

    [Header("Targets")]
    [Tooltip("Renderers tinted by profile.rendererTint (base color + emission). E.g. sky/backdrop planes.")]
    [SerializeField] private List<Renderer> tintedRenderers = new List<Renderer>();
    [Tooltip("Material color properties multiplied by the tint (ones a material lacks are skipped). Sprites use SpriteRenderer.color.")]
    [SerializeField] private string[] tintProperties = { "_BaseColor", "_Color", "_EmissionColor", "_WaterColor" };
    [Tooltip("Camera whose background follows profile.cameraBackground. Empty = Camera.main.")]
    [SerializeField] private Camera backgroundCamera;

    [Header("Editor")]
    [Tooltip("Apply in edit mode (writes into scene lighting; scene's day values get overwritten).")]
    [SerializeField] private bool previewInEditMode = false;
    [SerializeField, Range(0f, 24f)] private float editorPreviewHour = 12f;

    private const float HorizonFadeDegrees = 6f;

    private float baseFogDensity;
    private float simulatedHour;
    private bool? wasNight;
    private MaterialPropertyBlock mpb;
    private readonly Dictionary<Renderer, TintCache> tintCache = new Dictionary<Renderer, TintCache>();

    private struct TintCache
    {
        public bool isSprite;
        public Color spriteColor;
        public int[] ids;
        public Color[] colors;
    }

    /// <summary>Current time, 0..1 (0 = midnight, 0.5 = noon).</summary>
    public float Time01 { get; private set; }
    public float Hour => Time01 * 24f;
    public bool IsNight => Time01 < DayNightProfile.SunriseTime || Time01 >= DayNightProfile.SunsetTime;
    public DayNightProfile Profile => profile;

    public TimeSource Source
    {
        get => timeSource;
        set { timeSource = value; if (value == TimeSource.Simulated) simulatedHour = Hour; }
    }

    /// <summary>Hour used by Fixed mode; also jumps Simulated mode to this hour.</summary>
    public void SetHour(float hour)
    {
        hour = Mathf.Repeat(hour, 24f);
        fixedHour = hour;
        simulatedHour = hour;
        Apply(hour / 24f);
    }

    private void OnEnable()
    {
        if (Application.isPlaying)
        {
            if (Instance != null && Instance != this)
                Debug.LogWarning($"Multiple DayNightCycles active ({Instance.name}, {name}). Last enabled wins Instance.");
            Instance = this;
        }

        baseFogDensity = RenderSettings.fogDensity;
        simulatedHour = startHour;
        if (sun == null) sun = RenderSettings.sun != null ? RenderSettings.sun : FindDirectionalLight();
        if (sun != null) RenderSettings.sun = sun;
        wasNight = null;
    }

    private void OnDisable()
    {
        if (Instance == this) Instance = null;
        ClearTints();
        if (Application.isPlaying) RenderSettings.fogDensity = baseFogDensity;
    }

    private void Update()
    {
        if (!Application.isPlaying)
        {
            if (previewInEditMode) Apply(editorPreviewHour / 24f);
            return;
        }

        float hour;
        switch (timeSource)
        {
            case TimeSource.RealTime:
                hour = (float)DateTime.Now.TimeOfDay.TotalHours;
                break;
            case TimeSource.Simulated:
                simulatedHour = Mathf.Repeat(simulatedHour + UnityEngine.Time.deltaTime * 24f / (dayLengthMinutes * 60f), 24f);
                hour = simulatedHour;
                break;
            default:
                hour = fixedHour;
                break;
        }
        Apply(hour / 24f);
    }

    private void Apply(float t)
    {
        Time01 = Mathf.Repeat(t, 1f);
        if (profile == null) return;
        float time = Time01;

        ApplyLight(time);

        RenderSettings.ambientMode = profile.trilightAmbient
            ? UnityEngine.Rendering.AmbientMode.Trilight
            : UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientSkyColor = profile.ambientSky.Evaluate(time);
        RenderSettings.ambientEquatorColor = profile.ambientEquator.Evaluate(time);
        RenderSettings.ambientGroundColor = profile.ambientGround.Evaluate(time);

        if (profile.driveFog)
        {
            RenderSettings.fogColor = profile.fogColor.Evaluate(time);
            if (Application.isPlaying)
                RenderSettings.fogDensity = baseFogDensity * profile.fogDensityMultiplier.Evaluate(time);
        }

        if (profile.driveCameraBackground)
        {
            Camera cam = backgroundCamera != null ? backgroundCamera : Camera.main;
            if (cam != null) cam.backgroundColor = profile.cameraBackground.Evaluate(time);
        }

        ApplyTints(profile.rendererTint.Evaluate(time));

        bool night = IsNight;
        if (Application.isPlaying && wasNight.HasValue && wasNight.Value != night) NightChanged?.Invoke(night);
        wasNight = night;
    }

    private void ApplyLight(float time)
    {
        if (sun == null) return;

        // Sun: rises at 0.25, peaks at 0.5, sets at 0.75. Moon mirrors it at night.
        float dayArc = Mathf.Sin((time - DayNightProfile.SunriseTime) * 2f * Mathf.PI); // +1 noon, -1 midnight
        bool night = dayArc < 0f;
        float elevation = Mathf.Abs(dayArc) * (night ? profile.maxMoonElevation : profile.maxSunElevation);

        // Azimuth: horizon -> +-swing, noon/midnight -> yaw.
        float progress = night
            ? Mathf.Repeat(time - DayNightProfile.SunsetTime, 1f) / (1f - (DayNightProfile.SunsetTime - DayNightProfile.SunriseTime))
            : (time - DayNightProfile.SunriseTime) / (DayNightProfile.SunsetTime - DayNightProfile.SunriseTime);
        float azimuth = profile.yaw + Mathf.Lerp(-profile.azimuthSwing, profile.azimuthSwing, progress);

        sun.transform.rotation = Quaternion.Euler(Mathf.Max(elevation, 0.5f), azimuth, 0f);

        // Fade to 0 near horizon so the sun->moon flip is invisible.
        float horizonFade = Mathf.SmoothStep(0f, 1f, elevation / HorizonFadeDegrees);
        sun.color = profile.lightColor.Evaluate(time);
        sun.intensity = profile.lightIntensity.Evaluate(time) * horizonFade;
        sun.shadowStrength = Mathf.Clamp01(profile.shadowStrength.Evaluate(time));
    }

    private void ApplyTints(Color tint)
    {
        if (tintedRenderers.Count == 0) return;
        mpb ??= new MaterialPropertyBlock();

        foreach (Renderer r in tintedRenderers)
        {
            if (r == null) continue;
            if (!tintCache.TryGetValue(r, out TintCache c))
            {
                c = BuildCache(r);
                tintCache[r] = c;
            }

            if (c.isSprite)
            {
                // Sprite color is serialized: tinting in edit mode would bake into the scene.
                if (!Application.isPlaying) continue;
                Color sc = c.spriteColor * tint;
                sc.a = c.spriteColor.a;
                ((SpriteRenderer)r).color = sc;
                continue;
            }

            if (c.ids == null || c.ids.Length == 0) continue;
            r.GetPropertyBlock(mpb);
            for (int i = 0; i < c.ids.Length; i++)
            {
                Color col = c.colors[i] * tint;
                col.a = c.colors[i].a;
                mpb.SetColor(c.ids[i], col);
            }
            r.SetPropertyBlock(mpb);
        }
    }

    private TintCache BuildCache(Renderer r)
    {
        var c = new TintCache();
        if (r is SpriteRenderer sr)
        {
            c.isSprite = true;
            c.spriteColor = sr.color;
            return c;
        }

        Material m = r.sharedMaterial;
        if (m == null) return c;
        var ids = new List<int>();
        var colors = new List<Color>();
        foreach (string prop in tintProperties)
        {
            if (string.IsNullOrEmpty(prop) || !m.HasColor(prop)) continue;
            ids.Add(Shader.PropertyToID(prop));
            colors.Add(m.GetColor(prop));
        }
        c.ids = ids.ToArray();
        c.colors = colors.ToArray();
        return c;
    }

    private void ClearTints()
    {
        foreach (var kv in tintCache)
        {
            if (kv.Key == null) continue;
            if (kv.Value.isSprite) ((SpriteRenderer)kv.Key).color = kv.Value.spriteColor;
            else kv.Key.SetPropertyBlock(null);
        }
        tintCache.Clear();
    }

    private static Light FindDirectionalLight()
    {
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) return l;
        return null;
    }

    private void OnValidate()
    {
        // Re-read materials/sprite colors next frame (targets may have changed).
        if (tintCache.Count > 0) ClearTints();
    }
}
