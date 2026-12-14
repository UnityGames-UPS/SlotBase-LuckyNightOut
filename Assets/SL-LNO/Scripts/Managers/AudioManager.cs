using System.Collections;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    internal static AudioManager Instance { get; private set; }

    private const string PrefKeyMusic    = "audio_music_enabled";
    private const string PrefKeysfx      = "audio_sfx_enabled";
    private const string PrefKeyMusicVol = "audio_music_volume";
    private const string PrefKeySfxVol   = "audio_sfx_volume";

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgMusicSource;
    [SerializeField] private AudioSource uiSource;
    [SerializeField] private AudioSource wheelSegmentSource;
    [SerializeField] private AudioSource reserveSource;
    [SerializeField] private AudioSource anticipationSource;

    [Header("Main & Reel Audio Clips")]
    [SerializeField] private AudioClip clipBgMusic;
    [SerializeField] private AudioClip clipReelSpinning;
    [SerializeField] private AudioClip clipReelStop;
    [SerializeField] private AudioClip clipTension;
    [SerializeField] private AudioClip clipCollect;

    [Header("UI Audio Clips")]
    [SerializeField] private AudioClip clipSpinButton;
    [SerializeField] private AudioClip clipBetButton;
    [SerializeField] private AudioClip clipMaxBet;
    [SerializeField] private AudioClip clipGeneralButton;
    [SerializeField] private AudioClip clipPopupOpenClose;
    [SerializeField] private AudioClip clipAutoplayOpen;

    [Header("Win Audio Clips")]
    [SerializeField] private AudioClip clipSmallWinning;
    [SerializeField] private AudioClip clipWinline;
    [SerializeField] private AudioClip clipAll777Hit;
    [SerializeField] private AudioClip clipBigWin;

    [Header("Free Games Audio Clips")]
    [SerializeField] private AudioClip clipFreeGamesIconInReel;
    [SerializeField] private AudioClip clipFreeGamesScatter;
    [SerializeField] private AudioClip clipFreeGameRewardsFinal;

    [Header("Wheel Bonus Audio Clips")]
    [SerializeField] private AudioClip clipBonusWheelScatterHit;
    [SerializeField] private AudioClip clipWheelRotating;
    [SerializeField] private AudioClip clipBonusWheelRewardsCollect;

    private bool _musicEnabled = true;
    private bool _sfxEnabled   = true;
    private float _musicVolume = 0.5f;
    private float _sfxVolume   = 1.0f;
    private Coroutine anticipationFadeCoroutine;
    private AudioSource bigWinSource;
    private bool isForceMuted = false;

    internal bool MusicEnabled => _musicEnabled;
    internal bool SfxEnabled   => _sfxEnabled;
    internal float MusicVolume => _musicVolume;
    internal float SfxVolume   => _sfxVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        _musicEnabled = PlayerPrefs.GetInt(PrefKeyMusic, 1) == 1;
        _sfxEnabled   = PlayerPrefs.GetInt(PrefKeysfx,   1) == 1;
        _musicVolume  = PlayerPrefs.GetFloat(PrefKeyMusicVol, 0.5f);
        _sfxVolume    = PlayerPrefs.GetFloat(PrefKeySfxVol,   1.0f);

        ApplyMusicVolume();
        ApplySfxVolume();
    }

    internal void SetMusicEnabled(bool on)
    {
        _musicEnabled = on;
        PlayerPrefs.SetInt(PrefKeyMusic, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxEnabled(bool on)
    {
        _sfxEnabled = on;
        PlayerPrefs.SetInt(PrefKeysfx, on ? 1 : 0);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    internal void SetMusicVolume(float volume)
    {
        _musicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeyMusicVol, _musicVolume);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    internal void SetSfxVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(PrefKeySfxVol, _sfxVolume);
        PlayerPrefs.Save();
        ApplySfxVolume();
    }

    private void ApplyMusicVolume()
    {
        if (bgMusicSource == null) return;
        bgMusicSource.volume = _musicEnabled ? _musicVolume : 0f;
    }

    private void ApplySfxVolume()
    {
        float v = _sfxEnabled ? _sfxVolume : 0f;
        if (uiSource           != null) uiSource.volume           = v;
        if (wheelSegmentSource != null) wheelSegmentSource.volume = v;
        if (reserveSource      != null) reserveSource.volume      = v;
        if (anticipationSource != null) anticipationSource.volume = v;
        if (bigWinSource       != null) bigWinSource.volume       = v;
    }

    private void PlayUISound(AudioClip clip)
    {
        if (!_sfxEnabled || clip == null) return;

        if (uiSource != null && !uiSource.isPlaying)
        {
            uiSource.PlayOneShot(clip);
        }
        else if (reserveSource != null)
        {
            reserveSource.PlayOneShot(clip);
        }
        else if (uiSource != null)
        {
            uiSource.PlayOneShot(clip);
        }
    }

    private void StopSource(AudioSource source)
    {
        if (source == null) return;
        source.Stop();
        source.loop = false;
    }

    // Background Music
    internal void PlayBgMusic()
    {
        if (bgMusicSource == null || clipBgMusic == null) return;
        if (bgMusicSource.isPlaying && bgMusicSource.clip == clipBgMusic) return;

        bgMusicSource.clip   = clipBgMusic;
        bgMusicSource.loop   = true;
        bgMusicSource.volume = _musicEnabled ? _musicVolume : 0f;
        bgMusicSource.Play();
    }

    internal void PlayMainBg()       => PlayBgMusic();
    internal void PlayFreeSpinBg()   => PlayBgMusic();
    internal void PlayWheelBonusBg() => PlayBgMusic();

    internal void StopBgMusic()
    {
        StopSource(bgMusicSource);
    }

    // UI / Button Sounds
    internal void PlayBetPlusMinus() => PlayUISound(clipBetButton);
    internal void PlayBetPlus()      => PlayBetPlusMinus();
    internal void PlayBetMinus()     => PlayBetPlusMinus();
    internal void PlayMaxBetReached() => PlayUISound(clipMaxBet != null ? clipMaxBet : clipBetButton);
    internal void PlayPrimaryActionButton() => PlayUISound(clipSpinButton != null ? clipSpinButton : clipGeneralButton);
    internal void PlaySpinStart()    => PlayPrimaryActionButton();
    internal void PlaySpinStop()     => PlayPrimaryActionButton();
    internal void PlayAutoplayStop() => PlayPrimaryActionButton();
    internal void PlayWheelStart()   => PlayPrimaryActionButton();
    internal void PlayButton()       => PlayUISound(clipGeneralButton);
    internal void PlayGeneralButtonClick() => PlayButton();
    internal void PlayPopupOpenClose() => PlayUISound(clipPopupOpenClose != null ? clipPopupOpenClose : clipGeneralButton);
    internal void PlayPopupClose()   => PlayPopupOpenClose();
    internal void PlayPopupOpen()    => PlayPopupOpenClose();
    internal void PlayAutoplayPanelOpen() => PlayUISound(clipAutoplayOpen != null ? clipAutoplayOpen : clipPopupOpenClose);

    // Collect / Take
    internal void PlayTakeButton()
    {
        PlayUISound(clipCollect);
    }

    // Reel Spinning Loop
    internal void PlaySpinningReel()
    {
        if (!_sfxEnabled || wheelSegmentSource == null || clipReelSpinning == null) return;
        if (wheelSegmentSource.isPlaying && wheelSegmentSource.clip == clipReelSpinning) return;

        wheelSegmentSource.clip   = clipReelSpinning;
        wheelSegmentSource.loop   = true;
        wheelSegmentSource.volume = _sfxVolume;
        wheelSegmentSource.Play();
    }

    internal void StopSpinningReel()
    {
        if (wheelSegmentSource != null && wheelSegmentSource.clip == clipReelSpinning)
        {
            StopSource(wheelSegmentSource);
        }
    }

    // Reel Stop
    internal void PlayReelStop()
    {
        if (!_sfxEnabled || clipReelStop == null) return;

        if (wheelSegmentSource != null)
            wheelSegmentSource.PlayOneShot(clipReelStop);
        else
            PlayUISound(clipReelStop);
    }

    // Wins
    internal void PlayNormalWin()
    {
        PlayUISound(clipSmallWinning);
    }

    internal void PlayWinline()
    {
        PlayUISound(clipWinline);
    }

    internal void PlayAll777Hit()
    {
        PlayUISound(clipAll777Hit);
    }

    internal void PlayBigWin()
    {
        if (!_sfxEnabled || clipBigWin == null) return;

        if (bigWinSource == null)
        {
            bigWinSource = gameObject.AddComponent<AudioSource>();
            bigWinSource.playOnAwake = false;
            bigWinSource.spatialBlend = 0f;
        }

        bigWinSource.Stop();
        bigWinSource.clip   = clipBigWin;
        bigWinSource.loop   = false;
        bigWinSource.volume = _sfxVolume;
        bigWinSource.Play();
    }

    internal void StopBigWin()
    {
        if (bigWinSource == null) return;
        bigWinSource.Stop();
        bigWinSource.clip = null;
    }

    // Scatters & Free Games
    internal void PlayScatterInReel()
    {
        PlayUISound(clipFreeGamesIconInReel);
    }

    internal void PlayFreeGamesScatter()
    {
        PlayUISound(clipFreeGamesScatter);
    }

    internal void PlayFreeGameRewardsFinal()
    {
        PlayUISound(clipFreeGameRewardsFinal);
    }

    // Tension / Anticipation
    internal void PlayReelTension()
    {
        StopReelTension();
        if (!_sfxEnabled || anticipationSource == null || clipTension == null) return;

        anticipationSource.clip   = clipTension;
        anticipationSource.loop   = true;
        anticipationSource.volume = _sfxVolume;
        anticipationSource.Play();
    }

    internal void FadeOutReelTension(float duration)
    {
        if (anticipationSource == null || !anticipationSource.isPlaying) return;

        if (anticipationFadeCoroutine != null)
        {
            StopCoroutine(anticipationFadeCoroutine);
        }
        anticipationFadeCoroutine = StartCoroutine(FadeOutReelTensionRoutine(duration));
    }

    internal void StopReelTension()
    {
        if (anticipationFadeCoroutine != null)
        {
            StopCoroutine(anticipationFadeCoroutine);
            anticipationFadeCoroutine = null;
        }

        if (anticipationSource == null) return;
        anticipationSource.Stop();
        anticipationSource.loop   = false;
        anticipationSource.clip   = null;
        anticipationSource.volume = _sfxEnabled ? _sfxVolume : 0f;
    }

    private IEnumerator FadeOutReelTensionRoutine(float duration)
    {
        float fadeDuration = Mathf.Max(0f, duration);
        float startVolume = anticipationSource != null ? anticipationSource.volume : 0f;

        if (fadeDuration > 0f)
        {
            float elapsed = 0f;
            while (anticipationSource != null && elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                anticipationSource.volume = Mathf.Lerp(startVolume, 0f, elapsed / fadeDuration);
                yield return null;
            }
        }

        anticipationFadeCoroutine = null;
        if (anticipationSource != null)
        {
            anticipationSource.Stop();
            anticipationSource.loop   = false;
            anticipationSource.clip   = null;
            anticipationSource.volume = _sfxEnabled ? _sfxVolume : 0f;
        }
    }

    // Wheel Bonus
    internal void PlayWheelAppear()
    {
        PlayUISound(clipBonusWheelScatterHit);
    }

    internal void PlayWheelSpin()
    {
        if (!_sfxEnabled || wheelSegmentSource == null || clipWheelRotating == null) return;
        wheelSegmentSource.clip   = clipWheelRotating;
        wheelSegmentSource.loop   = true;
        wheelSegmentSource.volume = _sfxVolume;
        wheelSegmentSource.Play();
    }

    internal void StopWheelSpin()
    {
        if (wheelSegmentSource != null && wheelSegmentSource.clip == clipWheelRotating)
        {
            StopSource(wheelSegmentSource);
        }
    }

    internal void PlayWheelSliceLand()
    {
        PlayUISound(clipBonusWheelRewardsCollect);
    }

    internal void SetMuteAll(bool forceMute)
    {
        if (forceMute == isForceMuted) return;
        isForceMuted = forceMute;

        AudioListener.volume = forceMute ? 0f : 1f;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        SetMuteAll(!hasFocus);
    }

    private void OnApplicationPause(bool isPaused)
    {
        SetMuteAll(isPaused);
    }
}
