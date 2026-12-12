using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;
using System.Threading.Tasks;
using UnityEngine;

public class LeaderboardManager : MonoBehaviour
{
    private string leaderboardID = "Leaderboard"; // ID de la tabla de clasificación

    private Task initTask;

    async void Start()
    {
        initTask = InitializeUGS();
        try { await initTask; }
        catch (System.Exception ex) { Debug.LogWarning("Leaderboard sin conexion: " + ex.Message); }
    }

    async Task InitializeUGS()
    {
        await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public async Task SendScore(int score)
    {
        // Sin conexion o si todavia no termino de iniciar sesion, antes tiraba una excepcion que nadie veia
        // y el puntaje se perdia en silencio.
        try
        {
            if (initTask == null) initTask = InitializeUGS();
            await initTask;
            await SendScoreInternal(score);
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("No se pudo enviar el puntaje: " + ex.Message);
        }
    }

    async Task SendScoreInternal(int score)
    {
        string playerName = AuthenticationService.Instance.PlayerName;

        // Si el nombre no está configurado, lo configuramos ahora.
        if (string.IsNullOrEmpty(playerName))
        {
            playerName = "Jugador_" + AuthenticationService.Instance.PlayerId; // Nombre predeterminado
            await AuthenticationService.Instance.UpdatePlayerNameAsync(playerName);
        }

          await LeaderboardsService.Instance.AddPlayerScoreAsync(leaderboardID, score);
         Debug.Log("Puntaje enviado: " + score);
    }
}
