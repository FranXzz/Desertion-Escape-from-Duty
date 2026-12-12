using UnityEngine;

// Escala el volumen del AudioSource según la categoría (música o efectos) elegida en Opciones.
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
        if (source != null) source.volume = baseVolume * VolumeSettings.Get(category);
    }
}
