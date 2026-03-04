using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("🎵 Sound Clips")]

    public AudioClip snakeMoveClip;
    public AudioClip[] snakeCollisionClip;
    public AudioClip[] snakeEscapeClip;
    public AudioClip snakeHintClip;

    public AudioClip winClip;
    public AudioClip loseClip;
    public AudioClip reviveClip;
    public AudioClip getRewardClip;
    public AudioClip firewordClip;
    public AudioClip backgroundMusic;
    public AudioClip buttonClickClip;
    private AudioSource sfxSource;
    private AudioSource musicSource;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.clip = backgroundMusic;
        musicSource.volume = 0.5f;
        musicSource.Play();

        LoadSettings();
    }

    /// <summary>
    /// play sfx
    /// </summary>
    public void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (clip != null && IsSFXEnabled())
        {
            sfxSource.PlayOneShot(clip, volume);
        }
    }

    /// <summary>
    /// load sound settings
    /// </summary>
    private void LoadSettings()
    {
        SetMusicEnabled(IsMusicEnabled());
        SetSFXEnabled(IsSFXEnabled());
    }

    /// <summary>
    /// toggle music
    /// </summary>
    public void ToggleMusic()
    {
        bool isOn = !IsMusicEnabled();
        SetMusicEnabled(isOn);
    }

    /// <summary>
    /// toggle sound
    /// </summary>
    public void ToggleSound()
    {
        bool isOn = !IsSFXEnabled();
        SetSFXEnabled(isOn);
    }

    /// <summary>
    /// toggle vibration
    /// </summary>
    public void ToggleVibration()
    {
        bool isOn = !IsVibrationEnabled();
        SetVibrationEnabled(isOn);
    }

    /// <summary>
    /// check music status
    /// </summary>
    public bool IsMusicEnabled()
    {
        return PlayerPrefs.GetInt("MusicEnabled", 1) == 1;
    }

    /// <summary>
    /// check sound status
    /// </summary>
    public bool IsSFXEnabled()
    {
        return PlayerPrefs.GetInt("SFXEnabled", 1) == 1;
    }

    /// <summary>
    /// check vibration status
    /// </summary>
    public bool IsVibrationEnabled()
    {
        return PlayerPrefs.GetInt("VibrationEnabled", 1) == 1;
    }

    /// <summary>
    /// toggle music
    /// </summary>
    private void SetMusic(bool isOn)
    {
        if (musicSource != null)
        {
            musicSource.mute = !isOn;
        }
    }

    /// <summary>
    /// toggle sound
    /// </summary>
    private void SetSound(bool isOn)
    {
        if (sfxSource != null)
        {
            sfxSource.mute = !isOn;
        }
    }

    /// <summary>
    /// toggle vibration
    /// </summary>
    private void SetVibration(bool isOn)
    {
        if (!isOn)
        {
            Handheld.Vibrate();
        }
    }

    public void SetMusicEnabled(bool isEnabled)
    {
        PlayerPrefs.SetInt("MusicEnabled", isEnabled ? 1 : 0);
        PlayerPrefs.Save();

        if (musicSource != null)
        {
            musicSource.mute = !isEnabled;
        }
    }

    public void SetSFXEnabled(bool isEnabled)
    {
        PlayerPrefs.SetInt("SFXEnabled", isEnabled ? 1 : 0);
        PlayerPrefs.Save();

        if (sfxSource != null)
        {
            sfxSource.mute = !isEnabled;
        }
    }

    public void SetVibrationEnabled(bool isEnabled)
    {
        PlayerPrefs.SetInt("VibrationEnabled", isEnabled ? 1 : 0);
        PlayerPrefs.Save();

        if (isEnabled)
        {
            Handheld.Vibrate();
        }
    }
}