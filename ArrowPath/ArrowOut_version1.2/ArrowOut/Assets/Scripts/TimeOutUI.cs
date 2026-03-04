using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using GoogleMobileAds.Api;

public class TimeOutUI : BasePopup
{
    [Header("UI References")]
    [SerializeField] private Button adBtn;
    [SerializeField] private Button coinBtn;
    [SerializeField] private Button closeBtn; // Close button

    protected override void Awake()
    {
        base.Awake();
        AutoAssignReferences();
        SetupButtonListeners();
    }

    /// <summary>
    /// Setup button click listeners
    /// </summary>
    private void SetupButtonListeners()
    {
        // Setup CoinBtn
        if (coinBtn != null)
        {
            coinBtn.onClick.RemoveAllListeners();
            coinBtn.onClick.AddListener(OnCoinButtonClicked);
        }

        // Setup AdBtn
        if (adBtn != null)
        {
            adBtn.onClick.RemoveAllListeners();
            adBtn.onClick.AddListener(OnAdButtonClicked);
        }

        // Setup CloseBtn
        if (closeBtn != null)
        {
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(OnCloseButtonClicked);
        }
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

        // Find AdBtn in Content/Board/Button/AdBtn
        if (adBtn == null)
        {
            Transform buttonTransform = boardTransform.Find("Button");
            if (buttonTransform != null)
            {
                Transform adBtnTransform = buttonTransform.Find("AdBtn");
                if (adBtnTransform != null)
                {
                    adBtn = adBtnTransform.GetComponent<Button>();
                }
            }
        }

        // Find CoinBtn in Content/Board/Button/CoinBtn
        if (coinBtn == null)
        {
            Transform buttonTransform = boardTransform.Find("Button");
            if (buttonTransform != null)
            {
                Transform coinBtnTransform = buttonTransform.Find("CoinBtn");
                if (coinBtnTransform != null)
                {
                    coinBtn = coinBtnTransform.GetComponent<Button>();
                }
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
    }

    /// <summary>
    /// Register this panel to UIManager
    /// </summary>
    private void Start()
    {
        RegisterToUIManager();
    }


    public override void Show()
    {
        base.Show();
        GameManager.Instance.uiManager.CoinUI.Show();
    }

    private void RegisterToUIManager()
    {
        // Find UIManager in the scene and register this panel
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.SetTimeOutUI(this);
        }
        else
        {
            Debug.LogWarning("UIManager not found in scene. TimeOutUI will not be registered.");
        }
    }

    /// <summary>
    /// Handle CoinBtn click - subtract 300 coin, add 45s to timer, resume game
    /// </summary>
    private void OnCoinButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot handle coin button click.");
            return;
        }

        // Check if player has enough coin
        int currentCoin = GameManager.Instance.GetCoin();
        if (currentCoin < 300)
        {
            Debug.LogWarning("Not enough coin! Need 300 coins.");
            GameManager.Instance.uiManager.ToastUI.Show("Not enough coins to add time!");
            return;
        }

        // Subtract 300 coin
        GameManager.Instance.AddCoin(-300);

        // Add 45 seconds to timer
        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.AddTime(45);
        }

        // Resume timer
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.ResumeTimer();
        }

        // Update coin UI
        if (uiManager != null && uiManager.CoinUI != null)
        {
            uiManager.CoinUI.UpdateCoinValueText();
        }

        // Hide TimeOutUI with callback to set state after animation completes
        HideWithCallback(() =>
        {
            // Change state to Play
            GameManager.Instance.SetState(GameState.Play);
        });
    }

    /// <summary>
    /// Handle AdBtn click - add 15s to timer, resume game
    /// </summary>
    private void OnAdButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        WatchAds();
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
        SoundManager.Instance.PlaySFX(SoundManager.Instance.getRewardClip);
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot handle ad button click.");
            return;
        }

        // Add 15 seconds to timer
        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.AddTime(15);
        }

        // Resume timer
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.ResumeTimer();
        }

        // Hide TimeOutUI with callback to set state after animation completes
        HideWithCallback(() =>
        {
            // Change state to Play
            GameManager.Instance.SetState(GameState.Play);
        });
    }

    /// <summary>
    /// Handle CloseBtn click - show LevelFailUI in TimeOut mode
    /// </summary>
    private void OnCloseButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot handle close button click.");
            return;
        }

        // Hide TimeOutUI with callback to set state and show LevelFailUI after animation completes
        HideWithCallback(() =>
        {
            // Change state to GameOver
            GameManager.Instance.SetState(GameState.GameOver);

            // Show LevelFailUI in TimeOut mode
            UIManager uiManager = GameManager.Instance.GetUIManager();
            if (uiManager != null && uiManager.LevelFailUI != null)
            {
                SoundManager.Instance.PlaySFX(SoundManager.Instance.loseClip);
                uiManager.LevelFailUI.Init(true); // true = isOutOfTime
                uiManager.LevelFailUI.Show();
            }
            else
            {
                Debug.LogWarning("UIManager or LevelFailUI not found! Cannot show level fail UI.");
            }
        });
    }

    /// <summary>
    /// Hide popup with callback when animation completes
    /// </summary>
    private void HideWithCallback(System.Action onComplete)
    {
        GameManager.Instance.uiManager.CoinUI.Hide();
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

    // Public getters for UI components
    public Button AdBtn => adBtn;
    public Button CoinBtn => coinBtn;
    public Button CloseBtn => closeBtn;
}

