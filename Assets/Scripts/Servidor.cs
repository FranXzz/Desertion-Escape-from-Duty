using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudCode;
using UnityEngine;

// Puente con el script de Cloud Code "Partida" (CloudCode/Partida.js en la raiz del repo).
// El servidor valida cada partida, escribe el leaderboard y lleva la billetera de dog tags;
// el juego solo le cuenta lo que paso y muestra lo que el servidor contesta.
// Si el script todavia no esta publicado (o no hay conexion), las llamadas devuelven null y el
// juego sigue como antes (Activo queda en false).
public static class Servidor
{
    const string Script = "Partida";

    [Serializable]
    public class Respuesta
    {
        public bool ok;
        public string motivo;
        public string id;
        public int dogTags;
        public int saldo = -1;
        public List<int> skins;
        public int record;
    }

    // true si la ultima llamada al script anduvo: la billetera y el leaderboard son del servidor
    public static bool Activo { get; private set; }

    static Task<string> inicio;

    const int TimeoutMs = 10000; // si el servidor no contesta, se sigue sin el (nunca queda colgado)

    // Ojo: aca NO se espera a CuentaJugador.Listo(). Listo() llama a NubeJugador.Cargar, que llama a Billetera:
    // esperar a Listo desde adentro de Listo lo dejaba esperandose a si mismo para siempre (el login quedaba en "...").
    // Las llamadas desde afuera del inicio (partidas) esperan Listo antes de llegar aca.
    static async Task<Respuesta> Llamar(Dictionary<string, object> args)
    {
        try
        {
            if (!CuentaJugador.Conectado) return null;
            var tarea = CloudCodeService.Instance.CallEndpointAsync<Respuesta>(Script, args);
            if (await Task.WhenAny(tarea, Task.Delay(TimeoutMs)) != tarea) throw new TimeoutException("sin respuesta en " + (TimeoutMs / 1000) + " s");
            var r = await tarea;
            // "accion desconocida" = el script esta publicado pero no le llegan los parametros (faltan declararlos
            // en el Dashboard): se toma como si no estuviera, asi el juego sigue con el flujo viejo.
            if (r != null && r.motivo == "accion desconocida") { Debug.LogWarning("Cloud Code: al script Partida no le llegan los parametros (declararlos en el Dashboard)"); r = null; }
            Activo = r != null;
            if (r != null && r.saldo >= 0) DogTags.AplicarServidor(r.saldo, r.skins);
            return r;
        }
        catch (Exception e)
        {
            Activo = false;
            Debug.LogWarning("Cloud Code (" + args["accion"] + "): " + e.Message);
            return null;
        }
    }

    // Al empezar la partida: el servidor anota la hora (con su reloj, no el del jugador)
    public static void IniciarPartida() { inicio = Iniciar(); }

    static async Task<string> Iniciar()
    {
        try { await CuentaJugador.Listo(); } catch (Exception) { return null; }
        var r = await Llamar(new Dictionary<string, object> { { "accion", "iniciar" } });
        return r != null && r.ok ? r.id : null;
    }

    // Al terminar: manda los metros; el servidor los valida, suma las dog tags y, si publicar, sube el record
    public static async Task<Respuesta> TerminarPartida(int metros, bool publicar, string pais, bool cuenta)
    {
        try { await CuentaJugador.Listo(); } catch (Exception) { }
        string id = inicio != null ? await inicio : null;
        inicio = null;
        if (id == null) return null;
        var args = new Dictionary<string, object>
        {
            { "accion", "terminar" }, { "id", id }, { "metros", metros }, { "publicar", publicar }, { "cuenta", cuenta },
        };
        if (!string.IsNullOrEmpty(pais)) args["pais"] = pais;
        return await Llamar(args);
    }

    // Sube al leaderboard el record ya validado por el servidor
    public static Task<Respuesta> Publicar(string pais, bool cuenta)
    {
        var args = new Dictionary<string, object> { { "accion", "publicar" }, { "cuenta", cuenta } };
        if (!string.IsNullOrEmpty(pais)) args["pais"] = pais;
        return Llamar(args);
    }

    public static Task<Respuesta> Billetera() => Llamar(new Dictionary<string, object> { { "accion", "billetera" } });

    public static Task<Respuesta> Comprar(int skin) =>
        Llamar(new Dictionary<string, object> { { "accion", "comprar" }, { "skin", skin } });
}
