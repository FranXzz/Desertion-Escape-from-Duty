using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using UnityEngine;

// Guarda el record y la skin elegida en Cloud Save, asociados a la cuenta.
// Asi el jugador los recupera en cualquier PC al iniciar sesion.
// Localmente siguen en PlayerPrefs ("HighScore" y "PlayerSkin"), como siempre: esto solo los sincroniza.
public static class NubeJugador
{
    const string ClaveRecord = "record";
    const string ClaveSkin = "skin";

    // Trae los datos de la nube. El record queda en el mayor entre la nube y lo local.
    public static async Task Cargar()
    {
        if (!AuthenticationService.Instance.IsSignedIn) return;
        try
        {
            var datos = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { ClaveRecord, ClaveSkin });

            if (datos.TryGetValue(ClaveRecord, out var r))
            {
                int nube = r.Value.GetAs<int>();
                if (nube > PlayerPrefs.GetInt("HighScore", 0)) PlayerPrefs.SetInt("HighScore", nube);
            }
            if (datos.TryGetValue(ClaveSkin, out var s))
                PlayerPrefs.SetInt(PlayerSkin.PrefKey, s.Value.GetAs<int>());
            PlayerPrefs.Save();
        }
        catch (Exception e) { Debug.LogWarning("Cloud Save (cargar): " + e.Message); }
    }

    // Sube el record y la skin actuales. Se llama al terminar cada partida.
    public static async Task Guardar()
    {
        if (!AuthenticationService.Instance.IsSignedIn) return;
        try
        {
            await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object>
            {
                { ClaveRecord, PlayerPrefs.GetInt("HighScore", 0) },
                { ClaveSkin, PlayerSkin.Elegida },
            });
        }
        catch (Exception e) { Debug.LogWarning("Cloud Save (guardar): " + e.Message); }
    }
}
