using System;
using UnityEngine;
using UnityEngine.UIElements;

public static class ChatTypingAnimator
{
    public const string TypingClass = "typing";

    // "Thinking" dots shown for a random time before the reply streams in.
    private const float minThinkSeconds = 1f;
    private const float maxThinkSeconds = 2.5f;
    private const long dotIntervalMs = 400;
    private const long wordIntervalMs = 90;
    private static readonly string[] dotFrames = { ".", ". .", ". . ." };

    // Attention pulse: a quick grow + wiggle every pulseIntervalMs, resting in between.
    private const long pulseIntervalMs = 3000;
    private const long pulseTickMs = 16;
    private const float pulseSeconds = 0.6f;
    private const float pulseScale = 0.08f;
    private const float wiggleDegrees = 4f;
    private const float wiggleCycles = 3f;

    // The dots run until StreamWords removes TypingClass; the tick then stops itself.
    public static void StartDots(TextElement element, out float thinkUntil)
    {
        element.text = dotFrames[0];
        element.AddToClassList(TypingClass);

        int frame = 0;
        IVisualElementScheduledItem dots = null;
        dots = element.schedule.Execute(() =>
        {
            if (!element.ClassListContains(TypingClass))
            {
                dots.Pause();
                return;
            }

            frame = (frame + 1) % dotFrames.Length;
            element.text = dotFrames[frame];
        }).StartingIn(dotIntervalMs).Every(dotIntervalMs);

        thinkUntil = Time.realtimeSinceStartup + UnityEngine.Random.Range(minThinkSeconds, maxThinkSeconds);
    }

    // Milliseconds left of the random think time picked by StartDots.
    public static long MsUntil(float thinkUntil)
    {
        return (long)(Mathf.Max(0f, thinkUntil - Time.realtimeSinceStartup) * 1000f);
    }

    // Waits remainingDelayMs, swaps the dots for the text and streams it in one word at a time.
    public static void StreamWords(TextElement element, string text, Action onDone, long remainingDelayMs)
    {
        string[] words = (text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

        element.schedule.Execute(() =>
        {
            element.RemoveFromClassList(TypingClass);

            int index = 0;
            IVisualElementScheduledItem streaming = null;
            streaming = element.schedule.Execute(() =>
            {
                if (index >= words.Length)
                {
                    streaming.Pause();
                    onDone?.Invoke();
                    return;
                }

                element.text = index == 0 ? words[0] : element.text + " " + words[index];
                index++;
            }).Every(wordIntervalMs);
        }).StartingIn(remainingDelayMs);
    }

    // Rests one interval, then pulses and wiggles the element every few seconds until the returned item is paused.
    public static IVisualElementScheduledItem StartAttentionPulse(VisualElement element)
    {
        float pulseStart = Time.realtimeSinceStartup + pulseIntervalMs / 1000f;

        return element.schedule.Execute(() =>
        {
            float elapsed = Time.realtimeSinceStartup - pulseStart;
            if (elapsed >= pulseIntervalMs / 1000f)
            {
                pulseStart = Time.realtimeSinceStartup;
                elapsed = 0f;
            }

            if (elapsed < 0f || elapsed >= pulseSeconds)
            {
                element.style.scale = StyleKeyword.Null;
                element.style.rotate = StyleKeyword.Null;
                return;
            }

            // Grows and shrinks once while the wiggle fades out.
            float t = elapsed / pulseSeconds;
            float scale = 1f + pulseScale * Mathf.Sin(Mathf.PI * t);
            float angle = wiggleDegrees * Mathf.Sin(t * wiggleCycles * 2f * Mathf.PI) * (1f - t);

            element.style.scale = new Scale(new Vector2(scale, scale));
            element.style.rotate = new Rotate(angle);
        }).Every(pulseTickMs);
    }
}