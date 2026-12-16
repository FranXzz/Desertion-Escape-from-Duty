using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;
using TMPro;
using UnityEngine;
using System.Collections.Generic;
using System.Threading.Tasks;

public class MenuLeaderboard : MonoBehaviour
{
    public GameObject namePromptPanel; // Panel que pide el nombre
    public TMP_InputField nameInputField; // Input Field del nombre
    public TextMeshProUGUI leaderboardText; // Mensajes sobre la tabla ("Loading...", "No scores yet.")
    private string leaderboardID = "Leaderboard"; // Asegúrate de que este ID sea correcto en Unity

    [Header("Tabla")]
    public RectTransform filas;      // contenido del scroll: una fila por puntaje
    public RectTransform columnas;   // encabezado con los nombres de las columnas
    public Sprite spriteBorde;       // borde ámbar de la fila del primero
    public float altoFila = 46f;
    public float tamanioTexto = 31f;

    [Header("Periodo (ALL TIME)")]
    public UnityEngine.UI.Button botonPeriodo;      // abre el desplegable
    public GameObject desplegablePeriodo;           // capa con la lista (vacia por ahora; las opciones van en Lista/Items)
    public UnityEngine.UI.Button cerrarDesplegable; // fondo invisible: tocar afuera lo cierra
    public UnityEngine.UI.Button opcionSeason;      // SEASON 1: es la temporada actual, muestra la misma tabla
    public TMP_Text textoPeriodo;

    void Awake()
    {
        // cada opcion del desplegable (ALL TIME, SEASON 1...) pone su nombre en el selector y recarga la tabla
        // (por ahora todas muestran la misma: estamos en la season 1)
        AgregarOpcionBeta();
        if (desplegablePeriodo)
            foreach (var op in desplegablePeriodo.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            {
                if (op == cerrarDesplegable) continue;
                var etiqueta = op.GetComponentInChildren<TMP_Text>(true);
                op.onClick.AddListener(async () =>
                {
                    if (textoPeriodo && etiqueta) textoPeriodo.text = etiqueta.text;
                    verBeta = etiqueta && etiqueta.text.Trim().ToUpperInvariant() == "BETA";
                    desplegablePeriodo.SetActive(false);
                    await FetchLeaderboard();
                });
            }
        if (botonPeriodo) botonPeriodo.onClick.AddListener(() => desplegablePeriodo.SetActive(!desplegablePeriodo.activeSelf));
        if (cerrarDesplegable) cerrarDesplegable.onClick.AddListener(() => desplegablePeriodo.SetActive(false));
    }

    [Header("Menu principal de fondo")]
    public GameObject menuPrincipal;     // queda visible a la izquierda mientras la leaderboard está abierta
    public TMP_Text tituloMenu, subtituloMenu;
    public GameObject[] ocultarEnMenu;   // récord y descripción del menú
    public OpcionMenu opcionLeaderboard; // queda resaltada
    public UnityEngine.UI.Graphic fondoBlur; // fondo desenfocado del menu: aparece con un fundido al abrir la tabla
    public float duracionBlur = 0.25f;

    // Referencia al LeaderboardManager
    private LeaderboardManager leaderboardManager;

    async void Start()
    {
        leaderboardManager = FindObjectOfType<LeaderboardManager>(); // Obtener la referencia al LeaderboardManager

        ArmarColumnas();
        if (filas != null && filas.childCount == 0) leaderboardText.text = "<color=#9AA0A6>Loading...</color>";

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
        EntrarModoMenu();
    }

    void OnDisable() => SalirModoMenu();

    // ---- La leaderboard se abre encima del menu principal, que sigue visible a la izquierda ----
    // El titulo pasa a LEADERBOARD / GLOBAL RANKINGS, la opcion queda resaltada y las demas opciones cierran la tabla.
    bool enModoMenu;
    string tituloAntes, subtituloAntes;
    bool wrapAntes;
    bool[] ocultosAntes;
    readonly System.Collections.Generic.List<(UnityEngine.UI.Button, UnityEngine.Events.UnityAction)> escuchas = new();

    void EntrarModoMenu()
    {
        if (enModoMenu || menuPrincipal == null) return;
        enModoMenu = true;
        menuPrincipal.SetActive(true); // el boton LEADERBOARD lo apaga antes de abrir este panel
        if (tituloMenu)
        {
            tituloAntes = tituloMenu.text; wrapAntes = tituloMenu.enableWordWrapping;
            tituloMenu.enableWordWrapping = false; tituloMenu.text = "LEADERBOARD";
        }
        if (subtituloMenu) { subtituloAntes = subtituloMenu.text; subtituloMenu.text = "GLOBAL RANKINGS"; }
        if (ocultarEnMenu != null)
        {
            ocultosAntes = new bool[ocultarEnMenu.Length];
            for (int i = 0; i < ocultarEnMenu.Length; i++)
                if (ocultarEnMenu[i]) { ocultosAntes[i] = ocultarEnMenu[i].activeSelf; ocultarEnMenu[i].SetActive(false); }
        }
        if (opcionLeaderboard) opcionLeaderboard.Fijar();
        if (fondoBlur) { fondoBlur.gameObject.SetActive(true); fondoBlur.canvasRenderer.SetAlpha(0f); fondoBlur.color = Color.white; fondoBlur.CrossFadeAlpha(1f, duracionBlur, true); }

        foreach (var op in menuPrincipal.GetComponentsInChildren<OpcionMenu>(true))
        {
            var b = op.GetComponent<UnityEngine.UI.Button>();
            if (b == null) continue;
            UnityEngine.Events.UnityAction a = op == opcionLeaderboard
                ? () => menuPrincipal.SetActive(true)   // volver a tocarla no esconde el menu
                : () => gameObject.SetActive(false);    // otra opcion: se cierra la tabla
            b.onClick.AddListener(a);
            escuchas.Add((b, a));
        }
    }

    void SalirModoMenu()
    {
        if (desplegablePeriodo) desplegablePeriodo.SetActive(false);
        if (!enModoMenu) return;
        enModoMenu = false;
        foreach (var (b, a) in escuchas) if (b) b.onClick.RemoveListener(a);
        escuchas.Clear();
        if (tituloMenu) { tituloMenu.text = tituloAntes; tituloMenu.enableWordWrapping = wrapAntes; }
        if (subtituloMenu) subtituloMenu.text = subtituloAntes;
        if (fondoBlur) fondoBlur.gameObject.SetActive(false);
        if (ocultarEnMenu != null && ocultosAntes != null)
            for (int i = 0; i < ocultarEnMenu.Length; i++)
                if (ocultarEnMenu[i]) ocultarEnMenu[i].SetActive(ocultosAntes[i]);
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

    // BETA: tabla fija con los puntajes de la beta (una fila por jugador). Se muestran ordenados de mayor a menor,
    // como maximo 10. Esta en codigo y no en el Inspector: como campo serializado, un build incremental que no
    // reconstruye los datos de la escena se quedaba con los valores viejos (asi se perdieron las banderas en itch).
    public class FilaBeta
    {
        public string nombre;
        public int metros;
        public string fecha;  // dd/mm/aaaa o dd/mm/aaaa hh:mm (opcional)
        public string pais;   // codigo de 2 letras para la bandera, ej. AR (opcional)
    }
    static readonly FilaBeta[] puntajesBeta =
    {
        new FilaBeta { nombre = "TayLordzera", metros = 6562, pais = "AR" },
        new FilaBeta { nombre = "fran", metros = 5644, pais = "ES" },
        new FilaBeta { nombre = "Marvlyn", metros = 5232, pais = "BR" },
        new FilaBeta { nombre = "DiegoMilito", metros = 5203, pais = "AR" },
        new FilaBeta { nombre = "tinchoxp", metros = 3992, pais = "AR" },
        new FilaBeta { nombre = "lean", metros = 2230, pais = "AR" },
        new FilaBeta { nombre = "Afro", metros = 1839, pais = "MX" },
        new FilaBeta { nombre = "estefa", metros = 1819, pais = "AR" },
        new FilaBeta { nombre = "pisculichi", metros = 1733, pais = "AR" },
        new FilaBeta { nombre = "alberto", metros = 1666, pais = "AR" },
    };
    const int TopBeta = 10;
    bool verBeta;

    // La opcion BETA del desplegable: copia de SEASON 1 debajo de ella; la lista se agranda para que entre
    void AgregarOpcionBeta()
    {
        if (opcionSeason == null) return;
        var items = opcionSeason.transform.parent;
        if (items.Find("Beta") != null) return;
        var beta = Instantiate(opcionSeason.gameObject, items, false);
        beta.name = "Beta";
        beta.transform.SetSiblingIndex(opcionSeason.transform.GetSiblingIndex() + 1);
        var t = beta.GetComponentInChildren<TMP_Text>(true);
        if (t) t.text = "BETA";
        var lista = items.parent as RectTransform;
        var vlg = items.GetComponent<UnityEngine.UI.VerticalLayoutGroup>();
        var rt = (RectTransform)opcionSeason.transform;
        var le = opcionSeason.GetComponent<UnityEngine.UI.LayoutElement>();
        float alto = Mathf.Max(rt.rect.height, rt.sizeDelta.y, le ? le.preferredHeight : 0f) + (vlg ? vlg.spacing : 0f);
        if (lista && alto > 0f) lista.sizeDelta += new Vector2(0f, alto);
    }

    async Task<List<Unity.Services.Leaderboards.Models.LeaderboardEntry>> Puntajes()
    {
        return (await LeaderboardsService.Instance.GetScoresAsync(leaderboardID, new GetScoresOptions { Limit = 50, IncludeMetadata = true })).Results; // top 50
    }

    void MostrarBeta()
    {
        for (int i = filas.childCount - 1; i >= 0; i--) Destroy(filas.GetChild(i).gameObject);
        var orden = new List<FilaBeta>();
        foreach (var f in puntajesBeta) if (f != null && !string.IsNullOrWhiteSpace(f.nombre)) orden.Add(f);
        orden.Sort((a, b) => b.metros.CompareTo(a.metros));
        int rank = 1;
        foreach (var f in orden)
        {
            if (rank > TopBeta) break;
            System.DateTime? fecha = null;
            if (System.DateTime.TryParseExact((f.fecha ?? "").Trim(), new[] { "d/M/yyyy H:mm", "d/M/yyyy" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeLocal, out var d))
                fecha = System.DateTime.SpecifyKind(d, System.DateTimeKind.Local); // ya es hora local: Fila no la corre
            string pais = !string.IsNullOrEmpty(f.pais) && System.Text.RegularExpressions.Regex.IsMatch(f.pais.Trim(), "^[A-Za-z]{2}$") ? f.pais.Trim().ToLowerInvariant() : "";
            Fila(rank, f.nombre.Trim(), f.metros, fecha, pais, true, false);
            rank++;
        }
        leaderboardText.text = rank == 1 ? "<color=#9AA0A6>No scores yet.</color>" : "";
    }

    async Task FetchLeaderboard()
    {
        if (verBeta) { MostrarBeta(); return; }
        try
        {
            var scores = await Puntajes();
            string yo = AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : null;

            // Una fila por puntaje: posición, jugador, distancia, fecha y hora (hora local) y bandera del país
            for (int i = filas.childCount - 1; i >= 0; i--) Destroy(filas.GetChild(i).gameObject);
            int rank = 1;
            foreach (var entry in scores)
            {
                Fila(rank, entry.PlayerName, entry.Score, FechaDe(entry), Dato(entry.Metadata, "pais", "[A-Za-z]{2}").ToLowerInvariant(),
                     Dato(entry.Metadata, "cuenta", "1") == "1", yo != null && entry.PlayerId == yo);
                rank++;
            }
            leaderboardText.text = rank == 1 ? "<color=#9AA0A6>No scores yet.</color>" : "";
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"Error fetching leaderboard: {ex.Message}");
            if (filas.childCount == 0) leaderboardText.text = "<color=#9AA0A6>Couldn't load the leaderboard.</color>";
        }
    }

    // Columnas en fracción del ancho de la fila (las mismas en el encabezado): #, jugador, distancia, fecha, bandera
    static readonly Vector2[] Col = { new(0f, 0.08f), new(0.11f, 0.47f), new(0.48f, 0.64f), new(0.65f, 0.88f), new(0.885f, 1f) };
    static readonly Color Texto = new(0.929f, 0.910f, 0.875f), Ambar = new(0.949f, 0.639f, 0.227f), AmbarClaro = new(0.96f, 0.78f, 0.55f),
                          Gris = new(0.604f, 0.627f, 0.651f), Raya = new(0.373f, 0.388f, 0.408f);

    // Una fila de la tabla. El primero lleva borde ámbar, el top 3 la distancia en ámbar y el jugador propio el nombre en ámbar.
    void Fila(int rank, string playerName, double score, System.DateTime? time, string pais, bool cuenta, bool propio)
    {
        var fila = NuevaFila("Fila" + rank, filas, altoFila);
        var fondo = fila.GetComponent<UnityEngine.UI.Image>();
        if (rank == 1)
        {
            fondo.color = new Color32(0xF2, 0xA3, 0x3A, 2);
            if (spriteBorde)
            {
                var borde = new GameObject("Borde", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                var rb = (RectTransform)borde.transform; rb.SetParent(fila, false);
                rb.anchorMin = Vector2.zero; rb.anchorMax = Vector2.one; rb.offsetMin = rb.offsetMax = Vector2.zero;
                var ib = borde.GetComponent<UnityEngine.UI.Image>();
                ib.sprite = spriteBorde; ib.type = UnityEngine.UI.Image.Type.Sliced; ib.color = Ambar; ib.raycastTarget = false;
            }
        }
        // filas intercaladas, una sí y una no, con un tono apenas más claro
        // (colores elegidos por Fran: pares negro 0/0/0 alfa 80, impares gris 70/70/70 alfa 5, sobre 255)
        else fondo.color = rank % 2 == 0 ? new Color32(0, 0, 0, 80) : new Color32(70, 70, 70, 5);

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

        Celda(fila, 0, rank.ToString(), Texto, tamanioTexto);
        var nombre = Celda(fila, 1, "", propio || rank == 2 || rank == 3 ? Ambar : rank == 1 ? AmbarClaro : Texto, tamanioTexto);
        // nombres largos: se recorta la parte del nombre (no el #) por ancho real para que nunca pisen la columna de metros
        float max = AnchoFila() * (Col[1].y - Col[1].x) - 8f;
        if (nombre.GetPreferredValues(playerName + " " + sufijo).x > max)
        {
            while (playerName.Length > 1 && nombre.GetPreferredValues(playerName + "… " + sufijo).x > max)
                playerName = playerName.Substring(0, playerName.Length - 1);
            playerName = playerName.TrimEnd() + "…";
        }
        nombre.text = sufijo.Length > 0 ? playerName + " <color=#9AA0A6>" + sufijo + "</color>" : playerName;
        Celda(fila, 2, $"{score:0} m", rank <= 3 ? Ambar : Texto, tamanioTexto);
        if (time.HasValue) Celda(fila, 3, time.Value.ToLocalTime().ToString("dd/MM/yy  HH:mm"), Gris, tamanioTexto * 0.85f);
        else Celda(fila, 3, "—", Raya, tamanioTexto * 0.85f).margin = new Vector4(70f, 0, 0, 0); // puntajes viejos: sin fecha (raya al medio de la columna)
        var b = Celda(fila, 4, string.IsNullOrEmpty(pais) ? "—" : $"<sprite=\"Banderas\" name=\"{pais}\">", Raya, tamanioTexto);
        b.alignment = TextAlignmentOptions.Center;
    }

    void ArmarColumnas()
    {
        if (columnas == null || columnas.childCount > 0) return;
        string[] nombres = { "#", "PLAYER", "DISTANCE", "DATE" };
        for (int i = 0; i < nombres.Length; i++)
        {
            var t = Celda(columnas, i, nombres[i], Gris, tamanioTexto * 0.8f);
            t.characterSpacing = 8;
        }
    }

    float AnchoFila()
    {
        float w = filas.rect.width;
        return w > 1f ? w : 1100f;
    }

    RectTransform NuevaFila(string nombre, Transform padre, float alto)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.LayoutElement));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        go.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = alto;
        go.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        return rt;
    }

    TextMeshProUGUI Celda(RectTransform fila, int col, string texto, Color color, float tamanio)
    {
        var go = new GameObject("C" + col, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rt = (RectTransform)go.transform;
        rt.SetParent(fila, false);
        rt.anchorMin = new Vector2(Col[col].x, 0f); rt.anchorMax = new Vector2(Col[col].y, 1f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.GetComponent<TextMeshProUGUI>();
        t.font = leaderboardText.font;
        t.fontSize = tamanio;
        t.characterSpacing = 4;
        t.color = color;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.alignment = col == 0 || col == 4 ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        t.raycastTarget = false;
        t.text = texto;
        return t;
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
