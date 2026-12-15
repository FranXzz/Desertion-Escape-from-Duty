using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Submenu KEYBINDS dentro de SETTINGS. Se arma por codigo copiando el estilo del panel de settings
// (tarjeta oscura, borde fino, botones BotonMenu con el tic de hover y el clic), asi no hay que tocar escenas:
// MenuOpciones lo instala al arrancar, en el menu principal y en la pausa.
// Las filas salen de Keybinds.Definiciones: una accion nueva aparece sola (la lista scrollea si no entra).
public class KeybindsMenu : MonoBehaviour
{
    static readonly Color ColorTexto = new Color(0.93f, 0.91f, 0.875f, 1f);
    static readonly Color ColorTextoSuave = new Color(0.93f, 0.91f, 0.875f, 0.55f);
    const string Ayuda = "CLICK A SLOT, THEN PRESS A KEY.  ESC CANCELS  /  BACKSPACE CLEARS";

    class Slot { public AccionJuego accion; public int indice; public TMP_Text texto; }

    RectTransform cardSettings, cardKeybinds;
    Sprite spFill, spBorder;
    Color colorFill;
    TMP_FontAsset fuenteTexto;
    AudioSource sonidoHover, sonidoClic;
    GameObject bordeModelo;
    Button botonModelo;

    readonly List<Slot> slots = new List<Slot>();
    Slot escuchando;
    TMP_Text aviso;
    float avisoHasta;

    public static void Instalar(MenuOpciones mo)
    {
        NubeJugador.EscucharAjustes();
        Transform ancla = mo.sfxSlider ? mo.sfxSlider.transform : (mo.musicSlider ? mo.musicSlider.transform : null);
        if (ancla == null || ancla.parent == null || ancla.parent.parent == null) return;
        var card = (RectTransform)ancla.parent;
        var panel = card.parent;
        if (panel.GetComponent<KeybindsMenu>() != null) return;
        var back = card.Find("ButtonVolver");
        if (back == null || back.GetComponent<Button>() == null) { Debug.LogWarning("KeybindsMenu: no encontre ButtonVolver en " + card.name); return; }
        panel.gameObject.AddComponent<KeybindsMenu>().Construir(card, back.GetComponent<Button>());
    }

    void Construir(RectTransform card, Button back)
    {
        cardSettings = card;
        botonModelo = back;
        var imgCard = card.GetComponent<Image>();
        spFill = imgCard ? imgCard.sprite : null;
        colorFill = imgCard ? imgCard.color : new Color(0.06f, 0.07f, 0.08f, 0.82f);
        var borde = back.transform.Find("Border");
        bordeModelo = borde ? borde.gameObject : null;
        var bordeImg = borde ? borde.GetComponent<Image>() : null;
        spBorder = bordeImg ? bordeImg.sprite : null;
        var label = back.transform.Find("Label");
        fuenteTexto = label && label.GetComponent<TMP_Text>() ? label.GetComponent<TMP_Text>().font : null;
        var bm = back.GetComponent<BotonMenu>();
        sonidoHover = bm ? bm.sonidoHover : null;
        for (int i = 0; i < back.onClick.GetPersistentEventCount(); i++)
            if (back.onClick.GetPersistentTarget(i) is AudioSource a) { sonidoClic = a; break; }

        // BACK y KEYBINDS lado a lado al pie de SETTINGS
        var rtBack = (RectTransform)back.transform;
        float ancho = Mathf.Min(rtBack.sizeDelta.x, (card.sizeDelta.x - 120f) / 2f);
        rtBack.sizeDelta = new Vector2(ancho, rtBack.sizeDelta.y);
        rtBack.anchoredPosition = new Vector2(-(ancho / 2f + 10f), rtBack.anchoredPosition.y);
        var bKeys = ClonarBoton(card, "ButtonKeybinds", "KEYBINDS", false, Abrir);
        var rtKeys = (RectTransform)bKeys.transform;
        rtKeys.anchoredPosition = new Vector2(ancho / 2f + 10f, rtBack.anchoredPosition.y);

        ConstruirTarjeta(card);
    }

    void ConstruirTarjeta(RectTransform card)
    {
        var go = new GameObject("KeybindsCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardKeybinds = (RectTransform)go.transform;
        cardKeybinds.SetParent(card.parent, false);
        cardKeybinds.SetSiblingIndex(card.GetSiblingIndex() + 1);
        cardKeybinds.anchorMin = cardKeybinds.anchorMax = card.anchorMin;
        cardKeybinds.pivot = card.pivot;
        cardKeybinds.anchoredPosition = card.anchoredPosition;
        cardKeybinds.sizeDelta = new Vector2(760f, 800f);
        var img = go.GetComponent<Image>();
        img.sprite = spFill; img.type = Image.Type.Sliced; img.color = colorFill;

        foreach (var nombre in new[] { "Border", "AccentBar", "Title" })
        {
            var t = card.Find(nombre);
            if (t == null) continue;
            var c = Instantiate(t.gameObject, cardKeybinds, false);
            c.name = nombre;
            if (nombre == "Title") { var tx = c.GetComponent<TMP_Text>(); if (tx) tx.text = "KEYBINDS"; }
        }

        // Encabezado de columnas
        CrearTexto(cardKeybinds, "HeaderAction", "ACTION", 24f, TextAlignmentOptions.Left, ColorTextoSuave, new Vector2(0f, 1f), new Vector2(0.36f, 1f), new Vector2(50f, -160f), new Vector2(0f, -128f));
        CrearTexto(cardKeybinds, "HeaderPrimary", "PRIMARY", 24f, TextAlignmentOptions.Center, ColorTextoSuave, new Vector2(0.36f, 1f), new Vector2(0.67f, 1f), new Vector2(8f, -160f), new Vector2(-8f, -128f));
        CrearTexto(cardKeybinds, "HeaderSecondary", "SECONDARY", 24f, TextAlignmentOptions.Center, ColorTextoSuave, new Vector2(0.67f, 1f), new Vector2(1f, 1f), new Vector2(8f, -160f), new Vector2(-50f, -128f));

        // Lista scrolleable de acciones
        var lista = new GameObject("Lista", typeof(RectTransform), typeof(RectMask2D), typeof(ScrollRect));
        var rtLista = (RectTransform)lista.transform;
        rtLista.SetParent(cardKeybinds, false);
        rtLista.anchorMin = Vector2.zero; rtLista.anchorMax = Vector2.one;
        rtLista.offsetMin = new Vector2(50f, 180f); rtLista.offsetMax = new Vector2(-50f, -172f);
        var contenido = new GameObject("Contenido", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var rtCont = (RectTransform)contenido.transform;
        rtCont.SetParent(rtLista, false);
        rtCont.anchorMin = new Vector2(0f, 1f); rtCont.anchorMax = new Vector2(1f, 1f); rtCont.pivot = new Vector2(0.5f, 1f);
        rtCont.sizeDelta = Vector2.zero;
        var vlg = contenido.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 10f; vlg.childControlHeight = true; vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false; vlg.childForceExpandWidth = true;
        contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sr = lista.GetComponent<ScrollRect>();
        sr.viewport = rtLista; sr.content = rtCont; sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped; sr.inertia = false; sr.scrollSensitivity = 30f;

        foreach (var d in Keybinds.Definiciones) CrearFila(rtCont, d);

        aviso = CrearTexto(cardKeybinds, "Aviso", Ayuda, 22f, TextAlignmentOptions.Center, ColorTextoSuave, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(40f, 128f), new Vector2(-40f, 164f));

        // RESET TO DEFAULTS y BACK al pie
        float y = ((RectTransform)botonModelo.transform).anchoredPosition.y;
        var volver = ClonarBoton(cardKeybinds, "ButtonVolver", "BACK", true, Cerrar);
        var rtV = (RectTransform)volver.transform;
        rtV.sizeDelta = new Vector2(300f, rtV.sizeDelta.y);
        rtV.anchoredPosition = new Vector2(-170f, y);
        var reset = ClonarBoton(cardKeybinds, "ButtonReset", "RESET TO DEFAULTS", false, Resetear);
        var rtR = (RectTransform)reset.transform;
        rtR.sizeDelta = new Vector2(300f, rtR.sizeDelta.y);
        rtR.anchoredPosition = new Vector2(170f, y);

        go.SetActive(false);
    }

    void CrearFila(RectTransform padre, Keybinds.Definicion d)
    {
        var fila = new GameObject("Fila_" + d.accion, typeof(RectTransform), typeof(LayoutElement));
        var rt = (RectTransform)fila.transform;
        rt.SetParent(padre, false);
        fila.GetComponent<LayoutElement>().preferredHeight = 56f;
        CrearTexto(rt, "Accion", d.nombre, 30f, TextAlignmentOptions.Left, ColorTexto, new Vector2(0f, 0f), new Vector2(0.36f, 1f), Vector2.zero, Vector2.zero);
        CrearSlot(rt, d.accion, 0, new Vector2(0.36f, 0f), new Vector2(0.67f, 1f));
        CrearSlot(rt, d.accion, 1, new Vector2(0.67f, 0f), new Vector2(1f, 1f));
    }

    void CrearSlot(RectTransform fila, AccionJuego accion, int indice, Vector2 aMin, Vector2 aMax)
    {
        var go = new GameObject("Slot" + (indice + 1), typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var rt = (RectTransform)go.transform;
        rt.SetParent(fila, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax;
        rt.offsetMin = new Vector2(8f, 0f); rt.offsetMax = new Vector2(-8f, 0f);
        var img = go.GetComponent<Image>();
        img.sprite = spFill; img.type = Image.Type.Sliced; img.color = new Color(1f, 1f, 1f, 0.06f);
        if (bordeModelo) { var b = Instantiate(bordeModelo, rt, false); b.name = "Border"; }
        var txt = CrearTexto(rt, "Tecla", "", 28f, TextAlignmentOptions.Center, ColorTexto, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav; // Espacio/flechas no deben tocar la UI
        var slot = new Slot { accion = accion, indice = indice, texto = txt };
        btn.onClick.AddListener(() => Escuchar(slot));
        slots.Add(slot);

        var bm = go.AddComponent<BotonMenu>();
        bm.fondo = img; bm.contenido = new Graphic[] { txt }; bm.sonidoHover = sonidoHover;
    }

    Button ClonarBoton(Transform padre, string nombre, string texto, bool conIcono, UnityEngine.Events.UnityAction accion)
    {
        var go = Instantiate(botonModelo.gameObject, padre, false);
        go.name = nombre;
        var b = go.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent(); // sin los listeners persistentes del original
        b.onClick.AddListener(Clic);
        b.onClick.AddListener(accion);
        var icono = go.transform.Find("Icon");
        if (icono && !conIcono) icono.gameObject.SetActive(false);
        var label = go.transform.Find("Label");
        if (label)
        {
            var t = label.GetComponent<TMP_Text>();
            if (t) t.text = texto;
            if (!conIcono) { var rt = (RectTransform)label; rt.offsetMin = new Vector2(10f, rt.offsetMin.y); rt.offsetMax = new Vector2(-10f, rt.offsetMax.y); }
        }
        return b;
    }

    TMP_Text CrearTexto(Transform padre, string nombre, string texto, float tam, TextAlignmentOptions alin, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
        var t = go.GetComponent<TextMeshProUGUI>();
        if (fuenteTexto) t.font = fuenteTexto;
        t.text = texto; t.fontSize = tam; t.alignment = alin; t.color = color; t.raycastTarget = false;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    void Clic() { if (sonidoClic) sonidoClic.Play(); }

    void Abrir()
    {
        cardSettings.gameObject.SetActive(false);
        cardKeybinds.gameObject.SetActive(true);
        MostrarAviso(null);
        Refrescar();
    }

    void Cerrar()
    {
        Cancelar();
        cardKeybinds.gameObject.SetActive(false);
        cardSettings.gameObject.SetActive(true);
    }

    void Resetear()
    {
        Cancelar();
        Keybinds.ResetDefaults();
        MostrarAviso("KEYBINDS RESET TO DEFAULTS");
    }

    void OnEnable() { Keybinds.Cambio += Refrescar; }

    // Al cerrar SETTINGS: vuelve a la tarjeta principal y sube los ajustes a la cuenta si cambiaron.
    void OnDisable()
    {
        Keybinds.Cambio -= Refrescar;
        Cancelar();
        volverASettings = true; // no se puede activar/desactivar hijos mientras el panel se desactiva
        _ = NubeJugador.GuardarAjustes();
    }

    void Refrescar()
    {
        foreach (var s in slots)
            if (s != escuchando) s.texto.text = Keybinds.Nombre(Keybinds.Get(s.accion, s.indice));
    }

    void Escuchar(Slot s)
    {
        Cancelar();
        escuchando = s;
        Keybinds.Escuchando = true;
        s.texto.text = "PRESS A KEY...";
    }

    void Cancelar()
    {
        if (escuchando == null) return;
        var s = escuchando;
        escuchando = null;
        Keybinds.Escuchando = false;
        s.texto.alpha = 1f;
        s.texto.text = Keybinds.Nombre(Keybinds.Get(s.accion, s.indice));
    }

    bool volverASettings;

    void Update()
    {
        if (volverASettings) { volverASettings = false; if (cardKeybinds.gameObject.activeSelf) Cerrar(); }
        if (aviso && avisoHasta > 0f && Time.unscaledTime > avisoHasta) MostrarAviso(null);
        if (escuchando == null) return;

        escuchando.texto.alpha = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));

        if (Input.GetKeyDown(KeyCode.Escape)) { Cancelar(); return; }
        // Clic fuera (o en otro slot) cancela; el clic en otro slot despues abre ese.
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) { Cancelar(); return; }
        if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.Delete)) { Asignar(KeyCode.None); return; }
        if (!Input.anyKeyDown) return;
        foreach (var k in Keybinds.Capturables)
            if (Input.GetKeyDown(k) && !Keybinds.Reservada(k)) { Asignar(k); return; }
    }

    void Asignar(KeyCode k)
    {
        var s = escuchando;
        escuchando = null;
        Keybinds.Escuchando = false; // bloquea el resto del frame: la tecla no salta ni pausa
        s.texto.alpha = 1f;
        var afectada = Keybinds.Set(s.accion, s.indice, k);
        Refrescar();
        if (sonidoClic) sonidoClic.Play();
        if (afectada.HasValue)
            MostrarAviso(Keybinds.Nombre(k) + " WAS ON " + afectada.Value.nombre + ": SWAPPED");
        else if (k == KeyCode.None)
            MostrarAviso("SLOT CLEARED");
        else
            MostrarAviso(null);
    }

    void MostrarAviso(string msg)
    {
        if (!aviso) return;
        if (string.IsNullOrEmpty(msg)) { aviso.text = Ayuda; aviso.color = ColorTextoSuave; avisoHasta = 0f; }
        else { aviso.text = msg; aviso.color = ColorTexto; avisoHasta = Time.unscaledTime + 3f; }
    }
}
