using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Pantalla Customization: carrusel de personajes. La tarjeta del centro es la que se ve grande;
// las vecinas quedan mas chicas y atenuadas a los costados. Flechas (o A/D, izquierda/derecha) para
// pasar de una en una; al cambiar suena una voz al azar de ese personaje. Confirmar (o Enter) la equipa:
// se guarda en PlayerPrefs y PlayerSkin la aplica al empezar la partida.
public class MenuCustomization : MonoBehaviour
{
    [System.Serializable]
    public class SonidosSkin { public AudioClip[] clips; }

    public string[] nombres = { "SOLDIER TAYLOR", "SOLDIER GOMEZ" };
    public SonidosSkin[] sonidosElegir; // por skin, mismo orden; una al azar al pasar a esa skin (vacio = nada)
    public AudioSource fuenteVoz;       // fuera del panel, para que no se corte al volver
    public float volumenVoz = 2.2f;     // las voces se grabaron bajas: se amplifican al reproducirlas

    [Header("Carrusel")]
    public RectTransform[] tarjetas;    // una por skin, mismo orden que PlayerSkin.skins
    public Image[] bordes;              // borde de cada tarjeta (se ilumina la del centro)
    public GameObject[] etiquetasEquipado; // cartelito EQUIPPED de cada tarjeta
    public Button flechaIzq, flechaDer, botonConfirmar;
    public TMP_Text textoConfirmar;     // CONFIRM / EQUIPPED
    public AudioSource sonidoDeslizar;  // opcional, al pasar de tarjeta

    public float separacion = 400f;
    public float escalaLado = 0.74f;
    public float alfaLado = 0.38f;
    public float suavizado = 12f;
    public Color bordeCentro = new Color(0.93f, 0.91f, 0.875f, 0.9f);
    public Color bordeLado = new Color(1f, 1f, 1f, 0.16f);

    int actual;

    void OnEnable()
    {
        actual = Mathf.Clamp(PlayerSkin.Elegida, 0, Cantidad - 1);
        Ubicar(true);
        Refrescar();
    }

    int Cantidad => tarjetas != null && tarjetas.Length > 0 ? tarjetas.Length : Mathf.Max(1, nombres.Length);

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Anterior();
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Siguiente();
        else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Confirmar();
        Ubicar(false);
    }

    public void Anterior() { IrA(actual - 1); }
    public void Siguiente() { IrA(actual + 1); }

    public void IrA(int indice)
    {
        indice = Mathf.Clamp(indice, 0, Cantidad - 1);
        if (indice == actual) return;
        actual = indice;
        if (sonidoDeslizar != null) sonidoDeslizar.PlayOneShot(sonidoDeslizar.clip);
        ReproducirSonido(actual);
        Refrescar();
    }

    public void Confirmar()
    {
        if (PlayerSkin.Elegida == actual) return;
        PlayerSkin.Elegida = actual;
        Refrescar();
    }

    // Compatibilidad: elegir directamente una skin (la muestra y la equipa).
    public void Elegir(int indice)
    {
        IrA(indice);
        Confirmar();
    }

    void Ubicar(bool alInstante)
    {
        if (tarjetas == null) return;
        float t = alInstante ? 1f : 1f - Mathf.Exp(-suavizado * Time.unscaledDeltaTime);
        for (int i = 0; i < tarjetas.Length; i++)
        {
            RectTransform r = tarjetas[i];
            if (r == null) continue;
            float off = i - actual;
            float dist = Mathf.Abs(off);
            Vector2 pos = new Vector2(off * separacion, 0f);
            float esc = dist < 0.5f ? 1f : escalaLado;
            float alfa = dist < 0.5f ? 1f : (dist < 1.5f ? alfaLado : 0f);
            r.anchoredPosition = Vector2.Lerp(r.anchoredPosition, pos, t);
            r.localScale = Vector3.Lerp(r.localScale, Vector3.one * esc, t);
            CanvasGroup g = r.GetComponent<CanvasGroup>();
            if (g != null) { g.alpha = Mathf.Lerp(g.alpha, alfa, t); g.blocksRaycasts = dist < 1.5f; }
            if (bordes != null && i < bordes.Length && bordes[i] != null)
                bordes[i].color = Color.Lerp(bordes[i].color, dist < 0.5f ? bordeCentro : bordeLado, t);
        }
    }

    void Refrescar()
    {
        int elegida = PlayerSkin.Elegida;
        if (tarjetas != null && actual < tarjetas.Length && tarjetas[actual] != null) tarjetas[actual].SetAsLastSibling();
        if (etiquetasEquipado != null)
            for (int i = 0; i < etiquetasEquipado.Length; i++)
                if (etiquetasEquipado[i] != null) etiquetasEquipado[i].SetActive(i == elegida);
        if (flechaIzq != null) flechaIzq.interactable = actual > 0;
        if (flechaDer != null) flechaDer.interactable = actual < Cantidad - 1;
        bool yaEquipada = actual == elegida;
        if (botonConfirmar != null) botonConfirmar.interactable = !yaEquipada;
        if (textoConfirmar != null) textoConfirmar.text = yaEquipada ? "EQUIPPED" : "CONFIRM";
    }

    void ReproducirSonido(int indice)
    {
        if (fuenteVoz == null || sonidosElegir == null || indice < 0 || indice >= sonidosElegir.Length) return;
        AudioClip[] clips = sonidosElegir[indice].clips;
        if (clips == null || clips.Length == 0) return;
        AudioClip c = clips[Random.Range(0, clips.Length)];
        if (c == null) return;
        fuenteVoz.Stop();
        fuenteVoz.PlayOneShot(c, volumenVoz);
    }
}
