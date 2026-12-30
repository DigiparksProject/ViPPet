using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VippetItemInteractSystem : MonoBehaviour
{
    //This script handles the visual representation of consumable items when used on home screen.
    public static VippetItemInteractSystem Instance;

    private Animator animator;
    [SerializeField] private VippetHeadLook headLook;   // turns the neck toward the held food
    private bool itemConsumeRoutineRunning = false;

    public Action OnItemUsed;
    public Action OnItemDropped;

    public GameObject modelPrefab;

    [Header("Eat VFX")]
    [SerializeField] private List<GameObject> eatVfxPrefabs; // all VFX_PetEatItem_* prefabs
    private const string SittingBool = "Sitting";   // same bool the Chat tab uses
    private static readonly string[] NeedColors = { "Orange", "Yellow", "Blue", "Green", "Pink" }; // indexed by Needs
    private Item activeItem;

    [Header("Feeding")]
    [SerializeField] private VippetInteractionZones zones;  // mouth/body colliders on the live model (Main scene only)
    public AudioClip[] grabItemSound;
    public AudioClip[] feedPetSound;
    public AudioClip[] ItemDroppedSound;
    public AudioClip[] petHungryLoopSound;
    public AudioClip petPositiveSound;
    public AudioSource PetAudioSource;
    [Tooltip("Seconds from the start of the chomp animation until the food vanishes (the bite).")]
    [SerializeField] private float chompBiteDelay = 0.5f;

    [Header("Holding")]
    [Tooltip("Distance from the camera the held item floats at, away from the Vippet.")]
    [SerializeField] private float holdDistance = 3.5f;
    [Tooltip("Within this distance of the mouth on screen (in screen heights) food glides in toward the face.")]
    [SerializeField] private float mouthApproachRadius = 0.25f;
    [Tooltip("Gap between the food and the face when it's right at the mouth, in metres.")]
    [SerializeField] private float mouthGap = 0.02f;
    [Tooltip("How quickly the held item follows the finger, onto the skin or toward the mouth. Higher = snappier.")]
    [SerializeField] private float heldItemFollowSharpness = 25f;

    [Header("Missed drop")]
    [SerializeField] private float missedItemLifetime = 2f;   // seconds the dropped item lingers before despawning

    [Header("Cleaning")]
    [SerializeField] private GameObject scrubBubblesPrefab;   // VFX_SoapBubbles; its own emission is replaced by bubbles at the contact point
    [SerializeField] private float scrubRequired = 2.5f;      // finger travel over the body, in screen heights
    [Tooltip("Roughly how many bubbles a full scrub makes, spread evenly over the rubbing.")]
    [SerializeField] private float bubblesPerScrub = 20f;
    [Tooltip("Multiplies the prefab's bubble size.")]
    [SerializeField] private float bubbleSizeMultiplier = 1f;
    [Tooltip("Random spread of each bubble around the contact point, in metres.")]
    [SerializeField] private float bubbleSpread = 0.05f;
    [Tooltip("Extra gap between the soap and the skin, in metres. The soap's own size is already accounted for.")]
    [SerializeField] private float soapSkinGap = 0.01f;
    [SerializeField] private float celebrateDelay = 0.4f;     // pause between the "+" VFX and the Celebrate animation

    private GameObject activeConsumable;
    private bool itemDropped = false;

    // Size of the held model, measured once when it spawns (it keeps the same rotation and scale).
    private Vector3 heldExtents;
    private Vector3 heldCenterOffset;     // from its pivot to the centre of its visible bounds

    private float scrubProgress;
    private Vector2 lastPointerPos;
    private ParticleSystem scrubBubbles;
    private float bubbleCarry;            // fractional bubbles owed from small finger moves
    private bool cleanCompleted;

    private void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Warning! Another VippetItemInteractSystem already exists. Duplicate object has been destroyed");
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();
        if (headLook == null) headLook = GetComponent<VippetHeadLook>();
        if (zones == null) zones = GetComponent<VippetInteractionZones>();
    }

    private void Update()
    {
        if (activeConsumable != null)
        {
            if (itemDropped == false)
            {

                if (Input.GetMouseButton(0))
                {
                    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);

                    if (activeItem.interaction == ItemInteraction.Clean)
                    {
                        HandleCleanDrag(ray);
                    }
                    else
                    {
                        HandleFeedDrag(ray);
                    }
                }
                else
                {
                    OnConsumableDropped();
                }

            }
        }
    }

    public void SpawnConsumableRepresentation(Item item)
    {
        if (activeConsumable == null)
        {
            //Set correct visual model
            modelPrefab = item.modelPrefab;
            activeItem = item;

            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            Vector3 position = ray.GetPoint(holdDistance);

            activeConsumable = Instantiate(modelPrefab, position, Quaternion.identity);
            activeConsumable.transform.localScale = Vector3.one * 0.5f;
            activeConsumable.GetComponent<Rigidbody>().isKinematic = true;

            CacheHeldBounds();
            activeConsumable.transform.position = position - heldCenterOffset;

            headLook?.SetTarget(activeConsumable.transform);

            if (zones == null)
            {
                Debug.LogWarning("VippetItemInteractSystem: no VippetInteractionZones on the Vippet, so items can't be fed. Add the component to the ViPPet in this scene.");
            }
            else
            {
                // The baked skin collider: soap slides on it, food stops in front of the face.
                zones.BeginSurfaceTracking();
            }

            if (item.interaction == ItemInteraction.Clean)
            {
                StartScrub();
            }
            else if (item.interaction == ItemInteraction.Play)
            {
                Debug.LogWarning($"{item.name}: Play interaction not implemented yet, using Feed behaviour.");
            }

            if (PetAudioSource != null)
            {
                PetAudioSource.PlayOneShot(grabItemSound[0]);
            }
        }

        //Play excited animation
        if(animator == null)
        {
           //Try to get animator again
           animator = GetComponentInChildren<Animator>();
        }

        // Food: excited waiting. Soap: the Vippet sits down to be washed, so the two read as different systems.
        if (animator != null && activeItem != null)
        {
            if (activeItem.interaction == ItemInteraction.Clean)
                animator.SetBool(SittingBool, true);
            else
                animator.SetBool("ExcitedWaiting", true);
        }
    }

    private void DestroyAndReset()
    {
        headLook?.ClearTarget();

        Destroy(activeConsumable);
        activeConsumable = null;
        itemDropped = false;

        scrubProgress = 0f;
        bubbleCarry = 0f;
        cleanCompleted = false;
    }

    private void StartScrub()
    {
        scrubProgress = 0f;
        bubbleCarry = 0f;
        lastPointerPos = Input.mousePosition;
        cleanCompleted = false;

        if (scrubBubblesPrefab != null)
        {
            // Not parented to the soap: bubbles stay where they were made, on the Vippet's skin.
            var bubbles = Instantiate(scrubBubblesPrefab, zones != null ? zones.BodyCenter : transform.position, Quaternion.identity);
            scrubBubbles = bubbles.GetComponent<ParticleSystem>();

            if (scrubBubbles != null)
            {
                var main = scrubBubbles.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startSizeMultiplier *= bubbleSizeMultiplier;
                var emission = scrubBubbles.emission;
                emission.enabled = false;   // we emit by hand, per distance scrubbed
                scrubBubbles.Play();
            }
        }
        else
        {
            Debug.LogWarning("VippetItemInteractSystem: scrubBubblesPrefab is not assigned, so cleaning has no bubbles.");
        }
    }

    // Stops surface tracking and leaves the bubbles to float and pop on their own.
    private void EndScrub()
    {
        zones?.EndSurfaceTracking();

        if (scrubBubbles != null)
        {
            float lifetime = scrubBubbles.main.startLifetime.constantMax;
            Destroy(scrubBubbles.gameObject, lifetime + 1.5f);   // + time for the pop sub-emitter
            scrubBubbles = null;
        }
    }

    // ---------- Held item placement ----------

    private void CacheHeldBounds()
    {
        heldExtents = Vector3.zero;
        heldCenterOffset = Vector3.zero;

        bool found = false;
        Bounds bounds = default;
        foreach (var r in activeConsumable.GetComponentsInChildren<Renderer>())
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;   // ignore particles/trails
            if (!found) { bounds = r.bounds; found = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (!found) return;

        heldExtents = bounds.extents;
        heldCenterOffset = bounds.center - activeConsumable.transform.position;
    }

    // How far the held item reaches from its centre in a direction (half its size that way).
    private float HeldExtentAlong(Vector3 dir)
    {
        return Mathf.Abs(heldExtents.x * dir.x) + Mathf.Abs(heldExtents.y * dir.y) + Mathf.Abs(heldExtents.z * dir.z);
    }

    // Smoothly moves the held item so its visible centre ends up at centerTarget.
    private void MoveHeldItemTowards(Vector3 centerTarget)
    {
        Transform t = activeConsumable.transform;
        Vector3 pivotTarget = centerTarget - heldCenterOffset;
        t.position = Vector3.Lerp(t.position, pivotTarget, 1f - Mathf.Exp(-heldItemFollowSharpness * Time.deltaTime));
    }

    // Food floats at holdDistance, and glides in to just in front of the face near the mouth.
    private void HandleFeedDrag(Ray ray)
    {
        float depth = holdDistance;

        if (zones != null && zones.IsReady)
        {
            Camera cam = Camera.main;
            Vector3 mouth = zones.MouthPosition;
            Vector3 mouthScreen = cam.WorldToScreenPoint(mouth);

            if (mouthScreen.z > 0f && mouthApproachRadius > 0f)
            {
                float d = Vector2.Distance(Input.mousePosition, mouthScreen) / Screen.height;
                float t = 1f - Mathf.Clamp01(d / mouthApproachRadius);
                t = t * t * (3f - 2f * t);   // smoothstep: eases in, no sudden jump at the edge

                if (t > 0f)
                {
                    // The face under the finger, or (beside the head) the front of the mouth zone.
                    float faceDepth = zones.TryGetBodySurfacePoint(Input.mousePosition, out RaycastHit hit)
                        ? hit.distance
                        : Vector3.Dot(mouth - ray.origin, ray.direction) - zones.MouthRadius;
                    float nearDepth = faceDepth - HeldExtentAlong(ray.direction) - mouthGap;

                    // Only ever pull the food closer to the Vippet, never push it back toward the camera.
                    if (nearDepth > depth) depth = Mathf.Lerp(depth, nearDepth, t);
                }
            }
        }

        MoveHeldItemTowards(ray.GetPoint(depth));
    }

    // Rubbing the soap over the body fills up scrubProgress; there's no UI for it.
    private void HandleCleanDrag(Ray ray)
    {
        if (cleanCompleted) return;

        Vector2 pointer = Input.mousePosition;
        float moved = (pointer - lastPointerPos).magnitude / Screen.height;
        lastPointerPos = pointer;

        // On the skin: the soap rests on the surface under the finger, pushed out by its own size.
        RaycastHit hit = default;
        bool onSkin = zones != null && zones.TryGetBodySurfacePoint(pointer, out hit);
        Vector3 target = onSkin
            ? hit.point + hit.normal * (HeldExtentAlong(hit.normal) + soapSkinGap)
            : ray.GetPoint(holdDistance);

        MoveHeldItemTowards(target);

        if (onSkin && moved > 0f)
        {
            scrubProgress += moved;
            EmitBubbles(hit.point, hit.normal, moved);
        }

        if (scrubProgress >= scrubRequired)
        {
            CompleteClean();
        }
    }

    private void EmitBubbles(Vector3 point, Vector3 normal, float moved)
    {
        if (scrubBubbles == null) return;

        bubbleCarry += moved / scrubRequired * bubblesPerScrub;
        int count = Mathf.FloorToInt(bubbleCarry);
        bubbleCarry -= count;

        for (int i = 0; i < count; i++)
        {
            Vector3 jitter = Vector3.ProjectOnPlane(UnityEngine.Random.insideUnitSphere, normal) * bubbleSpread;
            var p = new ParticleSystem.EmitParams
            {
                position = point + jitter + normal * 0.01f,
                velocity = normal * UnityEngine.Random.Range(0.05f, 0.25f) + UnityEngine.Random.insideUnitSphere * 0.05f,
                applyShapeToPosition = false,
            };
            scrubBubbles.Emit(p, 1);
        }
    }

    // Runs as soon as enough scrubbing is done, even with the finger still down.
    private void CompleteClean()
    {
        if (cleanCompleted) return;
        cleanCompleted = true;

        EndScrub();
        // Stand back up. The Celebrate trigger stays pending until the Vippet is back in idle, where it fires.
        if (animator != null) animator.SetBool(SittingBool, false);

        OnItemUsed?.Invoke();   // +Hygiene, soap used up
        DestroyAndReset();

        PlayUseFeedback(zones != null ? zones.BodyCenter : transform.position);
        StartCoroutine(CelebrateAfterDelay());
    }

    private IEnumerator CelebrateAfterDelay()
    {
        yield return new WaitForSeconds(celebrateDelay);

        if (animator != null)
        {
            animator.SetTrigger("Celebrate");
        }
    }

    private bool IsFoodOverVippet()
    {
        if (activeConsumable == null || zones == null) return false;

        // Ray from the camera through the finger, tested against the mouth collider.
        return zones.IsPointerOverMouth(Input.mousePosition);
    }

    private void OnConsumableDropped()
    {
        itemDropped = true;
        zones?.EndSurfaceTracking();   // before anything falls, so it can't land on the skin collider
        bool isClean = activeItem != null && activeItem.interaction == ItemInteraction.Clean;

        //Check if food was dropped on the Vippet's mouth zone. Soap is never eaten.
        if(!isClean && IsFoodOverVippet() && itemConsumeRoutineRunning == false)
        {
            StartCoroutine(ConsumeItem());
        }
        else
        {
            // Soap released mid-scrub: turn off the skin collider before the soap starts falling.
            if (isClean) EndScrub();

            //Wait for consumable to drop out of view before destroying it.
            activeConsumable.GetComponent<Rigidbody>().isKinematic = false;
            StartCoroutine(WaitAndDestroy());

            //Vippet is sad it missed the food (soap released early is kept and nobody is sad)
            if (!isClean && animator != null)
            {
                animator.SetTrigger("Sad");
            }

            //Play Item Drop sound
            if (PetAudioSource != null)
            {
                PetAudioSource.PlayOneShot(ItemDroppedSound[0]);
            }
        }

        //Stop playing animation (and stand up if the soap was let go mid-wash)
        if (animator != null)
        {
            animator.SetBool("ExcitedWaiting", false);
            if (isClean) animator.SetBool(SittingBool, false);
        }

        //Release the head-look immediately on button-up (hit or miss)
        headLook?.ClearTarget();
    }

    private IEnumerator WaitAndDestroy()
    {
        // Let the item land / fall for a bit, then clean it up. A timer (not a
        // y-threshold) so it despawns whether or not it hit a floor collider.
        yield return new WaitForSeconds(missedItemLifetime);

        OnItemDropped?.Invoke();
        DestroyAndReset();
    }

    private IEnumerator ConsumeItem()
    {
        itemConsumeRoutineRunning = true;
        
        //Play chomp animation
        if (animator != null)
        {
            animator.SetTrigger("ChompItem");
            if (PetAudioSource != null)
            {
                PetAudioSource.PlayOneShot(feedPetSound[0]);
            }

        }
        
        yield return new WaitForSeconds(chompBiteDelay);

        //Do rest of logic
        OnItemUsed?.Invoke();
        DestroyAndReset();
        PlayUseFeedback(zones != null ? zones.MouthPosition : transform.position);

        //Reset CR
        itemConsumeRoutineRunning = false;
    }

    // The "+" VFX in the item's need colors and the positive sound, after an item was used.
    private void PlayUseFeedback(Vector3 vfxPosition)
    {
        var vfx = GetEatVfx(activeItem);
        if (vfx != null) Instantiate(vfx, vfxPosition, Quaternion.identity);
        if (PetAudioSource != null)
        {
            PetAudioSource.PlayOneShot(petPositiveSound);
        }
    }

    // Picks the prefab matching the colors of the item's top 2 positive needs, e.g. Blue_Yellow.
    private GameObject GetEatVfx(Item item)
    {
        if (item == null) return null;

        var effects = item.effects.FindAll(e => e.amount > 0);
        effects.Sort((a, b) => b.amount.CompareTo(a.amount));
        if (effects.Count > 2) effects.RemoveRange(2, effects.Count - 2);

        foreach (var prefab in eatVfxPrefabs)
        {
            string[] colors = prefab.name.Replace("VFX_PetEatItem_", "").Split('_');
            if (colors.Length != effects.Count) continue;

            bool match = true;
            foreach (var effect in effects)
                if (Array.IndexOf(colors, NeedColors[(int)effect.affectedNeed]) < 0) match = false;

            if (match) return prefab;
        }

        Debug.LogWarning($"No eat VFX for {item.name}.");
        return null;
    }

}

