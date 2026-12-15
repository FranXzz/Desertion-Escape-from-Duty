using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Estilo de boton de los paneles del menu, igual que las opciones del menu principal:
// al pasar el mouse el fondo se pone blanco, el texto y el icono oscuros, y suena el tic agudo.
// Con pintarFondo = false solo hace el tic y aclara el texto (para botones que ya cambian su color por codigo).
[RequireComponent(typeof(Selectable))]
public class BotonMenu : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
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

    void Awake() { sel = GetComponent<Selectable>(); }
    void OnEnable() { Pintar(false); }

    // Sin transicion de color del Button: el estado deshabilitado se muestra aca, atenuando el contenido.
    void Update()
    {
        bool ahora = sel == null || sel.IsInteractable();
        if (ahora != interactuableAntes) { interactuableAntes = ahora; Pintar(resaltadoActual && ahora); }
    }
    void OnDisable() { Pintar(false); }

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
