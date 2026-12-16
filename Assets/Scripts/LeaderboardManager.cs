using Unity.Services.Authentication;
using Unity.Services.Leaderboards;
using System.Threading.Tasks;
using UnityEngine;

public class LeaderboardManager : MonoBehaviour
{
    private static string leaderboardID = "Leaderboard"; // ID de la tabla de clasificacion

    async void Start()
    {
        _ = PaisJugador.Obtener(); // se pide el pais al empezar, asi ya esta listo al mandar el puntaje
        try { await CuentaJugador.Listo(); }
        catch (System.Exception ex) { Debug.LogWarning("Leaderboard sin conexion: " + ex.Message); }
    }

    // El puntaje lo valida y lo escribe el servidor (Cloud Code "Partida"): el jugador no puede escribir el leaderboard.
    // Si el script todavia no esta publicado, se manda directo como antes.
    public async Task SendScore(int score)
    {
        // Sin conexion o si todavia no termino de iniciar sesion, antes tiraba una excepcion que nadie veia
        // y el puntaje se perdia en silencio.
        try
        {
            await CuentaJugador.Listo(); // invitado o cuenta con usuario, la que este activa
            bool sinNick = InvitadoSinNick();
            string pais = await PaisJugador.Obtener();
            var r = await Servidor.TerminarPartida(score, !sinNick, pais, !CuentaJugador.EsInvitado);
            if (r != null)
            {
                if (!r.ok) Debug.LogWarning("El servidor no acepto la partida: " + r.motivo);
                else if (sinNick) GuardarPendiente(score); // se publica cuando elija su nick
                else await EnviarPendiente();
            }
            else
            {
                await EnviarPendiente(); // si habia uno guardado de antes
                await SendScoreInternal(score);
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("No se pudo enviar el puntaje: " + ex.Message);
        }
        await NubeJugador.Guardar(); // record y skin a la nube de la cuenta
    }

    // El invitado sin nick no sube puntaje: queda guardado hasta que elija su nick al entrar a la leaderboard
    const string ClavePendiente = "PuntajePendiente";

    public static bool InvitadoSinNick()
    {
        if (!CuentaJugador.EsInvitado) return false;
        string n = AuthenticationService.Instance.PlayerName;
        return string.IsNullOrEmpty(n) || n.StartsWith("Player");
    }

    public static async Task EnviarPendiente()
    {
        int pendiente = PlayerPrefs.GetInt(ClavePendiente, 0);
        if (pendiente <= 0 || InvitadoSinNick()) return;
        try
        {
            var r = await Servidor.Publicar(await PaisJugador.Obtener(), !CuentaJugador.EsInvitado); // el record validado
            if (r == null) await SendScoreInternal(pendiente);
            PlayerPrefs.DeleteKey(ClavePendiente);
            PlayerPrefs.Save();
        }
        catch (System.Exception ex) { Debug.LogWarning("No se pudo enviar el puntaje pendiente: " + ex.Message); }
    }

    // Los puntajes viejos de una cuenta no llevan la marca "cuenta" y se verian con el #. Si el puntaje propio
    // no la tiene, se vuelve a mandar el mismo puntaje con la marca (best-effort).
    public static async Task MarcarCuenta()
    {
        try
        {
            if (CuentaJugador.EsInvitado) return;
            var actual = await LeaderboardsService.Instance.GetPlayerScoreAsync(leaderboardID, new GetPlayerScoreOptions { IncludeMetadata = true });
            if (actual == null || (actual.Metadata != null && actual.Metadata.Contains("\"cuenta\""))) return;
            var r = await Servidor.Publicar(await PaisJugador.Obtener(), true);
            if (r == null) await SendScoreInternal((int)actual.Score);
        }
        catch (System.Exception) { } // sin puntaje todavia o sin conexion: nada que marcar
    }

    static void GuardarPendiente(int score)
    {
        PlayerPrefs.SetInt(ClavePendiente, Mathf.Max(score, PlayerPrefs.GetInt(ClavePendiente, 0)));
        PlayerPrefs.Save();
        Debug.Log("Invitado sin nick: puntaje guardado para subirlo cuando elija su nombre.");
    }

    // Escritura directa del cliente: solo se usa si el script de Cloud Code no esta publicado
    static async Task SendScoreInternal(int score)
    {
        if (InvitadoSinNick()) { GuardarPendiente(score); return; }
        string playerName = AuthenticationService.Instance.PlayerName;

        // Si el nombre no esta configurado, lo configuramos ahora.
        if (string.IsNullOrEmpty(playerName))
        {
            playerName = "Player_" + AuthenticationService.Instance.PlayerId; // Nombre predeterminado
            await AuthenticationService.Instance.UpdatePlayerNameAsync(playerName);
        }

        // metadata del puntaje para el leaderboard: fecha y hora (UTC, segundos unix; el servicio no la devuelve en la
        // lista) y pais (codigo de 2 letras, para la bandera; si no se sabe, va sin pais)
        var metadata = new System.Collections.Generic.Dictionary<string, string> { { "t", System.DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString() } };
        // "cuenta": el leaderboard muestra el nombre limpio; los invitados llevan el # (ver MenuLeaderboard.Row)
        if (!CuentaJugador.EsInvitado) metadata["cuenta"] = "1";
        string pais = await PaisJugador.Obtener();
        if (!string.IsNullOrEmpty(pais)) metadata["pais"] = pais;
        var opciones = new AddPlayerScoreOptions { Metadata = metadata };
        await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardID, score, opciones);
        Debug.Log("Puntaje enviado: " + score);
    }
}
