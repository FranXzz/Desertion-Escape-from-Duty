using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using L = LeaderboardEstilo;

// Rediseño del panel SETTINGS del menu principal con la estetica de la leaderboard: menu de fondo desenfocado con
// titulo SETTINGS / GAME OPTIONS, tarjeta biselada con engranaje ámbar, cada ajuste en una fila intercalada
// (negro/80 y gris 464646/5), sliders y desplegables biselados, BACK sobre el borde de abajo con HoverSutil.
// KEYBINDS lo arma KeybindsMenu en tiempo de ejecucion con el mismo estilo (MenuOpciones.estiloBiselado).
// Solo toca la escena Menu: la pausa del juego queda como estaba. Pisa los retoques a mano de este panel.
public static class SettingsEstilo
{
    const string Dir = "Assets/UI/Sprites/";
    static readonly Color Ambar = new Color(0.949f, 0.639f, 0.227f, 1f);
    static readonly Color Texto = new Color(0.93f, 0.91f, 0.875f, 1f);
    const float AltoFila = 88f;

    [MenuItem("Tools/Remaster/Menu/Estilo settings")]
    public static void Aplicar()
    {
        var escena = EditorSceneManager.GetActiveScene();
        var raiz = GameObject.Find("MENUCONSCRIPT");
        if (raiz == null || !escena.path.EndsWith("Menu.unity")) { Debug.LogError("Abrí la escena Menu primero."); return; }

        Sprite fill = L.Chaflan("chaflan_fill", false), borde = L.Chaflan("chaflan_borde", true);
        Sprite glow = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "acento_glow.png");
        Sprite chevron = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "chevron_abajo.png");
        Sprite gear = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "icon_gear.png");
        Sprite pill = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "pill.png");

        var r = raiz.transform;
        var panel = r.Find("MenuOpciones");
        var principal = r.Find("MenuPrincipal");
        var mo = panel.GetComponentInChildren<MenuOpciones>(true) ?? r.GetComponentInChildren<MenuOpciones>(true);
        var tic = principal.Find("ButtonLeaderboard").GetComponent<OpcionMenu>().sonidoHover;

        // menu principal de fondo, desenfocado (como customization)
        panel.SetSiblingIndex(principal.GetSiblingIndex() + 1);
        panel.GetComponent<Image>().enabled = false;
        panel.Find("Dim").gameObject.SetActive(false);
        panel.Find("Vignette").gameObject.SetActive(false);
        var modo = L.Comp<ModoMenuFondo>(panel);
        modo.menuPrincipal = principal.gameObject;
        modo.titulo = principal.Find("GameTitle").GetComponent<TMP_Text>();
        modo.subtitulo = principal.Find("GameSubtitle").GetComponent<TMP_Text>();
        modo.textoTitulo = "SETTINGS"; modo.textoSubtitulo = "GAME OPTIONS";
        var ocultar = new System.Collections.Generic.List<GameObject>();
        foreach (var op in principal.GetComponentsInChildren<OpcionMenu>(true)) ocultar.Add(op.gameObject);
        ocultar.Add(principal.Find("USERHIGHSCORE").gameObject);
        ocultar.Add(principal.Find("Descripcion").gameObject);
        modo.ocultar = ocultar.ToArray();
        var blur = principal.Find("FondoBlur");
        modo.fondoBlur = blur ? blur.GetComponent<Image>() : null;
        EditorUtility.SetDirty(modo);

        // tarjeta
        var card = (RectTransform)panel.Find("Card");
        float alto = 180f + 4 * AltoFila + 80f;
        L.Rect(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(60, -30), new Vector2(1100, alto));
        L.Img(card, fill, new Color(0.035f, 0.04f, 0.047f, 0.9f));
        L.Img(card.Find("Border"), borde, new Color(1f, 1f, 1f, 0.16f));
        var acento = (RectTransform)card.Find("AccentBar");
        L.Rect(acento, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(240, 26));
        L.Img(acento, glow, Ambar);
        var abIzq = L.Hijo(card, "AccentAbajoIzq");
        L.Rect(abIzq, Vector2.zero, Vector2.zero, new Vector2(0, .5f), new Vector2(40, 0), new Vector2(190, 26));
        L.Img(abIzq, glow, Ambar);
        var abDer = L.Hijo(card, "AccentAbajoDer");
        L.Rect(abDer, Vector2.right, Vector2.right, new Vector2(1, .5f), new Vector2(-40, 0), new Vector2(190, 26));
        L.Img(abDer, glow, Ambar);

        var icono = L.Hijo(card, "TitleIcon");
        L.Rect(icono, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(56, -92), new Vector2(60, 60));
        L.Img(icono, gear, Ambar);
        icono.GetComponent<Image>().preserveAspect = true;
        var titulo = (RectTransform)card.Find("Title");
        L.Rect(titulo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(140, -92), new Vector2(700, 90));
        var tt = titulo.GetComponent<TextMeshProUGUI>();
        tt.alignment = TextAlignmentOptions.MidlineLeft; tt.fontSize = 76; tt.characterSpacing = 4;
        var linea = L.Hijo(card, "LineaTitulo");
        L.Rect(linea, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(-80, 2));
        L.Img(linea, null, new Color(1f, 1f, 1f, 0.10f));
        var lineaA = L.Hijo(card, "LineaAmbar");
        L.Rect(lineaA, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(40, -150), new Vector2(420, 2));
        L.Img(lineaA, null, new Color(Ambar.r, Ambar.g, Ambar.b, 0.9f));

        // filas
        var filas = L.Hijo(card, "Filas");
        L.Rect(filas, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(0, -180), new Vector2(-80, 0));
        var vlg = L.Comp<VerticalLayoutGroup>(filas);
        vlg.spacing = 0; vlg.childControlHeight = true; vlg.childControlWidth = true; vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
        L.Comp<ContentSizeFitter>(filas).verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var f1 = Fila(filas, "Fila_Musica", 0); Etiqueta(card, f1, "TextVolumen"); SliderFila(card, f1, "Slider", "TextVolumen_Valor", pill);
        var f2 = Fila(filas, "Fila_Efectos", 1); Etiqueta(card, f2, "TextEfectos"); SliderFila(card, f2, "SliderSFX", "TextEfectos_Valor", pill);
        var f3 = Fila(filas, "Fila_Res", 2); Etiqueta(card, f3, "TextRes"); Desplegable(card, f3, "Resolution", fill, borde, chevron, tic);
        var f4 = Fila(filas, "Fila_Fps", 3); Etiqueta(card, f4, "TextFpsLimit"); Desplegable(card, f4, "Dropdown_FPS", fill, borde, chevron, tic);

        // BACK sobre el borde de abajo (KEYBINDS se suma al lado en tiempo de ejecucion)
        var volver = (RectTransform)card.Find("ButtonVolver");
        L.Rect(volver, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 72));
        CustomizationEstilo.BotonSobrio(volver, fill, borde, glow, tic, "BACK", -10f);
        var vl = volver.Find("Label").GetComponent<TextMeshProUGUI>(); vl.fontSize = 32;
        var va = (RectTransform)volver.Find("Acento"); va.sizeDelta = new Vector2(150, 22);

        if (mo) { mo.estiloBiselado = true; EditorUtility.SetDirty(mo); }
        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("Settings: estilo aplicado (guardá la escena).");
    }

    static RectTransform Fila(RectTransform filas, string nombre, int i)
    {
        var f = L.Hijo(filas, nombre);
        f.SetSiblingIndex(i);
        L.Comp<LayoutElement>(f).preferredHeight = AltoFila;
        var img = L.Comp<Image>(f);
        img.sprite = null; img.raycastTarget = false;
        img.color = i % 2 == 0 ? MenuOpciones.FilaOscura : MenuOpciones.FilaClara;
        return f;
    }

    static RectTransform Mover(RectTransform card, RectTransform fila, string nombre)
    {
        var t = card.Find(nombre) ?? fila.Find(nombre);
        t.SetParent(fila, false);
        return (RectTransform)t;
    }

    static void Etiqueta(RectTransform card, RectTransform fila, string nombre)
    {
        var rt = Mover(card, fila, nombre);
        rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0.34f, 1); rt.pivot = new Vector2(.5f, .5f);
        rt.offsetMin = new Vector2(26, 0); rt.offsetMax = Vector2.zero;
        var t = rt.GetComponent<TextMeshProUGUI>();
        t.alignment = TextAlignmentOptions.MidlineLeft; t.fontSize = 30; t.characterSpacing = 6; t.color = Texto;
    }

    static void SliderFila(RectTransform card, RectTransform fila, string nombre, string valor, Sprite pill)
    {
        var rt = Mover(card, fila, nombre);
        rt.anchorMin = new Vector2(0.36f, .5f); rt.anchorMax = new Vector2(0.84f, .5f); rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(0, 40);
        var fondo = (RectTransform)rt.Find("Background");
        fondo.sizeDelta = new Vector2(0, 6);
        L.Img(fondo, pill, new Color(1f, 1f, 1f, 0.10f));
        fondo.GetComponent<Image>().raycastTarget = true; // clic en la barra mueve el slider
        ((RectTransform)rt.Find("Fill Area")).sizeDelta = new Vector2(0, 6);
        L.Img(rt.Find("Fill Area/Fill"), pill, Ambar);
        var h = (RectTransform)rt.Find("Handle Slide Area/Handle");
        h.sizeDelta = new Vector2(26, 26);
        h.GetComponent<Image>().color = Texto;
        h.GetComponent<Image>().raycastTarget = true;

        var v = Mover(card, fila, valor);
        v.anchorMin = new Vector2(0.86f, 0); v.anchorMax = new Vector2(1, 1); v.pivot = new Vector2(.5f, .5f);
        v.offsetMin = Vector2.zero; v.offsetMax = new Vector2(-26, 0);
        var vt = v.GetComponent<TextMeshProUGUI>();
        vt.alignment = TextAlignmentOptions.MidlineRight; vt.fontSize = 30; vt.color = new Color(0.78f, 0.78f, 0.76f);
    }

    static void Desplegable(RectTransform card, RectTransform fila, string nombre, Sprite fill, Sprite borde, Sprite chevron, AudioSource tic)
    {
        var rt = Mover(card, fila, nombre);
        rt.anchorMin = new Vector2(0.36f, .5f); rt.anchorMax = new Vector2(1f, .5f); rt.pivot = new Vector2(.5f, .5f);
        rt.anchoredPosition = new Vector2(-13, 0); rt.sizeDelta = new Vector2(-26, 58);
        var dd = rt.GetComponent<TMP_Dropdown>();
        dd.transition = Selectable.Transition.None;
        L.Img(rt, fill, new Color(0f, 0f, 0f, 0.35f));
        L.Img(rt.Find("Border"), borde, new Color(1f, 1f, 1f, 0.18f));
        var lbl = (RectTransform)rt.Find("Label");
        L.Estirar(lbl);
        var lt = lbl.GetComponent<TextMeshProUGUI>();
        lt.alignment = TextAlignmentOptions.MidlineLeft; lt.fontSize = 28; lt.characterSpacing = 4; lt.margin = new Vector4(20, 0, 50, 0);
        var flecha = (RectTransform)rt.Find("Arrow");
        L.Rect(flecha, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-18, 0), new Vector2(22, 22));
        L.Img(flecha, chevron, new Color(0.85f, 0.85f, 0.83f));
        var tpl = rt.Find("Template");
        if (tpl) { var ti = tpl.GetComponent<Image>(); ti.sprite = fill; ti.type = Image.Type.Sliced; ti.color = new Color(0.045f, 0.05f, 0.06f, 0.98f); }

        var hv = L.Comp<HoverSutil>(rt);
        hv.fondo = rt.GetComponent<Image>();
        hv.borde = rt.Find("Border").GetComponent<Image>();
        hv.brillo = null; hv.icono = null;
        hv.contenido = new Graphic[] { lt, flecha.GetComponent<Image>() };
        hv.fondoNormal = new Color(0f, 0f, 0f, 0.35f);
        hv.fondoHover = new Color(Ambar.r, Ambar.g, Ambar.b, 0.08f);
        hv.contenidoNormal = new Color(0.86f, 0.85f, 0.82f);
        hv.sonidoHover = tic;
        EditorUtility.SetDirty(hv);
    }
}
