using System;

public enum SfxType
{
    ButtonClick,
    LeverPull,
    BallDrop,
    BallBounce,
    EatGood,
    EatBadSafe,
    EatBadPenalty,
    HandScored,
    MachineCrush,
    ShopBuy,
    ShopReroll,
    ShopRemove,
    RoomSwitch,
    GameOver,
    Victory,
    GoodGumReveal,
    BadGumReveal,
    TrayDispense,
    CoinReward,
    ButtonDenied,
    COUNT
}

public enum MusicType
{
    MainTheme,
    COUNT
}

public static class GameSounds
{
    public static event Action<SfxType> OnPlaySound;
    public static event Action<SfxType, float> OnPlayPitchedSound;
    public static event Action<SfxType, int> OnPlayComboSound;
    public static event Action OnStopSfx;
    public static event Action<MusicType> OnPlayMusic;
    public static event Action<bool> OnStopMusic;
    public static event Action<float> OnSfxVolumeChanged;
    public static event Action<float> OnMusicVolumeChanged;

    public static void Play(SfxType type) => OnPlaySound?.Invoke(type);
    public static void PlayPitched(SfxType type, float pitch) => OnPlayPitchedSound?.Invoke(type, pitch);
    public static void PlayCombo(SfxType type, int comboCount) => OnPlayComboSound?.Invoke(type, comboCount);
    public static void StopSfx() => OnStopSfx?.Invoke();
    public static void PlayMusic(MusicType type) => OnPlayMusic?.Invoke(type);
    public static void StopMusic(bool fade = true) => OnStopMusic?.Invoke(fade);
    public static void SetSfxVolume(float value) => OnSfxVolumeChanged?.Invoke(value);
    public static void SetMusicVolume(float value) => OnMusicVolumeChanged?.Invoke(value);
}