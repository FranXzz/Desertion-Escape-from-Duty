using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using L = LeaderboardEstilo;

// Rediseño de las ventanas de cuenta (LOG IN / CREATE ACCOUNT / ACCOUNT) y de la del nick con la estetica de
// la leaderboard: ventana encima del menu (fondo desenfocado y oscurecido), tarjeta biselada con icono ámbar,
// titulo a la izquierda y linea, campos biselados con hover sutil y botones con HoverSutil.
// Las posiciones verticales de cada vista las pone MenuCuenta.Layout. Pisa los retoques a mano de estas ventanas.
public static class CuentaEstilo
{
    const string Dir = "Assets/UI/Sprites/";
    static readonly Color Ambar = new Color(0.949f, 0.639f, 0.227f, 1f);

    [MenuItem("Tools/Remaster/Menu/Estilo cuenta")]
    public static void Aplicar()
    {
        var escena = EditorSceneManager.GetActiveScene();
        var raiz = GameObject.Find("MENUCONSCRIPT");
        if (raiz == null || !escena.path.EndsWith("Menu.unity")) { Debug.LogError("Abrí la escena Menu primero."); return; }

        Sprite fill = L.Chaflan("chaflan_fill", false), borde = L.Chaflan("chaflan_borde", true);
        Sprite glow = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "acento_glow.png");
        Sprite perfil = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "icon_profile.png");

        var r = raiz.transform;
        var principal = r.Find("MenuPrincipal");
        var tic = principal.Find("ButtonLeaderboard").GetComponent<OpcionMenu>().sonidoHover;
        var blur = principal.Find("FondoBlur");

        foreach (var nombre in new[] { "PanelCuenta", "PanelNickName" })
        {
            var panel = r.Find(nombre);
            bool cuenta = nombre == "PanelCuenta";

            // ventana encima del panel que este abierto: fondo desenfocado y oscurecido
            panel.GetComponent<Image>().enabled = false;
            panel.Find("Vignette").gameObject.SetActive(false);
            var dim = panel.Find("Dim").GetComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f); dim.raycastTarget = true; // bloquea los clics al menu de atras
            var modo = L.Comp<ModoMenuFondo>(panel);
            modo.soloFondo = true;
            modo.fondoBlur = blur ? blur.GetComponent<Image>() : null;
            EditorUtility.SetDirty(modo);

            var card = (RectTransform)panel.Find("Card");
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(760, cuenta ? 800 : 560);
            L.Img(card, fill, new Color(0.035f, 0.04f, 0.047f, 0.95f));
            L.Img(card.Find("Border"), borde, new Color(1f, 1f, 1f, 0.16f));
            var acento = (RectTransform)card.Find("AccentBar");
            L.Rect(acento, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, .5f), Vector2.zero, new Vector2(220, 26));
            L.Img(acento, glow, Ambar);
            var abIzq = L.Hijo(card, "AccentAbajoIzq");
            L.Rect(abIzq, Vector2.zero, Vector2.zero, new Vector2(0, .5f), new Vector2(30, 0), new Vector2(150, 26));
            L.Img(abIzq, glow, Ambar);
            var abDer = L.Hijo(card, "AccentAbajoDer");
            L.Rect(abDer, Vector2.right, Vector2.right, new Vector2(1, .5f), new Vector2(-30, 0), new Vector2(150, 26));
            L.Img(abDer, glow, Ambar);

            // cabecera: icono + titulo a la izquierda y linea
            var icono = L.Hijo(card, "TitleIcon");
            L.Rect(icono, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(50, -86), new Vector2(52, 52));
            L.Img(icono, perfil, Ambar);
            icono.GetComponent<Image>().preserveAspect = true;
            var titulo = (RectTransform)card.Find("Text crear");
            L.Rect(titulo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(120, -86), new Vector2(600, 80));
            var tt = titulo.GetComponent<TextMeshProUGUI>();
            tt.alignment = TextAlignmentOptions.MidlineLeft; tt.fontSize = 56; tt.characterSpacing = 4;
            tt.enableAutoSizing = true; tt.fontSizeMin = 36; tt.fontSizeMax = 56;
            var linea = L.Hijo(card, "LineaTitulo");
            L.Rect(linea, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(0, -140), new Vector2(-80, 2));
            L.Img(linea, null, new Color(1f, 1f, 1f, 0.10f));
            var lineaA = L.Hijo(card, "LineaAmbar");
            L.Rect(lineaA, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, .5f), new Vector2(40, -140), new Vector2(300, 2));
            L.Img(lineaA, null, new Color(Ambar.r, Ambar.g, Ambar.b, 0.9f));

            if (cuenta)
            {
                foreach (var campo in new[] { "InputUsuario", "InputContrasena", "InputConfirmar" }) Campo((RectTransform)card.Find(campo), fill, borde, tic);
                foreach (var b in new[] { "ButtonPrincipal", "ButtonCerrarSesion", "ButtonInvitado" })
                {
                    var rb = (RectTransform)card.Find(b);
                    bool back = b == "ButtonInvitado";
                    rb.pivot = new Vector2(.5f, back ? .5f : 0f);
                    rb.anchoredPosition = new Vector2(0, rb.anchoredPosition.y);
                    rb.sizeDelta = new Vector2(back ? 300 : 440, back ? 72 : 80);
                    CustomizationEstilo.BotonSobrio(rb, fill, borde, glow, tic, null, -10f);
                    if (back)
                    {
                        // BACK con su flecha, como en los otros menus
                        var ic = rb.Find("Icon"); ic.gameObject.SetActive(true);
                        CustomizationEstilo.BotonSobrio(rb, fill, borde, glow, tic, "BACK", -10f);
                        rb.Find("Label").GetComponent<TextMeshProUGUI>().fontSize = 32;
                        ((RectTransform)rb.Find("Acento")).sizeDelta = new Vector2(150, 22);
                    }
                }
                // link de cambiar entre LOG IN y SIGN UP: texto sin recuadro, con el mismo hover
                var link = (RectTransform)card.Find("ButtonCambiarModo");
                link.anchoredPosition = new Vector2(0, link.anchoredPosition.y);
                link.sizeDelta = new Vector2(560, 56);
                var bmL = link.GetComponent<BotonMenu>(); if (bmL) Object.DestroyImmediate(bmL);
                L.Img(link, fill, new Color(0f, 0f, 0f, 0f));
                var ll = link.Find("Label").GetComponent<TextMeshProUGUI>(); ll.fontSize = 26; ll.characterSpacing = 2;
                var hl = L.Comp<HoverSutil>(link);
                hl.fondo = link.GetComponent<Image>(); hl.borde = null; hl.brillo = null; hl.icono = null;
                hl.contenido = new Graphic[] { ll };
                hl.fondoNormal = new Color(0f, 0f, 0f, 0f); hl.fondoHover = HoverSutil.FondoHoverMenu;
                hl.contenidoNormal = new Color(0.72f, 0.72f, 0.70f); hl.sonidoHover = tic;
                EditorUtility.SetDirty(hl);

                var estado = card.Find("TextoEstado").GetComponent<TextMeshProUGUI>(); estado.fontSize = 26;
                var info = card.Find("TextoInfo").GetComponent<TextMeshProUGUI>(); info.fontSize = 30; info.color = new Color(0.78f, 0.78f, 0.76f);
            }
            else
            {
                var campo = (RectTransform)card.Find("TextfieldNickName");
                campo.anchoredPosition = new Vector2(0, -190);
                Campo(campo, fill, borde, tic);
                var aviso = (RectTransform)card.Find("textadvise");
                aviso.anchoredPosition = new Vector2(0, -285);
                var at = aviso.GetComponent<TextMeshProUGUI>(); at.fontSize = 24; at.color = new Color(0.6f, 0.62f, 0.65f);
                var ok = (RectTransform)card.Find("ButtonOK");
                ok.pivot = new Vector2(.5f, .5f); ok.anchoredPosition = Vector2.zero; ok.sizeDelta = new Vector2(320, 72);
                CustomizationEstilo.BotonSobrio(ok, fill, borde, glow, tic, null, -10f);
                ok.Find("Label").GetComponent<TextMeshProUGUI>().fontSize = 32;
                ((RectTransform)ok.Find("Acento")).sizeDelta = new Vector2(150, 22);
            }
        }

        EditorSceneManager.MarkSceneDirty(escena);
        Debug.Log("Cuenta: estilo aplicado (guardá la escena).");
    }

    // Campo de texto biselado: fondo oscuro, borde fino que pasa a ámbar con el mouse encima
    static void Campo(RectTransform campo, Sprite fill, Sprite borde, AudioSource tic)
    {
        if (campo == null) return;
        campo.sizeDelta = new Vector2(600, 76);
        campo.GetComponent<Selectable>().transition = Selectable.Transition.None;
        L.Img(campo, fill, new Color(0f, 0f, 0f, 0.35f));
        L.Img(campo.Find("Border"), borde, new Color(1f, 1f, 1f, 0.18f));
        var hv = L.Comp<HoverSutil>(campo);
        hv.fondo = campo.GetComponent<Image>();
        hv.borde = campo.Find("Border").GetComponent<Image>();
        hv.brillo = null; hv.icono = null; hv.contenido = new Graphic[0];
        hv.fondoNormal = new Color(0f, 0f, 0f, 0.35f);
        hv.fondoHover = new Color(0f, 0f, 0f, 0.45f); // en los campos se escribe: el fondo no se pinta, solo el borde
        hv.sonidoHover = null;
        EditorUtility.SetDirty(hv);
    }
}
