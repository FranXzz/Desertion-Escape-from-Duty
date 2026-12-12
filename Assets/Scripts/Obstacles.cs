using System.Collections.Generic;
using UnityEngine;

public class Obstacles : MonoBehaviour
{
    public Transform player; // referencia al jugador

    private int spawnInterval = 11; // intervalo de aparicion de obstaculos
    private int lastSpawnZ = 30; // posicion z del ultimo obstaculo generado
    private int SpawnAmount = 4; // cantidad de obstaculos a generar
    private float keepBehind = 8f; // se borran apenas quedan esta distancia detras de la camara
    private bool lastWasEmpty = false;
    private int lastIndex = -1;
    private float spawnAhead = 340f; // generar hasta esta distancia delante del jugador (dentro de la niebla, asi no se ven aparecer)

    public List<GameObject> obstacles; // lista de prefabs de obstaculos
    private List<GameObject> spawnedObstacles = new List<GameObject>(); // lista para mantener un registro de los obstaculos instanciados

    void Start()
    {
        SpawnObstacles(); // generar obstaculos al inicio
    }

    void Update()
    {
        // borrar los obstaculos que ya pasaron y quedaron detras de la camara
        Camera cam = Camera.main;
        float limit = (cam != null ? cam.transform.position.z : player.position.z) - keepBehind;
        while (spawnedObstacles.Count > 0 && (spawnedObstacles[0] == null || spawnedObstacles[0].transform.position.z < limit))
        {
            if (spawnedObstacles[0] != null) Destroy(spawnedObstacles[0]);
            spawnedObstacles.RemoveAt(0);
        }
    }

    public void SpawnObstacles()
    {
        // Antes se generaban 4 lugares por tramo y al principio aparecian a pocos metros.
        // Ahora se completa siempre hasta spawnAhead, con la misma densidad (mitad de chances cada 11 m).
        int guard = 0;
        while (lastSpawnZ < player.position.z + spawnAhead && guard < 200)
        {
            guard++;
            lastSpawnZ += spawnInterval;
            // Mitad de chances de dejar el lugar vacio, pero nunca dos seguidos: antes, por azar, salian
            // tramos de 40-60 m sin nada. Ahora el hueco maximo es de 22 m.
            bool spawn = lastWasEmpty || Random.Range(0, 2) == 0;
            lastWasEmpty = !spawn;
            if (spawn)
            {
                int idx = Random.Range(0, obstacles.Count);
                if (idx == lastIndex && obstacles.Count > 1) idx = (idx + 1 + Random.Range(0, obstacles.Count - 1)) % obstacles.Count; // no repetir el mismo seguido
                lastIndex = idx;
                GameObject obstacle = obstacles[idx];
                GameObject instance = Instantiate(obstacle, new Vector3(0, 0.25f, lastSpawnZ), obstacle.transform.rotation);

                spawnedObstacles.Add(instance); // se borran en Update cuando quedan atras
            }
        }
    }
}