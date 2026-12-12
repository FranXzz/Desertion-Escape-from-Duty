using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Muestra el valor del slider como porcentaje (por ejemplo "80%").
public class SliderValueLabel : MonoBehaviour
{
    public Slider slider;
    public TextMeshProUGUI label;

    void OnEnable()
    {
        if (slider == null) return;
        slider.onValueChanged.AddListener(Refresh);
        Refresh(slider.value);
    }

    void OnDisable()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(Refresh);
    }

    void Start() { if (slider != null) Refresh(slider.value); }

    void Refresh(float v)
    {
        if (label == null) return;
        float t = Mathf.InverseLerp(slider.minValue, slider.maxValue, v);
        label.text = Mathf.RoundToInt(t * 100f) + "%";
    }
}
