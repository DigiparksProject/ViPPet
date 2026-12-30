using System;
using UnityEngine;

public class RunnerPlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float tiltSpeed = 7f;
    public float maxX = 3.5f;

    [Header("Jump")]
    public float jumpForce = 10f;

    [Header("Jump Tuning")]
    public float gravityMultiplier = 2f;
    public float fallMultiplier = 3.5f;

    [Header("Ground Check")]
    public float groundCheckDistance = 0.5f;
    public float groundCheckRadius = 0.3f;
    public float coyoteTime = 0.15f;
    public LayerMask groundLayer;

    [Header("Collision")]
    public string obstacleTag = "Obstacle";
    public string boostTag = "Boost";
    public string doubleJumpTag = "DoubleJump";
    public string shieldTag = "Shield";

    [Header("Visual")]
    public Transform visualModel;
    public float tiltAmount = 30f;
    public float tiltSmoothSpeed = 10f;

    [SerializeField] private UIRunnerController ui;

    private Rigidbody rb;
    private bool isGrounded;
    private float lastGroundedTime;
    private bool wasGroundedLastFrame;
    private Animator animator;
    private float currentMoveX = 0.5f;

    private int jumpCount = 0;

    public Vector3 startPosition = new Vector3(0, 0, 0);
    private Quaternion startRotation = Quaternion.identity;

    [Header("SFX Settings")]
    public AudioClip JumpSound;
    public AudioClip LandingSound;
    public AudioClip PickupSound;
    public AudioClip ImpactSound;
    public AudioClip ShieldImpactSound;


    private AudioSource audioSource;

    [Header("VFX Settings")]
    public GameObject JumpVFXPrefab;
    public GameObject JumpDoubleVFXPrefab;
    [SerializeField] private float JumpVFXdestroyDelay = 1.0f;
    public GameObject JumpLandingVFXPrefab;
    public GameObject PickupVFXPrefab;
    public GameObject ShieldPickupVFXPrefab;
    public GameObject slowmoPickupVFXPrefab;
    public GameObject DoubleJumpPickupVFXPrefab;
    [SerializeField] private float PickupVFXdestroyDelay = 1.0f;
    public GameObject ImpactVFXPrefab;
    public GameObject ShieldImpactVFXPrefab;
    public GameObject ShieldActiveVFXPrefab;
    public GameObject SpawnedShieldActiveVFXPrefab;
    public ParticleSystem RunningDustVFXSystem;
    [SerializeField] private ParticleSystem.EmissionModule RunningDustEmissionModule;
    public ParticleSystem KnockedDown;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        startPosition = transform.position;
        startRotation = transform.rotation;

        // The runner should never be tipped over by physics; obstacle hits
        // used to add spin that persisted across restarts.
        rb.constraints |= RigidbodyConstraints.FreezeRotation;

        if (!EnsureAnimator())
        {
            Debug.LogError("No Animator found on visualModel or its children!");
        }

        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (RunningDustVFXSystem != null)
        {
            RunningDustEmissionModule = RunningDustVFXSystem.emission;
        }

        //Prevent Knocked Down VFX from playing at start
        if (KnockedDown != null)
        {
            KnockedDown.Stop();
        }

    }

    // Lazily (re)acquire the Animator. The rig can be inactive or spawned after
    // Start() on device, so we keep trying instead of caching a null forever.
    private bool EnsureAnimator()
    {
        if (animator != null) return true;

        if (visualModel != null)
            animator = visualModel.GetComponentInChildren<Animator>(true);

        if (animator == null)
            animator = GetComponentInChildren<Animator>(true);

        return animator != null;
    }

    void Update()
    {
        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        if (!EnsureAnimator())
            return;

        animator.SetBool("IsRunning", true);

        CheckGrounded();
        HandleMovement();

        #if UNITY_EDITOR
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space))
                {
                    Jump();
                }
        #endif
    }

    void FixedUpdate()
    {
        // Better gravity physics (less floaty)
        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1) * Time.fixedDeltaTime;
        }
        else if (rb.linearVelocity.y > 0)
        {
            rb.linearVelocity += Vector3.up * Physics.gravity.y * (gravityMultiplier - 1) * Time.fixedDeltaTime;
        }
    }

    public void ResetPlayer()
    {
        transform.SetPositionAndRotation(startPosition, startRotation);

        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.position = startPosition;
            rb.rotation = startRotation;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;

            jumpCount = 0;
            isGrounded = true;
            wasGroundedLastFrame = true;
        }

        if (EnsureAnimator())
        {
            animator.Rebind();
            animator.Update(0f);

            animator.SetBool("IsRunning", true);
            animator.SetBool("IsGrounded", true);
        }

        if (RunningDustVFXSystem != null)
        {
            RunningDustEmissionModule.enabled = true;
            RunningDustVFXSystem.Play();
        }
    }

    void HandleMovement()
    {
        float tilt = Input.acceleration.x;

        #if UNITY_EDITOR
                if (Input.GetKey(KeyCode.A))
                {
                    tilt = -1f;
                }
                else if (Input.GetKey(KeyCode.D))
                {
                    tilt = 1f;
                }
        #endif

        // Move player
        Vector3 pos = transform.position;
        pos.x += tilt * tiltSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, -maxX, maxX);
        transform.position = pos;

        // Convert tilt (-1..1) to Blend Tree value (0..1)
        float targetMoveX = Mathf.InverseLerp(-1f, 1f, tilt);

        // Smooth animation
        currentMoveX = Mathf.Lerp(currentMoveX, targetMoveX, Time.deltaTime * 8f);

        // Update Blend Tree
        animator.SetFloat("BlendTilt", currentMoveX);
    }

    void CheckGrounded()
    {
        bool onGround = Physics.CheckSphere(rb.position, groundCheckRadius, groundLayer);

        
        bool groundedNow = onGround && rb.linearVelocity.y <= 0.1f;

        if (groundedNow)
        {
            lastGroundedTime = Time.time;
        }

        isGrounded = groundedNow || Time.time < lastGroundedTime + coyoteTime;

        
        if (!wasGroundedLastFrame && groundedNow)
        {
            
            jumpCount = 0;
            Debug.Log("LANDED → reset jumps");
            animator.SetBool("IsGrounded", true);

            if (JumpLandingVFXPrefab != null)
            {
                GameObject SpawnedJumpLandingVFXPrefab = Instantiate(JumpLandingVFXPrefab, transform.position, transform.rotation);
                Destroy(SpawnedJumpLandingVFXPrefab, JumpVFXdestroyDelay);
            }

            if (LandingSound != null)
            {
                audioSource.PlayOneShot(LandingSound);
            }

            if (RunningDustVFXSystem != null)
            {
                RunningDustEmissionModule.enabled = true;
                RunningDustVFXSystem.Play();
            }

        }

        wasGroundedLastFrame = groundedNow;
    }

    public void Jump()
    {
        int maxJumps = RunnerGameManager.Instance.allowDoubleJump ? 2 : 1;

        bool canUseCoyote = Time.time < lastGroundedTime + coyoteTime && jumpCount == 0;

        if (jumpCount >= maxJumps && !canUseCoyote)
            return;

        jumpCount++;

        rb.linearVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);

        if (EnsureAnimator())
        {
            animator.SetBool("IsGrounded", false);
            animator.SetTrigger("Jump");
        }

        if (JumpSound != null)
        {
            audioSource.PlayOneShot(JumpSound);
        }

        if (JumpVFXPrefab != null)
        {

            if (RunnerGameManager.Instance.allowDoubleJump == true)
            {
                GameObject SpawnedDoubleJumpVFXPrefab = Instantiate(JumpDoubleVFXPrefab, transform.position, transform.rotation);
                Destroy(SpawnedDoubleJumpVFXPrefab, JumpVFXdestroyDelay);
            }

            else
            {
                GameObject SpawnedJumpVFXPrefab = Instantiate(JumpVFXPrefab, transform.position, transform.rotation);
                Destroy(SpawnedJumpVFXPrefab, JumpVFXdestroyDelay);
            }
        }

        if (RunningDustVFXSystem != null && RunningDustVFXSystem.isPlaying)
        {
            RunningDustEmissionModule.enabled = false;
            //RunningDustVFXSystem.Stop();
        }

    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(obstacleTag))
        {
            if (RunnerGameManager.Instance.hasShield)
            {
                if (ShieldImpactVFXPrefab != null)
                {
                    GameObject SpawnedShieldImpactVFXPrefab = Instantiate(ShieldImpactVFXPrefab, transform.position, transform.rotation);
                    Destroy(SpawnedShieldImpactVFXPrefab, 1.0f);
                }

                if (ShieldImpactSound != null)
                {
                    audioSource.PlayOneShot(ShieldImpactSound);
                }

                return;
            }
            animator.SetBool("IsRunning", false);
            animator.SetTrigger("Crash");
            RunnerGameManager.Instance.GameOver();

            if (RunningDustVFXSystem != null)
            {
                RunningDustEmissionModule.enabled = false;
                RunningDustVFXSystem.Stop();
            }

            if (ImpactSound != null)
            {
                audioSource.PlayOneShot(ImpactSound);
            }
            //Play Knocked Down VFX
            if (KnockedDown != null)
            {
                KnockedDown.Play();
            }
        }

        if (other.CompareTag(shieldTag))
        {
            // Stop this pickup from firing OnTriggerEnter again before the
            // deferred Destroy() runs at end of frame, which would re-arm the
            // shield timer and make the radial bar snap back toward full.
            other.enabled = false;

            RunnerGameManager.Instance.EnableShield(5f);

            if (ui != null)
            {
                ui.ShowPowerupText("SHIELD!", "shield");
                ui.ShowShieldTimer(5f);
            }

            if (ShieldPickupVFXPrefab != null)
            {
                GameObject SpawnedShieldVFXPrefab = Instantiate(ShieldPickupVFXPrefab, transform.position, transform.rotation);
                Destroy(SpawnedShieldVFXPrefab, PickupVFXdestroyDelay);
            }

            if (ShieldActiveVFXPrefab != null)
            {
                if (SpawnedShieldActiveVFXPrefab != null)
                {
                    Destroy(SpawnedShieldActiveVFXPrefab);
                }

                SpawnedShieldActiveVFXPrefab = Instantiate(ShieldActiveVFXPrefab, transform);
                SpawnedShieldActiveVFXPrefab.transform.localPosition = Vector3.zero;
                SpawnedShieldActiveVFXPrefab.transform.localRotation = Quaternion.identity;
                Destroy(SpawnedShieldActiveVFXPrefab, 4.5f);
            }

            if (PickupSound != null)
            {
                audioSource.PlayOneShot(PickupSound);
            }

            Destroy(other.gameObject);
        }

        if (other.CompareTag(boostTag))
        {

            // Reduce speed by 3 for 5 seconds
            RunnerGameManager.Instance.ModifySpeed(-3f, 5f);

            if (ui != null)
            {
                ui.ShowPowerupText("SLOWMO!", "slowMo");
                ui.ShowSlowMoTimer(5f);
            }

            if (slowmoPickupVFXPrefab != null)
            {
                GameObject SpawnedSlowmoVFXPrefab = Instantiate(slowmoPickupVFXPrefab, transform.position, transform.rotation);
                Destroy(SpawnedSlowmoVFXPrefab, PickupVFXdestroyDelay);
            }

            if (PickupSound != null)
            {
                audioSource.PlayOneShot(PickupSound);
            }

            Destroy(other.gameObject);
        }

        if (other.CompareTag(doubleJumpTag))
        {

            RunnerGameManager.Instance.EnableDoubleJump(5f);

            if (ui != null)
            {
                ui.ShowPowerupText("DOUBLE JUMP!", "doubleJump");
                ui.ShowDoubleJumpTimer(5f);
            }

            if (DoubleJumpPickupVFXPrefab != null)
            {
                GameObject SpawnedDoubleJumpVFXPrefab = Instantiate(DoubleJumpPickupVFXPrefab, transform.position, transform.rotation);
                Destroy(SpawnedDoubleJumpVFXPrefab, PickupVFXdestroyDelay);
            }

            if (PickupSound != null)
            {
                audioSource.PlayOneShot(PickupSound);
            }

            Destroy(other.gameObject);
        }
    }
}