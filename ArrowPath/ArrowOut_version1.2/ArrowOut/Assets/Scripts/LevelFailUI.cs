using UnityEngine;
using UnityEngine.UI;

public class LevelFailUI : BasePopup
{
    [Header("UI References")]
    [SerializeField] private Button restartBtn;
    [SerializeField] private GameObject outOfHeart; // OutOfHeart GameObject in Reason
    [SerializeField] private GameObject outOfTime; // OutOfTime GameObject in Reason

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
        // Setup RestartBtn
        if (restartBtn != null)
        {
            restartBtn.onClick.RemoveAllListeners();
            restartBtn.onClick.AddListener(OnRestartButtonClicked);
        }
    }

    /// <summary>
    /// Automatically assign UI references by searching in children
    /// </summary>
    private void AutoAssignReferences()
    {
        Transform contentTransform = transform.Find("Content");
        if (contentTransform == null) return;

        // Find RestartBtn in Content/Button/RestartBtn
        if (restartBtn == null)
        {
            Transform buttonTransform = contentTransform.Find("Button");
            if (buttonTransform != null)
            {
                Transform restartBtnTransform = buttonTransform.Find("RestartBtn");
                if (restartBtnTransform != null)
                {
                    restartBtn = restartBtnTransform.GetComponent<Button>();
                }
            }
        }

        // Find OutOfHeart and OutOfTime in Content/Reason
        Transform reasonTransform = contentTransform.Find("Reason");
        if (reasonTransform != null)
        {
            // Find OutOfHeart
            if (outOfHeart == null)
            {
                Transform outOfHeartTransform = reasonTransform.Find("OutOfHeart");
                if (outOfHeartTransform != null)
                {
                    outOfHeart = outOfHeartTransform.gameObject;
                }
            }

            // Find OutOfTime
            if (outOfTime == null)
            {
                Transform outOfTimeTransform = reasonTransform.Find("OutOfTime");
                if (outOfTimeTransform != null)
                {
                    outOfTime = outOfTimeTransform.gameObject;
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
        // Find UIManager in the scene and register this panel
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.SetLevelFailUI(this);
        }
        else
        {
            Debug.LogWarning("UIManager not found in scene. LevelFailUI will not be registered.");
        }
    }

    /// <summary>
    /// Initialize LevelFailUI - called when showing level failed
    /// </summary>
    public void Init(bool isOutOfTime = false)
    {
        // Show appropriate reason based on failure type
        if (outOfHeart != null)
        {
            outOfHeart.SetActive(!isOutOfTime); // Show if not timeout
        }

        if (outOfTime != null)
        {
            outOfTime.SetActive(isOutOfTime); // Show if timeout
        }
    }

    /// <summary>
    /// Handle RestartBtn click - restart the game
    /// </summary>
    private void OnRestartButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        // Hide LevelFailUI
        Hide();

        // Call Restart from GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Restart();
        }
        else
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot restart game.");
        }
    }

    // Public getters for UI components
    public Button RestartBtn => restartBtn;
    public GameObject OutOfHeart => outOfHeart;
    public GameObject OutOfTime => outOfTime;
}

