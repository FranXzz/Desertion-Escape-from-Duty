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
        Sprite bordeRecto = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "panel_border.png");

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

        // acentos ámbar: arriba al medio y abajo en las dos puntas
        var acento = (RectTransform)card.Find("AccentBar");
        Rect(acento, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(200, 4));
        Img(acento, pill, Ambar);
        Rect(Hijo(card, "AccentAbajoIzq"), Vector2.zero, Vector2.zero, new Vector2(0, .5f), new Vector2(60, 0), new Vector2(150, 4));
        Img(card.Find("AccentAbajoIzq"), pill, Ambar);
        Rect(Hijo(card, "AccentAbajoDer"), Vector2.right, Vector2.right, new Vector2(1, .5f), new Vector2(-60, 0), new Vector2(150, 4));
        Img(card.Find("AccentAbajoDer"), pill, Ambar);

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
        Img(periodo, fill, new Color(0f, 0f, 0f, 0.35f));
        var pb = Hijo(periodo, "Borde"); Estirar(pb); Img(pb, borde, new Color(1f, 1f, 1f, 0.18f));
        var pt = Hijo(periodo, "Label"); Estirar(pt);
        var ptt = Comp<TextMeshProUGUI>(pt);
        ptt.font = card.Find("Header").GetComponent<TextMeshProUGUI>().font;
        ptt.text = "ALL TIME"; ptt.fontSize = 24; ptt.characterSpacing = 6; ptt.alignment = TextAlignmentOptions.Center;
        ptt.color = new Color(0.604f, 0.627f, 0.651f); ptt.raycastTarget = false;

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
        Rect(volver, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(.5f, .5f), Vector2.zero, new Vector2(330, 78));
        var fondoNormal = new Color(0.075f, 0.085f, 0.1f, 0.97f);
        Img(volver, fill, fondoNormal);
        Img(volver.Find("Border"), borde, new Color(0.93f, 0.91f, 0.875f, 0.35f));
        var bm = volver.GetComponent<BotonMenu>();
        if (bm) { bm.fondoNormal = fondoNormal; EditorUtility.SetDirty(bm); }
        volver.Find("Label").GetComponent<TextMeshProUGUI>().fontSize = 34;

        // referencias del script
        ml.filas = filas; ml.columnas = cols; ml.spriteBorde = bordeRecto;
        ml.menuPrincipal = principal.gameObject;
        ml.tituloMenu = principal.Find("GameTitle").GetComponent<TMP_Text>();
        ml.subtituloMenu = principal.Find("GameSubtitle").GetComponent<TMP_Text>();
        ml.ocultarEnMenu = new[] { principal.Find("USERHIGHSCORE").gameObject, principal.Find("Descripcion").gameObject };
        ml.opcionLeaderboard = principal.Find("ButtonLeaderboard").GetComponent<OpcionMenu>();
        EditorUtility.SetDirty(ml);

        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("Leaderboard: estilo aplicado (guardá la escena).");
    }

    static T Comp<T>(Transform t) where T : Component { var c = t.GetComponent<T>(); return c != null ? c : t.gameObject.AddComponent<T>(); }

    static RectTransform Hijo(Transform padre, string nombre)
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

    static void Rect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 tam)
    {
        rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = piv; rt.anchoredPosition = pos; rt.sizeDelta = tam;
    }

    static void Estirar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(.5f, .5f); rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void Img(Transform t, Sprite s, Color c)
    {
        var i = Comp<Image>(t);
        i.sprite = s; i.color = c; i.pixelsPerUnitMultiplier = 1f;
        i.type = s != null && s.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        if (t.GetComponent<Selectable>() == null && t.name != "Card" && t.name != "LeaderboardFrame") i.raycastTarget = false;
    }

    // Sprite 9-slice con las cuatro esquinas biseladas (relleno o solo el borde), con antialias
    static Sprite Chaflan(string nombre, bool soloBorde)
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
