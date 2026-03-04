using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Game state enumeration
/// </summary>
public enum GameState
{
    Home,       // Home screen state
    Play,       // Playing game state
    Pause,      // Game paused state
    TimeOut,    // Time limit reached state
    LifeOut,    // Lives exhausted state
    GameOver,   // Game over state
    LevelClear  // Level cleared state
}

public class GameManager : MonoBehaviour
{
    private static GameManager instance;

    [Header("Manager References")]
    public UIManager uiManager;
    public BoardManager boardManager;

    [Header("Game Data")]
    private int currentLevel = 1; // Current level player is on
    private int coin = 0; // Player's coin count
    private int hint = 0; // Player's hint count
    private int tracer = 0; // Player's tracer count

    [Header("Test Settings")]
    [SerializeField] private bool isTestLevel = false; // Enable test level mode
    [SerializeField] private int levelTestIndex = 1; // Level index to test when isTestLevel is true

    [Header("Game State")]
    private GameState currentState = GameState.Home; // Current game state

    /// <summary>
    /// Singleton instance of GameManager
    /// </summary>
    public static GameManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<GameManager>();

                if (instance == null)
                {
                    GameObject go = new GameObject("GameManager");
                    instance = go.AddComponent<GameManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return instance;
        }
    }

    void Awake()
    {
        // Ensure only one instance exists
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // Initialize managers
        InitializeManagers();
        Application.targetFrameRate = 60;
    }

    /// <summary>
    /// Initialize all managers
    /// </summary>
    private void InitializeManagers()
    {
        // Find managers if not assigned
        if (uiManager == null)
        {
            uiManager = FindObjectOfType<UIManager>();
        }

        if (boardManager == null)
        {
            boardManager = FindObjectOfType<BoardManager>();
        }

        // Initialize managers if they have Init method
        if (boardManager != null)
        {
            // BoardManager will call Init() in Start() if needed
        }
    }

    // Start is called before the first frame update
    void Start()
    {
        Init();
    }

    // Update is called once per frame
    void Update()
    {

    }

    /// <summary>
    /// Initialize GameManager - called in Start()
    /// </summary>
    public void Init()
    {
        // Load game data
        LoadData();

        // Set initial state to Home
        SetState(GameState.Home);

        // Initialize HomeUI
        if (uiManager != null && uiManager.HomeUI != null)
        {
            uiManager.HomeUI.Init();
        }

        // Initialize and Show CoinUI
        if (uiManager != null && uiManager.CoinUI != null)
        {
            uiManager.CoinUI.Init();
            uiManager.CoinUI.Show();
            Debug.Log("CoinUI shown");
        }

        // Show HomeUI
        ShowHomeUI();
    }

    /// <summary>
    /// Load game data from PlayerPrefs
    /// </summary>
    private void LoadData()
    {
        // Load current level
        if (isTestLevel)
        {
            // Use test level index if test mode is enabled
            currentLevel = levelTestIndex;
            Debug.Log($"Test mode enabled: Using test level {levelTestIndex}");
        }
        else
        {
            // Load from PlayerPrefs (default: 1)
            currentLevel = PlayerPrefs.GetInt("CurrentLevel", 1);
        }

        // Load coin (default: 0)
        coin = PlayerPrefs.GetInt("Coin", 0);

        // Load hint (default: 0)
        hint = PlayerPrefs.GetInt("Hint", 0);

        // Load tracer (default: 0)
        tracer = PlayerPrefs.GetInt("Tracer", 0);

        Debug.Log($"Loaded game data: Level={currentLevel}, Coin={coin}, Hint={hint}, Tracer={tracer}");
    }

    /// <summary>
    /// Show HomeUI panel
    /// </summary>
    private void ShowHomeUI()
    {
        if (uiManager != null && uiManager.HomeUI != null)
        {
            uiManager.HomeUI.Show();
            Debug.Log("HomeUI shown");
        }
        else
        {
            Debug.LogWarning("UIManager or HomeUI not found! Cannot show HomeUI.");
        }
    }

    /// <summary>
    /// Get UIManager reference
    /// </summary>
    public UIManager GetUIManager()
    {
        return uiManager;
    }

    /// <summary>
    /// Get BoardManager reference
    /// </summary>
    public BoardManager GetBoardManager()
    {
        return boardManager;
    }

    /// <summary>
    /// Set UIManager reference
    /// </summary>
    public void SetUIManager(UIManager manager)
    {
        uiManager = manager;
    }

    /// <summary>
    /// Set BoardManager reference
    /// </summary>
    public void SetBoardManager(BoardManager manager)
    {
        boardManager = manager;
    }

    /// <summary>
    /// Get current level
    /// </summary>
    public int GetCurrentLevel()
    {
        return currentLevel;
    }

    /// <summary>
    /// Set current level and save to PlayerPrefs (only if not in test mode)
    /// </summary>
    public void SetCurrentLevel(int level)
    {
        currentLevel = level;

        // Only save to PlayerPrefs if not in test mode
        if (!isTestLevel)
        {
            PlayerPrefs.SetInt("CurrentLevel", currentLevel);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Get coin count
    /// </summary>
    public int GetCoin()
    {
        return coin;
    }

    /// <summary>
    /// Set coin count and save to PlayerPrefs
    /// </summary>
    public void SetCoin(int coinAmount)
    {
        coin = coinAmount;
        PlayerPrefs.SetInt("Coin", coin);
        PlayerPrefs.Save();

        // Update CoinUI when coin changes
        UpdateCoinUI();
    }

    /// <summary>
    /// Add coins
    /// </summary>
    public void AddCoin(int amount)
    {
        coin += amount;
        PlayerPrefs.SetInt("Coin", coin);
        PlayerPrefs.Save();

        // Update CoinUI when coin changes
        UpdateCoinUI();
    }

    /// <summary>
    /// Update CoinUI when coin value changes
    /// </summary>
    private void UpdateCoinUI()
    {
        if (uiManager != null && uiManager.CoinUI != null)
        {
            uiManager.CoinUI.UpdateCoinValueText();
        }
    }

    /// <summary>
    /// Get hint count
    /// </summary>
    public int GetHint()
    {
        return hint;
    }

    /// <summary>
    /// Set hint count and save to PlayerPrefs
    /// </summary>
    public void SetHint(int hintAmount)
    {
        hint = hintAmount;
        PlayerPrefs.SetInt("Hint", hint);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Add hints
    /// </summary>
    public void AddHint(int amount)
    {
        hint += amount;
        PlayerPrefs.SetInt("Hint", hint);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Use a hint (decrease by 1)
    /// </summary>
    public bool UseHint()
    {
        if (hint > 0)
        {
            hint--;
            PlayerPrefs.SetInt("Hint", hint);
            PlayerPrefs.Save();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Get tracer count
    /// </summary>
    public int GetTracer()
    {
        return tracer;
    }

    /// <summary>
    /// Set tracer count and save to PlayerPrefs
    /// </summary>
    public void SetTracer(int tracerAmount)
    {
        tracer = tracerAmount;
        PlayerPrefs.SetInt("Tracer", tracer);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Add tracers
    /// </summary>
    public void AddTracer(int amount)
    {
        tracer += amount;
        PlayerPrefs.SetInt("Tracer", tracer);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Use a tracer (decrease by 1)
    /// </summary>
    public bool UseTracer()
    {
        if (tracer > 0)
        {
            tracer--;
            PlayerPrefs.SetInt("Tracer", tracer);
            PlayerPrefs.Save();
            return true;
        }
        return false;
    }

    /// <summary>
    /// Start game: Hide HomeUI, Show GameUI, Initialize BoardManager
    /// </summary>
    public void StartGame()
    {
        // Hide HomeUI
        if (uiManager != null && uiManager.HomeUI != null && currentState == GameState.Home)
        {
            uiManager.HomeUI.Hide();
            Debug.Log("HomeUI hidden");
        }

        // Hide CoinUI when starting gameplay
        if (uiManager != null && uiManager.CoinUI != null)
        {
            uiManager.CoinUI.Hide();
            Debug.Log("CoinUI hidden");
        }

        // Show GameUI
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.Show();
            Debug.Log("GameUI shown");
        }
        else
        {
            Debug.LogWarning("UIManager or GameUI not found! Cannot show GameUI.");
        }

        // Initialize BoardManager
        if (boardManager != null)
        {
            boardManager.Init();
            Debug.Log("BoardManager initialized");
        }
        else
        {
            Debug.LogWarning("BoardManager not found! Cannot initialize board.");
        }

        // Initialize GameUI (after BoardManager is initialized so levelData is available)
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.Init();
            Debug.Log("GameUI initialized");
        }

        // Set state to Play
        SetState(GameState.Play);
    }

    /// <summary>
    /// Get current game state
    /// </summary>
    public GameState GetState()
    {
        return currentState;
    }

    /// <summary>
    /// Set game state
    /// </summary>
    public void SetState(GameState newState)
    {
        if (currentState == newState)
        {
            return; // Already in this state
        }

        GameState previousState = currentState;
        currentState = newState;

        Debug.Log($"Game state changed: {previousState} -> {newState}");

        // Handle state transitions if needed
        OnStateChanged(previousState, newState);
    }

    /// <summary>
    /// Called when game state changes
    /// </summary>
    private void OnStateChanged(GameState previousState, GameState newState)
    {
        // Handle state-specific logic here
        // For example: pause/unpause game, show/hide UI, etc.
    }

    /// <summary>
    /// Check if game is in a specific state
    /// </summary>
    public bool IsState(GameState state)
    {
        return currentState == state;
    }

    /// <summary>
    /// Check if game is playing
    /// </summary>
    public bool IsPlaying()
    {
        return currentState == GameState.Play;
    }

    /// <summary>
    /// Check if game is paused
    /// </summary>
    public bool IsPaused()
    {
        return currentState == GameState.Pause;
    }

    /// <summary>
    /// Called when level is cleared (all snakes escaped)
    /// </summary>
    public void OnLevelClear()
    {
        // Set state to LevelClear
        SetState(GameState.LevelClear);

        // Hide GameUI
        if (uiManager != null && uiManager.GameUI != null)
        {
            uiManager.GameUI.Hide();
            Debug.Log("GameUI hidden");
        }

        // Show CoinUI when showing WinUI
        if (uiManager != null && uiManager.CoinUI != null)
        {
            uiManager.CoinUI.Init();
            uiManager.CoinUI.Show();
            Debug.Log("CoinUI shown");
        }

        // Show WinUI
        if (uiManager != null && uiManager.WinUI != null)
        {
            SoundManager.Instance.PlaySFX(SoundManager.Instance.winClip);
            uiManager.WinUI.Init();
            uiManager.WinUI.Show();
            uiManager.WinUI.PlayConfettiVfx();
            ShowAds();
            Debug.Log("WinUI shown");
        }
        else
        {
            Debug.LogWarning("UIManager or WinUI not found! Cannot show WinUI.");
        }
    }

    public void ShowAds()
    {
        StartCoroutine(ShowAdsIE());
    }
    IEnumerator ShowAdsIE()
    {
        yield return new WaitForSeconds(1f);
        AdsControl.Instance.ShowInterstital();
    }

    /// <summary>
    /// Restart game: Clean board, set state to Play, and start game
    /// </summary>
    public void Restart()
    {
        // Clean board (snakes and dots)
        if (boardManager != null)
        {
            boardManager.ClearBoard();
            Debug.Log("Board cleaned");
        }

        // Set state to Play
        SetState(GameState.Play);

        // Start game
        StartGame();
    }
}
