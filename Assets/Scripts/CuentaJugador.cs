using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using UnityEngine;

// Cuenta del jugador con Unity Authentication.
// - Al abrir el juego entra solo: si ya inicio sesion antes (con usuario o como invitado) vuelve a esa misma cuenta,
//   porque Unity guarda el token de sesion. Si es la primera vez, entra como invitado.
// - Registrarse estando como invitado VINCULA usuario y contrasena a la cuenta de invitado: mismo PlayerId,
//   asi que no se pierden los puntajes del leaderboard.
// - Las contrasenas las guarda y cifra Unity; el juego nunca las almacena.
// Todo el que necesite estar logueado (leaderboard, nombre, nube) hace: await CuentaJugador.Listo();
public static class CuentaJugador
{
    static Task inicio;

    // Nombre que se muestra: con cuenta, el usuario; como invitado, el nick que eligio con el # de Unity
    // (Nick#4821), para que no pueda quedarse con un nombre "final" sin registrarse. Sin nick todavia: "GUEST".
    public static string NombreVisible
    {
        get
        {
            if (!Conectado) return "GUEST";
            if (!EsInvitado) return Usuario;
            string n = AuthenticationService.Instance.PlayerName;
            if (string.IsNullOrEmpty(n) || n.StartsWith("Player")) return "GUEST";
            return n;
        }
    }

    // Avisa a la UI que el nombre cambio (por ejemplo, al guardar el nick)
    public static void NotificarCambio() => CuentaCambiada?.Invoke();

    static async Task CargarNombre()
    {
        // false: no inventar un nombre al azar si no tiene (el juego le pide uno)
        try { await AuthenticationService.Instance.GetPlayerNameAsync(false); }
        catch (Exception e) { Debug.LogWarning("Nombre: " + e.Message); }
    }

    // Se dispara al cambiar de cuenta (login, registro, cerrar sesion), para refrescar la UI.
    public static event Action CuentaCambiada;

    public static bool Conectado => UnityServices.State == ServicesInitializationState.Initialized
                                    && AuthenticationService.Instance.IsSignedIn;

    // Nombre de usuario si tiene cuenta; vacio si es invitado.
    public static string Usuario => Conectado ? AuthenticationService.Instance.PlayerInfo?.Username : null;
    public static bool EsInvitado => string.IsNullOrEmpty(Usuario);

    // Inicializa UGS y entra (una sola vez aunque lo llamen varios scripts a la vez).
    public static Task Listo()
    {
        if (inicio == null || inicio.IsFaulted) inicio = Iniciar();
        return inicio;
    }

    static async Task Iniciar()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
            await UnityServices.InitializeAsync();

        var auth = AuthenticationService.Instance;
        if (!auth.IsSignedIn)
            await auth.SignInAnonymouslyAsync(); // usa la sesion guardada si existe
        await auth.GetPlayerInfoAsync();          // para saber si tiene usuario
        await CargarNombre();
        await NubeJugador.Cargar();
        if (!EsInvitado) _ = LeaderboardManager.MarcarCuenta();
        CuentaCambiada?.Invoke();
    }

    // Crea la cuenta. Si esta como invitado, le agrega usuario y contrasena a esa misma cuenta.
    // Devuelve null si salio bien, o el mensaje de error para mostrar.
    public static async Task<string> Registrar(string usuario, string contrasena)
    {
        string error = ValidarUsuario(usuario) ?? ValidarContrasena(contrasena);
        if (error != null) return error;

        try
        {
            await Listo();
            var auth = AuthenticationService.Instance;
            if (EsInvitado)
                await auth.AddUsernamePasswordAsync(usuario, contrasena);
            else
            {
                // Tiene otra cuenta abierta: se sale y crea una nueva
                auth.SignOut();
                await auth.SignUpWithUsernamePasswordAsync(usuario, contrasena);
            }
            await DespuesDeEntrar(usuario);
            return null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Registro: " + e.Message);
            await VolverComoInvitado();
            if (e is RequestFailedException rf) return Traducir(rf, true);
            return "Can't reach the server. Check your connection and try again.";
        }
    }

    public static async Task<string> IniciarSesion(string usuario, string contrasena)
    {
        if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrEmpty(contrasena))
            return "Enter your username and password.";

        try
        {
            await Listo();
            var auth = AuthenticationService.Instance;
            // Se cierra la sesion actual sin borrar su token: si el login falla (contrasena mal),
            // VolverComoInvitado recupera esa misma sesion en vez de crear un invitado nuevo.
            if (auth.IsSignedIn) auth.SignOut();
            await auth.SignInWithUsernamePasswordAsync(usuario.Trim(), contrasena);
            await DespuesDeEntrar(null);
            return null;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Login: " + e.Message);
            // Si fallo, que no quede sin sesion: vuelve a la sesion de antes.
            await VolverComoInvitado();
            if (e is RequestFailedException rf) return Traducir(rf, false);
            return "Can't reach the server. Check your connection and try again.";
        }
    }

    // Sale de la cuenta (borra su token) y sigue jugando como invitado nuevo.
    public static async Task CerrarSesion()
    {
        await Listo();
        AuthenticationService.Instance.SignOut(true);
        PlayerPrefs.DeleteKey("HighScore"); // el record era de esa cuenta
        PlayerPrefs.Save();
        await VolverComoInvitado();
        await NubeJugador.Cargar(); // invitado nuevo: billetera nueva (y skin default si la equipada era comprada)
        CuentaCambiada?.Invoke();
    }

    static async Task VolverComoInvitado()
    {
        try
        {
            var auth = AuthenticationService.Instance;
            if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            await auth.GetPlayerInfoAsync();
            await CargarNombre();
        }
        catch (Exception e) { Debug.LogWarning("Invitado: " + e.Message); }
    }

    static async Task DespuesDeEntrar(string usuarioNuevo)
    {
        var auth = AuthenticationService.Instance;
        await auth.GetPlayerInfoAsync();

        // Al registrarse, el nombre pasa a ser el de la cuenta (sin el # de invitado)
        if (usuarioNuevo != null)
        {
            try { await auth.UpdatePlayerNameAsync(usuarioNuevo); } catch (Exception e) { Debug.LogWarning("Nombre: " + e.Message); }
        }
        else await CargarNombre();

        await NubeJugador.Cargar();
        await NubeJugador.Guardar(); // sube lo que tenia como invitado (record y skin)
        _ = LeaderboardManager.MarcarCuenta();
        CuentaCambiada?.Invoke();
    }

    // Reglas de Unity: usuario 3-20 caracteres (letras, numeros y . - @ _),
    // contrasena 8-30 con al menos una mayuscula, una minuscula, un numero y un simbolo.
    public static string ValidarUsuario(string u)
    {
        if (string.IsNullOrEmpty(u) || u.Length < 3) return "Username is too short (minimum 3 characters).";
        if (u.Length > 20) return "Username is too long (maximum 20 characters).";
        if (!Regex.IsMatch(u, @"^[A-Za-z0-9.\-@_]+$")) return "Username can only use letters, numbers and . - @ _";
        return null;
    }

    public static string ValidarContrasena(string p)
    {
        if (string.IsNullOrEmpty(p) || p.Length < 8) return "Password is too short (minimum 8 characters).";
        if (p.Length > 30) return "Password is too long (maximum 30 characters).";
        var falta = new System.Collections.Generic.List<string>();
        if (!Regex.IsMatch(p, "[A-Z]")) falta.Add("an uppercase letter");
        if (!Regex.IsMatch(p, "[a-z]")) falta.Add("a lowercase letter");
        if (!Regex.IsMatch(p, "[0-9]")) falta.Add("a number");
        if (!Regex.IsMatch(p, "[^A-Za-z0-9]")) falta.Add("a symbol");
        if (falta.Count == 0) return null;
        string lista = falta.Count == 1 ? falta[0]
            : string.Join(", ", falta.GetRange(0, falta.Count - 1)) + " and " + falta[falta.Count - 1];
        return "Password needs " + lista + ".";
    }

    // Traduce los errores de Unity a un aviso claro. Unity no tiene un codigo propio para cada caso
    // (por ejemplo "usuario ya existe" llega como 10003 con el detalle en el texto), asi que se mira tambien el mensaje.
    static string Traducir(RequestFailedException e, bool registro)
    {
        string m = (e.Message ?? "").ToLowerInvariant();
        Debug.LogWarning("Cuenta: " + e.ErrorCode + " " + e.Message);
        if (m.Contains("username already exists") || m.Contains("entity_exists"))
            return "That username is already taken. Try another one.";
        if (m.Contains("already linked") || m.Contains("already has"))
            return "This guest already has an account. Log in instead.";
        if (m.Contains("invalid username or password") || m.Contains("wrong_username_password"))
            return "Wrong username or password.";
        if (e.ErrorCode == CommonErrorCodes.TooManyRequests || m.Contains("too many"))
            return "Too many attempts. Wait a minute and try again.";
        if (e.ErrorCode == CommonErrorCodes.TransportError || e.ErrorCode == CommonErrorCodes.Timeout
            || e.ErrorCode == CommonErrorCodes.ServiceUnavailable)
            return "Can't reach the server. Check your connection and try again.";
        if (m.Contains("invalid") || m.Contains("password"))
            return registro ? "Username or password not accepted. Check the requirements." : "Wrong username or password.";
        return "Something went wrong. Please try again.";
    }
}
