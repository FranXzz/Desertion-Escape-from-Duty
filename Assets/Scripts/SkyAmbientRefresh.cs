using UnityEngine;

// La escena no tiene datos de iluminacion horneados, asi que el ambiente y los
// reflejos se recalculan desde el skybox al arrancar para que en el build se vean
// igual que en el editor.
public class SkyAmbientRefresh : MonoBehaviour
{
    void Start()
    {
        DynamicGI.UpdateEnvironment();
    }
}
