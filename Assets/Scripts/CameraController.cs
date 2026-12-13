using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform target; // este es el objetivo al que la camara seguira
    private Vector3 offset; // este es el desplazamiento entre la camara y el objetivo
    private Vector3 basePos; // posicion sin la sacudida
    private float sacudida, sacudidaHasta, sacudidaDur;

    // Al arrancar cada partida la camara empieza baja y cerca, de costado atras del soldado, y sube girando
    // hasta quedar en su lugar de siempre. Siempre mira hacia adelante, asi no se ve el fin del mapa atras.
    [Header("Transicion al empezar")]
    public bool transicionInicial = true;
    public float duracionTransicion = 2.2f;
    public float anguloInicial = 55f;    // grados alrededor del soldado desde la posicion final (mas de 90 mira para atras: se ve el fin del mapa)
    public float distanciaInicial = 3.2f; // metros del soldado al empezar
    public float alturaInicial = 0.9f;    // altura sobre los pies al empezar
    public float mirarAltura = 1.1f;      // a que altura del soldado mira durante la transicion
    private float inicioTransicion = -1f;
    private Quaternion rotFinal;

    public bool EnTransicion { get { return transicionInicial && inicioTransicion >= 0f && Time.time - inicioTransicion < duracionTransicion; } }

    void Start()
    {
       // Screen.SetResolution(480, 800, true); // establezer la res
        // calcular el desplazamiento inicial entre la camara y el objetivo
        offset = transform.position - target.position;
        basePos = transform.position;
        rotFinal = transform.rotation;
        if (transicionInicial) { inicioTransicion = Time.time; LateUpdate(); }
    }

    // Sacude la camara un momento (se usa cuando el jugador tropieza).
    public void Sacudir(float fuerza, float duracion)
    {
        sacudida = fuerza; sacudidaDur = Mathf.Max(0.01f, duracion); sacudidaHasta = Time.time + duracion;
    }

    // se llama una vez por frame despues de que todas las funciones de update hayan sido llamadas
    void LateUpdate()
    {
        // calcular la nueva posicion de la camara en el eje z basado en la posicion del objetivo y el desplazamiento
        Vector3 newPosition = new Vector3(basePos.x, basePos.y, offset.z + target.position.z);
        // mover suavemente la camara hacia la nueva posicion
        basePos = Vector3.Lerp(basePos, newPosition, 10 * Time.deltaTime);

        Vector3 shake = Vector3.zero;
        if (Time.time < sacudidaHasta)
        {
            float k = (sacudidaHasta - Time.time) / sacudidaDur; // se apaga de a poco
            shake = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * sacudida * k;
        }

        if (EnTransicion)
        {
            float k = Mathf.Clamp01((Time.time - inicioTransicion) / duracionTransicion);
            float e = k * k * k * (k * (6f * k - 15f) + 10f); // smootherstep: arranca y termina suave
            // posicion final de siempre, vista desde el soldado
            Vector3 fin = basePos - new Vector3(target.position.x, target.position.y, target.position.z);
            float radioFin = new Vector2(fin.x, fin.z).magnitude;
            float angFin = Mathf.Atan2(fin.x, fin.z) * Mathf.Rad2Deg;
            float ang = angFin + anguloInicial * (1f - e);
            float radio = Mathf.Lerp(distanciaInicial, radioFin, e);
            float alto = Mathf.Lerp(alturaInicial, fin.y, e);
            Vector3 pos = new Vector3(target.position.x, target.position.y, target.position.z)
                        + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * radio + Vector3.up * alto;
            // al principio mira al soldado; al final queda con la rotacion de siempre
            Quaternion mirar = Quaternion.LookRotation(target.position + Vector3.up * mirarAltura - pos);
            transform.rotation = Quaternion.Slerp(mirar, rotFinal, e * e);
            transform.position = Vector3.Lerp(pos, basePos, e * e * e) + shake;
            return;
        }
        if (inicioTransicion >= 0f) { transform.rotation = rotFinal; inicioTransicion = -1f; }
        transform.position = basePos + shake;
    }
}
