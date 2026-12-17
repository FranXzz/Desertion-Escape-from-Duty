using UnityEngine;
using UnityEngine.SceneManagement; // PARA ABRIR EL MENU

public class MovementControlls : MonoBehaviour
{
    public float laneDistance = 2.5f; // Distancia entre carriles
    public float laneChangeSpeed = 2.0f; // Velocidad de cambio de carril
    public float forwardSpeed = 5.0f; // Velocidad de avance hacia adelante
    public float acceleration = 0.1f; // Aceleracion
    public bool isGameOver = false; // PARA COMPROBAR SI LA PARTIDA TERMINO

    // Topes: aunque se cambien los campos de arriba en memoria, no pueden pasar de esto.
    // Si se ajustan los valores en el inspector, subir tambien estos topes.
    const float VelocidadMaxima = 80f;       // m/s (arrancando en 7 con aceleracion 0.3 se llega en ~4 min, ~11 km)
    const float AceleracionMaxima = 0.3f;    // valor de la escena Game
    const float VelocidadCarrilMaxima = 7f;  // valor de la escena Game


    private int lane = 0; // Carril actual del jugador
    private int laneAnterior = 0; // carril de donde venia (para rebotar si choca de costado)
    private Vector3 targetPosition; // Posicion objetivo para el cambio de carril
    public SpawnManager spawnManager;
    public AudioSource swipeSound; // para el sonido del swipe
    public AudioSource deathSound; // para el sonido del swipe
    public AudioSource jumpSound;  // whoosh al saltar
    public AudioClip[] jumpClips;  // variantes; se elige una al azar en cada salto
    public AudioSource slideSound; // roce al deslizarse
    [Tooltip("Variantes del roce; se elige una al azar sin repetir la anterior. Vacio = usa el clip del slideSound")]
    public AudioClip[] slideClips;
    [Tooltip("Spameando, no se vuelve a disparar el roce antes de este tiempo (s)")]
    public float slideSoundCooldown = 0.12f;
    [Tooltip("Fundido del roce anterior al encadenar o al saltar (s), en vez de cortarlo en seco")]
    public float slideFade = 0.08f;
    AudioSource[] vocesSlide;  // dos voces: la nueva arranca mientras la vieja se funde
    float[] fundeVoz = new float[2]; // velocidad de fundido de cada voz (0 = sin fundir)
    int vozSlide = 0;
    int ultimoClipSlide = -1;
    float ultimoSonidoSlide = -10f;
    public GameManager gameManager;

    private AudioSource[] allAudioSources;  // Array para almacenar todos los AudioSources

    [Header("Salto")]
    public float jumpHeight = 1.8f;    // altura del salto: pasa por encima de lo bajo y suelto (barriles, cajas, jerseys, pallets, vallas de checkpoint)
    public float jumpDuration = 0.85f; // tiempo en el aire (no depende de la velocidad, como en los runners)
    public float bufferSalto = 0.15f;  // segundos antes de aterrizar en que un toque de salto queda guardado
    float ultimoToqueSalto = -10f;
    public float tuckAmount = 0.3f;    // en el aire el personaje encoge las piernas: el collider sube este tanto desde abajo
    private bool isJumping = false;
    private float jumpTime = 0f;
    private float groundY;
    private CapsuleCollider capsule;
    private Vector3 capsuleCenter;
    private float capsuleHeight;
    private Animator animator;
    private bool hasJumpParam;

    [Header("Deslizarse")]
    public float slideDuration = 0.7f;  // tiempo agachado (la animacion dura 0.8 y se levanta al final)
    public float slideHeight = 0.9f;    // altura del collider mientras se desliza (parado mide 1.8)
    public float fastFallSpeed = 14f;   // si apretas abajo en el aire, baja asi de rapido y se desliza al tocar el piso
    public float reDeslizarDesde = 0.2f; // ya deslizandote, a partir de aca podes volver a apretar y se reinicia
    [Tooltip("Al re-deslizarse, la animacion vuelve a este punto (0-1), ya agachado, sin pasar por levantarse")]
    [Range(0f, 0.8f)] public float reentradaDeslizar = 0.4f; // la cadera queda mas baja entre 0.4 y 0.6 de la animacion
    const string EstadoDeslizar = "Running Slide";
    private bool isSliding = false;
    private float slideTime = 0f;
    private bool fastFall = false;
    private bool hasSlideParam;

    void Start()
    {
        targetPosition = transform.position;
        groundY = transform.position.y;
        capsule = GetComponent<CapsuleCollider>();
        if (capsule != null) { capsuleCenter = capsule.center; capsuleHeight = capsule.height; }
        animator = GetComponent<Animator>();
        if (animator != null)
            foreach (var p in animator.parameters)
            {
                if (p.name == "Jump" && p.type == AnimatorControllerParameterType.Trigger) hasJumpParam = true;
                if (p.name == "Slide" && p.type == AnimatorControllerParameterType.Trigger) hasSlideParam = true;
            }
        // Ojo: el Rigidbody tiene que seguir siendo dinamico. El Animator usa root motion y, con un Rigidbody
        // dinamico, la animacion de correr le suma unos 4.4 m/s a forwardSpeed. Si se lo hace kinematico,
        // el personaje arranca a casi la mitad de velocidad. Los obstaculos ya no tienen colliders solidos.
    }
    void Update()
    {
        if (capturado) return; // atrapado en la red: no avanza ni responde
        // Mover hacia adelante constantemente
        acceleration = Mathf.Clamp(acceleration, 0f, AceleracionMaxima);
        laneChangeSpeed = Mathf.Clamp(laneChangeSpeed, 0f, VelocidadCarrilMaxima);
        forwardSpeed = Mathf.Clamp(forwardSpeed + acceleration * Time.deltaTime, 0f, VelocidadMaxima);
        transform.position += Vector3.forward * forwardSpeed * Time.deltaTime;

        // Vehiculos altos y pilas altas tienen un "MuroAlto" invisible (en el prefab): no se saltan nunca.
        // Los autos bajos (sedanes, tapados, UAZ) tienen un "HitboxAuto" un poco mas chico que el auto: se saltan.
        // Buffer de salto: un toque hecho hasta bufferSalto segundos antes de aterrizar se guarda y salta apenas
        // toca el piso (el aterrizaje se detecta en UpdateJump, mas abajo, asi que sin esto se perdia un frame o mas).
        if (Keybinds.Down(AccionJuego.Jump)) ultimoToqueSalto = Time.time;
        if (!isGameOver && !isJumping && Time.time - ultimoToqueSalto <= bufferSalto)
        {
            if (isSliding) EndSlide(); // saltar corta el deslizamiento
            StartJump();
        }
        // Las barreras altas (vigas, carteles, cintas) solo se pasan deslizandose.
        if (!isGameOver && (!isSliding || slideTime >= reDeslizarDesde) && Keybinds.Down(AccionJuego.Slide))
        {
            if (isJumping) fastFall = true; // baja de golpe y se desliza al aterrizar
            else StartSlide();
        }

        if (!isGameOver) // COMPRUEBA SI TERMINO LA PARTIDA PARA NO REPRODUCIR EL SONIDO
        {
            if (Keybinds.Down(AccionJuego.Right) && lane < 1)
            {
                laneAnterior = lane; lane++;
                swipeSound.Play();
            }
            else if (Keybinds.Down(AccionJuego.Left) && lane > -1)
            {
                laneAnterior = lane; lane--;
                swipeSound.Play();
            }
        }

        // Actualizar la posicion objetivo
        targetPosition = new Vector3(lane * laneDistance, transform.position.y, transform.position.z + forwardSpeed * Time.deltaTime);

        // Interpola solo en X: antes el Lerp tambien empujaba hacia adelante y con laneChangeSpeed alto
        // el personaje corria al doble. El avance lo pone solo la linea de forwardSpeed de arriba.
        Vector3 pos = transform.position;
        pos.x = Mathf.Lerp(pos.x, targetPosition.x, Mathf.Clamp01(laneChangeSpeed * Time.deltaTime));
        transform.position = pos;

        UpdateJump();
        UpdateSlide();
    }

    void StartJump()
    {
        ultimoToqueSalto = -10f; // el toque guardado se usa una sola vez
        isJumping = true;
        jumpTime = 0f;
        if (hasJumpParam) animator.SetTrigger("Jump");
        if (jumpSound != null) { FundirSonidoSlide(); if (jumpClips != null && jumpClips.Length > 0) { AudioClip c = jumpClips[Random.Range(0, jumpClips.Length)]; if (c != null) jumpSound.clip = c; } jumpSound.pitch = Random.Range(0.95f, 1.05f); jumpSound.Play(); }
        if (capsule != null) // piernas encogidas: el collider pierde altura por abajo
        {
            capsule.height = capsuleHeight - tuckAmount;
            capsule.center = capsuleCenter + Vector3.up * (tuckAmount * 0.5f);
        }
    }

    // Parabola: sube y baja en jumpDuration segundos, siempre volviendo exacto al piso
    void UpdateJump()
    {
        if (!isJumping) return;
        jumpTime += Time.deltaTime;
        float t = Mathf.Clamp01(jumpTime / jumpDuration);
        Vector3 pos = transform.position;
        if (fastFall)
        {
            pos.y = Mathf.Max(groundY, pos.y - fastFallSpeed * Time.deltaTime);
            transform.position = pos;
            if (pos.y <= groundY) { isJumping = false; fastFall = false; StartSlide(); }
            return;
        }
        // subida seca (llega arriba en el primer 35%) y bajada mas larga
        float a = 0.35f;
        float k = t < a ? 1f - (1f - t / a) * (1f - t / a) : 1f - ((t - a) / (1f - a)) * ((t - a) / (1f - a));
        pos.y = groundY + jumpHeight * k;
        // el avance lo pone la animacion de salto (root motion, ~5 m/s, como la de correr)
        transform.position = pos;
        if (t >= 1f)
        {
            isJumping = false;
            if (capsule != null) { capsule.height = capsuleHeight; capsule.center = capsuleCenter; }
        }
    }

    void StartSlide()
    {
        bool yaDeslizando = isSliding; // re-deslizar: sigue el sonido que ya estaba, no lo vuelve a disparar
        isSliding = true;
        slideTime = 0f;
        if (hasSlideParam)
        {
            // Encadenando deslizamientos: "Running Slide" no tiene transicion a si mismo, asi que el trigger
            // esperaba a que terminara la animacion (que se levanta) y recien ahi volvia a agacharse: asomaba la
            // cabeza aunque la hitbox siguiera baja. Ahora se vuelve al tramo agachado de la misma animacion.
            if (yaDeslizando || animator.GetCurrentAnimatorStateInfo(0).IsName(EstadoDeslizar))
            {
                animator.ResetTrigger("Slide");
                animator.CrossFade(EstadoDeslizar, 0.1f, 0, reentradaDeslizar);
            }
            else animator.SetTrigger("Slide");
        }
        SonidoSlide();
        if (capsule != null) // collider bajo, apoyado en el piso
        {
            capsule.height = slideHeight;
            capsule.center = new Vector3(capsuleCenter.x, capsuleCenter.y - (capsuleHeight - slideHeight) * 0.5f, capsuleCenter.z);
        }
    }

    // Spameando el slide antes se reiniciaba el mismo clip con Play() (corte seco, siempre igual) o se quedaba
    // callado. Ahora: clip al azar sin repetir, la voz vieja se funde mientras arranca la nueva, y un cooldown
    // corto evita la metralleta. Si ya estaba sonando, el re-desliz entra un poco mas bajo.
    void SonidoSlide()
    {
        if (slideSound == null || Time.time - ultimoSonidoSlide < slideSoundCooldown) return;
        if (vocesSlide == null)
        {
            // El slideSound queda de referencia (su volumen lo maneja AudioCategory con el slider de efectos);
            // suenan dos voces copiadas de el, asi el fundido no le pisa el volumen.
            vocesSlide = new AudioSource[2];
            for (int k = 0; k < 2; k++)
            {
                var b = slideSound.gameObject.AddComponent<AudioSource>();
                b.playOnAwake = false; b.loop = false;
                b.outputAudioMixerGroup = slideSound.outputAudioMixerGroup;
                b.spatialBlend = slideSound.spatialBlend; b.priority = slideSound.priority;
                b.minDistance = slideSound.minDistance; b.maxDistance = slideSound.maxDistance; b.rolloffMode = slideSound.rolloffMode;
                vocesSlide[k] = b;
            }
        }
        AudioClip clip = slideSound.clip;
        if (slideClips != null && slideClips.Length > 0)
        {
            int i = Random.Range(0, slideClips.Length);
            if (slideClips.Length > 1 && i == ultimoClipSlide) i = (i + 1 + Random.Range(0, slideClips.Length - 1)) % slideClips.Length;
            ultimoClipSlide = i;
            if (slideClips[i] != null) clip = slideClips[i];
        }
        if (clip == null) return;
        bool encadenado = vocesSlide[vozSlide].isPlaying;
        FundirSonidoSlide();
        vozSlide = 1 - vozSlide;
        AudioSource v = vocesSlide[vozSlide];
        fundeVoz[vozSlide] = 0f;
        v.Stop();
        v.clip = clip;
        v.volume = slideSound.volume * (encadenado ? 0.8f : 1f);
        v.pitch = Random.Range(0.93f, 1.07f);
        v.Play();
        ultimoSonidoSlide = Time.time;
    }

    // Funde (no corta) la voz que esta sonando
    void FundirSonidoSlide()
    {
        if (vocesSlide == null) { if (slideSound != null && slideSound.isPlaying) slideSound.Stop(); return; }
        AudioSource v = vocesSlide[vozSlide];
        if (v.isPlaying) fundeVoz[vozSlide] = v.volume / Mathf.Max(0.01f, slideFade);
    }

    void UpdateSlide()
    {
        if (vocesSlide != null)
            for (int k = 0; k < 2; k++)
                if (fundeVoz[k] > 0f)
                {
                    AudioSource v = vocesSlide[k];
                    v.volume = Mathf.Max(0f, v.volume - fundeVoz[k] * Time.deltaTime);
                    if (v.volume <= 0f) { v.Stop(); fundeVoz[k] = 0f; }
                }
        if (!isSliding) return;
        slideTime += Time.deltaTime;
        if (slideTime >= slideDuration) EndSlide();
    }

    void EndSlide()
    {
        isSliding = false;
        if (capsule != null) { capsule.height = capsuleHeight; capsule.center = capsuleCenter; }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isGameOver) return; // un obstaculo puede tener varios colliders: sin esto se perdia (y se mandaba el puntaje) dos veces

        if (other.gameObject.CompareTag("Obstacle")) // los prefabs tienen que tener este Tag
        {
            if (ignorados.Contains(RaizObstaculo(other.transform))) return; // ya tropezo con este obstaculo
            if (Time.time < ghostHasta) return; // ghosting despues de un choque de costado: atraviesa todo
            Vector3 dirChoque;
            if (!ChoqueDeVerdad(other, out dirChoque)) return; // si solo lo rozas, se perdona (OnTriggerStay vuelve a mirar)
            bool lateral = Mathf.Abs(dirChoque.x) > 0.7f;
            if (lateral && PowerUps.I != null && PowerUps.I.EMPActivo) // con el EMP el helicoptero no ve: el choque de costado no cuenta
            {
                Tropezar(other, false);
                return;
            }
            if (PowerUps.I != null && PowerUps.I.AguantarChoque(RaizObstaculo(other.transform))) // el kevlar aguanta el choque
            {
                ignorados.Add(RaizObstaculo(other.transform));
                return;
            }
            if (lateral && Time.time - ultimoTropiezo > ventanaTropiezo)
            {
                Tropezar(other, true); // choque de costado: no muere, pero queda en la mira
                return;
            }
            isGameOver = true; // para q no funcione el swipe
            StopAllSounds(); // Detiene todos los sonidos
            deathSound.PlayOneShot(deathSound.clip, 1.6f); // volumen >1 para que se escuche más fuerte
            StartCoroutine(Captura()); // la red del helicoptero y despues el Game Over
        }
        else if (other.gameObject.CompareTag("SpawnTrigger")) // solo los triggers de las calles generan el tramo siguiente
        {
            spawnManager.SpawnTriggerEntered();
        }
    }

    // Margen de perdon: rozar el borde de un obstaculo no mata, hay que meterse mas de esto.
    // Constante (antes era un campo del componente y se podia agrandar en memoria para atravesar todo).
    const float MargenRoce = 0.05f; // valor que tenia en la escena Game

    private void OnTriggerStay(Collider other)
    {
        if (isGameOver || !other.CompareTag("Obstacle")) return;
        OnTriggerEnter(other);
    }

    bool ChoqueDeVerdad(Collider other, out Vector3 dir)
    {
        dir = Vector3.forward;
        if (capsule == null) return true;
        float dist;
        if (!Physics.ComputePenetration(capsule, capsule.transform.position, capsule.transform.rotation,
                other, other.transform.position, other.transform.rotation, out dir, out dist))
            return false;
        return dist > MargenRoce;
    }

    // Choque de costado (al cambiar de carril contra el lateral de algo): termina de entrar al carril al que
    // iba, con unos instantes de ghosting para atravesar lo que choco, y el helicoptero se le viene encima. Si vuelve a chocar de costado mientras dura la
    // ventana, pierde. Los choques de frente siguen matando directo.
    [Header("Choque de costado")]
    public float ventanaTropiezo = 6f;      // segundos en los que un segundo choque de costado te hace perder
    public float sacudidaCamara = 0.25f;    // fuerza de la sacudida al tropezar
    public float duracionSacudida = 0.35f;
    public AudioSource tropiezoSound;       // golpe al tropezar
    [Tooltip("Segundos de ghosting (atraviesa obstaculos y parpadea) despues de un choque de costado")]
    public float duracionGhost = 0.3f;
    public float parpadeoGhost = 0.06f;     // cada cuanto se prende y apaga el personaje mientras dura
    private float ghostHasta = -1f;
    public HeliController heli;             // se acerca mientras dura la ventana
    public CameraController camara;
    private float ultimoTropiezo = -999f;
    private readonly System.Collections.Generic.HashSet<Transform> ignorados = new System.Collections.Generic.HashSet<Transform>();

    public bool EnPeligro { get { return Time.time - ultimoTropiezo < ventanaTropiezo; } }

    // El EMP borra la ventana de tropiezo que hubiera.
    public void PerdonarTropiezo() { ultimoTropiezo = -999f; }

    void Tropezar(Collider other, bool cuenta)
    {
        if (cuenta) ultimoTropiezo = Time.time;
        ignorados.Clear();
        ignorados.Add(RaizObstaculo(other.transform));
        // se queda en el carril al que doblo (antes rebotaba al de donde venia) y atraviesa por un momento
        ghostHasta = Time.time + duracionGhost;
        StartCoroutine(Parpadeo());
        if (tropiezoSound != null) { tropiezoSound.pitch = Random.Range(0.95f, 1.05f); tropiezoSound.Play(); }
        if (camara != null) camara.Sacudir(sacudidaCamara, duracionSacudida);
        if (cuenta && heli != null) heli.Acercar(ventanaTropiezo);
    }

    System.Collections.IEnumerator Parpadeo()
    {
        var rs = GetComponentsInChildren<Renderer>();
        bool visible = true;
        while (Time.time < ghostHasta && !isGameOver)
        {
            visible = !visible;
            foreach (var r in rs) if (r != null && !(r is ParticleSystemRenderer)) r.enabled = visible;
            yield return new WaitForSeconds(parpadeoGhost);
        }
        foreach (var r in rs) if (r != null && !(r is ParticleSystemRenderer)) r.enabled = true;
    }

    // Al perder: el soldado queda quieto, desde el helicoptero le tiran una red y recien despues
    // aparece el Game Over (que es el que manda el puntaje, igual que antes).
    [Header("Captura al perder")]
    public Material materialRed;            // si queda vacio se usa un gris oscuro
    public float vueloRed = 0.75f;          // segundos que tarda la red en llegar
    public float esperaGameOver = 0.9f;     // segundos con la red puesta antes del cartel
    public float altoRed = 2.3f;
    public float radioRed = 1.5f;
    private bool capturado = false;

    System.Collections.IEnumerator Captura()
    {
        capturado = true;
        var rb = GetComponent<Rigidbody>();
        if (rb != null) { rb.linearVelocity = Vector3.zero; rb.isKinematic = true; }
        if (animator != null) animator.speed = 0f;
        if (isSliding) EndSlide();
        if (isJumping) { isJumping = false; var pos = transform.position; pos.y = groundY; transform.position = pos; }

        Material mat = materialRed;
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            mat = new Material(sh != null ? sh : Shader.Find("Sprites/Default"));
            mat.color = new Color(0.12f, 0.11f, 0.09f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.12f, 0.11f, 0.09f));
        }
        Vector3 desde = heli != null ? heli.transform.position : transform.position + new Vector3(0, 15, 20);
        if (heli != null) heli.Capturar();
        RedCaptura.Lanzar(desde, heli != null ? heli.transform : null, transform, mat, vueloRed, altoRed, radioRed);

        yield return new WaitForSecondsRealtime(vueloRed);
        if (tropiezoSound != null) { tropiezoSound.pitch = 0.8f; tropiezoSound.Play(); }
        if (camara != null) camara.Sacudir(sacudidaCamara * 0.8f, duracionSacudida);
        yield return new WaitForSecondsRealtime(esperaGameOver);

        gameManager.GameOver();
        Time.timeScale = 0f;
    }

    // El obstaculo entero, para ignorar todos sus colliders. Antes devolvia t.root: si el obstaculo
    // colgaba de una calle, con el kevlar salia volando la calle entera (y sus SpawnTrigger).
    // Ahora sube solo mientras el padre no sea un contenedor de calle.
    private readonly System.Collections.Generic.Dictionary<Transform, Transform> raizCache =
        new System.Collections.Generic.Dictionary<Transform, Transform>();

    public Transform RaizObstaculo(Transform t)
    {
        Transform r;
        if (raizCache.TryGetValue(t, out r) && r != null) return r;
        if (raizCache.Count > 256) raizCache.Clear(); // los obstaculos se destruyen al quedar atras
        r = t;
        while (r.parent != null && !EsContenedorDeCalle(r.parent)) r = r.parent;
        raizCache[t] = r;
        return r;
    }

    public static bool EsContenedorDeCalle(Transform p)
    {
        if (p.GetComponent<StreetPropsSpawner>() != null || p.GetComponent<RoadSpawner>() != null) return true;
        foreach (var c in p.GetComponentsInChildren<Collider>(true))
            if (c.CompareTag("SpawnTrigger")) return true; // tiene la calle adentro
        return false;
    }

    public void RestartGame()
    {
        // Restablecer las variables y configuraciones
        Time.timeScale = 1f;  // Reanuda el tiempo
        RestartAllSounds(); // Reinicia todos los sonidos
        isGameOver = false; // para el swipe funcione
        ultimoTropiezo = -999f; ignorados.Clear(); ghostHasta = -1f;
        if (capturado)
        {
            capturado = false;
            if (animator != null) animator.speed = 1f;
            var rb = GetComponent<Rigidbody>(); if (rb != null) rb.isKinematic = false;
            foreach (var r in FindObjectsByType<RedCaptura>(FindObjectsSortMode.None)) Destroy(r.gameObject);
        }
    }

    void StopAllSounds() //metodo para quitar todos los sonidos
    {
        allAudioSources = FindObjectsOfType(typeof(AudioSource)) as AudioSource[];
        foreach (AudioSource audioS in allAudioSources)
        {
            audioS.Stop();
        }
    }

    void RestartAllSounds() // metodo para que los sonidos vuelvan a funcionar
    {
        foreach (AudioSource audioS in allAudioSources)
        {
            audioS.Play();
        }
    }

}
