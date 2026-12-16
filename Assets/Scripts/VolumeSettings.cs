using System;
using UnityEngine;
using UnityEngine.Audio;

public enum AudioCategoryType { Music, Effects }

// Volumen por categoría (0..1), guardado en PlayerPrefs. Los AudioCategory escuchan los cambios.
public static class VolumeSettings
{
    const string MusicKey = "VolMusica";
    const string EffectsKey = "VolEfectos";

    // Ganancia extra de TODO el mixer (en dB) para que los efectos suenen fuertes aun con el slider al 100%
    // (un AudioSource no puede pasar de volumen 1, el mixer si). La musica se compensa con el mismo valor
    // en AudioCategory, asi que su nivel no cambia: solo suben los efectos. Subir este numero = efectos mas fuertes
    // (con mas de ~9 dB los efectos mas fuertes pueden distorsionar).
    public const float EffectsBoostDb = 7f;
    public static float MusicCompensation => Mathf.Pow(10f, -EffectsBoostDb / 20f);

    // Musica y efectos arrancan en 30% la primera vez (si ya hay un valor guardado, se respeta).
    public const float DefaultMusic = 0.3f;
    public const float DefaultEffects = 0.3f;

    public static event Action Changed;

    public static float Music
    {
        get => PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    public static float Effects
    {
        get => PlayerPrefs.GetFloat(EffectsKey, DefaultEffects);
        set { PlayerPrefs.SetFloat(EffectsKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
    }

    public static float Get(AudioCategoryType type) => type == AudioCategoryType.Music ? Music : Effects;

    // Red de seguridad: todo AudioSource de la escena sin AudioCategory se toma como efecto, asi respeta el
    // slider de efectos aunque en la escena no le hayan puesto el componente (pasaba con salto, deslizar,
    // tropiezo, power ups...). La musica ya lleva su AudioCategory con categoria Music.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Instalar()
    {
        CategorizarEscena();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => CategorizarEscena();
    }

    static void CategorizarEscena()
    {
        foreach (var s in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (s.GetComponent<AudioCategory>() == null) s.gameObject.AddComponent<AudioCategory>();
    }

    // Parametro expuesto "Volumen" del master del mixer
    public static void AplicarGananciaMixer(AudioMixer mixer)
    {
        if (mixer != null) mixer.SetFloat("Volumen", EffectsBoostDb);
    }
}
