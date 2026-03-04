using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class PauseSettingUI : BasePopup
{
    [Header("UI References")]
    [SerializeField] private Text titleText;
    [SerializeField] private GameObject settingButtonGroup;
    [SerializeField] private GameObject pauseButtonGroup;
    [SerializeField] private Button privacyBtn;
    [SerializeField] private Button contactBtn; // Resume button in SettingButtonGroup
    [SerializeField] private Button resumeBtn; // Resume button in PauseButtonGroup
    [SerializeField] private Button quitGameBtn;
    [SerializeField] private Button closeBtn;

    [Header("Toggle Buttons")]
    [SerializeField] private Button musicButton;
    [SerializeField] private Button soundButton;
    [SerializeField] private Button vibrationButton;

    // Toggle state references
    [SerializeField] private GameObject musicOn;
    [SerializeField] private GameObject musicOff;
    [SerializeField] private GameObject soundOn;
    [SerializeField] private GameObject soundOff;
    [SerializeField] private GameObject vibrationOn;
    [SerializeField] private GameObject vibrationOff;

    private bool isPauseMode = false;

    protected override void Awake()
    {
        base.Awake();
        AutoAssignReferences();
        SetupButtonListeners();
    }

    /// <summary>
    /// Automatically assign UI references by searching in children
    /// </summary>
    private void AutoAssignReferences()
    {
        Transform contentTransform = transform.Find("Content");
        if (contentTransform == null) return;

        Transform boardTransform = contentTransform.Find("Board");
        if (boardTransform == null) return;

        // Find titleText in Content/Board/Top/titleText
        if (titleText == null)
        {
            Transform topTransform = boardTransform.Find("Top");
            if (topTransform != null)
            {
                Transform titleTextTransform = topTransform.Find("titleText");
                if (titleTextTransform != null)
                {
                    titleText = titleTextTransform.GetComponent<Text>();
                }
            }
        }

        // Find SettingButtonGroup in Content/Board/SettingButtonGroup
        if (settingButtonGroup == null)
        {
            Transform settingButtonGroupTransform = boardTransform.Find("SettingButtonGroup");
            if (settingButtonGroupTransform != null)
            {
                settingButtonGroup = settingButtonGroupTransform.gameObject;
            }
        }

        // Find PauseButtonGroup in Content/Board/PauseButtonGroup
        if (pauseButtonGroup == null)
        {
            Transform pauseButtonGroupTransform = boardTransform.Find("PauseButtonGroup");
            if (pauseButtonGroupTransform != null)
            {
                pauseButtonGroup = pauseButtonGroupTransform.gameObject;
            }
        }

        // Find Privacy button in Content/Board/SettingButtonGroup/Privacy
        if (privacyBtn == null && settingButtonGroup != null)
        {
            Transform privacyTransform = settingButtonGroup.transform.Find("Privacy");
            if (privacyTransform != null)
            {
                privacyBtn = privacyTransform.GetComponent<Button>();
            }
        }

        // Find Setting Resume button in Content/Board/SettingButtonGroup/Resume
        if (contactBtn == null && settingButtonGroup != null)
        {
            Transform contactBtnTransform = settingButtonGroup.transform.Find("Resume");
            if (contactBtnTransform != null)
            {
                contactBtn = contactBtnTransform.GetComponent<Button>();
            }
        }

        // Find Pause Resume button in Content/Board/PauseButtonGroup/Resume
        if (resumeBtn == null && pauseButtonGroup != null)
        {
            Transform resumeBtnTransform = pauseButtonGroup.transform.Find("Resume");
            if (resumeBtnTransform != null)
            {
                resumeBtn = resumeBtnTransform.GetComponent<Button>();
            }
        }

        // Find QuitGame button in Content/Board/PauseButtonGroup/QuitGame
        if (quitGameBtn == null && pauseButtonGroup != null)
        {
            Transform quitGameTransform = pauseButtonGroup.transform.Find("QuitGame");
            if (quitGameTransform != null)
            {
                quitGameBtn = quitGameTransform.GetComponent<Button>();
            }
        }

        // Find Close button in Content/Board/Close
        if (closeBtn == null)
        {
            Transform closeTransform = boardTransform.Find("Close");
            if (closeTransform != null)
            {
                closeBtn = closeTransform.GetComponent<Button>();
            }
        }

        // Find ToggleButtons in Content/Board/ToggleButtons
        Transform toggleButtonsTransform = boardTransform.Find("ToggleButtons");
        if (toggleButtonsTransform != null)
        {
            // Find Music toggle
            if (musicButton == null)
            {
                Transform musicTransform = toggleButtonsTransform.Find("Music");
                if (musicTransform != null)
                {
                    musicButton = musicTransform.GetComponent<Button>();
                    Transform onTransform = musicTransform.Find("On");
                    Transform offTransform = musicTransform.Find("Off");
                    if (onTransform != null) musicOn = onTransform.gameObject;
                    if (offTransform != null) musicOff = offTransform.gameObject;
                }
            }

            // Find Sound toggle
            if (soundButton == null)
            {
                Transform soundTransform = toggleButtonsTransform.Find("Sound");
                if (soundTransform != null)
                {
                    soundButton = soundTransform.GetComponent<Button>();
                    Transform onTransform = soundTransform.Find("On");
                    Transform offTransform = soundTransform.Find("Off");
                    if (onTransform != null) soundOn = onTransform.gameObject;
                    if (offTransform != null) soundOff = offTransform.gameObject;
                }
            }

            // Find Vibration toggle
            if (vibrationButton == null)
            {
                Transform vibrationTransform = toggleButtonsTransform.Find("Vibration");
                if (vibrationTransform != null)
                {
                    vibrationButton = vibrationTransform.GetComponent<Button>();
                    Transform onTransform = vibrationTransform.Find("On");
                    Transform offTransform = vibrationTransform.Find("Off");
                    if (onTransform != null) vibrationOn = onTransform.gameObject;
                    if (offTransform != null) vibrationOff = offTransform.gameObject;
                }
            }
        }
    }

    /// <summary>
    /// Register this panel to UIManager
    /// </summary>
    private void Start()
    {
        RegisterToUIManager();
    }

    private void RegisterToUIManager()
    {
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.SetPauseSettingUI(this);
        }
        else
        {
            Debug.LogWarning("UIManager not found in scene. PauseSettingUI will not be registered.");
        }
    }

    /// <summary>
    /// Initialize PauseSettingUI in either Pause or Setting mode
    /// </summary>
    /// <param name="isPause">true for Pause mode, false for Setting mode</param>
    public void Init(bool isPause)
    {
        isPauseMode = isPause;

        // Update title text
        if (titleText != null)
        {
            titleText.text = isPause ? "Pause" : "Settings";
        }

        // Show/hide button groups based on mode
        if (settingButtonGroup != null)
        {
            settingButtonGroup.SetActive(!isPause);
        }
        if (pauseButtonGroup != null)
        {
            pauseButtonGroup.SetActive(isPause);
        }

        // If pause mode, pause the timer
        if (isPause)
        {
            if (GameManager.Instance != null && GameManager.Instance.GetUIManager() != null && GameManager.Instance.GetUIManager().GameUI != null)
            {
                GameManager.Instance.GetUIManager().GameUI.StopTimer();
                Debug.Log("Timer paused in Pause mode");
            }
        }

        // Load and update toggle states
        UpdateToggleStates();
    }

    /// <summary>
    /// Setup button click listeners
    /// </summary>
    private void SetupButtonListeners()
    {
        if (privacyBtn != null)
        {
            privacyBtn.onClick.RemoveAllListeners();
            privacyBtn.onClick.AddListener(OnPrivacyButtonClicked);
        }

        if (contactBtn != null)
        {
            contactBtn.onClick.RemoveAllListeners();
            contactBtn.onClick.AddListener(OnContactButtonClicked);
        }

        if (resumeBtn != null)
        {
            resumeBtn.onClick.RemoveAllListeners();
            resumeBtn.onClick.AddListener(OnPauseResumeButtonClicked);
        }

        if (quitGameBtn != null)
        {
            quitGameBtn.onClick.RemoveAllListeners();
            quitGameBtn.onClick.AddListener(OnQuitGameButtonClicked);
        }

        if (closeBtn != null)
        {
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(OnCloseButtonClicked);
        }

        // Setup toggle button listeners
        if (musicButton != null)
        {
            musicButton.onClick.RemoveAllListeners();
            musicButton.onClick.AddListener(OnMusicToggleClicked);
        }

        if (soundButton != null)
        {
            soundButton.onClick.RemoveAllListeners();
            soundButton.onClick.AddListener(OnSoundToggleClicked);
        }

        if (vibrationButton != null)
        {
            vibrationButton.onClick.RemoveAllListeners();
            vibrationButton.onClick.AddListener(OnVibrationToggleClicked);
        }
    }

    private void OnContactButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        Application.OpenURL("https://bigtech.dad/contact-us/");
    }

    /// <summary>
    /// Handle Privacy button click
    /// </summary>
    private void OnPrivacyButtonClicked()
    {
        Debug.Log("Privacy button clicked");
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        Application.OpenURL("https://bigtech.dad/privacy-policy");
        // TODO: Implement privacy policy/open URL logic
    }

    /// <summary>
    /// Handle Pause Resume button click - resume game and timer
    /// </summary>
    private void OnPauseResumeButtonClicked()
    {
        // Resume timer
        if (GameManager.Instance != null && GameManager.Instance.GetUIManager() != null && GameManager.Instance.GetUIManager().GameUI != null)
        {
            GameManager.Instance.GetUIManager().GameUI.ResumeTimer();
            Debug.Log("Timer resumed from Pause mode");
        }

        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);

        // Hide popup with callback to set state after animation completes
        HideWithCallback(() =>
        {
            // Set state back to Play after hide animation completes
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetState(GameState.Play);
            }
        });
    }

    /// <summary>
    /// Hide popup with callback when animation completes
    /// </summary>
    private void HideWithCallback(System.Action onComplete)
    {
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
            canvasGroup.DOFade(0f, popupDuration).SetEase(fadeEase);
        }

        if (rectTransform != null)
        {
            rectTransform.DOScale(Vector3.zero, popupScale).SetEase(Ease.Linear)
                .OnComplete(() =>
                {
                    onComplete?.Invoke();
                });
        }
        else
        {
            // If no rectTransform, use canvasGroup fade completion
            if (canvasGroup != null)
            {
                canvasGroup.DOFade(0f, popupDuration).SetEase(fadeEase)
                    .OnComplete(() =>
                    {
                        onComplete?.Invoke();
                    });
            }
            else
            {
                // No animation, call immediately
                onComplete?.Invoke();
            }
        }
    }

    /// <summary>
    /// Handle QuitGame button click - return to home
    /// </summary>
    private void OnQuitGameButtonClicked()
    {
        if (GameManager.Instance == null) return;
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        // Clean board
        GameManager.Instance.GetBoardManager()?.ClearBoard();

        // Hide GameUI and PauseSettingUI
        GameManager.Instance.GetUIManager()?.GameUI?.Hide();
        Hide();

        // Show HomeUI and CoinUI
        GameManager.Instance.GetUIManager()?.HomeUI?.Init();
        GameManager.Instance.GetUIManager()?.HomeUI?.Show();
        GameManager.Instance.GetUIManager()?.CoinUI?.Init();
        GameManager.Instance.GetUIManager()?.CoinUI?.Show();

        // Set state to Home
        GameManager.Instance.SetState(GameState.Home);
    }

    /// <summary>
    /// Handle Close button click
    /// </summary>
    private void OnCloseButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (isPauseMode)
        {
            // In pause mode, resume timer and game
            OnPauseResumeButtonClicked();
        }
        else
        {
            // In setting mode, just close
            Hide();
        }
    }

    /// <summary>
    /// Handle Music toggle click
    /// </summary>
    private void OnMusicToggleClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);

        // Toggle music through SoundManager
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.ToggleMusic();
            bool newState = SoundManager.Instance.IsMusicEnabled();
            UpdateMusicToggle(newState);
            Debug.Log($"Music toggled: {newState}");
        }
    }

    /// <summary>
    /// Handle Sound toggle click
    /// </summary>
    private void OnSoundToggleClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);

        // Toggle sound through SoundManager
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.ToggleSound();
            bool newState = SoundManager.Instance.IsSFXEnabled();
            UpdateSoundToggle(newState);
            Debug.Log($"Sound toggled: {newState}");
        }
    }

    /// <summary>
    /// Handle Vibration toggle click
    /// </summary>
    private void OnVibrationToggleClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);

        // Toggle vibration through SoundManager
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.ToggleVibration();
            bool newState = SoundManager.Instance.IsVibrationEnabled();
            UpdateVibrationToggle(newState);
            Debug.Log($"Vibration toggled: {newState}");
        }
    }

    /// <summary>
    /// Update all toggle states from SoundManager and PlayerPrefs
    /// </summary>
    private void UpdateToggleStates()
    {
        // Load states from SoundManager (for music and sound)
        bool musicState = SoundManager.Instance != null ? SoundManager.Instance.IsMusicEnabled() : PlayerPrefs.GetInt("MusicEnabled", 1) == 1;
        bool soundState = SoundManager.Instance != null ? SoundManager.Instance.IsSFXEnabled() : PlayerPrefs.GetInt("SFXEnabled", 1) == 1;

        // Vibration is not managed by SoundManager, use PlayerPrefs directly
        bool vibrationState = PlayerPrefs.GetInt("VibrationEnabled", 1) == 1;

        UpdateMusicToggle(musicState);
        UpdateSoundToggle(soundState);
        UpdateVibrationToggle(vibrationState);
    }

    /// <summary>
    /// Update Music toggle visual state and sync with SoundManager
    /// </summary>
    private void UpdateMusicToggle(bool isOn)
    {
        // Update UI visual state
        if (musicOn != null) musicOn.SetActive(isOn);
        if (musicOff != null) musicOff.SetActive(!isOn);

        // Sync with SoundManager
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetMusicEnabled(isOn);
        }
    }

    /// <summary>
    /// Update Sound toggle visual state and sync with SoundManager
    /// </summary>
    private void UpdateSoundToggle(bool isOn)
    {
        // Update UI visual state
        if (soundOn != null) soundOn.SetActive(isOn);
        if (soundOff != null) soundOff.SetActive(!isOn);

        // Sync with SoundManager
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetSFXEnabled(isOn);
        }
    }

    /// <summary>
    /// Update Vibration toggle visual state and sync with SoundManager
    /// </summary>
    private void UpdateVibrationToggle(bool isOn)
    {
        // Update UI visual state
        if (vibrationOn != null) vibrationOn.SetActive(isOn);
        if (vibrationOff != null) vibrationOff.SetActive(!isOn);

        // Sync with SoundManager
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.SetVibrationEnabled(isOn);
        }
    }

    // Public getters
    public bool IsPauseMode => isPauseMode;
    public Button PrivacyBtn => privacyBtn;
    public Button ContactBtn => contactBtn;
    public Button ResumeBtn => resumeBtn;
    public Button QuitGameBtn => quitGameBtn;
    public Button CloseBtn => closeBtn;
}

