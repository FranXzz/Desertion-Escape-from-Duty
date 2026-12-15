using UnityEngine;
using Unity.Services.Authentication;

public class PlayerNameManager : MonoBehaviour
{
    public GameObject namePromptPanel; // Panel donde el jugador escribe su nombre
    public TMPro.TMP_InputField nameInputField; // Input donde el jugador escribe su nombre

    private async void Start()
    {
        // La sesion la abre CuentaJugador (invitado o cuenta con usuario)
        try { await CuentaJugador.Listo(); }
        catch (System.Exception ex) { Debug.LogWarning("Sin conexion: " + ex.Message); return; }
        // Ya no se pide el nick al abrir el juego: se pide al entrar a la leaderboard (ver MenuLeaderboard)
    }

    //  Revisar si el jugador ya tiene un nombre
    private async void CheckForPlayerName()
    {
        string playerId = AuthenticationService.Instance.PlayerId;

        //  Si el nombre no está en PlayerPrefs, intenta obtenerlo desde Unity Services
        if (!PlayerPrefs.HasKey($"PlayerName_{playerId}"))
        {
            string fetchedName = AuthenticationService.Instance.PlayerName; // Usa PlayerName directamente

            if (string.IsNullOrEmpty(fetchedName) || fetchedName.StartsWith("Player#"))
            {
                Debug.Log("No se encontró un nombre válido. Mostrando panel...");
                namePromptPanel.SetActive(true); // Mostrar el panel de nombre
            }
            else
            {
                PlayerPrefs.SetString($"PlayerName_{playerId}", fetchedName);
                PlayerPrefs.Save();
                Debug.Log($"Nombre encontrado en Unity y guardado: {fetchedName}");
            }
        }
    }


    //  Guardar el nombre cuando el jugador lo escriba
    public async void SavePlayerName()
    {
        string playerName = nameInputField.text.Trim();

        if (!string.IsNullOrEmpty(playerName))
        {
            string playerId = AuthenticationService.Instance.PlayerId;
            PlayerPrefs.SetString($"PlayerName_{playerId}", playerName);
            PlayerPrefs.Save();

            try
            {
                await AuthenticationService.Instance.UpdatePlayerNameAsync(playerName);
                Debug.Log($"Nombre guardado en UGS: {playerName}");
                CuentaJugador.NotificarCambio(); // refresca el nombre del menu
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Error al actualizar el nombre en UGS: {ex.Message}");
            }

            namePromptPanel.SetActive(false); // Ocultar el panel después de guardar el nombre
        }
    }
}
