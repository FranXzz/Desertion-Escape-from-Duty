using UnityEngine;

// Escala el volumen del AudioSource según la categoría (música o efectos) elegida en Opciones.
// Los efectos reciben ademas la ganancia del mixer (VolumeSettings.EffectsBoostDb); la musica se compensa
// para que su volumen no cambie.
[RequireComponent(typeof(AudioSource))]
public class AudioCategory : MonoBehaviour
{
    public AudioCategoryType category = AudioCategoryType.Effects;

    AudioSource source;
    float baseVolume;

    void Awake()
    {
        source = GetComponent<AudioSource>();
        baseVolume = source.volume;
    }

    void OnEnable()
    {
        VolumeSettings.Changed += Apply;
        Apply();
    }

    void OnDisable() => VolumeSettings.Changed -= Apply;

    void Apply()
    {
        if (source == null) return;
        var grupo = source.outputAudioMixerGroup;
        bool enMixer = grupo != null;
        if (enMixer) VolumeSettings.AplicarGananciaMixer(grupo.audioMixer);
        float comp = category == AudioCategoryType.Music && enMixer ? VolumeSettings.MusicCompensation : 1f;
        source.volume = baseVolume * VolumeSettings.Get(category) * comp;
    }
}
