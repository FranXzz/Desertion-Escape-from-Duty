using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Opcion del menu principal estilo lista de texto: al pasar el mouse (o seleccionarla con teclado)
// se pinta de blanco con el texto oscuro, suena un "tic" agudo y abajo se muestra su descripcion.
// Queda resaltada la ultima opcion elegida, como en los menus de consola.
[RequireComponent(typeof(Button))]
public class OpcionMenu : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, ISelectHandler
{
    [TextArea] public string descripcion;
    public Image fondo;
    public TMP_Text texto;
    public TMP_Text textoDescripcion; // compartido por todas las opciones
    public AudioSource sonidoHover;

    public Color colorTexto = new Color(0.93f, 0.91f, 0.875f, 1f);
    public Color colorTextoResaltado = new Color(0.1f, 0.11f, 0.12f, 1f);

    static OpcionMenu actual;

    public bool porDefecto; // la que arranca resaltada
    public float margen = 18f; // espacio a cada lado del texto dentro del recuadro blanco

    // AudioListener.pause (la pausa del juego) silencia todo; ignoreListenerPause no se guarda en la escena,
    // asi que se activa aca para el tic y para los sonidos de clic que dispare este boton.
    void Awake()
    {
        if (sonidoHover) sonidoHover.ignoreListenerPause = true;
        var b = GetComponent<Button>();
        if (b == null) return;
        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
            if (b.onClick.GetPersistentTarget(i) is AudioSource a) a.ignoreListenerPause = true;
    }

    void OnEnable()
    {
        AjustarAncho();
        Pintar(false);
        if (porDefecto && (actual == null || !actual.isActiveAndEnabled)) Resaltar(false);
        else if (actual == this) Pintar(true);
    }

    // Los menus se usan con el mouse. Si el boton queda "seleccionado" despues del clic, el EventSystem
    // lo vuelve a apretar con Espacio/Enter y las flechas lo mueven entre opciones; en el juego eso son
    // las teclas de saltar y deslizarse (por ejemplo: reanudar y al saltar volver al menu principal).
    // Por eso: sin navegacion por teclado y se suelta la seleccion apenas se hace clic.
    void Start()
    {
        var s = GetComponent<Selectable>();
        if (s != null) { var n = s.navigation; n.mode = Navigation.Mode.None; s.navigation = n; }
    }

    public void OnPointerClick(PointerEventData e)
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    public void OnPointerEnter(PointerEventData e) => Resaltar(true);
    public void OnSelect(BaseEventData e) => Resaltar(true);

    // Resaltada sin sonido (la leaderboard marca su opcion mientras esta abierta)
    public void Fijar() => Resaltar(false);

    void Resaltar(bool conSonido)
    {
        if (actual == this && conSonido) return; // no repetir el sonido si el mouse se mueve dentro de la misma
        if (actual != null && actual != this) actual.Pintar(false);
        actual = this;
        Pintar(true);
        if (textoDescripcion) textoDescripcion.text = descripcion;
        if (conSonido && sonidoHover) sonidoHover.PlayOneShot(sonidoHover.clip);
    }

    // El ancho del recuadro (y del area que detecta el mouse) se calcula con el texto ya cargado,
    // asi no depende de un valor guardado en la escena que puede quedar mal si el panel estaba oculto.
    void AjustarAncho()
    {
        if (!texto) return;
        texto.ForceMeshUpdate();
        float ancho = texto.GetPreferredValues(texto.text, 10000f, 10000f).x + margen * 2f;
        var rt = (RectTransform)transform;
        rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, ancho);
    }

    void Pintar(bool resaltada)
    {
        if (fondo) { var c = Color.white; c.a = resaltada ? 0.92f : 0f; fondo.color = c; }
        if (texto) texto.color = resaltada ? colorTextoResaltado : colorTexto;
    }
}
