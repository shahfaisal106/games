using GoogleMobileAds.Api;
using UnityEngine;
using UnityEngine.UI;

public class WinUI : BasePanel
{
    [Header("UI References")]
    [SerializeField] private Button homeBtn;
    [SerializeField] private Button doubleBtn;
    [SerializeField] private Button nextBtn;
    [SerializeField] private Text currentLevelText;
    [SerializeField] private Text valueRewardText; // rewardText in Value
    [SerializeField] private Text rewardX2Text; // rewardX2Text in DoubleBtn
    [SerializeField] private Text nextButtonRewardText; // rewardText in NextBtn
    [SerializeField] private GameObject confettiVfx;

    [Header("Reward Settings")]
    [SerializeField] private int rewardCoin = 40; // Default reward coin amount

    protected override void Awake()
    {
        base.Awake();
        AutoAssignReferences();
    }

    /// <summary>
    /// Automatically assign UI references by searching in children
    /// </summary>
    private void AutoAssignReferences()
    {
        // Find HomeBtn in Top/HomeBtn
        if (homeBtn == null)
        {
            Transform topTransform = transform.Find("Top");
            if (topTransform != null)
            {
                Transform homeBtnTransform = topTransform.Find("HomeBtn");
                if (homeBtnTransform != null)
                {
                    homeBtn = homeBtnTransform.GetComponent<Button>();
                }
            }
        }

        Transform contentTransform = transform.Find("Content");
        if (contentTransform == null) return;

        // Find CurrentLevelText in Content/CurrentLevelText
        if (currentLevelText == null)
        {
            Transform currentLevelTextTransform = contentTransform.Find("CurrentLevelText");
            if (currentLevelTextTransform != null)
            {
                currentLevelText = currentLevelTextTransform.GetComponent<Text>();
            }
        }

        // Find rewardText in Content/GameObject/Value/rewardText
        if (valueRewardText == null)
        {
            Transform gameObjectTransform = contentTransform.Find("GameObject");
            if (gameObjectTransform != null)
            {
                Transform valueTransform = gameObjectTransform.Find("Value");
                if (valueTransform != null)
                {
                    Transform rewardTextTransform = valueTransform.Find("rewardText");
                    if (rewardTextTransform != null)
                    {
                        valueRewardText = rewardTextTransform.GetComponent<Text>();
                    }
                }
            }
        }

        // Find DoubleBtn and rewardX2Text in Content/GameObject/Button/DoubleBtn
        if (doubleBtn == null || rewardX2Text == null)
        {
            Transform gameObjectTransform = contentTransform.Find("GameObject");
            if (gameObjectTransform != null)
            {
                Transform buttonTransform = gameObjectTransform.Find("Button");
                if (buttonTransform != null)
                {
                    // Find DoubleBtn
                    if (doubleBtn == null)
                    {
                        Transform doubleBtnTransform = buttonTransform.Find("DoubleBtn");
                        if (doubleBtnTransform != null)
                        {
                            doubleBtn = doubleBtnTransform.GetComponent<Button>();
                        }
                    }

                    // Find rewardX2Text in DoubleBtn
                    if (rewardX2Text == null && doubleBtn != null)
                    {
                        Transform rewardX2TextTransform = doubleBtn.transform.Find("rewardX2Text");
                        if (rewardX2TextTransform != null)
                        {
                            rewardX2Text = rewardX2TextTransform.GetComponent<Text>();
                        }
                    }
                }
            }
        }

        // Find NextBtn and rewardText in Content/GameObject/Button/NextBtn
        if (nextBtn == null || nextButtonRewardText == null)
        {
            Transform gameObjectTransform = contentTransform.Find("GameObject");
            if (gameObjectTransform != null)
            {
                Transform buttonTransform = gameObjectTransform.Find("Button");
                if (buttonTransform != null)
                {
                    // Find NextBtn
                    if (nextBtn == null)
                    {
                        Transform nextBtnTransform = buttonTransform.Find("NextBtn");
                        if (nextBtnTransform != null)
                        {
                            nextBtn = nextBtnTransform.GetComponent<Button>();
                        }
                    }

                    // Find rewardText in NextBtn
                    if (nextButtonRewardText == null && nextBtn != null)
                    {
                        Transform rewardTextTransform = nextBtn.transform.Find("rewardText");
                        if (rewardTextTransform != null)
                        {
                            nextButtonRewardText = rewardTextTransform.GetComponent<Text>();
                        }
                    }
                }
            }
        }

        // Find ConfettiVfx
        if (confettiVfx == null)
        {
            Transform confettiVfxTransform = transform.Find("ConfettiVfx");
            if (confettiVfxTransform != null)
            {
                confettiVfx = confettiVfxTransform.gameObject;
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
        // Find UIManager in the scene and register this panel
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.SetWinUI(this);
        }
        else
        {
            Debug.LogWarning("UIManager not found in scene. WinUI will not be registered.");
        }
    }

    /// <summary>
    /// Initialize WinUI - called when showing level complete
    /// </summary>
    public void Init()
    {
        UpdateCurrentLevelText();
        UpdateRewardTexts();
        SetupButtonListeners();

        // Increase current level and save
        if (GameManager.Instance != null)
        {
            int currentLevel = GameManager.Instance.GetCurrentLevel();
            GameManager.Instance.SetCurrentLevel(currentLevel + 1);
        }
    }

    /// <summary>
    /// Setup button click listeners
    /// </summary>
    private void SetupButtonListeners()
    {
        // Setup HomeBtn
        if (homeBtn != null)
        {
            homeBtn.onClick.RemoveAllListeners();
            homeBtn.onClick.AddListener(OnHomeButtonClicked);
        }

        // Setup NextBtn
        if (nextBtn != null)
        {
            nextBtn.onClick.RemoveAllListeners();
            nextBtn.onClick.AddListener(OnNextButtonClicked);
        }

        // Setup DoubleBtn
        if (doubleBtn != null)
        {
            doubleBtn.onClick.RemoveAllListeners();
            doubleBtn.onClick.AddListener(OnDoubleButtonClicked);
        }
    }

    /// <summary>
    /// Set interactable state for all action buttons
    /// </summary>
    /// <param name="interactable">Interactable state</param>
    private void SetButtonsInteractable(bool interactable)
    {
        if (homeBtn != null)
        {
            homeBtn.interactable = interactable;
        }
        if (doubleBtn != null)
        {
            doubleBtn.interactable = interactable;
        }
        if (nextBtn != null)
        {
            nextBtn.interactable = interactable;
        }
    }

    /// <summary>
    /// Handle HomeBtn click - return to home
    /// </summary>
    private void OnHomeButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot handle home button click.");
            return;
        }

        // Clean board (snakes and dots)
        BoardManager boardManager = GameManager.Instance.GetBoardManager();
        if (boardManager != null)
        {
            boardManager.ClearBoard();
        }

        // Hide GameUI
        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.Hide();
        }

        // Hide WinUI
        if (uiManager != null && uiManager.WinUI != null)
        {
            uiManager.WinUI.Hide();
        }

        // Show HomeUI
        if (uiManager != null && uiManager.HomeUI != null)
        {
            uiManager.HomeUI.Init();
            uiManager.HomeUI.Show();
        }

        // Change state to Home
        GameManager.Instance.SetState(GameState.Home);
    }

    /// <summary>
    /// Handle NextBtn click - receive coin with effect and go to next level
    /// </summary>
    private void OnNextButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot handle next button click.");
            return;
        }

        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager == null || uiManager.CoinUI == null)
        {
            Debug.LogWarning("UIManager or CoinUI is null. Cannot play coin effect.");
            return;
        }

        // Disable buttons to prevent spam clicking
        SetButtonsInteractable(false);

        // Show CoinUI if hidden
        if (!uiManager.CoinUI.gameObject.activeSelf)
        {
            uiManager.CoinUI.Show();
        }

        // Add coin with effect, move all logic to onComplete
        uiManager.CoinUI.AddCoinWithEffect(rewardCoin, () =>
        {
            // Clean board (snakes and dots)
            BoardManager boardManager = GameManager.Instance.GetBoardManager();
            if (boardManager != null)
            {
                boardManager.ClearBoard();
            }

            // Hide GameUI
            if (uiManager != null && uiManager.GameUI != null)
            {
                uiManager.GameUI.Hide();
            }

            // Hide WinUI
            if (uiManager != null && uiManager.WinUI != null)
            {
                uiManager.WinUI.Hide();
            }

            // Refresh GameUI for new level
            if (uiManager != null && uiManager.GameUI != null)
            {
                uiManager.GameUI.Show();
                if (boardManager != null)
                {
                    boardManager.Init();
                }
                uiManager.GameUI.Init();
            }
            if (uiManager != null && uiManager.CoinUI != null)
            {
                uiManager.CoinUI.Hide();
            }

            // Change state to Play
            GameManager.Instance.SetState(GameState.Play);

            // Re-enable buttons for next time
            SetButtonsInteractable(true);
        });
    }

    /// <summary>
    /// Handle DoubleBtn click - receive coin x2 and go to next level
    /// </summary>
    private void OnDoubleButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        WatchAds();
    }

    /// <summary>
    /// Update CurrentLevelText with current level from GameManager
    /// </summary>
    private void UpdateCurrentLevelText()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot update current level text.");
            return;
        }

        int currentLevel = GameManager.Instance.GetCurrentLevel();
        if (currentLevelText != null)
        {
            currentLevelText.text = "Level " + currentLevel.ToString();
        }
    }

    /// <summary>
    /// Update reward texts with reward coin amount
    /// </summary>
    private void UpdateRewardTexts()
    {
        // Update valueRewardText (default reward)
        if (valueRewardText != null)
        {
            valueRewardText.text = rewardCoin.ToString();
        }

        // Update rewardX2Text (double reward)
        if (rewardX2Text != null)
        {
            rewardX2Text.text = (rewardCoin * 2).ToString();
        }

        // Update nextButtonRewardText (default reward)
        if (nextButtonRewardText != null)
        {
            nextButtonRewardText.text = rewardCoin.ToString();
        }
    }

    /// <summary>
    /// Play confetti VFX effect
    /// </summary>
    public void PlayConfettiVfx()
    {
        if (confettiVfx != null)
        {
            confettiVfx.SetActive(true);

            // Try to get ParticleSystem and play it
            ParticleSystem particleSystem = confettiVfx.GetComponent<ParticleSystem>();
            if (particleSystem != null)
            {
                particleSystem.Play();
            }

            // Try to get all ParticleSystem components in children
            ParticleSystem[] particleSystems = confettiVfx.GetComponentsInChildren<ParticleSystem>();
            foreach (ParticleSystem ps in particleSystems)
            {
                if (ps != null)
                {
                    ps.Play();
                }
            }

            Debug.Log("Confetti VFX played");
        }
        else
        {
            Debug.LogWarning("ConfettiVfx is null. Cannot play confetti effect.");
        }
    }

    public void WatchAds()
    {
        if (AdsControl.Instance.rewardedAd != null)
        {
            if (AdsControl.Instance.rewardedAd.CanShowAd())
            {
                AdsControl.Instance.ShowRewardAd(EarnReward);
            }
        }
    }

    public void EarnReward(Reward reward)
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot handle double button click.");
            return;
        }

        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager == null || uiManager.CoinUI == null)
        {
            Debug.LogWarning("UIManager or CoinUI is null. Cannot play coin effect.");
            return;
        }

        // Disable buttons to prevent spam clicking
        SetButtonsInteractable(false);

        // Show CoinUI if hidden
        if (!uiManager.CoinUI.gameObject.activeSelf)
        {
            uiManager.CoinUI.Show();
        }

        // Add coin x2 with effect, move all logic to onComplete
        uiManager.CoinUI.AddCoinWithEffect(rewardCoin * 2, () =>
        {
            // Clean board (snakes and dots)
            BoardManager boardManager = GameManager.Instance.GetBoardManager();
            if (boardManager != null)
            {
                boardManager.ClearBoard();
            }

            // Hide GameUI
            if (uiManager != null && uiManager.GameUI != null)
            {
                uiManager.GameUI.Hide();
            }

            // Hide WinUI
            if (uiManager != null && uiManager.WinUI != null)
            {
                uiManager.WinUI.Hide();
            }

            // Refresh GameUI for new level
            if (uiManager != null && uiManager.GameUI != null)
            {
                uiManager.GameUI.Show();
                if (boardManager != null)
                {
                    boardManager.Init();
                }
                uiManager.GameUI.Init();
            }
            if (uiManager != null && uiManager.CoinUI != null)
            {
                uiManager.CoinUI.Hide();
            }

            // Change state to Play
            GameManager.Instance.SetState(GameState.Play);

            // Re-enable buttons for next time
            SetButtonsInteractable(true);
        });
    }

    // Public getters for UI components
    public Button HomeBtn => homeBtn;
    public Button DoubleBtn => doubleBtn;
    public Button NextBtn => nextBtn;
    public Text CurrentLevelText => currentLevelText;
    public Text ValueRewardText => valueRewardText;
    public Text RewardX2Text => rewardX2Text;
    public Text NextButtonRewardText => nextButtonRewardText;
    public GameObject ConfettiVfx => confettiVfx;
}

