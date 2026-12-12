using System;
using UnityEngine;

public enum AudioCategoryType { Music, Effects }

// Volumen por categoría (0..1), guardado en PlayerPrefs. Los AudioCategory escuchan los cambios.
public static class VolumeSettings
{
    const string MusicKey = "VolMusica";
    const string EffectsKey = "VolEfectos";

    public static event Action Changed;

    public static float Music
    {
        get => PlayerPrefs.GetFloat(MusicKey, 0.8f);
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    public static float Effects
    {
        get => PlayerPrefs.GetFloat(EffectsKey, 0.8f);
        set { PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    public static float Get(AudioCategoryType type) => type == AudioCategoryType.Music ? Music : Effects;
}
