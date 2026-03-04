using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using GoogleMobileAds.Api;

public class MoreHintUI : BasePopup
{
    [Header("UI References")]
    [SerializeField] private Button adBtn; // Ad button in Button/Ad
    [SerializeField] private Button coinBtn; // Coin button in Button/Coin
    [SerializeField] private Button closeBtn; // Close button in Board/Close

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

        // Find AdBtn and CoinBtn in Content/Board/Button
        Transform buttonTransform = boardTransform.Find("Button");
        if (buttonTransform != null)
        {
            // Find AdBtn
            if (adBtn == null)
            {
                Transform adBtnTransform = buttonTransform.Find("Ad");
                if (adBtnTransform != null)
                {
                    adBtn = adBtnTransform.GetComponent<Button>();
                }
            }

            // Find CoinBtn
            if (coinBtn == null)
            {
                Transform coinBtnTransform = buttonTransform.Find("Coin");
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

    public override void Show()
    {
        base.Show();
        GameManager.Instance.uiManager.CoinUI.Show();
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
            uiManager.SetMoreHintUI(this);
        }
        else
        {
            Debug.LogWarning("UIManager not found in scene. MoreHintUI will not be registered.");
        }
    }

    /// <summary>
    /// Setup button click listeners
    /// </summary>
    private void SetupButtonListeners()
    {
        if (adBtn != null)
        {
            adBtn.onClick.RemoveAllListeners();
            adBtn.onClick.AddListener(OnAdButtonClicked);
        }

        if (coinBtn != null)
        {
            coinBtn.onClick.RemoveAllListeners();
            coinBtn.onClick.AddListener(OnCoinButtonClicked);
        }

        if (closeBtn != null)
        {
            closeBtn.onClick.RemoveAllListeners();
            closeBtn.onClick.AddListener(OnCloseButtonClicked);
        }
    }

    /// <summary>
    /// Handle Ad button click - add 1 hint for free
    /// </summary>
    private void OnAdButtonClicked()
    {
        Debug.Log("MoreHintUI Ad button clicked!");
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
        if (GameManager.Instance != null)
        {
            SoundManager.Instance.PlaySFX( SoundManager.Instance.getRewardClip);
            // TODO: Implement actual ad watching logic here
            Debug.Log("Simulating ad watch and adding 1 hint.");

            // Add 1 hint for free
            GameManager.Instance.AddHint(1);

            // Update hint display in GameUI
            UIManager uiManager = GameManager.Instance.GetUIManager();
            if (uiManager != null && uiManager.GameUI != null)
            {
                uiManager.GameUI.RefreshHint();
            }

            // Hide popup with callback to resume game after animation completes
            HideWithCallback(() =>
            {
                ResumeGame();
            });
        }
    }

    /// <summary>
    /// Handle Coin button click - subtract 300 coins and add 3 hints
    /// </summary>
    private void OnCoinButtonClicked()
    {
        Debug.Log("MoreHintUI Coin button clicked!");
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance != null)
        {
            // Check if player has enough coins
            if (GameManager.Instance.GetCoin() >= 300)
            {
                // Subtract 300 coins
                GameManager.Instance.AddCoin(-300);

                // Add 3 hints
                GameManager.Instance.AddHint(3);

                // Update hint display in GameUI
                UIManager uiManager = GameManager.Instance.GetUIManager();
                if (uiManager != null && uiManager.GameUI != null)
                {
                    uiManager.GameUI.RefreshHint();
                }

                // Update coin UI
                if (uiManager != null && uiManager.CoinUI != null)
                {
                    uiManager.CoinUI.UpdateCoinValueText();
                }

                // Hide popup with callback to resume game after animation completes
                HideWithCallback(() =>
                {
                    ResumeGame();
                });
                Debug.Log("Hints added using coins.");
            }
            else
            {
                Debug.Log("Not enough coins to buy hints!");
                // Optionally, show a "not enough coins" message
                GameManager.Instance.uiManager.ToastUI.Show("Not enough coins to buy hints!");
            }
        }
    }

    /// <summary>
    /// Handle Close button click - close popup and resume game
    /// </summary>
    private void OnCloseButtonClicked()
    {
        Debug.Log("MoreHintUI Close button clicked!");
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        // Hide popup with callback to resume game after animation completes
        HideWithCallback(() =>
        {
            ResumeGame();
        });
    }

    /// <summary>
    /// Resume game: resume timer and set state back to Play
    /// </summary>
    private void ResumeGame()
    {
        if (GameManager.Instance == null) return;

        // Resume timer
        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.ResumeTimer();
        }

        // Set state back to Play
        GameManager.Instance.SetState(GameState.Play);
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

