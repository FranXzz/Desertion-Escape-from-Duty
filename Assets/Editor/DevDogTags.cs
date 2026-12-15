using UnityEditor;
using UnityEngine;

// Herramienta de desarrollo: suma dog tags a la cuenta con la que se esta jugando en el editor y lo sube a la nube.
// Solo funciona en Play, con sesion iniciada en la cuenta del desarrollador (no en invitados ni en otras cuentas).
public static class DevDogTags
{
    const string CuentaDev = "FranXzz";
    const int Cantidad = 200000;

    [MenuItem("Tools/Remaster/Dev/Sumar 200.000 dog tags a FranXzz")]
    static async void Sumar()
    {
        if (!EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Dog tags", "Entra en Play e inicia sesion con " + CuentaDev + " primero.", "OK"); return; }
        string u = CuentaJugador.Usuario;
        if (string.IsNullOrEmpty(u) || !string.Equals(u, CuentaDev, System.StringComparison.OrdinalIgnoreCase))
        {
            EditorUtility.DisplayDialog("Dog tags", "La sesion actual es " + (string.IsNullOrEmpty(u) ? "de invitado" : u) + ". Inicia sesion con " + CuentaDev + ".", "OK");
            return;
        }
        int antes = DogTags.Saldo;
        DogTags.Sumar(Cantidad);
        await NubeJugador.Guardar();
        Debug.Log("Dog tags de " + u + ": " + antes + " -> " + DogTags.Saldo + " (guardado en la nube)");
    }
}
