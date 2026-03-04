using UnityEngine;
using UnityEngine.UI;

public class HomeUI : BasePanel
{
    [Header("UI References")]
    [SerializeField] private Button settingBtn;
    [SerializeField] private Button playBtn;
    [SerializeField] private Text currentLevelText;
    [SerializeField] private Text[] levelTexts; // Array for multiple level texts in nodes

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
        // Find SettingBtn in Top/SettingBtn path
        if (settingBtn == null)
        {
            Transform topTransform = transform.Find("Content/Screens/HomeScreen/Top");
            if (topTransform != null)
            {
                Transform settingBtnTransform = topTransform.Find("SettingBtn");
                if (settingBtnTransform != null)
                {
                    settingBtn = settingBtnTransform.GetComponent<Button>();
                }
            }
        }

        // Find PlayBtn in Content/Screens/HomeScreen/SagaRoad/Scroll View/Viewport/Content/PlayBtn
        if (playBtn == null)
        {
            Transform playBtnTransform = transform.Find("Content/Screens/HomeScreen/SagaRoad/Scroll View/Viewport/Content/PlayBtn");
            if (playBtnTransform != null)
            {
                playBtn = playBtnTransform.GetComponent<Button>();
            }
        }

        // Find CurrentLevelText in PlayBtn
        if (currentLevelText == null && playBtn != null)
        {
            Transform currentLevelTextTransform = playBtn.transform.Find("CurrentLevelText");
            if (currentLevelTextTransform != null)
            {
                currentLevelText = currentLevelTextTransform.GetComponent<Text>();
            }
        }

        // Find all levelTexts in Node components
        // Path: Content/Screens/HomeScreen/SagaRoad/Scroll View/Viewport/Content/Saga/NodeX/Node/levelText
        if (levelTexts == null || levelTexts.Length == 0)
        {
            Transform sagaTransform = transform.Find("Content/Screens/HomeScreen/SagaRoad/Scroll View/Viewport/Content/Saga");
            if (sagaTransform != null)
            {
                System.Collections.Generic.List<Text> foundLevelTexts = new System.Collections.Generic.List<Text>();
                
                // Search through all Node children (Node1, Node2, Node3, Node4, etc.)
                for (int i = 0; i < sagaTransform.childCount; i++)
                {
                    Transform nodeParent = sagaTransform.GetChild(i);
                    if (nodeParent.name.StartsWith("Node"))
                    {
                        Transform nodeTransform = nodeParent.Find("Node");
                        if (nodeTransform != null)
                        {
                            Transform levelTextTransform = nodeTransform.Find("levelText");
                            if (levelTextTransform != null)
                            {
                                Text levelText = levelTextTransform.GetComponent<Text>();
                                if (levelText != null)
                                {
                                    foundLevelTexts.Add(levelText);
                                }
                            }
                        }
                    }
                }
                
                if (foundLevelTexts.Count > 0)
                {
                    levelTexts = foundLevelTexts.ToArray();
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
            uiManager.SetHomeUI(this);
        }
        else
        {
            Debug.LogWarning("UIManager not found in scene. HomeUI will not be registered.");
        }
    }

    /// <summary>
    /// Initialize HomeUI - called from GameManager.Init()
    /// </summary>
    public void Init()
    {
        UpdateLevelTexts();
        SetupButtonListeners();
    }

    /// <summary>
    /// Setup button click listeners
    /// </summary>
    private void SetupButtonListeners()
    {
        // Setup PlayBtn to call GameManager.StartGame()
        if (playBtn != null)
        {
            playBtn.onClick.RemoveAllListeners();
            playBtn.onClick.AddListener(OnPlayButtonClicked);
        }

        // Setup SettingBtn to show PauseSettingUI in setting mode
        if (settingBtn != null)
        {
            settingBtn.onClick.RemoveAllListeners();
            settingBtn.onClick.AddListener(OnSettingButtonClicked);
        }
    }

    /// <summary>
    /// Handle Setting button click - show PauseSettingUI in setting mode
    /// </summary>
    private void OnSettingButtonClicked()
    {
        if (GameManager.Instance == null || GameManager.Instance.GetUIManager() == null) return;
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);

        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager.PauseSettingUI != null)
        {
            uiManager.PauseSettingUI.Init(false); // Init in Setting mode
            uiManager.PauseSettingUI.Show();
        }
    }

    /// <summary>
    /// Handle PlayBtn click - start the game
    /// </summary>
    private void OnPlayButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartGame();
        }
        else
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot start game.");
        }
    }

    /// <summary>
    /// Update all level texts based on current level from GameManager
    /// </summary>
    private void UpdateLevelTexts()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot update level texts.");
            return;
        }

        int currentLevel = GameManager.Instance.GetCurrentLevel();

        // Update CurrentLevelText in PlayBtn - format: "Level " + currentLevel
        if (currentLevelText != null)
        {
            currentLevelText.text = "Level " + currentLevel;
        }

        // Update levelTexts in nodes
        // Node 1 (index 0) -> currentLevel
        // Node 2 (index 1) -> currentLevel + 1
        // Node 3 (index 2) -> currentLevel + 2
        // ...
        if (levelTexts != null && levelTexts.Length > 0)
        {
            for (int i = 0; i < levelTexts.Length; i++)
            {
                if (levelTexts[i] != null)
                {
                    int nodeLevel = currentLevel + i;
                    levelTexts[i].text = nodeLevel.ToString();
                }
            }
        }
    }

    // Public getters for UI components
    public Button SettingBtn => settingBtn;
    public Button PlayBtn => playBtn;
    public Text CurrentLevelText => currentLevelText;
    public Text[] LevelTexts => levelTexts;
}

