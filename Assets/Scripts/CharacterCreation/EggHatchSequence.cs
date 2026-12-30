using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

/// <summary>
/// Hatching of the character creation scene. Each tap on the egg makes it wobble and crack a bit more.
/// After the last tap the cracks start to glow, the egg bursts into rays of light, the screen flashes
/// white and the vippet is revealed where the egg was.
/// </summary>
public class EggHatchSequence : MonoBehaviour
{
    [Serializable]
    public struct WobbleBurst
    {
        [Tooltip("Seconds the egg wobbles.")]
        public float duration;
        [Tooltip("Strongest tilt, in degrees.")]
        public float angle;
        [Tooltip("How cracked the egg is once this wobble is done (0-1).")]
        [Range(0f, 1f)] public float cracks;
        [Tooltip("Seconds before the next tap can make the egg wobble again.")]
        public float pauseAfter;
    }

    [Header("References")]
    public Camera sceneCamera;
    public SilhouetteShadowController silhouetteShadow;
    [Tooltip("Where the hatched vippet stands. Leave empty to use the spot the egg rests on.")]
    public Transform vippetSpawnPoint;
    [Tooltip("Animator controller for the hatched vippet. Leave empty to keep the prefab's own.")]
    public RuntimeAnimatorController revealAnimatorController;
    [Tooltip("Shadows that keep the hatched vippet standing on the ground. They use the egg's drop shadow material.")]
    public GroundContactShadow.Settings vippetShadow = new GroundContactShadow.Settings();

    [Header("Materials")]
    [Tooltip("ViPPet/EggCracks material. Drawn on top of the egg.")]
    public Material crackMaterial;
    [Tooltip("ViPPet/HatchAura material. Glow and shake marks around the egg.")]
    public Material auraMaterial;
    [Tooltip("ViPPet/HatchRays material. Light rays and the flash.")]
    public Material raysMaterial;

    [Header("Taps & cracks")]
    [Tooltip("One wobble per tap. After the last one the egg bursts open.")]
    public WobbleBurst[] wobbleBursts =
    {
        new WobbleBurst { duration = 0.45f, angle = 7f, cracks = 0.3f, pauseAfter = 0.15f },
        new WobbleBurst { duration = 0.5f, angle = 11f, cracks = 0.55f, pauseAfter = 0.15f },
        new WobbleBurst { duration = 0.6f, angle = 15f, cracks = 0.8f, pauseAfter = 0.35f },
    };
    [Tooltip("Wobbles per second.")]
    public float wobbleFrequency = 5f;
    [Tooltip("How high the egg hops at the start of each wobble, relative to its height.")]
    public float wobbleHop = 0.05f;
    [Tooltip("Seconds without a tap before the egg nudges to ask for the next one.")]
    public float nudgeDelay = 1.2f;

    [Header("Glowing cracks")]
    public float glowDuration = 1.1f;
    [Tooltip("Tilt in degrees of the fast tremble while the cracks glow.")]
    public float glowTremble = 2.5f;
    [Tooltip("Size of the glow around the egg, relative to the egg's height.")]
    public float auraSize = 2.8f;

    [Header("Burst & flash")]
    public float burstDuration = 0.55f;
    [Tooltip("How much bigger the egg swells right before it bursts.")]
    public float burstSwell = 0.15f;
    [Tooltip("How far the rays reach while the egg bursts, in egg heights.")]
    public float burstRayLength = 2.2f;
    public float flashDuration = 0.4f;
    [Tooltip("Seconds the screen stays fully white. The egg is swapped for the vippet meanwhile.")]
    public float whiteHoldDuration = 0.35f;
    [Tooltip("Seconds the white takes to fade away from the revealed vippet.")]
    public float revealDuration = 0.9f;

    [Header("Camera shake")]
    [Tooltip("Kick at the start of a wobble, for a 10 degree wobble.")]
    public float wobbleShake = 0.02f;
    public float glowShake = 0.006f;
    public float burstShake = 0.025f;
    public float shakeFrequency = 25f;

    [Header("Sound (optional)")]
    public AudioSource audioSource;
    [Tooltip("One is picked at random for each wobble.")]
    public AudioClip[] crackClips;
    public AudioClip glowClip;
    public AudioClip burstClip;
    public AudioClip revealClip;

    /// <summary>Raised once the egg has had all its taps and starts to burst open.</summary>
    public event Action FinalTap;
    /// <summary>Raised when the egg nudges while it waits for the next tap.</summary>
    public event Action Nudged;
    /// <summary>Raised while the flash has the screen fully white, e.g. to move the camera unseen.</summary>
    public event Action WhitedOut;

    public bool IsPlaying { get; private set; }

    private static readonly int CrackAmountId = Shader.PropertyToID("_CrackAmount");
    private static readonly int GlowAmountId = Shader.PropertyToID("_GlowAmount");
    private static readonly int ShellLightId = Shader.PropertyToID("_ShellLight");
    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int BoundsCenterId = Shader.PropertyToID("_BoundsCenter");
    private static readonly int BoundsInvScaleId = Shader.PropertyToID("_BoundsInvScale");
    private static readonly int CrackOriginId = Shader.PropertyToID("_CrackOrigin");
    private static readonly int SeedId = Shader.PropertyToID("_Seed");
    private static readonly int HoleAmountId = Shader.PropertyToID("_HoleAmount");
    private static readonly int EggRadiusId = Shader.PropertyToID("_EggRadius");
    private static readonly int MarkAmountId = Shader.PropertyToID("_MarkAmount");
    private static readonly int RayAmountId = Shader.PropertyToID("_RayAmount");
    private static readonly int RayLengthId = Shader.PropertyToID("_RayLength");
    private static readonly int CoreAmountId = Shader.PropertyToID("_CoreAmount");
    private static readonly int CoreSizeId = Shader.PropertyToID("_CoreSize");
    private static readonly int FillAmountId = Shader.PropertyToID("_FillAmount");

    // Where the egg's own material may keep its colour texture (used to keep the horns uncracked).
    private static readonly int[] ShellTextureIds =
    {
        Shader.PropertyToID("_Texture2D"),
        Shader.PropertyToID("_BaseMap"),
        Shader.PropertyToID("_MainTex"),
    };

    private VippetEgg egg;
    private Vector3 eggSize;
    private int pendingTaps;
    private bool acceptingTaps;

    private readonly List<Material> crackMaterials = new List<Material>();
    private Transform aura;
    private Transform rays;
    private Material auraMaterialInstance;
    private Material raysMaterialInstance;
    // Egg height in the rays quad's 0-1 radius.
    private float eggInRaysQuad;

    private Vector3 cameraRestPosition;
    private bool shaking;
    private float shakeKick;
    private float shakeHold;

    private GroundContactShadow vippetGroundShadow;

    /// <summary>
    /// Starts hatching the egg; this counts as its first tap. Returns false if the egg can't be hatched.
    /// <paramref name="flashOverlay"/> is a full-screen white UI element whose opacity is animated.
    /// <paramref name="onRevealed"/> gets the spawned vippet once the white flash has faded.
    /// </summary>
    public bool Begin(GameObject eggObject, VippetVariant variant, VisualElement flashOverlay, Action<GameObject> onRevealed)
    {
        if (IsPlaying || eggObject == null || !eggObject.TryGetComponent(out egg) || !egg.enabled)
        {
            Debug.LogWarning("EggHatchSequence: the egg needs a working VippetEgg component to hatch.");
            return false;
        }

        pendingTaps = 1;
        acceptingTaps = true;
        StartCoroutine(HatchRoutine(eggObject, variant, flashOverlay, onRevealed));
        return true;
    }

    /// <summary>Another tap on the egg. One tap is remembered while the egg is still wobbling.</summary>
    public void Tap()
    {
        if (acceptingTaps)
        {
            pendingTaps = 1;
        }
    }

    private IEnumerator HatchRoutine(GameObject eggObject, VippetVariant variant, VisualElement flashOverlay, Action<GameObject> onRevealed)
    {
        IsPlaying = true;
        if (sceneCamera != null)
        {
            cameraRestPosition = sceneCamera.transform.localPosition;
            shaking = true;
        }

        // The egg's own idle wobble finishes, then the taps take over.
        egg.IdlePaused = true;
        eggSize = egg.Size;
        AddCrackOverlay();
        CreateLightQuads();

        // 1. Each tap wobbles the egg and cracks it a little more.
        float cracks = 0f;
        for (int i = 0; i < wobbleBursts.Length; i++)
        {
            yield return WaitForTap();
            if (i == wobbleBursts.Length - 1)
            {
                StopTakingTaps();
            }

            yield return Wobble(wobbleBursts[i], cracks);
            cracks = wobbleBursts[i].cracks;
            yield return new WaitForSeconds(wobbleBursts[i].pauseAfter);
        }
        StopTakingTaps();

        // 2. Light starts shining through the cracks.
        PlaySound(glowClip);
        yield return Glow(cracks);

        // 3. The egg swells and bursts into rays of light, which wash away the shadow behind it.
        PlaySound(burstClip);
        if (silhouetteShadow != null)
        {
            silhouetteShadow.FadeOut(burstDuration);
        }
        yield return Burst();

        // 4. The light fills the screen.
        yield return Flash(flashOverlay);

        // 5. While everything is white, the egg makes way for the vippet (and the camera may move).
        StopShake();
        GameObject vippet = SpawnVippet(variant);
        RemoveEgg(eggObject);
        WhitedOut?.Invoke();
        yield return new WaitForSeconds(whiteHoldDuration);

        // 6. The light fades and the vippet is there.
        PlaySound(revealClip);
        yield return Reveal(flashOverlay, vippet);

        // The sleeping vippet waking up will slot in here.

        IsPlaying = false;
        onRevealed?.Invoke(vippet);
    }

    private void LateUpdate()
    {
        if (!IsPlaying)
        {
            return;
        }

        ApplyCameraShake();
        UpdateLightQuads();
    }

    private void OnDestroy()
    {
        DestroyRuntimeMaterials();
    }

    // ---------- Phases ----------

    private IEnumerator WaitForTap()
    {
        if (pendingTaps == 0)
        {
            // While waiting, the egg nudges now and then to ask for another tap.
            egg.Wobbled += OnEggNudged;
            egg.ScheduleWobble(nudgeDelay);
            egg.IdlePaused = false;

            while (pendingTaps == 0)
            {
                yield return null;
            }

            egg.IdlePaused = true;
            egg.Wobbled -= OnEggNudged;
        }

        pendingTaps = 0;
    }

    private void OnEggNudged()
    {
        Nudged?.Invoke();
    }

    private void StopTakingTaps()
    {
        if (!acceptingTaps)
        {
            return;
        }

        acceptingTaps = false;
        pendingTaps = 0;
        FinalTap?.Invoke();
    }

    private IEnumerator Wobble(WobbleBurst burst, float cracksFrom)
    {
        PlaySound(RandomClip(crackClips));
        shakeKick += wobbleShake * burst.angle / 10f;

        float duration = Mathf.Max(burst.duration, 0.01f);
        for (float time = 0f; time < duration; time += Time.deltaTime)
        {
            float t = time / duration;
            // A strong jolt from inside that dies down.
            float strength = Mathf.Clamp01(t * 10f) * (1f - t);
            float phase = time * wobbleFrequency * 2f * Mathf.PI;
            float roll = Mathf.Sin(phase) * burst.angle * strength;
            float pitch = Mathf.Sin(phase * 0.5f + 1.3f) * burst.angle * 0.35f * strength;
            float hop = Mathf.Sin(Mathf.Clamp01(t * 4f) * Mathf.PI) * wobbleHop * eggSize.y;

            egg.SetHatchPose(Quaternion.Euler(pitch, 0f, roll), Vector3.one, hop);
            // The cracks shoot out with the jolt.
            SetCracks(Mathf.Lerp(cracksFrom, burst.cracks, EaseOutCubic(t * 2.5f)), 0f, 0f);
            SetAura(0f, 1f, strength);
            yield return null;
        }

        egg.SetHatchPose(Quaternion.identity, Vector3.one, 0f);
        SetCracks(burst.cracks, 0f, 0f);
        SetAura(0f, 1f, 0f);
    }

    private IEnumerator Glow(float cracksFrom)
    {
        shakeHold = glowShake;

        for (float time = 0f; time < glowDuration; time += Time.deltaTime)
        {
            float t = time / glowDuration;
            float eased = Mathf.SmoothStep(0f, 1f, t);

            egg.SetHatchPose(Tremble(glowTremble * Mathf.Lerp(0.3f, 1f, t)), Vector3.one, 0f);
            SetCracks(Mathf.Lerp(cracksFrom, 1f, eased), eased, 0f);
            SetAura(eased, 1f, 0f);
            // Its own light washes out the shadow under it.
            egg.ShadowFade = eased * 0.6f;
            yield return null;
        }
    }

    private IEnumerator Burst()
    {
        shakeHold = burstShake;

        for (float time = 0f; time < burstDuration; time += Time.deltaTime)
        {
            float t = time / burstDuration;

            // Squash down first, then stretch up and swell as the light breaks out.
            float squash = t < 0.3f ? Mathf.Sin(t / 0.3f * Mathf.PI * 0.5f) : 1f - EaseOutCubic((t - 0.3f) / 0.7f);
            float release = t < 0.3f ? 0f : (t - 0.3f) / 0.7f;
            float swell = EaseOutBack(release);
            float wide = 1f + 0.08f * squash + burstSwell * 0.7f * swell;
            float tall = 1f - 0.08f * squash + burstSwell * 1.2f * swell;
            egg.SetHatchPose(Tremble(glowTremble * 1.3f), new Vector3(wide, tall, wide), 0f);

            SetCracks(1f, 1f, Mathf.SmoothStep(0f, 1f, t));
            SetAura(Mathf.Lerp(1f, 1.6f, t), 1f - t, 0f);
            egg.ShadowFade = Mathf.Lerp(0.6f, 1f, t);

            float rayGrowth = EaseOutCubic(release);
            SetRays(rayGrowth, rayGrowth * burstRayLength * eggInRaysQuad, rayGrowth, 0.35f * eggInRaysQuad, 0f);
            yield return null;
        }
    }

    private IEnumerator Flash(VisualElement flashOverlay)
    {
        float startLength = burstRayLength * eggInRaysQuad;
        float startCore = 0.35f * eggInRaysQuad;

        for (float time = 0f; time < flashDuration; time += Time.deltaTime)
        {
            float t = time / flashDuration;

            // Rays shoot past the screen edges and the core grows into a sun, then everything goes white.
            SetRays(1f + t, Mathf.Lerp(startLength, 1.1f, EaseOutCubic(t)), 1f + t, Mathf.Lerp(startCore, 0.6f, t * t), t * 0.8f);
            SetFlash(flashOverlay, Mathf.Pow(t, 2.5f));
            yield return null;
        }

        SetFlash(flashOverlay, 1f);
    }

    private IEnumerator Reveal(VisualElement flashOverlay, GameObject vippet)
    {
        Transform vippetTransform = vippet != null ? vippet.transform : null;
        Vector3 fullScale = vippetTransform != null ? vippetTransform.localScale : Vector3.one;

        for (float time = 0f; time < revealDuration; time += Time.deltaTime)
        {
            float t = time / revealDuration;
            SetFlash(flashOverlay, (1f - t) * (1f - t));
            SetVippetShadowOpacity(t);

            // A small pop as the vippet appears.
            if (vippetTransform != null)
            {
                vippetTransform.localScale = fullScale * Mathf.LerpUnclamped(0.85f, 1f, EaseOutBack(t));
            }
            yield return null;
        }

        SetFlash(flashOverlay, 0f);
        SetVippetShadowOpacity(1f);
        if (vippetTransform != null)
        {
            vippetTransform.localScale = fullScale;
        }
    }

    // ---------- Egg ----------

    // Fast, jittery tilt.
    private static Quaternion Tremble(float angle)
    {
        float t = Time.time * 30f;
        return Quaternion.Euler(
            (Mathf.PerlinNoise(t, 0.13f) - 0.5f) * angle,
            0f,
            (Mathf.PerlinNoise(0.57f, t) - 0.5f) * 2f * angle);
    }

    // Adds the crack material as an extra material on each of the shell's renderers. With more materials
    // than sub-meshes, Unity draws the last sub-mesh again with the extra one, so it lands right on the shell.
    private void AddCrackOverlay()
    {
        if (crackMaterial == null)
        {
            Debug.LogWarning("EggHatchSequence: no crack material assigned, the egg will not crack.");
            return;
        }

        // Cracks start on the side facing the camera, a little above the middle.
        Vector3 center = egg.CenterWorld;
        Vector3 towardsCamera = sceneCamera != null ? (sceneCamera.transform.position - center).normalized : Vector3.forward;
        Vector3 crackOrigin = center + towardsCamera * (eggSize.x * 0.5f) + Vector3.up * (eggSize.y * 0.18f);
        float seed = Random.Range(0f, 100f);

        foreach (Renderer shell in egg.shell.GetComponentsInChildren<Renderer>())
        {
            if (!(shell is MeshRenderer || shell is SkinnedMeshRenderer))
            {
                continue;
            }

            // The shader works in the mesh's own space, scaled so the shell spans roughly -1..1.
            Bounds local = shell.localBounds;
            float invScale = 1f / Mathf.Max(local.extents.x, local.extents.y, local.extents.z, 0.0001f);
            Vector3 origin = (shell.transform.InverseTransformPoint(crackOrigin) - local.center) * invScale;

            Material cracks = new Material(crackMaterial) { name = crackMaterial.name + " (Runtime)" };
            cracks.SetVector(BoundsCenterId, local.center);
            cracks.SetFloat(BoundsInvScaleId, invScale);
            cracks.SetVector(CrackOriginId, origin);
            cracks.SetFloat(SeedId, seed);

            Texture shellTexture = FindShellTexture(shell.sharedMaterial);
            if (shellTexture != null)
            {
                cracks.SetTexture(BaseMapId, shellTexture);
            }

            Material[] materials = shell.sharedMaterials;
            Array.Resize(ref materials, materials.Length + 1);
            materials[materials.Length - 1] = cracks;
            shell.sharedMaterials = materials;

            crackMaterials.Add(cracks);
        }

        SetCracks(0f, 0f, 0f);
    }

    private void SetCracks(float amount, float glow, float shellLight)
    {
        foreach (Material cracks in crackMaterials)
        {
            cracks.SetFloat(CrackAmountId, amount);
            cracks.SetFloat(GlowAmountId, glow);
            cracks.SetFloat(ShellLightId, shellLight);
        }
    }

    private void RemoveEgg(GameObject eggObject)
    {
        Destroy(eggObject);
        if (aura != null)
        {
            Destroy(aura.gameObject);
        }
        if (rays != null)
        {
            Destroy(rays.gameObject);
        }

        aura = null;
        rays = null;
        egg = null;
        DestroyRuntimeMaterials();
    }

    // ---------- Light ----------

    private void CreateLightQuads()
    {
        if (auraMaterial != null)
        {
            aura = CreateQuad("HatchAura", auraMaterial, out auraMaterialInstance);
            float size = eggSize.y * auraSize;
            aura.localScale = new Vector3(size, size, 1f);
            // The egg's half size in the quad's -1..1 space, so the glow hugs the egg's outline.
            auraMaterialInstance.SetVector(EggRadiusId, new Vector4(eggSize.x / size, eggSize.y / size, 0f, 0f));
            SetAura(0f, 1f, 0f);
        }

        if (raysMaterial != null)
        {
            rays = CreateQuad("HatchRays", raysMaterial, out raysMaterialInstance);
            float size = ScreenCoveringSize(egg.CenterWorld);
            rays.localScale = new Vector3(size, size, 1f);
            eggInRaysQuad = eggSize.y / (size * 0.5f);
            raysMaterialInstance.SetFloat(SeedId, Random.Range(0f, 100f));
            SetRays(0f, 0f, 0f, 0.01f, 0f);
        }

        UpdateLightQuads();
    }

    private Transform CreateQuad(string quadName, Material source, out Material instance)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = quadName;
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(transform, false);

        instance = new Material(source) { name = source.name + " (Runtime)" };
        MeshRenderer quadRenderer = quad.GetComponent<MeshRenderer>();
        quadRenderer.sharedMaterial = instance;
        quadRenderer.shadowCastingMode = ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;
        quadRenderer.lightProbeUsage = LightProbeUsage.Off;
        quadRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return quad.transform;
    }

    // Keeps the light quads on the egg and turned towards the camera.
    private void UpdateLightQuads()
    {
        if ((aura == null && rays == null) || egg == null)
        {
            return;
        }

        Vector3 center = egg.CenterWorld;
        Quaternion facing = sceneCamera != null ? sceneCamera.transform.rotation : Quaternion.identity;

        if (aura != null)
        {
            aura.SetPositionAndRotation(center, facing);
        }
        if (rays != null)
        {
            rays.SetPositionAndRotation(center, facing);
        }
    }

    // Size of a camera-facing quad centred on the given point that covers the whole screen.
    private float ScreenCoveringSize(Vector3 point)
    {
        if (sceneCamera == null)
        {
            return eggSize.y * 12f;
        }

        Transform cam = sceneCamera.transform;
        Vector3 toPoint = point - cam.position;
        float depth = Mathf.Max(Vector3.Dot(toPoint, cam.forward), sceneCamera.nearClipPlane);
        float halfHeight = depth * Mathf.Tan(sceneCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float halfWidth = halfHeight * sceneCamera.aspect;
        float offCenter = Vector3.ProjectOnPlane(toPoint, cam.forward).magnitude;

        // The rays fade out just before the quad's edges, so leave some margin.
        return 2f * (Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight) + offCenter) * 1.15f;
    }

    private void SetAura(float glow, float keepEggVisible, float shakeMarks)
    {
        if (auraMaterialInstance == null)
        {
            return;
        }

        auraMaterialInstance.SetFloat(GlowAmountId, glow);
        auraMaterialInstance.SetFloat(HoleAmountId, keepEggVisible);
        auraMaterialInstance.SetFloat(MarkAmountId, shakeMarks);
    }

    private void SetRays(float rayAmount, float rayLength, float coreAmount, float coreSize, float fill)
    {
        if (raysMaterialInstance == null)
        {
            return;
        }

        raysMaterialInstance.SetFloat(RayAmountId, rayAmount);
        raysMaterialInstance.SetFloat(RayLengthId, rayLength);
        raysMaterialInstance.SetFloat(CoreAmountId, coreAmount);
        raysMaterialInstance.SetFloat(CoreSizeId, coreSize);
        raysMaterialInstance.SetFloat(FillAmountId, fill);
    }

    private static void SetFlash(VisualElement flashOverlay, float opacity)
    {
        if (flashOverlay != null)
        {
            flashOverlay.style.opacity = opacity;
        }
    }

    // ---------- Vippet ----------

    private GameObject SpawnVippet(VippetVariant variant)
    {
        if (variant == null || variant.variantPrefab == null)
        {
            Debug.LogWarning("EggHatchSequence: the selected variant has no prefab, so no vippet is revealed.");
            return null;
        }

        Vector3 position;
        Quaternion rotation;
        if (vippetSpawnPoint != null)
        {
            vippetSpawnPoint.GetPositionAndRotation(out position, out rotation);
        }
        else
        {
            // Stand where the egg rested, facing +Z like the silhouette preview (towards the camera).
            position = egg.BaseWorld;
            rotation = Quaternion.identity;
        }

        // Built inactive so the copy is stripped down before any of its scripts start.
        GameObject root = new GameObject("HatchedVippet");
        root.SetActive(false);
        root.transform.SetPositionAndRotation(position, rotation);

        GameObject vippet = Instantiate(variant.variantPrefab, root.transform, false);
        vippet.name = variant.variantPrefab.name;
        KeepVisualsOnly(vippet);

        root.SetActive(true);
        AddGroundShadow(root, vippet);
        return root;
    }

    // The hatched vippet is only for show until it gets its name (same treatment as the silhouette copies).
    private void KeepVisualsOnly(GameObject vippet)
    {
        foreach (MonoBehaviour behaviour in vippet.GetComponentsInChildren<MonoBehaviour>(true))
        {
            behaviour.enabled = false;
        }

        foreach (Renderer r in vippet.GetComponentsInChildren<Renderer>(true))
        {
            // Empty cosmetic attach slots are normally hidden by the cosmetics script, which is off here.
            if (r.name.StartsWith("cos_"))
            {
                r.gameObject.SetActive(false);
                continue;
            }

            // The ground seen behind the vippet is far away, so a real shadow would land nowhere near its feet.
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        Animator animator = vippet.GetComponentInChildren<Animator>(true);
        if (animator != null && revealAnimatorController != null)
        {
            animator.runtimeAnimatorController = revealAnimatorController;
        }
    }

    // Soft shadows under the body and each foot, so the vippet stands on the ground where the egg lay.
    private void AddGroundShadow(GameObject root, GameObject vippet)
    {
        Material shadowMaterial = egg.dropShadow != null ? egg.dropShadow.sharedMaterial : null;
        if (shadowMaterial == null)
        {
            Debug.LogWarning("EggHatchSequence: the egg has no drop shadow, so the vippet gets no shadow either.");
            return;
        }

        vippetGroundShadow = root.AddComponent<GroundContactShadow>();
        vippetGroundShadow.Init(vippet.transform, shadowMaterial, vippetShadow);
        SetVippetShadowOpacity(0f);
    }

    private void SetVippetShadowOpacity(float opacity)
    {
        if (vippetGroundShadow != null)
        {
            vippetGroundShadow.Opacity = opacity;
        }
    }

    // ---------- Camera & sound ----------

    private void ApplyCameraShake()
    {
        // Once stopped, leave the camera alone so it can be moved elsewhere.
        if (sceneCamera == null || !shaking)
        {
            return;
        }

        shakeKick *= Mathf.Exp(-6f * Time.deltaTime);
        float strength = shakeHold + shakeKick;
        float t = Time.time * shakeFrequency;
        Vector3 offset = new Vector3(Mathf.PerlinNoise(t, 0.37f) - 0.5f, Mathf.PerlinNoise(0.71f, t) - 0.5f, 0f) * (2f * strength);

        Transform cam = sceneCamera.transform;
        cam.localPosition = cameraRestPosition + cam.localRotation * offset;
    }

    private void StopShake()
    {
        shakeKick = 0f;
        shakeHold = 0f;
        if (sceneCamera != null && shaking)
        {
            sceneCamera.transform.localPosition = cameraRestPosition;
        }
        shaking = false;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
    }

    private static AudioClip RandomClip(AudioClip[] clips)
    {
        return clips != null && clips.Length > 0 ? clips[Random.Range(0, clips.Length)] : null;
    }

    // ---------- Helpers ----------

    private static Texture FindShellTexture(Material material)
    {
        if (material == null)
        {
            return null;
        }

        foreach (int id in ShellTextureIds)
        {
            if (material.HasTexture(id) && material.GetTexture(id) != null)
            {
                return material.GetTexture(id);
            }
        }
        return null;
    }

    private void DestroyRuntimeMaterials()
    {
        foreach (Material cracks in crackMaterials)
        {
            if (cracks != null)
            {
                Destroy(cracks);
            }
        }
        crackMaterials.Clear();

        if (auraMaterialInstance != null)
        {
            Destroy(auraMaterialInstance);
        }
        if (raysMaterialInstance != null)
        {
            Destroy(raysMaterialInstance);
        }
    }

    private static float EaseOutCubic(float t)
    {
        t = 1f - Mathf.Clamp01(t);
        return 1f - t * t * t;
    }

    private static float EaseOutBack(float t, float overshoot = 1.7f)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + t * t * ((overshoot + 1f) * t + overshoot);
    }
}
