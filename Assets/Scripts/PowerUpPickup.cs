using UnityEngine;

// Un power-up tirado en la calle: gira, flota y se recoge al tocarlo.
public class PowerUpPickup : MonoBehaviour
{
    public PowerUps.Tipo tipo;
    public Transform modelo;          // lo que gira y flota
    public Renderer brillo;           // halo que late
    public float giro = 120f;
    public float flote = 0.15f;

    float fase;
    Vector3 basePos;
    Color colorBrillo;

    [Header("Zona de recogida (en metros)")]
    public float anchoRecogida = 1.8f;  // carril de 2.5 m: no llega a tocar al jugador en el carril de al lado
    public float largoRecogida = 1.6f;
    public float altoRecogida = 3.6f;   // desde el piso: lo agarras corriendo, deslizandote o pasando por encima en lo alto del salto

    void Start()
    {
        fase = Random.value * 10f;
        AgrandarRecogida();
        if (modelo != null) basePos = modelo.localPosition;
        if (brillo != null) colorBrillo = brillo.sharedMaterial.GetColor("_BaseColor");
    }

    void Update()
    {
        float t = Time.time + fase;
        if (modelo != null)
        {
            modelo.localRotation = Quaternion.Euler(0, t * giro, 0);
            modelo.localPosition = basePos + Vector3.up * Mathf.Sin(t * 3f) * flote;
        }
        if (brillo != null) brillo.transform.localScale = Vector3.one * (1.5f + Mathf.Sin(t * 5f) * 0.12f);
    }

    // Antes habia que pasar casi exacto por el modelo. Ahora una caja permisiva del ancho del carril,
    // desde el piso hasta arriba del salto, reemplaza los colliders del prefab.
    void AgrandarRecogida()
    {
        foreach (var c in GetComponents<Collider>()) if (!(c is BoxCollider)) c.enabled = false;
        var bc = GetComponent<BoxCollider>();
        if (bc == null) bc = gameObject.AddComponent<BoxCollider>();
        bc.enabled = true;
        bc.isTrigger = true;
        Vector3 s = transform.lossyScale;
        float sx = Mathf.Max(Mathf.Abs(s.x), 0.0001f), sy = Mathf.Max(Mathf.Abs(s.y), 0.0001f), sz = Mathf.Max(Mathf.Abs(s.z), 0.0001f);
        float centroY = altoRecogida * 0.5f - transform.position.y; // el piso esta en y = 0
        bc.size = new Vector3(anchoRecogida / sx, altoRecogida / sy, largoRecogida / sz);
        bc.center = new Vector3(0f, centroY / sy, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        var mc = other.GetComponentInParent<MovementControlls>();
        if (mc == null || mc.isGameOver) return;
        if (PowerUps.I != null) PowerUps.I.Recoger(this);
    }
}
