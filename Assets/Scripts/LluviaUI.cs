using UnityEngine;
using UnityEngine.UI;

// Lluvia de fondo para el menu, dibujada como UI: un solo Graphic que arma una malla con N gotas
// (rectangulos finitos inclinados) y las mueve cada frame. Sin texturas ni Particle System,
// asi pesa 0 KB en el build y es un unico draw call. Va como hijo del Canvas, detras de los menus.
[RequireComponent(typeof(CanvasRenderer))]
public class LluviaUI : MaskableGraphic
{
    [Range(10, 400)] public int cantidad = 160;
    public Vector2 largo = new Vector2(40f, 90f);     // largo de cada gota (min, max) en px de referencia
    public Vector2 velocidad = new Vector2(1600f, 2600f);
    public float ancho = 2f;
    public float inclinacion = 0.18f;                  // desplazamiento horizontal por unidad de caida (viento)
    [Range(0f, 1f)] public float opacidadMin = 0.08f;
    [Range(0f, 1f)] public float opacidadMax = 0.35f;

    struct Gota { public Vector2 pos; public float largo, vel, alfa; }
    Gota[] gotas;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false; // no bloquea clics
        Generar();
    }

    void Generar()
    {
        gotas = new Gota[cantidad];
        Rect r = rectTransform.rect;
        for (int i = 0; i < gotas.Length; i++) gotas[i] = Nueva(r, true);
    }

    Gota Nueva(Rect r, bool cualquierAltura)
    {
        return new Gota
        {
            pos = new Vector2(Random.Range(r.xMin - r.height * inclinacion, r.xMax),
                              cualquierAltura ? Random.Range(r.yMin, r.yMax) : r.yMax + Random.Range(0f, 200f)),
            largo = Random.Range(largo.x, largo.y),
            vel = Random.Range(velocidad.x, velocidad.y),
            alfa = Random.Range(opacidadMin, opacidadMax),
        };
    }

    void Update()
    {
        if (gotas == null || gotas.Length != cantidad) Generar();
        Rect r = rectTransform.rect;
        float dt = Time.unscaledDeltaTime;
        for (int i = 0; i < gotas.Length; i++)
        {
            gotas[i].pos.y -= gotas[i].vel * dt;
            gotas[i].pos.x += gotas[i].vel * inclinacion * dt;
            if (gotas[i].pos.y + gotas[i].largo < r.yMin || gotas[i].pos.x > r.xMax + 50f) gotas[i] = Nueva(r, false);
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (gotas == null) return;
        Vector2 dir = new Vector2(inclinacion, -1f).normalized;
        Vector2 lado = new Vector2(-dir.y, dir.x) * (ancho * 0.5f);
        Color32 c = color;
        for (int i = 0; i < gotas.Length; i++)
        {
            Vector2 cabeza = gotas[i].pos;
            Vector2 cola = cabeza - dir * gotas[i].largo;
            Color32 fuerte = c; fuerte.a = (byte)(c.a * gotas[i].alfa);
            Color32 suave = c; suave.a = 0; // la cola se desvanece
            int v = vh.currentVertCount;
            vh.AddVert(cola - lado, suave, Vector2.zero);
            vh.AddVert(cola + lado, suave, Vector2.zero);
            vh.AddVert(cabeza + lado, fuerte, Vector2.zero);
            vh.AddVert(cabeza - lado, fuerte, Vector2.zero);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
    }
}
