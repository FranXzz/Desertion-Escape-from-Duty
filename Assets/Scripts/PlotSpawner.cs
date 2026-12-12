using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlotSpawner : MonoBehaviour
{
    // posiciones de los terrenos
    private int initAmount = 15; // cantidad inicial de prefabs
    private float plotSize = 30f; // tamaño de los terrenos
    private float xposLeft = -22; // posicion x para los terrenos de la izquierda
    private float xposRight = 22; // posicion x para los terrenos de la derecha
    private float lastZPos = -25f; // posicion z del ultimo terreno generado

    private float xposLeftLayer2 = -52; // posición x para la capa 2 izquierda
    private float xposRightLayer2 = 52; // posición x para la capa 2 derecha


    private float xposLeftLayer3 = -82; // capa 3: solo edificios, tapa el fondo cuando las capas de adelante son bajas
    private float xposRightLayer3 = 82;

    public List<GameObject> plots; // lista de prefabs de terrenos
    public List<GameObject> buildingPlots; // solo terrenos con edificios, para la capa 3
    private List<GameObject> spawnedPlots = new List<GameObject>(); // lista para mantener un registro de los terrenos instanciados
    private float keepBehind = 25f; // un terreno se borra cuando su borde trasero queda esta distancia detras de la camara

    void Start()
    {
        // generar terrenos al inicio
        for (int i = 0; i < initAmount; i++)
        {
            SpawnPlot();
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    static void NoShadows(GameObject go)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    public void SpawnPlot()
    {
        // seleccionar un terreno aleatorio de la lista de prefabs para la izquierda y la derecha
        GameObject plotLeft = plots[Random.Range(0, plots.Count)];
        GameObject plotRight = plots[Random.Range(0, plots.Count)];

        //terrenos 2 capa
        GameObject plotLeftLayer2 = plots[Random.Range(0, plots.Count)];
        GameObject plotRightLayer2 = plots[Random.Range(0, plots.Count)];




        // calcular la posicion z para el nuevo terreno
        float zPos = lastZPos + plotSize;

        // instanciar los terrenos en las posiciones calculadas
        GameObject leftInstance = Instantiate(plotLeft, new Vector3(xposLeft, 0.025f, zPos), plotLeft.transform.rotation);
        GameObject rightInstance = Instantiate(plotRight, new Vector3(xposRight, 0.025f, zPos), new Quaternion(0, 180, 0, 0));

        //terrenos 2 capa
        GameObject leftInstanceLayer2 = Instantiate(plotLeftLayer2, new Vector3(xposLeftLayer2, 0.025f, zPos), plotLeft.transform.rotation);
        GameObject rightInstanceLayer2 = Instantiate(plotRightLayer2, new Vector3(xposRightLayer2, 0.025f, zPos), new Quaternion(0, 180, 0, 0));



        // agregar los terrenos instanciados a la lista DE TERRENOS TOTALES QUE SERVIRA PARA ELIMINAR LOS DE MAS ATRAS
        spawnedPlots.Add(leftInstance);
        spawnedPlots.Add(rightInstance);
        spawnedPlots.Add(leftInstanceLayer2);
        spawnedPlots.Add(rightInstanceLayer2);

        // Las capas 2 y 3 quedan a 37-97 m de la calle: sus sombras casi no se ven y eran la mitad del costo de sombras.
        NoShadows(leftInstanceLayer2); NoShadows(rightInstanceLayer2);

        // capa 3: una hilera continua de edificios
        if (buildingPlots != null && buildingPlots.Count > 0)
        {
            GameObject b1 = buildingPlots[Random.Range(0, buildingPlots.Count)];
            GameObject b2 = buildingPlots[Random.Range(0, buildingPlots.Count)];
            GameObject l3 = Instantiate(b1, new Vector3(xposLeftLayer3, 0.025f, zPos), b1.transform.rotation);
            GameObject r3 = Instantiate(b2, new Vector3(xposRightLayer3, 0.025f, zPos), new Quaternion(0, 180, 0, 0));
            NoShadows(l3); NoShadows(r3);
            spawnedPlots.Add(l3);
            spawnedPlots.Add(r3);
        }



        // borrar los terrenos que ya quedaron detras de la camara (no se ven mas)
        Camera cam = Camera.main;
        if (cam != null)
        {
            float limit = cam.transform.position.z - keepBehind - plotSize * 0.5f;
            while (spawnedPlots.Count > 0 && (spawnedPlots[0] == null || spawnedPlots[0].transform.position.z < limit))
            {
                if (spawnedPlots[0] != null) Destroy(spawnedPlots[0]);
                spawnedPlots.RemoveAt(0);
            }
        }

        // actualizar la posicion z para el siguiente terreno
        lastZPos += plotSize;
    }
}
