using UnityEngine;
using UnityEngine.UI;

// Lluvia de fondo para el menu, dibujada como UI: un solo Graphic arma una malla con todas las gotas
// y las mueve cada frame. Sin texturas ni Particle System: pesa 0 KB en el build y es un unico draw call.
// Tres capas de profundidad (lejos: gotas cortas, finas, lentas y tenues; cerca: largas, gruesas y rapidas),
// viento de derecha a izquierda con algo de variacion, y salpicaduras chicas en la parte baja de la pantalla.
[RequireComponent(typeof(CanvasRenderer))]
public class LluviaUI : MaskableGraphic
{
    [System.Serializable]
    public class Capa
    {
        public int cantidad = 80;
        public Vector2 largo = new Vector2(30f, 60f);
        public Vector2 velocidad = new Vector2(1400f, 1900f);
        public float ancho = 1.5f;
        public Vector2 opacidad = new Vector2(0.06f, 0.16f);
    }

    public Capa[] capas =
    {
        new Capa { cantidad = 140, largo = new Vector2(18f, 34f),  velocidad = new Vector2(1100f, 1400f), ancho = 1.2f, opacidad = new Vector2(0.05f, 0.12f) }, // lejos
        new Capa { cantidad = 80,  largo = new Vector2(40f, 70f),  velocidad = new Vector2(1700f, 2200f), ancho = 2f,   opacidad = new Vector2(0.10f, 0.22f) }, // medio
        new Capa { cantidad = 22,  largo = new Vector2(90f, 150f), velocidad = new Vector2(2600f, 3200f), ancho = 3.2f, opacidad = new Vector2(0.14f, 0.30f) }, // cerca
    };

    public float viento = -0.22f;          // negativo = caen de derecha a izquierda
    public float variacionViento = 0.04f;
    [Range(0f, 0.6f)] public float zonaSuelo = 0.3f; // parte baja de la pantalla donde salpican
    public int salpicadurasPorSegundo = 40;

    struct Gota { public Vector2 pos; public float largo, vel, alfa, ancho, viento; public int capa; }
    struct Salpicadura { public Vector2 pos; public float t, vida, tam, alfa; }

    Gota[] gotas;
    Salpicadura[] salp = new Salpicadura[64];
    float acumSalp;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false; // no bloquea clics
        Generar();
    }

    void Generar()
    {
        int total = 0;
        foreach (var c in capas) total += c.cantidad;
        gotas = new Gota[total];
        Rect r = rectTransform.rect;
        int i = 0;
        for (int k = 0; k < capas.Length; k++)
            for (int n = 0; n < capas[k].cantidad; n++) gotas[i++] = Nueva(k, r, true);
    }

    Gota Nueva(int k, Rect r, bool cualquierAltura)
    {
        Capa c = capas[k];
        float v = viento + Random.Range(-variacionViento, variacionViento);
        return new Gota
        {
            capa = k,
            // con viento hacia la izquierda arrancan tambien a la derecha de la pantalla
            pos = new Vector2(Random.Range(r.xMin, r.xMax - r.height * v),
                              cualquierAltura ? Random.Range(r.yMin, r.yMax) : r.yMax + Random.Range(0f, 300f)),
            largo = Random.Range(c.largo.x, c.largo.y),
            vel = Random.Range(c.velocidad.x, c.velocidad.y),
            alfa = Random.Range(c.opacidad.x, c.opacidad.y),
            ancho = c.ancho,
            viento = v,
        };
    }

    void Update()
    {
        if (gotas == null) Generar();
        Rect r = rectTransform.rect;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float suelo = r.yMin + r.height * zonaSuelo;

        for (int i = 0; i < gotas.Length; i++)
        {
            gotas[i].pos.y -= gotas[i].vel * dt;
            gotas[i].pos.x += gotas[i].vel * gotas[i].viento * dt;
            // las de la capa cercana terminan en algun punto del suelo; las demas salen por abajo
            float limite = gotas[i].capa == capas.Length - 1 ? suelo - (i % 7) * (r.height * zonaSuelo / 7f) : r.yMin;
            if (gotas[i].pos.y < limite || gotas[i].pos.x < r.xMin - 100f)
                gotas[i] = Nueva(gotas[i].capa, r, false);
        }

        // salpicaduras: aparecen al azar en la zona del suelo y se abren y desvanecen rapido
        acumSalp += salpicadurasPorSegundo * dt;
        while (acumSalp >= 1f)
        {
            acumSalp -= 1f;
            for (int s = 0; s < salp.Length; s++)
            {
                if (salp[s].t < salp[s].vida) continue;
                float y = Random.Range(r.yMin, suelo);
                float cerca = 1f - (y - r.yMin) / Mathf.Max(1f, suelo - r.yMin); // mas abajo = mas cerca = mas grande
                salp[s] = new Salpicadura
                {
                    pos = new Vector2(Random.Range(r.xMin, r.xMax), y),
                    t = 0f, vida = Random.Range(0.12f, 0.2f),
                    tam = Mathf.Lerp(6f, 18f, cerca), alfa = Mathf.Lerp(0.08f, 0.22f, cerca),
                };
                break;
            }
        }
        for (int s = 0; s < salp.Length; s++) salp[s].t += dt;

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (gotas == null) return;
        Color32 c = color;

        for (int i = 0; i < gotas.Length; i++)
        {
            Vector2 dir = new Vector2(gotas[i].viento, -1f).normalized;
            Vector2 cabeza = gotas[i].pos;
            Vector2 cola = cabeza - dir * gotas[i].largo;
            Linea(vh, cola, cabeza, gotas[i].ancho, c, 0f, gotas[i].alfa);
        }

        for (int s = 0; s < salp.Length; s++)
        {
            if (salp[s].t >= salp[s].vida) continue;
            float k = salp[s].t / salp[s].vida;       // 0 -> 1
            float a = salp[s].alfa * (1f - k);
            float tam = salp[s].tam * (0.4f + k);
            Vector2 p = salp[s].pos;
            // una coronita: tres rayitas que salen hacia arriba y a los costados
            Linea(vh, p, p + new Vector2(-tam, tam * 0.6f), 1.4f, c, a, 0f);
            Linea(vh, p, p + new Vector2(tam, tam * 0.6f), 1.4f, c, a, 0f);
            Linea(vh, p, p + new Vector2(0f, tam * 0.8f), 1.4f, c, a, 0f);
        }
    }

    static void Linea(VertexHelper vh, Vector2 a, Vector2 b, float ancho, Color32 c, float alfaA, float alfaB)
    {
        Vector2 d = (b - a).normalized;
        Vector2 lado = new Vector2(-d.y, d.x) * (ancho * 0.5f);
        Color32 ca = c; ca.a = (byte)(c.a * alfaA);
        Color32 cb = c; cb.a = (byte)(c.a * alfaB);
        int v = vh.currentVertCount;
        vh.AddVert(a - lado, ca, Vector2.zero);
        vh.AddVert(a + lado, ca, Vector2.zero);
        vh.AddVert(b + lado, cb, Vector2.zero);
        vh.AddVert(b - lado, cb, Vector2.zero);
        vh.AddTriangle(v, v + 1, v + 2);
        vh.AddTriangle(v, v + 2, v + 3);
    }
}
