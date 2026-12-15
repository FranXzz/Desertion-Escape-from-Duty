using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Opcion del menu principal estilo lista de texto: al pasar el mouse (o seleccionarla con teclado)
// se pinta de blanco con el texto oscuro, suena un "tic" agudo y abajo se muestra su descripcion.
// Queda resaltada la ultima opcion elegida, como en los menus de consola.
[RequireComponent(typeof(Button))]
public class OpcionMenu : MonoBehaviour, IPointerEnterHandler, ISelectHandler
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

    void OnEnable()
    {
        Pintar(false);
        if (porDefecto && (actual == null || !actual.isActiveAndEnabled)) Resaltar(false);
        else if (actual == this) Pintar(true);
    }

    public void OnPointerEnter(PointerEventData e) => Resaltar(true);
    public void OnSelect(BaseEventData e) => Resaltar(true);

    void Resaltar(bool conSonido)
    {
        if (actual == this && conSonido) return; // no repetir el sonido si el mouse se mueve dentro de la misma
        if (actual != null && actual != this) actual.Pintar(false);
        actual = this;
        Pintar(true);
        if (textoDescripcion) textoDescripcion.text = descripcion;
        if (conSonido && sonidoHover) sonidoHover.PlayOneShot(sonidoHover.clip);
    }

    void Pintar(bool resaltada)
    {
        if (fondo) { var c = Color.white; c.a = resaltada ? 0.92f : 0f; fondo.color = c; }
        if (texto) texto.color = resaltada ? colorTextoResaltado : colorTexto;
    }
}
