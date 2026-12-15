using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Pantalla Customization del menú: elegir el personaje. La elección se guarda en PlayerPrefs
// y PlayerSkin la aplica al empezar la partida.
public class MenuCustomization : MonoBehaviour
{
    public Button[] botonesSkin;     // uno por skin, en el mismo orden que PlayerSkin.skins
    public TMP_Text textoElegida;    // "SELECTED: ..."
    public string[] nombres = { "SOLDIER", "SWAT" };
    public Color colorElegido = new Color(1f, 0.75f, 0.2f, 1f);
    public Color colorNormal = Color.white;

    [System.Serializable]
    public class SonidosSkin { public AudioClip[] clips; }
    public SonidosSkin[] sonidosElegir; // por skin, mismo orden; se reproduce uno al azar al elegirla (vacío = nada)
    public AudioSource fuenteVoz;       // fuera del panel, para que no se corte al volver


    void OnEnable() { Refrescar(); }

    public void Elegir(int indice)
    {
        PlayerSkin.Elegida = indice;
        Refrescar();
        ReproducirSonido(indice);
    }

    void ReproducirSonido(int indice)
    {
        if (fuenteVoz == null || sonidosElegir == null || indice < 0 || indice >= sonidosElegir.Length) return;
        AudioClip[] clips = sonidosElegir[indice].clips;
        if (clips == null || clips.Length == 0) return;
        AudioClip c = clips[Random.Range(0, clips.Length)];
        if (c == null) return;
        fuenteVoz.Stop();
        fuenteVoz.clip = c;
        fuenteVoz.Play();
    }

    void Refrescar()
    {
        int elegida = PlayerSkin.Elegida;
        if (botonesSkin != null)
            for (int i = 0; i < botonesSkin.Length; i++)
                if (botonesSkin[i] != null && botonesSkin[i].targetGraphic != null)
                    botonesSkin[i].targetGraphic.color = i == elegida ? colorElegido : colorNormal;
        if (textoElegida != null && elegida >= 0 && elegida < nombres.Length)
            textoElegida.text = "SELECTED: " + nombres[elegida];
    }
}
