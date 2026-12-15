using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Clima de la partida: al empezar cada run se sortea si llueve. Si toca lluvia (3D, en el mundo):
// gotas y salpicaduras con Particle System que sigue a la camara, luz y cielo mas apagados, niebla mas cerrada, color mas frio,
// sonido de lluvia (grabacion CC0) y algun relampago con trueno sintetizado.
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
    [Range(0f, 1f)] public float volumenLluvia = 0.5f;
    [Tooltip("Loop de lluvia. Vacio = Resources/Clima/Lluvia_Loop.ogg (CC0, Ylmir en OpenGameArt).")]
    public AudioClip sonidoLluvia;
    public Vector2 cadaRelampago = new Vector2(10f, 25f); // segundos entre relampagos

    [Header("Lluvia 3D")]
    public Material materialGota;          // Tools/Remaster/Clima/Materiales de lluvia los crea y asigna
    public Material materialSalpicadura;
    public int gotasPorSegundo = 1800;
    public int maxGotas = 2500;
    public int salpicadurasPorSegundo = 260;
    public float alturaSuelo = 0.2f;        // altura de la calle (donde salpica)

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

        ArmarLluvia3D();
        ArmarPantalla();
        ArmarSonido();
        proximoRelampago = Time.time + Random.Range(cadaRelampago.x * 0.5f, cadaRelampago.y);
    }

    // Lluvia en el mundo: un emisor de gotas estiradas arriba y adelante de la camara (simula en espacio de mundo,
    // asi el soldado las atraviesa al correr) y otro de salpicaduras sobre la calle.
    void ArmarLluvia3D()
    {
        var cam = Camera.main;
        if (cam == null || materialGota == null) return;
        var seguidor = new GameObject("Clima_Lluvia3D").transform;
        seguidor.SetParent(transform, false);
        this.seguidor = seguidor; camara = cam.transform;
        SeguirCamara();

        // gotas
        var ps = Sistema("Gotas", seguidor, materialGota, maxGotas);
        var main = ps.main;
        main.startLifetime = 1.1f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.03f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.8f, 0.85f, 0.92f, 0.35f), new Color(0.85f, 0.9f, 1f, 0.6f));
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-1.5f, -0.8f); vel.y = new ParticleSystem.MinMaxCurve(-24f, -19f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var em = ps.emission; em.rateOverTime = gotasPorSegundo;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Box;
        sh.position = new Vector3(0f, 16f, 22f); sh.scale = new Vector3(30f, 2f, 50f);
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.035f; r.lengthScale = 1f;

        // salpicaduras sobre la calle
        var sp = Sistema("Salpicaduras", seguidor, materialSalpicadura, 400);
        var m2 = sp.main;
        m2.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.3f);
        m2.startSpeed = 0f;
        m2.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
        m2.startColor = new Color(0.85f, 0.9f, 1f, 0.45f);
        var em2 = sp.emission; em2.rateOverTime = salpicadurasPorSegundo;
        var sh2 = sp.shape; sh2.enabled = true; sh2.shapeType = ParticleSystemShapeType.Box;
        sh2.position = new Vector3(0f, alturaSuelo + 0.03f, 16f); sh2.scale = new Vector3(14f, 0f, 30f);
        var tam = sp.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1.2f));
        var col = sp.colorOverLifetime; col.enabled = true;
        var gr = new Gradient();
        gr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                   new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = gr;
        var r2 = sp.GetComponent<ParticleSystemRenderer>();
        r2.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
        sp.transform.localPosition = Vector3.zero;
        salpicaduras = sp.transform;
    }

    ParticleSystem Sistema(string nombre, Transform padre, Material mat, int max)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = max; main.playOnAwake = false; main.loop = true;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        ps.Play();
        return ps;
    }

    Transform seguidor, camara, salpicaduras;

    // el emisor va con la camara en X/Z, a la altura del suelo; las salpicaduras se quedan en la calle
    void SeguirCamara()
    {
        if (seguidor == null || camara == null) return;
        var p = camara.position;
        seguidor.position = new Vector3(p.x, 0f, p.z);
        seguidor.rotation = Quaternion.identity;
    }

    void LateUpdate() { SeguirCamara(); }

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

        // solo el destello del relampago va en pantalla; la lluvia es 3D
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
        if (sonidoLluvia == null) sonidoLluvia = Resources.Load<AudioClip>("Clima/Lluvia_Loop");
        fuenteLluvia = Fuente("Clima_SonidoLluvia", sonidoLluvia != null ? sonidoLluvia : SintetizarLluvia(), true, volumenLluvia, grupo);
        fuenteLluvia.Play();
        if (sonidoLluvia != null) fuenteLluvia.time = Random.Range(0f, sonidoLluvia.length * 0.9f); // cada run arranca en otro punto del loop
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
