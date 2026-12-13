using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform target; // este es el objetivo al que la camara seguira
    private Vector3 offset; // este es el desplazamiento entre la camara y el objetivo
    private Vector3 basePos; // posicion sin la sacudida
    private float sacudida, sacudidaHasta, sacudidaDur;

    void Start()
    {  
       // Screen.SetResolution(480, 800, true); // establezer la res
        // calcular el desplazamiento inicial entre la camara y el objetivo
        offset = transform.position - target.position;
        basePos = transform.position;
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
        transform.position = basePos + shake;
    }
}