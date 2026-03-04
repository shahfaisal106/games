using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    [Header("UI Panel References")]
    [SerializeField] private HomeUI homeUI;
    [SerializeField] private GameUI gameUI;
    [SerializeField] private WinUI winUI;
    [SerializeField] private CoinUI coinUI;
    [SerializeField] private TimeOutUI timeOutUI;
    [SerializeField] private LevelFailUI levelFailUI;
    [SerializeField] private LifeOutUI lifeOutUI;
    [SerializeField] private PauseSettingUI pauseSettingUI;
    [SerializeField] private MoreHintUI moreHintUI;
    [SerializeField] private MoreGridUI moreGridUI;
    [SerializeField] private ToastUI toastUI;
    [SerializeField] private TutorialPanel tutorialPanel;

    public HomeUI HomeUI => homeUI;
    public GameUI GameUI => gameUI;
    public WinUI WinUI => winUI;
    public CoinUI CoinUI => coinUI;
    public TimeOutUI TimeOutUI => timeOutUI;
    public LevelFailUI LevelFailUI => levelFailUI;
    public LifeOutUI LifeOutUI => lifeOutUI;
    public PauseSettingUI PauseSettingUI => pauseSettingUI;
    public MoreHintUI MoreHintUI => moreHintUI;
    public MoreGridUI MoreGridUI => moreGridUI;
    public ToastUI ToastUI => toastUI;
    public TutorialPanel TutorialPanel => tutorialPanel;

    /// <summary>
    /// Set HomeUI reference (called automatically by HomeUI)
    /// </summary>
    public void SetHomeUI(HomeUI ui)
    {
        homeUI = ui;
    }

    /// <summary>
    /// Set GameUI reference (called automatically by GameUI)
    /// </summary>
    public void SetGameUI(GameUI ui)
    {
        gameUI = ui;
    }

    /// <summary>
    /// Set WinUI reference (called automatically by WinUI)
    /// </summary>
    public void SetWinUI(WinUI ui)
    {
        winUI = ui;
    }

    /// <summary>
    /// Set CoinUI reference (called automatically by CoinUI)
    /// </summary>
    public void SetCoinUI(CoinUI ui)
    {
        coinUI = ui;
    }

    /// <summary>
    /// Set TimeOutUI reference (called automatically by TimeOutUI)
    /// </summary>
    public void SetTimeOutUI(TimeOutUI ui)
    {
        timeOutUI = ui;
    }

    /// <summary>
    /// Set LevelFailUI reference (called automatically by LevelFailUI)
    /// </summary>
    public void SetLevelFailUI(LevelFailUI ui)
    {
        levelFailUI = ui;
    }

    /// <summary>
    /// Set LifeOutUI reference (called automatically by LifeOutUI)
    /// </summary>
    public void SetLifeOutUI(LifeOutUI ui)
    {
        lifeOutUI = ui;
    }

    /// <summary>
    /// Set PauseSettingUI reference (called automatically by PauseSettingUI)
    /// </summary>
    public void SetPauseSettingUI(PauseSettingUI ui)
    {
        pauseSettingUI = ui;
    }

    /// <summary>
    /// Set MoreHintUI reference (called automatically by MoreHintUI)
    /// </summary>
    public void SetMoreHintUI(MoreHintUI ui)
    {
        moreHintUI = ui;
    }

    /// <summary>
    /// Set LoadingView reference (called automatically by LoadingView)
    /// </summary>
    public void SetTutorialPanel(TutorialPanel ui)
    {
        tutorialPanel = ui;
    }

    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
