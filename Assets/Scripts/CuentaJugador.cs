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
        await NubeJugador.Cargar();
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
            return "No connection. Try again.";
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
            return "No connection. Try again.";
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
        CuentaCambiada?.Invoke();
    }

    static async Task VolverComoInvitado()
    {
        try
        {
            var auth = AuthenticationService.Instance;
            if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
            await auth.GetPlayerInfoAsync();
        }
        catch (Exception e) { Debug.LogWarning("Invitado: " + e.Message); }
    }

    static async Task DespuesDeEntrar(string usuarioNuevo)
    {
        var auth = AuthenticationService.Instance;
        await auth.GetPlayerInfoAsync();

        // Cuenta recien creada sin nombre para el leaderboard: usa el usuario
        if (usuarioNuevo != null)
        {
            string nombre = auth.PlayerName;
            if (string.IsNullOrEmpty(nombre) || nombre.StartsWith("Player"))
            {
                try { await auth.UpdatePlayerNameAsync(usuarioNuevo); } catch (Exception) { }
            }
        }

        await NubeJugador.Cargar();
        await NubeJugador.Guardar(); // sube lo que tenia como invitado (record y skin)
        CuentaCambiada?.Invoke();
    }

    // Reglas de Unity: usuario 3-20 caracteres (letras, numeros y . - @ _),
    // contrasena 8-30 con al menos una mayuscula, una minuscula, un numero y un simbolo.
    public static string ValidarUsuario(string u)
    {
        if (string.IsNullOrEmpty(u) || !Regex.IsMatch(u, @"^[A-Za-z0-9.\-@_]{3,20}$"))
            return "Username: 3 to 20 characters (letters, numbers or . - @ _).";
        return null;
    }

    public static string ValidarContrasena(string p)
    {
        if (string.IsNullOrEmpty(p) || p.Length < 8 || p.Length > 30
            || !Regex.IsMatch(p, "[A-Z]") || !Regex.IsMatch(p, "[a-z]")
            || !Regex.IsMatch(p, "[0-9]") || !Regex.IsMatch(p, "[^A-Za-z0-9]"))
            return "Password: 8 to 30 characters, with an uppercase letter, a lowercase letter, a number and a symbol.";
        return null;
    }

    static string Traducir(RequestFailedException e, bool registro)
    {
        Debug.LogWarning("Cuenta: " + e.ErrorCode + " " + e.Message);
        if (e.ErrorCode == AuthenticationErrorCodes.AccountAlreadyLinked)
            return "This guest already has an account. Log in instead.";
        if (e.ErrorCode == CommonErrorCodes.TransportError || e.ErrorCode == CommonErrorCodes.Timeout)
            return "No connection. Try again.";
        if (e.ErrorCode == CommonErrorCodes.TooManyRequests)
            return "Too many attempts. Wait a moment.";
        return registro ? "That username is taken or not valid." : "Wrong username or password.";
    }
}
