using System;
using System.Collections;
using UnityEngine;
using static GameEvents;

[Serializable]
public struct SoundData
{
    public SfxType Type;
    public AudioClip Clip;
    [Range(0f, 1f)] public float Volume;
    [Tooltip("Ayni sesin ust uste binmesini engellemek icin minimum sure (sn). Orn: 0.05")]
    public float Cooldown;
}

[Serializable]
public struct MusicData
{
    public MusicType Type;
    public AudioClip Clip;
    [Range(0f, 1f)] public float Volume;
    public bool Loop;
}

[RequireComponent(typeof(AudioSource))]
[DefaultExecutionOrder(-1)]
public class SoundManager : MonoBehaviour
{
    private static SoundManager _instance;

    [Header("SFX")]
    [SerializeField, Range(0f, 1f)] private float _sfxVolume = 1f;
    [SerializeField] private SoundData[] _soundDataArray;

    [Header("Music")]
    [SerializeField] private MusicData[] _musicDataArray;
    [SerializeField, Range(0f, 1f)] private float _musicVolume = 1f;
    [SerializeField] private float _fadeDuration = 1f;
    [SerializeField] private bool _playMainThemeOnStart = true;

    private AudioSource _sfxSource;
    private AudioSource _pitchedSfxSource;
    private AudioSource _comboSfxSource;
    private AudioSource _musicSource;

    private AudioClip[] _clips;
    private float[] _cooldowns;
    private float[] _lastPlayedTimes;
    private float[] _sfxVolumes;

    private AudioClip[] _musicClips;
    private float[] _musicVolumes;
    private bool[] _musicLoops;
    private MusicType _currentMusic = MusicType.COUNT;
    private Coroutine _fadeCoroutine;
    private Coroutine _comboSfxCoroutine;

    public float MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Mathf.Clamp01(value);
            if (_fadeCoroutine == null && _musicSource != null && _currentMusic != MusicType.COUNT)
                _musicSource.volume = _musicVolumes[(int)_currentMusic] * _musicVolume;
        }
    }

    public float SfxVolume
    {
        get => _sfxVolume;
        set => _sfxVolume = Mathf.Clamp01(value);
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        SetupSources();
        InitSfxArrays();
        InitMusicArrays();
        LoadSavedVolumes();
    }

    private void Start()
    {
        if (_playMainThemeOnStart && _musicClips[(int)MusicType.MainTheme] != null)
            OnPlayMusic(MusicType.MainTheme);
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    private void OnEnable()
    {
        GameSounds.OnPlaySound += OnPlaySound;
        GameSounds.OnPlayPitchedSound += OnPlayPitchedSound;
        GameSounds.OnPlayComboSound += PlayComboSound;
        GameSounds.OnStopSfx += OnStopSfx;
        GameSounds.OnPlayMusic += OnPlayMusic;
        GameSounds.OnStopMusic += OnStopMusic;
        GameSounds.OnSfxVolumeChanged += OnSfxSliderChanged;
        GameSounds.OnMusicVolumeChanged += OnMusicSliderChanged;

        // Mevcut oyun event'lerine otomatik baglanti
        GameEvents.OnStateChanged += HandleStateChanged;
        GameEvents.OnGumEaten += HandleGumEaten;
        GameEvents.OnHandScored += HandleHandScored;
        GameEvents.OnRoomViewChanged += HandleRoomViewChanged;
    }

    private void OnDisable()
    {
        GameSounds.OnPlaySound -= OnPlaySound;
        GameSounds.OnPlayPitchedSound -= OnPlayPitchedSound;
        GameSounds.OnPlayComboSound -= PlayComboSound;
        GameSounds.OnStopSfx -= OnStopSfx;
        GameSounds.OnPlayMusic -= OnPlayMusic;
        GameSounds.OnStopMusic -= OnStopMusic;
        GameSounds.OnSfxVolumeChanged -= OnSfxSliderChanged;
        GameSounds.OnMusicVolumeChanged -= OnMusicSliderChanged;

        GameEvents.OnStateChanged -= HandleStateChanged;
        GameEvents.OnGumEaten -= HandleGumEaten;
        GameEvents.OnHandScored -= HandleHandScored;
        GameEvents.OnRoomViewChanged -= HandleRoomViewChanged;
    }

    private void HandleStateChanged(GameState state)
    {
        if (state == GameState.GameOver)
        {
            OnPlaySound(SfxType.GameOver);
            OnStopMusic(true);
        }
        else if (state == GameState.Victory)
        {
            OnPlaySound(SfxType.Victory);
        }
    }

    private void HandleGumEaten(GumData gum, bool isSafe, int coinDelta)
    {
        if (!gum.IsNegative)
            OnPlaySound(SfxType.EatGood);
        else if (isSafe)
            OnPlaySound(SfxType.EatBadSafe);
        else
            OnPlaySound(SfxType.EatBadPenalty);
    }

    private void HandleHandScored(int _)
    {
        OnPlaySound(SfxType.HandScored);
    }

    private void HandleRoomViewChanged(RoomView _)
    {
        OnPlaySound(SfxType.RoomSwitch);
    }

    private void OnStopSfx()
    {
        if (_comboSfxCoroutine != null)
        {
            StopCoroutine(_comboSfxCoroutine);
            _comboSfxCoroutine = null;
        }

        _sfxSource.Stop();
        _pitchedSfxSource.Stop();
        _comboSfxSource.Stop();
    }

    private void OnPlaySound(SfxType soundType)
    {
        int i = (int)soundType;
        if (!CanPlaySfx(i, soundType)) return;

        _lastPlayedTimes[i] = Time.unscaledTime;
        _sfxSource.PlayOneShot(_clips[i], _sfxVolumes[i] * _sfxVolume);
    }

    private void OnPlayPitchedSound(SfxType soundType, float pitch)
    {
        int i = (int)soundType;
        if (!CanPlaySfx(i, soundType)) return;

        _lastPlayedTimes[i] = Time.unscaledTime;
        _pitchedSfxSource.pitch = pitch;
        _pitchedSfxSource.PlayOneShot(_clips[i], _sfxVolumes[i] * _sfxVolume);
    }

    public void PlayComboSound(SfxType soundType, int comboCount)
    {
        int i = (int)soundType;
        if (!CanPlaySfx(i, soundType)) return;

        _lastPlayedTimes[i] = Time.unscaledTime;

        if (_comboSfxCoroutine != null)
            StopCoroutine(_comboSfxCoroutine);

        float playDuration = Mathf.Clamp(0.12f + (comboCount * 0.08f), 0.12f, _clips[i].length);
        float pitch = Mathf.Clamp(1f + (comboCount * 0.06f), 1f, 1.6f);

        _comboSfxCoroutine = StartCoroutine(PlayTimedSfxRoutine(_clips[i], _sfxVolumes[i] * _sfxVolume, pitch, playDuration));
    }

    private bool CanPlaySfx(int index, SfxType soundType)
    {
        if (index < 0 || index >= _clips.Length || _clips[index] == null)
            return false;

        return Time.unscaledTime - _lastPlayedTimes[index] >= _cooldowns[index];
    }

    private void SetupSources()
    {
        _sfxSource = GetComponent<AudioSource>();
        ConfigureSource(_sfxSource);

        _pitchedSfxSource = gameObject.AddComponent<AudioSource>();
        ConfigureSource(_pitchedSfxSource);

        _comboSfxSource = gameObject.AddComponent<AudioSource>();
        ConfigureSource(_comboSfxSource);

        _musicSource = gameObject.AddComponent<AudioSource>();
        ConfigureSource(_musicSource);
        _musicSource.loop = true;
    }

    private static void ConfigureSource(AudioSource source)
    {
        source.spatialBlend = 0f;
        source.playOnAwake = false;
    }

    private void InitSfxArrays()
    {
        int count = (int)SfxType.COUNT;
        _clips = new AudioClip[count];
        _cooldowns = new float[count];
        _lastPlayedTimes = new float[count];
        _sfxVolumes = new float[count];

        for (int i = 0; i < count; i++)
            _lastPlayedTimes[i] = -100f;

        if (_soundDataArray == null) return;

        foreach (var data in _soundDataArray)
        {
            int i = (int)data.Type;
            if (i < 0 || i >= count) continue;

            _clips[i] = data.Clip;
            _cooldowns[i] = data.Cooldown;
            _sfxVolumes[i] = data.Volume > 0f ? data.Volume : 1f;
        }
    }

    private void InitMusicArrays()
    {
        int count = (int)MusicType.COUNT;
        _musicClips = new AudioClip[count];
        _musicVolumes = new float[count];
        _musicLoops = new bool[count];

        if (_musicDataArray == null) return;

        foreach (var data in _musicDataArray)
        {
            int i = (int)data.Type;
            if (i < 0 || i >= count) continue;

            _musicClips[i] = data.Clip;
            _musicVolumes[i] = data.Volume > 0f ? data.Volume : 1f;
            _musicLoops[i] = data.Loop;
        }
    }

    private void LoadSavedVolumes()
    {
        _sfxVolume = PlayerPrefs.GetFloat("SfxVolume", 1f);
        _musicVolume = PlayerPrefs.GetFloat("MusicVolume", 1f);
    }

    private void OnPlayMusic(MusicType musicType)
    {
        int i = (int)musicType;
        if (i < 0 || i >= _musicClips.Length || _musicClips[i] == null)
            return;

        if (_currentMusic == musicType && _musicSource.isPlaying)
            return;

        _currentMusic = musicType;
        _musicSource.loop = _musicLoops[i];

        if (_fadeDuration > 0f)
            FadeTo(_musicClips[i], _musicVolumes[i]);
        else
            PlayImmediate(_musicClips[i], _musicVolumes[i]);
    }

    private void OnStopMusic(bool fade)
    {
        if (fade && _fadeDuration > 0f)
            FadeOut();
        else
            _musicSource.Stop();
    }

    private void PlayImmediate(AudioClip clip, float baseVolume)
    {
        _musicSource.clip = clip;
        _musicSource.volume = baseVolume * _musicVolume;
        _musicSource.Play();
    }

    private void FadeTo(AudioClip newClip, float targetBaseVolume)
    {
        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        _fadeCoroutine = StartCoroutine(FadeRoutine(newClip, targetBaseVolume));
    }

    private void FadeOut()
    {
        if (_fadeCoroutine != null)
            StopCoroutine(_fadeCoroutine);

        _fadeCoroutine = StartCoroutine(FadeOutRoutine());
    }

    private IEnumerator FadeRoutine(AudioClip newClip, float targetBaseVolume)
    {
        if (_musicSource.isPlaying)
        {
            float startVolume = _musicSource.volume;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / _fadeDuration;
                _musicSource.volume = Mathf.Lerp(startVolume, 0f, t);
                yield return null;
            }
        }

        _musicSource.clip = newClip;
        _musicSource.volume = 0f;
        _musicSource.Play();

        float t2 = 0f;
        while (t2 < 1f)
        {
            t2 += Time.unscaledDeltaTime / _fadeDuration;
            _musicSource.volume = Mathf.Lerp(0f, targetBaseVolume * _musicVolume, t2);
            yield return null;
        }

        _musicSource.volume = targetBaseVolume * _musicVolume;
        _fadeCoroutine = null;
    }

    private IEnumerator FadeOutRoutine()
    {
        float startVolume = _musicSource.volume;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / _fadeDuration;
            _musicSource.volume = Mathf.Lerp(startVolume, 0f, t);
            yield return null;
        }

        _musicSource.Stop();
        _fadeCoroutine = null;
    }

    private IEnumerator PlayTimedSfxRoutine(AudioClip clip, float volume, float pitch, float duration)
    {
        _comboSfxSource.Stop();
        _comboSfxSource.clip = clip;
        _comboSfxSource.pitch = pitch;
        _comboSfxSource.volume = volume;
        _comboSfxSource.Play();

        float fadeTime = 0.03f;
        float waitTime = Mathf.Max(0f, duration - fadeTime);

        yield return new WaitForSecondsRealtime(waitTime);

        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.unscaledDeltaTime;
            _comboSfxSource.volume = Mathf.Lerp(volume, 0f, elapsed / fadeTime);
            yield return null;
        }

        _comboSfxSource.Stop();
        _comboSfxSource.volume = 1f;
        _comboSfxCoroutine = null;
    }

    private void OnSfxSliderChanged(float value)
    {
        SfxVolume = value;
        PlayerPrefs.SetFloat("SfxVolume", value);
    }

    private void OnMusicSliderChanged(float value)
    {
        MusicVolume = value;
        PlayerPrefs.SetFloat("MusicVolume", value);
    }
}