using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;
using TMPro;
using UnityEngine;
using System.Threading.Tasks;

public class MenuLeaderboard : MonoBehaviour
{
    public GameObject namePromptPanel; // Panel que pide el nombre
    public TMP_InputField nameInputField; // Input Field del nombre
    public TextMeshProUGUI leaderboardText; // Texto de la tabla de clasificación
    private string leaderboardID = "Leaderboard"; // Asegúrate de que este ID sea correcto en Unity

    // Referencia al LeaderboardManager
    private LeaderboardManager leaderboardManager;

    async void Start()
    {
        leaderboardManager = FindObjectOfType<LeaderboardManager>(); // Obtener la referencia al LeaderboardManager

        // El encabezado (hermano "Header" del marco de la tabla) usa las mismas columnas que las filas
        var header = leaderboardText.transform.parent.parent.Find("Header");
        if (header != null && header.TryGetComponent(out TextMeshProUGUI headerText)) AlinearEncabezado(headerText);

        await InitializeUGS();
        await SignInAnonymously();

        string playerId = AuthenticationService.Instance.PlayerId;


        await FetchLeaderboard(); // Cargar la tabla de clasificación
        PedirNickSiHaceFalta();

        //// Verificar si el nombre está guardado en PlayerPrefs con la ID del jugador
        //if (string.IsNullOrEmpty(AuthenticationService.Instance.PlayerName))
        //{
        //    namePromptPanel.SetActive(true); // Mostrar el panel para ingresar el nombre
        //}
        //else
        //{
        //    namePromptPanel.SetActive(false); // Ocultar el panel si ya está guardado
        //    await FetchLeaderboard(); // Cargar la tabla de clasificación
        //}



    }

    bool iniciado;
    void OnEnable()
    {
        // Cada vez que se abre la leaderboard (la primera vez lo hace Start al terminar de iniciar sesion)
        if (iniciado) PedirNickSiHaceFalta();
    }

    // Un invitado sin nick elige el suyo recien al entrar a la leaderboard
    void PedirNickSiHaceFalta()
    {
        iniciado = true;
        if (namePromptPanel != null && AuthenticationService.Instance.IsSignedIn && LeaderboardManager.InvitadoSinNick())
            namePromptPanel.SetActive(true);
    }

    private async Task InitializeUGS()
    {
        try
        {
            await UnityServices.InitializeAsync();
            Debug.Log("UGS Initialized.");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Error initializing UGS: {ex.Message}");
        }
    }

    private async Task SignInAnonymously()
    {
        if (AuthenticationService.Instance.IsSignedIn)
        {
            Debug.Log("User already signed in.");
            return;
        }

        try
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
            Debug.Log($"User signed in! Player ID: {AuthenticationService.Instance.PlayerId}");
        }
        catch (AuthenticationException ex)
        {
            Debug.LogError($"Authentication Error: {ex.Message}");
        }
        catch (RequestFailedException ex)
        {
            Debug.LogError($"Request Failed: {ex.Message}");
        }
    }

    public async void SavePlayerName()
    {
        string playerName = nameInputField.text.Trim();

        if (!string.IsNullOrEmpty(playerName))
        {
            try
            {
                await AuthenticationService.Instance.UpdatePlayerNameAsync(playerName); // Actualizar el nombre en Unity Services
                CuentaJugador.NotificarCambio(); // refresca el nombre del menu
                namePromptPanel.SetActive(false); // Ocultar el panel después de guardar el nombre
                Debug.Log($"Nombre guardado: {playerName}");
                await LeaderboardManager.EnviarPendiente(); // sube el puntaje que quedo esperando el nick

                // Llamar a la Leaderboard para actualizar con el nuevo nombre
                await FetchLeaderboard();
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"Error al actualizar el nombre: {ex.Message}");
            }
        }
    }

    async Task FetchLeaderboard()
    {
        try
        {
            var scores = await LeaderboardsService.Instance.GetScoresAsync(leaderboardID, new GetScoresOptions { Limit = 50, IncludeMetadata = true }); // top 50

            // Filas con columnas: posición, jugador, distancia, fecha y hora (hora local) y bandera del país.
            // Las posiciones (%) son las mismas que las del encabezado (Header). El top 3 va en ámbar.
            var sb = new System.Text.StringBuilder();
            int rank = 1;
            foreach (var entry in scores.Results)
            {
                sb.Append(Row(rank, entry.PlayerName, entry.Score, FechaDe(entry), Dato(entry.Metadata, "pais", "[A-Za-z]{2}").ToLowerInvariant(), Dato(entry.Metadata, "cuenta", "1") == "1"));
                rank++;
            }
            leaderboardText.text = rank == 1 ? "<color=#9AA0A6>No scores yet.</color>" : sb.ToString();
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Error fetching leaderboard: {ex.Message}");
        }
    }

    // Columnas de la tabla (iguales en el encabezado y en las filas), en % del ancho del texto (816 px, tarjeta de 960):
    // # 8 px | jugador 57 px (hasta 270 px de ancho) | metros 359 px | fecha 506 px | bandera 726 px (43 px)
    public const string ColRank = "1%", ColName = "7%", ColScore = "44%", ColDate = "62%", ColFlag = "89%";
    const float NameMaxWidth = 270f;

    // Una fila de la tabla. El top 3 va en ámbar; la fecha en gris y un poco más chica; sin país, una raya.
    public string Row(int rank, string playerName, double score, System.DateTime? time, string pais, bool cuenta = false)
    {
        // Unity agrega "#1234" a todos los nombres. Quien tiene cuenta se muestra limpio; los invitados llevan el #
        // para que nadie se quede con un nombre "final" sin registrarse.
        string sufijo = "";
        int hash = playerName.IndexOf('#');
        if (hash > 0)
        {
            if (!cuenta) sufijo = playerName.Substring(hash);
            playerName = playerName.Substring(0, hash);
        }
        playerName = playerName.Replace("<", "").Replace(">", ""); // que un nombre no rompa el formato
        sufijo = sufijo.Replace("<", "").Replace(">", "");
        // nombres largos: se recorta la parte del nombre (no el #) por ancho real para que nunca pisen la columna de metros
        if (leaderboardText.GetPreferredValues(playerName + sufijo).x > NameMaxWidth)
        {
            while (playerName.Length > 1 && leaderboardText.GetPreferredValues(playerName + "…" + sufijo).x > NameMaxWidth)
                playerName = playerName.Substring(0, playerName.Length - 1);
            playerName = playerName.TrimEnd() + "…";
        }
        if (sufijo.Length > 0) playerName += "<color=#9AA0A6>" + sufijo + "</color>";
        string color = rank <= 3 ? "#F2A33A" : "#EDE8DF";
        string fecha = time.HasValue ? time.Value.ToLocalTime().ToString("dd/MM/yy  HH:mm") : "<pos=73%><color=#5F6368>—</color>"; // puntajes viejos: sin fecha (raya centrada en la columna)
        string bandera = string.IsNullOrEmpty(pais) ? "<pos=91.5%><color=#5F6368>—</color>" : $"<sprite=\"Banderas\" name=\"{pais}\">";
        return $"<color={color}><pos={ColRank}>{rank}<pos={ColName}>{playerName}<pos={ColScore}>{score:0} m</color>" +
               $"<pos={ColDate}><color=#9AA0A6><size=85%>{fecha}</size></color><pos={ColFlag}>{bandera}\n";
    }

    // Encabezado con las mismas columnas que las filas
    public static string HeaderText()
    {
        return $"<pos={ColRank}>#<pos={ColName}>PLAYER<pos={ColScore}>DISTANCE<pos={ColDate}>DATE";
    }

    // El encabezado es más ancho que el texto de la tabla: se le ponen márgenes para que los % caigan en el mismo lugar
    public void AlinearEncabezado(TextMeshProUGUI headerText)
    {
        headerText.text = HeaderText();
        var corners = new Vector3[4];
        leaderboardText.rectTransform.GetWorldCorners(corners);
        Vector3 izq = headerText.rectTransform.InverseTransformPoint(corners[0]);
        Vector3 der = headerText.rectTransform.InverseTransformPoint(corners[2]);
        Rect r = headerText.rectTransform.rect;
        headerText.margin = new Vector4(izq.x - r.xMin, 0, r.xMax - der.x, 0);
    }

    // Fecha y país vienen en la metadata del puntaje: {"t":"1797055152","pais":"ar"} (ver LeaderboardManager).
    // Los puntajes viejos no la tienen: quedan sin fecha ni bandera.
    static string Dato(string metadata, string clave, string patron)
    {
        if (string.IsNullOrEmpty(metadata)) return "";
        var m = System.Text.RegularExpressions.Regex.Match(metadata, "\"" + clave + "\"\\s*:\\s*\"(" + patron + ")\"");
        return m.Success ? m.Groups[1].Value : "";
    }

    static System.DateTime? FechaDe(Unity.Services.Leaderboards.Models.LeaderboardEntry entry)
    {
        if (long.TryParse(Dato(entry.Metadata, "t", "[0-9]+"), out long unix))
            return System.DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime;
        if (entry.UpdatedTime.Year > 2000) return System.DateTime.SpecifyKind(entry.UpdatedTime, System.DateTimeKind.Utc);
        return null;
    }

    // Aquí cambias la llamada a SendScore para usar la referencia de LeaderboardManager
    public async void SubmitScore(int score)
    {
        if (leaderboardManager != null)
        {
            // Ahora podemos usar await porque SendScore devuelve un Task
            await leaderboardManager.SendScore(score);
            await FetchLeaderboard(); // Refrescar la tabla de clasificación después de enviar el puntaje
        }
        else
        {
            Debug.LogError("LeaderboardManager no encontrado.");
        }
    }
}
