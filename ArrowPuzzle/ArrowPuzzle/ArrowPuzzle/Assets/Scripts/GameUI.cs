using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System;

public class GameUI : BasePanel
{
    [Header("UI References")]
    [SerializeField] private Button replayBtn;
    [SerializeField] private Button hintBtn;
    [SerializeField] private Button showTracerBtn;
    [SerializeField] private Button pauseBtn;
    [SerializeField] private Text arrowCountText;
    [SerializeField] private Text moveCountText;
    [SerializeField] private Text currentLevelText;
    [SerializeField] private Text timerText;
    [SerializeField] private Text countText; // Hint count text
    [SerializeField] private Text tracerCountText; // Tracer count text

    [Header("Life References")]
    [SerializeField] private GameObject life1On;
    [SerializeField] private GameObject life1Off;
    [SerializeField] private GameObject life2On;
    [SerializeField] private GameObject life2Off;
    [SerializeField] private GameObject life3On;
    [SerializeField] private GameObject life3Off;

    [Header("Hint UI References")]
    [SerializeField] private GameObject hintCountContainer; // Container for CountText and Add button
    [SerializeField] private GameObject hintAddButton; // Add button in HintBtn/Count

    [Header("Tracer UI References")]
    [SerializeField] private GameObject tracerCountContainer;
    [SerializeField] private GameObject tracerAddButton;
    [SerializeField] private GameObject tracerOnButton;
    [SerializeField] private GameObject tracerOffButton;

    [Header("Zoom UI References")]
    [SerializeField] private GameObject zoomBar; // Zoom bar container
    [SerializeField] private Button zoomInBtn; // Zoom in button
    [SerializeField] private Button zoomOutBtn; // Zoom out button

    private int currentLife = 3; // Current life count (default: 3)
    private int remainingTime = 0; // Remaining time in seconds
    private Coroutine timerCoroutine; // Timer countdown coroutine
    private bool isTimerRunning = false; // Flag to check if timer is running
    private bool isTracerActive = false; // Track if tracer is active in current level
    private bool isTracerOn = false; // Track if tracer is on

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
        Transform contentTransform = transform.Find("Content");
        if (contentTransform == null) return;

        // Find ReplayBtn
        if (replayBtn == null)
        {
            Transform replayBtnTransform = contentTransform.Find("ReplayBtn");
            if (replayBtnTransform != null)
            {
                replayBtn = replayBtnTransform.GetComponent<Button>();
            }
        }

        // Find PauseBtn in Top/PauseBtn or Content/Top/PauseBtn
        if (pauseBtn == null)
        {
            Transform topTransform = contentTransform.Find("Top");
            if (topTransform != null)
            {
                Transform pauseBtnTransform = topTransform.Find("PauseBtn");
                if (pauseBtnTransform != null)
                {
                    pauseBtn = pauseBtnTransform.GetComponent<Button>();
                }
            }
        }

        // Find ArrowCountText in Count/ArrowCountText
        if (arrowCountText == null)
        {
            Transform countTransform = contentTransform.Find("Count");
            if (countTransform != null)
            {
                Transform arrowCountTextTransform = countTransform.Find("ArrowCountText");
                if (arrowCountTextTransform != null)
                {
                    arrowCountText = arrowCountTextTransform.GetComponent<Text>();
                }
            }
        }

        // Find MoveCountText in Count/MoveCountText
        if (moveCountText == null)
        {
            Transform countTransform = contentTransform.Find("Count");
            if (countTransform != null)
            {
                Transform moveCountTextTransform = countTransform.Find("MoveCountText");
                if (moveCountTextTransform != null)
                {
                    moveCountText = moveCountTextTransform.GetComponent<Text>();
                }
            }
        }

        // Find HintBtn in Bottom/HintBtn
        if (hintBtn == null)
        {
            Transform bottomTransform = contentTransform.Find("Bottom");
            if (bottomTransform != null)
            {
                Transform hintBtnTransform = bottomTransform.Find("HintBtn");
                if (hintBtnTransform != null)
                {
                    hintBtn = hintBtnTransform.GetComponent<Button>();
                }
            }
        }

        // Find CountText in Bottom/HintBtn/Count/CountText
        if (countText == null || hintAddButton == null || hintCountContainer == null)
        {
            Transform bottomTransform = contentTransform.Find("Bottom");
            if (bottomTransform != null)
            {
                Transform hintBtnTransform = bottomTransform.Find("HintBtn");
                if (hintBtnTransform != null)
                {
                    Transform countTransform = hintBtnTransform.Find("Count");
                    if (countTransform != null)
                    {
                        // Find CountText
                        if (countText == null)
                        {
                            Transform countTextTransform = countTransform.Find("CountText");
                            if (countTextTransform != null)
                            {
                                countText = countTextTransform.GetComponent<Text>();
                            }
                        }

                        // Find Add button
                        if (hintAddButton == null)
                        {
                            Transform addTransform = countTransform.Find("Add");
                            if (addTransform != null)
                            {
                                hintAddButton = addTransform.gameObject;
                            }
                        }

                        // Store count container reference
                        if (hintCountContainer == null)
                        {
                            hintCountContainer = countTransform.gameObject;
                        }
                    }
                }
            }
        }

        // Find TracerBtn and related UI elements in Bottom/TracerBtn
        if (showTracerBtn == null || tracerCountText == null || tracerAddButton == null || tracerCountContainer == null || tracerOnButton == null || tracerOffButton == null)
        {
            Transform bottomTransform = contentTransform.Find("Bottom");
            if (bottomTransform != null)
            {
                Transform tracerBtnTransform = bottomTransform.Find("TracerBtn");
                if (tracerBtnTransform != null)
                {
                    // Find TracerBtn button
                    if (showTracerBtn == null)
                    {
                        showTracerBtn = tracerBtnTransform.GetComponent<Button>();
                    }

                    // Find Count container
                    Transform countTransform = tracerBtnTransform.Find("Count");
                    if (countTransform != null)
                    {
                        // Find TracerCountText
                        if (tracerCountText == null)
                        {
                            Transform tracerCountTextTransform = countTransform.Find("TracerCountText");
                            if (tracerCountTextTransform != null)
                            {
                                tracerCountText = tracerCountTextTransform.GetComponent<Text>();
                            }
                        }

                        // Find Add button
                        if (tracerAddButton == null)
                        {
                            Transform addTransform = countTransform.Find("Add");
                            if (addTransform != null)
                            {
                                tracerAddButton = addTransform.gameObject;
                            }
                        }

                        // Store count container reference
                        if (tracerCountContainer == null)
                        {
                            tracerCountContainer = countTransform.gameObject;
                        }
                    }

                    // Find On/Off buttons
                    if (tracerOnButton == null)
                    {
                        Transform onTransform = tracerBtnTransform.Find("On");
                        if (onTransform != null)
                        {
                            tracerOnButton = onTransform.gameObject;
                        }
                    }

                    if (tracerOffButton == null)
                    {
                        Transform offTransform = tracerBtnTransform.Find("Off");
                        if (offTransform != null)
                        {
                            tracerOffButton = offTransform.gameObject;
                        }
                    }
                }
            }
        }

        // Find CurrentLevelText, TimerText, and Life references in Scoreboard
        Transform scoreboardTransform = contentTransform.Find("Scoreboard");
        if (scoreboardTransform != null)
        {
            // Find CurrentLevelText
            if (currentLevelText == null)
            {
                Transform currentLevelTextTransform = scoreboardTransform.Find("CurrentLevelText");
                if (currentLevelTextTransform != null)
                {
                    currentLevelText = currentLevelTextTransform.GetComponent<Text>();
                }
            }

            // Find TimerText in Scoreboard/Timer/TimerText
            if (timerText == null)
            {
                Transform timerTransform = scoreboardTransform.Find("Timer");
                if (timerTransform != null)
                {
                    Transform timerTextTransform = timerTransform.Find("TimerText");
                    if (timerTextTransform != null)
                    {
                        timerText = timerTextTransform.GetComponent<Text>();
                    }
                }
            }

            // Find Life references in Scoreboard/LifeCount
            Transform lifeCountTransform = scoreboardTransform.Find("LifeCount");
            if (lifeCountTransform != null)
            {
                // Find Life1
                Transform life1Transform = lifeCountTransform.Find("Life1");
                if (life1Transform != null)
                {
                    Transform onTransform = life1Transform.Find("On");
                    Transform offTransform = life1Transform.Find("Off");
                    if (onTransform != null) life1On = onTransform.gameObject;
                    if (offTransform != null) life1Off = offTransform.gameObject;
                }

                // Find Life2
                Transform life2Transform = lifeCountTransform.Find("Life2");
                if (life2Transform != null)
                {
                    Transform onTransform = life2Transform.Find("On");
                    Transform offTransform = life2Transform.Find("Off");
                    if (onTransform != null) life2On = onTransform.gameObject;
                    if (offTransform != null) life2Off = offTransform.gameObject;
                }

                // Find Life3
                Transform life3Transform = lifeCountTransform.Find("Life3");
                if (life3Transform != null)
                {
                    Transform onTransform = life3Transform.Find("On");
                    Transform offTransform = life3Transform.Find("Off");
                    if (onTransform != null) life3On = onTransform.gameObject;
                    if (offTransform != null) life3Off = offTransform.gameObject;
                }
            }
        }
    }


    /// <summary>
    /// Initialize GameUI - called from GameManager.StartGame()
    /// </summary>
    public void Init()
    {
        UpdateCurrentLevelText();
        InitializeLives();
        InitializeTimer();
        InitializeHint();
        InitializeTracer();
        UpdateArrowCountText();
        UpdateMoveCountText();
        SetupButtonListeners();
        UpdateZoomBarVisibility();
        UpdateButtonVisibility(); // Add this line
    }

    /// <summary>
    /// Update button visibility based on current level
    /// </summary>
    private void UpdateButtonVisibility()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot update button visibility.");
            return;
        }

        int currentLevel = GameManager.Instance.GetCurrentLevel();

        // Hint button: show from level 5 onwards
        if (hintBtn != null)
        {
            hintBtn.gameObject.SetActive(currentLevel >= 5);
        }

        // Tracer button: show from level 7 onwards
        if (showTracerBtn != null)
        {
            showTracerBtn.gameObject.SetActive(currentLevel >= 7);
        }
    }

    /// <summary>
    /// Setup button click listeners
    /// </summary>
    private void SetupButtonListeners()
    {
        if (pauseBtn != null)
        {
            pauseBtn.onClick.RemoveAllListeners();
            pauseBtn.onClick.AddListener(OnPauseButtonClicked);
        }

        if (replayBtn != null)
        {
            replayBtn.onClick.RemoveAllListeners();
            replayBtn.onClick.AddListener(OnReplayButtonClicked);
        }

        if (hintBtn != null)
        {
            hintBtn.onClick.RemoveAllListeners();
            hintBtn.onClick.AddListener(OnHintButtonClicked);
        }
        if (showTracerBtn != null)
        {
            showTracerBtn.onClick.RemoveAllListeners();
            showTracerBtn.onClick.AddListener(OnShowTracerButtonClicked);
        }

        if (zoomInBtn != null)
        {
            zoomInBtn.onClick.RemoveAllListeners();
            zoomInBtn.onClick.AddListener(OnZoomInButtonClicked);
        }

        if (zoomOutBtn != null)
        {
            zoomOutBtn.onClick.RemoveAllListeners();
            zoomOutBtn.onClick.AddListener(OnZoomOutButtonClicked);
        }
    }

    /// <summary>
    /// Handle Pause button click - show PauseSettingUI in pause mode
    /// </summary>
    private void OnPauseButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance == null || GameManager.Instance.GetUIManager() == null) return;

        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager.PauseSettingUI != null)
        {
            uiManager.PauseSettingUI.Init(true); // Init in Pause mode
            uiManager.PauseSettingUI.Show();
            GameManager.Instance.SetState(GameState.Pause);
        }
    }

    /// <summary>
    /// Handle Replay button click - restart the current level
    /// </summary>
    private void OnReplayButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.Restart();
        }
        else
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot restart level.");
        }
    }

    /// <summary>
    /// Handle Hint button click - show hint and use one hint
    /// </summary>
    private void OnHintButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot use hint.");
            return;
        }

        // Check if player has hints available
        int hintCount = GameManager.Instance.GetHint();
        if (hintCount <= 0)
        {
            // No hints available - show MoreHintUI popup
            ShowMoreHintPopup();
            return;
        }

        // Get BoardManager and show hint
        BoardManager boardManager = GameManager.Instance.GetBoardManager();
        if (boardManager != null)
        {
            boardManager.ShowHint();
        }
        else
        {
            Debug.LogWarning("BoardManager is null. Cannot show hint.");
            return;
        }

        // Use hint (-1 and save)
        GameManager.Instance.UseHint();

        // Refresh hint display
        RefreshHint();
    }

    /// <summary>
    /// Show MoreHintUI popup when hint = 0, pause timer and set state to Pause
    /// </summary>
    private void ShowMoreHintPopup()
    {
        if (GameManager.Instance == null || GameManager.Instance.GetUIManager() == null) return;

        // Pause timer
        StopTimer();

        // Set state to Pause
        GameManager.Instance.SetState(GameState.Pause);

        // Show MoreHintUI
        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.MoreHintUI != null)
        {
            uiManager.MoreHintUI.Show();
            Debug.Log("MoreHintUI shown");
        }
        else
        {
            Debug.LogWarning("UIManager or MoreHintUI not found! Cannot show more hint popup.");
        }
    }

    /// <summary>
    /// Show MoreGridUI popup when tracer = 0, pause timer and set state to Pause
    /// </summary>
    private void ShowMoreGridPopup()
    {
        if (GameManager.Instance == null || GameManager.Instance.GetUIManager() == null) return;
        // Pause timer
        StopTimer();

        // Set state to Pause
        GameManager.Instance.SetState(GameState.Pause);

        if (GameManager.Instance == null || GameManager.Instance.GetUIManager() == null) return;

        GameManager.Instance.uiManager.MoreGridUI.Show();
    }

    /// <summary>
    /// Get CameraController from BoardManager
    /// </summary>
    private CameraController GetCameraController()
    {
        if (GameManager.Instance == null || GameManager.Instance.GetBoardManager() == null)
        {
            return null;
        }

        // Find CameraController in scene
        CameraController cameraController = FindObjectOfType<CameraController>();
        return cameraController;
    }

    /// <summary>
    /// Update zoom bar visibility based on zoom capability
    /// </summary>
    private void UpdateZoomBarVisibility()
    {
        CameraController cameraController = GetCameraController();

        if (zoomBar != null)
        {
            // Show zoomBar if level has zoom capability, hide otherwise
            bool canZoom = cameraController != null && cameraController.CanZoom();
            zoomBar.SetActive(canZoom);
        }
    }

    /// <summary>
    /// Handle ZoomIn button click - increase zoom level
    /// </summary>
    private void OnZoomInButtonClicked()
    {
        CameraController cameraController = GetCameraController();
        if (cameraController != null && cameraController.CanZoom())
        {
            cameraController.ZoomIn();
        }
    }

    /// <summary>
    /// Handle ZoomOut button click - decrease zoom level
    /// </summary>
    private void OnZoomOutButtonClicked()
    {
        CameraController cameraController = GetCameraController();
        if (cameraController != null && cameraController.CanZoom())
        {
            cameraController.ZoomOut();
        }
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
    /// Initialize lives - default 3 lives, all On
    /// </summary>
    private void InitializeLives()
    {
        currentLife = 3;
        UpdateLivesDisplay();
    }

    /// <summary>
    /// Update lives display based on current life count
    /// </summary>
    private void UpdateLivesDisplay()
    {
        // Life1
        if (life1On != null) life1On.SetActive(currentLife >= 1);
        if (life1Off != null) life1Off.SetActive(currentLife < 1);

        // Life2
        if (life2On != null) life2On.SetActive(currentLife >= 2);
        if (life2Off != null) life2Off.SetActive(currentLife < 2);

        // Life3
        if (life3On != null) life3On.SetActive(currentLife >= 3);
        if (life3Off != null) life3Off.SetActive(currentLife < 3);
    }

    /// <summary>
    /// Initialize timer from levelData and start countdown
    /// </summary>
    private void InitializeTimer()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot initialize timer.");
            return;
        }

        BoardManager boardManager = GameManager.Instance.GetBoardManager();
        if (boardManager == null)
        {
            Debug.LogWarning("BoardManager is null. Cannot get level data for timer.");
            return;
        }

        LevelData levelData = boardManager.GetLevelData();
        if (levelData == null)
        {
            Debug.LogWarning("LevelData is null. Cannot initialize timer.");
            return;
        }

        int timeLimit = levelData.timeLimit; // timeLimit is in seconds
        remainingTime = timeLimit;

        // Update initial display
        if (timerText != null)
        {
            timerText.text = FormatTime(remainingTime);
        }

        // Start countdown timer
        StartTimer();
    }

    /// <summary>
    /// Start the countdown timer
    /// </summary>
    private void StartTimer()
    {
        // Stop existing timer if running
        StopTimer();

        isTimerRunning = true;
        timerCoroutine = StartCoroutine(TimerCountdown());
    }

    /// <summary>
    /// Stop the countdown timer
    /// </summary>
    public void StopTimer()
    {
        if (timerCoroutine != null)
        {
            StopCoroutine(timerCoroutine);
            timerCoroutine = null;
        }
        isTimerRunning = false;
    }

    /// <summary>
    /// Timer countdown coroutine
    /// </summary>
    private IEnumerator TimerCountdown()
    {
        while (remainingTime > 0 && isTimerRunning)
        {
            yield return new WaitForSeconds(1f);
            remainingTime--;

            // Update timer display
            if (timerText != null)
            {
                timerText.text = FormatTime(remainingTime);
            }
        }

        // Timer reached zero - show TimeOut
        if (remainingTime <= 0 && isTimerRunning)
        {
            ShowTimeOut();
        }
    }

    /// <summary>
    /// Show TimeOut panel when timer reaches zero
    /// </summary>
    private void ShowTimeOut()
    {
        // Pause timer
        StopTimer();

        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null! Cannot show timeout.");
            return;
        }

        // Change game state to TimeOut
        GameManager.Instance.SetState(GameState.TimeOut);

        // Show TimeOutUI through UIManager
        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.TimeOutUI != null)
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.reviveClip);
            uiManager.TimeOutUI.Show();
            Debug.Log("TimeOutUI shown");
        }
        else
        {
            Debug.LogWarning("UIManager or TimeOutUI not found! Cannot show timeout.");
        }
    }

    /// <summary>
    /// Format time in seconds to mm:ss format
    /// </summary>
    private string FormatTime(int seconds)
    {
        int minutes = seconds / 60;
        int secs = seconds % 60;
        return string.Format("{0:00}:{1:00}", minutes, secs);
    }

    /// <summary>
    /// Initialize hint system
    /// </summary>
    private void InitializeHint()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot initialize hint.");
            return;
        }

        // Check if this is first time playing
        bool isFirstTime = !PlayerPrefs.HasKey("HasPlayedBefore");
        if (isFirstTime)
        {
            // First time playing - give 3 hints
            GameManager.Instance.SetHint(3);
            PlayerPrefs.SetInt("HasPlayedBefore", 1);
            PlayerPrefs.Save();
        }

        UpdateHintDisplay();
    }

    /// <summary>
    /// Update hint display based on current hint count
    /// </summary>
    public void UpdateHintDisplay()
    {
        RefreshHint();
    }

    /// <summary>
    /// Refresh hint display:
    /// - hint > 0: hiển thị hintText (countText) và show số hint, ẩn hintAdd
    /// - hint = 0: ẩn hintText và show số hint, hiển thị hintAdd
    /// </summary>
    public void RefreshHint()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        int hintCount = GameManager.Instance.GetHint();

        // Update count text value
        if (countText != null)
        {
            countText.text = hintCount.ToString();
        }

        // hint > 0: hiển thị hintText (countText) và show số hint, ẩn hintAdd
        if (hintCount > 0)
        {
            // Show hintCountContainer (contains countText)
            if (hintCountContainer != null)
            {
                hintCountContainer.SetActive(true);
            }
            // Show countText
            if (countText != null)
            {
                countText.gameObject.SetActive(true);
            }
            // Hide hintAdd button
            if (hintAddButton != null)
            {
                hintAddButton.SetActive(false);
            }
        }
        // hint = 0: ẩn hintText và show số hint, hiển thị hintAdd
        else
        {
            // Hide hintCountContainer (contains countText)
            if (hintCountContainer != null)
            {
                hintCountContainer.SetActive(false);
            }
            // Hide countText
            if (countText != null)
            {
                countText.gameObject.SetActive(false);
            }
            // Show hintAdd button
            if (hintAddButton != null)
            {
                hintAddButton.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Use a hint (called when hint button is clicked)
    /// </summary>
    public bool UseHint()
    {
        if (GameManager.Instance == null)
        {
            return false;
        }

        bool used = GameManager.Instance.UseHint();
        if (used)
        {
            UpdateHintDisplay();
        }
        return used;
    }

    /// <summary>
    /// Update ArrowCountText with total snake count from BoardManager
    /// </summary>
    private void UpdateArrowCountText()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot update arrow count text.");
            return;
        }

        BoardManager boardManager = GameManager.Instance.GetBoardManager();
        if (boardManager == null)
        {
            Debug.LogWarning("BoardManager is null. Cannot get total arrow count.");
            return;
        }

        int totalArrowCount = boardManager.GetTotalArrowCount();
        if (arrowCountText != null)
        {
            arrowCountText.text = totalArrowCount.ToString();
        }
    }

    /// <summary>
    /// Update MoveCountText with escaped arrow count from BoardManager
    /// </summary>
    public void UpdateMoveCountText()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot update move count text.");
            return;
        }

        BoardManager boardManager = GameManager.Instance.GetBoardManager();
        if (boardManager == null)
        {
            Debug.LogWarning("BoardManager is null. Cannot get escaped arrow count.");
            return;
        }

        int escapedArrowCount = boardManager.GetEscapedArrowCount();
        if (moveCountText != null)
        {
            moveCountText.text = escapedArrowCount.ToString();
        }
    }

    /// <summary>
    /// Initialize tracer system
    /// </summary>
    private void InitializeTracer()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null. Cannot initialize tracer.");
            return;
        }

        // Check if this is first time playing
        bool isFirstTime = !PlayerPrefs.HasKey("GotTracerFirstTime");
        if (isFirstTime)
        {
            // First time playing - give 3 tracers (already handled in InitializeHint)
            // Just make sure tracer is set if not already set
            if (GameManager.Instance.GetTracer() == 0)
            {
                GameManager.Instance.SetTracer(3);
            }
            PlayerPrefs.SetInt("GotTracerFirstTime", 1);
            PlayerPrefs.Save();
        }

        // Reset tracer active state for new level
        isTracerActive = false;

        // Update tracer button state
        UpdateTracerButtonState();

        UpdateTracerDisplay();
    }

    /// <summary>
    /// Update tracer display based on current tracer count
    /// </summary>
    public void UpdateTracerDisplay()
    {
        RefreshTracer();
    }

    /// <summary>
    /// Refresh tracer display:
    /// - tracer > 0: hiển thị tracerCountText và show số tracer, ẩn tracerAdd
    /// - tracer = 0: ẩn tracerCountText và show số tracer, hiển thị tracerAdd
    /// </summary>
    public void RefreshTracer()
    {
        if (GameManager.Instance == null)
        {
            return;
        }
        if (isTracerActive)
        {
            if (tracerCountContainer != null)
            {
                tracerCountContainer.SetActive(false);
            }
            // Hide tracerAdd button
            if (tracerAddButton != null)
            {
                tracerAddButton.SetActive(false);
            }
            return;
        }


        int tracerCount = GameManager.Instance.GetTracer();
        Debug.Log("Tracer count: " + tracerCount);

        // Update count text value
        if (tracerCountText != null)
        {
            tracerCountText.text = tracerCount.ToString();
        }

        // tracer > 0: hiển thị tracerCountText và show số tracer, ẩn tracerAdd
        if (tracerCount > 0)
        {
            // Show tracerCountContainer (contains tracerCountText)
            if (tracerCountContainer != null)
            {
                tracerCountContainer.SetActive(true);
            }
            // Show tracerCountText
            if (tracerCountText != null)
            {
                tracerCountText.gameObject.SetActive(true);
            }
            // Hide tracerAdd button
            if (tracerAddButton != null)
            {
                tracerAddButton.SetActive(false);
            }
        }
        // tracer = 0: ẩn tracerCountText và show số tracer, hiển thị tracerAdd
        else
        {
            // Hide tracerCountContainer (contains tracerCountText)
            if (tracerCountContainer != null)
            {
                tracerCountContainer.SetActive(false);
            }
            // Hide tracerCountText
            if (tracerCountText != null)
            {
                tracerCountText.gameObject.SetActive(false);
            }
            // Show tracerAdd button
            if (tracerAddButton != null)
            {
                tracerAddButton.SetActive(true);
            }
        }
    }

    /// <summary>
    /// Update tracer button state (On/Off) based on isTracerActive
    /// </summary>
    private void UpdateTracerButtonState()
    {
        if (isTracerActive)
        {
            if (tracerOnButton != null)
            {
                tracerOnButton.SetActive(isTracerOn);
            }
            if (tracerOffButton != null)
            {
                tracerOffButton.SetActive(!isTracerOn);
            }
        }
        else
        {
            if (tracerOnButton != null)
            {
                tracerOnButton.SetActive(false);
            }
            if (tracerOffButton != null)
            {
                tracerOffButton.SetActive(false);
            }
        }

    }

    /// <summary>
    /// Handle ShowTracer button click - toggle tracer on/off
    /// </summary>
    private void OnShowTracerButtonClicked()
    {
        SoundManager.Instance.PlaySFX(SoundManager.Instance.buttonClickClip);

        if (GameManager.Instance == null || GameManager.Instance.GetBoardManager() == null) return;

        BoardManager boardManager = GameManager.Instance.GetBoardManager();
        if (boardManager == null) return;

        // Check if player has tracers available (only needed for first activation)
        int tracerCount = GameManager.Instance.GetTracer();

        // If tracer is not active yet, need to use 1 count
        if (!isTracerActive)
        {
            if (tracerCount <= 0)
            {
                // No tracers available - show MoreTracerUI popup (if exists) or just return
                // For now, just return
                Debug.Log("No tracers available!");
                ShowMoreGridPopup();
                return;
            }

            // Use tracer (-1 and save)
            GameManager.Instance.UseTracer();

            // Activate tracer
            isTracerActive = true;
            isTracerOn = true;
            boardManager.ShowTracer();

            // Refresh tracer display
            RefreshTracer();
        }
        else
        {
            // Tracer is already active - just toggle on/off without cost
            if (isTracerOn)
            {
                // Currently on, turn off
                boardManager.HideTracer();
                isTracerOn = false;
            }
            else
            {
                // Currently off, turn on
                boardManager.ShowTracer();
                isTracerOn = true;
            }
        }

        // Update button state
        UpdateTracerButtonState();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        // Stop timer when destroyed
        StopTimer();
    }

    // Public getters for UI components
    public Button ReplayBtn => replayBtn;
    public Button HintBtn => hintBtn;
    public Text ArrowCountText => arrowCountText;
    public Text MoveCountText => moveCountText;
    public Text CurrentLevelText => currentLevelText;
    public Text TimerText => timerText;
    public Text CountText => countText;
    public int CurrentLife => currentLife;

    /// <summary>
    /// Decrease life by 1 and update UI
    /// </summary>
    public void DecreaseLife()
    {
        if (currentLife > 0)
        {
            currentLife--;
            UpdateLivesDisplay();
            Debug.Log($"Life decreased! Current life: {currentLife}");

            // Check if life reached 0
            if (currentLife <= 0)
            {
                ShowLifeOut();
            }
        }
    }

    /// <summary>
    /// Add life and update UI
    /// </summary>
    public void AddLife(int amount)
    {
        currentLife += amount;
        // Cap life at 3 maximum
        if (currentLife > 3)
        {
            currentLife = 3;
        }
        UpdateLivesDisplay();
        Debug.Log($"Life added! Current life: {currentLife}");
    }

    /// <summary>
    /// Show LifeOut panel when life reaches zero
    /// </summary>
    private void ShowLifeOut()
    {
        // Pause timer
        StopTimer();

        if (GameManager.Instance == null)
        {
            Debug.LogWarning("GameManager.Instance is null! Cannot show life out.");
            return;
        }

        // Change game state to LifeOut
        GameManager.Instance.SetState(GameState.LifeOut);

        // Show LifeOutUI through UIManager
        UIManager uiManager = GameManager.Instance.GetUIManager();
        if (uiManager != null && uiManager.LifeOutUI != null)
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.reviveClip);
            uiManager.LifeOutUI.Show();
            Debug.Log("LifeOutUI shown");
        }
        else
        {
            Debug.LogWarning("UIManager or LifeOutUI not found! Cannot show life out.");
        }
    }

    /// <summary>
    /// Add time to timer and update display
    /// </summary>
    public void AddTime(int seconds)
    {
        remainingTime += seconds;
        if (timerText != null)
        {
            timerText.text = FormatTime(remainingTime);
        }
    }

    /// <summary>
    /// Resume timer countdown
    /// </summary>
    public void ResumeTimer()
    {
        if (remainingTime > 0 && !isTimerRunning)
        {
            StartTimer();
        }
    }
}

