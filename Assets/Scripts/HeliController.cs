using UnityEngine;

public class HeliController : MonoBehaviour
{
    public Transform player;  // El transform del jugador que el helicoptero seguira
    public float followSpeed = 4f;  // Velocidad de seguimiento del helicoptero
    public float heightAboveGround = 10f;  // Altura del helicoptero sobre el suelo
    public float distanceAheadPlayer = 17f;  // distancia adelante del jugador

    [Header("Cuando el jugador tropieza")]
    public float distanciaCerca = 20f;  // se pone asi de cerca mientras dura la ventana de tropiezo
    public float alturaCerca = 9f;
    public float followSpeedCerca = 2.5f; // baja de a poco, no de golpe
    private float cercaHasta = -1f;

    private GameObject ground;

    // El helicoptero se le viene encima al jugador durante 'segundos'.
    public void Acercar(float segundos) { cercaHasta = Time.time + segundos; }

    // Cuando el jugador pierde: se pone casi encima para tirarle la red.
    public float distanciaCaptura = 7f;
    public float alturaCaptura = 9f;
    private bool capturando = false;
    public void Capturar() { capturando = true; }

    // EMP: el helicoptero queda sin control unos segundos. Deja de seguirte (te lo pasas), cae un poco y se bambolea.
    [Header("EMP")]
    public float caidaEMP = 5f;
    private float apagadoDesde = -1f, apagadoHasta = -1f;
    private Vector3 posApagado;
    private Quaternion rotNormal;
    private AudioSource sonido;
    private float pitchNormal = 1f;
    public bool Apagado { get { return Time.time < apagadoHasta; } }
    public void Apagar(float segundos)
    {
        if (!Apagado) { posApagado = transform.position; rotNormal = transform.rotation; }
        apagadoDesde = Time.time; apagadoHasta = Time.time + segundos;
        cercaHasta = -1f; // si estaba encima por un tropiezo, se olvida
        if (sonido != null) sonido.pitch = pitchNormal * 0.6f;
    }

    private float offZ = float.NaN; // distancia adelante del jugador, suavizada

    private void Start()
    {
        ground = GameObject.Find("Ground"); // antes se buscaba en cada frame
        sonido = GetComponent<AudioSource>();
        if (sonido != null) pitchNormal = sonido.pitch;
        rotNormal = transform.rotation;
    }

    private void Update()
    {
        if (player != null)
        {
            if (!capturando && Apagado)
            {
                float k = Mathf.Clamp01((Time.time - apagadoDesde) / 1.2f);
                float t = Time.time * 7f;
                offZ = float.NaN;
                transform.position = posApagado + Vector3.down * caidaEMP * k * (2f - k) + new Vector3(Mathf.Sin(t * 1.3f), Mathf.Sin(t * 1.7f) * 0.5f, 0f) * 0.35f;
                transform.rotation = rotNormal * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 9f, Mathf.Sin(t * 0.5f) * 14f, Mathf.Sin(t * 1.1f) * 12f);
                return;
            }
            if (apagadoHasta > 0f && !Apagado) // vuelve a andar
            {
                apagadoHasta = -1f;
                if (sonido != null) sonido.pitch = pitchNormal;
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, rotNormal, 3f * Time.deltaTime);
            // Obtener la posicion del suelo
            float groundHeight = 0f;
            if (ground != null)
            {
                groundHeight = ground.transform.position.y;
            }

            // Calcula la nueva posicion del helicoptero adelante y sobre el suelo
            bool cerca = capturando || Time.time < cercaHasta;
            float dist = capturando ? distanciaCaptura : (cerca ? distanciaCerca : distanceAheadPlayer);
            float alt = capturando ? alturaCaptura : (cerca ? alturaCerca : heightAboveGround);
            Vector3 targetPosition = player.position + player.forward * dist + Vector3.up * (groundHeight + alt);

            // Mueve suavemente el helicoptero hacia la nueva posicion. El suavizado en z se hace relativo al
            // jugador: antes, con el Lerp absoluto, el helicoptero se atrasaba (velocidad / followSpeed) metros,
            // y a partir de los ~5000 m quedaba tan cerca y tan alto que se salia de la pantalla por arriba.
            float f = Mathf.Clamp01((cerca ? followSpeedCerca : followSpeed) * (capturando ? Time.unscaledDeltaTime : Time.deltaTime));
            Vector3 pos = transform.position;
            if (float.IsNaN(offZ)) offZ = pos.z - player.position.z;
            offZ = Mathf.Lerp(offZ, targetPosition.z - player.position.z, f); // guardado aparte: no lo achica lo que avanzo el jugador
            float dz = offZ;
            transform.position = new Vector3(Mathf.Lerp(pos.x, targetPosition.x, f), Mathf.Lerp(pos.y, targetPosition.y, f), player.position.z + dz);
        }
    }
}
