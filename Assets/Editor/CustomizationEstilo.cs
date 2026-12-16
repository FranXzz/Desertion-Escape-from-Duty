using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using L = LeaderboardEstilo;

// Rediseño del panel Customization con la estetica de la leaderboard (boceto de Fran): sin tarjeta grande,
// el menu principal de fondo desenfocado con el titulo CUSTOMIZATION / SELECT YOUR SKIN, carrusel de tarjetas
// biseladas (la del centro con borde ámbar luminoso), cartel EQUIPPED ámbar en punta de flecha, placa con el nombre,
// flechas biseladas con brillo ámbar y abajo BACK + boton de accion con el hover sobrio (HoverSutil).
// Se puede correr varias veces. Pisa los retoques a mano de este panel.
public static class CustomizationEstilo
{
    const string Dir = "Assets/UI/Sprites/";
    static readonly Color Ambar = new Color(0.949f, 0.639f, 0.227f, 1f);
    static readonly Color Oscuro = new Color(0.035f, 0.04f, 0.047f, 0.9f); // igual que la tarjeta de la leaderboard

    [MenuItem("Tools/Remaster/Menu/Estilo customization")]
    public static void Aplicar()
    {
        var escena = EditorSceneManager.GetActiveScene();
        var raiz = GameObject.Find("MENUCONSCRIPT");
        if (raiz == null || !escena.path.EndsWith("Menu.unity")) { Debug.LogError("Abrí la escena Menu primero."); return; }

        Sprite fill = L.Chaflan("chaflan_fill", false), borde = L.Chaflan("chaflan_borde", true);
        Sprite glowLinea = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "acento_glow.png");
        // borde biselado con un halo suave hacia afuera (el sprite tiene 12 px de margen para el brillo)
        Sprite bordeGlow = L.Generar("chaflan_glow", 96, 96, new Vector4(34, 34, 34, 34), (x, y) =>
        {
            const float m = 12f, bisel = 16f;
            float px = x - m, py = y - m, qx = 96f - m - x, qy = 96f - m - y;
            float d = Mathf.Min(Mathf.Min(px, py), Mathf.Min(qx, qy));
            float r2 = Mathf.Sqrt(2f);
            d = Mathf.Min(d, (px + py - bisel) / r2); d = Mathf.Min(d, (qx + py - bisel) / r2);
            d = Mathf.Min(d, (px + qy - bisel) / r2); d = Mathf.Min(d, (qx + qy - bisel) / r2);
            float linea = Mathf.Clamp01(1.6f - Mathf.Abs(d - 1f));
            float halo = d < 0f ? Mathf.Exp(d / 4f) * 0.45f : Mathf.Exp(-d / 3f) * 0.18f;
            return Mathf.Clamp01(Mathf.Max(linea, halo));
        });
        // cartel con punta de flecha a la derecha (EQUIPPED)
        Sprite cartel = L.Generar("cartel_flecha", 64, 32, new Vector4(6, 0, 18, 0), (x, y) =>
        {
            float bordeDer = 49f + 14f * (1f - Mathf.Abs(y - 16f) / 16f); // punta en el medio, x = 63
            float d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(32f - y, (bordeDer - x) * 0.75f));
            return Mathf.Clamp01(d + .5f);
        });

        var r = raiz.transform;
        var panel = r.Find("MenuCustomization");
        var principal = r.Find("MenuPrincipal");
        var mc = panel.GetComponent<MenuCustomization>();
        var tic = principal.Find("ButtonLeaderboard").GetComponent<OpcionMenu>().sonidoHover;

        // usa el menu principal de fondo (desenfocado), como la leaderboard
        panel.SetSiblingIndex(principal.GetSiblingIndex() + 1);
        panel.GetComponent<Image>().enabled = false;
        panel.Find("Dim").gameObject.SetActive(false);
        panel.Find("Vignette").gameObject.SetActive(false);
        var modo = L.Comp<ModoMenuFondo>(panel);
        modo.menuPrincipal = principal.gameObject;
        modo.titulo = principal.Find("GameTitle").GetComponent<TMP_Text>();
        modo.subtitulo = principal.Find("GameSubtitle").GetComponent<TMP_Text>();
        modo.textoTitulo = "CUSTOMIZATION"; modo.textoSubtitulo = "SELECT YOUR SKIN";
        var ocultar = new System.Collections.Generic.List<GameObject>();
        foreach (var op in principal.GetComponentsInChildren<OpcionMenu>(true)) ocultar.Add(op.gameObject);
        ocultar.Add(principal.Find("USERHIGHSCORE").gameObject);
        ocultar.Add(principal.Find("Descripcion").gameObject);
        modo.ocultar = ocultar.ToArray();
        var blur = principal.Find("FondoBlur");
        modo.fondoBlur = blur ? blur.GetComponent<Image>() : null;
        EditorUtility.SetDirty(modo);

        // la tarjeta grande desaparece: queda como contenedor a pantalla completa
        var card = (RectTransform)panel.Find("Card");
        card.anchorMin = Vector2.zero; card.anchorMax = Vector2.one; card.pivot = new Vector2(.5f, .5f);
        card.offsetMin = card.offsetMax = Vector2.zero;
        var ci = card.GetComponent<Image>(); ci.color = new Color(0, 0, 0, 0); ci.raycastTarget = false;
        card.Find("Border").gameObject.SetActive(false);
        card.Find("AccentBar").gameObject.SetActive(false);
        card.Find("Title").gameObject.SetActive(false);

        // carrusel: tarjeta central 470x730, las de los costados al 80 % y atenuadas
        var carrusel = (RectTransform)card.Find("Carrusel");
        L.Rect(carrusel, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 30), new Vector2(470, 730));
        mc.separacion = 560f; mc.escalaLado = 0.8f; mc.alfaLado = 0.6f;
        mc.bordeCentro = Ambar; mc.bordeLado = new Color(1f, 1f, 1f, 0.16f);
        var bordes = new System.Collections.Generic.List<Image>();
        foreach (Transform t in carrusel)
        {
            var tj = (RectTransform)t;
            tj.sizeDelta = new Vector2(470, 730);
            L.Img(tj, fill, Oscuro);

            var ret = (RectTransform)tj.Find("Retrato");
            ret.anchorMin = Vector2.zero; ret.anchorMax = Vector2.one;
            ret.offsetMin = new Vector2(10, 112); ret.offsetMax = new Vector2(-10, -10);

            // placa con el nombre abajo
            var barra = (RectTransform)tj.Find("Barra");
            L.Rect(barra, Vector2.zero, Vector2.right, new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(-16, 96));
            L.Img(barra, fill, new Color32(0, 0, 0, 80)); // mismo negro/80 que las filas de la leaderboard
            var bb = L.Hijo(barra, "Borde"); L.Estirar(bb); L.Img(bb, borde, new Color(1f, 1f, 1f, 0.14f));
            bb.SetAsFirstSibling();
            var nombre = barra.Find("Nombre").GetComponent<TextMeshProUGUI>();
            nombre.fontSize = 40; nombre.characterSpacing = 4; nombre.color = new Color(0.93f, 0.91f, 0.875f);
            nombre.font = principal.Find("GameTitle").GetComponent<TMP_Text>().font;

            // borde luminoso (lo colorea MenuCustomization: ámbar en el centro)
            var b = (RectTransform)tj.Find("Border");
            b.anchorMin = Vector2.zero; b.anchorMax = Vector2.one; b.pivot = new Vector2(.5f, .5f);
            b.offsetMin = new Vector2(-12, -12); b.offsetMax = new Vector2(12, 12);
            L.Img(b, bordeGlow, mc.bordeLado);
            bordes.Add(b.GetComponent<Image>());

            // EQUIPPED: cartel ámbar con punta, arriba a la izquierda
            var eq = (RectTransform)tj.Find("Equipado");
            L.Rect(eq, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(190, 46));
            L.Img(eq, cartel, Ambar);
            var et = eq.Find("Texto").GetComponent<TextMeshProUGUI>();
            et.fontSize = 26; et.characterSpacing = 4; et.color = new Color(0.08f, 0.08f, 0.08f);
            et.margin = new Vector4(0, 0, 16, 0);

            // precio: chip oscuro con borde y texto ámbar, arriba a la derecha
            var pr = (RectTransform)tj.Find("Precio");
            L.Rect(pr, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -14), new Vector2(170, 46));
            L.Img(pr, fill, new Color(0f, 0f, 0f, 0.75f));
            var pb = L.Hijo(pr, "Borde"); L.Estirar(pb); L.Img(pb, borde, new Color(1f, 1f, 1f, 0.18f)); // ámbar solo en el texto
            pb.SetAsFirstSibling();
            var pt = pr.Find("Texto").GetComponent<TextMeshProUGUI>(); pt.fontSize = 26; pt.color = Ambar;
            var pi = pr.Find("Icono").GetComponent<Image>(); pi.color = Ambar;
            ((RectTransform)pi.transform).anchoredPosition = new Vector2(14, 0);
            ((RectTransform)pi.transform).sizeDelta = new Vector2(26, 26);

            // el orden de dibujo: fondo, retrato, placa, carteles y el borde luminoso arriba de todo
            b.SetAsLastSibling();
        }
        mc.bordes = bordes.ToArray();

        // flechas entre tarjetas
        foreach (var n in new[] { "FlechaIzq", "FlechaDer" })
        {
            var f = (RectTransform)card.Find(n);
            float x = n == "FlechaIzq" ? -305f : 305f;
            L.Rect(f, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(x, 30), new Vector2(96, 108));
            BotonSobrio(f, fill, borde, glowLinea, tic, null, 0f);
            var ic = (RectTransform)f.Find("Icon");
            L.Rect(ic, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40));
            var hv = f.GetComponent<HoverSutil>();
            hv.contenido = new Graphic[] { ic.GetComponent<Image>() };
            hv.icono = ic; hv.desplazamientoIcono = new Vector2(n == "FlechaIzq" ? -4f : 4f, 0f);
            // el acento va abajo en las flechas
            var ac = (RectTransform)f.Find("Acento");
            L.Rect(ac, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, .5f), Vector2.zero, new Vector2(60, 18));
            f.SetAsLastSibling();
        }

        // abajo: BACK a la izquierda y el boton de accion al medio
        var volver = (RectTransform)card.Find("ButtonVolver");
        L.Rect(volver, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-560, -490), new Vector2(400, 96));
        BotonSobrio(volver, fill, borde, glowLinea, tic, "BACK", -60f);
        var confirmar = (RectTransform)card.Find("ButtonConfirmar");
        L.Rect(confirmar, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -490), new Vector2(460, 96));
        BotonSobrio(confirmar, fill, borde, glowLinea, tic, null, -60f);
        var aviso = (RectTransform)card.Find("AvisoDogTags");
        L.Rect(aviso, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -408), new Vector2(600, 34));
        var at = aviso.GetComponent<TextMeshProUGUI>(); at.fontSize = 24; at.color = Ambar;

        EditorUtility.SetDirty(mc);
        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("Customization: estilo aplicado (guardá la escena).");
    }

    // Boton biselado oscuro con borde fino, brillo ámbar arriba e icono + texto; hover con HoverSutil
    static void BotonSobrio(RectTransform b, Sprite fill, Sprite borde, Sprite glow, AudioSource tic, string texto, float xIcono)
    {
        var fondoNormal = new Color(0.035f, 0.04f, 0.047f, 0.95f);
        L.Img(b, fill, fondoNormal);
        L.Img(b.Find("Border"), borde, new Color(1f, 1f, 1f, 0.2f));
        var ac = L.Hijo(b, "Acento");
        L.Rect(ac, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(170, 22));
        L.Img(ac, glow, Ambar);
        var ic = (RectTransform)b.Find("Icon");
        var lbl = b.Find("Label");
        var lista = new System.Collections.Generic.List<Graphic> { ic.GetComponent<Image>() };
        if (lbl != null && lbl.gameObject.activeSelf)
        {
            L.Rect(ic, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(xIcono - 40f, 0), new Vector2(32, 32));
            var lr = (RectTransform)lbl; L.Estirar(lr);
            var lt = lbl.GetComponent<TextMeshProUGUI>();
            if (texto != null) lt.text = texto;
            lt.fontSize = 36; lt.characterSpacing = 8; lt.alignment = TextAlignmentOptions.Center; lt.margin = new Vector4(50, 0, 0, 0);
            lista.Add(lt);
        }
        var bm = b.GetComponent<BotonMenu>();
        if (bm) Object.DestroyImmediate(bm);
        var hv = L.Comp<HoverSutil>(b);
        hv.fondo = b.GetComponent<Image>();
        hv.borde = b.Find("Border").GetComponent<Image>();
        hv.brillo = ac.GetComponent<Image>();
        hv.contenido = lista.ToArray();
        hv.icono = ic;
        hv.fondoNormal = fondoNormal;
        hv.sonidoHover = tic;
        EditorUtility.SetDirty(hv);
    }
}
