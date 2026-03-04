using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using GoogleMobileAds.Api;

public class LifeOutUI : BasePopup
{
    [Header("UI References")]
    [SerializeField] private Button adBtn; // Ad button in Button/Ad
    [SerializeField] private Button coinBtn; // Coin button in Button/Coin
    [SerializeField] private Button closeBtn; // Close button in Board/Close
    [SerializeField] private GameObject heart; // Heart GameObject in Reason/Heart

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
                Transform adTransform = buttonTransform.Find("Ad");
                if (adTransform != null)
                {
                    adBtn = adTransform.GetComponent<Button>();
                }
            }

            // Find CoinBtn
            if (coinBtn == null)
            {
                Transform coinTransform = buttonTransform.Find("Coin");
                if (coinTransform != null)
                {
                    coinBtn = coinTransform.GetComponent<Button>();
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

        // Find Heart in Content/Board/Reason/Heart
        Transform reasonTransform = boardTransform.Find("Reason");
        if (reasonTransform != null)
        {
            Transform heartTransform = reasonTransform.Find("Heart");
            if (heartTransform != null)
            {
                heart = heartTransform.gameObject;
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
            uiManager.SetLifeOutUI(this);
        }
        else
        {
            Debug.LogWarning("UIManager not found in scene. LifeOutUI will not be registered.");
        }
    }

    /// <summary>
    /// Handle Ad button click: life + 1, hide LifeOutUI, set state to Play, resume timer
    /// </summary>
    private void OnAdButtonClicked()
    {
        Debug.Log("LifeOutUI Ad button clicked!");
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
            // TODO: Implement actual ad watching logic here
            Debug.Log("Simulating ad watch and adding 1 life.");
            SoundManager.Instance.PlaySFX(SoundManager.Instance.getRewardClip);
            UIManager uiManager = GameManager.Instance.GetUIManager();
            if (uiManager != null && uiManager.GameUI != null)
            {
                uiManager.GameUI.AddLife(1); // Add 1 life
                uiManager.GameUI.ResumeTimer(); // Resume timer
            }

            // Hide LifeOutUI with callback to set state after animation completes
            HideWithCallback(() =>
            {
                GameManager.Instance.SetState(GameState.Play); // Set state back to Play
            });
        }
    }

    /// <summary>
    /// Handle Coin button click: subtract 300 coins, life + 3, hide LifeOutUI, set state to Play, resume timer
    /// </summary>
    private void OnCoinButtonClicked()
    {
        Debug.Log("LifeOutUI Coin button clicked!");
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance != null)
        {
            // Check if player has enough coins
            if (GameManager.Instance.GetCoin() >= 300)
            {
                GameManager.Instance.AddCoin(-300); // Subtract coins

                UIManager uiManager = GameManager.Instance.GetUIManager();
                if (uiManager != null && uiManager.GameUI != null)
                {
                    uiManager.GameUI.AddLife(3); // Add 3 lives
                    uiManager.GameUI.ResumeTimer(); // Resume timer
                }

                // Hide LifeOutUI with callback to set state after animation completes
                HideWithCallback(() =>
                {
                    GameManager.Instance.SetState(GameState.Play); // Set state back to Play
                });
                Debug.Log("Lives added using coins.");
            }
            else
            {
                Debug.Log("Not enough coins to add lives!");
                // Optionally, show a "not enough coins" message
                GameManager.Instance.uiManager.ToastUI.Show("Not enough coins to add lives!");
            }
        }
    }

    /// <summary>
    /// Handle Close button click: set state to GameOver, hide LifeOutUI, show LevelFailUI
    /// </summary>
    private void OnCloseButtonClicked()
    {
        Debug.Log("LifeOutUI Close button clicked!");
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance != null)
        {
            // Hide LifeOutUI with callback to set state and show LevelFailUI after animation completes
            HideWithCallback(() =>
            {
                GameManager.Instance.SetState(GameState.GameOver); // Set state to GameOver

                UIManager uiManager = GameManager.Instance.GetUIManager();
                if (uiManager != null && uiManager.LevelFailUI != null)
                {
                    SoundManager.Instance.PlaySFX(SoundManager.Instance.loseClip);
                    uiManager.LevelFailUI.Show();
                    uiManager.LevelFailUI.Init(false); // Show LevelFailUI in OutOfHeart mode (not timeout)
                    Debug.Log("LevelFailUI shown in OutOfHeart mode.");
                }
                else
                {
                    Debug.LogWarning("UIManager or LevelFailUI not found! Cannot show LevelFailUI.");
                }
            });
        }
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
    public GameObject Heart => heart;
}

