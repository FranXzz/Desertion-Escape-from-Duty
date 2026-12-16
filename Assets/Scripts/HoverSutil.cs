using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover sobrio para botones de paneles (estilo menus de shooter): el borde y el brillo pasan a ámbar,
// el fondo se entibia apenas, el texto se aclara y el icono se corre unos pixeles. Todo con transicion suave.
// Al apretar se achica un poco. Sin navegacion por teclado y suelta la seleccion al hacer clic (igual que BotonMenu).
[RequireComponent(typeof(Selectable))]
public class HoverSutil : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public Graphic fondo, borde, brillo;
    public Graphic[] contenido;
    public RectTransform icono;
    public Vector2 desplazamientoIcono = new Vector2(-5f, 0f);
    public AudioSource sonidoHover;

    public Color fondoNormal = new Color(0.035f, 0.04f, 0.047f, 0.97f);
    // color de hover que eligio Fran en el BACK de la leaderboard: el mismo para todos los menus rediseñados
    public static readonly Color FondoHoverMenu = new Color(0.9490196f, 0.6392157f, 0.23137255f, 0.98f);
    public Color fondoHover = FondoHoverMenu;
    public Color bordeNormal = new Color(1f, 1f, 1f, 0.18f);
    public Color bordeHover = new Color(0.949f, 0.639f, 0.227f, 0.75f);
    public Color brilloNormal = new Color(0.949f, 0.639f, 0.227f, 0.45f);
    public Color brilloHover = new Color(0.949f, 0.639f, 0.227f, 1f);
    public Color contenidoNormal = new Color(0.86f, 0.85f, 0.82f, 1f);
    public Color contenidoHover = Color.white;
    public float duracion = 0.12f;

    float t, objetivo;
    bool apretado;
    Vector2 iconoBase;
    Selectable sel;

    void Awake()
    {
        sel = GetComponent<Selectable>();
        if (icono) iconoBase = icono.anchoredPosition;
        if (sonidoHover) sonidoHover.ignoreListenerPause = true;
    }

    void Start()
    {
        var n = sel.navigation; n.mode = Navigation.Mode.None; sel.navigation = n;
    }

    void OnEnable() { t = objetivo = 0f; apretado = false; Aplicar(); }

    bool activoAntes = true;

    void Update()
    {
        bool activo = sel == null || sel.IsInteractable();
        if (!activo) objetivo = 0f;
        if (activo != activoAntes) { activoAntes = activo; Aplicar(); }
        if (Mathf.Approximately(t, objetivo) && !apretado && transform.localScale == Vector3.one) return;
        t = Mathf.MoveTowards(t, objetivo, Time.unscaledDeltaTime / Mathf.Max(0.01f, duracion));
        Aplicar();
    }

    void Aplicar()
    {
        float k = t * t * (3f - 2f * t); // suavizado
        if (fondo) fondo.color = Color.Lerp(fondoNormal, fondoHover, k);
        if (borde) borde.color = Color.Lerp(bordeNormal, bordeHover, k);
        if (brillo) brillo.color = Color.Lerp(brilloNormal, brilloHover, k);
        // deshabilitado (por ejemplo la flecha en la ultima tarjeta o EQUIPPED): contenido y brillo atenuados
        float atenuar = sel == null || sel.IsInteractable() ? 1f : 0.4f;
        if (brillo) { var c = brillo.color; c.a *= atenuar; brillo.color = c; }
        if (contenido != null) foreach (var g in contenido) if (g) { var c = Color.Lerp(contenidoNormal, contenidoHover, k); c.a *= atenuar; g.color = c; }
        if (icono) icono.anchoredPosition = iconoBase + desplazamientoIcono * k;
        float escala = apretado ? 0.97f : 1f;
        transform.localScale = Vector3.one * Mathf.MoveTowards(transform.localScale.x, escala, Time.unscaledDeltaTime * 1.5f);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (sel != null && !sel.IsInteractable()) return;
        objetivo = 1f;
        if (sonidoHover) sonidoHover.PlayOneShot(sonidoHover.clip);
    }
    public void OnPointerExit(PointerEventData e) { objetivo = 0f; apretado = false; }
    public void OnPointerDown(PointerEventData e) => apretado = true;
    public void OnPointerUp(PointerEventData e) => apretado = false;

    public void OnPointerClick(PointerEventData e)
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject)
            EventSystem.current.SetSelectedGameObject(null);
    }

    void OnDisable() { transform.localScale = Vector3.one; if (icono) icono.anchoredPosition = iconoBase; }
}
