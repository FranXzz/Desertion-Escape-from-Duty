using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Pantalla Customization: carrusel de personajes. La tarjeta del centro es la que se ve grande;
// las vecinas quedan mas chicas y atenuadas a los costados. Flechas (o A/D, izquierda/derecha) para
// pasar de una en una; al cambiar suena una voz al azar de ese personaje.
// Tienda: las skins que no tiene muestran BUY con el precio en dog tags (deshabilitado si no alcanza).
// Los invitados no pueden comprar: ven LOG IN TO BUY y el boton abre el panel de cuenta.
// Comprada (o gratis), el boton pasa a EQUIP, y equipada a EQUIPPED. Enter solo equipa (nunca compra, para
// no gastar sin querer). La skin equipada se guarda en PlayerPrefs y PlayerSkin la aplica al empezar la partida.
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
    public TMP_Text textoConfirmar;     // BUY 10,000 / EQUIP / EQUIPPED

    [Header("Tienda")]
    public int[] precios = { 0, 10000, 10000 }; // en dog tags, mismo orden que las tarjetas; 0 = gratis
    public GameObject[] etiquetasPrecio; // opcional, por tarjeta: cartel con el precio (su TMP_Text hijo) si no la tiene; oculto si ya es suya
    public TMP_Text textoAviso;         // opcional: "NOT ENOUGH DOG TAGS" cuando no alcanza
    public AudioSource sonidoCompra;    // opcional, al comprar
    public MenuCuenta menuCuenta;       // para abrir el login si un invitado toca comprar (vacio = lo busca)
    public AudioSource sonidoDeslizar;  // opcional, al pasar de tarjeta

    public float separacion = 400f;
    public float escalaLado = 0.74f;
    public float alfaLado = 0.38f;
    public float suavizado = 12f;
    public Color bordeCentro = new Color(0.93f, 0.91f, 0.875f, 0.9f);
    public Color bordeLado = new Color(1f, 1f, 1f, 0.16f);
    [Tooltip("Brillo naranja tipo fuego de la tarjeta del centro (uno por tarjeta, mismo orden)")]
    public Image[] fuegos;
    [Tooltip("Sombra suave detras de la tarjeta del centro (una por tarjeta, mismo orden)")]
    public Image[] sombras;
    public float pulsoFuego = 1.4f;      // ciclos por segundo
    public float pulsoMinimo = 0.75f;    // alfa minimo del pulso

    int actual;

    void OnEnable()
    {
        DogTags.Cambio += Refrescar;
        CuentaJugador.CuentaCambiada += Refrescar;
        actual = Mathf.Clamp(PlayerSkin.Elegida, 0, Cantidad - 1);
        Ubicar(true);
        Refrescar();
    }

    void OnDisable() { DogTags.Cambio -= Refrescar; CuentaJugador.CuentaCambiada -= Refrescar; }

    int Precio(int i) => precios != null && i >= 0 && i < precios.Length ? Mathf.Max(0, precios[i]) : 0;
    bool Posee(int i) => Precio(i) == 0 || DogTags.Tiene(i);

    int Cantidad => tarjetas != null && tarjetas.Length > 0 ? tarjetas.Length : Mathf.Max(1, nombres.Length);

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Anterior();
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Siguiente();
        else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && Posee(actual)) Confirmar();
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

    // Boton principal: compra la skin si no la tiene; si ya es suya, la equipa.
    bool comprando;

    // La compra la cobra el servidor: mientras contesta, el boton no hace nada
    async void Comprar(int skin)
    {
        if (comprando) return;
        comprando = true;
        try
        {
            if (await DogTags.Comprar(skin, Precio(skin)) && sonidoCompra != null) sonidoCompra.PlayOneShot(sonidoCompra.clip);
        }
        finally { comprando = false; }
        if (this != null) Refrescar();
    }

    public void Confirmar()
    {
        if (!Posee(actual))
        {
            if (CuentaJugador.EsInvitado)
            {
                if (menuCuenta == null) menuCuenta = FindFirstObjectByType<MenuCuenta>(FindObjectsInactive.Include);
                if (menuCuenta != null) menuCuenta.Abrir();
                return;
            }
            Comprar(actual);
            return;
        }
        if (PlayerSkin.Elegida == actual) return;
        PlayerSkin.Elegida = actual;
        _ = NubeJugador.Guardar();
        Refrescar();
    }

    // Compatibilidad: elegir directamente una skin (la muestra y la equipa si ya es suya).
    public void Elegir(int indice)
    {
        IrA(indice);
        if (Posee(actual)) Confirmar();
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
            if (fuegos != null && i < fuegos.Length && fuegos[i] != null)
            {
                float pulso = Mathf.Lerp(pulsoMinimo, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * pulsoFuego * Mathf.PI * 2f));
                Color c = fuegos[i].color;
                c.a = alInstante ? (dist < 0.5f ? pulso : 0f) : Mathf.Lerp(c.a, dist < 0.5f ? pulso : 0f, t);
                fuegos[i].color = c;
            }
            if (sombras != null && i < sombras.Length && sombras[i] != null)
            {
                Color c = sombras[i].color;
                float objetivo = dist < 0.5f ? 1f : 0f;
                c.a = alInstante ? objetivo : Mathf.Lerp(c.a, objetivo, t);
                sombras[i].color = c;
            }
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
        if (etiquetasPrecio != null)
            for (int i = 0; i < etiquetasPrecio.Length; i++)
                if (etiquetasPrecio[i] != null)
                {
                    etiquetasPrecio[i].SetActive(!Posee(i));
                    TMP_Text t = etiquetasPrecio[i].GetComponentInChildren<TMP_Text>(true);
                    if (t != null) t.text = Formato(Precio(i));
                }

        bool posee = Posee(actual);
        bool yaEquipada = posee && actual == elegida;
        bool invitado = CuentaJugador.EsInvitado;
        bool alcanza = DogTags.Saldo >= Precio(actual);
        if (botonConfirmar != null) botonConfirmar.interactable = posee ? !yaEquipada : (invitado || alcanza);
        if (textoConfirmar != null)
            textoConfirmar.text = posee ? (yaEquipada ? "EQUIPPED" : "EQUIP")
                                : invitado ? "LOG IN TO BUY  " + Formato(Precio(actual))
                                : "BUY  " + Formato(Precio(actual));
        if (textoAviso != null)
        {
            textoAviso.gameObject.SetActive(!posee && !invitado && !alcanza);
            textoAviso.text = "NOT ENOUGH DOG TAGS";
        }
    }

    public static string Formato(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

    void ReproducirSonido(int indice)
    {
        if (fuenteVoz == null || sonidosElegir == null || indice < 0 || indice >= sonidosElegir.Length) return;
        AudioClip[] clips = sonidosElegir[indice].clips;
        if (clips == null || clips.Length == 0) return;
        AudioClip c = clips[SiguienteClip(indice, clips.Length)];
        if (c == null) return;
        fuenteVoz.Stop();
        fuenteVoz.PlayOneShot(c, volumenVoz);
    }

    // Mazo por personaje: pasan todos los audios en orden mezclado antes de repetir, y nunca el mismo dos veces seguidas
    readonly System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>> mazos = new System.Collections.Generic.Dictionary<int, System.Collections.Generic.List<int>>();
    readonly System.Collections.Generic.Dictionary<int, int> ultimoClip = new System.Collections.Generic.Dictionary<int, int>();

    int SiguienteClip(int skin, int cantidad)
    {
        if (cantidad <= 1) return 0;
        if (!mazos.TryGetValue(skin, out var mazo)) mazos[skin] = mazo = new System.Collections.Generic.List<int>();
        int ultimo = ultimoClip.TryGetValue(skin, out var u) ? u : -1;
        if (mazo.Count == 0)
        {
            for (int i = 0; i < cantidad; i++) mazo.Add(i);
            for (int i = mazo.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (mazo[i], mazo[j]) = (mazo[j], mazo[i]); }
            if (mazo[0] == ultimo) { int j = Random.Range(1, mazo.Count); (mazo[0], mazo[j]) = (mazo[j], mazo[0]); }
        }
        int sig = mazo[0];
        mazo.RemoveAt(0);
        ultimoClip[skin] = sig;
        return sig;
    }
}
