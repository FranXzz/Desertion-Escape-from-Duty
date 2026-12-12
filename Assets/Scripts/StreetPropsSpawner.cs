using System.Collections.Generic;
using UnityEngine;

// Decora las veredas a los dos costados de la calle: farolas a intervalos fijos y,
// entre medio, objetos sueltos al azar (cajas eléctricas, bancos, neumáticos, vallas).
// Se generan dentro de la niebla, igual que los obstáculos, para que no se los vea aparecer.
public class StreetPropsSpawner : MonoBehaviour
{
    public Transform player;

    [Header("Farolas")]
    public GameObject lampPrefab;
    public float lampSpacing = 30f;

    [Header("Objetos sueltos")]
    public List<GameObject> props = new List<GameObject>();
    [Range(0f, 1f)] public float propChance = 0.55f;
    public float minGap = 7f;
    public float maxGap = 13f;

    [Header("Vereda")]
    public float lampX = 6.9f;      // borde de la vereda, del lado de la calle
    public float propX = 6.6f;      // centro de la vereda
    public float groundY = 0.44f;   // altura de la vereda
    public float spawnAhead = 340f;
    public float keepBehind = 8f;   // distancia detras de la camara a partir de la cual se borran

    readonly List<GameObject> spawned = new List<GameObject>();
    float nextLampZ;
    float nextPropZLeft;
    float nextPropZRight;

    void Start()
    {
        float z0 = player != null ? player.position.z : 0f;
        nextLampZ = z0 - 10f;
        nextPropZLeft = z0 - 5f;
        nextPropZRight = z0 - 5f + Random.Range(0f, maxGap);
        Fill();
    }

    void Update()
    {
        Fill();
        Cleanup();
    }

    void Fill()
    {
        if (player == null) return;
        float limit = player.position.z + spawnAhead;

        while (lampPrefab != null && nextLampZ < limit)
        {
            Spawn(lampPrefab, -1, lampX, nextLampZ);
            Spawn(lampPrefab, 1, lampX, nextLampZ + lampSpacing * 0.5f); // alternadas
            nextLampZ += lampSpacing;
        }

        if (props.Count == 0) return;
        while (nextPropZLeft < limit) { TryProp(-1, nextPropZLeft); nextPropZLeft += Random.Range(minGap, maxGap); }
        while (nextPropZRight < limit) { TryProp(1, nextPropZRight); nextPropZRight += Random.Range(minGap, maxGap); }
    }

    void TryProp(int side, float z)
    {
        if (Random.value > propChance) return;
        // no pisar una farola
        float dLamp = Mathf.Repeat(z - nextLampZ + (side > 0 ? -lampSpacing * 0.5f : 0f), lampSpacing);
        if (dLamp < 2.5f || dLamp > lampSpacing - 2.5f) return;
        Spawn(props[Random.Range(0, props.Count)], side, propX, z);
    }

    void Spawn(GameObject prefab, int side, float x, float z)
    {
        // Los prefabs miran hacia +X (hacia la calle desde la vereda izquierda); del lado derecho se giran.
        var rot = Quaternion.Euler(0f, side < 0 ? 0f : 180f, 0f) * prefab.transform.rotation;
        var go = Instantiate(prefab, new Vector3(side * x, groundY, z), rot, transform);
        spawned.Add(go);
    }

    void Cleanup()
    {
        Camera cam = Camera.main;
        float limit = (cam != null ? cam.transform.position.z : player.position.z) - keepBehind;
        for (int i = spawned.Count - 1; i >= 0; i--)
        {
            var go = spawned[i];
            if (go == null || go.transform.position.z < limit)
            {
                if (go != null) Destroy(go);
                spawned.RemoveAt(i);
            }
        }
    }
}
