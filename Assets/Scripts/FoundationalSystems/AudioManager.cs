using UnityEngine;
using UnityEngine.Audio;


public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    // Exposed parameter names in MainMixer.
    public const string MasterVolume = "MasterVol";
    public const string MusicVolume = "MusicVol";
    public const string SFXVolume = "SFXVol";
    public const string UIVolume = "UIVol";
    public const string AmbianceVolume = "AmbianceVol";

    private const string VOLUME_PREFIX = "Vippet_Volume_";
    private const string SOUND_ON_KEY = "Vippet_SoundOn";

    [SerializeField] private AudioMixer mixer;
    [SerializeField] private AudioSource uiSource;

    [Header("UI Sounds")]
    [SerializeField] private AudioClip clickSound;
    [Range(0f, 1f)] [SerializeField] private float clickVolume = 1f;

    [SerializeField] private AudioClip backSound;
    [Range(0f, 1f)] [SerializeField] private float backVolume = 1f;

    [SerializeField] private AudioClip bagSound;
    [Range(0f, 1f)] [SerializeField] private float bagVolume = 1f;

    [SerializeField] private AudioClip tabSound;
    [Range(0f, 1f)] [SerializeField] private float tabVolume = 1f;


    private void Awake()
    {
        if (Instance != null)
        {
            Debug.LogWarning("Warning! Another AudioManager already exists. Duplicate object has been destroyed");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // AudioMixer.SetFloat is ignored in Awake, so the saved volumes are applied here.
    private void Start()
    {
        LoadVolumes();
    }

    private void LoadVolumes()
    {
        ApplyMasterVolume();
        ApplyVolume(MusicVolume, GetVolume(MusicVolume));
        ApplyVolume(SFXVolume, GetVolume(SFXVolume));
        ApplyVolume(UIVolume, GetVolume(UIVolume));
        ApplyVolume(AmbianceVolume, GetVolume(AmbianceVolume));
    }

    // Sound on/off mutes the Master group without touching the saved volumes.
    public bool IsSoundOn()
    {
        return PlayerPrefs.GetInt(SOUND_ON_KEY, 1) == 1;
    }

    public void SetSoundOn(bool on)
    {
        PlayerPrefs.SetInt(SOUND_ON_KEY, on ? 1 : 0);
        PlayerPrefs.Save();

        ApplyMasterVolume();
    }

    private void ApplyMasterVolume()
    {
        ApplyVolume(MasterVolume, IsSoundOn() ? GetVolume(MasterVolume) : 0f);
    }

    // Volume 0..1, defaults to full volume.
    public float GetVolume(string parameter)
    {
        return PlayerPrefs.GetFloat(VOLUME_PREFIX + parameter, 1f);
    }

    public void SetVolume(string parameter, float volume)
    {
        volume = Mathf.Clamp01(volume);

        PlayerPrefs.SetFloat(VOLUME_PREFIX + parameter, volume);
        PlayerPrefs.Save();

        if (parameter == MasterVolume)
            ApplyMasterVolume();
        else
            ApplyVolume(parameter, volume);
    }

    private void ApplyVolume(string parameter, float volume)
    {
        if (mixer == null) return;

        // The mixer works in decibels: 1 -> 0 dB, 0 -> -80 dB (silent).
        float decibels = volume > 0.0001f ? Mathf.Log10(volume) * 20f : -80f;
        mixer.SetFloat(parameter, decibels);
    }

    public void PlayClick()
    {
        PlayUI("Click", clickSound, clickVolume);
    }

    public void PlayBack()
    {
        // Fall back to the click sound if no back sound is assigned.
        if (backSound == null)
            Debug.LogWarning("[AudioManager] Back Sound not assigned, playing Click Sound instead.");
        if (backSound != null)
            PlayUI("Back", backSound, backVolume);
        else
            PlayUI("Back", clickSound, clickVolume);
    }

    public void PlayBag()
    {
        PlayUI("Bag", bagSound, bagVolume);
    }

    public void PlayTab()
    {
        PlayUI("Tab", tabSound, tabVolume);
    }

    private void PlayUI(string soundName, AudioClip clip, float volume)
    {
        Debug.Log($"[AudioManager] Play {soundName}: {(clip != null ? clip.name : "<no clip>")}");

        if (uiSource == null || clip == null) return;

        uiSource.PlayOneShot(clip, volume);
    }
}
