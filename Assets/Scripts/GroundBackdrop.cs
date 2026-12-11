using UnityEngine;

// Piso de respaldo apenas debajo de calles y terrenos. Los tramos miden 29.9998 y se colocan
// cada 30 unidades, así que entre tramo y tramo queda una rendija de 0.0002 por la que se veía
// el cielo (las "líneas blancas"). Este plano oscuro sigue a la cámara en Z y tapa esas rendijas.
public class GroundBackdrop : MonoBehaviour
{
    public Transform target;   // si está vacío usa Camera.main
    public float height = -0.03f;

    void LateUpdate()
    {
        if (target == null && Camera.main != null) target = Camera.main.transform;
        if (target == null) return;
        Vector3 p = transform.position;
        transform.position = new Vector3(p.x, height, target.position.z + 250f);
    }
}
