using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEditor;
using UnityEngine;

// Herramientas para empezar con una cuenta de jugador nueva mientras se prueba el juego.
public static class AccountTools
{
    // Borra los datos locales: récord, nickname, opciones y la sesión anónima guardada.
    // Al volver a darle Play, Unity Services crea un jugador nuevo y pide el nickname otra vez.
    [MenuItem("Tools/Desertion/Borrar cuenta local (jugador nuevo)")]
    public static void DeleteLocalAccount()
    {
        if (!EditorUtility.DisplayDialog("Borrar cuenta local",
            "Se borran el récord, el nickname, las opciones y la sesión guardada en esta PC.\n" +
            "La próxima vez que le des Play se crea un jugador nuevo.\n\n" +
            "La cuenta vieja y sus puntajes siguen en el leaderboard online.",
            "Borrar", "Cancelar")) return;

        if (EditorApplication.isPlaying && UnityServices.State == ServicesInitializationState.Initialized)
        {
            if (AuthenticationService.Instance.IsSignedIn) AuthenticationService.Instance.SignOut(true);
            AuthenticationService.Instance.ClearSessionToken();
        }
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("[Desertion] Cuenta local borrada. Dale Play para crear un jugador nuevo.");
    }

    // Borra la cuenta del jugador actual en Unity Services (también sus puntajes) y los datos locales.
    // Necesita estar en Play con la sesión iniciada.
    [MenuItem("Tools/Desertion/Borrar cuenta del servidor (en Play)")]
    public static async void DeleteServerAccount()
    {
        if (!EditorApplication.isPlaying || UnityServices.State != ServicesInitializationState.Initialized
            || !AuthenticationService.Instance.IsSignedIn)
        {
            EditorUtility.DisplayDialog("Borrar cuenta del servidor",
                "Dale Play y esperá a que el juego inicie sesión (por ejemplo, en el menú principal), y después usá esta opción.", "OK");
            return;
        }

        string id = AuthenticationService.Instance.PlayerId;
        string name = AuthenticationService.Instance.PlayerName;
        if (!EditorUtility.DisplayDialog("Borrar cuenta del servidor",
            $"Se borra para siempre el jugador \"{name}\" ({id}) de Unity Services, con sus puntajes.\n" +
            "No se puede deshacer.", "Borrar para siempre", "Cancelar")) return;

        try
        {
            await AuthenticationService.Instance.DeleteAccountAsync();
            AuthenticationService.Instance.ClearSessionToken();
            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            Debug.Log($"[Desertion] Cuenta {id} borrada del servidor. Salí y volvé a darle Play para crear una nueva.");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[Desertion] No se pudo borrar la cuenta: " + e.Message);
        }
    }
}
