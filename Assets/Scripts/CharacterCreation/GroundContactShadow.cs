using System;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// One broad, soft shadow under a character, so it looks like it stands on the ground of the character
/// creation scene. The camera looks at the character almost level, while the crater floor seen behind it
/// is tilted towards the camera. A shadow lying flat would be seen edge-on and vanish behind the feet,
/// so this one lies on a plane tilted like that floor.
/// </summary>
public class GroundContactShadow : MonoBehaviour
{
    [Serializable]
    public class Settings
    {
        [Tooltip("Up direction of the ground as seen behind the character. The crater floor is tilted towards the camera.")]
        public Vector3 groundUp = new Vector3(0f, 0.64f, 0.77f);
        [Tooltip("Bones that are feet (a bone counts when its name ends with one of these). The shadow is sized to the space they stand on.")]
        public string[] footBones = { "ball_jnt", "palm_jnt" };
        [Tooltip("Size of the shadow (width, depth), relative to the space the feet stand on.")]
        public Vector2 size = new Vector2(2.8f, 2.6f);
        [Tooltip("Slides the shadow towards the front, relative to the depth of the space the feet stand on, so its darkest part shows around the front feet instead of hiding behind the body.")]
        public float forwardShift = 0.45f;
        [Range(0f, 1f)] public float opacity = 0.95f;
    }

    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

    private Settings settings;
    private Renderer shadow;
    private MaterialPropertyBlock properties;

    /// <summary>Fades the shadow (0-1), e.g. while the character appears.</summary>
    public float Opacity { get; set; } = 1f;

    /// <summary>
    /// Creates the shadow under <paramref name="character"/>, whose pivot is at its feet.
    /// Call it while the character is in its rest pose.
    /// </summary>
    public void Init(Transform character, Material shadowMaterial, Settings shadowSettings)
    {
        settings = shadowSettings ?? new Settings();
        properties = new MaterialPropertyBlock();

        // The space the feet stand on, in this object's space with the ground at y = 0.
        Bounds stance = MeasureStance(character);
        float width = Mathf.Max(stance.size.x, 0.05f);
        float depth = Mathf.Max(stance.size.z, width * 0.5f);

        // Slide along the tilted ground (towards the front and down), so the shadow stays on the same plane.
        Quaternion lying = GroundRotation();
        Vector3 center = stance.center + lying * Vector3.up * (depth * settings.forwardShift);

        shadow = CreateQuad("GroundShadow", shadowMaterial);
        shadow.transform.SetLocalPositionAndRotation(center, lying);
        shadow.transform.localScale = new Vector3(width * settings.size.x, depth * settings.size.y, 1f);

        LateUpdate();
    }

    private void LateUpdate()
    {
        if (shadow == null)
        {
            return;
        }

        properties.SetFloat(OpacityId, settings.opacity * Opacity);
        shadow.SetPropertyBlock(properties);
    }

    private Bounds MeasureStance(Transform character)
    {
        bool found = false;
        Bounds stance = default;

        foreach (Transform bone in character.GetComponentsInChildren<Transform>(true))
        {
            if (!IsFoot(bone.name))
            {
                continue;
            }

            Vector3 point = GroundPoint(bone.position);
            if (!found)
            {
                stance = new Bounds(point, Vector3.zero);
                found = true;
            }
            else
            {
                stance.Encapsulate(point);
            }
        }

        if (found && stance.size.x > 0.01f)
        {
            return stance;
        }

        // No feet to go by: use the body's outline.
        Bounds body = RendererBounds(character);
        return new Bounds(GroundPoint(body.center), new Vector3(body.size.x * 0.6f, 0f, body.size.z * 0.4f));
    }

    private bool IsFoot(string boneName)
    {
        foreach (string suffix in settings.footBones)
        {
            if (!string.IsNullOrEmpty(suffix) && boneName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    // Lying on the ground: the quad's face points along the ground's up, its height runs from front to back.
    private Quaternion GroundRotation()
    {
        Vector3 up = transform.InverseTransformDirection(settings.groundUp);
        if (up.sqrMagnitude < 0.0001f)
        {
            up = Vector3.up;
        }

        Vector3 depth = Vector3.ProjectOnPlane(Vector3.forward, up);
        return Quaternion.LookRotation(-up, depth);
    }

    // The point on the ground straight below a world position, in this object's space.
    private Vector3 GroundPoint(Vector3 world)
    {
        Vector3 local = transform.InverseTransformPoint(world);
        local.y = 0f;
        return local;
    }

    private Renderer CreateQuad(string quadName, Material material)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = quadName;
        Destroy(quad.GetComponent<Collider>());
        quad.transform.SetParent(transform, false);

        MeshRenderer quadRenderer = quad.GetComponent<MeshRenderer>();
        quadRenderer.sharedMaterial = material;
        quadRenderer.shadowCastingMode = ShadowCastingMode.Off;
        quadRenderer.receiveShadows = false;
        quadRenderer.lightProbeUsage = LightProbeUsage.Off;
        quadRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        return quadRenderer;
    }

    private static Bounds RendererBounds(Transform target)
    {
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            return new Bounds(target.position, Vector3.one * 0.5f);
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }
}
