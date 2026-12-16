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
        var fuegos = new System.Collections.Generic.List<Image>();
        var sombras = new System.Collections.Generic.List<Image>();
        // halo de fuego: linea gruesa casi blanca-amarilla en el borde, que pasa a naranja y a rojo hacia afuera.
        // Sprite en color (no se tiñe), 9-slice, con 44 px de margen para el halo.
        Sprite fuego = Fuego();
        Sprite sombra = Sombra();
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

            // brillo tipo fuego (solo se ve en la tarjeta del centro, con un pulso suave)
            var fu = L.Hijo(tj, "Fuego");
            fu.anchorMin = Vector2.zero; fu.anchorMax = Vector2.one; fu.pivot = new Vector2(.5f, .5f);
            fu.offsetMin = new Vector2(-80, -80); fu.offsetMax = new Vector2(80, 80);
            L.Img(fu, fuego, new Color(1f, 1f, 1f, 0f));
            fuegos.Add(fu.GetComponent<Image>());

            // sombra detras de la tarjeta del centro (la primera hija: queda abajo de todo lo demas)
            var so = L.Hijo(tj, "Sombra");
            so.anchorMin = Vector2.zero; so.anchorMax = Vector2.one; so.pivot = new Vector2(.5f, .5f);
            so.offsetMin = new Vector2(-100, -100); so.offsetMax = new Vector2(100, 100);
            L.Img(so, sombra, new Color(1f, 1f, 1f, 0f));
            so.GetComponent<Image>().raycastTarget = false;
            so.SetAsFirstSibling();
            sombras.Add(so.GetComponent<Image>());

            // el orden de dibujo: fondo, retrato, placa, carteles y el borde luminoso arriba de todo
            b.SetAsLastSibling();
            fu.SetAsLastSibling();
        }
        mc.bordes = bordes.ToArray();
        mc.fuegos = fuegos.ToArray();
        mc.sombras = sombras.ToArray();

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

    // Sombra negra suave por fuera del chaflan (adentro transparente): el halo cae siempre sobre fondo oscuro
    // y se ve parejo en las cuatro puntas aunque el fondo de atras sea claro de un lado y oscuro del otro.
    internal static Sprite Sombra()
    {
        const int N = 264; const float m = 100f, bisel = 16f;
        string ruta = Dir + "sombra_carta.png";
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        float r2 = Mathf.Sqrt(2f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float px = x + .5f - m, py = y + .5f - m, qx = N - m - x - .5f, qy = N - m - y - .5f;
                float d = Mathf.Min(Mathf.Min(px, py), Mathf.Min(qx, qy));
                d = Mathf.Min(d, (px + py - bisel) / r2); d = Mathf.Min(d, (qx + py - bisel) / r2);
                d = Mathf.Min(d, (px + qy - bisel) / r2); d = Mathf.Min(d, (qx + qy - bisel) / r2);
                float u = Mathf.Clamp01(-d / (m - 2f));
                // casi opaca donde cae el halo (hasta ~55 unidades); color naranja muy oscuro para que se mezcle con el brillo y despues se desvanece: el fondo no se ve debajo del brillo
                float a = d < 0f ? 0.95f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, u))) : 0f; // adentro nada: se dibuja encima del fondo de la tarjeta
                tex.SetPixel(x, y, new Color(0.16f, 0.06f, 0.015f, a));
            }
        System.IO.File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.spriteBorder = new Vector4(120, 120, 120, 120);
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    static Sprite Fuego()
    {
        const int N = 224; const float m = 80f, bisel = 16f;
        string ruta = Dir + "fuego_glow.png";
        var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
        float r2 = Mathf.Sqrt(2f);
        Color nucleo = new Color(1f, 0.86f, 0.55f), naranja = new Color(1f, 0.55f, 0.12f), rojo = new Color(0.95f, 0.28f, 0.04f);
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float px = x + .5f - m, py = y + .5f - m, qx = N - m - x - .5f, qy = N - m - y - .5f;
                float d = Mathf.Min(Mathf.Min(px, py), Mathf.Min(qx, qy));
                d = Mathf.Min(d, (px + py - bisel) / r2); d = Mathf.Min(d, (qx + py - bisel) / r2);
                d = Mathf.Min(d, (px + qy - bisel) / r2); d = Mathf.Min(d, (qx + qy - bisel) / r2);
                // d: distancia al borde de la tarjeta (positiva hacia adentro)
                float linea = Mathf.Clamp01(3f - Mathf.Abs(d - 1f));
                // halo hacia afuera que llega a alfa 0 justo en el borde de la imagen (sin corte)
                float u = Mathf.Clamp01(-d / (m - 2f));
                float ventana = (1f - u) * (1f - u) * (1f - u);
                // sin cola larga: sobre fondo oscuro se veia llegar mucho mas lejos que sobre fondo claro (esquina de abajo a la izquierda)
                float afuera = d < 0f ? Mathf.Exp(d / 14f) * 0.8f * ventana : 0f;
                float adentro = d >= 0f ? Mathf.Exp(-d / 5f) * 0.4f : 0f;
                Color halo = d < 0f ? Color.Lerp(naranja, rojo, Mathf.Clamp01(-d / 30f)) : naranja;
                float a = Mathf.Max(linea, Mathf.Max(afuera, adentro));
                Color c = Color.Lerp(halo, nucleo, linea);
                c.a = Mathf.Clamp01(a);
                tex.SetPixel(x, y, c);
            }
        System.IO.File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.spriteBorder = new Vector4(100, 100, 100, 100);
        imp.textureCompression = TextureImporterCompression.Uncompressed; // sin escalones en el degradado
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    // Boton biselado oscuro con borde fino, brillo ámbar arriba e icono + texto; hover con HoverSutil
    internal static void BotonSobrio(RectTransform b, Sprite fill, Sprite borde, Sprite glow, AudioSource tic, string texto, float xIcono)
    {
        var fondoNormal = new Color(0.035f, 0.04f, 0.047f, 0.95f);
        L.Img(b, fill, fondoNormal);
        var bo = b.Find("Border") as RectTransform;
        if (bo == null) { bo = L.Hijo(b, "Border"); L.Estirar(bo); bo.SetAsFirstSibling(); } // algunos botones no lo tenian
        L.Img(bo, borde, new Color(1f, 1f, 1f, 0.2f));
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
            lt.fontSize = 36; lt.characterSpacing = 8; lt.alignment = TextAlignmentOptions.Center; lt.margin = new Vector4(ic.gameObject.activeSelf ? 50 : 0, 0, 0, 0);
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
