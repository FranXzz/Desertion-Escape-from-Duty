using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Rework visual de los menús. Reestiliza los objetos existentes (mantiene botones, scripts y eventos).
public static class UIRestyle
{
    // Paleta
    public static readonly Color Charcoal = Hex("1A1D1F");
    public static readonly Color Bone = Hex("EDE8DF");
    public static readonly Color Amber = Hex("F2A33A");
    public static readonly Color Danger = Hex("D8452F");
    public static readonly Color Muted = Hex("9AA0A6");

    const string S = "Assets/UI/Sprites/";
    static TMP_FontAsset titleFont, bodyFont;

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    static Color A(Color c, float a) { c.a = a; return c; }
    static Sprite Spr(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(S + n + ".png");

    static void LoadFonts()
    {
        titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/BlackOpsOne SDF.asset") ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Anton SDF.asset") ?? TMP_Settings.defaultFontAsset;
        bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/Fonts/Oswald-Bold SDF.asset") ?? TMP_Settings.defaultFontAsset;
    }
    static TMP_FontAsset FindFont(string contains)
    {
        foreach (var g in AssetDatabase.FindAssets("t:TMP_FontAsset"))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileName(p).Contains(contains)) return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(p);
        }
        return null;
    }

    // ---------------- helpers ----------------
    static RectTransform RT(Component c) => (RectTransform)c.transform;
    static RectTransform Find(Transform root, string path) => (RectTransform)root.Find(path);

    static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot ?? anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }
    static void Stretch(RectTransform rt, float inset = 0)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        rt.localScale = Vector3.one;
    }
    static RectTransform Child(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t == null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            go.transform.SetParent(parent, false);
            t = go.transform;
        }
        return (RectTransform)t;
    }
    static Image Img(RectTransform rt, string sprite, Color color, bool raycast = false)
    {
        var img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
        if (img == null) img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite == null ? null : Spr(sprite);
        img.type = sprite != null && (sprite.StartsWith("panel") || sprite == "pill") ? Image.Type.Sliced : Image.Type.Simple;
        img.preserveAspect = sprite != null && sprite.StartsWith("icon");
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }
    static TextMeshProUGUI Txt(RectTransform rt, string text, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Center, float spacing = 0)
    {
        var t = rt.GetComponent<TextMeshProUGUI>();
        if (t == null) t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (text != null) t.text = text;
        t.font = font; t.fontSharedMaterial = font.material;
        t.fontSize = size; t.enableAutoSizing = false;
        t.color = color; t.alignment = align; t.characterSpacing = spacing;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        t.fontStyle = FontStyles.Normal;
        return t;
    }
    static RectTransform Card(Transform parent, Vector2 size, Vector2 pos)
    {
        var card = Child(parent, "Card");
        Place(card, new Vector2(0.5f, 0.5f), pos, size);
        Img(card, "panel_fill", A(Charcoal, 0.92f), true);
        var border = Child(card, "Border");
        Stretch(border);
        Img(border, "panel_border", A(Amber, 0.35f));
        var bar = Child(card, "AccentBar");
        Place(bar, new Vector2(0.5f, 1f), new Vector2(0, -2), new Vector2(120, 5), new Vector2(0.5f, 1f));
        Img(bar, "pill", Amber);
        border.SetAsFirstSibling(); card.SetAsLastSibling();
        return card;
    }
    static void Dim(RectTransform rt, float alpha)
    {
        Stretch(rt);
        Img(rt, null, new Color(0, 0, 0, alpha), true);
    }
    static void Title(RectTransform card, string text, Color color, float y, float size = 64)
    {
        var t = Child(card, "Title");
        Place(t, new Vector2(0.5f, 1f), new Vector2(0, y), new Vector2(card.sizeDelta.x - 40, size + 20), new Vector2(0.5f, 1f));
        Txt(t, text, titleFont, size, color, TextAlignmentOptions.Center, 2);
    }

    // Botón: primary = ámbar con texto oscuro; secondary = oscuro con borde.
    static void StyleButton(Button btn, Vector2 size, bool primary, string icon, string label)
    {
        var rt = RT(btn);
        rt.sizeDelta = size;
        var img = btn.GetComponent<Image>();
        img.sprite = Spr("panel_fill"); img.type = Image.Type.Sliced; img.preserveAspect = false;
        img.color = primary ? Amber : A(Hex("2A2E31"), 0.95f);
        img.raycastTarget = true;

        var cb = btn.colors;
        cb.normalColor = Color.white; cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f); cb.selectedColor = Color.white;
        cb.disabledColor = new Color(1, 1, 1, 0.4f); cb.colorMultiplier = 1.2f; cb.fadeDuration = 0.08f;
        btn.colors = cb; btn.transition = Selectable.Transition.ColorTint;

        // Apagar contenido viejo (íconos/textos previos)
        foreach (Transform ch in rt)
            if (ch.name != "Icon" && ch.name != "Label" && ch.name != "Border") ch.gameObject.SetActive(false);

        if (!primary)
        {
            var b = Child(rt, "Border"); Stretch(b); Img(b, "panel_border", A(Bone, 0.25f)); b.SetAsFirstSibling();
        }
        else { var b = rt.Find("Border"); if (b) b.gameObject.SetActive(false); }

        Color fg = primary ? Charcoal : Bone;
        bool hasLabel = !string.IsNullOrEmpty(label);
        if (icon != null)
        {
            var ic = Child(rt, "Icon");
            float s = Mathf.Min(size.y * 0.45f, 40f);
            if (hasLabel) Place(ic, new Vector2(0, 0.5f), new Vector2(26, 0), new Vector2(s, s), new Vector2(0, 0.5f));
            else Place(ic, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.y * 0.5f, size.y * 0.5f));
            Img(ic, icon, fg);
        }
        if (hasLabel)
        {
            var lb = Child(rt, "Label");
            Stretch(lb);
            lb.offsetMin = new Vector2(icon != null ? 40 : 0, 0);
            Txt(lb, label, bodyFont, size.y * 0.38f, fg, TextAlignmentOptions.Center, 4);
        }
    }

    static void SetCanvasScaler(Canvas c)
    {
        var sc = c.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        sc.matchWidthOrHeight = 1f;
    }

    // ================= ESCENA GAME =================
    [MenuItem("Tools/Remaster/5 - Rework UI de Game (escena abierta)")]
    public static void RestyleGame()
    {
        LoadFonts();
        var ui = GameObject.Find("UI");
        if (ui == null) { Debug.LogError("[Remaster] No encontré el Canvas UI (abrí Game)."); return; }
        var root = ui.transform;
        SetCanvasScaler(ui.GetComponent<Canvas>());

        // --- Metros (HUD) ---
        var metros = Find(root, "Metros") ?? Find(root, "HUD_Distance/Metros");
        var pill = Child(root, "HUD_Distance");
        Place(pill, new Vector2(0f, 1f), new Vector2(36, -32), new Vector2(300, 96), new Vector2(0f, 1f)); // arriba a la izquierda
        Img(pill, "pill", A(Charcoal, 0.78f));
        var pb = Child(pill, "Border"); Stretch(pb); Img(pb, "pill", A(Amber, 0f));
        pb.gameObject.SetActive(false);
        metros.SetParent(pill, false);
        Stretch(metros);
        metros.offsetMin = new Vector2(0, 18);
        Txt(metros, "0<size=55%> m</size>", bodyFont, 58, Bone, TextAlignmentOptions.Center, 1);
        metros.GetComponent<TextMeshProUGUI>().richText = true;
        var cap = Child(pill, "Caption");
        Place(cap, new Vector2(0.5f, 0f), new Vector2(0, 10), new Vector2(260, 24), new Vector2(0.5f, 0f));
        Txt(cap, "DISTANCE", bodyFont, 18, Amber, TextAlignmentOptions.Center, 8);

        // --- Botón de pausa ---
        var pauseBtn = Find(root, "PauseButton").GetComponent<Button>();
        Place(RT(pauseBtn), new Vector2(1, 1), new Vector2(-36, -32), new Vector2(96, 96));
        var pimg = pauseBtn.GetComponent<Image>();
        pimg.sprite = Spr("circle"); pimg.type = Image.Type.Simple; pimg.color = A(Charcoal, 0.78f);
        foreach (Transform ch in RT(pauseBtn)) if (ch.name != "Icon" && ch.name != "Ring") ch.gameObject.SetActive(false);
        var ring = Child(RT(pauseBtn), "Ring"); Stretch(ring); Img(ring, "circle_border", A(Bone, 0.25f));
        var pic = Child(RT(pauseBtn), "Icon"); Place(pic, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44, 44)); Img(pic, "icon_pause", Bone);

        // --- Menú de pausa ---
        var pause = Find(root, "PauseMenu");
        Dim(pause, 0.6f);
        var pcard = Card(pause, new Vector2(560, 450), Vector2.zero);
        Title(pcard, "PAUSED", Bone, -48, 72);
        var sub = Child(pcard, "Subtitle");
        Place(sub, new Vector2(0.5f, 1f), new Vector2(0, -142), new Vector2(480, 30), new Vector2(0.5f, 1f));
        Txt(sub, "TAKE A BREATH, SOLDIER", bodyFont, 22, Muted, TextAlignmentOptions.Center, 6);

        var resume = (Find(pause, "Resume") ?? Find(pcard, "Resume")).GetComponent<Button>();
        var home = (Find(pause, "Home") ?? Find(pcard, "Home")).GetComponent<Button>();
        resume.transform.SetParent(pcard, false); home.transform.SetParent(pcard, false);
        var bsize = new Vector2(400, 84);
        StyleButton(resume, bsize, true, "icon_play", "RESUME");
        Place(RT(resume), new Vector2(0.5f, 0.5f), new Vector2(0, -20), bsize);

        // Fran no quiere Reiniciar en la pausa: si quedó de una versión anterior, se borra.
        var retryT = pcard.Find("Retry");
        if (retryT != null) UnityEngine.Object.DestroyImmediate(retryT.gameObject);
        StyleButton(home, bsize, false, "icon_home", "MAIN MENU");
        Place(RT(home), new Vector2(0.5f, 0.5f), new Vector2(0, -124), bsize);

        // --- Game Over ---
        var go = Find(root, "GameOverMenu");
        Dim(go, 0.7f);
        var gcard = Card(go, new Vector2(640, 640), Vector2.zero);
        gcard.Find("AccentBar").GetComponent<Image>().color = Danger;
        gcard.Find("Border").GetComponent<Image>().color = A(Danger, 0.45f);
        var tgo = Find(go, "textGameOver") ?? Find(gcard, "textGameOver"); tgo.SetParent(gcard, false);
        Place(tgo, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(600, 110), new Vector2(0.5f, 1f));
        Txt(tgo, "GAME OVER", titleFont, 88, Danger, TextAlignmentOptions.Center, 2);
        var sub2 = Child(gcard, "Subtitle");
        Place(sub2, new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(560, 30), new Vector2(0.5f, 1f));
        Txt(sub2, "YOU WERE CAUGHT", bodyFont, 22, Muted, TextAlignmentOptions.Center, 8);

        var pl = Find(go, "PuntajeLetras") ?? Find(gcard, "PuntajeLetras"); pl.SetParent(gcard, false);
        Place(pl, new Vector2(0.5f, 0.5f), new Vector2(0, 92), new Vector2(400, 34));
        Txt(pl, "DISTANCE", bodyFont, 26, Amber, TextAlignmentOptions.Center, 10);
        var pj = Find(go, "Puntaje") ?? Find(gcard, "Puntaje"); pj.SetParent(gcard, false);
        Place(pj, new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(560, 110));
        Txt(pj, "0<size=50%> m</size>", bodyFont, 104, Bone, TextAlignmentOptions.Center, 0);
        pj.GetComponent<TextMeshProUGUI>().richText = true;
        var best = Child(gcard, "Record");
        Place(best, new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(560, 34));
        Txt(best, "BEST  0 m", bodyFont, 26, Muted, TextAlignmentOptions.Center, 6);
        var gm = UnityEngine.Object.FindFirstObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm != null)
        {
            var so = new SerializedObject(gm);
            var prop = so.FindProperty("uiRecord");
            if (prop != null) { prop.objectReferenceValue = best.GetComponent<TextMeshProUGUI>(); so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        var panel = Find(go, "Panel") ?? Find(gcard, "Panel"); panel.SetParent(gcard, false);
        var pimgP = panel.GetComponent<Image>(); if (pimgP) pimgP.color = new Color(0, 0, 0, 0);
        Place(panel, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(560, 84), new Vector2(0.5f, 0f));
        var hl = panel.GetComponent<HorizontalLayoutGroup>();
        hl.spacing = 24; hl.childAlignment = TextAnchor.MiddleCenter; hl.padding = new RectOffset();
        hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
        StyleButton(Find(panel, "JugarButton").GetComponent<Button>(), new Vector2(268, 84), true, "icon_retry", "RETRY");
        StyleButton(Find(panel, "MenuButton").GetComponent<Button>(), new Vector2(268, 84), false, "icon_home", "MENU");

        var scene = ui.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Remaster] UI de Game reestilizada.");
    }

    // ================= ESCENA MENU =================
    [MenuItem("Tools/Remaster/6 - Rework UI de Menu (escena abierta)")]
    public static void RestyleMenu()
    {
        LoadFonts();
        var canvasGo = GameObject.Find("MENUCONSCRIPT");
        if (canvasGo == null) { Debug.LogError("[Remaster] No encontré MENUCONSCRIPT (abrí Menu)."); return; }
        var root = canvasGo.transform;
        SetCanvasScaler(canvasGo.GetComponent<Canvas>());

        // --- Menú principal ---
        var fondo = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Imgs/MenuFondo.png");
        var main = Find(root, "MenuPrincipal");
        Stretch(main);
        SetBackground(main, fondo);
        var shade = Child(main, "Shade"); Stretch(shade); shade.SetSiblingIndex(0);
        var simg = Img(shade, "gradient_v", new Color(0, 0, 0, 0.85f));
        shade.localRotation = Quaternion.Euler(0, 0, 90); // gradiente horizontal: oscuro a la izquierda
        shade.anchorMin = shade.anchorMax = new Vector2(0, 0.5f); shade.pivot = new Vector2(0.5f, 0.5f);
        shade.sizeDelta = new Vector2(1400, 1100); shade.anchoredPosition = new Vector2(550, 0);
        // como el sprite sube de transparente (abajo) a opaco (arriba), rotado 90° queda opaco a la izquierda

        var title = Child(main, "GameTitle");
        Place(title, new Vector2(0, 1), new Vector2(120, -120), new Vector2(900, 130), new Vector2(0, 1));
        Txt(title, "DESERTION", titleFont, 120, Bone, TextAlignmentOptions.Left, 2);
        var subT = Child(main, "GameSubtitle");
        Place(subT, new Vector2(0, 1), new Vector2(126, -252), new Vector2(900, 44), new Vector2(0, 1));
        Txt(subT, "ESCAPE FROM DUTY", bodyFont, 36, Amber, TextAlignmentOptions.Left, 14);
        var line = Child(main, "TitleLine");
        Place(line, new Vector2(0, 1), new Vector2(126, -308), new Vector2(140, 5), new Vector2(0, 1));
        Img(line, "pill", Amber);

        var bs = new Vector2(440, 88);
        float x0 = 126, y0 = -400, step = 108;
        void MainBtn(string name, int i, bool primary, string icon, string label)
        {
            var b = Find(main, name).GetComponent<Button>();
            StyleButton(b, bs, primary, icon, label);
            Place(RT(b), new Vector2(0, 1), new Vector2(x0, y0 - i * step), bs, new Vector2(0, 1));
            AlignLeft(b);
        }
        MainBtn("ButtonPLAY", 0, true, "icon_play", "PLAY");
        MainBtn("ButtonLeaderboard", 1, false, "icon_trophy", "LEADERBOARD");
        MainBtn("ButtonSETTINGS", 2, false, "icon_gear", "SETTINGS");
        MainBtn("ButtonQUIT", 3, false, "icon_quit", "QUIT");

        var hs = Find(main, "USERHIGHSCORE");
        Place(hs, new Vector2(0, 1), new Vector2(x0, y0 - 4 * step - 18), new Vector2(440, 40), new Vector2(0, 1));
        Txt(hs, null, bodyFont, 28, Bone, TextAlignmentOptions.Left, 4);

        void Social(string name, int i)
        {
            var b = Find(main, name);
            Place(b, new Vector2(1, 0), new Vector2(-40 - i * 76, 36), new Vector2(60, 60), new Vector2(1, 0));
            var im = b.GetComponent<Image>(); im.preserveAspect = true; im.color = A(Color.white, 0.85f);
        }
        Social("GitHubButton", 0); Social("LinkedinButton", 1);

        // --- Opciones ---
        var opt = Find(root, "MenuOpciones");
        Stretch(opt);
        SetBackground(opt, fondo);
        var od = Child(opt, "Dim"); Dim(od, 0.55f); od.SetSiblingIndex(0);
        var ocard = Card(opt, new Vector2(680, 760), Vector2.zero);
        Title(ocard, "SETTINGS", Bone, -44, 64);

        // Segundo slider (efectos) y su etiqueta, duplicados de los de volumen
        var musicSliderRT = Find(opt, "Slider") ?? Find(ocard, "Slider");
        musicSliderRT.SetParent(ocard, false);
        var musicLabelRT = Find(opt, "TextVolumen") ?? Find(ocard, "TextVolumen");
        musicLabelRT.SetParent(ocard, false);
        var sfxSliderRT = Find(ocard, "SliderSFX");
        if (sfxSliderRT == null) { sfxSliderRT = (RectTransform)UnityEngine.Object.Instantiate(musicSliderRT.gameObject, ocard).transform; sfxSliderRT.name = "SliderSFX"; }
        var sfxLabelRT = Find(ocard, "TextEfectos");
        if (sfxLabelRT == null) { sfxLabelRT = (RectTransform)UnityEngine.Object.Instantiate(musicLabelRT.gameObject, ocard).transform; sfxLabelRT.name = "TextEfectos"; }

        void Row(string labelName, string ctrlName, int i, string text, float ctrlHeight)
        {
            float y = -168 - i * 116;
            var l = Find(opt, labelName) ?? Find(ocard, labelName); l.SetParent(ocard, false);
            Place(l, new Vector2(0, 1), new Vector2(60, y), new Vector2(560, 32), new Vector2(0, 1));
            Txt(l, text, bodyFont, 24, Amber, TextAlignmentOptions.Left, 8);
            var c = Find(opt, ctrlName) ?? Find(ocard, ctrlName); c.SetParent(ocard, false);
            Place(c, new Vector2(0, 1), new Vector2(60, y - 40), new Vector2(560, ctrlHeight), new Vector2(0, 1));
        }
        Row("TextVolumen", "Slider", 0, "MUSIC", 48);
        Row("TextEfectos", "SliderSFX", 1, "SOUND EFFECTS", 48);
        Row("TextRes", "Resolution", 2, "RESOLUTION", 56);
        Row("TextFpsLimit", "Dropdown_FPS", 3, "FPS LIMIT", 56);

        var mo = canvasGo.GetComponent<MenuOpciones>();
        var musicSlider = musicSliderRT.GetComponent<Slider>();
        var sfxSlider = sfxSliderRT.GetComponent<Slider>();
        foreach (var s in new[] { musicSlider, sfxSlider })
        {
            for (int i = s.onValueChanged.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(s.onValueChanged, i);
            s.minValue = 0; s.maxValue = 1; s.wholeNumbers = false; s.SetValueWithoutNotify(0.8f);
            StyleSlider(s);
        }
        if (mo != null)
        {
            UnityEventTools.AddPersistentListener(musicSlider.onValueChanged, new UnityAction<float>(mo.CambiarMusica));
            UnityEventTools.AddPersistentListener(sfxSlider.onValueChanged, new UnityAction<float>(mo.CambiarEfectos));
            var so = new SerializedObject(mo);
            so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        ValueLabel(ocard, musicLabelRT, musicSlider);
        ValueLabel(ocard, sfxLabelRT, sfxSlider);
        StyleDropdown(Find(ocard, "Resolution").GetComponent<TMP_Dropdown>());
        StyleDropdown(Find(ocard, "Dropdown_FPS").GetComponent<TMP_Dropdown>());
        var oback = (Find(opt, "ButtonVolver") ?? Find(ocard, "ButtonVolver")).GetComponent<Button>();
        oback.transform.SetParent(ocard, false);
        StyleButton(oback, new Vector2(300, 76), false, "icon_back", "BACK");
        Place(RT(oback), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(300, 76), new Vector2(0.5f, 0));

        // --- Leaderboard ---
        var lb = Find(root, "MenuLeaderboard");
        Stretch(lb);
        SetBackground(lb, fondo);
        var ld = Child(lb, "Dim"); Dim(ld, 0.6f); ld.SetSiblingIndex(0);
        var lcard = Card(lb, new Vector2(760, 860), Vector2.zero);
        Title(lcard, "LEADERBOARD", Bone, -44, 64);
        var trophy = Child(lcard, "TitleIcon");
        Place(trophy, new Vector2(0.5f, 1), new Vector2(0, -126), new Vector2(40, 40), new Vector2(0.5f, 1)); Img(trophy, "icon_trophy", Amber);
        var header = Child(lcard, "Header");
        Place(header, new Vector2(0.5f, 1), new Vector2(0, -186), new Vector2(660, 30), new Vector2(0.5f, 1));
        Txt(header, "<pos=2%>#<pos=16%>PLAYER<pos=80%>DISTANCE", bodyFont, 20, Muted, TextAlignmentOptions.Left, 6).richText = true;
        var frame = (Find(lb, "LeaderboardFrame") ?? Find(lcard, "LeaderboardFrame"));
        frame.SetParent(lcard, false);
        Place(frame, new Vector2(0.5f, 1), new Vector2(0, -224), new Vector2(660, 500), new Vector2(0.5f, 1));
        var fimg = frame.GetComponent<Image>(); if (fimg) { fimg.sprite = Spr("panel_fill"); fimg.type = Image.Type.Sliced; fimg.color = A(Color.black, 0.25f); }
        var ltext = frame.Find("LeaderboardText");
        if (ltext != null)
        {
            var lrt = (RectTransform)ltext;
            lrt.anchorMin = new Vector2(0, 1); lrt.anchorMax = new Vector2(1, 1); lrt.pivot = new Vector2(0.5f, 1);
            lrt.offsetMin = new Vector2(16, lrt.offsetMin.y); lrt.offsetMax = new Vector2(-16, -12);
            var t = Txt(lrt, "", bodyFont, 30, Bone, TextAlignmentOptions.TopLeft, 1);
            t.richText = true; t.lineSpacing = 22; t.textWrappingMode = TextWrappingModes.NoWrap;
            var fitter = lrt.GetComponent<ContentSizeFitter>();
            if (fitter == null) fitter = lrt.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            SetupScroll(frame, lrt);
        }
        var lback = (Find(lb, "ButtonVolver") ?? Find(lcard, "ButtonVolver")).GetComponent<Button>();
        lback.transform.SetParent(lcard, false);
        StyleButton(lback, new Vector2(300, 76), false, "icon_back", "BACK");
        Place(RT(lback), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(300, 76), new Vector2(0.5f, 0));

        // --- Nickname ---
        var nick = Find(root, "PanelNickName");
        Stretch(nick);
        SetBackground(nick, fondo);
        var nd = Child(nick, "Dim"); Dim(nd, 0.55f); nd.SetSiblingIndex(0);
        var marco = nick.Find("marco"); if (marco) marco.gameObject.SetActive(false);
        var ncard = Card(nick, new Vector2(700, 520), Vector2.zero);
        var ntitle = Find(nick, "Text crear") ?? Find(ncard, "Text crear"); ntitle.SetParent(ncard, false);
        Place(ntitle, new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(640, 70), new Vector2(0.5f, 1));
        Txt(ntitle, "CREATE YOUR NICKNAME", titleFont, 44, Bone, TextAlignmentOptions.Center, 1);
        var input = (Find(nick, "TextfieldNickName") ?? Find(ncard, "TextfieldNickName")).GetComponent<TMP_InputField>();
        input.transform.SetParent(ncard, false);
        Place(RT(input), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(560, 76), new Vector2(0.5f, 1));
        var iimg = input.GetComponent<Image>(); iimg.sprite = Spr("panel_fill"); iimg.type = Image.Type.Sliced; iimg.color = A(Color.black, 0.45f);
        var ib = Child(RT(input), "Border"); Stretch(ib); Img(ib, "panel_border", A(Amber, 0.6f)); ib.SetAsFirstSibling();
        if (input.textComponent) Txt(RT(input.textComponent), null, bodyFont, 30, Bone, TextAlignmentOptions.Left, 2);
        if (input.placeholder is TextMeshProUGUI ph) { Txt(RT(ph), "Enter your nickname...", bodyFont, 28, A(Muted, 0.8f), TextAlignmentOptions.Left, 2); ph.fontStyle = FontStyles.Italic; }
        input.caretColor = Amber; input.customCaretColor = true; input.selectionColor = A(Amber, 0.35f);
        var advise = Find(nick, "textadvise") ?? Find(ncard, "textadvise"); advise.SetParent(ncard, false);
        Place(advise, new Vector2(0.5f, 1), new Vector2(0, -252), new Vector2(560, 70), new Vector2(0.5f, 1));
        var at = Txt(advise, "No spaces, up to 50 characters.", bodyFont, 22, Muted, TextAlignmentOptions.Center, 2);
        at.textWrappingMode = TextWrappingModes.Normal;
        var ok = (Find(nick, "ButtonOK") ?? Find(ncard, "ButtonOK")).GetComponent<Button>();
        ok.transform.SetParent(ncard, false);
        StyleButton(ok, new Vector2(360, 84), true, "icon_play", "CONFIRM");
        Place(RT(ok), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(360, 84), new Vector2(0.5f, 0));

        var scene = canvasGo.scene;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Remaster] UI de Menu reestilizada.");
    }

    static void AlignLeft(Button b)
    {
        var rt = RT(b);
        var ic = rt.Find("Icon") as RectTransform;
        var lb = rt.Find("Label") as RectTransform;
        if (ic) ic.anchoredPosition = new Vector2(30, 0);
        if (lb)
        {
            lb.offsetMin = new Vector2(88, 0);
            lb.GetComponent<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
        }
    }

    // Slider: riel fino oscuro, relleno ámbar y perilla blanca con anillo ámbar y halo.
    static void StyleSlider(Slider s)
    {
        var rt = RT(s);
        var bg = rt.Find("Background") as RectTransform;
        if (bg) { bg.anchorMin = new Vector2(0, 0.5f); bg.anchorMax = new Vector2(1, 0.5f); bg.pivot = new Vector2(0.5f, 0.5f); bg.anchoredPosition = Vector2.zero; bg.sizeDelta = new Vector2(0, 10); Img(bg, "pill", A(Color.black, 0.55f)); }
        var fillArea = rt.Find("Fill Area") as RectTransform;
        if (fillArea) { fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.pivot = new Vector2(0.5f, 0.5f); fillArea.anchoredPosition = Vector2.zero; fillArea.sizeDelta = new Vector2(0, 10); }
        var fill = rt.Find("Fill Area/Fill") as RectTransform;
        if (fill) { fill.anchorMin = new Vector2(0, 0); fill.anchorMax = new Vector2(0, 1); fill.offsetMin = Vector2.zero; fill.offsetMax = Vector2.zero; Img(fill, "pill", Amber); }
        var slideArea = rt.Find("Handle Slide Area") as RectTransform;
        if (slideArea) { slideArea.anchorMin = Vector2.zero; slideArea.anchorMax = Vector2.one; slideArea.offsetMin = new Vector2(14, 0); slideArea.offsetMax = new Vector2(-14, 0); }
        var handle = rt.Find("Handle Slide Area/Handle") as RectTransform;
        if (handle)
        {
            handle.anchorMin = new Vector2(handle.anchorMin.x, 0.5f); handle.anchorMax = new Vector2(handle.anchorMax.x, 0.5f);
            handle.sizeDelta = new Vector2(30, 30);
            Img(handle, "circle", Bone, true);
            var glow = Child(handle, "Glow"); Place(glow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52, 52)); Img(glow, "circle", A(Amber, 0.18f)); glow.SetAsFirstSibling();
            var ring = Child(handle, "Ring"); Place(ring, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30)); Img(ring, "circle_border", Amber);
            var dot = Child(handle, "Dot"); Place(dot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10, 10)); Img(dot, "circle", Amber);
        }
        s.transition = Selectable.Transition.ColorTint;
        var cb = s.colors; cb.normalColor = Color.white; cb.highlightedColor = Hex("FFF4E0"); cb.pressedColor = Hex("FFE2B0"); cb.selectedColor = Color.white; s.colors = cb;
        if (handle) s.targetGraphic = handle.GetComponent<Image>();
    }

    static void ValueLabel(RectTransform card, RectTransform rowLabel, Slider s)
    {
        var v = Child(card, rowLabel.name + "_Valor");
        Place(v, new Vector2(1, 1), new Vector2(-60, rowLabel.anchoredPosition.y), new Vector2(120, 32), new Vector2(1, 1));
        Txt(v, "80%", bodyFont, 24, Bone, TextAlignmentOptions.Right, 2);
        var comp = v.GetComponent<SliderValueLabel>(); if (comp == null) comp = v.gameObject.AddComponent<SliderValueLabel>();
        comp.slider = s; comp.label = v.GetComponent<TextMeshProUGUI>();
    }

    // Lista scrolleable: máscara en el marco, el texto como contenido y una barra fina a la derecha.
    static void SetupScroll(RectTransform frame, RectTransform content)
    {
        if (frame.GetComponent<RectMask2D>() == null) frame.gameObject.AddComponent<RectMask2D>();
        var sr = frame.GetComponent<ScrollRect>(); if (sr == null) sr = frame.gameObject.AddComponent<ScrollRect>();
        sr.content = content; sr.viewport = frame;
        sr.horizontal = false; sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 40; sr.inertia = true; sr.decelerationRate = 0.12f;
        content.offsetMax = new Vector2(-28, -12);

        var bar = Child(frame, "Scrollbar");
        bar.anchorMin = new Vector2(1, 0); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(1, 0.5f);
        bar.sizeDelta = new Vector2(8, -24); bar.anchoredPosition = new Vector2(-8, 0);
        Img(bar, "pill", A(Bone, 0.08f), true);
        var area = Child(bar, "Sliding Area"); Stretch(area);
        var h = Child(area, "Handle"); Stretch(h);
        Img(h, "pill", A(Amber, 0.85f), true);
        var sb = bar.GetComponent<Scrollbar>(); if (sb == null) sb = bar.gameObject.AddComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop; sb.handleRect = h; sb.targetGraphic = h.GetComponent<Image>();
        sr.verticalScrollbar = sb;
        sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    static void SetBackground(RectTransform panel, Sprite bg)
    {
        var img = panel.GetComponent<Image>(); if (img == null || bg == null) return;
        img.sprite = bg; img.type = Image.Type.Simple; img.preserveAspect = false; img.color = Color.white;
        // la foto es 16:9; se recorta lo mínimo en otras proporciones
        var fitter = panel.GetComponent<AspectRatioFitter>();
        if (fitter != null) UnityEngine.Object.DestroyImmediate(fitter);
    }
    static void StyleDropdown(TMP_Dropdown d)
    {
        var rt = RT(d);
        Img(rt, "panel_fill", A(Color.black, 0.45f), true);
        var b = Child(rt, "Border"); Stretch(b); Img(b, "panel_border", A(Bone, 0.3f)); b.SetAsFirstSibling();
        if (d.captionText) { Txt(RT(d.captionText), null, bodyFont, 28, Bone, TextAlignmentOptions.Left, 2); var c = RT(d.captionText); c.offsetMin = new Vector2(20, c.offsetMin.y); }
        var arrow = rt.Find("Arrow") as RectTransform;
        if (arrow) { var ai = arrow.GetComponent<Image>(); ai.color = Amber; arrow.sizeDelta = new Vector2(24, 24); arrow.anchoredPosition = new Vector2(-24, 0); }
        if (d.template)
        {
            Img(d.template, "panel_fill", A(Hex("202427"), 0.98f), true);
            var item = d.template.Find("Viewport/Content/Item");
            if (item)
            {
                var irt = (RectTransform)item; irt.sizeDelta = new Vector2(irt.sizeDelta.x, 52);
                var content = (RectTransform)d.template.Find("Viewport/Content"); content.sizeDelta = new Vector2(content.sizeDelta.x, 56);
                d.template.sizeDelta = new Vector2(d.template.sizeDelta.x, 260);
                var ibg = item.Find("Item Background"); if (ibg) ibg.GetComponent<Image>().color = A(Amber, 0.0f);
                var tg = item.GetComponent<Toggle>();
                if (tg) { var cb = tg.colors; cb.normalColor = A(Color.white, 0); cb.highlightedColor = A(Amber, 0.35f); cb.pressedColor = A(Amber, 0.5f); cb.selectedColor = A(Amber, 0.25f); tg.colors = cb; tg.targetGraphic = ibg ? ibg.GetComponent<Image>() : tg.targetGraphic; if (ibg) ibg.GetComponent<Image>().color = Color.white; }
                var chk = item.Find("Item Checkmark"); if (chk) chk.GetComponent<Image>().color = Amber;
                var il = item.Find("Item Label"); if (il) Txt((RectTransform)il, null, bodyFont, 26, Bone, TextAlignmentOptions.Left, 2);
            }
            var sb = d.template.Find("Scrollbar"); if (sb) { sb.GetComponent<Image>().color = A(Bone, 0.08f); var h = sb.Find("Sliding Area/Handle"); if (h) h.GetComponent<Image>().color = A(Amber, 0.8f); }
        }
        var cbd = d.colors; cbd.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1); d.colors = cbd;
    }
}
