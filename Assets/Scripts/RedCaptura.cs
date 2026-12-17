using UnityEngine;

// Red que tiran desde el helicoptero cuando el jugador pierde: sale del helicoptero, vuela en arco
// abriendose y cae sobre el soldado como una cupula. Es solo visual (lineas), no tiene colliders.
public class RedCaptura : MonoBehaviour
{
    const int N = 9;              // nudos por lado
    Vector3 origen;
    Transform heli;
    Transform objetivo;
    float duracionVuelo;
    float tiempo;
    float altoCupula;
    float radio;
    LineRenderer[] filas = new LineRenderer[N];
    LineRenderer[] columnas = new LineRenderer[N];
    LineRenderer soga;
    Vector3[,] p = new Vector3[N, N];

    public static RedCaptura Lanzar(Vector3 desde, Transform heli, Transform objetivo, Material mat, float duracionVuelo, float altoCupula, float radio)
    {
        var go = new GameObject("RedCaptura");
        var r = go.AddComponent<RedCaptura>();
        r.heli = heli;
        // la red arranca un poco por debajo de la panza, no desde adentro del helicoptero
        r.origen = heli != null ? r.PanzaHeli() + Vector3.down * 0.8f : desde; r.objetivo = objetivo; r.duracionVuelo = Mathf.Max(0.1f, duracionVuelo);
        r.altoCupula = altoCupula; r.radio = radio;
        for (int i = 0; i < N; i++) { r.filas[i] = r.Linea(mat, 0.035f); r.columnas[i] = r.Linea(mat, 0.035f); }
        r.soga = r.Linea(mat, 0.05f);
        r.Actualizar();
        return r;
    }

    // La soga salia del pivote del helicoptero, que no esta en el modelo: quedaba colgando en el aire.
    // Ahora sale de abajo del fuselaje (parte baja de los renderers del helicoptero).
    // El punto se calcula UNA vez y se guarda en coordenadas locales del helicoptero: medirlo cada frame
    // hacia que bailara con las aspas girando (cambian los bounds) y la soga salia tambaleando.
    Vector3 panzaLocal; bool hayPanza;
    Vector3 PanzaHeli()
    {
        if (!hayPanza)
        {
            hayPanza = true;
            bool hay = false; Bounds b = new Bounds(heli.position, Vector3.zero);
            foreach (var rd in heli.GetComponentsInChildren<Renderer>())
            {
                if (!rd.enabled || rd is ParticleSystemRenderer || rd is LineRenderer || rd is TrailRenderer) continue;
                if (!hay) { b = rd.bounds; hay = true; } else b.Encapsulate(rd.bounds);
            }
            Vector3 w = hay ? new Vector3(b.center.x, b.min.y, b.center.z) : heli.position;
            panzaLocal = heli.InverseTransformPoint(w);
        }
        return heli.TransformPoint(panzaLocal);
    }

    LineRenderer Linea(Material mat, float ancho)
    {
        var g = new GameObject("Hilo"); g.transform.SetParent(transform, false);
        var lr = g.AddComponent<LineRenderer>();
        lr.sharedMaterial = mat; lr.widthMultiplier = ancho; lr.positionCount = N; lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; lr.receiveShadows = false;
        lr.numCapVertices = 0;
        return lr;
    }

    void LateUpdate()
    {
        tiempo += Time.unscaledDeltaTime;
        Actualizar();
    }

    void Actualizar()
    {
        if (objetivo == null) return;
        Vector3 piso = objetivo.position; // los pies del jugador
        float t = Mathf.Clamp01(tiempo / duracionVuelo);
        float caida = Mathf.Clamp01((tiempo - duracionVuelo) / 0.25f); // de plana a cupula al aterrizar
        float e = 1f - (1f - t) * (1f - t); // sale rapido y frena al llegar

        // Centro: arco desde el helicoptero hasta arriba del jugador.
        Vector3 fin = piso + Vector3.up * (altoCupula + 0.3f);
        Vector3 medio = Vector3.Lerp(origen, fin, 0.5f) + Vector3.up * 3f;
        Vector3 c = Vector3.Lerp(Vector3.Lerp(origen, medio, e), Vector3.Lerp(medio, fin, e), e);
        float r = Mathf.Lerp(0.25f, radio, e);
        float ondula = Mathf.Sin(tiempo * 18f) * 0.15f * (1f - caida);

        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                float u = i / (float)(N - 1) * 2f - 1f, v = j / (float)(N - 1) * 2f - 1f;
                float d = Mathf.Clamp01(Mathf.Sqrt(u * u + v * v) / 1.42f);
                // en vuelo: una lona casi plana que cuelga un poco en los bordes
                Vector3 plana = c + new Vector3(u * r, -d * d * 0.6f * r + ondula * (u + v), v * r);
                // aterrizada: cupula sobre el jugador, los bordes en el piso
                Vector3 cupula = piso + new Vector3(u * radio * 0.85f, altoCupula * (1f - d * d) + 0.05f, v * radio * 0.85f);
                p[i, j] = Vector3.Lerp(plana, cupula, caida * caida * (3f - 2f * caida));
            }

        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++) { filas[i].SetPosition(j, p[i, j]); columnas[j].SetPosition(i, p[i, j]); }

        // Soga del helicoptero al centro de la red.
        Vector3 desde = heli != null ? PanzaHeli() : origen;
        Vector3 hasta = p[N / 2, N / 2];
        // la panza de la soga crece con el largo: con la red recien salida, 1.2 fijo hacia un rulo que bailaba
        float panza = Mathf.Min(1.2f, Vector3.Distance(desde, hasta) * 0.08f);
        for (int k = 0; k < N; k++)
        {
            float s = k / (float)(N - 1);
            soga.SetPosition(k, Vector3.Lerp(desde, hasta, s) + Vector3.down * Mathf.Sin(s * Mathf.PI) * panza);
        }
    }
}
