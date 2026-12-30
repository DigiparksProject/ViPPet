using UnityEngine;

/// <summary>
/// Per-level look of a full day. All gradients/curves are sampled with normalized time:
/// 0 = midnight, 0.25 = sunrise (06:00), 0.5 = noon, 0.75 = sunset (18:00), 1 = midnight.
/// </summary>
[CreateAssetMenu(fileName = "DayNightProfile", menuName = "ViPPet/Day Night Profile")]
public class DayNightProfile : ScriptableObject
{
    public const float SunriseTime = 0.25f;
    public const float SunsetTime = 0.75f;

    [Header("Sun / Moon (single directional light)")]
    [Tooltip("Light color over the day. Night part = moonlight.")]
    public Gradient lightColor = new Gradient();
    [Tooltip("Light intensity over the day. Keep near 0 at sunrise/sunset: light flips from sun to moon there.")]
    public AnimationCurve lightIntensity = AnimationCurve.Constant(0f, 1f, 1f);
    [Tooltip("Shadow strength over the day.")]
    public AnimationCurve shadowStrength = AnimationCurve.Constant(0f, 1f, 0.45f);
    [Tooltip("Sun elevation (degrees) at noon.")]
    [Range(1f, 90f)] public float maxSunElevation = 50f;
    [Tooltip("Moon elevation (degrees) at midnight.")]
    [Range(1f, 90f)] public float maxMoonElevation = 40f;
    [Tooltip("Facing (Y rotation) of the light at noon/midnight.")]
    public float yaw = 180f;
    [Tooltip("How far (degrees) the light swings left/right from yaw between horizon and noon.")]
    [Range(0f, 90f)] public float azimuthSwing = 40f;

    [Header("Environment")]
    [Tooltip("Trilight uses sky/equator/ground. Off = flat ambient (sky color only).")]
    public bool trilightAmbient = false;
    public Gradient ambientSky = new Gradient();
    public Gradient ambientEquator = new Gradient();
    public Gradient ambientGround = new Gradient();

    [Header("Fog")]
    public bool driveFog = true;
    public Gradient fogColor = new Gradient();
    [Tooltip("Multiplier on the scene's fog density.")]
    public AnimationCurve fogDensityMultiplier = AnimationCurve.Constant(0f, 1f, 1f);

    [Header("Tinted renderers (sky planes, backdrops, emissive/unlit stuff)")]
    [Tooltip("Multiplied onto base color + emission of DayNightCycle's tinted renderers.")]
    public Gradient rendererTint = new Gradient();

    [Header("Camera background (solid color clear)")]
    public bool driveCameraBackground = false;
    public Gradient cameraBackground = new Gradient();

    private void Reset()
    {
        BuildFromDayLighting(
            sun: Color.white, sunIntensity: 1f, shadow: 0.45f,
            ambSky: new Color(0.7f, 0.75f, 0.85f), ambEquator: new Color(0.45f, 0.45f, 0.45f), ambGround: new Color(0.2f, 0.18f, 0.15f),
            trilight: false, fog: new Color(0.75f, 0.8f, 0.9f), fogEnabled: true,
            background: new Color(0.5f, 0.7f, 0.9f), sunEuler: new Vector3(50f, 180f, 0f));
    }

    /// <summary>Fills every gradient/curve from a daytime setup: noon = given values, dawn/dusk/night derived.</summary>
    public void BuildFromDayLighting(Color sun, float sunIntensity, float shadow,
        Color ambSky, Color ambEquator, Color ambGround, bool trilight,
        Color fog, bool fogEnabled, Color background, Vector3 sunEuler)
    {
        Color warm = new Color(1f, 0.55f, 0.3f);
        Color nightTint = new Color(0.22f, 0.27f, 0.5f);
        Color moon = new Color(0.55f, 0.65f, 1f);

        lightColor = MakeGradient(p => p switch
        {
            Phase.Night => moon,
            Phase.Horizon => Color.Lerp(sun, warm, 0.8f),
            Phase.Golden => Color.Lerp(sun, warm, 0.35f),
            _ => sun,
        });
        lightIntensity = MakeCurve(0.25f * sunIntensity, 0.02f, 0.6f * sunIntensity, sunIntensity);
        shadowStrength = MakeCurve(shadow * 0.6f, 0f, shadow, shadow);

        ambientSky = MakeGradient(p => Shade(ambSky, p, warm, nightTint));
        ambientEquator = MakeGradient(p => Shade(ambEquator, p, warm, nightTint));
        ambientGround = MakeGradient(p => Shade(ambGround, p, warm, nightTint));
        trilightAmbient = trilight;

        driveFog = fogEnabled;
        fogColor = MakeGradient(p => Shade(fog, p, warm, nightTint));
        fogDensityMultiplier = MakeCurve(1.3f, 1.15f, 1.05f, 1f);

        rendererTint = MakeGradient(p => p switch
        {
            Phase.Night => new Color(0.25f, 0.3f, 0.55f),
            Phase.Horizon => new Color(0.85f, 0.6f, 0.55f),
            Phase.Golden => new Color(1f, 0.85f, 0.72f),
            _ => Color.white,
        });

        cameraBackground = MakeGradient(p => Shade(background, p, warm, nightTint));

        maxSunElevation = Mathf.Clamp(sunEuler.x, 1f, 90f);
        yaw = sunEuler.y;
    }


    private enum Phase { Night, Horizon, Golden, Day }

    // Gradient keys (max 8). Gradients clamp outside first/last key, so night spans midnight.
    private static readonly float[] KeyTimes = { 0.22f, 0.27f, 0.32f, 0.40f, 0.60f, 0.68f, 0.73f, 0.78f };
    private static readonly Phase[] KeyPhases =
        { Phase.Night, Phase.Horizon, Phase.Golden, Phase.Day, Phase.Day, Phase.Golden, Phase.Horizon, Phase.Night };

    private static Color Shade(Color day, Phase p, Color warm, Color nightTint) => p switch
    {
        Phase.Night => Color.Lerp(day, nightTint, 0.6f) * 0.35f,
        Phase.Horizon => Color.Lerp(day, warm, 0.5f) * 0.65f,
        Phase.Golden => Color.Lerp(day, warm, 0.2f) * 0.9f,
        _ => day,
    };

    private static Gradient MakeGradient(System.Func<Phase, Color> colorFor)
    {
        var colors = new GradientColorKey[KeyTimes.Length];
        for (int i = 0; i < KeyTimes.Length; i++)
        {
            Color c = colorFor(KeyPhases[i]);
            c.a = 1f;
            colors[i] = new GradientColorKey(c, KeyTimes[i]);
        }

        var g = new Gradient();
        g.SetKeys(colors, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    private static AnimationCurve MakeCurve(float night, float horizon, float golden, float day)
    {
        float Value(Phase p) => p switch { Phase.Night => night, Phase.Horizon => horizon, Phase.Golden => golden, _ => day };
        var curve = new AnimationCurve();
        curve.AddKey(0f, night);
        for (int i = 0; i < KeyTimes.Length; i++) curve.AddKey(KeyTimes[i], Value(KeyPhases[i]));
        curve.AddKey(1f, night);
        for (int i = 0; i < curve.length; i++) curve.SmoothTangents(i, 0f);
        return curve;
    }
}
