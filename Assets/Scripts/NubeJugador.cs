using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.CloudSave;
using UnityEngine;

// Guarda el record, la skin elegida y la billetera de dog tags (saldo + skins compradas) en Cloud Save, asociados a la cuenta.
// Asi el jugador los recupera en cualquier PC al iniciar sesion.
// Localmente siguen en PlayerPrefs ("HighScore" y "PlayerSkin"), como siempre: esto solo los sincroniza.
public static class NubeJugador
{
    const string ClaveRecord = "record";
    const string ClaveSkin = "skin";
    const string ClaveBilletera = "billetera";
    const string ClaveAjustes = "ajustes"; // volumen y keybinds, para que el jugador los tenga en cualquier PC

    [Serializable] class Ajustes { public float musica; public float efectos; public string keybinds; }

    // Se marca al cambiar volumen o teclas; el menu de settings sube los ajustes al cerrarse si hay algo pendiente.
    public static bool AjustesPendientes;
    static bool aplicandoAjustes;
    static bool escuchandoAjustes;
    public static void EscucharAjustes()
    {
        if (escuchandoAjustes) return;
        escuchandoAjustes = true;
        Keybinds.Cambio += () => { if (!aplicandoAjustes) AjustesPendientes = true; };
        VolumeSettings.Changed += () => { if (!aplicandoAjustes) AjustesPendientes = true; };
    }

    static string AjustesParaNube() => JsonUtility.ToJson(new Ajustes { musica = VolumeSettings.Music, efectos = VolumeSettings.Effects, keybinds = Keybinds.Exportar() });

    static void AplicarAjustes(string json)
    {
        if (string.IsNullOrEmpty(json)) return;
        var a = JsonUtility.FromJson<Ajustes>(json);
        if (a == null) return;
        aplicandoAjustes = true;
        try { VolumeSettings.Music = a.musica; VolumeSettings.Effects = a.efectos; Keybinds.Importar(a.keybinds); }
        finally { aplicandoAjustes = false; }
    }

    // Sube solo los ajustes (al cerrar el menu de settings).
    public static async Task GuardarAjustes()
    {
        if (!AjustesPendientes || !CuentaJugador.Conectado) return; // sin servicios (o invitado sin conexion) queda en PlayerPrefs
        AjustesPendientes = false;
        try { await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { ClaveAjustes, AjustesParaNube() } }); }
        catch (Exception e) { AjustesPendientes = true; Debug.LogWarning("Cloud Save (ajustes): " + e.Message); }
    }


    // Trae los datos de la nube. El record queda en el mayor entre la nube y lo local.
    public static async Task Cargar()
    {
        if (!AuthenticationService.Instance.IsSignedIn) return;
        try
        {
            var datos = await CloudSaveService.Instance.Data.Player.LoadAsync(
                new HashSet<string> { ClaveRecord, ClaveSkin, ClaveBilletera, ClaveAjustes });

            if (datos.TryGetValue(ClaveRecord, out var r))
            {
                int nube = r.Value.GetAs<int>();
                if (nube > PlayerPrefs.GetInt("HighScore", 0)) PlayerPrefs.SetInt("HighScore", nube);
            }
            if (datos.TryGetValue(ClaveSkin, out var s))
                PlayerPrefs.SetInt(PlayerSkin.PrefKey, s.Value.GetAs<int>());
            // Los ajustes de la cuenta mandan sobre los locales (si la cuenta todavia no tiene, se suben en el proximo Guardar).
            if (datos.TryGetValue(ClaveAjustes, out var aj)) AplicarAjustes(aj.Value.GetAsString());

            PlayerPrefs.Save();
            // La billetera la lleva el servidor; si el script no esta publicado, se usa la copia vieja de Cloud Save
            if (await Servidor.Billetera() == null)
            {
                string billetera = datos.TryGetValue(ClaveBilletera, out var b) ? b.Value.GetAsString() : null;
                DogTags.Sincronizar(AuthenticationService.Instance.PlayerId, billetera);
            }
        }
        catch (Exception e) { Debug.LogWarning("Cloud Save (cargar): " + e.Message); }
    }

    // Sube el record, la skin y la billetera actuales. Se llama al terminar cada partida.
    public static async Task Guardar()
    {
        if (!AuthenticationService.Instance.IsSignedIn) return;
        try
        {
            var guardar = new Dictionary<string, object>
            {
                { ClaveRecord, PlayerPrefs.GetInt("HighScore", 0) },
                { ClaveSkin, PlayerSkin.Elegida },
            };
            // Con el servidor activo la billetera no se sube desde aca: es suya y el jugador no la puede escribir
            string billetera = Servidor.Activo ? null : DogTags.ParaNube(AuthenticationService.Instance.PlayerId);
            if (billetera != null) guardar[ClaveBilletera] = billetera;
            guardar[ClaveAjustes] = AjustesParaNube();
            AjustesPendientes = false;

            await CloudSaveService.Instance.Data.Player.SaveAsync(guardar);
        }
        catch (Exception e) { Debug.LogWarning("Cloud Save (guardar): " + e.Message); }
    }
}
