using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting.FullSerializer.Internal;

public class MenuOpciones : MonoBehaviour
{

    [SerializeField] private AudioMixer audioMixer;
    public TMP_Dropdown resolutionDropdown;
    [UnityEngine.Serialization.FormerlySerializedAs("volumeSlider")]
    public Slider musicSlider; // slider de musica
    public Slider sfxSlider;   // slider de efectos de sonido

    private List<Resolution> uniqueResolutions = new List<Resolution>(); // Lista de resoluciones �nicas

    public TMP_Dropdown fpsDropdown; // Dropdown para el limitador de FPS
    [Tooltip("Panel con la estetica nueva (filas intercaladas, tarjeta biselada). Lo marca Tools/Remaster/Menu/Estilo settings")]
    public bool estiloBiselado;
    public static readonly Color FilaOscura = new Color32(0, 0, 0, 80), FilaClara = new Color32(70, 70, 70, 5);
    private List<int> fpsOptions = new List<int> { 60, 144, 240, 360, 0 }; // Opciones de FPS

    void Start()
    {
        SetupFPSOptions();
        LoadFPSLimit(); // 
#if UNITY_WEBGL && !UNITY_EDITOR
        OcultarResolucion(); // en web el canvas sigue al tamaño de la pagina: elegir resolucion no hace nada
#else
        LoadResolutionSettings();
#endif
        LoadVolumeSettings();
        KeybindsMenu.Instalar(this); // boton KEYBINDS + su submenu, armados por codigo con el estilo de este panel

    }

   

    void LoadResolutionSettings()
    {
        Resolution currentResolution = Screen.currentResolution;
        Resolution[] resolutions = Screen.resolutions;
        HashSet<string> resolutionOptionsSet = new HashSet<string>();
        resolutionDropdown.ClearOptions();

        foreach (Resolution resolution in resolutions)
        {
            string resolutionString = resolution.width + "x" + resolution.height;
            if (!resolutionOptionsSet.Contains(resolutionString))
            {
                resolutionOptionsSet.Add(resolutionString);
                uniqueResolutions.Add(resolution);
            }
        }

        List<string> resolutionOptions = new List<string>();
        foreach (Resolution resolution in uniqueResolutions)
        {
            resolutionOptions.Add(resolution.width + "x" + resolution.height);
        }

        resolutionDropdown.AddOptions(resolutionOptions);

        int currentResolutionIndex = uniqueResolutions.FindIndex(res => res.width == currentResolution.width && res.height == currentResolution.height);
        if (currentResolutionIndex != -1)
        {
            resolutionDropdown.value = currentResolutionIndex;
            resolutionDropdown.RefreshShownValue();
        }

        if (PlayerPrefs.HasKey("ResolutionIndex"))
        {
            int savedResolutionIndex = PlayerPrefs.GetInt("ResolutionIndex");
            // la lista de resoluciones cambia segun el monitor: un indice viejo podia quedar fuera de rango y cortar el Start
            if (savedResolutionIndex < 0 || savedResolutionIndex >= uniqueResolutions.Count) return;
            resolutionDropdown.value = savedResolutionIndex;
            Resolution selectedResolution = uniqueResolutions[savedResolutionIndex];
            Screen.SetResolution(selectedResolution.width, selectedResolution.height, Screen.fullScreen);
        }
    }

    void LoadVolumeSettings()
    {
        // El volumen ahora va por categoria (VolumeSettings); el master del mixer lleva la ganancia de los efectos.
        VolumeSettings.AplicarGananciaMixer(audioMixer); // ganancia extra para los efectos (la musica se compensa en AudioCategory)
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(VolumeSettings.Music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(VolumeSettings.Effects);
    }

    // Saca el titulo y el dropdown de resolucion, sube el limitador de FPS a su lugar y achica la tarjeta lo mismo.
    void OcultarResolucion()
    {
        if (resolutionDropdown == null) return;
        var rtRes = (RectTransform)resolutionDropdown.transform;
        // estetica nueva: cada ajuste es una fila de una lista; se esconde la fila, se achica la tarjeta
        // y se vuelven a intercalar los colores de las filas que quedan
        var filaRes = rtRes.parent.GetComponent<LayoutElement>();
        if (filaRes != null)
        {
            var lista = filaRes.transform.parent;
            filaRes.gameObject.SetActive(false);
            var tarjeta = (RectTransform)lista.parent;
            tarjeta.sizeDelta -= new Vector2(0f, filaRes.preferredHeight);
            int n = 0;
            foreach (Transform f in lista)
                if (f.gameObject.activeSelf && f.TryGetComponent(out Image img)) img.color = n++ % 2 == 0 ? FilaOscura : FilaClara;
            return;
        }
        var card = rtRes.parent;
        var titulo = card.Find("TextRes");
        float yTitulo = titulo != null ? ((RectTransform)titulo).anchoredPosition.y : rtRes.anchoredPosition.y + 40f;
        var fpsTitulo = card.Find("TextFpsLimit");
        float salto = fpsTitulo != null ? yTitulo - ((RectTransform)fpsTitulo).anchoredPosition.y : 116f;
        if (titulo != null) titulo.gameObject.SetActive(false);
        rtRes.gameObject.SetActive(false);
        foreach (RectTransform hijo in card)
        {
            if (!hijo.gameObject.activeSelf || hijo.anchorMax.y < 0.5f) continue; // los botones van anclados abajo
            if (hijo.anchoredPosition.y < yTitulo - 1f) hijo.anchoredPosition += new Vector2(0f, salto);
        }
        var rtCard = (RectTransform)card;
        rtCard.sizeDelta -= new Vector2(0f, salto);
    }

    public void SetResolution(int resolutionIndex)
    {
        PlayerPrefs.SetInt("ResolutionIndex", resolutionIndex);
        if (resolutionIndex >= 0 && resolutionIndex < uniqueResolutions.Count)
        {
            Resolution selectedResolution = uniqueResolutions[resolutionIndex];
            Screen.SetResolution(selectedResolution.width, selectedResolution.height, Screen.fullScreen);
        }
    }

    public void CambiarMusica(float valor)
    {
        VolumeSettings.Music = valor;
    }

    public void CambiarEfectos(float valor)
    {
        VolumeSettings.Effects = valor;
    }


    // M�todo para inicializar el selector de FPS
    private void SetupFPSOptions()
    {
        // Llenar el Dropdown de FPS con las opciones
        fpsDropdown.ClearOptions();
        List<string> fpsLabels = fpsOptions.ConvertAll(fps => fps == 0 ? "UNLIMITED" : fps + " FPS");
        fpsDropdown.AddOptions(fpsLabels);

        // Cargar FPS guardado o establecer un valor por defecto
        int savedFPS = PlayerPrefs.GetInt("FPSLimit", 240);
        Application.targetFrameRate = ToTargetFrameRate(savedFPS);

        // Actualizar el Dropdown al valor guardado
        int index = fpsOptions.IndexOf(savedFPS);
        if (index != -1)
        {
            fpsDropdown.value = index;
        }

        // Asignar evento al cambiar la opci�n del Dropdown
        fpsDropdown.onValueChanged.AddListener(SetFPSLimit);
    }

    public void SetFPSLimit(int index)
    {
        int selectedFPS = fpsOptions[index];
        QualitySettings.vSyncCount = 0;  // Desactiva VSync para que el l�mite de FPS funcione correctamente.
        Application.targetFrameRate = ToTargetFrameRate(selectedFPS);

        PlayerPrefs.SetInt("FPSLimit", selectedFPS);
    }

    // "UNLIMITED" se guarda como 0, pero para Unity sin limite es -1 (0 no es un valor valido).
    static int ToTargetFrameRate(int fps) { return fps <= 0 ? -1 : fps; }

    void LoadFPSLimit()
    {
        if (PlayerPrefs.HasKey("FPSLimit"))
        {
            int savedFPS = PlayerPrefs.GetInt("FPSLimit");
            QualitySettings.vSyncCount = 0;  // Asegurar que VSync est� desactivado
            Application.targetFrameRate = ToTargetFrameRate(savedFPS);

            // Convertir la lista fpsOptions a un array para usar Array.IndexOf
            int[] fpsArray = fpsOptions.ToArray();

            // Asegurar que el Dropdown muestre la opci�n correcta
            int dropdownIndex = System.Array.IndexOf(fpsArray, savedFPS);
            if (dropdownIndex != -1)
            {
                fpsDropdown.value = dropdownIndex;
                fpsDropdown.RefreshShownValue();
            }
        }
    }


}