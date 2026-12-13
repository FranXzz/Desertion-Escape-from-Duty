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

    void Start()
    {
        fase = Random.value * 10f;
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

    void OnTriggerEnter(Collider other)
    {
        var mc = other.GetComponentInParent<MovementControlls>();
        if (mc == null || mc.isGameOver) return;
        if (PowerUps.I != null) PowerUps.I.Recoger(this);
    }
}
