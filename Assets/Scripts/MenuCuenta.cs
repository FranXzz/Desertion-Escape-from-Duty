using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de cuenta del menu: iniciar sesion, registrarse, seguir como invitado o cerrar sesion.
public class MenuCuenta : MonoBehaviour
{
    [Header("Panel de login")]
    public GameObject panel;
    public TMP_InputField usuarioInput;
    public TMP_InputField contrasenaInput;
    public TMP_Text textoEstado;     // errores y avisos
    public Button botonEntrar;
    public Button botonRegistrar;
    public Button botonInvitado;     // cierra el panel y sigue como invitado
    public Button botonCerrarSesion; // solo visible con cuenta

    [Header("Menu principal")]
    public TMP_Text textoCuentaMenu; // "GUEST" o el usuario, al lado del boton de cuenta

    bool ocupado;

    void OnEnable() { CuentaJugador.CuentaCambiada += Refrescar; }
    void OnDisable() { CuentaJugador.CuentaCambiada -= Refrescar; }

    async void Start()
    {
        if (panel != null) panel.SetActive(false);
        if (contrasenaInput != null) contrasenaInput.contentType = TMP_InputField.ContentType.Password;
        botonEntrar?.onClick.AddListener(Entrar);
        botonRegistrar?.onClick.AddListener(Registrar);
        botonInvitado?.onClick.AddListener(Cerrar);
        botonCerrarSesion?.onClick.AddListener(CerrarSesion);
        Refrescar();
        try { await CuentaJugador.Listo(); } catch (System.Exception e) { Debug.LogWarning("Cuenta sin conexion: " + e.Message); }
        Refrescar();
    }

    // Lo llama el boton CUENTA del menu
    public void Abrir()
    {
        Estado("");
        if (contrasenaInput != null) contrasenaInput.text = "";
        Refrescar();
        panel.SetActive(true);
    }

    public void Cerrar() => panel.SetActive(false);

    async void Entrar()
    {
        if (ocupado) return;
        Ocupar(true, "Logging in...");
        string error = await CuentaJugador.IniciarSesion(usuarioInput.text, contrasenaInput.text);
        Ocupar(false, error ?? "");
        if (error == null) Cerrar();
    }

    async void Registrar()
    {
        if (ocupado) return;
        Ocupar(true, "Creating account...");
        string error = await CuentaJugador.Registrar(usuarioInput.text.Trim(), contrasenaInput.text);
        Ocupar(false, error ?? "");
        if (error == null) Cerrar();
    }

    async void CerrarSesion()
    {
        if (ocupado) return;
        Ocupar(true, "Logging out...");
        await CuentaJugador.CerrarSesion();
        Ocupar(false, "Logged out. You are playing as a guest.");
    }

    void Ocupar(bool si, string mensaje)
    {
        ocupado = si;
        Estado(mensaje);
        if (botonEntrar) botonEntrar.interactable = !si;
        if (botonRegistrar) botonRegistrar.interactable = !si;
        if (botonCerrarSesion) botonCerrarSesion.interactable = !si;
    }

    void Estado(string m) { if (textoEstado) textoEstado.text = m; }

    void Refrescar()
    {
        if (this == null) return;
        bool invitado = !CuentaJugador.Conectado || CuentaJugador.EsInvitado;
        if (textoCuentaMenu) textoCuentaMenu.text = invitado ? "GUEST" : CuentaJugador.Usuario.ToUpper();
        if (botonCerrarSesion) botonCerrarSesion.gameObject.SetActive(!invitado);
        if (usuarioInput && !invitado) usuarioInput.text = CuentaJugador.Usuario;
    }
}
