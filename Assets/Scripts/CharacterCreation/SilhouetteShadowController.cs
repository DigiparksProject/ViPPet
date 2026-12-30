using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Shows the silhouette of the selected vippet as a soft shadow on this quad (placed behind the egg).
/// Each variant's model is spawned off-screen with a flat mask material and rendered by a silhouette
/// camera into a render texture. Switching variants shrinks the shadow into the egg, swaps the model,
/// and grows the new shadow back out with a little overshoot.
/// </summary>
[RequireComponent(typeof(MeshRenderer))]
public class SilhouetteShadowController : MonoBehaviour
{
    [Header("Silhouette rendering")]
    public Shader silhouetteMaskShader;
    public RuntimeAnimatorController previewAnimatorController;
    [Tooltip("Idle animation speed of the vippet in shadow form (1 = normal).")]
    public float shadowAnimationSpeed = 0.5f;

    [Tooltip("World position where the off-screen silhouette models are staged.")]
    public Vector3 stageOrigin = new Vector3(100f, 0f, 0f);
    public float stageSpacing = 10f;

    [Tooltip("Should match this quad's width:height ratio to avoid stretching.")]
    public Vector2Int textureSize = new Vector2Int(512, 1024);

    [Tooltip("Extra space around the largest vippet in the silhouette frame (1 = tight fit).")]
    public float framePadding = 1.15f;

    [Header("Shrink & grow transition")]
    [Tooltip("Point (in this quad's UVs, 0-1) the shadow shrinks into. Should be the egg's centre.")]
    public Vector2 shrinkPivot = new Vector2(0.5f, 0.33f);
    public float shrinkDuration = 0.22f;
    public float growDuration = 0.4f;
    [Tooltip("How far the shadow overshoots when growing back out (0 = none).")]
    public float growOvershoot = 1.6f;
    [Tooltip("Lower values squash the shape wider while it is small; 1 = uniform scaling.")]
    [Range(0.2f, 1f)] public float squashExponent = 0.6f;

    private static readonly int SilhouetteId = Shader.PropertyToID("_Silhouette");
    private static readonly int ShrinkScaleId = Shader.PropertyToID("_ShrinkScale");
    private static readonly int PivotId = Shader.PropertyToID("_Pivot");
    private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");

    private readonly List<Transform> stagedVippets = new List<Transform>();
    private GameObject stageRoot;
    private Material maskMaterial;
    private Material shadowMaterial;

    private Camera silhouetteCam;
    private RenderTexture silhouetteRT;

    private Vector3 frameCenterOffset;
    private float frameOrthoSize = 1f;

    private int shownIndex = -1;
    private int targetIndex = -1;
    private float displayScale = 1f;
    private Coroutine transition;

    public void Initialize(VippetVariant[] variants, int startIndex)
    {
        maskMaterial = new Material(silhouetteMaskShader) { name = "SilhouetteMask (Runtime)" };
        shadowMaterial = GetComponent<MeshRenderer>().material;

        StageVippets(variants);
        CalculateFraming();

        silhouetteRT = CreateRenderTexture("SilhouetteRT");
        silhouetteCam = CreateSilhouetteCamera("SilhouetteCamera", silhouetteRT);

        shadowMaterial.SetTexture(SilhouetteId, silhouetteRT);
        shadowMaterial.SetVector(PivotId, shrinkPivot);
        ApplyScale(1f);

        shownIndex = targetIndex = startIndex;
        PointCameraAt(startIndex);
    }

    /// <summary>Shrink the current shadow into the egg and grow out the given variant's shadow.</summary>
    public void ShowVariant(int index)
    {
        if (silhouetteCam == null)
        {
            return;
        }

        targetIndex = index;

        // A running transition picks up the new target by itself.
        if (transition == null && targetIndex != shownIndex)
        {
            transition = StartCoroutine(TransitionRoutine());
        }
    }

    private IEnumerator TransitionRoutine()
    {
        while (targetIndex != shownIndex)
        {
            // Shrink from wherever the shadow currently is, accelerating into the egg.
            float startScale = displayScale;
            float duration = shrinkDuration * Mathf.Clamp01(startScale);
            for (float t = 0f; t < 1f && duration > 0f; t += Time.deltaTime / duration)
            {
                ApplyScale(startScale * (1f - t * t));
                yield return null;
            }
            ApplyScale(0f);

            // Swap model while the shadow is hidden, and give the camera a frame to render it.
            shownIndex = targetIndex;
            PointCameraAt(shownIndex);
            yield return null;

            // Grow back out with an overshoot. Abort and shrink again if the selection changes.
            for (float t = 0f; t < 1f; t += Time.deltaTime / growDuration)
            {
                if (targetIndex != shownIndex)
                {
                    break;
                }

                ApplyScale(EaseOutBack(t, growOvershoot));
                yield return null;
            }

            if (targetIndex == shownIndex)
            {
                ApplyScale(1f);
            }
        }

        transition = null;
    }

    /// <summary>Fades the shadow away (e.g. when the egg hatches) and stops rendering the silhouette.</summary>
    public void FadeOut(float duration)
    {
        if (shadowMaterial == null)
        {
            return;
        }

        if (transition != null)
        {
            StopCoroutine(transition);
            transition = null;
        }

        StartCoroutine(FadeOutRoutine(duration));
    }

    private IEnumerator FadeOutRoutine(float duration)
    {
        Color color = shadowMaterial.GetColor(ShadowColorId);
        float startAlpha = color.a;

        for (float t = 0f; t < 1f && duration > 0f; t += Time.deltaTime / duration)
        {
            color.a = startAlpha * (1f - t);
            shadowMaterial.SetColor(ShadowColorId, color);
            yield return null;
        }

        // Nothing left to show: stop drawing the quad, and stop the silhouette camera and staged models.
        GetComponent<MeshRenderer>().enabled = false;
        if (stageRoot != null)
        {
            stageRoot.SetActive(false);
        }
    }

    private void ApplyScale(float scale)
    {
        displayScale = scale;

        // Squash & stretch: wider than tall while small, taller than wide while overshooting.
        float clamped = Mathf.Max(0f, scale);
        Vector4 scaleXY = new Vector4(Mathf.Pow(clamped, squashExponent), clamped, 0f, 0f);
        shadowMaterial.SetVector(ShrinkScaleId, scaleXY);
    }

    private static float EaseOutBack(float t, float overshoot)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + t * t * ((overshoot + 1f) * t + overshoot);
    }

    private void StageVippets(VippetVariant[] variants)
    {
        // Spawn under an inactive root so no Awake/Start runs before the clones are stripped down.
        stageRoot = new GameObject("SilhouetteStage");
        stageRoot.SetActive(false);

        for (int i = 0; i < variants.Length; i++)
        {
            if (variants[i].variantPrefab == null)
            {
                Debug.LogWarning($"VippetVariant '{variants[i].name}' has no variant prefab; its shadow will be empty.");
                stagedVippets.Add(null);
                continue;
            }

            GameObject clone = Instantiate(variants[i].variantPrefab, stageRoot.transform);
            clone.name = $"Silhouette_{variants[i].id}";
            clone.transform.SetPositionAndRotation(stageOrigin + Vector3.right * (stageSpacing * i), Quaternion.identity);
            PrepareSilhouetteClone(clone);
            stagedVippets.Add(clone.transform);
        }

        stageRoot.SetActive(true);
    }

    private void PrepareSilhouetteClone(GameObject clone)
    {
        // The clone is visual only: stop gameplay/cosmetic scripts from running on it.
        foreach (MonoBehaviour behaviour in clone.GetComponentsInChildren<MonoBehaviour>(true))
        {
            behaviour.enabled = false;
        }

        foreach (Renderer r in clone.GetComponentsInChildren<Renderer>(true))
        {
            // Empty cosmetic attach slots should not be part of the silhouette.
            if (r.name.StartsWith("cos_"))
            {
                r.gameObject.SetActive(false);
                continue;
            }

            Material[] masks = new Material[r.sharedMaterials.Length];
            for (int m = 0; m < masks.Length; m++)
            {
                masks[m] = maskMaterial;
            }

            r.sharedMaterials = masks;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        Animator animator = clone.GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            if (previewAnimatorController != null)
            {
                animator.runtimeAnimatorController = previewAnimatorController;
            }

            // Only affects this shadow clone, not the real vippet.
            animator.speed = shadowAnimationSpeed;
        }
    }

    // One shared frame for all variants, so their relative sizes are kept in the shadow.
    private void CalculateFraming()
    {
        bool hasBounds = false;
        Bounds combined = default;

        foreach (Transform vippet in stagedVippets)
        {
            if (vippet == null)
            {
                continue;
            }

            foreach (Renderer r in vippet.GetComponentsInChildren<Renderer>())
            {
                Bounds local = r.bounds;
                local.center -= vippet.position;

                if (!hasBounds)
                {
                    combined = local;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(local);
                }
            }
        }

        if (!hasBounds)
        {
            return;
        }

        float aspect = (float)textureSize.x / textureSize.y;
        float neededHeight = Mathf.Max(combined.size.y, combined.size.x / aspect);
        frameOrthoSize = neededHeight * framePadding * 0.5f;
        frameCenterOffset = new Vector3(combined.center.x, combined.center.y, 0f);
    }

    private void PointCameraAt(int index)
    {
        Transform vippet = (index >= 0 && index < stagedVippets.Count) ? stagedVippets[index] : null;

        // With no model, look at empty space so the shadow is simply empty.
        Vector3 target = vippet != null ? vippet.position : stageOrigin + Vector3.down * 50f;

        // Look at the vippet's front (+Z side), matching the main preview camera's direction.
        silhouetteCam.transform.SetPositionAndRotation(
            target + frameCenterOffset + Vector3.forward * 5f,
            Quaternion.Euler(0f, 180f, 0f));
        silhouetteCam.orthographicSize = frameOrthoSize;
    }

    private RenderTexture CreateRenderTexture(string rtName)
    {
        // Mipmaps let the shader blur the shape cheaply into a blob while it is shrunk.
        RenderTexture rt = new RenderTexture(textureSize.x, textureSize.y, 16, RenderTextureFormat.ARGB32)
        {
            name = rtName,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = true,
            autoGenerateMips = true
        };
        rt.Create();
        return rt;
    }

    private Camera CreateSilhouetteCamera(string camName, RenderTexture target)
    {
        GameObject go = new GameObject(camName);
        go.transform.SetParent(stageRoot.transform, false);

        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 10f;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        cam.targetTexture = target;
        cam.depth = -10f;
        return cam;
    }

    private void OnDestroy()
    {
        if (silhouetteRT != null)
        {
            silhouetteRT.Release();
            Destroy(silhouetteRT);
        }

        if (maskMaterial != null) Destroy(maskMaterial);
        if (shadowMaterial != null) Destroy(shadowMaterial);
        if (stageRoot != null) Destroy(stageRoot);
    }
}
