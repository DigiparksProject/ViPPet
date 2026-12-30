using UnityEngine;
using System;

public enum Needs
{
    Hungry,
    Happy,
    Sleep,
    Social,
    Hygiene
}

[CreateAssetMenu(
    fileName = "VippetNeedSystem",
    menuName = "Vippet/Need System",
    order = 0)]
public class VippetNeedSystem : ScriptableObject
{
    [Range(0, 100)] public int hungry = 20;
    [Range(0, 100)] public int happy = 90;
    [Range(0, 100)] public int sleep = 70;
    [Range(0, 100)] public int social = 50;
    [Range(0, 100)] public int hygiene = 80;

    // Values a new/reset Vippet starts with. Kept separate from the live values above,
    // which change during play (and get saved into this asset while testing in the Editor).
    [Header("Starting values (used on Reset All)")]
    [Range(0, 100)] public int startHungry = 20;
    [Range(0, 100)] public int startHappy = 90;
    [Range(0, 100)] public int startSleep = 70;
    [Range(0, 100)] public int startSocial = 50;
    [Range(0, 100)] public int startHygiene = 80;

    [Header("Decay settings")]
    public float sleepInterval = 5f;           
    public int sleepDecayAmount = 1;
    public float happyInterval = 20f;
    public int happyDecayAmount = 1;
    public float hygieneInterval = 60f;
    public int hygieneDecayAmount = 1;

    private float _sleepTimer;
    private float _hygieneTimer;

    public event Action OnChanged;

    public void TickRealtime(float realDelta)
    {
        _sleepTimer += realDelta;

        while (_sleepTimer >= sleepInterval)
        {
            _sleepTimer -= sleepInterval;
            ApplyDecayOverSeconds(sleepInterval);
        }

        _hygieneTimer += realDelta;

        while (_hygieneTimer >= hygieneInterval)
        {
            _hygieneTimer -= hygieneInterval;
            SetNeed(Needs.Hygiene, hygiene - hygieneDecayAmount);
        }
    }

    public void ApplyDecayOverSeconds(double seconds)
    {
        int sleepLost = Mathf.FloorToInt((float)(seconds / sleepInterval)) * sleepDecayAmount;
        SetNeed(Needs.Sleep, sleep - sleepLost);
        
    }

    public void ApplyOfflineDecay(DateTime lastPlayed)
    {
        TimeSpan diff = DateTime.Now - lastPlayed;
        double secondsOffline = diff.TotalSeconds;

        
        int happyLost = Mathf.FloorToInt((float)secondsOffline / happyInterval) * happyDecayAmount;
        SetNeed(Needs.Happy, happy - happyLost);

        int hygieneLost = Mathf.FloorToInt((float)secondsOffline / hygieneInterval) * hygieneDecayAmount;
        SetNeed(Needs.Hygiene, hygiene - hygieneLost);

    }

    public void ResetProgress()
    {
        hungry = startHungry;
        happy = startHappy;
        sleep = startSleep;
        social = startSocial;
        hygiene = startHygiene;

        _sleepTimer = 0f;
        _hygieneTimer = 0f;

        OnChanged?.Invoke();
    }

    public int GetNeed(Needs need)
    {
        switch (need)
        {
            case Needs.Sleep: return sleep;
            case Needs.Hungry: return hungry;
            case Needs.Happy: return happy;
            case Needs.Social: return social;
            case Needs.Hygiene: return hygiene;
            default: return 0;
        }
    }

    public void SetNeed(Needs need, int value)
    {
        value = Mathf.Clamp(value, 0, 100);

        switch (need)
        {
            case Needs.Sleep: sleep = value; break;
            case Needs.Hungry: hungry = value; break;
            case Needs.Happy: happy = value; break;
            case Needs.Social: social = value; break;
            case Needs.Hygiene: hygiene = value; break;
        }

        OnChanged?.Invoke();
    }
}