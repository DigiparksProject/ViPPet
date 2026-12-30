using Firebase.Firestore;
using Mapbox.Json.Bson;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

public enum ChopResultGrade
{
    Failed,
    Poor,
    Okay,
    Good,
    Perfect
}

public class KarateChopController : MonoBehaviour
{
    public static KarateChopController Instance;

    public LayerMask mask;
    public PlayerAimHand playerAimHand;
    private Quaternion rot;

    public float cameraSmoothing = 5f;
    [HideInInspector] public int points = 0;
    [HideInInspector] public float timer = 0;
    [HideInInspector] public int blocksToDestroy;
    public float chopEventWindowTime = 0.5f;

    [Header("Developer Testing")]
    public InputAction debugAction;
    [Range(0f, 1f)]
    public float keyboardInputRotationSpeed = 0.5f;

    private bool initialized = false;
    private KarateChopBlock selectedBlock;
    private bool miniGameIsRunning;
    private bool chargingChopActive = false;
    private bool seekingCameraLockTarget = false;
    private bool cameraLockActive = false;
    private bool seekCameraLockMode = false;
    private Coroutine cameraLockRoutine;
    private bool tiltedTowardsPlayer = false;
    private bool chargeChopRoutineActive = false;
    private Coroutine chargeChopRoutine;
    private float cameraTiltSpeed = 0.5f;
    private CameraScreenShake cameraEffects;

    //Delegate used to signal to UI that game is over. If a better way is found this may be deprecated!
    public delegate void GameEnd();
    public GameEnd gameEnd;

    private Quaternion baseRotation;
    private Coroutine seekCameraLockRoutine;
    private bool freeCameraMode = true;
    private bool cameraTiltTrackingActive = false;
    private bool cameraTiltIncreased;

    public float tiltEnterThreshold = 0.2f;
    public float maxChargeTiltValue = 0.75f;

    private bool tiltInputDetected = false;
    private float tiltInputValue;
    private float bufferedTiltInputValue;
    private bool chopSequenceWarningActive = false;
    private Coroutine failWarningCooldownRoutine;
    private Coroutine awaitTiltInputRoutine;
    private Coroutine executeChopRoutine;
    private bool keyBoardTestingModeActive = false;

    ChopResultGrade result = ChopResultGrade.Failed;

    //VFX and SFX Parameters and Variables
    public AudioClip[] HandSwingSFX;
    public AudioSource WoodChopSFXAudioSource;


    public void Initialize()
    {
        Input.gyro.enabled = true;
        Input.gyro.updateInterval = 0.0167f;

        cameraEffects = Camera.main.GetComponent<CameraScreenShake>();
        playerAimHand.DisableAimHand();

        miniGameIsRunning = false;
        selectedBlock = null;
        blocksToDestroy = FindObjectsByType<KarateChopBlock>(FindObjectsSortMode.None).Length;
        Debug.Log("Game Detected: " + blocksToDestroy + " blocks to destroy.");

        debugAction.Enable();
        initialized = true;

        baseRotation = transform.localRotation;
    }

    public void ResetValuesForRestart()
    {
        points = 0;
        timer = 0;
        miniGameIsRunning = false;
        selectedBlock = null;
        blocksToDestroy = FindObjectsByType<KarateChopBlock>(FindObjectsSortMode.None).Length;
        keyBoardTestingModeActive = false;
    }

    private void Awake()
    {
        //Set up as singleton
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        if (initialized)
        {
            //Used to skip to game ending.
            if (miniGameIsRunning && debugAction.triggered)
            {
                Debug.Log("Debug key pressed! Skipping to ending.");
                points = 4;
                CheckLastBlockDestroyed();
            }

            if (miniGameIsRunning && freeCameraMode && !keyBoardTestingModeActive)
            {
                //Basic phone gyro camera movement
                CalculateCameraRotation();
                CheckNewBlockTarget();
            }

            if(!cameraLockActive && seekingCameraLockTarget)
            {
                //Seek camera lock target until found or button is released.
                CheckActiveTargetVisibility();
            }

            if(cameraLockActive && !chargeChopRoutineActive)
            {
                //DISABLED WHILE TEST
                //DetectCameraTilt();
            }

#if UNITY_EDITOR

            //Add keyboard pressed events for debugging chop
            if (Keyboard.current.aKey.wasPressedThisFrame && keyBoardTestingModeActive == false)
            {
                keyBoardTestingModeActive = true;

                //Reset Rotation
                transform.localRotation = Quaternion.Euler(0f, 0f, 0f);

                CheckNewBlockTarget();
            }

            if(Keyboard.current.gKey.wasPressedThisFrame)
            {
                ChopButtonPressed();
            }

            if(Keyboard.current.gKey.wasReleasedThisFrame)
            {
                ChopButtonReleased();
            }

            if(Keyboard.current.upArrowKey.isPressed & chargeChopRoutineActive && keyBoardTestingModeActive)
            {
                PanCameraUp();
            }

            if(Keyboard.current.rightArrowKey.wasReleasedThisFrame & !Keyboard.current.gKey.isPressed && executeChopRoutine == null && keyBoardTestingModeActive)
            {
                transform.Rotate(Vector3.up, 90f);
                transform.rotation = Quaternion.Euler(0f, transform.localEulerAngles.y, transform.localEulerAngles.z);
            }
#endif
        }
    }

    public void StartGame()
    {
        miniGameIsRunning = true;
        StartCoroutine(StartGameTimer());
    }

    public void PauseGame()
    {
        Time.timeScale = 0f;
    }

    public void ResumeGame()
    {
        Time.timeScale = 1f;
    }

    public void ChopButtonPressed()
    {
        if (seekCameraLockRoutine == null)
        {
            seekCameraLockRoutine = StartCoroutine(SeekCameraLockTarget());
        }
        else
        {
            Debug.LogError("Error! Unable to seek new camera lock target since this routine is already running");
        }
    }

    public void ChopButtonReleased()
    {
        if (tiltInputDetected)
        {
            StopChoppingSequenceCoroutines();
            cameraEffects.StopContinuousShake();

            if (executeChopRoutine == null)
            {
                executeChopRoutine = StartCoroutine(ExecuteChopSequence());
            }
        }
        else
        {
            StopChoppingSequenceCoroutines();
            ResetCameraLock();
            ResetChopWindUpValues();
            ResetChopWindUpUI();
        }
    }

    private void StopChoppingSequenceCoroutines()
    { 
        if(seekCameraLockRoutine != null)
        {
            StopCoroutine(seekCameraLockRoutine);
            seekCameraLockRoutine = null;
        }

        if(awaitTiltInputRoutine != null)
        {
            StopCoroutine(awaitTiltInputRoutine);
            awaitTiltInputRoutine = null;
        }

        if(chargeChopRoutine != null)
        {
            StopCoroutine(chargeChopRoutine);
            chargeChopRoutine = null;
        }

    }

    private IEnumerator ExecuteChopSequence()
    {
        //Skip one frame
        yield return null;

        CalculateChopResult();
        selectedBlock.ExecuteChop(result);
        playerAimHand.ActivateHandChop();


        //Wait for animation
        yield return new WaitForSeconds(1f);

        //Play audio
        int RandomSFXHandSwingIndex = Random.Range(0, (HandSwingSFX.Length));
        if (WoodChopSFXAudioSource != null)
        {
            WoodChopSFXAudioSource.PlayOneShot(HandSwingSFX[RandomSFXHandSwingIndex]);
        }
        
        FindFirstObjectByType<KarateChopUI>().ShowFeedbackText(result.ToString());

        //Play camera effect depending on result
        switch (result)
        {
            case ChopResultGrade.Perfect:
                cameraEffects.ShakeBurst(0.6f, 0.4f);
                break;
            case ChopResultGrade.Good:
                cameraEffects.ShakeBurst(0.4f, 0.4f);
                break;
            case ChopResultGrade.Okay:
                cameraEffects.ShakeBurst(0.3f, 0.4f);
                break;
            case ChopResultGrade.Poor:
                cameraEffects.ShakeBurst(0.2f, 0.4f);
                break;
            case ChopResultGrade.Failed:
                cameraEffects.ShakeBurst(0.2f, 0.2f);
                break;
        }    

        //Wait for chop animation and visuals to complete.
        yield return new WaitForSeconds(1f);

        //Chop is performed - Reset values
        ResetCameraLock();
        ResetChopWindUpValues();
        ResetChopWindUpUI();

        executeChopRoutine = null;
    }

    private void CalculateChopResult()
    {
        if(chopSequenceWarningActive) //Outside target bounds when releasing button - Auto fail!
        {
            result = ChopResultGrade.Failed;
        }
        else
        {
            ChopTimingQuality timing = selectedBlock.GetComponentInChildren<AimTarget>().ChopTiming;

            switch (timing)
            {
                case ChopTimingQuality.Perfect:
                    result = ChopResultGrade.Perfect;
                    break;
                case ChopTimingQuality.Good:
                    result = ChopResultGrade.Good;
                    break;
                case ChopTimingQuality.Okay:
                    result = ChopResultGrade.Okay;
                    break;
                case ChopTimingQuality.Poor:
                    result = ChopResultGrade.Poor;
                    break;
            }
        }
    }

    private void ResetCameraLock()
    {
        freeCameraMode = true;
        cameraLockActive = false;
        seekingCameraLockTarget = false;
    }

    private void ResetChopWindUpValues()
    {
        playerAimHand.DisableAimHand();
        tiltInputDetected = false;
        chargeChopRoutineActive = false;
        bufferedTiltInputValue = 0f;
        chopSequenceWarningActive = false;

        //Restore routines to null
        awaitTiltInputRoutine = null;
        chargeChopRoutine = null;
        failWarningCooldownRoutine = null;
    }

    private void ResetChopWindUpUI()
    {
        FindFirstObjectByType<KarateChopUI>().HideWarningIcon();
        FindFirstObjectByType<KarateChopUI>().HideTiltPrompt();
    }

    private IEnumerator SeekCameraLockTarget()
    {
        while(!cameraLockActive)
        {
            if (selectedBlock.BlockDestroyed == false) //Only allow camera lock if block is intact.
            {
                if (CheckCameraCenteredOnTarget(selectedBlock.transform.position))
                {
                    ActivateCameraLockMode();
                }
                else if (CheckActiveTargetVisibility()) //Target found but not centered in camera view - rotate towards it.
                {
                    if (freeCameraMode)
                    {
                        freeCameraMode = false;
                    }

                    RotateTowardsTarget(selectedBlock.transform.position);
                }
                else
                {
                    //Keep free cam going and update if new target is found.
                    CheckNewBlockTarget();
                }
            }
            else
            {
                //Keep free cam going and update if new target is found.
                CheckNewBlockTarget();
            }

            yield return null;
        }

        seekCameraLockRoutine = null;
    }

    private void ActivateCameraLockMode()
    {
        cameraLockActive = true;

        if (awaitTiltInputRoutine == null)
        {
            awaitTiltInputRoutine = StartCoroutine(AwaitTiltInput());
        }
        else
        {
            Debug.LogError("Error! Unable to start AwaitTiltInput routine since it's already running.");
        }
    }

    private IEnumerator AwaitTiltInput()
    {
        FindFirstObjectByType<KarateChopUI>().ShowTiltPrompt();

        //Wait here until gyro tilt input is detected above enter value.
        while (!tiltInputDetected)
        {
            Vector3 gravity = GetTiltGravity();

            float tilt = gravity.z;

            if(tilt > tiltEnterThreshold)
            {
                tiltInputDetected = true;

                if (chargeChopRoutine == null)
                {
                    chargeChopRoutine = StartCoroutine(ChargeChopSequence());
                    FindFirstObjectByType<KarateChopUI>().HideTiltPrompt();
                }
                else
                {
                    Debug.LogError("Error! Unable to start ChargeChopSequence since this routine is already running.");
                }
            }

            yield return null;
        }

        awaitTiltInputRoutine = null;
    }

    private Vector3 GetTiltGravity()
    {
        Vector3 gravity = Vector3.zero;

        if (keyBoardTestingModeActive)
        {
            if(Keyboard.current.upArrowKey.isPressed)
            {
                gravity += new Vector3(0, 0, 1f);
            }
        }
        else
        {
            gravity = Input.gyro.gravity;
        }

        return gravity;
    }

    private IEnumerator ChargeChopSequence()
    {
        chargeChopRoutineActive = true;
        selectedBlock.StartChargingChop();

        //Initial delay
        yield return new WaitForSeconds(0.1f);

        cameraEffects.StartContinuousShake();
        playerAimHand.ActivateAimHand(selectedBlock);

        while (chargeChopRoutineActive)
        {
            UpdateTiltValue();
            UpdateCameraPan();
            CheckFailedChopConditions();

            yield return null;

            cameraEffects.IncreaseContinuousShakeIntensity(0.01f *  Time.deltaTime);
        }
    }

    private void CheckFailedChopConditions()
    {
        RaycastHit hit;

        if (Physics.Raycast(transform.position, transform.TransformDirection(Vector3.forward), out hit, Mathf.Infinity, mask))
        {
            if (hit.collider != null)
            {
                if (!hit.collider.CompareTag("Target"))
                {
                    if(chopSequenceWarningActive == false)
                    {
                        TriggerVisualWarning();
                        chopSequenceWarningActive = true;
                    }
                }
                else //Else progress as normal
                {
                    if (chopSequenceWarningActive)
                    {
                        //Reset warning
                        ResetVisualWarning();
                        failWarningCooldownRoutine = null;
                        chopSequenceWarningActive = false;
                    }
                }
            }
        }
    }

    private void TriggerVisualWarning()
    {
        FindFirstObjectByType<KarateChopUI>().ShowWarningIcon(KarateChopIcons.tiltUpWarning);
    }

    private void ResetVisualWarning()
    {
        FindFirstObjectByType<KarateChopUI>().HideWarningIcon();
    }

    private void UpdateTiltValue()
    {
        Vector3 gravity = Input.gyro.gravity;
        float tilt = gravity.z;

        // 0 = not tilted enough, 1 = maximum tilt
        tiltInputValue = Mathf.InverseLerp(tiltEnterThreshold, maxChargeTiltValue, tilt);
    }

    private void UpdateCameraPan()
    {
        float rotValue = transform.localEulerAngles.x;

        rotValue = Mathf.Clamp(rotValue, 290f, 360f);
        rotValue = Mathf.InverseLerp(290f, 360f, rotValue);

        cameraTiltSpeed = Mathf.Lerp(0, 100, rotValue) * tiltInputValue * Time.deltaTime;
        
        if (rotValue > 0)
        {
            transform.Rotate((-tiltInputValue) * cameraTiltSpeed, 0, 0);
        }
    }

    private void RotateTowardsTarget(Vector3 target)
    {
        Quaternion targetRotation = Quaternion.LookRotation(target);

        float rotationSpeed = 180f; //Degrees per second

        if (Quaternion.Angle(transform.rotation, targetRotation) > 0.01f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
        else
        {
            // Ensure we end up exactly at the target rotation.
            transform.rotation = targetRotation;
        }
    }

    private bool CheckCameraCenteredOnTarget(Vector3 target)
    {
        //Calculate if camera is centered on target.
        Quaternion targetRotation = Quaternion.LookRotation(target);

        if (Quaternion.Angle(transform.rotation, targetRotation) < 0.01f)
        {
            return true;
        }

        return false;
    }

    public void KarateBlockDestroyed()
    {
        selectedBlock.BlockDestroyedEvent -= KarateBlockDestroyed;
        points++;

        CheckLastBlockDestroyed();
    }

    public void StartChargingChop()
    {
        if(selectedBlock != null && chargingChopActive == false)
        {
            seekingCameraLockTarget = true;
            chargingChopActive = true;

            chargeChopRoutine = StartCoroutine(ChargeSequence());
        }
    }

    public void ReleaseChop()
    {
        if(chargingChopActive)
        {
            ResetOldCameraLock();

            StopCoroutine(chargeChopRoutine);
            chargeChopRoutineActive = false;

            int RandomSFXHandSwingIndex = Random.Range(0, (HandSwingSFX.Length));
            if (WoodChopSFXAudioSource != null)
            {
                WoodChopSFXAudioSource.PlayOneShot(HandSwingSFX[RandomSFXHandSwingIndex]);
            }
        }
    }

    private void ResetOldCameraLock()
    {
        seekingCameraLockTarget = false;
        cameraLockActive = false;

        if(seekCameraLockMode)
        {
            StopCoroutine(cameraLockRoutine);
            seekCameraLockMode = false;
        }
    }

    private bool CheckActiveTargetVisibility()
    {
        //Check if active block target is visible on screen.
        RaycastHit hit;

        if (Physics.Raycast(transform.position, transform.TransformDirection(Vector3.forward), out hit, Mathf.Infinity, mask))
        {
            if (hit.collider != null && hit.collider.GetComponentInParent<KarateChopBlock>())
            {
                KarateChopBlock blockHit = hit.collider.GetComponentInParent<KarateChopBlock>();
                if (selectedBlock == blockHit)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void SelectedBlockChopped()
    {
        PerformFullChop();
    }

    private void PerformFullChop()
    {
        chargingChopActive = false;

        //Disable listener
        selectedBlock.BlockDamaged -= SelectedBlockChopped;

        selectedBlock.StopChargingChop(true);
        //Play full animation
        //Play particle effect
        //Make sure proper cleanup is done if block is broken.
    }

    private void CalculateCameraRotation()
    {
        rot = new Quaternion(0.5f, 0.5f, -0.5f, 0.5f) * Input.gyro.attitude * new Quaternion(0, 0, 1, 0);

        Vector3 newEulerRot = rot.eulerAngles;
        Quaternion targetRot = Quaternion.Euler(newEulerRot.x, newEulerRot.y, 0);

        transform.localRotation =  Quaternion.Lerp(transform.localRotation, targetRot, Time.deltaTime * cameraSmoothing);
    }
    private void CheckNewBlockTarget()
    {
        RaycastHit hit;

        if (Physics.Raycast(transform.position, transform.TransformDirection(Vector3.forward), out hit, Mathf.Infinity, mask))
        {

            if (hit.collider != null && hit.collider.GetComponentInParent<KarateChopBlock>())
            {
                KarateChopBlock blockHit = hit.collider.GetComponentInParent<KarateChopBlock>();
                if (selectedBlock != blockHit && blockHit.BlockDestroyed == false) //If we look at a new block and block is intact
                {
                    if (selectedBlock != null)
                    {
                        //Disable previous block.
                        selectedBlock.BlockDestroyedEvent -= KarateBlockDestroyed;
                        selectedBlock.IsActiveBlock(false);
                    }

                    //Make new block the selected one and activate.
                    if (blockHit.BlockDestroyed == false)
                    {
                        selectedBlock = blockHit;
                        selectedBlock.IsActiveBlock(true);
                        selectedBlock.BlockDestroyedEvent += KarateBlockDestroyed;
                    }

                }
            }
        }
    }

    private async void CheckLastBlockDestroyed()
    {
        if (points >= blocksToDestroy)
        {
            miniGameIsRunning = false;

            StartCoroutine(WaitForGameEnd());
        }
    }

    private void PanCameraUp()
    {
        cameraTiltSpeed = 10f;

        transform.Rotate((-1 * keyboardInputRotationSpeed) * cameraTiltSpeed * Time.deltaTime, 0, 0);
    }

    private IEnumerator StartGameTimer()
    {
        while (miniGameIsRunning)
        {
            yield return new WaitForSeconds(0.1f);
            timer += 0.1f;
            timer = Mathf.Round(timer * 10f) / 10f;
        }
    }

    private IEnumerator ChargeSequence()
    {
        chargeChopRoutineActive = true;

        while (true)
        {
            yield return new WaitForSeconds(0.01f);
        }
    }

    private IEnumerator WaitForGameEnd()
    {
        //Gives a bit of delay between last block destroyed and game ending.

        yield return new WaitForSeconds(1f);

        //Tell main UI that game is over
        gameEnd?.Invoke();
        UpdateLeaderBoard();
    }

    private async void UpdateLeaderBoard()
    {
        await LeaderboardService.Instance.SubmitScore(
        "MiniGame1",
        new LeaderboardEntry
            {
                userId = SystemInfo.deviceUniqueIdentifier,
                userName = "Linus",
                score = points,
                completedAt = Timestamp.GetCurrentTimestamp()
            }
        );
    }
}
