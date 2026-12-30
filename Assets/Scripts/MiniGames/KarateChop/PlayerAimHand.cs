using System.Collections;
using UnityEngine;

public class PlayerAimHand : MonoBehaviour
{
    [SerializeField] private Color perfectTimingColor;
    [SerializeField] private Color goodTimingColor;
    [SerializeField] private Color okayTimingColor;
    [SerializeField] private Color poorTimingColor;
    [SerializeField] private ParticleSystem stateChangeParticles;
    [SerializeField] private AnimationCurve chopCurve;
    [SerializeField] private AudioSource SFXPlayer;
    [SerializeField] private AudioClip SFXPerfectTimingTell;
    [SerializeField] private AudioClip SFXPerfectTimingZing;
    private Renderer handRenderer;
    private AimTarget activeAimTarget;
    private Coroutine colorChangeRoutine;
    private Vector3 originPosition;

    // 1. Keep track of the current quality state
    private ChopTimingQuality currentQuality = ChopTimingQuality.Poor;

    private void Start()
    {
        originPosition = transform.position;
        handRenderer = GetComponentInChildren<Renderer>();
        handRenderer.enabled = false;
        stateChangeParticles.Stop();
    }

    public void ActivateAimHand(KarateChopBlock activeBlock)
    {
        ResetHandColor();
        handRenderer.enabled = true;

        activeAimTarget = activeBlock.GetComponentInChildren<AimTarget>();

        if (activeAimTarget != null)
        {
            activeAimTarget.ChopTimingQualityChanged += HandleChopTimingChanged;
        }
    }

    public void ActivateHandChop()
    {
        StartCoroutine(PerformChopMotion());
    }

    public void DisableAimHand()
    {
        handRenderer.enabled = false;
        transform.localPosition = originPosition;

        if (activeAimTarget != null)
        {
            activeAimTarget.ChopTimingQualityChanged -= HandleChopTimingChanged;
            activeAimTarget = null;
        }
    }

    private void HandleChopTimingChanged(ChopTimingQuality quality)
    {
        // 2. Update the tracking variable whenever the event updates it
        currentQuality = quality;

        Color targetColor;

        switch (quality)
        {
            case ChopTimingQuality.Perfect:
                targetColor = perfectTimingColor;
                break;
            case ChopTimingQuality.Good:
                targetColor = goodTimingColor;
                break;
            case ChopTimingQuality.Okay:
                targetColor = okayTimingColor;
                break;
            case ChopTimingQuality.Poor:
                targetColor = poorTimingColor;
                break;
            default:
                targetColor = Color.white;
                break;
        }

        if(colorChangeRoutine == null)
        {
            colorChangeRoutine = StartCoroutine(ChangeHandColor(targetColor));
        }
        else
        {
            StopCoroutine(colorChangeRoutine);
            colorChangeRoutine = StartCoroutine(ChangeHandColor(targetColor));
        }
    }

    private IEnumerator ChangeHandColor(Color targetColor)
    {
        float duration = 1.0f;
        float elapsed = 0f;

        Color startColor = handRenderer.material.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = elapsed / duration;
            handRenderer.material.color = Color.Lerp(startColor, targetColor, t);

            yield return null;
        }

        // Make sure we end exactly on the target color
        handRenderer.material.color = targetColor;

        //Play particles to reinforce timing
        if (targetColor == perfectTimingColor)
        {
            stateChangeParticles.Play();
            SFXPlayer.PlayOneShot(SFXPerfectTimingTell);
        }
    }

    private IEnumerator PerformChopMotion()
    {
        // 3. Play the audio clip immediately when the motion begins (if quality is perfect)
        if (currentQuality == ChopTimingQuality.Perfect)
        {
            SFXPlayer.PlayOneShot(SFXPerfectTimingZing);
        }

        Vector3 targetPosition = new Vector3(0f, -1.7f, 3f);
        float elapsedTime = 0f;
        float moveSpeed = 100f;
                
        //Initial delay
        yield return new WaitForSeconds(0.5f);

        while (Vector3.Distance(transform.localPosition, targetPosition) > 0.01f)
        {
            elapsedTime += Time.deltaTime;

            transform.localPosition = Vector3.MoveTowards(transform.localPosition, targetPosition, (moveSpeed * chopCurve.Evaluate(elapsedTime) * Time.deltaTime));

            yield return null;
        }

        transform.localPosition = targetPosition;

        DisableAimHand();
    }

    private void ResetHandColor()
    {
        handRenderer.material.color = poorTimingColor;

        // Reset the state tracking variable
        currentQuality = ChopTimingQuality.Poor; 
    }
}
