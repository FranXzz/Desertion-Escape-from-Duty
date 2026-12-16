using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Panel que se abre sobre el menu principal usandolo de fondo (como la leaderboard): mientras esta abierto
// el menu principal sigue activo con otro titulo y subtitulo, se esconden las partes que no van
// y el fondo pasa con un fundido a su version desenfocada. Al cerrar, todo vuelve como estaba.
// Con soloFondo (ventanas como la de cuenta o la del nick, que se abren encima de otro panel) solo desenfoca.
public class ModoMenuFondo : MonoBehaviour
{
    public GameObject menuPrincipal;
    public TMP_Text titulo, subtitulo;
    public string textoTitulo = "CUSTOMIZATION", textoSubtitulo = "SELECT YOUR SKIN";
    public GameObject[] ocultar;      // opciones del menu, record, descripcion...
    public Graphic fondoBlur;
    public float duracionBlur = 0.25f;
    [Tooltip("Ventana encima de otro panel (cuenta, nick): solo desenfoca el fondo, no toca el menu")]
    public bool soloFondo;

    bool activo, wrapAntes, blurAntes;
    string tituloAntes, subtituloAntes;
    bool[] estadoAntes;

    void OnEnable()
    {
        if (activo) return;
        activo = true;
        if (!soloFondo && menuPrincipal != null)
        {
            menuPrincipal.SetActive(true); // el boton del menu lo apaga antes de abrir este panel
            if (titulo) { tituloAntes = titulo.text; wrapAntes = titulo.enableWordWrapping; titulo.enableWordWrapping = false; titulo.text = textoTitulo; }
            if (subtitulo) { subtituloAntes = subtitulo.text; subtitulo.text = textoSubtitulo; }
            if (ocultar != null)
            {
                estadoAntes = new bool[ocultar.Length];
                for (int i = 0; i < ocultar.Length; i++)
                    if (ocultar[i]) { estadoAntes[i] = ocultar[i].activeSelf; ocultar[i].SetActive(false); }
            }
        }
        if (fondoBlur)
        {
            // si ya estaba desenfocado (otro panel abierto debajo) se deja como esta
            blurAntes = fondoBlur.gameObject.activeInHierarchy && fondoBlur.canvasRenderer.GetAlpha() > 0.5f && fondoBlur.color.a > 0.5f;
            if (!blurAntes) { fondoBlur.gameObject.SetActive(true); fondoBlur.color = Color.white; fondoBlur.canvasRenderer.SetAlpha(0f); fondoBlur.CrossFadeAlpha(1f, duracionBlur, true); }
        }
    }

    void OnDisable()
    {
        if (!activo) return;
        activo = false;
        if (!soloFondo && menuPrincipal != null)
        {
            if (titulo) { titulo.text = tituloAntes; titulo.enableWordWrapping = wrapAntes; }
            if (subtitulo) subtitulo.text = subtituloAntes;
            if (ocultar != null && estadoAntes != null)
                for (int i = 0; i < ocultar.Length; i++)
                    if (ocultar[i]) ocultar[i].SetActive(estadoAntes[i]);
        }
        if (fondoBlur && !blurAntes) fondoBlur.gameObject.SetActive(false);
    }
}
