using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-click day/night setup for the active scene: captures the scene's current (daytime) lighting
/// into a new DayNightProfile and adds a DayNightCycle wired to the directional light.
/// </summary>
public static class DayNightSetupMenu
{
    private const string ProfileFolder = "Assets/Settings/DayNight";

    [MenuItem("Tools/ViPPet/Day Night/Setup In Active Scene")]
    private static void SetupInActiveScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (Object.FindAnyObjectByType<DayNightCycle>() != null)
        {
            EditorUtility.DisplayDialog("Day Night", "Scene already has a DayNightCycle.", "OK");
            return;
        }

        Light sun = RenderSettings.sun;
        if (sun == null)
            sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
        if (sun == null)
        {
            EditorUtility.DisplayDialog("Day Night", "No directional light found in scene.", "OK");
            return;
        }

        DayNightProfile profile = CreateProfileFromScene(sun, string.IsNullOrEmpty(scene.name) ? "Untitled" : scene.name);

        var go = new GameObject("DayNightCycle");
        Undo.RegisterCreatedObjectUndo(go, "Setup Day Night");
        var cycle = go.AddComponent<DayNightCycle>();

        var so = new SerializedObject(cycle);
        so.FindProperty("profile").objectReferenceValue = profile;
        so.FindProperty("sun").objectReferenceValue = sun;
        var list = so.FindProperty("tintedRenderers");
        List<Renderer> targets = FindTintTargets();
        list.arraySize = targets.Count;
        for (int i = 0; i < targets.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = targets[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeObject = go;
        Debug.Log($"DayNightCycle added. Profile: {AssetDatabase.GetAssetPath(profile)}. Tinted renderers ({targets.Count}): " +
                  string.Join(", ", targets.Select(r => r.name)) + ". Prune list if needed.", go);
    }

    [MenuItem("Tools/ViPPet/Day Night/Create Profile From Scene Lighting")]
    private static void CreateProfileOnly()
    {
        Light sun = RenderSettings.sun != null
            ? RenderSettings.sun
            : Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
        if (sun == null)
        {
            EditorUtility.DisplayDialog("Day Night", "No directional light found in scene.", "OK");
            return;
        }
        var profile = CreateProfileFromScene(sun, EditorSceneManager.GetActiveScene().name);
        Selection.activeObject = profile;
        EditorGUIUtility.PingObject(profile);
    }

    private static DayNightProfile CreateProfileFromScene(Light sun, string sceneName)
    {
        Directory.CreateDirectory(ProfileFolder);
        string path = AssetDatabase.GenerateUniqueAssetPath($"{ProfileFolder}/DayNight_{sceneName}.asset");

        Camera cam = Camera.main;
        var profile = ScriptableObject.CreateInstance<DayNightProfile>();
        profile.BuildFromDayLighting(
            sun: sun.color, sunIntensity: sun.intensity, shadow: sun.shadowStrength,
            ambSky: RenderSettings.ambientSkyColor,
            ambEquator: RenderSettings.ambientEquatorColor,
            ambGround: RenderSettings.ambientGroundColor,
            trilight: RenderSettings.ambientMode == UnityEngine.Rendering.AmbientMode.Trilight,
            fog: RenderSettings.fogColor, fogEnabled: RenderSettings.fog,
            background: cam != null ? cam.backgroundColor : Color.gray,
            sunEuler: sun.transform.eulerAngles);
        profile.driveCameraBackground = cam != null && cam.clearFlags == CameraClearFlags.SolidColor;

        AssetDatabase.CreateAsset(profile, path);
        AssetDatabase.SaveAssets();
        return profile;
    }

    /// <summary>
    /// Renderers that ambient/sun won't darken on their own: sprites (unlit in URP's 3D renderer),
    /// emissive and unlit meshes. Skips UI and the pet.
    /// </summary>
    private static List<Renderer> FindTintTargets()
    {
        var result = new List<Renderer>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponentInParent<Canvas>(true) != null) continue;
            if (r.GetComponentInParent<VippetManager>(true) != null) continue;
            if (r.transform.root.name.ToLowerInvariant().Contains("vippet")) continue;

            if (r is SpriteRenderer) { result.Add(r); continue; }

            Material m = r.sharedMaterial;
            if (m == null) continue;
            string shader = m.shader != null ? m.shader.name.ToLowerInvariant() : "";
            bool emissive = m.IsKeywordEnabled("_EMISSION");
            bool unlit = shader.Contains("unlit") || shader.Contains("water");
            if (emissive || unlit) result.Add(r);
        }
        return result;
    }
}
