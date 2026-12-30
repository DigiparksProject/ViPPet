using System.Collections.Generic;
using UnityEngine;

// Makes the Vippet look dirty when its hygiene is low.
// Below dirtyBelow (60) it gets greyer with faint smudges, below veryDirtyBelow (30) it gets real dirt patches.
// It adds the VippetDirtOverlay material as an extra layer on the body renderers of the spawned model
// (only while there is dirt to show), so the toon shader is never touched.
//
// Stand-alone feature: to remove it, take this component off the ViPPet prefabs and delete the VippetDirt folder.
[DisallowMultipleComponent]
public class VippetDirtLayer : MonoBehaviour
{
    [SerializeField] private VippetNeedSystem needs;     // falls back to LoadAndSaveManager's needs
    [SerializeField] private Material dirtMaterial;      // mat_VippetDirt: the look is tuned there

    [Header("When it gets dirty")]
    [Tooltip("Hygiene (0-100) below which the Vippet starts looking dirty.")]
    [SerializeField, Range(0, 100)] private float dirtyBelow = 60f;
    [Tooltip("Hygiene (0-100) below which it looks really dirty.")]
    [SerializeField, Range(0, 100)] private float veryDirtyBelow = 30f;
    [Tooltip("How dirty it already looks just below dirtyBelow (0-0.5). Higher = shows earlier. The maximum dirt at 0 hygiene is the same.")]
    [SerializeField, Range(0f, 0.5f)] private float startDirtiness = 0.2f;
    [Tooltip("How fast the look follows hygiene, e.g. turning clean after a wash. Full dirt range per second.")]
    [SerializeField] private float fadeSpeed = 1f;

    [Header("Which parts")]
    [Tooltip("Only renderers with a material whose name contains this get dirty (the body, not the eyes or equipped items).")]
    [SerializeField] private string bodyMaterialKeyword = "Body";

    [Header("Testing")]
    [Tooltip("0-100 to preview a hygiene value in Play mode. -1 uses the real hygiene.")]
    [SerializeField, Range(-1, 100)] private float previewHygiene = -1f;

    private static readonly int DirtinessId = Shader.PropertyToID("_Dirtiness");

    private readonly List<Renderer> bodyRenderers = new List<Renderer>();
    private Material dirtInstance;         // our own copy, so each Vippet has its own dirtiness
    private float currentDirtiness = -1f;  // -1: not shown yet, so the first value snaps instead of fading in
    private bool layerApplied;
    private float nextScanTime;

    private void OnEnable()
    {
        if (dirtMaterial == null)
        {
            Debug.LogWarning("VippetDirtLayer: no dirt material assigned, so the Vippet never looks dirty.");
            return;
        }
        dirtInstance = new Material(dirtMaterial) { name = dirtMaterial.name + " (Instance)" };
    }

    private void OnDisable()
    {
        SetLayerApplied(false);
        bodyRenderers.Clear();
        currentDirtiness = -1f;
        if (dirtInstance != null) Destroy(dirtInstance);
        dirtInstance = null;
    }

    private void Update()
    {
        if (dirtInstance == null) return;

        VippetNeedSystem needSystem = GetNeeds();
        if (needSystem == null) return;

        // The model is spawned at runtime and can be respawned, so find its body when needed.
        if (!BodyRenderersAlive())
        {
            bodyRenderers.Clear();
            layerApplied = false;
            currentDirtiness = -1f;

            if (Time.time < nextScanTime) return;
            nextScanTime = Time.time + 0.5f;
            FindBodyRenderers();
            if (bodyRenderers.Count == 0) return;
        }

        float hygiene = previewHygiene >= 0f ? previewHygiene : needSystem.hygiene;
        float target = DirtinessFor(hygiene);

        float next = currentDirtiness < 0f
            ? target
            : Mathf.MoveTowards(currentDirtiness, target, fadeSpeed * Time.deltaTime);

        if (!Mathf.Approximately(next, currentDirtiness))
        {
            currentDirtiness = next;
            dirtInstance.SetFloat(DirtinessId, currentDirtiness);
        }

        // Clean Vippet: no extra layer at all, so it costs nothing.
        SetLayerApplied(currentDirtiness > 0.001f);
    }

    private VippetNeedSystem GetNeeds()
    {
        if (LoadAndSaveManager.Instance != null && LoadAndSaveManager.Instance.Needs != null)
            return LoadAndSaveManager.Instance.Needs;
        return needs;
    }

    // 0 at dirtyBelow and above, startDirtiness just below it, 0.5 at veryDirtyBelow, 1 at 0 hygiene.
    private float DirtinessFor(float hygiene)
    {
        if (hygiene >= dirtyBelow) return 0f;
        if (hygiene >= veryDirtyBelow)
            return Mathf.Lerp(startDirtiness, 0.5f, Mathf.InverseLerp(dirtyBelow, veryDirtyBelow, hygiene));
        return 0.5f + 0.5f * Mathf.InverseLerp(veryDirtyBelow, 0f, hygiene);
    }

    private bool BodyRenderersAlive()
    {
        if (bodyRenderers.Count == 0) return false;
        foreach (var r in bodyRenderers)
            if (r == null) return false;
        return true;
    }

    private void FindBodyRenderers()
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is SkinnedMeshRenderer || r is MeshRenderer)) continue;

            foreach (var m in r.sharedMaterials)
            {
                if (m != null && m != dirtInstance && m.name.Contains(bodyMaterialKeyword))
                {
                    bodyRenderers.Add(r);
                    break;
                }
            }
        }
    }

    // Adds or removes our material as an extra slot on each body renderer.
    private void SetLayerApplied(bool apply)
    {
        if (apply == layerApplied) return;
        layerApplied = apply;

        foreach (var r in bodyRenderers)
        {
            if (r == null) continue;

            var mats = new List<Material>(r.sharedMaterials);
            mats.Remove(dirtInstance);
            if (apply) mats.Add(dirtInstance);
            r.sharedMaterials = mats.ToArray();
        }
    }
}
