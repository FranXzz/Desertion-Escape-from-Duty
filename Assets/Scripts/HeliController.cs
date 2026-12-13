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

    private void Start()
    {
        ground = GameObject.Find("Ground"); // antes se buscaba en cada frame
    }

    private void Update()
    {
        if (player != null)
        {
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

            // Mueve suavemente el helicoptero hacia la nueva posicion
            transform.position = Vector3.Lerp(transform.position, targetPosition, (cerca ? followSpeedCerca : followSpeed) * (capturando ? Time.unscaledDeltaTime : Time.deltaTime));
        }
    }
}
