using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

// Pais del jugador para la bandera del leaderboard, sin preguntarle nada.
// Se consulta una vez a https://api.country.is (gratis, sin clave, de codigo abierto): responde el codigo ISO de
// 2 letras del pais segun la IP. Solo se guarda ese codigo (en PlayerPrefs y en el puntaje); la IP no se guarda.
// Si falla o no hay conexion, devuelve "" y el puntaje se manda igual, sin bandera.
public static class PaisJugador
{
    const string PrefKey = "PaisCodigo";
    static Task<string> consulta;

    public static Task<string> Obtener()
    {
        if (consulta == null) consulta = Consultar();
        return consulta;
    }

    static async Task<string> Consultar()
    {
        string guardado = PlayerPrefs.GetString(PrefKey, "");
        try
        {
            using (var req = UnityWebRequest.Get("https://api.country.is/"))
            {
                req.timeout = 5;
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (req.result == UnityWebRequest.Result.Success)
                {
                    var m = Regex.Match(req.downloadHandler.text, "\"country\"\\s*:\\s*\"([A-Za-z]{2})\"");
                    if (m.Success)
                    {
                        string codigo = m.Groups[1].Value.ToLowerInvariant();
                        PlayerPrefs.SetString(PrefKey, codigo);
                        return codigo;
                    }
                }
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("No se pudo obtener el pais: " + ex.Message);
        }
        return guardado; // el ultimo conocido, o "" si nunca se pudo
    }
}
