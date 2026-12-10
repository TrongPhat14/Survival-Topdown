using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class SettingsController : MonoBehaviour
{
    private const string MusicVolumeKey = "Settings.MusicVolume";
    private const string SoundVolumeKey = "Settings.SoundVolume";

    [Header("UI References")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private Image settingsIcon;
    [SerializeField] private Image closeIcon;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider soundSlider;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button mainMenuButton;

    [Header("Main Menu")]
    [SerializeField] private UnityEvent onMainMenuRequested = new UnityEvent();

    private MusicManager musicManager;
    private SoundManager soundManager;
    private PauseController pauseController;
    private bool settingsOpen;

    private void Awake()
    {
        musicManager = MusicManager.Instance;
        soundManager = SoundManager.Instance;

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        AddButtonListener(settingsIcon, OpenSettings);
        AddButtonListener(closeIcon, CloseSettings);

        if (resumeButton != null)
        {
            resumeButton.onClick.AddListener(CloseSettings);
        }

        if (mainMenuButton != null)
        {
            mainMenuButton.onClick.AddListener(HandleMainMenuClicked);
        }

        if (musicSlider != null)
        {
            musicSlider.onValueChanged.AddListener(HandleMusicVolumeChanged);
        }

        if (soundSlider != null)
        {
            soundSlider.onValueChanged.AddListener(HandleSoundVolumeChanged);
        }
    }

    private void Start()
    {
        // Resolve managers here too, in case their Awake ran after this component.
        musicManager ??= MusicManager.Instance;
        soundManager ??= SoundManager.Instance;

        float musicVolume = PlayerPrefs.GetFloat(
            MusicVolumeKey,
            musicManager != null ? musicManager.Volume : 1f);
        float soundVolume = PlayerPrefs.GetFloat(
            SoundVolumeKey,
            soundManager != null ? soundManager.MasterVolume : 1f);

        if (musicSlider != null)
        {
            musicSlider.SetValueWithoutNotify(musicVolume);
            musicManager?.SetVolume(musicVolume);
        }

        if (soundSlider != null)
        {
            soundSlider.SetValueWithoutNotify(soundVolume);
            soundManager?.SetMasterVolume(soundVolume);
        }
    }

    private void OnDisable()
    {
        CloseSettings();
    }

    private void OnDestroy()
    {
        if (settingsIcon != null)
        {
            Button button = settingsIcon.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveListener(OpenSettings);
            }
        }

        if (closeIcon != null)
        {
            Button button = closeIcon.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.RemoveListener(CloseSettings);
            }
        }

        resumeButton?.onClick.RemoveListener(CloseSettings);
        mainMenuButton?.onClick.RemoveListener(HandleMainMenuClicked);
        musicSlider?.onValueChanged.RemoveListener(HandleMusicVolumeChanged);
        soundSlider?.onValueChanged.RemoveListener(HandleSoundVolumeChanged);
    }

    public void OpenSettings()
    {
        if (!isActiveAndEnabled || settingsOpen || settingsPanel == null)
        {
            return;
        }

        pauseController = PauseController.Instance;
        if (pauseController == null)
        {
            Debug.LogError("Settings requires a PauseController in the scene.", this);
            return;
        }

        settingsOpen = true;
        pauseController.RequestPause(this);
        settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (!settingsOpen)
        {
            return;
        }

        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        settingsOpen = false;
        if (pauseController != null)
        {
            pauseController.ReleasePause(this);
        }
        pauseController = null;
    }

    private void HandleMusicVolumeChanged(float value)
    {
        musicManager ??= MusicManager.Instance;
        musicManager?.SetVolume(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, value);
    }

    private void HandleSoundVolumeChanged(float value)
    {
        soundManager ??= SoundManager.Instance;
        soundManager?.SetMasterVolume(value);
        PlayerPrefs.SetFloat(SoundVolumeKey, value);
    }

    private void HandleMainMenuClicked()
    {
        if (onMainMenuRequested == null || onMainMenuRequested.GetPersistentEventCount() == 0)
        {
            Debug.LogWarning(
                "Main Menu has no action assigned. Add a listener to On Main Menu Requested in the Inspector.",
                this);
            return;
        }

        onMainMenuRequested.Invoke();
    }

    private static void AddButtonListener(Image target, UnityEngine.Events.UnityAction action)
    {
        if (target == null)
        {
            return;
        }

        Button button = target.GetComponent<Button>();
        if (button == null)
        {
            button = target.gameObject.AddComponent<Button>();
        }

        button.targetGraphic = target;
        button.onClick.AddListener(action);
    }
}
