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
    private float lastWideZ = -9999f; // z del ultimo obstaculo que tapa 2 o mas carriles
    public float minWideGap = 33f;      // distancia minima entre dos obstaculos anchos (m)
    public float wideReaction = 0.7f;   // ademas, segundos de reaccion a la velocidad actual
    private float spawnAhead = 340f; // generar hasta esta distancia delante del jugador (dentro de la niebla, asi no se ven aparecer)

    public List<GameObject> obstacles; // lista de prefabs de obstaculos
    private List<GameObject> spawnedObstacles = new List<GameObject>(); // lista para mantener un registro de los obstaculos instanciados

    void Start()
    {
        obstacles.RemoveAll(o => o == null); // prefabs borrados que siguen en la lista de la escena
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

    // Los prefabs anchos se reconocen por el nombre: IzqCentro, CentroDer, IzqDer o Todo.
    static bool EsAncho(GameObject p)
    {
        if (p == null) return false;
        string s = p.name;
        return s.Contains("IzqCentro") || s.Contains("CentroDer") || s.Contains("IzqDer") || s.Contains("_Todo");
    }

    float DistanciaMinimaAncho()
    {
        MovementControlls mc = player != null ? player.GetComponent<MovementControlls>() : null;
        float v = mc != null ? mc.forwardSpeed : 0f;
        return Mathf.Max(minWideGap, v * wideReaction);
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
                // Dos obstaculos de 2+ carriles muy seguidos son casi imposibles de pasar: si toca uno ancho
                // y el anterior ancho esta cerca, se elige uno de un solo carril.
                if (EsAncho(obstacles[idx]) && lastSpawnZ - lastWideZ < DistanciaMinimaAncho())
                {
                    int intentos = 0;
                    while (EsAncho(obstacles[idx]) && intentos < 30) { idx = Random.Range(0, obstacles.Count); intentos++; }
                }
                if (EsAncho(obstacles[idx])) lastWideZ = lastSpawnZ;
                lastIndex = idx;
                GameObject obstacle = obstacles[idx];
                GameObject instance = Instantiate(obstacle, new Vector3(0, 0.25f, lastSpawnZ), obstacle.transform.rotation);

                spawnedObstacles.Add(instance); // se borran en Update cuando quedan atras
            }
        }
    }
}