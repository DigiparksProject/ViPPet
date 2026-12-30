using UnityEngine.UIElements;

public class TabSettingsController
{
    private VisualElement root;

    public TabSettingsController(VisualElement root)
    {
        this.root = root;
        Initialize();
    }

    private void Initialize()
    {
        SetupSoundToggle();
        // The SFX slider drives both the SFX and UI groups.
        SetupVolumeSlider("SFXSlider", AudioManager.SFXVolume, AudioManager.UIVolume);
        SetupVolumeSlider("MusicSlider", AudioManager.MusicVolume);
        SetupVolumeSlider("AmbianceSlider", AudioManager.AmbianceVolume);
        SetupResetProgress();
        SetupReplayTutorial();
    }

    private void SetupReplayTutorial()
    {
        var replayButton = root.Q<Button>("ReplayTutorialButton");
        if (replayButton == null) return;

        replayButton.clicked += () => MainUIController.Instance?.ReplayTutorial();
    }

    private void SetupSoundToggle()
    {
        var onButton = root.Q<Button>("SoundOnButton");
        var offButton = root.Q<Button>("SoundOffButton");
        var sliders = root.Q<VisualElement>("SlidersContainer");
        if (onButton == null || offButton == null || AudioManager.Instance == null) return;

        void Refresh(bool on)
        {
            onButton.EnableInClassList("sound-toggle-btn--on", on);
            offButton.EnableInClassList("sound-toggle-btn--off", !on);
            sliders?.SetEnabled(on);
        }

        void SetSound(bool on)
        {
            AudioManager.Instance.SetSoundOn(on);
            Refresh(on);
        }

        onButton.clicked += () => SetSound(true);
        offButton.clicked += () => SetSound(false);

        Refresh(AudioManager.Instance.IsSoundOn());
    }

    private void SetupResetProgress()
    {
        var overlay = root.Q<VisualElement>("ResetConfirmOverlay");
        var settingsContent = root.Q<VisualElement>("settings-root");
        if (overlay == null) return;

        // Swap between the settings content and the confirm popup.
        void ShowConfirm(bool show)
        {
            overlay.EnableInClassList("closed", !show);
            settingsContent.EnableInClassList("closed", show);
        }

        root.Q<Button>("ResetProgressButton").clicked += () => ShowConfirm(true);
        root.Q<Button>("CancelResetButton").clicked += () => ShowConfirm(false);
        root.Q<Button>("ConfirmResetButton").clicked += () =>
        {
            ShowConfirm(false);

            // Wipe all saved data and start over from character creation.
            LoadAndSaveManager.Instance.ResetAll();
            SceneTransitionManager.Instance.OpenScene("CharacterCreation");
        };
    }

    // The slider shows the first parameter's volume and sets all of them.
    private void SetupVolumeSlider(string sliderName, params string[] mixerParameters)
    {
        var slider = root.Q<Slider>(sliderName);
        if (slider == null || AudioManager.Instance == null) return;

        // Optional "<sliderName>Value" label that shows the volume as 0-100.
        var valueLabel = root.Q<Label>(sliderName + "Value");

        // Show the saved volume without triggering the callback.
        slider.SetValueWithoutNotify(AudioManager.Instance.GetVolume(mixerParameters[0]));
        UpdateValueLabel(valueLabel, slider.value);

        slider.RegisterValueChangedCallback(evt =>
        {
            foreach (var parameter in mixerParameters)
                AudioManager.Instance.SetVolume(parameter, evt.newValue);
            UpdateValueLabel(valueLabel, evt.newValue);
        });
    }

    private static void UpdateValueLabel(Label label, float volume)
    {
        if (label == null) return;
        label.text = UnityEngine.Mathf.RoundToInt(volume * 100f).ToString();
    }
}
