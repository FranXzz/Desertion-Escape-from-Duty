using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Estilo de boton de los paneles del menu, igual que las opciones del menu principal:
// al pasar el mouse el fondo se pone blanco, el texto y el icono oscuros, y suena el tic agudo.
// Con pintarFondo = false solo hace el tic y aclara el texto (para botones que ya cambian su color por codigo).
[RequireComponent(typeof(Selectable))]
public class BotonMenu : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
    public Image fondo;
    public Graphic[] contenido;     // textos e iconos que se oscurecen al resaltar
    public AudioSource sonidoHover;
    public bool pintarFondo = true;

    public Color fondoNormal = new Color(1f, 1f, 1f, 0.06f);
    public Color fondoResaltado = new Color(1f, 1f, 1f, 0.92f);
    public Color contenidoNormal = new Color(0.93f, 0.91f, 0.875f, 1f);
    public Color contenidoResaltado = new Color(0.1f, 0.11f, 0.12f, 1f);

    Selectable sel;
    bool resaltadoActual;
    bool interactuableAntes = true;

    // AudioListener.pause (la pausa del juego) silencia todo; ignoreListenerPause no se guarda en la escena,
    // asi que se activa aca para el tic y para los sonidos de clic que dispare este boton.
    void Awake()
    {
        sel = GetComponent<Selectable>();
        if (sonidoHover) sonidoHover.ignoreListenerPause = true;
        var b = GetComponent<Button>();
        if (b == null) return;
        for (int i = 0; i < b.onClick.GetPersistentEventCount(); i++)
            if (b.onClick.GetPersistentTarget(i) is AudioSource a) a.ignoreListenerPause = true;
    }


    void OnEnable() { interactuableAntes = sel == null || sel.IsInteractable(); Pintar(false); }

    // Sin transicion de color del Button: el estado deshabilitado se muestra aca, atenuando el contenido.
    void Update()
    {
        bool ahora = sel == null || sel.IsInteractable();
        if (ahora != interactuableAntes) { interactuableAntes = ahora; Pintar(resaltadoActual && ahora); }
    }
    void OnDisable() { Pintar(false); }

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

    public void OnPointerEnter(PointerEventData e) => Entrar();
    public void OnSelect(BaseEventData e) { if (!(e is PointerEventData)) Entrar(); }
    public void OnPointerExit(PointerEventData e) => Pintar(false);
    public void OnDeselect(BaseEventData e) => Pintar(false);

    void Entrar()
    {
        if (sel != null && !sel.IsInteractable()) return;
        Pintar(true);
        if (sonidoHover) sonidoHover.PlayOneShot(sonidoHover.clip);
    }

    void Pintar(bool resaltado)
    {
        resaltadoActual = resaltado;
        bool activo = sel == null || sel.IsInteractable();
        if (pintarFondo && fondo) fondo.color = resaltado ? fondoResaltado : fondoNormal;
        if (contenido == null) return;
        foreach (var g in contenido)
        {
            if (!g) continue;
            Color c = pintarFondo ? (resaltado ? contenidoResaltado : contenidoNormal)
                                  : (resaltado ? Color.white : contenidoNormal);
            if (!activo) c.a *= 0.35f;
            g.color = c;
        }
    }
}
