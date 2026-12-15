using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Clima de la partida: al empezar cada run se sortea si llueve. Si toca lluvia:
// gotas en pantalla (LluviaUI, un draw call), luz y cielo mas apagados, niebla mas cerrada, color mas frio,
// sonido de lluvia y algun relampago con trueno. Los sonidos se sintetizan al arrancar (0 KB en el build).
// Solo visual: no cambia la jugabilidad. Lo que se toca es estado de la escena, asi que al salir de Play vuelve solo.
public class ClimaRun : MonoBehaviour
{
    [Tooltip("Probabilidad de que una run toque con lluvia (0 = nunca, 1 = siempre).")]
    [Range(0f, 1f)] public float probabilidadLluvia = 0.2f;
    [Tooltip("Para probar: fuerza la lluvia en todas las runs (solo en el editor).")]
    public bool forzarEnEditor = false;

    [Header("Ambiente con lluvia")]
    [Range(0f, 1f)] public float luzSol = 0.5f;         // multiplica la intensidad de la luz direccional
    [Range(0f, 1f)] public float luzAmbiente = 0.6f;    // multiplica el ambiente y la exposicion del cielo
    public float nieblaExtra = 1.8f;                    // multiplica la densidad de la niebla
    public Color colorNiebla = new Color(0.36f, 0.39f, 0.43f);
    [Range(0f, 1f)] public float volumenLluvia = 0.35f;
    public Vector2 cadaRelampago = new Vector2(10f, 25f); // segundos entre relampagos

    public bool Lloviendo { get; private set; }

    Light sol; float intensidadSol;
    Image destello;
    AudioSource fuenteLluvia, fuenteTrueno;
    float proximoRelampago, relampagoDesde = -10f, truenoEn = -1f;

    void Start()
    {
        bool forzar = Application.isEditor && forzarEnEditor;
        Lloviendo = forzar || Random.value < probabilidadLluvia;
        if (Lloviendo) Activar();
        else enabled = false;
    }

    void Activar()
    {
        sol = RenderSettings.sun;
        if (sol == null)
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sol = l; break; }
        if (sol != null) { sol.intensity *= luzSol; intensidadSol = sol.intensity; sol.shadowStrength *= 0.6f; }

        RenderSettings.ambientIntensity *= luzAmbiente;
        RenderSettings.ambientSkyColor *= luzAmbiente;
        RenderSettings.ambientEquatorColor *= luzAmbiente;
        RenderSettings.ambientGroundColor *= luzAmbiente;
        RenderSettings.fogDensity *= nieblaExtra;
        RenderSettings.fogColor = colorNiebla;
        if (RenderSettings.skybox != null)
        {
            var cielo = new Material(RenderSettings.skybox); // copia: el asset no se toca
            if (cielo.HasProperty("_Exposure")) cielo.SetFloat("_Exposure", cielo.GetFloat("_Exposure") * luzAmbiente);
            if (cielo.HasProperty("_Tint")) cielo.SetColor("_Tint", cielo.GetColor("_Tint") * new Color(0.8f, 0.85f, 0.95f));
            RenderSettings.skybox = cielo;
        }

        // color mas frio y apagado (perfil creado en runtime, encima del de la escena)
        var vol = new GameObject("Clima_Volumen").AddComponent<Volume>();
        vol.transform.SetParent(transform, false);
        vol.isGlobal = true; vol.priority = 50;
        var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        var ca = perfil.Add<ColorAdjustments>(true);
        ca.saturation.Override(-22f);
        ca.postExposure.Override(-0.15f);
        ca.colorFilter.Override(new Color(0.9f, 0.95f, 1f));
        vol.sharedProfile = perfil;

        ArmarPantalla();
        ArmarSonido();
        proximoRelampago = Time.time + Random.Range(cadaRelampago.x * 0.5f, cadaRelampago.y);
    }

    void ArmarPantalla()
    {
        var go = new GameObject("Clima_Lluvia", typeof(Canvas), typeof(CanvasScaler));
        go.transform.SetParent(transform, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // debajo del HUD: el canvas de la UI de la escena define el orden y la escala
        var gm = FindFirstObjectByType<GameManager>();
        Canvas hud = gm != null && gm.uiDistance != null ? gm.uiDistance.canvas.rootCanvas : null;
        canvas.sortingOrder = hud != null ? hud.sortingOrder - 1 : -1;
        var scaler = go.GetComponent<CanvasScaler>();
        var scalerHud = hud != null ? hud.GetComponent<CanvasScaler>() : null;
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = scalerHud != null ? scalerHud.referenceResolution : new Vector2(2560, 1440);
        scaler.matchWidthOrHeight = scalerHud != null ? scalerHud.matchWidthOrHeight : 0.5f;

        var g = new GameObject("Gotas", typeof(RectTransform));
        g.transform.SetParent(go.transform, false);
        Estirar((RectTransform)g.transform);
        var lluvia = g.AddComponent<LluviaUI>();
        lluvia.color = new Color(0.85f, 0.9f, 1f, 1f);

        var d = new GameObject("Relampago", typeof(RectTransform), typeof(Image));
        d.transform.SetParent(go.transform, false);
        Estirar((RectTransform)d.transform);
        destello = d.GetComponent<Image>();
        destello.color = new Color(0.85f, 0.9f, 1f, 0f);
        destello.raycastTarget = false;
    }

    static void Estirar(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
    }

    void ArmarSonido()
    {
        // mismo grupo del mixer que los demas efectos de la escena, asi responde al volumen de Opciones
        UnityEngine.Audio.AudioMixerGroup grupo = null;
        foreach (var c in FindObjectsByType<AudioCategory>(FindObjectsSortMode.None))
        {
            var s = c.GetComponent<AudioSource>();
            if (c.category == AudioCategoryType.Effects && s.outputAudioMixerGroup != null) { grupo = s.outputAudioMixerGroup; break; }
        }
        fuenteLluvia = Fuente("Clima_SonidoLluvia", SintetizarLluvia(), true, volumenLluvia, grupo);
        fuenteLluvia.Play();
        fuenteTrueno = Fuente("Clima_SonidoTrueno", SintetizarTrueno(), false, 0.8f, grupo);
    }

    AudioSource Fuente(string nombre, AudioClip clip, bool loop, float volumen, UnityEngine.Audio.AudioMixerGroup grupo)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.clip = clip; s.loop = loop; s.volume = volumen; s.spatialBlend = 0f; s.playOnAwake = false;
        s.outputAudioMixerGroup = grupo;
        go.AddComponent<AudioCategory>(); // Effects por defecto; toma el volumen ya cargado
        return s;
    }

    void Update()
    {
        if (Time.time >= proximoRelampago)
        {
            relampagoDesde = Time.time;
            truenoEn = Time.time + Random.Range(0.4f, 1.8f);
            proximoRelampago = Time.time + Random.Range(cadaRelampago.x, cadaRelampago.y);
        }
        // doble destello corto
        float t = Time.time - relampagoDesde;
        float k = t < 0.08f ? 1f : t < 0.16f ? 0.15f : t < 0.26f ? 0.7f : Mathf.Max(0f, 0.7f - (t - 0.26f) * 3f);
        if (t > 1f) k = 0f;
        if (destello != null) { var c = destello.color; c.a = k * 0.22f; destello.color = c; }
        if (sol != null) sol.intensity = intensidadSol * (1f + k * 2.5f);
        if (truenoEn > 0f && Time.time >= truenoEn)
        {
            truenoEn = -1f;
            fuenteTrueno.pitch = Random.Range(0.8f, 1.1f);
            fuenteTrueno.Play();
        }
    }

    // ---------- sonidos sintetizados ----------

    const int Hz = 22050;

    // Lluvia: ruido filtrado (rumor grave + siseo) con gotitas sueltas; loop de 4 s con cruce en los bordes.
    static AudioClip SintetizarLluvia()
    {
        int n = Hz * 4, cruce = Hz / 2;
        var d = new float[n + cruce];
        var rnd = new System.Random(7);
        float lp = 0f, lp2 = 0f, prev = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float w = (float)rnd.NextDouble() * 2f - 1f;
            lp += (w - lp) * 0.08f;          // grave
            lp2 += (w - lp2) * 0.45f;
            float hp = lp2 - prev; prev = lp2; // siseo
            float s = lp * 0.9f + hp * 0.35f;
            if (rnd.NextDouble() < 0.0025) s += ((float)rnd.NextDouble() - 0.5f) * 0.8f; // gota cerca
            d[i] = s;
        }
        var outp = new float[n];
        for (int i = 0; i < n; i++)
        {
            float v = d[i];
            if (i < cruce) { float a = i / (float)cruce; v = d[i] * a + d[n + i] * (1f - a); }
            outp[i] = v * 0.9f;
        }
        var clip = AudioClip.Create("Lluvia", n, 1, Hz, false);
        clip.SetData(outp, 0);
        return clip;
    }

    // Trueno: ruido muy grave con golpe inicial y cola larga que retumba.
    static AudioClip SintetizarTrueno()
    {
        int n = Hz * 4;
        var d = new float[n];
        var rnd = new System.Random(13);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Hz;
            float w = (float)rnd.NextDouble() * 2f - 1f;
            lp += (w - lp) * 0.02f;
            lp2 += (lp - lp2) * 0.05f;
            float env = Mathf.Min(1f, t / 0.05f) * Mathf.Exp(-t * 1.1f) * (0.75f + 0.25f * Mathf.Sin(t * 7f + Mathf.Sin(t * 2.3f) * 3f));
            d[i] = Mathf.Clamp(lp2 * 9f * env + lp * 2.5f * env * Mathf.Exp(-t * 4f), -1f, 1f);
        }
        var clip = AudioClip.Create("Trueno", n, 1, Hz, false);
        clip.SetData(d, 0);
        return clip;
    }
}
