using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Rediseño del panel Leaderboard del menu (boceto de Fran): tarjeta oscura con esquinas biseladas y acentos ámbar,
// trofeo + titulo a la izquierda, chip de periodo a la derecha, columnas, filas armadas por MenuLeaderboard
// y el boton BACK montado sobre el borde de abajo. El menu principal queda visible a la izquierda.
// Se puede correr varias veces: deja siempre el mismo resultado.
public static class LeaderboardEstilo
{
    const string Dir = "Assets/UI/Sprites/";
    static readonly Color Ambar = new Color(0.949f, 0.639f, 0.227f, 1f);

    [MenuItem("Tools/Remaster/Menu/Estilo leaderboard")]
    public static void Aplicar()
    {
        var escena = EditorSceneManager.GetActiveScene();
        var raiz = GameObject.Find("MENUCONSCRIPT");
        if (raiz == null || !escena.path.EndsWith("Menu.unity")) { Debug.LogError("Abrí la escena Menu primero."); return; }

        Sprite fill = Chaflan("chaflan_fill", false), borde = Chaflan("chaflan_borde", true);
        Sprite pill = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "pill.png");
        // borde fino iluminado de la fila del primero: linea de 1.5 px con un brillo suave hacia adentro
        Sprite bordeRecto = Generar("fila_borde", 32, 32, new Vector4(10, 10, 10, 10), (x, y) =>
        {
            float d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(32f - x, 32f - y));
            float linea = Mathf.Clamp01(2f - d);
            float brillo = Mathf.Exp(-(d - 1.5f) / 2.5f) * 0.28f;
            return Mathf.Clamp01(Mathf.Max(linea, brillo));
        });

        var r = raiz.transform;
        var lb = r.Find("MenuLeaderboard");
        var principal = r.Find("MenuPrincipal");
        var ml = lb.GetComponent<MenuLeaderboard>();

        // encima del menu principal (que queda de fondo) pero debajo de los paneles de nick y cuenta
        lb.SetSiblingIndex(principal.GetSiblingIndex() + 1);
        lb.GetComponent<Image>().enabled = false;
        lb.Find("Dim").gameObject.SetActive(false);
        lb.Find("Vignette").gameObject.SetActive(false);

        var card = (RectTransform)lb.Find("Card");
        Rect(card, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(40, -20), new Vector2(1260, 940));
        Img(card, fill, new Color(0.035f, 0.04f, 0.047f, 0.9f));
        Img(card.Find("Border"), borde, new Color(1f, 1f, 1f, 0.16f));

        // acentos ámbar luminosos sobre el borde: arriba al medio y abajo en las dos puntas (encima del resto)
        Sprite glow = Generar("acento_glow", 128, 32, Vector4.zero, (x, y) =>
        {
            float dy = Mathf.Abs(y - 16f);
            float extremo = Mathf.Clamp01(Mathf.Min(x, 128f - x) / 18f);           // se apaga en las puntas
            float nucleo = Mathf.Clamp01(2.2f - dy);                                  // linea de ~4 px
            float halo = Mathf.Exp(-dy * dy / 18f) * 0.55f;                           // brillo alrededor
            return Mathf.Clamp01(Mathf.Max(nucleo, halo)) * extremo;
        });
        var acento = (RectTransform)card.Find("AccentBar");
        Rect(acento, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(240, 26));
        Img(acento, glow, Ambar);
        var abIzq = Hijo(card, "AccentAbajoIzq");
        Rect(abIzq, Vector2.zero, Vector2.zero, new Vector2(0, .5f), new Vector2(40, 0), new Vector2(190, 26));
        Img(abIzq, glow, Ambar);
        var abDer = Hijo(card, "AccentAbajoDer");
        Rect(abDer, Vector2.right, Vector2.right, new Vector2(1, .5f), new Vector2(-40, 0), new Vector2(190, 26));
        Img(abDer, glow, Ambar);

        // cabecera: trofeo + LEADERBOARD a la izquierda, periodo a la derecha, linea abajo
        var icono = (RectTransform)card.Find("TitleIcon");
        Rect(icono, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(56, -92), new Vector2(64, 64));
        icono.GetComponent<Image>().color = Ambar;
        icono.GetComponent<Image>().preserveAspect = true;
        var titulo = (RectTransform)card.Find("Title");
        Rect(titulo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(146, -92), new Vector2(700, 90));
        var tt = titulo.GetComponent<TextMeshProUGUI>();
        tt.alignment = TextAlignmentOptions.MidlineLeft; tt.fontSize = 76; tt.characterSpacing = 4;

        var periodo = Hijo(card, "Periodo");
        Rect(periodo, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, .5f), new Vector2(-56, -92), new Vector2(230, 58));
        var botonPeriodo = Comp<Button>(periodo);
        botonPeriodo.transition = Selectable.Transition.None;
        Img(periodo, fill, new Color(0f, 0f, 0f, 0.35f));
        var pb = Hijo(periodo, "Borde"); Estirar(pb); Img(pb, borde, new Color(1f, 1f, 1f, 0.18f));
        var pt = Hijo(periodo, "Label"); Estirar(pt);
        var ptt = Comp<TextMeshProUGUI>(pt);
        ptt.font = card.Find("Header").GetComponent<TextMeshProUGUI>().font;
        ptt.text = "ALL TIME"; ptt.fontSize = 24; ptt.characterSpacing = 6; ptt.alignment = TextAlignmentOptions.MidlineLeft;
        ptt.margin = new Vector4(22, 0, 50, 0);
        ptt.color = new Color(0.78f, 0.78f, 0.76f); ptt.raycastTarget = false;
        // flecha de desplegable (chevron hacia abajo)
        Sprite chevron = Generar("chevron_abajo", 32, 32, Vector4.zero, (x, y) =>
        {
            Vector2 p = new Vector2(x, y), a = new Vector2(7, 21), b = new Vector2(16, 11), c = new Vector2(25, 21);
            float d = Mathf.Min(DistSeg(p, a, b), DistSeg(p, b, c));
            return Mathf.Clamp01(2.4f - d);
        });
        var flecha = Hijo(periodo, "Flecha");
        Rect(flecha, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-18, 0), new Vector2(22, 22));
        Img(flecha, chevron, new Color(0.85f, 0.85f, 0.83f));
        // al pasar el mouse el texto y la flecha se aclaran, con el tic del menu
        var bmp = Comp<BotonMenu>(periodo);
        bmp.pintarFondo = false;
        bmp.contenido = new Graphic[] { ptt, flecha.GetComponent<Image>() };
        bmp.contenidoNormal = new Color(0.78f, 0.78f, 0.76f);
        var tic = principal.Find("ButtonLeaderboard").GetComponent<OpcionMenu>().sonidoHover;
        bmp.sonidoHover = tic;
        EditorUtility.SetDirty(bmp);

        // desplegable (vacio por ahora): capa encima de todo el panel; tocar afuera lo cierra
        var capa = Hijo(lb, "DesplegablePeriodo");
        capa.SetAsLastSibling();
        Estirar(capa);
        var cierre = Hijo(capa, "Cerrar");
        Estirar(cierre);
        var botonCierre = Comp<Button>(cierre);
        botonCierre.transition = Selectable.Transition.None;
        Img(cierre, null, new Color(0f, 0f, 0f, 0f));
        var lista = Hijo(capa, "Lista");
        // debajo del chip: la tarjeta esta centrada en (40,-20) y mide 1260x940; el chip va a 56 px del borde derecho
        Rect(lista, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(1f, 1f), new Vector2(40 + 630 - 56, -20 + 470 - 92 - 29 - 6), new Vector2(230, 132));
        Img(lista, fill, new Color(0.035f, 0.04f, 0.047f, 0.97f));
        lista.GetComponent<Image>().raycastTarget = true; // que tocar adentro no lo cierre
        var lb2 = Hijo(lista, "Borde"); Estirar(lb2); Img(lb2, borde, new Color(1f, 1f, 1f, 0.18f));
        var la = Hijo(lista, "Acento");
        Rect(la, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(120, 20));
        var glowSpr = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "acento_glow.png");
        Img(la, glowSpr, Ambar);
        var items = Hijo(lista, "Items"); // aca van las opciones mas adelante
        Estirar(items);
        var vItems = Comp<VerticalLayoutGroup>(items);
        vItems.padding = new RectOffset(14, 14, 16, 16); vItems.spacing = 4;
        vItems.childControlHeight = false; vItems.childControlWidth = true; vItems.childForceExpandHeight = false; vItems.childForceExpandWidth = true;
        // SEASON 1 (la temporada actual: muestra la misma tabla)
        var season = Hijo(items, "Season1");
        season.sizeDelta = new Vector2(0, 46);
        var bSeason = Comp<Button>(season);
        bSeason.transition = Selectable.Transition.None;
        Img(season, null, new Color(1f, 1f, 1f, 0f));
        var sl = Hijo(season, "Label"); Estirar(sl);
        var slt = Comp<TextMeshProUGUI>(sl);
        slt.font = ptt.font; slt.text = "SEASON 1"; slt.fontSize = 24; slt.characterSpacing = 6;
        slt.alignment = TextAlignmentOptions.MidlineLeft; slt.margin = new Vector4(10, 0, 0, 0); slt.raycastTarget = false;
        var hs = Comp<HoverSutil>(season);
        hs.fondo = season.GetComponent<Image>(); hs.borde = null; hs.brillo = null; hs.icono = null;
        hs.contenido = new Graphic[] { slt };
        hs.fondoNormal = new Color(1f, 1f, 1f, 0f); hs.fondoHover = new Color(Ambar.r, Ambar.g, Ambar.b, 0.12f);
        hs.contenidoNormal = new Color(0.86f, 0.85f, 0.82f); hs.contenidoHover = Ambar;
        hs.sonidoHover = tic;
        EditorUtility.SetDirty(hs);
        ml.opcionSeason = bSeason; ml.textoPeriodo = ptt;
        // ALL TIME arriba de SEASON 1, para poder volver
        var todo = items.Find("AllTime");
        if (todo != null) Object.DestroyImmediate(todo.gameObject);
        var copia = Object.Instantiate(season.gameObject, items);
        copia.name = "AllTime";
        copia.transform.SetSiblingIndex(0);
        copia.GetComponentInChildren<TextMeshProUGUI>().text = "ALL TIME";
        var hsc = copia.GetComponent<HoverSutil>();
        hsc.fondo = copia.GetComponent<Image>(); hsc.contenido = new Graphic[] { copia.GetComponentInChildren<TextMeshProUGUI>() };
        capa.gameObject.SetActive(false);
        ml.botonPeriodo = botonPeriodo; ml.desplegablePeriodo = capa.gameObject; ml.cerrarDesplegable = botonCierre;

        var linea = Hijo(card, "LineaTitulo");
        Rect(linea, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(0, -150), new Vector2(-80, 2));
        Img(linea, null, new Color(1f, 1f, 1f, 0.10f));
        var lineaA = Hijo(card, "LineaAmbar");
        Rect(lineaA, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(40, -150), new Vector2(420, 2));
        Img(lineaA, null, new Color(Ambar.r, Ambar.g, Ambar.b, 0.9f));

        // columnas (las arma MenuLeaderboard con las mismas posiciones que las filas)
        card.Find("Header").gameObject.SetActive(false);
        var cols = Hijo(card, "Columnas");
        Rect(cols, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), new Vector2(-9, -168), new Vector2(-98, 40));
        for (int i = cols.childCount - 1; i >= 0; i--) Object.DestroyImmediate(cols.GetChild(i).gameObject);

        // tabla con scroll
        var marco = (RectTransform)card.Find("LeaderboardFrame");
        marco.anchorMin = Vector2.zero; marco.anchorMax = Vector2.one; marco.pivot = new Vector2(.5f, .5f);
        marco.offsetMin = new Vector2(40, 70); marco.offsetMax = new Vector2(-40, -215);
        marco.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        var filas = Hijo(marco, "Filas");
        Rect(filas, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 1), Vector2.zero, new Vector2(-18, 0));
        var vlg = Comp<VerticalLayoutGroup>(filas);
        vlg.childControlHeight = true; vlg.childControlWidth = true; vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false; vlg.spacing = 0;
        var csf = Comp<ContentSizeFitter>(filas);
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        filas.SetSiblingIndex(0);
        for (int i = filas.childCount - 1; i >= 0; i--) Object.DestroyImmediate(filas.GetChild(i).gameObject);

        var sr = marco.GetComponent<ScrollRect>();
        sr.content = filas; sr.viewport = marco;

        var texto = ml.leaderboardText.rectTransform;
        var fit = texto.GetComponent<ContentSizeFitter>(); if (fit) Object.DestroyImmediate(fit);
        texto.anchorMin = Vector2.zero; texto.anchorMax = Vector2.one; texto.pivot = new Vector2(.5f, .5f);
        texto.offsetMin = texto.offsetMax = Vector2.zero;
        ml.leaderboardText.alignment = TextAlignmentOptions.Center; ml.leaderboardText.text = ""; ml.leaderboardText.raycastTarget = false;

        var barra = (RectTransform)marco.Find("Scrollbar");
        barra.anchoredPosition = new Vector2(-2, 0); barra.sizeDelta = new Vector2(4, 0);
        barra.GetComponent<Image>().color = new Color(1, 1, 1, 0.06f);
        barra.Find("Sliding Area/Handle").GetComponent<Image>().color = new Color(0.93f, 0.91f, 0.875f, 0.45f);

        // BACK sobre el borde de abajo
        var volver = (RectTransform)card.Find("ButtonVolver");
        // mismo lenguaje que la tarjeta: biselado oscuro, borde fino, brillo ámbar arriba; al pasar el mouse se aclara y el texto va a ámbar
        Rect(volver, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 72));
        var fondoNormal = new Color(0.035f, 0.04f, 0.047f, 0.97f);
        Img(volver, fill, fondoNormal);
        Img(volver.Find("Border"), borde, new Color(1f, 1f, 1f, 0.22f));
        var va = Hijo(volver, "Acento");
        Rect(va, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(150, 22));
        Img(va, AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "acento_glow.png"), Ambar);
        var vIcono = (RectTransform)volver.Find("Icon");
        Rect(vIcono, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-48, 0), new Vector2(28, 28));
        var vLabel = (RectTransform)volver.Find("Label");
        Estirar(vLabel);
        var vlt = vLabel.GetComponent<TextMeshProUGUI>();
        vlt.fontSize = 32; vlt.characterSpacing = 10; vlt.alignment = TextAlignmentOptions.Center; vlt.margin = new Vector4(40, 0, 0, 0);
        // hover sobrio (HoverSutil) en lugar del blanco del menu principal
        var bm = volver.GetComponent<BotonMenu>();
        if (bm) Object.DestroyImmediate(bm);
        var hv = Comp<HoverSutil>(volver);
        hv.fondo = volver.GetComponent<Image>();
        hv.borde = volver.Find("Border").GetComponent<Image>();
        hv.brillo = va.GetComponent<Image>();
        hv.contenido = new Graphic[] { vIcono.GetComponent<Image>(), vlt };
        hv.icono = vIcono;
        hv.fondoNormal = fondoNormal;
        hv.sonidoHover = principal.Find("ButtonLeaderboard").GetComponent<OpcionMenu>().sonidoHover;
        EditorUtility.SetDirty(hv);

        // referencias del script
        ml.filas = filas; ml.columnas = cols; ml.spriteBorde = bordeRecto;
        ml.menuPrincipal = principal.gameObject;
        ml.tituloMenu = principal.Find("GameTitle").GetComponent<TMP_Text>();
        ml.subtituloMenu = principal.Find("GameSubtitle").GetComponent<TMP_Text>();
        ml.ocultarEnMenu = new[] { principal.Find("USERHIGHSCORE").gameObject, principal.Find("Descripcion").gameObject };
        ml.opcionLeaderboard = principal.Find("ButtonLeaderboard").GetComponent<OpcionMenu>();
        // fondo desenfocado: copia chica y borrosa del fondo del menu, que aparece con un fundido al abrir la tabla
        // (una textura ya desenfocada, sin efectos en tiempo real: liviano para WebGL)
        var fondo = principal.GetComponent<Image>();
        var blur = Hijo(principal, "FondoBlur");
        blur.SetSiblingIndex(0);
        Estirar(blur);
        Img(blur, FondoBorroso(fondo.sprite), new Color(1f, 1f, 1f, 0f));
        blur.GetComponent<Image>().preserveAspect = fondo.preserveAspect;
        ml.fondoBlur = blur.GetComponent<Image>();

        EditorUtility.SetDirty(ml);

        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("Leaderboard: estilo aplicado (guardá la escena).");
    }

    internal static T Comp<T>(Transform t) where T : Component { var c = t.GetComponent<T>(); return c != null ? c : t.gameObject.AddComponent<T>(); }

    internal static RectTransform Hijo(Transform padre, string nombre)
    {
        var t = padre.Find(nombre);
        if (t == null)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.layer = padre.gameObject.layer;
            t = go.transform; t.SetParent(padre, false);
        }
        return (RectTransform)t;
    }

    internal static void Rect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = tam;
    }

    internal static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(.5f, .5f); rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    internal static void Img(Transform t, Sprite s, Color c)
    {
        var i = Comp<Image>(t);
        i.sprite = s; i.color = c; i.pixelsPerUnitMultiplier = 1f;
        i.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        i.raycastTarget = t.GetComponent<Selectable>() != null || t.name == "Card" || t.name == "LeaderboardFrame";
    }

    internal static float DistSeg(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    // Sprite blanco generado: alfa(x, y) con x, y en el centro de cada pixel
    internal static Sprite Generar(string nombre, int w, int h, Vector4 borde, System.Func<float, float, float> alfa)
    {
        string ruta = Dir + nombre + ".png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                tex.SetPixel(x, y, new Color(1, 1, 1, alfa(x + .5f, y + .5f)));
        File.WriteAllBytes(ruta, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.spriteBorder = borde;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    static Sprite FondoBorroso(Sprite original)
    {
        const int W = 480, H = 270;
        string ruta = "Assets/UI/Backgrounds/menu_fondo_policia_blur.jpg";
        var rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(original.texture, rt);
        var previo = RenderTexture.active; RenderTexture.active = rt;
        var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
        tex.ReadPixels(new UnityEngine.Rect(0, 0, W, H), 0, 0); tex.Apply();
        RenderTexture.active = previo; RenderTexture.ReleaseTemporary(rt);

        // tres pasadas de caja (radio 3) en horizontal y vertical: parecido a un desenfoque gaussiano
        Color[] px = tex.GetPixels(), tmp = new Color[px.Length];
        for (int pasada = 0; pasada < 3; pasada++)
        {
            Caja(px, tmp, W, H, 3, true);
            Caja(tmp, px, W, H, 3, false);
        }
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes(ruta, tex.EncodeToJPG(88));
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(ruta);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.maxTextureSize = 512;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.textureCompression = TextureImporterCompression.Compressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    static void Caja(Color[] src, Color[] dst, int w, int h, int r, bool horizontal)
    {
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color s = Color.clear; int n = 0;
                for (int k = -r; k <= r; k++)
                {
                    int xx = horizontal ? Mathf.Clamp(x + k, 0, w - 1) : x;
                    int yy = horizontal ? y : Mathf.Clamp(y + k, 0, h - 1);
                    s += src[yy * w + xx]; n++;
                }
                dst[y * w + x] = s / n;
            }
    }

    // Sprite 9-slice con las cuatro esquinas biseladas (relleno o solo el borde), con antialias
    internal static Sprite Chaflan(string nombre, bool soloBorde)
    {
        string ruta = Dir + nombre + ".png";
        if (!File.Exists(ruta))
        {
            const int N = 64; const float bisel = 16f, grosor = 2f;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            float r2 = Mathf.Sqrt(2f);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float px = x + .5f, py = y + .5f, qx = N - px, qy = N - py;
                    float d = Mathf.Min(Mathf.Min(px, py), Mathf.Min(qx, qy));
                    d = Mathf.Min(d, (px + py - bisel) / r2);
                    d = Mathf.Min(d, (qx + py - bisel) / r2);
                    d = Mathf.Min(d, (px + qy - bisel) / r2);
                    d = Mathf.Min(d, (qx + qy - bisel) / r2);
                    float a = Mathf.Clamp01(d + .5f);
                    if (soloBorde) a *= Mathf.Clamp01(grosor - d + .5f);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            File.WriteAllBytes(ruta, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(ruta);
        }
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        if (imp.textureType != TextureImporterType.Sprite || imp.spriteBorder.x < 1f)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.spriteBorder = new Vector4(22, 22, 22, 22);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }
}
