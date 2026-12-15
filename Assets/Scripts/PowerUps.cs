using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Power-ups que aparecen cada tanto en un carril al azar (en un hueco sin obstaculo) y se recogen al tocarlos.
//  - Bebida energetica x2 (azul) / x4 (violeta, rara): mientras dura, los metros suman el doble / el cuadruple.
//  - Kevlar: aguanta el proximo choque (de frente o de costado) mientras dura.
// Cada uno muestra un indicador con barra de tiempo debajo de la distancia.
public class PowerUps : MonoBehaviour
{
    public enum Tipo { DobleMetros, Kevlar, Botiquin, EMP, Granada, CuadrupleMetros }
    public static PowerUps I;

    public MovementControlls jugador;
    public GameManager gameManager;

    [Header("Aparicion")]
    public GameObject prefabDoble;
    public GameObject prefabKevlar;
    public float distanciaMin = 130f;       // metros entre un power-up y el siguiente
    public float distanciaMax = 230f;
    [Range(0f, 1f)] public float chanceKevlar = 0.5f;
    public float alturaPickup = 1.15f;      // se agarra corriendo, saltando o deslizandote
    public float generarAdelante = 150f;    // se generan esta distancia delante del jugador (dentro de la niebla)
    public float primeraDistancia = 90f;

    [Header("Bebida energetica x2 (azul)")]
    public float duracionDoble = 12f;
    public Color colorDoble = new Color(0.22f, 0.58f, 1f);

    [Header("Bebida energetica x4 (violeta, rara)")]
    public GameObject prefabCuadruple;
    [Range(0f, 0.2f)] public float chanceCuadruple = 0.04f; // en cada power-up que sale: mucho mas dificil que la x2
    public float duracionCuadruple = 10f;
    public Color colorCuadruple = new Color(0.72f, 0.38f, 1f);
    float finCuadruple = -1f;
    RectTransform panelCuadruple;
    Image barraCuadruple;
    public bool CuadrupleActivo { get { return Time.time < finCuadruple; } }

    // Los multiplicadores son fijos (no editables): solo existen x1, x2 y x4. GameManager tambien los acota.
    const float MultDoble = 2f, MultCuadruple = 4f;

    [Header("Kevlar")]
    public float duracionKevlar = 15f;
    public float invulnerableTrasChoque = 0.7f; // despues de aguantar un choque, un ratito sin poder morir
    public Color colorKevlarHud = new Color(0.96f, 0.97f, 1f); // estetica blanca (HUD, cartel y chispas)
    public Material materialContorno;           // borde blanco que titila alrededor del soldado mientras lo tiene
    public float anchoContorno = 0.008f;
    public float pausaTitileo = 1.6f;           // segundos entre un titileo y el siguiente
    public float duracionTitileo = 0.45f;

    [Header("Botiquin")]
    public GameObject prefabBotiquin;
    public float botiquinMinMetros = 3000f;      // sale uno en cada partida, en un punto al azar entre estos metros
    public float botiquinMaxMetros = 8000f;
    float botiquinZ;
    public Color colorBotiquin = new Color(0.95f, 0.25f, 0.22f);
    public float intervaloBotiquin = 10000f;     // despues del primero, sale uno cada esta cantidad de metros
    bool tieneBotiquin = false;
    float botiquinDesde;
    RectTransform iconoBotiquin;
    public bool TieneBotiquin { get { return tieneBotiquin; } }

    [Header("EMP")]
    public GameObject prefabEMP;
    [Range(0f, 1f)] public float chanceEMP = 0.15f;  // en cada power-up que sale
    public float duracionEMP = 8f;                    // segundos que el helicoptero queda sin control
    public Color colorEMP = new Color(0.35f, 0.62f, 1f);
    public AudioSource sonidoEMP;
    public Material materialOnda;                     // anillo de la onda expansiva
    public HeliController heli;
    float finEMP = -1f, proximaChispaHeli;
    RectTransform panelEMP;
    Image barraEMP;
    public bool EMPActivo { get { return Time.time < finEMP; } }
    [Header("Granada")]
    public GameObject prefabGranada;
    [Range(0f, 1f)] public float chanceGranada = 0.12f; // en cada power-up que sale, si no tenes una guardada
    // La tecla de la granada ahora se configura en Settings > KEYBINDS (Keybinds.cs).
    static string TeclaGranada => Keybinds.Nombre(Keybinds.Get(AccionJuego.Grenade, 0) != KeyCode.None ? Keybinds.Get(AccionJuego.Grenade, 0) : Keybinds.Get(AccionJuego.Grenade, 1));
    public float rangoGranada = 32f;                    // metros por delante que limpia (los 3 carriles)
    public AudioClip sonidoGranada;
    [Range(0f, 1f)] public float volumenGranada = 0.9f; // se puede ajustar en Play
    public Color colorGranada = new Color(1f, 0.55f, 0.15f);
    bool tieneGranada = false;
    float granadaDesde;
    RectTransform iconoGranada;
    Vector2 posIconos;
    Vector2 posPila;                                                   // debajo del cuadro de distancia
    readonly List<RectTransform> pila = new List<RectTransform>();     // power-ups con tiempo, en orden de recogida
    AudioSource fuenteGranada;
    public bool TieneGranada { get { return tieneGranada; } }

    readonly List<Renderer> contornos = new List<Renderer>();
    MaterialPropertyBlock mpb;

    [Header("Feedback")]
    public AudioSource sonidoAgarrar;
    public AudioSource sonidoKevlarRoto;
    public AudioSource sonidoFin; // cuando se termina el tiempo de un power-up (tono distinto para cada uno)
    public Material materialChispas;
    public CameraController camara;

    float finDoble = -1f, finKevlar = -1f, invulnerableHasta = -1f;
    float proximoZ;
    readonly List<GameObject> vivos = new List<GameObject>();

    // HUD
    RectTransform panelDoble, panelKevlar;
    Image barraDoble, barraKevlar, flash;
    TextMeshProUGUI cartel;
    float cartelHasta = -1f, cartelDesde;
    Color colorMetros;

    public bool DobleActivo { get { return Time.time < finDoble; } }
    public bool KevlarActivo { get { return Time.time < finKevlar; } }
    public bool Invulnerable { get { return Time.time < invulnerableHasta; } }

    void Awake() { I = this; }

    void Start()
    {
        if (jugador == null) jugador = FindFirstObjectByType<MovementControlls>();
        if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
        proximoZ = jugador.transform.position.z + primeraDistancia;
        botiquinZ = jugador.transform.position.z + Random.Range(botiquinMinMetros, botiquinMaxMetros);
        ArmarContorno();
        ArmarHUD();
        if (sonidoGranada != null)
        {
            var s = new GameObject("SonidoGranada");
            s.transform.SetParent(transform, false);
            fuenteGranada = s.AddComponent<AudioSource>();
            fuenteGranada.playOnAwake = false; fuenteGranada.clip = sonidoGranada; fuenteGranada.spatialBlend = 0f; fuenteGranada.volume = 1f;
            if (sonidoEMP != null) fuenteGranada.outputAudioMixerGroup = sonidoEMP.outputAudioMixerGroup;
            s.AddComponent<AudioCategory>(); // respeta el volumen de efectos de Opciones
        }
    }

    void Update()
    {
        // generar los que tocan
        int guard = 0;
        while (proximoZ < jugador.transform.position.z + generarAdelante && guard++ < 10)
        {
            Generar(proximoZ);
            proximoZ += Random.Range(distanciaMin, distanciaMax);
        }
        // el botiquin: el primero en un punto al azar del rango, despues uno cada intervaloBotiquin metros
        // (si justo hay obstaculos, unos metros mas adelante)
        if (prefabBotiquin != null && botiquinZ < jugador.transform.position.z + generarAdelante)
        {
            if (Generar(botiquinZ, Tipo.Botiquin)) botiquinZ += Mathf.Max(intervaloBotiquin, 1000f);
            else botiquinZ += 11f;
        }
        if (tieneGranada && !jugador.isGameOver && Time.timeScale > 0f && Keybinds.Down(AccionJuego.Grenade)) LanzarGranada();
        // borrar los que quedaron atras
        for (int i = vivos.Count - 1; i >= 0; i--)
            if (vivos[i] == null || vivos[i].transform.position.z < jugador.transform.position.z - 10f)
            {
                if (vivos[i] != null) Destroy(vivos[i]);
                vivos.RemoveAt(i);
            }

        if (gameManager != null) gameManager.multiplicadorMetros = jugador.isGameOver ? 1f : CuadrupleActivo ? MultCuadruple : DobleActivo ? MultDoble : 1f; // tope x4
        ActualizarContorno();
        ActualizarHUD();
    }

    // Copia de las mallas del soldado (mismos huesos) dibujadas con el material de contorno.
    void ArmarContorno()
    {
        if (materialContorno == null) return;
        mpb = new MaterialPropertyBlock();
        foreach (var smr in jugador.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (smr.sharedMesh == null || smr.name.ToLower().Contains("eyelash")) continue;
            var go = new GameObject(smr.name + "_Contorno");
            go.transform.SetParent(smr.transform.parent, false);
            go.transform.localPosition = smr.transform.localPosition;
            go.transform.localRotation = smr.transform.localRotation;
            go.transform.localScale = smr.transform.localScale;
            var c = go.AddComponent<SkinnedMeshRenderer>();
            c.sharedMesh = smr.sharedMesh; c.bones = smr.bones; c.rootBone = smr.rootBone; c.localBounds = smr.localBounds;
            var mats = new Material[smr.sharedMesh.subMeshCount];
            for (int i = 0; i < mats.Length; i++) mats[i] = materialContorno;
            c.sharedMaterials = mats;
            c.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; c.receiveShadows = false;
            c.updateWhenOffscreen = smr.updateWhenOffscreen;
            c.enabled = false;
            contornos.Add(c);
        }
    }

    void ActualizarContorno()
    {
        bool on = KevlarActivo && !jugador.isGameOver;
        float a = 0f;
        if (on)
        {
            float resto = finKevlar - Time.time;
            // un titileo suave cada tanto, con pausa entre uno y otro
            float fase = Mathf.Repeat(Time.time, duracionTitileo + pausaTitileo);
            a = 0.15f + (fase < duracionTitileo ? 0.7f * Mathf.Sin(Mathf.PI * fase / duracionTitileo) : 0f);
            if (resto < 3f) a = Mathf.Repeat(Time.time * 3f, 1f) < 0.5f ? 0.75f : 0f; // y parpadea al final
        }
        foreach (var r in contornos)
        {
            if (r == null) continue;
            if (r.enabled != on) r.enabled = on;
            if (!on) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", new Color(1f, 1f, 1f, a));
            mpb.SetFloat("_Ancho", anchoContorno);
            r.SetPropertyBlock(mpb);
        }
    }

    // EMP: onda expansiva electrica, destello, zumbido, y el helicoptero queda sin control.
    void ExplotarEMP(PowerUpPickup p)
    {
        finEMP = Time.time + duracionEMP;
        jugador.PerdonarTropiezo();
        if (heli == null) heli = FindFirstObjectByType<HeliController>();
        if (heli != null) heli.Apagar(duracionEMP);
        if (sonidoEMP != null) sonidoEMP.Play();
        if (camara != null) camara.Sacudir(0.45f, 0.5f);
        Vector3 centro = jugador.transform.position + Vector3.up * 1.1f;
        Chispas(centro, colorEMP, 45, 9f);
        if (heli != null) Chispas(heli.transform.position, colorEMP, 40, 7f);
        if (flash != null) StartCoroutine(Destello(colorEMP));
        if (materialOnda != null)
        {
            StartCoroutine(Onda(centro, false, 14f, colorEMP));                                  // anillo de frente a la camara
            StartCoroutine(Onda(jugador.transform.position + Vector3.up * 0.5f, true, 24f, colorEMP)); // anillo por el piso
        }
        Cartel("EMP", colorEMP);
        vivos.Remove(p.gameObject);
        Destroy(p.gameObject);
    }

    // Granada: explota adelante y saca volando los obstaculos que haya en el rango, en los 3 carriles.
    // Usa RaizObstaculo como el kevlar, asi nunca vuela la calle ni sus SpawnTrigger.
    void LanzarGranada()
    {
        tieneGranada = false;
        Vector3 pj = jugador.transform.position;
        Vector3 zona = new Vector3(0f, 1.5f, pj.z + 1.5f + rangoGranada * 0.5f);
        var cols = Physics.OverlapBox(zona, new Vector3(jugador.laneDistance * 1.5f + 0.6f, 3f, rangoGranada * 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        var raices = new HashSet<Transform>();
        foreach (var c in cols)
        {
            if (!c.enabled || !c.CompareTag("Obstacle")) continue;
            var r = jugador.RaizObstaculo(c.transform);
            if (r == null || r == jugador.transform || MovementControlls.EsContenedorDeCalle(r)) continue;
            raices.Add(r);
        }
        foreach (var r in raices)
        {
            Chispas(r.position + Vector3.up, colorGranada, 18, 7f);
            Apartar(r);
        }
        Vector3 centro = new Vector3(pj.x, 1f, pj.z + 12f);
        if (fuenteGranada != null) { fuenteGranada.pitch = Random.Range(0.93f, 1.05f); fuenteGranada.PlayOneShot(sonidoGranada, volumenGranada); }
        if (camara != null) camara.Sacudir(0.6f, 0.55f);
        Chispas(centro, colorGranada, 50, 11f);
        if (flash != null) StartCoroutine(Destello(colorGranada));
        if (materialOnda != null)
        {
            StartCoroutine(Onda(centro, true, 20f, colorGranada));
            StartCoroutine(Onda(centro + Vector3.up * 0.5f, false, 9f, colorGranada));
        }
        Cartel("BOOM!", colorGranada);
    }

    IEnumerator Onda(Vector3 pos, bool acostada, float tamFinal, Color colOnda)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.name = "OndaEMP";
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = materialOnda;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var mpbO = new MaterialPropertyBlock();
        q.transform.rotation = acostada ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
        float t = 0f, dur = 0.55f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = t / dur;
            q.transform.position = pos + (acostada ? Vector3.zero : Vector3.forward * jugador.forwardSpeed * t);
            q.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, tamFinal, 1f - (1f - k) * (1f - k));
            var c = colOnda; c.a = 1f - k;
            mpbO.SetColor("_BaseColor", c);
            r.SetPropertyBlock(mpbO);
            yield return null;
        }
        Destroy(q);
    }

    void Generar(float z)
    {
        Tipo tipo = Random.value < chanceKevlar ? Tipo.Kevlar : Tipo.DobleMetros;
        if (prefabEMP != null && Random.value < chanceEMP) tipo = Tipo.EMP;
        else if (prefabCuadruple != null && Random.value < chanceCuadruple) tipo = Tipo.CuadrupleMetros;
        else if (prefabGranada != null && !tieneGranada && Random.value < chanceGranada) tipo = Tipo.Granada;
        Generar(z, tipo);
    }

    bool Generar(float z, Tipo tipo)
    {
        GameObject prefab = tipo == Tipo.Kevlar ? prefabKevlar : tipo == Tipo.Botiquin ? prefabBotiquin : tipo == Tipo.EMP ? prefabEMP : tipo == Tipo.Granada ? prefabGranada : tipo == Tipo.CuadrupleMetros ? prefabCuadruple : prefabDoble;
        if (prefab == null) return false;
        // buscar un carril y una posicion sin obstaculos cerca (los obstaculos estan cada 11 m)
        int[] carriles = { -1, 0, 1 };
        for (int k = 0; k < 3; k++) { int j = Random.Range(k, 3); int tmp = carriles[k]; carriles[k] = carriles[j]; carriles[j] = tmp; }
        float[] corrimientos = { 0f, 3f, -3f, 5.5f, -5.5f };
        foreach (float dz in corrimientos)
            foreach (int c in carriles)
            {
                Vector3 p = new Vector3(c * jugador.laneDistance, alturaPickup, z + dz);
                if (HayObstaculo(p)) continue;
                var go = Instantiate(prefab, p, Quaternion.identity);
                go.GetComponent<PowerUpPickup>().tipo = tipo;
                vivos.Add(go);
                return true;
            }
        return false;
    }

    bool HayObstaculo(Vector3 p)
    {
        // un tramo de 7 m de largo en el carril: que no haya nada con tag Obstacle, ni encima ni justo antes
        var cols = Physics.OverlapBox(p + new Vector3(0, 1f, -1.5f), new Vector3(1.1f, 2.5f, 3.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
        foreach (var c in cols) if (c.CompareTag("Obstacle")) return true;
        return false;
    }

    public void Recoger(PowerUpPickup p)
    {
        if (p.tipo == Tipo.EMP) { ExplotarEMP(p); return; }
        Color col = p.tipo == Tipo.Kevlar ? colorKevlarHud : p.tipo == Tipo.Botiquin ? colorBotiquin : p.tipo == Tipo.Granada ? colorGranada : p.tipo == Tipo.CuadrupleMetros ? colorCuadruple : colorDoble;
        if (p.tipo == Tipo.DobleMetros)
        {
            finDoble = Time.time + duracionDoble;
            Cartel("x2 METERS", col);
        }
        else if (p.tipo == Tipo.CuadrupleMetros)
        {
            finCuadruple = Time.time + duracionCuadruple;
            Cartel("x4 METERS", col);
        }
        else if (p.tipo == Tipo.Kevlar)
        {
            finKevlar = Time.time + duracionKevlar;
            Cartel("KEVLAR", col);
        }
        else if (p.tipo == Tipo.Granada)
        {
            tieneGranada = true;
            granadaDesde = Time.unscaledTime;
            Cartel("GRENADE [" + TeclaGranada + "]", col);
        }
        else
        {
            tieneBotiquin = true;
            botiquinDesde = Time.unscaledTime;
            Cartel("MEDKIT", col);
        }
        if (sonidoAgarrar != null) { sonidoAgarrar.pitch = p.tipo == Tipo.Kevlar ? 0.85f : p.tipo == Tipo.Botiquin ? 0.75f : p.tipo == Tipo.Granada ? 0.65f : p.tipo == Tipo.CuadrupleMetros ? 1.25f : 1.05f; sonidoAgarrar.Play(); }
        Chispas(p.transform.position, col, 24, 4f);
        vivos.Remove(p.gameObject);
        Destroy(p.gameObject);
    }

    // Lo llama el jugador cuando choca. Devuelve true si el kevlar (o la invulnerabilidad de recien) lo salva.
    // Primero se gasta el kevlar; si no hay, el botiquin.
    public bool AguantarChoque(Transform obstaculo)
    {
        if (Invulnerable) { Apartar(obstaculo); return true; }
        Color col;
        if (KevlarActivo)
        {
            finKevlar = -1f;
            col = colorKevlarHud;
            Cartel("KEVLAR BROKEN", col);
        }
        else if (tieneBotiquin)
        {
            tieneBotiquin = false;
            col = colorBotiquin;
            Cartel("MEDKIT USED", col);
        }
        else return false;
        invulnerableHasta = Time.time + invulnerableTrasChoque;
        if (sonidoKevlarRoto != null) { sonidoKevlarRoto.pitch = Random.Range(0.95f, 1.05f); sonidoKevlarRoto.Play(); }
        if (camara != null) camara.Sacudir(0.35f, 0.35f);
        Chispas(jugador.transform.position + Vector3.up * 1.2f, col, 30, 6f);
        if (flash != null) StartCoroutine(Destello(col));
        Apartar(obstaculo);
        return true;
    }

    // El obstaculo que te llevaste puesto sale volando para un costado y desaparece.
    void Apartar(Transform obstaculo)
    {
        if (obstaculo == null) return;
        foreach (var c in obstaculo.GetComponentsInChildren<Collider>()) c.enabled = false;
        StartCoroutine(Volar(obstaculo));
    }

    IEnumerator Volar(Transform t)
    {
        float lado = t.position.x - jugador.transform.position.x;
        float dir = Mathf.Abs(lado) > 0.5f ? Mathf.Sign(lado) : (Random.value < 0.5f ? -1f : 1f);
        Vector3 v = new Vector3(dir * 9f, 7f, 14f);
        Vector3 giro = new Vector3(Random.Range(-200f, 200f), Random.Range(-200f, 200f), dir * -300f);
        float tt = 0f;
        Vector3 escala = t.localScale;
        while (t != null && tt < 0.8f)
        {
            tt += Time.deltaTime;
            v += Physics.gravity * Time.deltaTime;
            t.position += v * Time.deltaTime;
            t.Rotate(giro * Time.deltaTime, Space.World);
            if (tt > 0.5f) t.localScale = escala * Mathf.Clamp01((0.8f - tt) / 0.3f);
            yield return null;
        }
        if (t != null) t.gameObject.SetActive(false);
    }

    void Chispas(Vector3 pos, Color col, int cantidad, float velocidad)
    {
        var go = new GameObject("Chispas");
        go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f; main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.5f, velocidad);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = col;
        main.gravityModifier = 0.6f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
        var col2 = ps.colorOverLifetime; col2.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col2.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>();
        if (materialChispas != null) r.sharedMaterial = materialChispas;
        ps.Play();
        Destroy(go, 1.5f);
    }

    IEnumerator Destello(Color col)
    {
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            var c = col; c.a = 0.35f * (1f - t / 0.35f);
            flash.color = c;
            yield return null;
        }
        flash.color = Color.clear;
    }

    // ---------- HUD ----------

    void ArmarHUD()
    {
        if (gameManager == null || gameManager.uiDistance == null) return;
        var hud = gameManager.uiDistance.transform.parent as RectTransform; // HUD_Distance
        var canvas = hud.parent;
        colorMetros = gameManager.uiDistance.color;
        var fondo = hud.GetComponent<Image>();
        panelDoble = Indicador(canvas, hud, fondo, "x2", colorDoble, 0, out barraDoble, true);
        panelKevlar = Indicador(canvas, hud, fondo, "KEVLAR", colorKevlarHud, 1, out barraKevlar);
        iconoBotiquin = IconoBotiquin(canvas, hud, fondo);
        iconoGranada = IconoGranada(canvas, hud, fondo);
        panelEMP = Indicador(canvas, hud, fondo, "EMP", colorEMP, 2, out barraEMP);
        panelCuadruple = Indicador(canvas, hud, fondo, "x4", colorCuadruple, 3, out barraCuadruple, true);

        var f = new GameObject("PU_Destello", typeof(RectTransform), typeof(Image));
        f.transform.SetParent(canvas, false);
        var fr = (RectTransform)f.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = fr.offsetMax = Vector2.zero;
        flash = f.GetComponent<Image>(); flash.color = Color.clear; flash.raycastTarget = false;
        f.transform.SetSiblingIndex(hud.GetSiblingIndex());

        var c = new GameObject("PU_Cartel", typeof(RectTransform));
        c.transform.SetParent(canvas, false);
        var cr = (RectTransform)c.transform; cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.72f); cr.sizeDelta = new Vector2(1200, 160);
        cartel = c.AddComponent<TextMeshProUGUI>();
        cartel.font = gameManager.uiDistance.font; cartel.fontSize = 96; cartel.alignment = TextAlignmentOptions.Center;
        cartel.raycastTarget = false; cartel.text = ""; cartel.outlineWidth = 0.2f; cartel.outlineColor = new Color32(20, 20, 20, 200);
    }

    RectTransform Indicador(Transform canvas, RectTransform hud, Image fondo, string texto, Color col, int fila, out Image barra, bool lata = false)
    {
        var go = new GameObject("PU_" + texto, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = hud.anchorMin; r.pivot = new Vector2(0, 1);
        r.sizeDelta = new Vector2(hud.sizeDelta.x, 54);
        posPila = hud.anchoredPosition + new Vector2(0, -hud.sizeDelta.y - 12); // la fila de cada uno la decide el orden de recogida
        r.anchoredPosition = posPila;
        var img = go.GetComponent<Image>();
        if (fondo != null) { img.sprite = fondo.sprite; img.type = fondo.type; img.color = fondo.color; img.pixelsPerUnitMultiplier = fondo.pixelsPerUnitMultiplier; }
        else img.color = new Color(0.1f, 0.11f, 0.12f, 0.78f);
        img.raycastTarget = false;

        // marco redondeado claro, teñido apenas con el color del power-up
        var bordeHud = hud.Find("Border") ? hud.Find("Border").GetComponent<Image>() : null;
        if (bordeHud != null && bordeHud.sprite != null)
        {
            var b = new GameObject("Marco", typeof(RectTransform), typeof(Image));
            b.transform.SetParent(go.transform, false);
            var brt = (RectTransform)b.transform; brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one; brt.offsetMin = brt.offsetMax = Vector2.zero;
            var bi = b.GetComponent<Image>(); bi.sprite = bordeHud.sprite; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = bordeHud.pixelsPerUnitMultiplier;
            var cm = Color.Lerp(Color.white, col, 0.35f); cm.a = 0.7f; bi.color = cm; bi.raycastTarget = false;
        }

        var t = new GameObject("Texto", typeof(RectTransform));
        t.transform.SetParent(go.transform, false);
        var tr = (RectTransform)t.transform; tr.anchorMin = new Vector2(0, 0); tr.anchorMax = new Vector2(0, 1); tr.pivot = new Vector2(0, 0.5f);
        tr.sizeDelta = new Vector2(110, 0); tr.anchoredPosition = new Vector2(lata ? 48 : 18, 0);
        if (lata) Lata(go.transform, col);
        var tm = t.AddComponent<TextMeshProUGUI>();
        tm.font = gameManager.uiDistance.font; tm.fontSize = texto.Length > 3 ? 26 : 38; tm.color = col; tm.text = texto;
        tm.alignment = TextAlignmentOptions.MidlineLeft; tm.raycastTarget = false;

        var bg = new GameObject("Barra", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(go.transform, false);
        var br = (RectTransform)bg.transform; br.anchorMin = new Vector2(0, 0.5f); br.anchorMax = new Vector2(1, 0.5f);
        br.offsetMin = new Vector2(130, -6); br.offsetMax = new Vector2(-22, 6);
        var bgi = bg.GetComponent<Image>(); bgi.color = new Color(1, 1, 1, 0.12f); bgi.raycastTarget = false;
        Pildora(bgi, fondo);

        var fill = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        var fr = (RectTransform)fill.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.pivot = new Vector2(0, 0.5f);
        fr.offsetMin = fr.offsetMax = Vector2.zero;
        barra = fill.GetComponent<Image>(); barra.color = col; barra.raycastTarget = false;
        Pildora(barra, fondo);
        go.SetActive(false);
        return r;
    }

    // Barra con puntas redondas: el mismo panel redondeado del HUD con el borde 9-slice achicado a la mitad del alto.
    static void Pildora(Image img, Image fondo)
    {
        if (fondo == null || fondo.sprite == null) return;
        img.sprite = fondo.sprite; img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = fondo.sprite.border.x / 6f; // radio ~6 (la barra mide 12 de alto)
    }

    // Latita de bebida energetica para el indicador: cuerpo del color del power-up, aros de metal y un rayo.
    void Lata(Transform panel, Color col)
    {
        System.Action<string, Vector2, Vector2, Color, float> Pieza = (n, tam, pos, c, rot) =>
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(Image));
            g.transform.SetParent(panel, false);
            var gr = (RectTransform)g.transform; gr.anchorMin = gr.anchorMax = new Vector2(0, 0.5f);
            gr.sizeDelta = tam; gr.anchoredPosition = pos; gr.localRotation = Quaternion.Euler(0, 0, rot);
            var gi = g.GetComponent<Image>(); gi.color = c; gi.raycastTarget = false;
        };
        var metal = new Color(0.82f, 0.84f, 0.86f);
        Pieza("Lata", new Vector2(20, 32), new Vector2(29, 0), col, 0f);
        Pieza("Brillo", new Vector2(3, 26), new Vector2(23, 0), new Color(1f, 1f, 1f, 0.35f), 0f);
        Pieza("AroArriba", new Vector2(18, 4), new Vector2(29, 17), metal, 0f);
        Pieza("AroAbajo", new Vector2(18, 3), new Vector2(29, -17), metal, 0f);
        Pieza("Rayo1", new Vector2(4, 11), new Vector2(30, 3.5f), Color.white, -25f);
        Pieza("Rayo2", new Vector2(4, 11), new Vector2(28, -3.5f), Color.white, -25f);
    }

    // Icono del botiquin, a la derecha del cuadro de distancia: cuadrado blanco con cruz roja.
    RectTransform IconoBotiquin(Transform canvas, RectTransform hud, Image fondo)
    {
        var go = new GameObject("PU_Botiquin", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = hud.anchorMin; r.pivot = new Vector2(0, 1);
        float lado = hud.sizeDelta.y;
        r.sizeDelta = new Vector2(lado, lado);
        r.anchoredPosition = hud.anchoredPosition + new Vector2(hud.sizeDelta.x + 12, 0);
        var img = go.GetComponent<Image>();
        if (fondo != null) { img.sprite = fondo.sprite; img.type = fondo.type; img.color = fondo.color; img.pixelsPerUnitMultiplier = fondo.pixelsPerUnitMultiplier; }
        else img.color = new Color(0.1f, 0.11f, 0.12f, 0.78f);
        img.raycastTarget = false;
        System.Func<string, Vector2, Color, Image> Cuadro = (n, tam, col) =>
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(Image));
            g.transform.SetParent(go.transform, false);
            var gr = (RectTransform)g.transform; gr.anchorMin = gr.anchorMax = new Vector2(0.5f, 0.5f); gr.sizeDelta = tam;
            var gi = g.GetComponent<Image>(); gi.color = col; gi.raycastTarget = false;
            if (fondo != null) { gi.sprite = fondo.sprite; gi.type = fondo.type; gi.pixelsPerUnitMultiplier = fondo.pixelsPerUnitMultiplier * 3f; }
            return gi;
        };
        Cuadro("Caja", new Vector2(lado * 0.62f, lado * 0.62f), new Color(0.93f, 0.91f, 0.87f));
        Cuadro("CruzH", new Vector2(lado * 0.44f, lado * 0.14f), colorBotiquin).sprite = null;
        Cuadro("CruzV", new Vector2(lado * 0.14f, lado * 0.44f), colorBotiquin).sprite = null;
        go.SetActive(false);
        return r;
    }

    // Icono de la granada: caja oscura del HUD con una granada de mano y la tecla para usarla.
    // Va al lado del botiquin (o en su lugar si no lo tenes).
    RectTransform IconoGranada(Transform canvas, RectTransform hud, Image fondo)
    {
        var go = new GameObject("PU_Granada", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(canvas, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = hud.anchorMin; r.pivot = new Vector2(0, 1);
        float lado = hud.sizeDelta.y;
        r.sizeDelta = new Vector2(lado, lado);
        posIconos = hud.anchoredPosition + new Vector2(hud.sizeDelta.x + 12, 0);
        r.anchoredPosition = posIconos;
        var img = go.GetComponent<Image>();
        if (fondo != null) { img.sprite = fondo.sprite; img.type = fondo.type; img.color = fondo.color; img.pixelsPerUnitMultiplier = fondo.pixelsPerUnitMultiplier; }
        else img.color = new Color(0.1f, 0.11f, 0.12f, 0.78f);
        img.raycastTarget = false;
        Sprite circulo = SpriteCirculo(0f), aro = SpriteCirculo(0.62f);
        System.Func<string, Vector2, Vector2, Color, Sprite, float, Image> Pieza = (n, tam, pos, col, spr, rot) =>
        {
            var g = new GameObject(n, typeof(RectTransform), typeof(Image));
            g.transform.SetParent(go.transform, false);
            var gr = (RectTransform)g.transform; gr.anchorMin = gr.anchorMax = new Vector2(0.5f, 0.5f);
            gr.sizeDelta = tam * lado; gr.anchoredPosition = pos * lado; gr.localRotation = Quaternion.Euler(0, 0, rot);
            var gi = g.GetComponent<Image>(); gi.color = col; gi.sprite = spr; gi.raycastTarget = false;
            return gi;
        };
        var gris = new Color(0.68f, 0.68f, 0.66f);
        Pieza("Aro", new Vector2(0.15f, 0.15f), new Vector2(-0.13f, 0.2f), gris, aro, 0f);
        Pieza("Palanca", new Vector2(0.06f, 0.3f), new Vector2(0.1f, 0.08f), gris, null, -18f);
        Pieza("Tapa", new Vector2(0.17f, 0.09f), new Vector2(0f, 0.19f), gris, null, 0f);
        Pieza("Cuerpo", new Vector2(0.4f, 0.46f), new Vector2(0f, -0.07f), new Color(0.38f, 0.45f, 0.22f), circulo, 0f);
        var raya = new Color(0.2f, 0.25f, 0.11f);
        Pieza("RayaH", new Vector2(0.36f, 0.035f), new Vector2(0f, -0.07f), raya, null, 0f);
        Pieza("RayaV", new Vector2(0.035f, 0.42f), new Vector2(0f, -0.07f), raya, null, 0f);
        Pieza("Brillo", new Vector2(0.09f, 0.11f), new Vector2(-0.09f, 0.03f), new Color(1f, 1f, 1f, 0.35f), circulo, 0f);

        var t = new GameObject("Tecla", typeof(RectTransform));
        t.transform.SetParent(go.transform, false);
        var tr = (RectTransform)t.transform; tr.anchorMin = tr.anchorMax = tr.pivot = new Vector2(1f, 0f);
        tr.sizeDelta = new Vector2(lado * 0.6f, lado * 0.32f); tr.anchoredPosition = new Vector2(-lado * 0.07f, lado * 0.04f);
        var tm = t.AddComponent<TextMeshProUGUI>();
        string tecla = TeclaGranada;
        tm.font = gameManager.uiDistance.font; tm.fontSize = lado * (tecla.Length > 1 ? 0.16f : 0.26f); tm.color = Color.white; tm.text = tecla;
        tm.alignment = TextAlignmentOptions.BottomRight; tm.raycastTarget = false;
        go.SetActive(false);
        return r;
    }

    // Circulo (o aro, si interior > 0) blanco con borde suave, para teñir con el color de la Image.
    static Sprite SpriteCirculo(float interior)
    {
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        var px = new Color32[n * n];
        float rad = n * 0.5f - 1f, rIn = rad * interior;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n * 0.5f, n * 0.5f));
                float a = Mathf.Clamp01(rad - d + 0.5f);
                if (interior > 0f) a *= Mathf.Clamp01(d - rIn + 0.5f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    void SonarFin(float pitch)
    {
        if (sonidoFin == null) return;
        sonidoFin.pitch = pitch;
        sonidoFin.Play();
    }

    void ActualizarHUD()
    {
        bool fin = jugador.isGameOver;
        if (!fin)
        {
            if (finDoble > 0f && Time.time >= finDoble) { finDoble = -1f; SonarFin(1.15f); }
            if (finCuadruple > 0f && Time.time >= finCuadruple) { finCuadruple = -1f; SonarFin(1.3f); }
            if (finKevlar > 0f && Time.time >= finKevlar) { finKevlar = -1f; SonarFin(0.85f); } // si se rompe en un choque ya suena el golpe
            if (finEMP > 0f && Time.time >= finEMP) { finEMP = -1f; SonarFin(0.7f); }
        }
        Barra(panelDoble, barraDoble, DobleActivo && !fin, finDoble - Time.time, duracionDoble);
        Barra(panelCuadruple, barraCuadruple, CuadrupleActivo && !fin, finCuadruple - Time.time, duracionCuadruple);
        Barra(panelKevlar, barraKevlar, KevlarActivo && !fin, finKevlar - Time.time, duracionKevlar);
        Barra(panelEMP, barraEMP, EMPActivo && !fin, finEMP - Time.time, duracionEMP);
        AcomodarPila();
        if (EMPActivo && !fin && heli != null && Time.time > proximaChispaHeli) // el helicoptero chisporrotea mientras esta apagado
        {
            proximaChispaHeli = Time.time + Random.Range(0.25f, 0.6f);
            Chispas(heli.transform.position + Random.insideUnitSphere * 1.5f, colorEMP, 10, 4f);
        }
        if (iconoBotiquin != null)
        {
            bool on = tieneBotiquin && !fin;
            if (iconoBotiquin.gameObject.activeSelf != on) iconoBotiquin.gameObject.SetActive(on);
            if (on) // entra con un rebote
            {
                float k = Mathf.Clamp01((Time.unscaledTime - botiquinDesde) / 0.35f);
                iconoBotiquin.localScale = Vector3.one * (k < 1f ? Mathf.Lerp(0.3f, 1f, k) + Mathf.Sin(k * Mathf.PI) * 0.25f : 1f);
            }
        }
        if (iconoGranada != null)
        {
            bool on = tieneGranada && !fin;
            if (iconoGranada.gameObject.activeSelf != on) iconoGranada.gameObject.SetActive(on);
            if (on)
            {
                bool conBotiquin = iconoBotiquin != null && iconoBotiquin.gameObject.activeSelf;
                iconoGranada.anchoredPosition = posIconos + (conBotiquin ? new Vector2(iconoGranada.sizeDelta.x + 12, 0) : Vector2.zero);
                float k = Mathf.Clamp01((Time.unscaledTime - granadaDesde) / 0.35f);
                iconoGranada.localScale = Vector3.one * (k < 1f ? Mathf.Lerp(0.3f, 1f, k) + Mathf.Sin(k * Mathf.PI) * 0.25f : 1f);
            }
        }
        // mientras esta la x2 o la x4 el numero de metros toma el color de la bebida y late
        if (gameManager != null && gameManager.uiDistance != null)
        {
            var ui = gameManager.uiDistance;
            if ((DobleActivo || CuadrupleActivo) && !fin)
            {
                ui.color = Color.Lerp(colorMetros, CuadrupleActivo ? colorCuadruple : colorDoble, 0.6f + 0.4f * Mathf.Sin(Time.time * 8f));
                ui.transform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.time * 8f));
            }
            else if (ui.transform.localScale != Vector3.one || ui.color != colorMetros)
            {
                ui.color = colorMetros; ui.transform.localScale = Vector3.one;
            }
        }
        if (cartel != null)
        {
            if (Time.unscaledTime < cartelHasta)
            {
                float k = (Time.unscaledTime - cartelDesde) / (cartelHasta - cartelDesde);
                float s = k < 0.15f ? Mathf.Lerp(0.4f, 1.15f, k / 0.15f) : Mathf.Lerp(1.15f, 1f, Mathf.Clamp01((k - 0.15f) / 0.15f));
                cartel.transform.localScale = Vector3.one * s;
                var c = cartel.color; c.a = k > 0.7f ? 1f - (k - 0.7f) / 0.3f : 1f; cartel.color = c;
            }
            else if (cartel.text != "") cartel.text = "";
        }
    }

    Vector2 PosFila(int i) { return posPila + new Vector2(0, -i * 64); }

    // Cada indicador se desliza a la fila que le toca segun el orden en que se agarro.
    void AcomodarPila()
    {
        float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        for (int i = 0; i < pila.Count; i++)
            pila[i].anchoredPosition = Vector2.Lerp(pila[i].anchoredPosition, PosFila(i), k);
    }

    void Barra(RectTransform panel, Image barra, bool activo, float resto, float total)
    {
        if (panel == null) return;
        if (panel.gameObject.activeSelf != activo)
        {
            panel.gameObject.SetActive(activo);
            if (activo)
            { // entra al final de la pila, directo en su lugar
                pila.Remove(panel); pila.Add(panel);
                panel.anchoredPosition = PosFila(pila.Count - 1);
            }
            else pila.Remove(panel); // los de abajo suben (AcomodarPila)
        }
        if (!activo) return;
        // se achica el ancho (no la escala) para que las puntas redondas no se deformen
        barra.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(resto / total), 1f);
        // parpadea los ultimos 3 segundos
        var c = barra.color; c.a = resto > 3f || Mathf.Repeat(Time.time * 6f, 1f) > 0.35f ? 1f : 0.25f; barra.color = c;
    }

    void Cartel(string texto, Color col)
    {
        if (cartel == null) return;
        cartel.text = texto; cartel.color = col;
        cartelDesde = Time.unscaledTime; cartelHasta = cartelDesde + 1.1f;
    }
}
